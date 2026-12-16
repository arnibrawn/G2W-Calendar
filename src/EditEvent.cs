// Editar i esborrar un esdeveniment del calendari principal de Google (events.get, events.patch i events.delete).
// Sempre l'aparició clicada, amb el seu id: mai tota la sèrie d'un que es repeteix.
// Aquí hi ha la lògica sense finestres, perquè es pugui provar amb dades inventades.
using System;
using System.Collections;
using System.Collections.Generic;

namespace CalendariBarra
{
    public enum EditOutcome
    {
        /// <summary>S'ha llegit i es pot editar.</summary>
        Loaded,
        /// <summary>Google té els canvis (Item).</summary>
        Saved,
        /// <summary>No ha canviat res: no s'ha enviat res.</summary>
        NoChanges,
        /// <summary>Ja no hi és: s'ha esborrat ara o un intent d'abans ja l'havia esborrat.</summary>
        Deleted,
        /// <summary>No existeix (s'ha esborrat des d'un altre lloc).</summary>
        Gone,
        /// <summary>En desar: s'ha modificat des d'un altre lloc i no té els canvis de l'usuari. Latest té la versió de Google.</summary>
        Conflict,
        /// <summary>En esborrar: ha canviat des d'un altre lloc. Cal tornar a confirmar amb les dades noves (Latest).</summary>
        Changed,
        /// <summary>No es pot editar des de l'app (Message diu per què).</summary>
        Blocked,
        /// <summary>Segur que no s'ha fet res.</summary>
        Failed,
        /// <summary>No se sap si Google ho ha fet.</summary>
        Unsure,
        /// <summary>Cal tornar a connectar Google.</summary>
        Reconnect
    }

    public class EditResult
    {
        public EditOutcome Outcome;
        /// <summary>L'esdeveniment tal com el dóna Google, si n'hi ha.</summary>
        public Dictionary<string, object> Item;
        /// <summary>Per a l'usuari. Mai no hi surten dades de l'esdeveniment ni tokens.</summary>
        public string Message;
    }

    /// <summary>
    /// Edita o esborra una aparició concreta. Abans de deixar-la editar, la torna a llegir per tenir les dades i l'etag d'ara.
    /// Tots els PATCH i DELETE porten If-Match i sendUpdates=none, i passen per Write, que no els deixa sortir mai cap a una sèrie.
    /// No es reintenta mai res sol, excepte un cop si cal renovar l'access token.
    /// </summary>
    public class EventEditor
    {
        /// <summary>Per saber si es pot editar: el mínim. Dels convidats només es demana "self", mai noms ni correus.</summary>
        public const string ReadFields = GoogleCal.ItemFields + ",recurrence,organizer(self),attendees(self),attendeesOmitted,locked,privateCopy";

        /// <summary>L'id de l'aparició clicada. És l'únic que es pot canviar o esborrar.</summary>
        public readonly string Id;
        /// <summary>La sèrie que es coneixia en clicar (recurringEventId), o null.</summary>
        readonly string seriesHint;
        /// <summary>L'últim que s'ha llegit de Google i amb què s'ha omplert la finestra (amb etag).</summary>
        public Dictionary<string, object> Item { get; private set; }
        /// <summary>Les dades d'Item, tal com es veuen a la finestra. És la versió sobre la qual s'envien els canvis.</summary>
        public Draft Base { get; private set; }
        /// <summary>
        /// El que es va llegir al principi (o la versió de Google que l'usuari ha triat després d'un conflicte).
        /// Els canvis de l'usuari són les diferències amb això, no amb la versió que Google tingui ara.
        /// </summary>
        public Draft Orig { get; private set; }
        /// <summary>La versió de Google que ha portat un 412 (Conflict o Changed), o null.</summary>
        public Dictionary<string, object> Latest { get; private set; }
        public bool Editable { get; private set; }

        enum Op { None, Patch, Delete }
        /// <summary>Un intent que no se sap com ha acabat: abans del següent es mira a Google.</summary>
        Op pending;
        Draft pendingFrom, pendingTo;

