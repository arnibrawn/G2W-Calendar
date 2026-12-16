// Configuració, descàrrega i còpia local. Els enllaços, el permís de Google i les còpies es guarden xifrats amb el teu usuari de Windows.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;

namespace CalendariBarra
{
    public class Source
    {
        public string Key, Url = "", Error;
        public Calendar Cal;
        public bool IsMoodle { get { return Key == "moodle"; } }
        public bool IsGoogle { get { return Key == "google"; } }
    }

    /// <summary>Un error de xarxa amb un text per a l'usuari, que no porta mai l'enllaç ni cap dada.</summary>
    public class UserIOException : IOException { public UserIOException(string m) : base(m) { } }

    public class Store
    {
        public static string Folder = Install.DataFolder(Install.Local, Install.Test);

        public readonly List<Source> Sources = new List<Source> {
            new Source { Key = "google" }, new Source { Key = "moodle" }, new Source { Key = "extra" } };
        public DateTime LastOk = DateTime.MinValue;

        /// <summary>La connexió amb Google. Si hi és, substitueix l'enllaç iCal de Google (que es conserva).</summary>
        public readonly GoogleAccount Google = new GoogleAccount(Folder);
        public readonly GoogleCal GCal = new GoogleCal();
        /// <summary>Canvia cada cop que es connecta o desconnecta: les respostes d'abans es descarten.</summary>
        public int GoogleEpoch;

        public bool Configured { get { if (Google.Connected) return true; foreach (Source s in Sources) if (s.Url != "") return true; return false; } }

        /// <summary>La font es fa servir: té enllaç, o és Google i està connectat.</summary>
        public bool Active(Source s) { return s.Url != "" || (s.IsGoogle && Google.Connected); }

        /// <summary>Cal baixar-la per iCal: el de Google no, si està connectat per l'API.</summary>
        public bool UsesIcal(Source s) { return s.Url != "" && !(s.IsGoogle && Google.Connected); }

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
            Google.Load();
            if (Google.Connected)
            {
                GCal.Load(Read(GoogleCal.CacheFile));
                string f = Path.Combine(Folder, GoogleCal.CacheFile);
                if (File.Exists(f) && File.GetLastWriteTime(f) > LastOk) LastOk = File.GetLastWriteTime(f);
            }
        }

        /// <summary>Hi posa el que ha baixat de Google i ho desa a la còpia local. <paramref name="since"/>: GCal.Version de quan es va començar a baixar.</summary>
        public void MergeGoogle(DateTime a, DateTime b, List<Dictionary<string, object>> items, string account, int since)
        {
            GCal.Merge(a, b, items, since);
            if (!string.IsNullOrEmpty(account)) { GCal.Account = account; Google.SetAccount(account); }
            try { Write(GoogleCal.CacheFile, GCal.Save()); } catch (Exception) { } // sense còpia, però es veu igual
        }

        /// <summary>
        /// Hi posa l'esdeveniment que Google acaba de crear i desa la còpia local.
        /// Si mentrestant s'ha connectat o desconnectat un compte (<paramref name="epoch"/> ja no és GoogleEpoch), no el toca.
        /// Retorna el dia (hora local) on comença, o null.
        /// </summary>
        public DateTime? AddGoogle(Dictionary<string, object> item, int epoch)
        {
            if (epoch != GoogleEpoch || !Google.Connected) return null;
            GEvent e = GCal.Add(item);
            if (e == null) return null;
            try { Write(GoogleCal.CacheFile, GCal.Save()); } catch (Exception) { } // sense còpia, però es veu igual
            return e.AllDay ? e.Start.Date : GEvent.Local(e.Start).Date;
        }

        /// <summary>
        /// Google confirma que l'esdeveniment ja no hi és: el treu i desa la còpia local.
        /// Si mentrestant s'ha connectat o desconnectat un compte, no el toca.
        /// </summary>
        public void RemoveGoogle(string id, int epoch)
        {
            if (epoch != GoogleEpoch || !Google.Connected) return;
            GCal.Remove(id);
            try { Write(GoogleCal.CacheFile, GCal.Save()); } catch (Exception) { } // sense còpia, però es veu igual
        }

