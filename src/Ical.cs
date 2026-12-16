// Lectura de fitxers iCalendar (RFC 5545): esdeveniments, repeticions i zones horàries.
// Sintaxi C# 5 a propòsit: així es pot compilar amb el csc.exe que ja porta Windows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CalendariBarra
{
    /// <summary>Una aparició concreta d'un esdeveniment, en hora local.</summary>
    public class Occ
    {
        public DateTime Start, End;
        public bool AllDay, Deadline;
        public string Title = "", Sub = "", Category = "", Link;
        public int Source;
        /// <summary>Només els de l'API de Google: caldran per editar l'esdeveniment.</summary>
        public string Id, Etag, RecurringId;
    }

    public class Rule
    {
        public string Freq;
        public int Interval = 1, Count;
        public DateTime? Until;
        public bool UntilUtc, UntilDate;
        public List<KeyValuePair<int, DayOfWeek>> ByDay = new List<KeyValuePair<int, DayOfWeek>>();
        public List<int> ByMonthDay = new List<int>(), ByMonth = new List<int>(), BySetPos = new List<int>();
        public DayOfWeek WeekStart = DayOfWeek.Monday;
    }

    public class VEvent
    {
        public string Uid = "", Title = "", Location = "", Category = "", Url = "", Status = "";
        public DateTime Start;          // hora de paret a la zona de l'esdeveniment
        public TimeZoneInfo Zone;       // null = hora local "flotant"
        public bool AllDay, HasEnd, HasStart;
        public TimeSpan Duration;       // durada real
        public Rule Rule;
        public List<DateTime> ExUtc = new List<DateTime>(), Extra = new List<DateTime>();
        public DateTime? RecurrenceUtc; // si substitueix una repetició concreta
    }

    public class Calendar
    {
        public string Name = "";
        public List<VEvent> Events = new List<VEvent>();

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        class Line
        {
            public string Name, Value;
            public Dictionary<string, string> Par = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public string P(string k) { string v; return Par.TryGetValue(k, out v) ? v : null; }
        }

        public static Calendar Parse(string text)
        {
            if (text == null || text.IndexOf("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0)
                throw new FormatException("L'adreça no retorna cap calendari.");
            var cal = new Calendar();
            VEvent ev = null; Line endLine = null; string duration = null;
            var stack = new List<string>(); // blocs oberts (BEGIN/END)
            foreach (string raw in Unfold(text))
            {
                Line l = Split(raw);
                if (l == null) continue;
                if (l.Name == "BEGIN")
                {
                    string open = l.Value.Trim().ToUpperInvariant(); stack.Add(open);
                    if (open == "VEVENT") { ev = new VEvent(); endLine = null; duration = null; }
                    continue;
                }
                if (l.Name == "END")
                {
                    string what = "";
                    if (stack.Count > 0) { what = stack[stack.Count - 1]; stack.RemoveAt(stack.Count - 1); }
                    if (what == "VEVENT" && ev != null)
                    {
                        if (ev.HasStart) { Finish(ev, endLine, duration); cal.Events.Add(ev); }
                        ev = null;
                    }
                    continue;
                }
                string ctx = stack.Count > 0 ? stack[stack.Count - 1] : "";
                if (ctx == "VCALENDAR" && l.Name == "X-WR-CALNAME") { cal.Name = Unescape(l.Value); continue; }
                if (ctx != "VEVENT" || ev == null) continue;
                try
                {
                    switch (l.Name)
                    {
                        case "UID": ev.Uid = l.Value; break;
                        case "SUMMARY": ev.Title = Unescape(l.Value).Trim(); break;
                        case "LOCATION": ev.Location = Unescape(l.Value).Trim(); break;
                        case "CATEGORIES": ev.Category = Unescape(l.Value).Trim(); break;
                        case "URL": ev.Url = l.Value.Trim(); break;
                        case "STATUS": ev.Status = l.Value.Trim().ToUpperInvariant(); break;
                        case "DTSTART":
                            ev.Start = ReadDate(l.Value, l.P("TZID"), out ev.AllDay, out ev.Zone); ev.HasStart = true; break;
                        case "DTEND": endLine = l; break;
                        case "DURATION": duration = l.Value.Trim(); break;
                        case "RRULE": ev.Rule = ReadRule(l.Value); break;
                        case "RECURRENCE-ID": ev.RecurrenceUtc = ReadUtc(l.Value, l.P("TZID")); break;
                        case "EXDATE":
                            foreach (string v in l.Value.Split(new[] { ',' })) ev.ExUtc.Add(ReadUtc(v, l.P("TZID")));
                            break;
                        case "RDATE":
                            if (string.Equals(l.P("VALUE"), "PERIOD", StringComparison.OrdinalIgnoreCase)) break;
                            foreach (string v in l.Value.Split(new[] { ',' })) ev.Extra.Add(ReadUtc(v, l.P("TZID")));
                            break;
                    }
                }
                catch (FormatException) { /* una línia estranya no ha d'espatllar tot el calendari */ }
            }
            return cal;
        }

        static void Finish(VEvent ev, Line end, string duration)
        {
            try
            {
                if (end != null)
                {
                    bool d; TimeZoneInfo z;
                    DateTime e = ReadDate(end.Value, end.P("TZID"), out d, out z);
                    ev.Duration = ev.AllDay ? e.Date - ev.Start.Date : ToUtc(e, z) - ToUtc(ev.Start, ev.Zone);
                }
                else if (duration != null) ev.Duration = ReadDuration(duration);
            }
            catch (FormatException) { }
            if (ev.Duration < TimeSpan.Zero) ev.Duration = TimeSpan.Zero;
            if (ev.AllDay && ev.Duration < TimeSpan.FromDays(1)) ev.Duration = TimeSpan.FromDays(1);
        }

        static IEnumerable<string> Unfold(string text)
        {
            StringBuilder cur = null;
            foreach (string l in text.Replace("\r\n", "\n").Replace('\r', '\n').Split(new[] { '\n' }))
            {
                if (l.Length > 0 && (l[0] == ' ' || l[0] == '\t')) { if (cur != null) cur.Append(l, 1, l.Length - 1); continue; }
                if (cur != null && cur.Length > 0) yield return cur.ToString();
                cur = new StringBuilder(l);
            }
            if (cur != null && cur.Length > 0) yield return cur.ToString();
        }

        static Line Split(string s)
        {
            bool q = false; int colon = -1; var cuts = new List<int>();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '"') q = !q;
                else if (!q && s[i] == ';') cuts.Add(i);
                else if (!q && s[i] == ':') { colon = i; break; }
            }
            if (colon < 1) return null;
            cuts.Add(colon);
            var l = new Line { Name = s.Substring(0, cuts[0]).Trim().ToUpperInvariant(), Value = s.Substring(colon + 1) };
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                string p = s.Substring(cuts[i] + 1, cuts[i + 1] - cuts[i] - 1);
                int eq = p.IndexOf('=');
                if (eq > 0) l.Par[p.Substring(0, eq)] = p.Substring(eq + 1).Trim(new[] { '"' });
            }
            return l;
        }

        static string Unescape(string s)
        {
            var b = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length) { i++; b.Append(s[i] == 'n' || s[i] == 'N' ? ' ' : s[i]); }
                else b.Append(s[i]);
            }
            return b.ToString();
        }

        static DateTime ReadDate(string v, string tzid, out bool allDay, out TimeZoneInfo zone)
        {
            v = v.Trim(); zone = null; allDay = false;
            if (v.Length == 8) { allDay = true; return DateTime.ParseExact(v, "yyyyMMdd", Inv); }
            if (v.EndsWith("Z", StringComparison.OrdinalIgnoreCase)) { zone = TimeZoneInfo.Utc; v = v.Substring(0, v.Length - 1); }
            else if (tzid != null) zone = Zones.Find(tzid);
            return DateTime.ParseExact(v, "yyyyMMdd'T'HHmmss", Inv);
        }

        static DateTime ReadUtc(string v, string tzid)
        {
            bool d; TimeZoneInfo z;
            DateTime t = ReadDate(v, tzid, out d, out z);
            return d ? t : ToUtc(t, z);
        }

        static TimeSpan ReadDuration(string v)
        {
            if (v.EndsWith("W")) return TimeSpan.FromDays(7 * int.Parse(v.Trim('P', '+', 'W'), Inv));
            return System.Xml.XmlConvert.ToTimeSpan(v.TrimStart(new[] { '+' }));
        }

        static Rule ReadRule(string v)
        {
            var r = new Rule();
            foreach (string part in v.Trim().Split(new[] { ';' }))
            {
                int eq = part.IndexOf('=');
                if (eq < 1) continue;
                string val = part.Substring(eq + 1).ToUpperInvariant();
                switch (part.Substring(0, eq).ToUpperInvariant())
                {
                    case "FREQ": r.Freq = val; break;
                    case "INTERVAL": r.Interval = Math.Max(1, int.Parse(val, Inv)); break;
                    case "COUNT": r.Count = int.Parse(val, Inv); break;
                    case "UNTIL":
                        bool d; TimeZoneInfo z;
                        r.Until = ReadDate(val, null, out d, out z); r.UntilDate = d; r.UntilUtc = z != null; break;
                    case "WKST": r.WeekStart = Day(val); break;
                    case "BYMONTHDAY": foreach (string x in val.Split(new[] { ',' })) r.ByMonthDay.Add(int.Parse(x, Inv)); break;
                    case "BYMONTH": foreach (string x in val.Split(new[] { ',' })) r.ByMonth.Add(int.Parse(x, Inv)); break;
                    case "BYSETPOS": foreach (string x in val.Split(new[] { ',' })) r.BySetPos.Add(int.Parse(x, Inv)); break;
                    case "BYDAY":
                        foreach (string x in val.Split(new[] { ',' }))
                        {
                            string n = x.Substring(0, x.Length - 2);
                            r.ByDay.Add(new KeyValuePair<int, DayOfWeek>(n == "" ? 0 : int.Parse(n, NumberStyles.AllowLeadingSign, Inv), Day(x.Substring(x.Length - 2))));
                        }
                        break;
                }
            }
            return r;
        }

        static DayOfWeek Day(string s)
        {
            int i = Array.IndexOf(new[] { "SU", "MO", "TU", "WE", "TH", "FR", "SA" }, s);
            if (i < 0) throw new FormatException();
            return (DayOfWeek)i;
        }

        public static DateTime ToUtc(DateTime wall, TimeZoneInfo z)
        {
            wall = DateTime.SpecifyKind(wall, DateTimeKind.Unspecified);
            if (z == null) z = TimeZoneInfo.Local;
            if (z.IsInvalidTime(wall)) wall = wall.AddHours(1); // l'hora que no existeix el dia del canvi
            return TimeZoneInfo.ConvertTimeToUtc(wall, z);
        }

        static DateTime Local(DateTime utc)
        {
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZoneInfo.Local), DateTimeKind.Unspecified);
        }

        /// <summary>Totes les aparicions que toquen l'interval [from, to), en hora local.</summary>
        public List<Occ> Between(DateTime from, DateTime to)
        {
            var res = new List<Occ>();
            var replaced = new HashSet<string>();
            foreach (VEvent e in Events)
                if (e.RecurrenceUtc.HasValue) replaced.Add(e.Uid + "|" + e.RecurrenceUtc.Value.Ticks);
            foreach (VEvent e in Events)
            {
                if (e.Status == "CANCELLED") continue;
                var starts = new List<DateTime>();
                if (e.Rule != null && !e.RecurrenceUtc.HasValue) starts.AddRange(Recur.Expand(e, to.AddDays(2)));
                else starts.Add(e.Start);
                var seen = new HashSet<long>();
                var keys = new List<KeyValuePair<DateTime, DateTime>>(); // clau UTC (o data), inici local
                foreach (DateTime s in starts) keys.Add(new KeyValuePair<DateTime, DateTime>(e.AllDay ? s : ToUtc(s, e.Zone), s));
                foreach (DateTime x in e.Extra) keys.Add(new KeyValuePair<DateTime, DateTime>(x, x));
                foreach (KeyValuePair<DateTime, DateTime> k in keys)
                {
                    if (!seen.Add(k.Key.Ticks)) continue;
                    if (!e.RecurrenceUtc.HasValue && (Excluded(e, k.Key) || replaced.Contains(e.Uid + "|" + k.Key.Ticks))) continue;
                    DateTime a = e.AllDay ? k.Key.Date : Local(k.Key);
                    DateTime b = e.AllDay ? a + e.Duration : Local(k.Key + e.Duration);
                    if (a >= to || (b <= from && !(a == b && a >= from))) continue;
                    res.Add(new Occ { Start = a, End = b, AllDay = e.AllDay, Title = e.Title == "" ? "(sense títol)" : e.Title, Sub = e.Location, Category = e.Category, Link = e.Url });
                }
            }
            return res;
        }

        static bool Excluded(VEvent e, DateTime key)
        {
            foreach (DateTime x in e.ExUtc) if (x.Ticks == key.Ticks) return true;
            return false;
        }
    }

    static class Recur
    {
        public static List<DateTime> Expand(VEvent e, DateTime limit)
        {
            Rule r = e.Rule; DateTime s = e.Start; TimeSpan tod = s.TimeOfDay;
            var res = new List<DateTime>();
            DateTime? until = r.Until;
            if (until.HasValue && r.UntilUtc && !e.AllDay)
                until = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(until.Value, DateTimeKind.Utc), e.Zone ?? TimeZoneInfo.Local);
            int n = 0; bool first = true;
            for (int k = 0; k < 40000; k++)
            {
                List<DateTime> c; DateTime period;
                try { c = Period(r, s.Date, k, out period); }
                catch (ArgumentOutOfRangeException) { break; }
                if (c == null) { if (first) res.Add(s); break; } // freqüència no admesa: només el primer dia
                if (period > limit) break;
                c.Sort();
                if (r.BySetPos.Count > 0)
                {
                    var pick = new List<DateTime>();
                    foreach (int p in r.BySetPos)
                    {
                        int i = p > 0 ? p - 1 : c.Count + p;
                        if (i >= 0 && i < c.Count && !pick.Contains(c[i])) pick.Add(c[i]);
                    }
                    pick.Sort(); c = pick;
                }
                // L'RFC diu que el DTSTART sempre és la primera aparició
                if (first) { first = false; if (!c.Contains(s.Date)) { c.RemoveAll(delegate(DateTime d) { return d < s.Date; }); c.Insert(0, s.Date); } }
                foreach (DateTime d in c)
                {
                    if (d < s.Date) continue;
                    DateTime t = d + tod;
                    if (until.HasValue && (r.UntilDate || e.AllDay ? d > until.Value.Date : t > until.Value)) return res;
                    if (t > limit) return res;
                    res.Add(t);
                    if (r.Count > 0 && ++n >= r.Count) return res;
                }
            }
            return res;
        }

        static List<DateTime> Period(Rule r, DateTime s, int k, out DateTime period)
        {
            var c = new List<DateTime>(); int step = k * r.Interval;
            switch (r.Freq)
            {
                case "DAILY":
                    period = s.AddDays(step);
                    if (InMonth(r, period) && InMonthDay(r, period) && InWeek(r, period)) c.Add(period);
                    return c;
                case "WEEKLY":
                    period = s.AddDays(-(((int)s.DayOfWeek - (int)r.WeekStart + 7) % 7)).AddDays(7 * step);
                    for (int i = 0; i < 7; i++)
                    {
                        DateTime d = period.AddDays(i);
                        if (InMonth(r, d) && (r.ByDay.Count == 0 ? d.DayOfWeek == s.DayOfWeek : InWeek(r, d))) c.Add(d);
                    }
                    return c;
                case "MONTHLY":
                    period = new DateTime(s.Year, s.Month, 1).AddMonths(step);
                    if (InMonth(r, period)) Span(r, s, period, period.AddMonths(1), c);
                    return c;
                case "YEARLY":
                    period = new DateTime(s.Year, 1, 1).AddYears(step);
                    if (r.ByMonth.Count == 0 && r.ByDay.Count > 0 && r.ByMonthDay.Count == 0) { Span(r, s, period, period.AddYears(1), c); return c; }
                    foreach (int m in r.ByMonth.Count > 0 ? r.ByMonth : new List<int> { s.Month })
                    {
                        DateTime a = new DateTime(period.Year, m, 1);
                        Span(r, s, a, a.AddMonths(1), c);
                    }
                    return c;
            }
            period = s; return null;
        }

        static void Span(Rule r, DateTime s, DateTime a, DateTime b, List<DateTime> c)
        {
            for (DateTime d = a; d < b; d = d.AddDays(1))
            {
                if (r.ByDay.Count == 0 && r.ByMonthDay.Count == 0) { if (d.Day == s.Day) c.Add(d); continue; }
                if (!InMonthDay(r, d)) continue;
                if (r.ByDay.Count == 0) { c.Add(d); continue; }
                int pos = (d - a).Days / 7 + 1, neg = -((b - d).Days - 1) / 7 - 1;
                foreach (KeyValuePair<int, DayOfWeek> x in r.ByDay)
                    if (x.Value == d.DayOfWeek && (x.Key == 0 || x.Key == pos || x.Key == neg)) { c.Add(d); break; }
            }
        }

        static bool InMonth(Rule r, DateTime d) { return r.ByMonth.Count == 0 || r.ByMonth.Contains(d.Month); }
        static bool InMonthDay(Rule r, DateTime d)
        {
            return r.ByMonthDay.Count == 0 || r.ByMonthDay.Contains(d.Day) || r.ByMonthDay.Contains(d.Day - DateTime.DaysInMonth(d.Year, d.Month) - 1);
        }
        static bool InWeek(Rule r, DateTime d)
        {
            if (r.ByDay.Count == 0) return true;
            foreach (KeyValuePair<int, DayOfWeek> x in r.ByDay) if (x.Value == d.DayOfWeek) return true;
            return false;
        }
    }

    /// <summary>Google dóna zones "Europe/Madrid"; Windows les anomena d'una altra manera.</summary>
    static class Zones
    {
        static readonly Dictionary<string, string> Map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, TimeZoneInfo> Cache = new Dictionary<string, TimeZoneInfo>(StringComparer.OrdinalIgnoreCase);

        static Zones()
        {
            string[] t = {
                "Romance Standard Time=Europe/Madrid,Europe/Paris,Europe/Brussels,Europe/Copenhagen,Africa/Ceuta,Europe/Andorra",
                "W. Europe Standard Time=Europe/Berlin,Europe/Rome,Europe/Amsterdam,Europe/Vienna,Europe/Zurich,Europe/Stockholm,Europe/Oslo,Europe/Luxembourg,Europe/Monaco,Europe/Malta,Europe/Vaduz",
                "Central Europe Standard Time=Europe/Budapest,Europe/Prague,Europe/Belgrade,Europe/Bratislava,Europe/Ljubljana",
                "Central European Standard Time=Europe/Warsaw,Europe/Zagreb,Europe/Sarajevo,Europe/Skopje",
                "GMT Standard Time=Europe/London,Europe/Lisbon,Europe/Dublin,Atlantic/Canary,Atlantic/Madeira,Atlantic/Faroe",
                "Greenwich Standard Time=Atlantic/Reykjavik,Africa/Abidjan,Africa/Accra,Africa/Dakar",
                "Morocco Standard Time=Africa/Casablanca", "W. Central Africa Standard Time=Africa/Lagos,Africa/Algiers,Africa/Tunis",
                "GTB Standard Time=Europe/Athens,Europe/Bucharest", "FLE Standard Time=Europe/Helsinki,Europe/Kiev,Europe/Kyiv,Europe/Riga,Europe/Sofia,Europe/Tallinn,Europe/Vilnius",
                "Turkey Standard Time=Europe/Istanbul", "Russian Standard Time=Europe/Moscow", "Egypt Standard Time=Africa/Cairo",
                "South Africa Standard Time=Africa/Johannesburg", "Israel Standard Time=Asia/Jerusalem", "Arabian Standard Time=Asia/Dubai",
                "India Standard Time=Asia/Kolkata,Asia/Calcutta", "SE Asia Standard Time=Asia/Bangkok,Asia/Jakarta,Asia/Ho_Chi_Minh",
                "China Standard Time=Asia/Shanghai,Asia/Hong_Kong", "Singapore Standard Time=Asia/Singapore,Asia/Manila", "Taipei Standard Time=Asia/Taipei",
                "Tokyo Standard Time=Asia/Tokyo", "Korea Standard Time=Asia/Seoul", "AUS Eastern Standard Time=Australia/Sydney,Australia/Melbourne",
                "New Zealand Standard Time=Pacific/Auckland", "Eastern Standard Time=America/New_York,America/Toronto,America/Detroit",
                "Central Standard Time=America/Chicago,America/Winnipeg", "Mountain Standard Time=America/Denver,America/Edmonton", "US Mountain Standard Time=America/Phoenix",
                "Pacific Standard Time=America/Los_Angeles,America/Vancouver", "Alaskan Standard Time=America/Anchorage", "Hawaiian Standard Time=Pacific/Honolulu",
                "Central Standard Time (Mexico)=America/Mexico_City", "SA Pacific Standard Time=America/Bogota,America/Lima", "Venezuela Standard Time=America/Caracas",
                "Argentina Standard Time=America/Argentina/Buenos_Aires,America/Buenos_Aires", "Pacific SA Standard Time=America/Santiago", "E. South America Standard Time=America/Sao_Paulo",
                "UTC=Etc/UTC,Etc/GMT,GMT,UTC,Z" };
            foreach (string row in t)
            {
                int eq = row.IndexOf('=');
                foreach (string iana in row.Substring(eq + 1).Split(new[] { ',' })) Map[iana] = row.Substring(0, eq);
            }
        }

        public static TimeZoneInfo Find(string id)
        {
            lock (Cache)
            {
                TimeZoneInfo z;
                if (Cache.TryGetValue(id, out z)) return z;
                string win;
                z = Try(id);
                if (z == null && Map.TryGetValue(id, out win)) z = Try(win);
                Cache[id] = z; // null = es tracta com a hora local
                return z;
            }
        }

        public static string WindowsName(string iana) { string w; return Map.TryGetValue(iana, out w) ? w : null; }

        static TimeZoneInfo Try(string id)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception) { return null; }
        }
    }
}
