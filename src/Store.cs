// Configuració, descàrrega i còpia local. Els enllaços i la còpia es guarden xifrats amb el teu usuari de Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace CalendariBarra
{
    public class Source
    {
        public string Key, Url = "", Error;
        public Calendar Cal;
        public bool IsMoodle { get { return Key == "moodle"; } }
    }

    public class Store
    {
        public static string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CalendariBarra");
        static readonly byte[] Salt = Encoding.UTF8.GetBytes("CalendariBarra/1");

        public readonly List<Source> Sources = new List<Source> {
            new Source { Key = "google" }, new Source { Key = "moodle" }, new Source { Key = "extra" } };
        public DateTime LastOk = DateTime.MinValue;

        public bool Configured { get { foreach (Source s in Sources) if (s.Url != "") return true; return false; } }

        public void Load()
        {
            foreach (Source s in Sources)
            {
                s.Url = Read(s.Key + ".url") ?? "";
                if (s.Url == "") continue;
                string f = Path.Combine(Folder, s.Key + ".cau"), text = Read(s.Key + ".cau");
                if (text == null) continue;
                try
                {
                    s.Cal = Calendar.Parse(text);
                    DateTime t = File.GetLastWriteTime(f);
                    if (t > LastOk) LastOk = t;
                }
                catch (FormatException) { }
            }
        }

        public void SetUrl(Source s, string url)
        {
            url = Normalize(url);
            if (url == s.Url) return;
            s.Url = url; s.Cal = null; s.Error = null;
            Delete(s.Key + ".cau");
            if (url == "") Delete(s.Key + ".url"); else Write(s.Key + ".url", url);
        }

        public static string Normalize(string url)
        {
            url = (url ?? "").Trim();
            if (url.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) url = "https://" + url.Substring(9);
            return url;
        }

        /// <summary>Baixa un calendari. Llança una excepció amb un text que l'usuari pot entendre.</summary>
        public static string Download(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || !(u.Scheme == "https" || (u.Scheme == "http" && u.IsLoopback)))
                throw new FormatException("L'enllaç ha de començar per https://");
            if (u.Host == "calendar.google.com" && u.AbsolutePath.IndexOf("/ical/", StringComparison.Ordinal) < 0)
                throw new FormatException("Aquest enllaç no és el d'iCal: ha d'acabar en .ics");
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var rq = (HttpWebRequest)WebRequest.Create(u);
                rq.Timeout = 25000; rq.ReadWriteTimeout = 25000;
                rq.UserAgent = "CalendariBarra/1.0";
                rq.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                rq.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                using (WebResponse rs = rq.GetResponse())
                using (var r = new StreamReader(rs.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
            }
            catch (WebException ex)
            {
                var h = ex.Response as HttpWebResponse;
                if (h == null) throw new IOException("No hi ha connexió");
                int code = (int)h.StatusCode; h.Close();
                throw new IOException(code == 404 || code == 403 || code == 401 ? "L'enllaç ja no és vàlid" : "El servidor ha respost amb un error (" + code + ")");
            }
        }

        /// <summary>Es crida des d'un fil secundari; si falla, es conserva l'última còpia bona.</summary>
        public static Calendar Fetch(string key, string url, out string error)
        {
            error = null;
            try
            {
                string text = Download(url);
                Calendar c = Calendar.Parse(text);
                Write(key + ".cau", text);
                return c;
            }
            catch (FormatException ex) { error = ex.Message; }
            catch (IOException ex) { error = ex.Message; }
            catch (Exception) { error = "No s'ha pogut llegir"; }
            return null;
        }

        public List<Occ> Between(DateTime from, DateTime to)
        {
            var res = new List<Occ>();
            for (int i = 0; i < Sources.Count; i++)
            {
                Source s = Sources[i];
                if (s.Cal == null) continue;
                foreach (Occ o in s.Cal.Between(from, s.IsMoodle ? to.AddDays(1) : to))
                {
                    o.Source = i;
                    if (s.IsMoodle) Moodle(o, s);
                    if (o.Start < to) res.Add(o);
                }
            }
            res.Sort(delegate(Occ a, Occ b)
            {
                int c = a.Start.Date.CompareTo(b.Start.Date);
                if (c == 0) c = b.AllDay.CompareTo(a.AllDay);
                if (c == 0) c = a.Start.CompareTo(b.Start);
                return c != 0 ? c : string.Compare(a.Title, b.Title, StringComparison.CurrentCulture);
            });
            return res;
        }

        static void Moodle(Occ o, Source s)
        {
            foreach (string p in new[] { "Venciment de ", "Venciment: " })
                if (o.Title.StartsWith(p, StringComparison.OrdinalIgnoreCase)) { o.Title = o.Title.Substring(p.Length); break; }
            if (o.Sub == "") o.Sub = o.Category; // l'assignatura
            o.Deadline = o.Start == o.End;
            int cut = s.Url.IndexOf("/calendar/", StringComparison.OrdinalIgnoreCase);
            if (cut > 0)
            {
                long unix = (long)(Calendar.ToUtc(o.Start, null) - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                o.Link = s.Url.Substring(0, cut) + "/calendar/view.php?view=day&time=" + unix;
            }
            // Una entrega "dijous a les 00:00" s'ha de fer dimecres: es mostra dimecres a les 24:00
            if (o.Deadline && o.Start.TimeOfDay == TimeSpan.Zero) { o.Start = o.Start.AddSeconds(-1); o.End = o.Start; }
        }

        /// <summary>El calendari principal de Google es diu com el correu: serveix per obrir el compte correcte.</summary>
        public string GoogleUser()
        {
            Calendar c = Sources[0].Cal;
            return c != null && c.Name.IndexOf('@') > 0 && !c.Name.EndsWith("calendar.google.com") ? "?authuser=" + Uri.EscapeDataString(c.Name.Trim()) : "";
        }

        static string Read(string name)
        {
            try
            {
                string f = Path.Combine(Folder, name);
                return File.Exists(f) ? Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(f), Salt, DataProtectionScope.CurrentUser)) : null;
            }
            catch (Exception) { return null; }
        }

        static void Write(string name, string text)
        {
            Directory.CreateDirectory(Folder);
            string f = Path.Combine(Folder, name), tmp = f + ".tmp";
            File.WriteAllBytes(tmp, ProtectedData.Protect(Encoding.UTF8.GetBytes(text), Salt, DataProtectionScope.CurrentUser));
            if (File.Exists(f)) File.Delete(f);
            File.Move(tmp, f);
        }

        static void Delete(string name) { string f = Path.Combine(Folder, name); if (File.Exists(f)) File.Delete(f); }
    }
}