        public EventEditor(string id, string recurringId)
        {
            Id = id; seriesHint = string.IsNullOrEmpty(recurringId) ? null : recurringId;
        }

        public string Etag { get { return Item == null ? null : Json.Str(Item, "etag"); } }
        /// <summary>És una aparició d'un esdeveniment que es repeteix.</summary>
        public bool Recurring { get { return seriesHint != null || (Item != null && Json.Str(Item, "recurringEventId") != null); } }
        /// <summary>L'últim intent ha acabat sense saber si Google l'ha fet.</summary>
        public bool Pending { get { return pending != Op.None; } }

        static string Esc(string id) { return Uri.EscapeDataString(id ?? ""); }
        public static string ReadUrl(string id) { return G.EventsUrl + "/" + Esc(id) + "?" + G.Form("fields", ReadFields); }
        public static string PatchUrl(string id) { return G.EventsUrl + "/" + Esc(id) + "?" + G.Form("sendUpdates", "none", "fields", GoogleCal.ItemFields); }
        public static string DeleteUrl(string id) { return G.EventsUrl + "/" + Esc(id) + "?" + G.Form("sendUpdates", "none"); }

        // ---- Textos (sense dades de l'esdeveniment) ----
        public const string Birthday = "Els aniversaris venen dels contactes de Google i no es poden editar des d'aquí.",
            FromGmail = "Aquest esdeveniment l'ha afegit Gmail i no es pot editar des d'aquí.",
            OtherType = "Aquest tipus d'esdeveniment (fora de l'oficina, temps de concentració…) només es pot editar a Google Calendar.",
            Series = "Això és tota una sèrie d'esdeveniments que es repeteixen: només es pot canviar a Google Calendar.",
            NotYours = "Aquest esdeveniment l'organitza una altra persona: només es pot canviar a Google Calendar.",
            PrivateCopy = "És una còpia privada d'un esdeveniment d'una altra persona: només es pot canviar a Google Calendar.",
            Locked = "Aquest esdeveniment està bloquejat i no es pot editar des d'aquí.",
            Guests = "Aquest esdeveniment té convidats. Perquè no els arribin canvis sense voler, edita'l a Google Calendar.",
            Unreadable = "No s'han pogut llegir les dates d'aquest esdeveniment. Obre'l a Google Calendar.",
            SeriesGuard = "Des d'aquí només es pot canviar o esborrar un sol dia, mai tota la sèrie. Obre-la a Google Calendar.",
            GoneMsg = "Aquest esdeveniment ja no existeix a Google Calendar: s'ha esborrat des d'un altre lloc.",
            NoConnectionRead = "No hi ha connexió amb Google. Sense connexió no es pot editar: torna-ho a provar quan en tinguis.",
            Strange = "Google ha donat una resposta estranya i no es pot editar ara. Torna-ho a provar d'aquí a una estona.",
            ConflictStart = "Aquest esdeveniment s'ha modificat des d'un altre lloc mentre l'editaves, i no s'ha desat res. ",
            ConflictEnd = "El que has escrit es conserva: tria si vols fer servir la versió de Google o desar-hi a sobre només el que has canviat tu.",
            ChangedMsg = "Aquest esdeveniment s'ha modificat des d'un altre lloc i no s'ha esborrat. Comprova les dades noves abans d'esborrar-lo.",
            ChangedBlocked = "S'ha modificat des d'un altre lloc i ara no es pot editar des d'aquí. ",
            RetrySave = " Torna a desar: abans es comprovarà a Google.",
            RetryDelete = " Torna a esborrar: abans es comprovarà a Google.",
            StillUnsure = " Encara no se sap si l'intent anterior s'ha fet: comprova-ho al calendari o torna-ho a provar, que abans es comprovarà a Google.";

        /// <summary>Tots els motius pels quals no es pot editar (per a les proves de mida).</summary>
        public static readonly string[] Reasons = { Birthday, FromGmail, OtherType, Series, NotYours, PrivateCopy, Locked, Guests, Unreadable, SeriesGuard };

        static EditResult R(EditOutcome o, Dictionary<string, object> item, string msg) { return new EditResult { Outcome = o, Item = item, Message = msg }; }

