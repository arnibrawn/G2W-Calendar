// El calendari principal de Google amb l'API: lectura (events.list) i còpia local.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace CalendariBarra
{
    /// <summary>Un esdeveniment (o una aparició concreta d'un que es repeteix) tal com el dóna Google.</summary>
    public class GEvent
    {
        public string Id, Etag, RecurringId, Link, Title = "", Location = "", Status = "", Type = "";
        public bool AllDay;
        /// <summary>Tot el dia: dates del calendari (el final no s'inclou). Amb hora: UTC.</summary>
        public DateTime Start, End;
        /// <summary>L'element original, per desar-lo a la còpia local.</summary>
        public Dictionary<string, object> Raw;
        /// <summary>Si l'ha creat o canviat l'app, el número de GoogleCal.Version d'aquell moment (si no, 0).</summary>
        public int Added;

        public bool Cancelled { get { return Status == "cancelled"; } }

        static readonly Regex Offset = new Regex(@"(Z|[+-]\d\d:?\d\d)$", RegexOptions.IgnoreCase);

        /// <summary>Converteix un element d'events.list. Retorna null si no s'ha de mostrar mai (workingLocation) o no té dates.</summary>
        public static GEvent From(Dictionary<string, object> item)
        {
            string id = Json.Str(item, "id");
            if (string.IsNullOrEmpty(id)) return null;
            var e = new GEvent
            {
                Id = id, Etag = Json.Str(item, "etag"), RecurringId = Json.Str(item, "recurringEventId"), Link = Json.Str(item, "htmlLink"),
                Title = (Json.Str(item, "summary") ?? "").Trim(), Location = (Json.Str(item, "location") ?? "").Trim(),
                Status = (Json.Str(item, "status") ?? "confirmed").ToLowerInvariant(), Type = Json.Str(item, "eventType") ?? "default", Raw = item
            };
            if (e.Type == "workingLocation") return null;
            if (e.Cancelled) return e; // només serveix per treure'l
            Dictionary<string, object> s = Json.Sub(item, "start"), en = Json.Sub(item, "end");
            try
            {
                string sd = Json.Str(s, "date");
                if (sd != null)
                {
                    e.AllDay = true;
                    e.Start = Date(sd);
                    string ed = Json.Str(en, "date");
                    e.End = ed != null ? Date(ed) : e.Start.AddDays(1);
                    if (e.End <= e.Start) e.End = e.Start.AddDays(1);
                }
                else
                {
                    if (Json.Str(s, "dateTime") == null) return null;
                    e.Start = Utc(s);
                    e.End = Json.Str(en, "dateTime") != null ? Utc(en) : e.Start;
                    if (e.End < e.Start) e.End = e.Start;
                }
            }
            catch (FormatException) { return null; }
            return e;
        }

        static DateTime Date(string s) { return DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture); }

        /// <summary>Un dateTime RFC 3339 a UTC. Si no porta desplaçament, s'usa la zona de l'esdeveniment.</summary>
        static DateTime Utc(Dictionary<string, object> d)
        {
            string v = Json.Str(d, "dateTime").Trim();
            if (Offset.IsMatch(v))
            {
                DateTimeOffset o;
                if (!DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out o)) throw new FormatException();
                return o.UtcDateTime;
            }
            DateTime wall;
            if (!DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out wall)) throw new FormatException();
            string tz = Json.Str(d, "timeZone");
            return DateTime.SpecifyKind(Calendar.ToUtc(wall, string.IsNullOrEmpty(tz) ? null : Zones.Find(tz)), DateTimeKind.Utc);
        }

        public static DateTime Local(DateTime utc)
        {
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZoneInfo.Local), DateTimeKind.Unspecified);
        }

        /// <summary>Aproximació en UTC, per saber si queda dins d'un interval.</summary>
        public DateTime StartUtc { get { return AllDay ? Calendar.ToUtc(Start, null) : Start; } }
        public DateTime EndUtc { get { return AllDay ? Calendar.ToUtc(End, null) : End; } }
    }

    /// <summary>Intervals [a, b) en UTC.</summary>
    public static class Ranges
    {
        /// <summary>Afegeix un interval i ajunta els que es toquen.</summary>
        public static void Add(List<KeyValuePair<DateTime, DateTime>> have, DateTime a, DateTime b)
        {
            if (b <= a) return;
            have.Add(new KeyValuePair<DateTime, DateTime>(a, b));
            have.Sort(delegate(KeyValuePair<DateTime, DateTime> x, KeyValuePair<DateTime, DateTime> y) { return x.Key.CompareTo(y.Key); });
            for (int i = have.Count - 1; i > 0; i--)
                if (have[i].Key <= have[i - 1].Value)
                {
                    DateTime end = have[i].Value > have[i - 1].Value ? have[i].Value : have[i - 1].Value;
                    have[i - 1] = new KeyValuePair<DateTime, DateTime>(have[i - 1].Key, end);
                    have.RemoveAt(i);
                }
        }

        /// <summary>Els trossos de [a, b) que no hi ha a <paramref name="have"/>.</summary>
        public static List<KeyValuePair<DateTime, DateTime>> Missing(List<KeyValuePair<DateTime, DateTime>> have, DateTime a, DateTime b)
        {
            var res = new List<KeyValuePair<DateTime, DateTime>>();
            var sorted = new List<KeyValuePair<DateTime, DateTime>>(have);
            sorted.Sort(delegate(KeyValuePair<DateTime, DateTime> x, KeyValuePair<DateTime, DateTime> y) { return x.Key.CompareTo(y.Key); });
            DateTime cur = a;
            foreach (KeyValuePair<DateTime, DateTime> r in sorted)
            {
                if (cur >= b) break;
                if (r.Value <= cur) continue;
                if (r.Key > cur) res.Add(new KeyValuePair<DateTime, DateTime>(cur, r.Key < b ? r.Key : b));
                if (r.Value > cur) cur = r.Value;
            }
            if (cur < b) res.Add(new KeyValuePair<DateTime, DateTime>(cur, b));
            return res;
        }
    }

    /// <summary>El calendari principal de Google: esdeveniments carregats, intervals al dia i còpia local xifrada.</summary>
    public class GoogleCal
    {
        public const string CacheFile = "gcal.cau";
        /// <summary>Els camps de cada esdeveniment que es fan servir i es desen a la còpia local.</summary>
        public const string ItemFields = "id,etag,status,summary,location,start,end,recurringEventId,htmlLink,eventType";
        const string Fields = "summary,nextPageToken,items(" + ItemFields + ")";
        public const int MaxPages = 500;

        public readonly Dictionary<string, GEvent> Events = new Dictionary<string, GEvent>(StringComparer.Ordinal);
        /// <summary>Intervals (UTC) baixats en aquesta sessió.</summary>
        public readonly List<KeyValuePair<DateTime, DateTime>> Fresh = new List<KeyValuePair<DateTime, DateTime>>();
        public string Account;
        /// <summary>Puja cada cop que l'app hi afegeix, hi canvia o n'esborra un esdeveniment.</summary>
        public int Version;
        /// <summary>Els esdeveniments que l'app ha creat, canviat o esborrat, amb el Version d'aquell moment.</summary>
        readonly Dictionary<string, int> local = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>D'un any enrere a dos anys endavant, en UTC.</summary>
        public static void Window(DateTime today, out DateTime a, out DateTime b)
        {
            a = Calendar.ToUtc(today.Date.AddYears(-1), null);
            b = Calendar.ToUtc(today.Date.AddYears(2), null);
        }

        public void Clear() { Events.Clear(); Fresh.Clear(); local.Clear(); Account = null; }

        /// <summary>Totes les pàgines d'events.list entre a i b (UTC). Es crida des d'un fil secundari.</summary>
        public static List<Dictionary<string, object>> Download(HttpSend http, GoogleAccount acc, DateTime a, DateTime b, out string summary)
        {
            var items = new List<Dictionary<string, object>>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            string page = null; summary = null;
            for (int n = 0; n < MaxPages; n++)
            {
                string url = G.EventsUrl + "?" + G.Form("singleEvents", "true", "maxResults", "2500", "timeMin", G.Rfc3339(a), "timeMax", G.Rfc3339(b), "fields", Fields);
                if (page != null) url += "&" + G.Form("pageToken", page);
                HttpReply r = acc.Get(http, url);
                Dictionary<string, object> d;
                try { d = Json.Obj(r.Body); }
                catch (FormatException) { throw new IOException("Google ha donat una resposta estranya"); }
                if (summary == null) summary = Json.Str(d, "summary");
                IList list = Json.Arr(d, "items");
                if (list != null) foreach (object o in list) { var it = o as Dictionary<string, object>; if (it != null) items.Add(it); }
                page = Json.Str(d, "nextPageToken");
                if (string.IsNullOrEmpty(page)) return items;
                if (!seen.Add(page)) throw new IOException("Google ha donat una resposta estranya");
            }
            throw new IOException("El calendari té massa esdeveniments");
        }

        public void Merge(DateTime a, DateTime b, List<Dictionary<string, object>> items) { Merge(a, b, items, Version); }

        /// <summary>
        /// Posa al dia l'interval [a, b): treu els esdeveniments que hi queden del tot dins i hi posa els que ha donat Google.
        /// <paramref name="since"/> és el Version de quan es va començar a baixar: el que l'app ha creat, canviat o esborrat després
        /// no hi podia ser, i es queda com l'app l'ha deixat (ni torna la versió d'abans ni reapareix l'esborrat).
        /// </summary>
        public void Merge(DateTime a, DateTime b, List<Dictionary<string, object>> items, int since)
        {
            var gone = new List<string>();
            foreach (KeyValuePair<string, GEvent> kv in Events)
            {
                GEvent e = kv.Value;
                if (e.Added > since) continue;
                // Els de tot el dia depenen de la zona del calendari: es deixa un dia de marge
                DateTime s = e.StartUtc, en = e.EndUtc, a2 = e.AllDay ? a.AddDays(1) : a, b2 = e.AllDay ? b.AddDays(-1) : b;
                if (s >= a2 && en <= b2) gone.Add(kv.Key);
            }
            foreach (string id in gone) Events.Remove(id);
            foreach (Dictionary<string, object> it in items)
            {
                int at; string iid = Json.Str(it, "id");
                if (iid != null && local.TryGetValue(iid, out at) && at > since) continue; // l'app l'ha tocat després de demanar-ho
                GEvent e = GEvent.From(it);
                if (e == null) { string id = Json.Str(it, "id"); if (id != null) Events.Remove(id); continue; }
                if (e.Cancelled) Events.Remove(e.Id); else Events[e.Id] = e;
            }
            Ranges.Add(Fresh, a, b);
        }

        /// <summary>
        /// Hi afegeix (o hi substitueix) l'esdeveniment que Google acaba de confirmar. Retorna null si no s'ha de mostrar.
        /// Només se'n desen els camps de la llista (ItemFields): res més del que Google hagi donat.
        /// </summary>
        public GEvent Add(Dictionary<string, object> item)
        {
            GEvent e = item == null ? null : GEvent.From(Trim(item));
            if (e == null || e.Cancelled) return null;
            e.Added = ++Version;
            local[e.Id] = e.Added;
            Events[e.Id] = e;
            return e;
        }

        /// <summary>Google confirma que ja no hi és (esborrat des de l'app o des d'un altre lloc). Retorna l'esdeveniment que hi havia, o null.</summary>
        public GEvent Remove(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            GEvent e;
            Events.TryGetValue(id, out e);
            Events.Remove(id);
            local[id] = ++Version;
            return e;
        }

        /// <summary>Una còpia amb només els camps d'ItemFields.</summary>
        public static Dictionary<string, object> Trim(Dictionary<string, object> item)
        {
            var d = new Dictionary<string, object>();
            foreach (string k in ItemFields.Split(','))
            {
                object v;
                if (item.TryGetValue(k, out v)) d[k] = v;
            }
            return d;
        }

        /// <summary>Les aparicions que toquen [from, to), en hora local.</summary>
        public List<Occ> Between(DateTime from, DateTime to)
        {
            var res = new List<Occ>();
            foreach (GEvent e in Events.Values)
            {
                if (e.Cancelled) continue;
                DateTime a = e.AllDay ? e.Start : GEvent.Local(e.Start), b = e.AllDay ? e.End : GEvent.Local(e.End);
                if (a >= to || (b <= from && !(a == b && a >= from))) continue;
                res.Add(new Occ
                {
                    Start = a, End = b, AllDay = e.AllDay, Title = e.Title == "" ? "(sense títol)" : e.Title, Sub = e.Location, Link = e.Link,
                    Id = e.Id, Etag = e.Etag, RecurringId = e.RecurringId
                });
            }
            return res;
        }

        public string Save()
        {
            var list = new List<object>();
            foreach (GEvent e in Events.Values) if (e.Raw != null) list.Add(e.Raw);
            var d = new Dictionary<string, object>();
            d["v"] = 1; d["items"] = list;
            if (Account != null) d["account"] = Account;
            return Json.Write(d);
        }

        public void Load(string text)
        {
            Clear();
            if (text == null) return;
            Dictionary<string, object> d;
            try { d = Json.Obj(text); } catch (FormatException) { return; }
            Account = Json.Str(d, "account");
            IList list = Json.Arr(d, "items");
            if (list == null) return;
            foreach (object o in list)
            {
                var it = o as Dictionary<string, object>;
                GEvent e = it == null ? null : GEvent.From(it);
                if (e != null && !e.Cancelled) Events[e.Id] = e;
            }
        }
    }
}