        /// <summary>Després de connectar: comença de zero, per no barrejar comptes.</summary>
        public void GoogleConnected(TokenSet t)
        {
            Google.Accept(t);
            GoogleEpoch++;
            GCal.Clear(); Delete(GoogleCal.CacheFile);
            Sources[0].Error = null;
        }

        /// <summary>Esborra el permís i la còpia local. Retorna el refresh token per si s'ha de revocar.</summary>
        public string DisconnectGoogle()
        {
            string token = Google.Forget();
            GoogleEpoch++;
            GCal.Clear(); Delete(GoogleCal.CacheFile);
            Sources[0].Error = null;
            return token;
        }

        public void SetUrl(Source s, string url)
        {
            url = Normalize(url);
            if (url == s.Url) return;
            s.Url = url; s.Cal = null;
            if (!(s.IsGoogle && Google.Connected)) s.Error = null;
            Delete(s.Key + ".cau");
            if (url == "") Delete(s.Key + ".url"); else Write(s.Key + ".url", url);
        }

        public static string Normalize(string url)
        {
            url = (url ?? "").Trim();
            if (url.StartsWith("webcal://", StringComparison.OrdinalIgnoreCase)) url = "https://" + url.Substring(9);
            return url;
        }

        /// <summary>Com a molt, tantes redireccions seguides.</summary>
        public const int MaxRedirects = 5;
        /// <summary>Mida màxima d'un calendari, un cop descomprimit.</summary>
        public const int MaxBytes = 20 * 1024 * 1024;
        public const string TooBig = "El calendari és massa gran (més de 20 MB)";

        /// <summary>Només https; http només cap a aquest mateix ordinador (i no s'hi pot arribar redirigit des de fora).</summary>
        static bool Allowed(Uri u, Uri from)
        {
            if (u.Scheme == Uri.UriSchemeHttps) return true;
            return u.Scheme == Uri.UriSchemeHttp && u.IsLoopback && (from == null || from.IsLoopback);
        }