        /// <summary>Per què no es pot editar des de l'app, o null si es pot. Si no se sap, no es pot.</summary>
        public static string WhyNot(Dictionary<string, object> item)
        {
            if (item == null) return Unreadable;
            string type = Json.Str(item, "eventType");
            if (type == "birthday") return Birthday;
            if (type == "fromGmail") return FromGmail;
            if (type != "default") return OtherType; // també si no ho diu
            if (HasSeries(item)) return Series;
            Dictionary<string, object> org = Json.Sub(item, "organizer");
            if (!True(org, "self")) return NotYours; // sense organitzador no se sap de qui és
            if (True(item, "privateCopy")) return PrivateCopy;
            if (True(item, "locked")) return Locked;
            object a;
            if (item.TryGetValue("attendees", out a) && a != null)
            {
                var list = a as IList;
                if (list == null || list.Count > 0) return Guests;
            }
            object omitted; // si diu que en pot haver omès (o no se sap què diu), pot tenir convidats
            if (item.TryGetValue("attendeesOmitted", out omitted) && !(omitted is bool && !(bool)omitted)) return Guests;
            GEvent e = GEvent.From(item);
            if (e == null || e.Cancelled) return Unreadable;
            return null;
        }

        static bool True(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) && v is bool && (bool)v; }

        /// <summary>L'esdeveniment és una sèrie (porta "recurrence"), no una aparició.</summary>
        static bool HasSeries(Dictionary<string, object> item) { object v; return item.TryGetValue("recurrence", out v) && v != null; }

        /// <summary>
        /// Es pot enviar un PATCH o un DELETE a <paramref name="id"/>: és l'id de l'esdeveniment llegit, no és cap sèrie
        /// (ni l'id de la sèrie que es coneixia, ni el recurringEventId llegit, ni un esdeveniment amb "recurrence").
        /// </summary>
        public static bool SafeTarget(string id, string seriesHint, Dictionary<string, object> item)
        {
            if (string.IsNullOrEmpty(id) || item == null || Json.Str(item, "id") != id) return false;
            if (HasSeries(item)) return false;
            string rid = Json.Str(item, "recurringEventId");
            if (rid != null && rid == id) return false;
            if (seriesHint != null && seriesHint == id) return false;
            return true;
        }

        class UnsafeTarget : Exception { }

        /// <summary>
        /// L'única sortida dels PATCH i DELETE. Es comprova just abans d'enviar: si no és segur, no s'envia res.
        /// Sempre a l'id de l'aparició, amb If-Match i sendUpdates=none.
        /// </summary>
        HttpReply Write(ApiSend http, GoogleAccount acc, string method, string body, Dictionary<string, object> target, ref bool sent)
        {
            string etag = target == null ? null : Json.Str(target, "etag");
            if (!SafeTarget(Id, seriesHint, target) || string.IsNullOrEmpty(etag)) throw new UnsafeTarget();
            string url;
            if (method == "PATCH") url = PatchUrl(Id);
            else if (method == "DELETE") url = DeleteUrl(Id);
            else throw new UnsafeTarget();
            return acc.Call(http, method, url, body, etag, ref sent);
        }

        static Dictionary<string, object> Parse(string body) { try { return Json.Obj(body); } catch (FormatException) { return null; } }
        static bool Cancelled(Dictionary<string, object> item) { return string.Equals(Json.Str(item, "status"), "cancelled", StringComparison.OrdinalIgnoreCase); }

        void Adopt(Dictionary<string, object> item)
        {
            Item = item;
            GEvent e = GEvent.From(item);
            Base = e == null ? null : Draft.FromEvent(e);
        }

