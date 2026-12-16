// Crear esdeveniments al calendari principal de Google (events.insert). Editar i esborrar és a EditEvent.cs.
// Aquí hi ha la lògica sense finestres, perquè es pugui provar amb dades inventades.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace CalendariBarra
{
    /// <summary>El que hi ha escrit al formulari. Dies i hores de paret, a la zona de Windows.</summary>
    public class Draft
    {
        public string Title = "", Location = "";
        public bool AllDay;
        /// <summary>En els de tot el dia, EndDay és l'últim dia inclòs (el que veu l'usuari).</summary>
        public DateTime StartDay, EndDay;
        public TimeSpan StartTime, EndTime;

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public const string BadDate = "La data no és vàlida.", EndBeforeStart = "El final no pot ser abans de l'inici.";

        public DateTime Start { get { return StartDay.Date + StartTime; } }
        public DateTime End { get { return EndDay.Date + EndTime; } }

        /// <summary>Una hora a partir del dia triat: avui, a la següent hora en punt; un altre dia, a les 9:00.</summary>
        public static Draft For(DateTime day, DateTime now)
        {
            DateTime s = day.Date == now.Date ? new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1) : day.Date.AddHours(9);
            DateTime e = s.AddHours(1);
            return new Draft { StartDay = s.Date, StartTime = s.TimeOfDay, EndDay = e.Date, EndTime = e.TimeOfDay };
        }

        public Draft Copy() { return (Draft)MemberwiseClone(); }

        /// <summary>
        /// Les dades d'un esdeveniment de Google, tal com es veuen al formulari (a la zona de Windows; sense segons).
        /// En els de tot el dia, el final passa a ser l'últim dia inclòs i les hores (per si es treu "Tot el dia") són 9:00 i 10:00.
        /// </summary>
        public static Draft FromEvent(GEvent e)
        {
            var d = new Draft { Title = e.Title ?? "", Location = e.Location ?? "", AllDay = e.AllDay };
            if (e.AllDay)
            {
                d.StartDay = e.Start.Date; d.EndDay = e.End.Date.AddDays(-1);
                if (d.EndDay < d.StartDay) d.EndDay = d.StartDay;
                d.StartTime = new TimeSpan(9, 0, 0); d.EndTime = new TimeSpan(10, 0, 0);
                return d;
            }
            DateTime s = Minute(GEvent.Local(e.Start)), en = Minute(GEvent.Local(e.End));
            d.StartDay = s.Date; d.StartTime = s.TimeOfDay; d.EndDay = en.Date; d.EndTime = en.TimeOfDay;
            return d;
        }

        static DateTime Minute(DateTime t) { return new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, 0); }

        public const int TitleChanged = 1, PlaceChanged = 2, StartChanged = 4, EndChanged = 8;

        /// <summary>El mateix inici: tots dos de tot el dia i el mateix dia, o tots dos amb hora i la mateixa hora.</summary>
        public static bool SameStart(Draft a, Draft b) { return a.AllDay == b.AllDay && (a.AllDay ? a.StartDay.Date == b.StartDay.Date : a.Start == b.Start); }
        public static bool SameEnd(Draft a, Draft b) { return a.AllDay == b.AllDay && (a.AllDay ? a.EndDay.Date == b.EndDay.Date : a.End == b.End); }

        /// <summary>Què ha canviat respecte de <paramref name="from"/> (TitleChanged, PlaceChanged, StartChanged, EndChanged).</summary>
        public int Changes(Draft from)
        {
            int c = 0;
            if (Clean(Title) != Clean(from.Title)) c |= TitleChanged;
            if (Clean(Location) != Clean(from.Location)) c |= PlaceChanged;
            if (!SameStart(this, from)) c |= StartChanged;
            if (!SameEnd(this, from)) c |= EndChanged;
            return c;
        }

        /// <summary>
        /// El cos d'events.patch amb només el que ha canviat respecte de <paramref name="from"/>, o null si no ha canviat res.
        /// Un títol o un lloc buits s'envien com a null (Google els treu). L'inici i el final porten "date" o "dateTime"
        /// i l'altre a null: Google barreja l'objecte amb el que ja hi havia i no han de quedar mai tots dos.
        /// </summary>
        public string PatchBody(Draft from, TimeZoneInfo tz)
        {
            int c = Changes(from);
            if (c == 0) return null;
            var d = new Dictionary<string, object>();
            string t = Clean(Title), l = Clean(Location);
            if ((c & TitleChanged) != 0) d["summary"] = t == "" ? null : t;
            if ((c & PlaceChanged) != 0) d["location"] = l == "" ? null : l;
            if ((c & StartChanged) != 0) d["start"] = Point(true, tz);
            if ((c & EndChanged) != 0) d["end"] = Point(false, tz);
            return Json.Write(d);
        }

        Dictionary<string, object> Point(bool start, TimeZoneInfo tz)
        {
            var p = new Dictionary<string, object>();
            if (AllDay)
            {
                p["date"] = (start ? StartDay.Date : EndDay.Date.AddDays(1)).ToString("yyyy-MM-dd", Inv);
                p["dateTime"] = null;
            }
            else
            {
                p["dateTime"] = Rfc3339(start ? Start : End, tz);
                p["date"] = null;
            }
            return p;
        }

        public bool SameAs(Draft o)
        {
            return o != null && Title == o.Title && Location == o.Location && AllDay == o.AllDay && StartDay == o.StartDay && EndDay == o.EndDay
                && StartTime == o.StartTime && EndTime == o.EndTime;
        }

        /// <summary>Canvia l'inici i hi mou el final, mantenint la durada (en hores de rellotge; en dies, si és de tot el dia).</summary>
        public void MoveStart(DateTime day, TimeSpan time)
        {
            if (AllDay)
            {
                int span = Math.Max(0, (EndDay.Date - StartDay.Date).Days);
                StartDay = day.Date; StartTime = time;
                EndDay = StartDay.AddDays(span);
                return;
            }
            TimeSpan dur = End - Start;
            if (dur < TimeSpan.Zero) dur = TimeSpan.Zero;
            DateTime s = day.Date + time, e = s + dur;
            StartDay = s.Date; StartTime = s.TimeOfDay; EndDay = e.Date; EndTime = e.TimeOfDay;
        }

        /// <summary>Per què no es pot desar, o null.</summary>
        public string Problem(TimeZoneInfo tz)
        {
            if (StartDay.Year < 1971 || EndDay.Year > 2200) return BadDate;
            if (AllDay) return EndDay.Date < StartDay.Date ? EndBeforeStart : null;
            return Calendar.ToUtc(End, tz) < Calendar.ToUtc(Start, tz) ? EndBeforeStart : null;
        }

        /// <summary>Una sola línia i sense espais als extrems.</summary>
        public static string Clean(string s)
        {
            return (s ?? "").Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Trim();
        }

        /// <summary>
        /// Data i hora RFC 3339 amb el desplaçament que toca aquell dia a la zona <paramref name="tz"/>.
        /// Una hora que no existeix pel canvi d'hora passa a la següent (02:30 → 03:30); una que hi és dos cops, a la segona.
        /// </summary>
        public static string Rfc3339(DateTime wall, TimeZoneInfo tz)
        {
            DateTime utc = DateTime.SpecifyKind(Calendar.ToUtc(wall, tz), DateTimeKind.Utc);
            TimeSpan off = tz.GetUtcOffset(utc);
            DateTime local = DateTime.SpecifyKind(utc + off, DateTimeKind.Unspecified);
            string sign = off < TimeSpan.Zero ? "-" : "+";
            if (off < TimeSpan.Zero) off = off.Negate();
            return local.ToString("yyyy-MM-dd'T'HH:mm:ss", Inv) + sign + ((int)off.TotalHours).ToString("00", Inv) + ":" + off.Minutes.ToString("00", Inv);
        }

        /// <summary>
        /// El cos d'events.insert: sense convidats i amb els recordatoris per defecte del calendari.
        /// En els de tot el dia, Google vol el final exclusiu: el dia després de l'últim.
        /// </summary>
        public string Body(string id, TimeZoneInfo tz)
        {
            var d = new Dictionary<string, object>();
            d["id"] = id;
            string t = Clean(Title), l = Clean(Location);
            if (t != "") d["summary"] = t;
            if (l != "") d["location"] = l;
            if (AllDay)
            {
                d["start"] = new Dictionary<string, object> { { "date", StartDay.ToString("yyyy-MM-dd", Inv) } };
                d["end"] = new Dictionary<string, object> { { "date", EndDay.Date.AddDays(1).ToString("yyyy-MM-dd", Inv) } };
            }
            else
            {
                d["start"] = new Dictionary<string, object> { { "dateTime", Rfc3339(Start, tz) } };
                d["end"] = new Dictionary<string, object> { { "dateTime", Rfc3339(End, tz) } };
            }
            d["reminders"] = new Dictionary<string, object> { { "useDefault", true } };
            return Json.Write(d);
        }
    }

    public enum Outcome
    {
        /// <summary>Google l'ha creat (o ja l'havia creat amb aquestes dades).</summary>
        Created,
        /// <summary>Un intent d'abans s'havia creat amb les dades d'abans. Els canvis no s'han desat.</summary>
        Earlier,
        /// <summary>Segur que no s'ha creat.</summary>
        Failed,
        /// <summary>No se sap si s'ha creat: es pot tornar a desar amb el mateix id.</summary>
        Unsure,
        /// <summary>Cal tornar a connectar Google.</summary>
        Reconnect
    }

    public class SaveResult
    {
        public Outcome Outcome;
        /// <summary>L'esdeveniment tal com el dóna Google (Created i Earlier).</summary>
        public Dictionary<string, object> Item;
        /// <summary>Per a l'usuari. Mai no hi surten dades de l'esdeveniment ni tokens.</summary>
        public string Message;
    }

    /// <summary>
    /// Crea un esdeveniment sense duplicar-lo. L'id es genera aquí i es conserva mentre el formulari és obert:
    /// si la connexió es talla i es torna a desar, Google respon 409 en lloc de crear-ne un altre.
    /// No es reintenta mai sol, excepte un cop si cal renovar l'access token. Només fa GET i POST.
    /// </summary>
    public class EventCreator
    {
        public const string Fields = GoogleCal.ItemFields;
        public string Id { get; private set; }
        /// <summary>El cos de l'últim intent que no se sap com ha acabat (o null).</summary>
        string unsure;
        /// <summary>Ja hi ha un esdeveniment creat amb aquest id i les dades d'abans: el proper intent en fa un de nou.</summary>
        bool fresh;

        public EventCreator() { Id = NewId(); }

        /// <summary>Un UUID en hexadecimal minúscul: 32 caràcters vàlids com a id de Google (base32hex).</summary>
        public static string NewId() { return Guid.NewGuid().ToString("N"); }

        public static string InsertUrl { get { return G.EventsUrl + "?" + G.Form("sendUpdates", "none", "fields", Fields); } }
        public static string ItemUrl(string id) { return G.EventsUrl + "/" + Uri.EscapeDataString(id) + "?" + G.Form("fields", Fields); }

        /// <summary>L'últim intent ha acabat sense saber si s'ha creat.</summary>
        public bool Pending { get { return unsure != null; } }

        static SaveResult R(Outcome o, string msg) { return new SaveResult { Outcome = o, Message = msg }; }
        static SaveResult R(Outcome o, Dictionary<string, object> item, string msg) { return new SaveResult { Outcome = o, Item = item, Message = msg }; }

        const string Retry = " Torna a desar: no es duplicarà.";
        public const string StillUnsure = " Encara no se sap si l'intent anterior l'ha creat: comprova-ho al calendari o torna a desar, que no es duplicarà.";

        /// <summary>
        /// Aquest intent no ha creat res. Però si n'hi ha un d'anterior sense resoldre, potser aquell sí:
        /// llavors no es pot dir que no s'ha creat, i es conserva l'id.
        /// </summary>
        SaveResult NotNow(string why, string notCreated)
        {
            if (unsure != null) return R(Outcome.Unsure, why + StillUnsure);
            return R(Outcome.Failed, why + notCreated);
        }
        const string EarlierMsg = "Aquest esdeveniment ja s'havia creat amb les dades d'abans, i els canvis no s'han desat. Si vols crear-ne un altre amb les dades d'ara, torna a desar.";

        /// <summary>Es crida des d'un fil secundari, un sol cop a la vegada.</summary>
        public SaveResult Save(HttpSend http, GoogleAccount acc, Draft d, TimeZoneInfo tz)
        {
            if (fresh) { Id = NewId(); fresh = false; unsure = null; }
            string body = d.Body(Id, tz);
            bool sent = false;
            try
            {
                if (unsure != null && unsure != body)
                {
                    // L'usuari ha canviat dades després d'un intent dubtós: primer es mira si aquell intent ja l'havia creat
                    bool asked = false;
                    HttpReply g = acc.Call(http, "GET", ItemUrl(Id), null, ref asked);
                    Dictionary<string, object> old = g.Status == 200 ? Parse(g.Body) : null;
                    if (old != null && !Cancelled(old)) { unsure = null; fresh = true; return R(Outcome.Earlier, old, EarlierMsg); }
                    if (old != null || g.Status == 404 || g.Status == 410)
                    {
                        if (old != null) { Id = NewId(); body = d.Body(Id, tz); } // creat i esborrat: l'id ja no es pot fer servir
                        unsure = null;
                    }
                    else return NotNow("No s'ha pogut comprovar si l'esdeveniment ja s'havia creat (" + g.Status + ").", ""); // unsure es queda: segueix sense resoldre
                }

                HttpReply r = acc.Call(http, "POST", InsertUrl, body, ref sent);
                if (r.Status == 200)
                {
                    Dictionary<string, object> item = Parse(r.Body);
                    if (item == null || Json.Str(item, "id") != Id || GEvent.From(item) == null)
                    {
                        unsure = body;
                        return R(Outcome.Unsure, "Google ha donat una resposta estranya." + Retry);
                    }
                    unsure = null;
                    return R(Outcome.Created, item, null);
                }
                if (r.Status == 409) return Conflict(http, acc, body);
                if (r.Status >= 500 || r.Status == 408)
                {
                    unsure = body;
                    return R(Outcome.Unsure, "Google ha respost amb un error (" + r.Status + ") i no se sap si s'ha creat." + Retry);
                }
                return NotNow(Refused(r.Status), " No s'ha creat l'esdeveniment."); // 400, 403, 404, 429…: aquest intent no l'ha creat
            }
            catch (GoogleAuthException)
            {
                return R(Outcome.Reconnect, G.Reconnect + ". El que has escrit es conserva." + (unsure != null ? StillUnsure : ""));
            }
            catch (Exception)
            {
                if (!sent) return NotNow("No hi ha connexió amb Google.", " No s'ha creat l'esdeveniment.");
                unsure = body;
                return R(Outcome.Unsure, "S'ha perdut la connexió i no se sap si s'ha creat." + Retry);
            }
        }

        /// <summary>409: ja hi ha un esdeveniment amb aquest id. Si és el mateix, és que l'intent d'abans ja l'havia creat.</summary>
        SaveResult Conflict(HttpSend http, GoogleAccount acc, string body)
        {
            bool asked = false;
            HttpReply g;
            try { g = acc.Call(http, "GET", ItemUrl(Id), null, ref asked); }
            catch (GoogleAuthException) { throw; }
            catch (Exception) { unsure = body; return R(Outcome.Unsure, "No s'ha pogut confirmar si s'ha creat." + Retry); }
            Dictionary<string, object> item = g.Status == 200 ? Parse(g.Body) : null;
            if (item != null && !Cancelled(item))
            {
                unsure = null;
                if (Same(item, body)) return R(Outcome.Created, item, null);
                fresh = true;
                return R(Outcome.Earlier, item, EarlierMsg);
            }
            if (item != null || g.Status == 404 || g.Status == 410)
            {
                // L'id ja s'ha fet servir per un que s'ha esborrat: el proper intent en farà servir un de nou
                Id = NewId(); unsure = null;
                return R(Outcome.Failed, "Google no ha acceptat l'identificador de l'esdeveniment. Torna a desar.");
            }
            unsure = body;
            return R(Outcome.Unsure, "Google ha respost amb un error (" + g.Status + ") i no se sap si s'ha creat." + Retry);
        }

        static string Refused(int status)
        {
            if (status == 400) return "Google no ha acceptat l'esdeveniment (400).";
            if (status == 403 || status == 429) return "Google no deixa crear esdeveniments ara mateix (" + status + "). Torna-ho a provar d'aquí a una estona.";
            return "Google ha respost amb un error (" + status + ").";
        }

        static Dictionary<string, object> Parse(string body)
        {
            try { return Json.Obj(body); } catch (FormatException) { return null; }
        }

        static bool Cancelled(Dictionary<string, object> item) { return string.Equals(Json.Str(item, "status"), "cancelled", StringComparison.OrdinalIgnoreCase); }

        /// <summary>Les dades que es veuen (títol, lloc, inici i final) són les mateixes.</summary>
        public static bool Same(Dictionary<string, object> item, string body)
        {
            GEvent a = GEvent.From(item), b;
            try { b = GEvent.From(Json.Obj(body)); } catch (FormatException) { return false; }
            return a != null && b != null && !a.Cancelled && a.Id == b.Id && a.AllDay == b.AllDay && a.Start == b.Start && a.End == b.End
                && a.Title == b.Title && a.Location == b.Location;
        }
    }
}
