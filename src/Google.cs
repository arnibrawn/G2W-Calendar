// Connexió amb Google: OAuth 2.0 per a apps d'escriptori (RFC 8252) amb PKCE (RFC 7636).
// Les adreces de Google són fixes i sempre https. Cap clau, codi ni token surt mai en textos d'error.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace TaskbarCal
{
    /// <summary>Lectura i escriptura de JSON amb el serialitzador de .NET.</summary>
    public static class Json
    {
        static JavaScriptSerializer Ser() { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 64 }; }

        /// <summary>Un objecte JSON. Si no ho és, FormatException (sense copiar-ne el contingut).</summary>
        public static Dictionary<string, object> Obj(string text)
        {
            object o;
            try { o = Ser().DeserializeObject(text ?? ""); }
            catch (Exception) { throw new FormatException("No és un JSON vàlid."); }
            var d = o as Dictionary<string, object>;
            if (d == null) throw new FormatException("No és un JSON vàlid.");
            return d;
        }

        public static string Write(object o) { return Ser().Serialize(o); }

        public static string Str(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v as string : null; }
        public static Dictionary<string, object> Sub(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v as Dictionary<string, object> : null; }
        public static IList Arr(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v as IList : null; }
        public static long Num(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); } catch (Exception) { return 0; }
        }
    }

    /// <summary>Fitxers xifrats amb l'usuari de Windows (DPAPI).</summary>
    public static class Vault
    {
        // No s'ha de canviar mai, tot i que l'app ara es diu TaskbarCal: és la sal amb què s'han xifrat les dades
        // que ja hi ha a cada ordinador. Amb una altra, aquests fitxers ja no es podrien llegir. Ho comprova una prova.
        static readonly byte[] Salt = Encoding.UTF8.GetBytes("CalendariBarra/1");

        public static string Read(string folder, string name)
        {
            try
            {
                string f = Path.Combine(folder, name), text;
                return File.Exists(f) && TryDecrypt(File.ReadAllBytes(f), out text) ? text : null;
            }
            catch (Exception) { return null; }
        }

        /// <summary>Desxifra el contingut d'un fitxer. Si no és d'aquest usuari de Windows o està malmès, false.</summary>
        public static bool TryDecrypt(byte[] raw, out string text)
        {
            try { text = Encoding.UTF8.GetString(ProtectedData.Unprotect(raw, Salt, DataProtectionScope.CurrentUser)); return true; }
            catch (Exception) { text = null; return false; }
        }

        public static void Write(string folder, string name, string text)
        {
            Directory.CreateDirectory(folder);
            string f = Path.Combine(folder, name), tmp = f + ".tmp";
            File.WriteAllBytes(tmp, ProtectedData.Protect(Encoding.UTF8.GetBytes(text), Salt, DataProtectionScope.CurrentUser));
            if (File.Exists(f)) File.Delete(f);
            File.Move(tmp, f);
        }

        public static void Delete(string folder, string name) { string f = Path.Combine(folder, name); if (File.Exists(f)) File.Delete(f); }
    }

    /// <summary>Adreces i permís de Google. Fixos al codi.</summary>
    public static class G
    {
        public const string AuthUrl = "https://accounts.google.com/o/oauth2/v2/auth";
        public const string TokenUrl = "https://oauth2.googleapis.com/token";
        public const string RevokeUrl = "https://oauth2.googleapis.com/revoke";
        public const string EventsUrl = "https://www.googleapis.com/calendar/v3/calendars/primary/events";
        public const string Scope = "https://www.googleapis.com/auth/calendar.events.owned";
        public const string Reconnect = "Cal tornar a connectar Google";
        public const string Offline = "No hi ha connexió";
        /// <summary>"TaskbarCal/1.2.0": el nom i la versió de l'app (la d'AssemblyVersion, a App.cs).</summary>
        public static readonly string UserAgent = Install.Name + "/" + App.Version;
        static readonly string[] Hosts = { "oauth2.googleapis.com", "www.googleapis.com" };

        /// <summary>Només es parla amb Google, i sempre per https.</summary>
        public static bool Allowed(string url)
        {
            Uri u;
            return Uri.TryCreate(url, UriKind.Absolute, out u) && u.Scheme == Uri.UriSchemeHttps && u.IsDefaultPort && Array.IndexOf(Hosts, u.Host.ToLowerInvariant()) >= 0;
        }

        public static string Form(params string[] kv)
        {
            var b = new StringBuilder();
            for (int i = 0; i + 1 < kv.Length; i += 2)
            {
                if (b.Length > 0) b.Append('&');
                b.Append(Uri.EscapeDataString(kv[i])).Append('=').Append(Uri.EscapeDataString(kv[i + 1] ?? ""));
            }
            return b.ToString();
        }

        public static string Rfc3339(DateTime utc) { return utc.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture); }
    }

    /// <summary>El permís ja no val (caducat, revocat o sense el permís necessari): cal tornar a connectar.</summary>
    public class GoogleAuthException : Exception
    {
        public GoogleAuthException() : base(G.Reconnect) { }
    }

    /// <summary>El client OAuth registrat a Google Cloud (tipus "Aplicació d'escriptori"). Només se'n desa l'id i el secret.</summary>
    public class GoogleClient
    {
        public string Id, Secret;
        static readonly Regex IdForm = new Regex(@"^[0-9]{6,30}-[0-9a-z]{8,64}\.apps\.googleusercontent\.com$");

        /// <summary>Valida el JSON que es baixa de Google Cloud. Llança FormatException amb un text per a l'usuari.</summary>
        public static GoogleClient Parse(string json)
        {
            Dictionary<string, object> d;
            try { d = Json.Obj(json); }
            catch (FormatException) { throw new FormatException("El fitxer no és un JSON vàlid."); }
            Dictionary<string, object> c = Json.Sub(d, "installed");
            if (c == null)
            {
                if (Json.Sub(d, "web") != null) throw new FormatException("Aquest client és de tipus «Aplicació web». Cal un client de tipus «Aplicació d'escriptori».");
                throw new FormatException("No és el fitxer JSON d'un client OAuth de Google.");
            }
            string id = (Json.Str(c, "client_id") ?? "").Trim(), secret = (Json.Str(c, "client_secret") ?? "").Trim();
            if (!IdForm.IsMatch(id)) throw new FormatException("El fitxer no té un identificador de client de Google vàlid.");
            if (secret.Length < 8 || secret.Length > 200 || Regex.IsMatch(secret, @"[^A-Za-z0-9_\-]"))
                throw new FormatException("El fitxer no té un secret de client vàlid.");
            return new GoogleClient { Id = id, Secret = secret };
        }

        public string Save()
        {
            var d = new Dictionary<string, object>();
            d["client_id"] = Id; d["client_secret"] = Secret;
            return Json.Write(new Dictionary<string, object> { { "installed", d } });
        }
    }

    /// <summary>PKCE (RFC 7636), mètode S256.</summary>
    public static class Pkce
    {
        public static string Random(int bytes)
        {
            var b = new byte[bytes];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
            return B64Url(b);
        }

        /// <summary>43 caràcters: el mínim de l'RFC, amb 256 bits d'atzar.</summary>
        public static string Verifier() { return Random(32); }

        public static string Challenge(string verifier)
        {
            using (var sha = SHA256.Create()) return B64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
        }

        public static string B64Url(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }
    }

    public enum Reply { Ignore, Code, Denied, BadState, Failed }

    /// <summary>Tokens d'una resposta de Google. L'access token només viu a la memòria.</summary>
    public class TokenSet
    {
        public string Access, Refresh, Scope;
        public DateTime ExpiresUtc;

        public static bool HasScope(string scope)
        {
            foreach (string s in (scope ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) if (s == G.Scope) return true;
            return false;
        }

        /// <summary>Llegeix la resposta de l'adreça de tokens. FormatException si no és el que s'esperava.</summary>
        public static TokenSet Parse(string body, DateTime nowUtc)
        {
            Dictionary<string, object> d = Json.Obj(body);
            var t = new TokenSet { Access = Json.Str(d, "access_token"), Refresh = Json.Str(d, "refresh_token"), Scope = Json.Str(d, "scope") };
            if (string.IsNullOrEmpty(t.Access)) throw new FormatException("Google no ha donat accés.");
            long s = Json.Num(d, "expires_in");
            t.ExpiresUtc = nowUtc.AddSeconds(s > 0 ? s : 3600);
            return t;
        }
    }

    public class HttpReply { public int Status; public string Body = ""; }

    /// <summary>Una petició HTTP. Es pot substituir a les proves.</summary>
    public delegate HttpReply HttpSend(string method, string url, string form, string bearer);

    /// <summary>Una petició a l'API que pot portar If-Match (l'etag que ha de tenir l'esdeveniment). Es pot substituir a les proves.</summary>
    public delegate HttpReply ApiSend(string method, string url, string body, string bearer, string ifMatch);

    public static class GoogleHttp
    {
        /// <summary>Petició real a Google. Sense connexió: IOException("No hi ha connexió").</summary>
        public static HttpReply Send(string method, string url, string form, string bearer) { return Send(method, url, form, bearer, null); }

        /// <summary>Com Send, amb If-Match si <paramref name="ifMatch"/> no és null (Google respon 412 si l'etag ja no és aquest).</summary>
        public static HttpReply Send(string method, string url, string form, string bearer, string ifMatch)
        {
            if (!G.Allowed(url)) throw new InvalidOperationException("Adreça no permesa.");
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var rq = (HttpWebRequest)WebRequest.Create(url);
            rq.Method = method; rq.Timeout = 30000; rq.ReadWriteTimeout = 30000;
            rq.UserAgent = G.UserAgent; rq.Accept = "application/json"; rq.AllowAutoRedirect = false;
            rq.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            rq.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            if (bearer != null) rq.Headers[HttpRequestHeader.Authorization] = "Bearer " + bearer;
            if (ifMatch != null) rq.Headers[HttpRequestHeader.IfMatch] = ifMatch;
            try
            {
                if (form != null)
                {
                    // Un cos que comença per "{" és JSON (en UTF-8, per als accents); si no, és un formulari
                    bool json = form.StartsWith("{", StringComparison.Ordinal);
                    byte[] b = json ? new UTF8Encoding(false).GetBytes(form) : Encoding.ASCII.GetBytes(form);
                    rq.ContentType = json ? "application/json; charset=utf-8" : "application/x-www-form-urlencoded"; rq.ContentLength = b.Length;
                    using (Stream s = rq.GetRequestStream()) s.Write(b, 0, b.Length);
                }
                using (var rs = (HttpWebResponse)rq.GetResponse()) return Read(rs);
            }
            catch (WebException ex)
            {
                var h = ex.Response as HttpWebResponse;
                if (h == null) throw new IOException(G.Offline);
                using (h) return Read(h);
            }
        }

        /// <summary>Una pàgina d'events.list amb els camps que es demanen no hi arriba ni de lluny.</summary>
        public const int MaxBytes = 16 * 1024 * 1024;
        public const string TooBig = "Google ha donat una resposta massa gran";

        static HttpReply Read(HttpWebResponse rs)
        {
            var r = new HttpReply { Status = (int)rs.StatusCode };
            try { using (Stream s = rs.GetResponseStream()) r.Body = Store.ReadLimited(s, MaxBytes, TooBig); }
            catch (UserIOException) { throw; }
            catch (Exception) { throw new IOException(G.Offline); }
            return r;
        }

        /// <summary>El codi d'error d'una resposta OAuth ("invalid_grant", etc.).</summary>
        public static string OAuthError(HttpReply r)
        {
            try { return Json.Str(Json.Obj(r.Body), "error") ?? ""; } catch (FormatException) { return ""; }
        }
    }

    /// <summary>
    /// El compte connectat: client, refresh token (xifrats al disc) i access token (només a la memòria, es renova sol).
    /// </summary>
    public class GoogleAccount
    {
        public const string ClientFile = "gclient.dat", TokenFile = "gtoken.dat";
        readonly string folder;
        readonly object gate = new object();
        string refresh, access; DateTime accessUntil;
        public GoogleClient Client;
        public string Account;            // el nom del calendari principal (el correu)
        public volatile bool NeedsReconnect;

        public GoogleAccount(string folder) { this.folder = folder; }

        public bool Connected { get { return refresh != null; } }

        public void Load()
        {
            string c = Vault.Read(folder, ClientFile);
            if (c != null) try { Client = GoogleClient.Parse(c); } catch (FormatException) { }
            string t = Vault.Read(folder, TokenFile);
            if (t == null) return;
            try
            {
                Dictionary<string, object> d = Json.Obj(t);
                string r = Json.Str(d, "refresh_token");
                if (!string.IsNullOrEmpty(r)) { refresh = r; Account = Json.Str(d, "account"); }
            }
            catch (FormatException) { }
        }

        public void SaveClient(GoogleClient c) { Vault.Write(folder, ClientFile, c.Save()); Client = c; }
        public void ForgetClient() { Vault.Delete(folder, ClientFile); Client = null; }

        /// <summary>Desa la connexió nova. L'access token es queda a la memòria.</summary>
        public void Accept(TokenSet t)
        {
            if (t == null || string.IsNullOrEmpty(t.Refresh)) throw new ArgumentException("Falta el permís de Google.");
            lock (gate)
            {
                refresh = t.Refresh; access = t.Access; accessUntil = t.ExpiresUtc; Account = null; NeedsReconnect = false;
                SaveToken();
            }
        }

        public void SetAccount(string name)
        {
            lock (gate)
            {
                if (refresh == null || string.IsNullOrEmpty(name) || name == Account) return;
                Account = name; TrySaveToken();
            }
        }

        void SaveToken()
        {
            var d = new Dictionary<string, object>();
            d["refresh_token"] = refresh; if (Account != null) d["account"] = Account;
            Vault.Write(folder, TokenFile, Json.Write(d));
        }

        /// <summary>Si no es pot desar, es queda a la memòria: l'error de fitxer (amb camins personals) no ha d'arribar a la pantalla.</summary>
        void TrySaveToken() { try { SaveToken(); } catch (Exception) { } }

        /// <summary>Esborra el token del disc i de la memòria. Retorna el refresh token per si s'ha de revocar.</summary>
        public string Forget()
        {
            lock (gate)
            {
                string r = refresh;
                refresh = access = null; accessUntil = DateTime.MinValue; Account = null; NeedsReconnect = false;
                Vault.Delete(folder, TokenFile);
                return r;
            }
        }

        /// <summary>Un access token vàlid; el renova si li queda menys d'un minut o si <paramref name="force"/>.</summary>
        public string AccessToken(HttpSend http, bool force)
        {
            string r; GoogleClient c;
            lock (gate)
            {
                if (refresh == null || NeedsReconnect) throw new GoogleAuthException();
                if (!force && access != null && DateTime.UtcNow < accessUntil.AddSeconds(-60)) return access;
                r = refresh; c = Client;
            }
            if (c == null) { NeedsReconnect = true; throw new GoogleAuthException(); }
            HttpReply rep = http("POST", G.TokenUrl, G.Form("client_id", c.Id, "client_secret", c.Secret, "refresh_token", r, "grant_type", "refresh_token"), null);
            if (rep.Status == 400 || rep.Status == 401)
            {
                string e = GoogleHttp.OAuthError(rep);
                if (e == "invalid_grant" || e == "invalid_client" || e == "unauthorized_client" || rep.Status == 401)
                {
                    lock (gate) if (refresh == r) NeedsReconnect = true;
                    throw new GoogleAuthException();
                }
            }
            if (rep.Status != 200) throw new IOException("Google ha respost amb un error (" + rep.Status + ")");
            TokenSet t;
            try { t = TokenSet.Parse(rep.Body, DateTime.UtcNow); }
            catch (FormatException) { throw new IOException("Google ha donat una resposta estranya"); }
            if (t.Scope != null && !TokenSet.HasScope(t.Scope))
            {
                lock (gate) if (refresh == r) NeedsReconnect = true;
                throw new GoogleAuthException();
            }
            lock (gate)
            {
                if (refresh != r) throw new GoogleAuthException(); // s'ha desconnectat mentrestant
                access = t.Access; accessUntil = t.ExpiresUtc;
                if (!string.IsNullOrEmpty(t.Refresh) && t.Refresh != refresh) { refresh = t.Refresh; TrySaveToken(); }
                return access;
            }
        }

        /// <summary>GET a l'API amb el token. Si caduca enmig, el renova un cop.</summary>
        public HttpReply Get(HttpSend http, string url)
        {
            bool sent = false;
            HttpReply r = Call(http, "GET", url, null, ref sent);
            if (r.Status != 200) throw new IOException("Google ha respost amb un error (" + r.Status + ")");
            return r;
        }

        /// <summary>
        /// Una petició a l'API amb el token. Si Google respon 401, renova el token i la repeteix un sol cop (és l'únic reintent).
        /// <paramref name="sent"/> es posa a true just abans d'enviar-la: si després falla la connexió, no se sap si Google l'ha rebuda.
        /// </summary>
        public HttpReply Call(HttpSend http, string method, string url, string body, ref bool sent)
        {
            return Call(delegate(string m, string u, string b, string t, string im) { return http(m, u, b, t); }, method, url, body, null, ref sent);
        }

        /// <summary>Com l'altre Call, amb If-Match si <paramref name="ifMatch"/> no és null.</summary>
        public HttpReply Call(ApiSend http, string method, string url, string body, string ifMatch, ref bool sent)
        {
            HttpSend plain = delegate(string m, string u, string f, string t) { return http(m, u, f, t, null); };
            string token = AccessToken(plain, false);
            sent = true;
            HttpReply r = http(method, url, body, token, ifMatch);
            if (r.Status == 401)
            {
                sent = false; // amb un 401 Google no n'ha fet res
                token = AccessToken(plain, true);
                sent = true;
                r = http(method, url, body, token, ifMatch);
            }
            string b = r.Body ?? "";
            if (r.Status == 401 || (r.Status == 403 && (b.IndexOf("insufficientPermissions", StringComparison.Ordinal) >= 0 || b.IndexOf("ACCESS_TOKEN_SCOPE_INSUFFICIENT", StringComparison.Ordinal) >= 0)))
            {
                NeedsReconnect = true;
                throw new GoogleAuthException();
            }
            return r;
        }

        /// <summary>Retira el permís a Google. Diu si ha anat bé (també si ja no hi era).</summary>
        public static bool Revoke(HttpSend http, string token)
        {
            if (string.IsNullOrEmpty(token)) return true;
            try
            {
                HttpReply r = http("POST", G.RevokeUrl, G.Form("token", token), null);
                return r.Status == 200 || (r.Status == 400 && GoogleHttp.OAuthError(r) == "invalid_token");
            }
            catch (Exception) { return false; }
        }
    }

    /// <summary>
    /// L'inici de sessió: obre el navegador i espera la resposta a 127.0.0.1 en un port lliure.
    /// Tot passa en un fil a part; el TcpListener es tanca en acabar, en cancel·lar o al cap de 5 minuts.
    /// Les peticions amb un "state" que no és el d'aquesta connexió s'ignoren: no s'intercanvia cap codi i se segueix esperant.
    /// </summary>
    public class GoogleLogin
    {
        public static readonly TimeSpan Limit = TimeSpan.FromMinutes(5);
        public const string BadStatePage = "Aquesta resposta no correspon a la connexió que s'està fent. TaskbarCal continua esperant la de Google.";

        /// <summary>Es crida un sol cop, des d'un altre fil. Si ha anat bé, Result té els tokens; si no, Error diu per què.</summary>
        public event Action<GoogleLogin> Finished;
        public TokenSet Result;
        public string Error;
        /// <summary>Google no ha acceptat el client: s'haurà de tornar a triar el fitxer JSON.</summary>
        public bool BadClient;

        readonly GoogleClient client; readonly HttpSend http;
        readonly string state = Pkce.Random(24), verifier = Pkce.Verifier();
        TcpListener listener; Timer timer;
        string redirect, stopReason;
        volatile bool cancelled;
        int finished;

        public GoogleLogin(GoogleClient client, HttpSend http) { this.client = client; this.http = http; }

        /// <summary>L'adreça d'autorització de Google amb PKCE (S256) i "state".</summary>
        public static string AuthUri(string clientId, string redirect, string challenge, string state)
        {
            return G.AuthUrl + "?" + G.Form("client_id", clientId, "redirect_uri", redirect, "response_type", "code", "scope", G.Scope,
                "code_challenge", challenge, "code_challenge_method", "S256", "state", state, "access_type", "offline", "prompt", "consent");
        }

        /// <summary>
        /// Obre el port i el navegador. Torna de seguida.
        /// Si alguna cosa falla després d'obrir el port (per exemple, el navegador no s'obre), el tanca de seguida,
        /// no avisa amb Finished i torna a llançar l'excepció.
        /// </summary>
        public void Start(Action<string> openBrowser)
        {
            listener = new TcpListener(IPAddress.Loopback, 0) { ExclusiveAddressUse = true };
            listener.Start();
            try
            {
                redirect = "http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port + "/";
                timer = new Timer(delegate { Stop("Ha passat massa estona. Torna-ho a provar."); }, null, Limit, TimeSpan.FromMilliseconds(-1));
                var th = new Thread(Run) { IsBackground = true, Name = "Connexió amb Google" };
                th.Start();
                openBrowser(AuthUri(client.Id, redirect, Pkce.Challenge(verifier), state));
            }
            catch (Exception)
            {
                Interlocked.Exchange(ref finished, 1); // ningú no espera cap resposta
                cancelled = true;
                Stop("No s'ha pogut començar la connexió.");
                if (timer != null) timer.Dispose();
                throw;
            }
        }

        public void Cancel() { cancelled = true; Stop("S'ha cancel·lat la connexió."); }

        void Stop(string why)
        {
            if (stopReason == null) stopReason = why;
            try { if (listener != null) listener.Stop(); } catch (Exception) { }
        }

        void Run()
        {
            try
            {
                while (true)
                {
                    TcpClient c;
                    try { c = listener.AcceptTcpClient(); }
                    catch (Exception) { break; } // s'ha tancat el port
                    using (c)
                    {
                        Reply kind; string code;
                        try
                        {
                            c.ReceiveTimeout = 10000; c.SendTimeout = 10000;
                            kind = Parse(ReadRequest(c.GetStream()), state, out code);
                        }
                        catch (Exception) { continue; } // una connexió estranya no atura l'espera
                        if (kind == Reply.Ignore) { Page(c, 404, "No hi ha res aquí."); continue; }
                        // Un "state" que no és el nostre no és la resposta que s'espera: no s'intercanvia res i se segueix esperant la bona
                        if (kind == Reply.BadState) { Page(c, 400, BadStatePage); continue; }
                        Stop(null); // ja tenim la resposta: es tanca el port
                        if (kind == Reply.Denied) Error = "No s'ha donat el permís a Google.";
                        else if (kind == Reply.Failed) Error = "Google no ha pogut completar la connexió.";
                        else Exchange(code);
                        if (cancelled && Result != null) { Result = null; Error = "S'ha cancel·lat la connexió."; }
                        Page(c, 200, Result != null ? "Ja està connectat. Pots tancar aquesta pestanya i tornar a TaskbarCal." : Error);
                        break;
                    }
                }
            }
            finally
            {
                Stop(null);
                if (timer != null) timer.Dispose();
                if (Result == null && Error == null) Error = stopReason ?? "S'ha interromput la connexió.";
                if (Interlocked.Exchange(ref finished, 1) == 0 && Finished != null) Finished(this);
            }
        }

        void Exchange(string code)
        {
            try
            {
                HttpReply r = http("POST", G.TokenUrl, G.Form("code", code, "client_id", client.Id, "client_secret", client.Secret,
                    "redirect_uri", redirect, "grant_type", "authorization_code", "code_verifier", verifier), null);
                Result = Tokens(r, DateTime.UtcNow, out Error, out BadClient);
            }
            catch (IOException) { Error = "No hi ha connexió amb Google."; }
            catch (Exception) { Error = "No s'ha pogut completar la connexió."; }
        }

        /// <summary>Comprova la resposta de l'intercanvi del codi: tokens, refresh token i el permís concedit.</summary>
        public static TokenSet Tokens(HttpReply r, DateTime nowUtc, out string error, out bool badClient)
        {
            error = null; badClient = false;
            if (r.Status != 200)
            {
                string e = GoogleHttp.OAuthError(r);
                if (e == "invalid_client" || e == "unauthorized_client") { badClient = true; error = "Google no accepta aquest client. Torna a triar el fitxer JSON del client."; }
                else error = "Google no ha acceptat la connexió. Torna-ho a provar.";
                return null;
            }
            TokenSet t;
            try { t = TokenSet.Parse(r.Body, nowUtc); }
            catch (FormatException) { error = "Google ha donat una resposta estranya."; return null; }
            if (!TokenSet.HasScope(t.Scope)) { error = "Cal marcar el permís per veure i editar els esdeveniments dels teus calendaris."; return null; }
            if (string.IsNullOrEmpty(t.Refresh)) { error = "Google no ha donat un permís permanent. Torna-ho a provar."; return null; }
            return t;
        }

        /// <summary>Interpreta la primera línia de la petició que fa el navegador a 127.0.0.1.</summary>
        public static Reply Parse(string requestLine, string expectedState, out string code)
        {
            code = null;
            string[] p = (requestLine ?? "").Split(' ');
            if (p.Length < 2 || p[0] != "GET") return Reply.Ignore;
            string target = p[1];
            int q = target.IndexOf('?');
            string path = q < 0 ? target : target.Substring(0, q);
            if (path != "/" || q < 0) return Reply.Ignore;
            var v = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string kv in target.Substring(q + 1).Split('&'))
            {
                int eq = kv.IndexOf('=');
                if (eq <= 0) continue;
                string k = Unesc(kv.Substring(0, eq));
                if (!v.ContainsKey(k)) v[k] = Unesc(kv.Substring(eq + 1));
            }
            string st, c, err;
            v.TryGetValue("state", out st); v.TryGetValue("code", out c); v.TryGetValue("error", out err);
            if (st == null && c == null && err == null) return Reply.Ignore;
            if (!Same(st, expectedState)) return Reply.BadState;
            if (err != null) return err == "access_denied" ? Reply.Denied : Reply.Failed;
            if (string.IsNullOrEmpty(c)) return Reply.Failed;
            code = c;
            return Reply.Code;
        }

        static string Unesc(string s) { try { return Uri.UnescapeDataString(s.Replace('+', ' ')); } catch (Exception) { return ""; } }

        /// <summary>Compara sense revelar per temps on difereixen.</summary>
        static bool Same(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int d = 0;
            for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i];
            return d == 0;
        }

        /// <summary>Llegeix la petició fins a la línia en blanc (si no, en tancar quedarien dades pendents) i en retorna la primera línia.</summary>
        static string ReadRequest(Stream s)
        {
            var b = new List<byte>();
            var one = new byte[1];
            while (b.Count < 16384 && s.Read(one, 0, 1) == 1)
            {
                b.Add(one[0]);
                int n = b.Count;
                if (n >= 4 && b[n - 4] == '\r' && b[n - 3] == '\n' && b[n - 2] == '\r' && b[n - 1] == '\n') break;
                if (n >= 2 && b[n - 2] == '\n' && b[n - 1] == '\n') break;
            }
            string text = Encoding.ASCII.GetString(b.ToArray());
            int end = text.IndexOf('\n');
            return (end < 0 ? text : text.Substring(0, end)).TrimEnd('\r');
        }

        static void Page(TcpClient c, int status, string text)
        {
            try
            {
                string html = "<!DOCTYPE html><html lang=\"ca\"><head><meta charset=\"utf-8\"><title>TaskbarCal</title></head>" +
                    "<body style=\"font:16px 'Segoe UI',sans-serif;margin:48px\"><h1>TaskbarCal</h1><p>" + WebUtilityEncode(text) + "</p></body></html>";
                byte[] body = Encoding.UTF8.GetBytes(html);
                string head = "HTTP/1.1 " + status + (status == 200 ? " OK" : status == 400 ? " Bad Request" : " Not Found") + "\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + body.Length +
                    "\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nConnection: close\r\n\r\n";
                NetworkStream s = c.GetStream();
                byte[] h = Encoding.ASCII.GetBytes(head);
                s.Write(h, 0, h.Length); s.Write(body, 0, body.Length); s.Flush();
                c.Client.Shutdown(SocketShutdown.Send);
            }
            catch (Exception) { }
        }

        static string WebUtilityEncode(string s) { return WebUtility.HtmlEncode(s ?? ""); }
    }
}