        /// <summary>Llegeix l'esdeveniment de Google. Es crida des d'un fil secundari.</summary>
        public EditResult Load(ApiSend http, GoogleAccount acc)
        {
            Editable = false;
            HttpReply r;
            try { bool sent = false; r = acc.Call(http, "GET", ReadUrl(Id), null, null, ref sent); }
            catch (GoogleAuthException) { return R(EditOutcome.Reconnect, null, G.Reconnect + ". No es pot editar fins que el tornis a connectar."); }
            catch (Exception) { return R(EditOutcome.Failed, null, NoConnectionRead); }
            if (r.Status == 404 || r.Status == 410) return R(EditOutcome.Gone, null, GoneMsg);
            if (r.Status != 200) return R(EditOutcome.Failed, null, "Google ha respost amb un error (" + r.Status + ") i no es pot editar ara. Torna-ho a provar d'aquí a una estona.");
            Dictionary<string, object> item = Parse(r.Body);
            if (item == null || Json.Str(item, "id") != Id) return R(EditOutcome.Failed, null, Strange);
            if (Cancelled(item)) return R(EditOutcome.Gone, null, GoneMsg);
            if (string.IsNullOrEmpty(Json.Str(item, "etag"))) return R(EditOutcome.Failed, null, Strange);
            Adopt(item); Orig = Base;
            string why = WhyNot(item);
            if (why == null && !SafeTarget(Id, seriesHint, item)) why = SeriesGuard;
            if (why != null || Base == null) return R(EditOutcome.Blocked, item, why ?? Unreadable);
            Editable = true;
            return R(EditOutcome.Loaded, item, null);
        }

        /// <summary>Després d'un 412, "Usar la de Google": la versió nova passa a ser el punt de partida i es descarta el que havia canviat l'usuari.</summary>
        public void TakeGoogle()
        {
            if (Latest == null) return;
            Adopt(Latest); Orig = Base; Latest = null;
        }

        /// <summary>
        /// Després d'un 412, "Desar la meva": els canvis es desaran a sobre de la versió nova.
        /// Orig no canvia: els canvis de l'usuari continuen sent els mateixos (també si surt un segon conflicte).
        /// </summary>
        public void KeepMine()
        {
            if (Latest == null) return;
            Adopt(Latest); Latest = null;
        }

        /// <summary>
        /// La versió <paramref name="onto"/> amb només el que l'usuari ha canviat de <paramref name="orig"/> a <paramref name="mine"/>.
        /// Inici, final i "tot el dia" van junts: si n'ha canviat qualsevol, es queden tots tres com els ha deixat l'usuari.
        /// </summary>
        public static Draft Merge(Draft orig, Draft mine, Draft onto)
        {
            Draft r = onto.Copy();
            int c = mine.Changes(orig);
            if ((c & Draft.TitleChanged) != 0) r.Title = mine.Title;
            if ((c & Draft.PlaceChanged) != 0) r.Location = mine.Location;
            if ((c & (Draft.StartChanged | Draft.EndChanged)) != 0)
            {
                r.AllDay = mine.AllDay; r.StartDay = mine.StartDay; r.StartTime = mine.StartTime; r.EndDay = mine.EndDay; r.EndTime = mine.EndTime;
            }
            return r;
        }

        public const int WhenChanged = Draft.StartChanged | Draft.EndChanged;

        /// <summary>"Ha canviat: …": quins camps visibles indica <paramref name="c"/> (Draft.TitleChanged…), sense dir-ne el contingut.</summary>
        public static string WhatChanged(int c)
        {
            var parts = new List<string>();
            if ((c & Draft.TitleChanged) != 0) parts.Add("títol");
            if ((c & Draft.PlaceChanged) != 0) parts.Add("lloc");
            if ((c & WhenChanged) != 0) parts.Add("data i hora");
            if (parts.Count == 0) return "Ha canviat alguna dada que aquí no es veu (per exemple, la descripció). ";
            string text = parts[0];
            for (int i = 1; i < parts.Count; i++)
                text += i == parts.Count - 1 && parts[i] != "data i hora" ? " i " + parts[i] : ", " + parts[i];
            return "Ha canviat: " + text + ". ";
        }

        /// <summary>El missatge d'un conflicte, amb els camps que Google ha canviat des de la versió sobre la qual s'enviava.</summary>
        public static string ConflictText(int googleChanges) { return ConflictStart + WhatChanged(googleChanges) + ConflictEnd; }