        /// <summary>
        /// Baixa un calendari. Llança una excepció amb un text que l'usuari pot entendre, que mai no porta l'enllaç.
        /// Les redireccions se segueixen a mà: com a molt MaxRedirects, i només cap a https.
        /// </summary>
        public static string Download(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || !Allowed(u, null))
                throw new FormatException("L'enllaç ha de començar per https://");
            if (u.Host == "calendar.google.com" && u.AbsolutePath.IndexOf("/ical/", StringComparison.Ordinal) < 0)
                throw new FormatException("Aquest enllaç no és el d'iCal: ha d'acabar en .ics");
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                for (int hops = 0; ; hops++)
                {
                    var rq = (HttpWebRequest)WebRequest.Create(u);
                    rq.Timeout = 25000; rq.ReadWriteTimeout = 25000;
                    rq.UserAgent = "CalendariBarra/1.0"; rq.AllowAutoRedirect = false;
                    rq.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                    rq.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
                    using (var rs = (HttpWebResponse)rq.GetResponse())
                    {
                        int code = (int)rs.StatusCode;
                        if (code < 300 || code > 399) return ReadLimited(rs.GetResponseStream(), MaxBytes, TooBig);
                        if (code != 301 && code != 302 && code != 303 && code != 307 && code != 308)
                            throw new UserIOException("El servidor ha respost amb un error (" + code + ")");
                        Uri next;
                        string loc = rs.Headers[HttpResponseHeader.Location];
                        if (string.IsNullOrEmpty(loc) || !Uri.TryCreate(u, loc, out next))
                            throw new UserIOException("El servidor ha redirigit l'enllaç a una adreça que no és vàlida");
                        if (!Allowed(next, u)) throw new UserIOException("El servidor ha redirigit l'enllaç a una adreça que no és https");
                        if (hops + 1 > MaxRedirects) throw new UserIOException("El servidor ha redirigit l'enllaç massa vegades");
                        u = next;
                    }
                }
            }
            catch (WebException ex)
            {
                var h = ex.Response as HttpWebResponse;
                if (h == null) throw new IOException(G.Offline);
                int code = (int)h.StatusCode; h.Close();
                throw new IOException(code == 404 || code == 403 || code == 401 ? "L'enllaç ja no és vàlid" : "El servidor ha respost amb un error (" + code + ")");
            }
            catch (UserIOException) { throw; }
            catch (IOException) { throw new IOException(G.Offline); } // la connexió s'ha tallat a mitja resposta
            catch (Exception) { throw new IOException("No s'ha pogut baixar el calendari"); } // sense el text original, que podria portar l'enllaç
        }

        /// <summary>Llegeix com a molt <paramref name="max"/> bytes en UTF-8. Si n'hi ha més, IOException amb <paramref name="tooBig"/>.</summary>
        public static string ReadLimited(Stream s, int max, string tooBig)
        {
            using (var ms = new MemoryStream())
            {
                var buf = new byte[81920];
                int n;
                while ((n = s.Read(buf, 0, buf.Length)) > 0)
                {
                    if (ms.Length + n > max) throw new UserIOException(tooBig);
                    ms.Write(buf, 0, n);
                }
                ms.Position = 0;
                using (var r = new StreamReader(ms, Encoding.UTF8)) return r.ReadToEnd();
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
                try { Write(key + ".cau", text); } catch (Exception) { } // sense còpia, però es veu igual (i l'error de fitxer porta camins personals)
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
                List<Occ> got;
                if (s.IsGoogle && Google.Connected) got = GCal.Between(from, to); // en lloc de l'iCal: res duplicat
                else if (s.Cal != null) got = s.Cal.Between(from, s.IsMoodle ? to.AddDays(1) : to);
                else continue;
                foreach (Occ o in got)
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
            string name = Google.Connected ? Google.Account : Sources[0].Cal != null ? Sources[0].Cal.Name : null;
            return name != null && name.IndexOf('@') > 0 && !name.EndsWith("calendar.google.com") ? "?authuser=" + Uri.EscapeDataString(name.Trim()) : "";
        }

        /// <summary>L'enllaç que s'obre en clicar un esdeveniment. Els de Google porten el compte connectat; els altres, tal qual.</summary>
        public string LinkFor(Occ o) { return LinkFor(o, Google.Connected, Google.Account); }

        public static string LinkFor(Occ o, bool googleConnected, string account)
        {
            // Només els de l'API de Google (font 0 i amb id); el Moodle i el tercer calendari no
            if (o.Source == 0 && o.Id != null && googleConnected) return WithAuthUser(o.Link, account);
            return o.Link;
        }

        /// <summary>
        /// Afegeix authuser=compte a un enllaç de Google perquè s'obri amb el compte correcte.
        /// Conserva els paràmetres i el fragment que ja tingui; si ja porta authuser o no se sap el compte, no el toca.
        /// </summary>
        public static string WithAuthUser(string link, string account)
        {
            if (string.IsNullOrEmpty(link) || string.IsNullOrEmpty(account)) return link;
            account = account.Trim();
            if (account.IndexOf('@') <= 0 || account.EndsWith("calendar.google.com", StringComparison.OrdinalIgnoreCase)) return link;
            Uri u;
            if (!Uri.TryCreate(link, UriKind.Absolute, out u) || u.Scheme != Uri.UriSchemeHttps) return link;
            string host = u.Host.ToLowerInvariant();
            if (host != "google.com" && !host.EndsWith(".google.com", StringComparison.Ordinal)) return link;
            int hash = link.IndexOf('#');
            string main = hash < 0 ? link : link.Substring(0, hash), frag = hash < 0 ? "" : link.Substring(hash);
            int q = main.IndexOf('?');
            if (q >= 0)
                foreach (string p in main.Substring(q + 1).Split('&'))
                    if (p.Equals("authuser", StringComparison.OrdinalIgnoreCase) || p.StartsWith("authuser=", StringComparison.OrdinalIgnoreCase)) return link;
            string sep = q < 0 ? "?" : main.EndsWith("?") || main.EndsWith("&") ? "" : "&";
            return main + sep + "authuser=" + Uri.EscapeDataString(account) + frag;
        }

        static string Read(string name) { return Vault.Read(Folder, name); }
        static void Write(string name, string text) { Vault.Write(Folder, name, text); }
        static void Delete(string name) { Vault.Delete(Folder, name); }
    }
}