        /// <summary>Tots els missatges de conflicte que poden sortir (per a les proves de mida).</summary>
        public static IEnumerable<string> ConflictTexts()
        {
            for (int c = 0; c < 16; c++) yield return ConflictText(c);
        }

        string Conflict(Dictionary<string, object> fresh)
        {
            GEvent g = GEvent.From(fresh);
            int c = g == null || Base == null ? 0 : Draft.FromEvent(g).Changes(Base);
            return ConflictText(c);
        }

        /// <summary>
        /// Google ja té els canvis que es volien fer de <paramref name="from"/> a <paramref name="to"/>
        /// (els camps que l'usuari ha canviat tenen el valor que ell hi ha posat).
        /// </summary>
        public static bool Applied(Draft from, Draft to, Dictionary<string, object> fresh)
        {
            GEvent g = fresh == null ? null : GEvent.From(fresh);
            if (g == null || g.Cancelled) return false;
            Draft f = Draft.FromEvent(g);
            int c = to.Changes(from);
            if ((c & Draft.TitleChanged) != 0 && Draft.Clean(f.Title) != Draft.Clean(to.Title)) return false;
            if ((c & Draft.PlaceChanged) != 0 && Draft.Clean(f.Location) != Draft.Clean(to.Location)) return false;
            if ((c & WhenChanged) != 0 && !(Draft.SameStart(f, to) && Draft.SameEnd(f, to))) return false; // les dates van juntes
            return true;
        }

        /// <summary>
        /// Abans d'un intent nou, si n'hi ha un d'anterior que no se sap com ha acabat, es mira a Google.
        /// Retorna null si es pot continuar (amb Item i Base al dia) o el resultat que toca.
        /// </summary>
        EditResult Check(ApiSend http, GoogleAccount acc, bool forDelete, out bool resolved)
        {
            resolved = false;
            bool asked = false;
            HttpReply g = acc.Call(http, "GET", ReadUrl(Id), null, null, ref asked);
            Dictionary<string, object> fresh = g.Status == 200 ? Parse(g.Body) : null;
            bool gone = g.Status == 404 || g.Status == 410 || (fresh != null && Json.Str(fresh, "id") == Id && Cancelled(fresh));
            if (gone)
            {
                Op was = pending; pending = Op.None; Editable = false;
                if (was == Op.Delete) return R(EditOutcome.Deleted, Item, null); // l'intent d'abans l'havia esborrat
                return R(EditOutcome.Gone, null, GoneMsg);
            }
            if (fresh == null || Json.Str(fresh, "id") != Id || string.IsNullOrEmpty(Json.Str(fresh, "etag")))
                return R(EditOutcome.Unsure, null, "No s'ha pogut comprovar a Google si l'intent anterior s'havia fet" + (g.Status != 200 ? " (" + g.Status + ")." : ".") + StillUnsure);
            if (Json.Str(fresh, "etag") == Etag) { pending = Op.None; return null; } // no s'havia fet res
            string why = WhyNot(fresh);
            if (why != null) { pending = Op.None; Editable = false; return R(EditOutcome.Blocked, fresh, ChangedBlocked + why); }
            if (pending == Op.Patch && Applied(pendingFrom, pendingTo, fresh))
            {
                pending = Op.None; Adopt(fresh); resolved = true; // l'intent d'abans s'havia desat
                return null;
            }
            pending = Op.None; Latest = fresh;
            return forDelete ? R(EditOutcome.Changed, fresh, ChangedMsg) : R(EditOutcome.Conflict, fresh, Conflict(fresh));
        }

        /// <summary>
        /// Desa el que l'usuari ha canviat a <paramref name="d"/> respecte d'Orig, a sobre de la versió de Google que es coneix (Base).
        /// Es crida des d'un fil secundari.
        /// </summary>
        public EditResult Save(ApiSend http, GoogleAccount acc, Draft d, TimeZoneInfo tz)
        {
            if (!Editable || Base == null || Orig == null) return R(EditOutcome.Blocked, null, Unreadable);
            Draft to = d.Copy(), from = Orig;
            bool sent = false, resolved = false;
            try
            {
                if (pending != Op.None)
                {
                    EditResult c = Check(http, acc, false, out resolved);
                    if (c != null) return c;
                }
                string body = Merge(from, to, Base).PatchBody(Base, tz);
                if (body == null) return resolved ? R(EditOutcome.Saved, Item, null) : R(EditOutcome.NoChanges, Item, null);
                HttpReply r = Write(http, acc, "PATCH", body, Item, ref sent);
                if (r.Status == 200)
                {
                    Dictionary<string, object> item = Parse(r.Body);
                    GEvent e = item == null ? null : GEvent.From(item);
                    if (e == null || e.Cancelled || e.Id != Id)
                    {
                        Pend(Op.Patch, from, to);
                        return R(EditOutcome.Unsure, null, "Google ha donat una resposta estranya i no se sap si s'ha desat." + RetrySave);
                    }
                    pending = Op.None;
                    return R(EditOutcome.Saved, item, null);
                }
                if (r.Status == 412) { sent = false; return AfterSaveConflict(http, acc, from, to); }
                if (r.Status == 404 || r.Status == 410) { pending = Op.None; Editable = false; return R(EditOutcome.Gone, null, GoneMsg); }
                if (r.Status >= 500 || r.Status == 408)
                {
                    Pend(Op.Patch, from, to);
                    return R(EditOutcome.Unsure, null, "Google ha respost amb un error (" + r.Status + ") i no se sap si s'ha desat." + RetrySave);
                }
                return R(EditOutcome.Failed, null, Refused(r.Status, "canviar") + " No s'ha desat res.");
            }
            catch (GoogleAuthException) { return R(EditOutcome.Reconnect, null, G.Reconnect + ". El que has escrit es conserva." + (Pending ? StillUnsure : "")); }
            catch (UnsafeTarget) { Editable = false; return R(EditOutcome.Blocked, null, SeriesGuard); }
            catch (Exception)
            {
                if (!sent) return Pending ? R(EditOutcome.Unsure, null, "No hi ha connexió amb Google." + StillUnsure) : R(EditOutcome.Failed, null, "No hi ha connexió amb Google. No s'ha desat res.");
                Pend(Op.Patch, from, to);
                return R(EditOutcome.Unsure, null, "S'ha perdut la connexió i no se sap si s'ha desat." + RetrySave);
            }
        }

        void Pend(Op op, Draft from, Draft to) { pending = op; pendingFrom = from; pendingTo = to; }

        /// <summary>412 en desar: s'ha modificat des d'un altre lloc. Si ja té els canvis de l'usuari, és com si s'hagués desat.</summary>
        EditResult AfterSaveConflict(ApiSend http, GoogleAccount acc, Draft from, Draft to)
        {
            HttpReply g;
            try { bool asked = false; g = acc.Call(http, "GET", ReadUrl(Id), null, null, ref asked); }
            catch (GoogleAuthException) { throw; }
            catch (Exception) { return R(EditOutcome.Failed, null, "S'ha modificat des d'un altre lloc i no s'ha pogut llegir la versió nova. No s'ha desat res: torna a desar per tornar-ho a provar."); }
            Dictionary<string, object> fresh = g.Status == 200 ? Parse(g.Body) : null;
            if (g.Status == 404 || g.Status == 410 || (fresh != null && Json.Str(fresh, "id") == Id && Cancelled(fresh))) { Editable = false; return R(EditOutcome.Gone, null, GoneMsg); }
            if (fresh == null || Json.Str(fresh, "id") != Id || string.IsNullOrEmpty(Json.Str(fresh, "etag")))
                return R(EditOutcome.Failed, null, "S'ha modificat des d'un altre lloc i no s'ha pogut llegir la versió nova. No s'ha desat res: torna a desar per tornar-ho a provar.");
            string why = WhyNot(fresh);
            if (why != null) { Editable = false; return R(EditOutcome.Blocked, fresh, ChangedBlocked + why); }
            if (Applied(from, to, fresh)) { Adopt(fresh); return R(EditOutcome.Saved, fresh, null); }
            Latest = fresh;
            return R(EditOutcome.Conflict, fresh, Conflict(fresh));
        }

        /// <summary>
        /// Esborra l'aparició. Amb <paramref name="latest"/>, la versió que ha portat un 412 i que l'usuari ha tornat a confirmar.
        /// Es crida des d'un fil secundari.
        /// </summary>
        public EditResult Delete(ApiSend http, GoogleAccount acc, bool latest)
        {
            if (!Editable) return R(EditOutcome.Blocked, null, Unreadable);
            bool sent = false, resolved;
            try
            {
                if (pending != Op.None)
                {
                    EditResult c = Check(http, acc, true, out resolved);
                    if (c != null) return c;
                }
                Dictionary<string, object> target = latest && Latest != null ? Latest : Item;
                HttpReply r = Write(http, acc, "DELETE", null, target, ref sent);
                if (r.Status == 204 || r.Status == 200 || r.Status == 404 || r.Status == 410)
                {
                    pending = Op.None; Editable = false;
                    return R(EditOutcome.Deleted, target, null); // 404 i 410: ja no hi era
                }
                if (r.Status == 412) { sent = false; return AfterDeleteConflict(http, acc); }
                if (r.Status >= 500 || r.Status == 408)
                {
                    Pend(Op.Delete, null, null);
                    return R(EditOutcome.Unsure, null, "Google ha respost amb un error (" + r.Status + ") i no se sap si s'ha esborrat." + RetryDelete);
                }
                return R(EditOutcome.Failed, null, Refused(r.Status, "esborrar") + " No s'ha esborrat.");
            }
            catch (GoogleAuthException) { return R(EditOutcome.Reconnect, null, G.Reconnect + ". No s'ha esborrat res." + (Pending ? StillUnsure : "")); }
            catch (UnsafeTarget) { Editable = false; return R(EditOutcome.Blocked, null, SeriesGuard); }
            catch (Exception)
            {
                if (!sent) return Pending ? R(EditOutcome.Unsure, null, "No hi ha connexió amb Google." + StillUnsure) : R(EditOutcome.Failed, null, "No hi ha connexió amb Google. No s'ha esborrat.");
                Pend(Op.Delete, null, null);
                return R(EditOutcome.Unsure, null, "S'ha perdut la connexió i no se sap si s'ha esborrat." + RetryDelete);
            }
        }

        /// <summary>412 en esborrar: ha canviat. Si ja no hi és, està esborrat; si no, cal tornar a confirmar amb les dades noves.</summary>
        EditResult AfterDeleteConflict(ApiSend http, GoogleAccount acc)
        {
            HttpReply g;
            try { bool asked = false; g = acc.Call(http, "GET", ReadUrl(Id), null, null, ref asked); }
            catch (GoogleAuthException) { throw; }
            catch (Exception) { return R(EditOutcome.Failed, null, "S'ha modificat des d'un altre lloc i no s'ha pogut llegir la versió nova. No s'ha esborrat."); }
            Dictionary<string, object> fresh = g.Status == 200 ? Parse(g.Body) : null;
            if (g.Status == 404 || g.Status == 410 || (fresh != null && Json.Str(fresh, "id") == Id && Cancelled(fresh))) { Editable = false; return R(EditOutcome.Deleted, Item, null); }
            if (fresh == null || Json.Str(fresh, "id") != Id || string.IsNullOrEmpty(Json.Str(fresh, "etag")))
                return R(EditOutcome.Failed, null, "S'ha modificat des d'un altre lloc i no s'ha pogut llegir la versió nova. No s'ha esborrat.");
            string why = WhyNot(fresh);
            if (why != null) { Editable = false; return R(EditOutcome.Blocked, fresh, ChangedBlocked + why); }
            Latest = fresh;
            return R(EditOutcome.Changed, fresh, ChangedMsg);
        }

        static string Refused(int status, string what)
        {
            if (status == 400) return "Google no ha acceptat el canvi (400).";
            if (status == 403 || status == 429) return "Google no deixa " + what + " esdeveniments ara mateix (" + status + "). Torna-ho a provar d'aquí a una estona.";
            return "Google ha respost amb un error (" + status + ").";
        }
    }
}
