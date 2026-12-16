// Finestra per crear un esdeveniment al calendari principal de Google, o per editar-ne o esborrar-ne un.
// No es tanca en clicar a fora; Enter desa i Esc tanca (si hi ha canvis, ho pregunta). Desar no bloqueja la finestra.
// Per editar, primer torna a llegir l'esdeveniment de Google; mentrestant no s'hi pot canviar res.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CalendariBarra
{
    public class NewEventForm : Form
    {
        const int W = 460, Pad = 20, LabelW = 64, RowH = 34, Gap = 12, FootH = 68, LinkH = 30;
        readonly Store store; readonly Theme th; readonly float k; readonly Rectangle work;
        readonly Action<Action> post;
        readonly Field title, place;
        internal readonly DateBox StartDay, EndDay;
        internal readonly TimeBox StartTime, EndTime;
        internal readonly CheckBox AllDay;
        internal readonly Button SaveButton, CancelBtn;
        readonly Label msg;
        /// <summary>On va el missatge. Creix amb el text; només si no hi cap a la pantalla, es desplaça.</summary>
        internal readonly Panel MsgArea;
        readonly Panel footLine;
        readonly int msgTop;
        bool placed;
        internal const string DateBad = "Aquesta data no s'entén. Escriu-la com 16/12/2026.", TimeBad = "Aquesta hora no s'entén. Escriu-la com 9:30.",
            Saving = "Desant a Google Calendar…", Crashed = "No s'ha pogut desar l'esdeveniment.";
        /// <summary>Tots els textos fixos que poden sortir a l'espai del missatge en crear (els de Google els dóna EventCreator).</summary>
        internal static readonly string[] Texts = { DateBad, TimeBad, Saving, Crashed, Crashed + EventCreator.StillUnsure, Draft.BadDate, Draft.EndBeforeStart };
        Draft first, state;
        readonly EventCreator creator;
        readonly List<IDisposable> fonts = new List<IDisposable>();
        bool saving, done, unresolved;
        /// <summary>Pregunta abans de tancar o d'esborrar. Les proves la substitueixen per no obrir cap missatge.</summary>
        internal Func<string, bool> Confirm = null;
        /// <summary>On es fa la feina lenta. Les proves la fan al moment, sense fils.</summary>
        internal Action<Action> Background = delegate(Action a) { ThreadPool.QueueUserWorkItem(delegate { a(); }); };

        /// <summary>Google l'ha creat: l'esdeveniment i el GoogleEpoch de quan es va desar.</summary>
        public event Action<Dictionary<string, object>, int> EventCreated;
        /// <summary>Ja existia, creat per un intent anterior amb les dades d'abans. En editar: la versió de Google que s'acaba de llegir.</summary>
        public event Action<Dictionary<string, object>, int> EventFound;
        public event EventHandler ReconnectWanted;
        /// <summary>S'ha tancat sense saber si un intent ha funcionat: cal actualitzar Google per veure-ho.</summary>
        public event EventHandler RefreshWanted;

        // ---- Editar ----
        /// <summary>Com està la finestra. Create quan es crea; la resta, en editar.</summary>
        internal enum Mode { Create, Loading, Ready, Blocked, Retry, Conflict }
        internal Mode State = Mode.Create;
        readonly Occ target;
        readonly EventEditor editor;
        internal readonly Button DeleteBtn, UseGoogleBtn;
        internal readonly LinkLabel OpenLink;
        /// <summary>"Només aquest dia", si es repeteix (o null).</summary>
        internal readonly Label Note;
        bool deleting;
        /// <summary>Quin dels dos botons de l'esquerra es mostra (Visible només ho diu quan la finestra és a la pantalla).</summary>
        internal bool DeleteShown, UseGoogleShown;
        /// <summary>Les peticions a Google i el compte. Les proves hi posen un servidor fals.</summary>
        internal ApiSend Http = GoogleHttp.Send;
        /// <summary>Obre una adreça al navegador. Les proves la substitueixen.</summary>
        internal Action<string> OpenUrl = Win.Open;
        internal GoogleAccount Account;
        internal const string Reading = "Llegint l'esdeveniment de Google…", Deleting = "Esborrant de Google Calendar…",
            LoadedLatest = "S'ha carregat la versió de Google. Ara la pots editar.", SaveCrashed = "No s'ha pogut desar el canvi.",
            DeleteCrashed = "No s'ha pogut esborrar l'esdeveniment.", ReadCrashed = "No s'ha pogut llegir l'esdeveniment. Torna-ho a provar.";
        /// <summary>Els textos fixos de l'espai del missatge en editar (els de Google els dóna EventEditor).</summary>
        internal static readonly string[] EditTexts = { Reading, Deleting, LoadedLatest, SaveCrashed, DeleteCrashed, ReadCrashed,
            SaveCrashed + EventEditor.StillUnsure, DeleteCrashed + EventEditor.StillUnsure };
        /// <summary>Google ha confirmat el canvi: l'esdeveniment i el GoogleEpoch.</summary>
        public event Action<Dictionary<string, object>, int> EventSaved;
        /// <summary>Ja no hi és (esborrat ara o abans): l'id, el dia on era i el GoogleEpoch.</summary>
        public event Action<string, DateTime, int> EventDeleted;
        /// <summary>En llegir-lo o desar-lo, Google diu que ja no existeix: l'id i el GoogleEpoch.</summary>
        public event Action<string, int> EventGone;

        int S(float v) { return (int)Math.Round(v * k); }
        internal Field TitleField { get { return title; } }
        internal Field PlaceField { get { return place; } }
        internal EventEditor Editor { get { return editor; } }

        public NewEventForm(Store s, DateTime day, Icon icon, Action<Action> post)
            : this(s, day, DateTime.Now, icon, post, Win.Scale(Cursor.Position), Screen.FromPoint(Cursor.Position).WorkingArea) { }

        /// <summary>Amb l'hora, l'escala i l'àrea útil de la pantalla (les proves en passen d'inventades).</summary>
        internal NewEventForm(Store s, DateTime day, DateTime now, Icon icon, Action<Action> post, float scale, Rectangle workArea)
            : this(s, Draft.For(day, now), null, icon, post, scale, workArea) { }

        /// <summary>Per editar o esborrar un esdeveniment de Google (de l'API). Cal cridar StartLoad perquè el llegeixi.</summary>
        public NewEventForm(Store s, Occ o, Icon icon, Action<Action> post)
            : this(s, o, icon, post, Win.Scale(Cursor.Position), Screen.FromPoint(Cursor.Position).WorkingArea) { }

        internal NewEventForm(Store s, Occ o, Icon icon, Action<Action> post, float scale, Rectangle workArea)
            : this(s, Known(s, o), o, icon, post, scale, workArea) { }

        /// <summary>El que ja se sap de l'esdeveniment, per ensenyar-lo mentre es llegeix.</summary>
        static Draft Known(Store s, Occ o)
        {
            GEvent e;
            if (o.Id != null && s.GCal.Events.TryGetValue(o.Id, out e)) return Draft.FromEvent(e);
            var d = new Draft { Title = o.Title, Location = o.Sub, AllDay = o.AllDay, StartDay = o.Start.Date, EndDay = o.End.Date };
            if (o.AllDay) { d.EndDay = o.End > o.Start ? o.End.Date.AddDays(-1) : o.Start.Date; d.StartTime = new TimeSpan(9, 0, 0); d.EndTime = new TimeSpan(10, 0, 0); }
            else { d.StartTime = o.Start.TimeOfDay; d.EndTime = o.End.TimeOfDay; }
            return d;
        }

        NewEventForm(Store s, Draft start, Occ o, Icon icon, Action<Action> post, float scale, Rectangle workArea)
        {
            store = s; th = Theme.Current(); k = scale; work = workArea; this.post = post; target = o;
            Account = s.Google;
            if (o == null) creator = new EventCreator(); else editor = new EventEditor(o.Id, o.RecurringId);
            Text = o == null ? "Nou esdeveniment" : "Editar esdeveniment"; Icon = icon; AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.Manual; ShowInTaskbar = true;
            BackColor = th.Back; ForeColor = th.Text;
            Font text = F("Segoe UI", 14), label = F("Segoe UI Semibold", 14), small = F("Segoe UI", 12.5f);
            Font = text;

            first = start.Copy(); state = first.Copy();
            int x = S(Pad + LabelW + 8), fw = S(W - Pad) - x, dw = S(196), tx = x + dw + S(10), tw = S(W - Pad) - tx;
            int y = S(20), tab = 0;

            if (o != null && !string.IsNullOrEmpty(o.RecurringId))
            {
                Note = new Label { Left = S(Pad), Top = S(16), Width = S(W - 2 * Pad), Font = small, ForeColor = th.Soft, UseMnemonic = false, AutoSize = false,
                    Text = "Es repeteix. Els canvis i l'esborrat només afecten aquest dia (" + DateBox.Format(o.Start) + "). Per canviar tota la sèrie, obre-la a Google Calendar." };
                Note.Height = Note.GetPreferredSize(new Size(Note.Width, 0)).Height + S(2);
                Controls.Add(Note);
                y = Note.Bottom + S(12);
            }

            Lab("Títol", y, label);
            title = new Field(th, k, text, false, "Títol") { Left = x, Top = y, Width = fw, Height = S(RowH), TabIndex = tab++ };
            title.Box.HandleCreated += delegate { Win.Cue(title.Box.Handle, "Afegeix un títol"); };
            title.Box.MaxLength = 1024;
            title.Box.Text = first.Title;
            Controls.Add(title);
            y += S(RowH + Gap);

            AllDay = new CheckBox { Text = "Tot el dia", Left = x, Top = y, Width = fw, Height = S(26), ForeColor = th.Text, TabIndex = tab++, Checked = state.AllDay };
            AllDay.CheckedChanged += delegate { state.AllDay = AllDay.Checked; ShowTimes(); Check(); };
            Controls.Add(AllDay);
            y += S(26 + Gap);

            Lab("Inici", y, label);
            StartDay = new DateBox(th, k, text, "Dia d'inici", state.StartDay) { Left = x, Top = y, Width = dw, Height = S(RowH), TabIndex = tab++ };
            StartTime = new TimeBox(th, k, text, "Hora d'inici", state.StartTime) { Left = tx, Top = y, Width = tw, Height = S(RowH), TabIndex = tab++ };
            Controls.Add(StartDay); Controls.Add(StartTime);
            y += S(RowH + Gap);

            Lab("Final", y, label);
            EndDay = new DateBox(th, k, text, "Dia final (inclòs)", state.EndDay) { Left = x, Top = y, Width = dw, Height = S(RowH), TabIndex = tab++ };
            EndTime = new TimeBox(th, k, text, "Hora final", state.EndTime) { Left = tx, Top = y, Width = tw, Height = S(RowH), TabIndex = tab++ };
            Controls.Add(EndDay); Controls.Add(EndTime);
            y += S(RowH + Gap);

            Lab("Lloc", y, label);
            place = new Field(th, k, text, false, "Lloc") { Left = x, Top = y, Width = fw, Height = S(RowH), TabIndex = tab++ };
            place.Box.HandleCreated += delegate { Win.Cue(place.Box.Handle, "Afegeix un lloc"); };
            place.Box.MaxLength = 1024;
            place.Box.Text = first.Location;
            Controls.Add(place);
            y += S(RowH + 8);

            msgTop = y;
            MsgArea = new Panel { Left = S(Pad), Top = y, Width = S(W - 2 * Pad), Height = S(40), BackColor = th.Back, TabStop = false };
            msg = new Label { Left = 0, Top = 0, Width = MsgArea.Width, Height = S(40), Font = small, ForeColor = th.Soft, UseMnemonic = false, AutoSize = false, UseCompatibleTextRendering = false };
            MsgArea.Controls.Add(msg);
            Controls.Add(MsgArea);

            if (editor != null)
            {
                OpenLink = new LinkLabel { Text = "Obrir a Google Calendar", Left = S(Pad), AutoSize = true, Font = text, BackColor = th.Back, UseMnemonic = false,
                    LinkColor = th.Accent, ActiveLinkColor = th.Text, VisitedLinkColor = th.Accent, LinkBehavior = LinkBehavior.HoverUnderline, TabIndex = tab++ };
                OpenLink.LinkClicked += delegate { OpenUrl(GoogleLink()); };
                Controls.Add(OpenLink);
            }

            footLine = new Panel { Left = 0, Width = S(W), Height = 1, BackColor = th.Line };
            Controls.Add(footLine);
            if (editor != null)
            {
                DeleteBtn = Btn("Esborrar", false, S(Pad), 0); DeleteBtn.TabIndex = tab++;
                DeleteBtn.Click += delegate { Delete(); };
                UseGoogleBtn = Btn("Usar la de Google", false, S(Pad), 0); UseGoogleBtn.TabIndex = tab++; UseGoogleBtn.Visible = false;
                UseGoogleBtn.Click += delegate { UseGoogle(); };
            }
            SaveButton = Btn("Desar", true, S(W - Pad - 120), 0); SaveButton.TabIndex = tab + 1;
            CancelBtn = Btn("Cancel·lar", false, SaveButton.Left - S(10 + 120), 0); CancelBtn.TabIndex = tab;
            SaveButton.Click += delegate { Save(); };
            CancelBtn.Click += delegate { Close(); };
            AcceptButton = SaveButton; CancelButton = CancelBtn;
            Fit();

            StartDay.ValueChanged += delegate { StartMoved(); };
            StartTime.ValueChanged += delegate { StartMoved(); };
            EndDay.ValueChanged += delegate { state.EndDay = EndDay.Value; Check(); };
            EndTime.ValueChanged += delegate { state.EndTime = EndTime.Value; Check(); };
            ShowTimes();
            if (editor != null) { State = Mode.Loading; Buttons(); }
        }

        Font F(string name, float px) { var f = new Font(name, px * k, FontStyle.Regular, GraphicsUnit.Pixel); fonts.Add(f); return f; }

        void Lab(string s, int y, Font f)
        {
            Controls.Add(new Label { Text = s, Left = S(Pad), Top = y, Width = S(LabelW), Height = S(RowH), Font = f, ForeColor = th.Text, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, AutoSize = false });
        }

        Button Btn(string s, bool main, int x, int y)
        {
            var b = new Button { Text = s, Left = x, Top = y, Width = S(120), Height = S(36), FlatStyle = FlatStyle.Flat, UseMnemonic = false,
                BackColor = main ? th.Accent : Theme.Mix(th.Text, th.Back, .9), ForeColor = main ? th.OnAccent : th.Text };
            b.FlatAppearance.BorderSize = 0;
            // Els botons plans no marquen el focus: amb el teclat s'hi posa una vora
            b.GotFocus += delegate { b.FlatAppearance.BorderColor = th.Text; b.FlatAppearance.BorderSize = Math.Max(2, S(2)); };
            b.LostFocus += delegate { b.FlatAppearance.BorderSize = 0; };
            Controls.Add(b);
            return b;
        }

        /// <summary>Prou ample perquè el text hi càpiga sencer (com a mínim, el de sempre).</summary>
        int Wide(Button b) { return Math.Max(S(120), TextRenderer.MeasureText(b.Text, b.Font).Width + S(28)); }

        /// <summary>Els botons del peu: Desar a la dreta, Cancel·lar al costat i, en editar, Esborrar (o Usar la de Google) a l'esquerra, separat.</summary>
        void Arrange(int top)
        {
            SaveButton.Width = Wide(SaveButton); SaveButton.Left = S(W - Pad) - SaveButton.Width;
            CancelBtn.Width = Wide(CancelBtn); CancelBtn.Left = SaveButton.Left - S(10) - CancelBtn.Width;
            SaveButton.Top = CancelBtn.Top = top;
            foreach (Button b in new[] { DeleteBtn, UseGoogleBtn })
                if (b != null) { b.Width = Wide(b); b.Left = S(Pad); b.Top = top; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win.Attr(Handle, 20, th.Dark ? 1 : 0);
            Fit(); // ara ja se sap la mida de la vora i de la barra de títol
        }

        /// <summary>L'alçada que necessita el missatge sencer amb aquesta amplada.</summary>
        int MsgNeed(int width) { return msg.Text == "" ? 0 : msg.GetPreferredSize(new Size(width, 0)).Height + S(2); }

        /// <summary>
        /// L'espai del missatge creix fins que hi cap sencer, el peu baixa i la finestra s'allarga, sempre dins l'àrea útil.
        /// Si a la pantalla no hi cap de cap manera, el missatge es desplaça dins del seu espai.
        /// </summary>
        void Fit()
        {
            int chrome = IsHandleCreated ? Math.Max(0, Height - ClientSize.Height) : 0;
            int link = OpenLink != null ? S(LinkH) : 0;
            int rest = msgTop + S(6) + link + S(FootH);        // tot menys el missatge
            int room = Math.Max(S(40), work.Height - chrome - rest);
            int full = MsgArea.Width, need = Math.Max(S(40), MsgNeed(full));
            bool scroll = need > room;
            int h = scroll ? room : need;
            if (scroll) need = MsgNeed(full - SystemInformation.VerticalScrollBarWidth);
            MsgArea.AutoScroll = false;
            msg.Width = scroll ? full - SystemInformation.VerticalScrollBarWidth : full; msg.Height = need;
            MsgArea.Height = h;
            MsgArea.AutoScrollMinSize = scroll ? new Size(0, need) : Size.Empty;
            MsgArea.AutoScroll = scroll;
            int y = msgTop + h + S(6);
            if (OpenLink != null) { OpenLink.Left = S(Pad); OpenLink.Top = y + Math.Max(0, (link - OpenLink.Height) / 2); y += link; }
            footLine.Top = y; Arrange(y + S(16));
            ClientSize = new Size(S(W), y + S(FootH));
            // El primer cop, al mig; després es queda on és, però si ha crescut i surt per baix, puja
            int top = placed ? Top : work.Top + (work.Height - Height) / 2;
            int left = placed ? Left : work.Left + (work.Width - Width) / 2;
            top = Math.Max(work.Top, Math.Min(top, work.Bottom - Height));
            left = Math.Max(work.Left, Math.Min(left, work.Right - Width));
            Location = new Point(left, top);
            placed = Visible;
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); title.Box.Focus(); }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) foreach (IDisposable f in fonts) f.Dispose();
        }

        void ShowTimes()
        {
            StartTime.Visible = EndTime.Visible = !state.AllDay;
            EndDay.Box.AccessibleName = state.AllDay ? "Últim dia (inclòs)" : "Dia final";
        }

        /// <summary>Ha canviat l'inici: el final es mou i manté la durada.</summary>
        void StartMoved()
        {
            state.MoveStart(StartDay.Value, StartTime.Value);
            EndDay.Set(state.EndDay, false); EndTime.Set(state.EndTime, false);
            Check();
        }

        bool CanEdit { get { return State == Mode.Create || State == Mode.Ready || State == Mode.Conflict; } }

        /// <summary>Diu de seguida si el final és abans de l'inici.</summary>
        void Check()
        {
            if (saving || deleting || !CanEdit) return;
            string p = state.Problem(TimeZoneInfo.Local);
            Say(p ?? "", p != null);
        }

        internal void Say(string s, bool bad)
        {
            bool same = msg.Text == (s ?? "");
            msg.Text = s ?? ""; msg.ForeColor = bad ? th.Due : th.Soft;
            if (!same) Fit();
        }

        /// <summary>Per a les proves: el missatge es veu sencer, sense desplaçar-lo, i la finestra és dins l'àrea útil.</summary>
        internal bool MessageFits()
        {
            return !MsgArea.AutoScroll && MsgNeed(msg.Width) <= MsgArea.Height && msg.Height <= MsgArea.Height
                && MsgArea.Bottom <= (OpenLink != null ? OpenLink.Top : footLine.Top) && (OpenLink == null || OpenLink.Bottom <= footLine.Top)
                && SaveButton.Bottom <= ClientSize.Height && work.Contains(Bounds);
        }

        /// <summary>El text del missatge (per a les proves).</summary>
        internal string Message { get { return msg.Text; } }

        /// <summary>Llegeix les dates i hores escrites. Si alguna no s'entén, hi posa el focus.</summary>
        bool CommitAll()
        {
            Field[] all = state.AllDay ? new Field[] { StartDay, EndDay } : new Field[] { StartDay, StartTime, EndDay, EndTime };
            foreach (Field f in all) if (!f.Commit()) { Say(f is DateBox ? DateBad : TimeBad, true); f.Box.Focus(); f.Box.SelectAll(); return false; }
            return true;
        }

        internal Draft Current()
        {
            Draft d = state.Copy();
            d.Title = title.Box.Text; d.Location = place.Box.Text;
            return d;
        }

        /// <summary>Hi ha alguna cosa diferent de com s'ha obert (també un text a mig escriure).</summary>
        bool Dirty()
        {
            bool typed = StartDay.Box.Text != DateBox.Format(StartDay.Value) || EndDay.Box.Text != DateBox.Format(EndDay.Value)
                || StartTime.Box.Text != TimeBox.Format(StartTime.Value) || EndTime.Box.Text != TimeBox.Format(EndTime.Value);
            return typed || !Current().SameAs(first);
        }

        /// <summary>Posa a la finestra les dades que ha donat Google.</summary>
        void Fill(Draft d)
        {
            state = d.Copy(); first = d.Copy();
            title.Box.Text = d.Title; place.Box.Text = d.Location;
            AllDay.Checked = d.AllDay;
            StartDay.Set(d.StartDay, false); StartTime.Set(d.StartTime, false);
            EndDay.Set(d.EndDay, false); EndTime.Set(d.EndTime, false);
            ShowTimes();
        }

        protected override bool ProcessDialogKey(Keys key)
        {
            // Enter desa des de qualsevol camp (si el focus és en un botó, el botó fa la seva feina).
            // Amb un conflicte, no: cal triar amb un botó si es desa a sobre de la versió de Google.
            if (key == Keys.Enter && EnterKey(ActiveControl)) return true;
            return base.ProcessDialogKey(key);
        }

        /// <summary>
        /// Enter amb el focus a <paramref name="focus"/>. Sobre l'enllaç, l'obre; sobre un botó, el botó fa la seva feina (retorna false);
        /// des d'un camp, desa, menys si hi ha un conflicte: llavors cal triar amb un botó.
        /// </summary>
        internal bool EnterKey(Control focus)
        {
            if (focus is Button) return false;
            if (OpenLink != null && focus == OpenLink) { OpenUrl(GoogleLink()); return true; }
            if (State != Mode.Conflict) Save();
            return true;
        }

        /// <summary>Activa i desactiva els camps i els botons segons el que passa ara.</summary>
        void Buttons()
        {
            bool busy = saving || deleting;
            foreach (Field f in new Field[] { title, StartDay, StartTime, EndDay, EndTime, place }) f.ReadOnly = busy || !CanEdit;
            AllDay.Enabled = !busy && CanEdit;
            SaveButton.Text = saving ? "Desant…" : State == Mode.Retry ? "Tornar a provar" : State == Mode.Conflict ? "Desar la meva" : "Desar";
            SaveButton.Enabled = !busy && (CanEdit || State == Mode.Retry);
            if (editor != null)
            {
                DeleteBtn.Text = deleting ? "Esborrant…" : "Esborrar";
                DeleteBtn.Visible = DeleteShown = State != Mode.Conflict; DeleteBtn.Enabled = !busy && State == Mode.Ready;
                UseGoogleBtn.Visible = UseGoogleShown = State == Mode.Conflict; UseGoogleBtn.Enabled = !busy;
            }
            Arrange(SaveButton.Top);
        }

        internal void Save()
        {
            if (saving || deleting) return;
            if (State == Mode.Retry) { StartLoad(); return; }
            if (!CanEdit) return;
            if (!CommitAll()) return;
            TimeZoneInfo tz = TimeZoneInfo.Local;
            Draft d = Current();
            string p = d.Problem(tz);
            if (p != null) { Say(p, true); return; }
            if (State == Mode.Conflict) { editor.KeepMine(); State = Mode.Ready; } // només el que ha canviat l'usuari, a sobre de la versió nova
            saving = true; Buttons();
            Say(Saving, false);
            int epoch = store.GoogleEpoch; GoogleAccount acc = Account;
            if (editor == null)
            {
                Background(delegate
                {
                    SaveResult r;
                    try { r = creator.Save(GoogleHttp.Send, acc, d, tz); }
                    catch (Exception) { r = new SaveResult { Outcome = creator.Pending ? Outcome.Unsure : Outcome.Failed, Message = creator.Pending ? Crashed + EventCreator.StillUnsure : Crashed }; }
                    post(delegate { Finish(r, epoch); });
                });
                return;
            }
            ApiSend http = Http;
            Background(delegate
            {
                EditResult r;
                try { r = editor.Save(http, acc, d, tz); }
                catch (Exception) { r = new EditResult { Outcome = EditOutcome.Unsure, Message = SaveCrashed + EventEditor.StillUnsure }; }
                post(delegate { Edited(r, epoch); });
            });
        }

        /// <summary>Torna del fil secundari. Si la finestra ja s'ha tancat, igualment s'avisa si Google l'ha creat.</summary>
        void Finish(SaveResult r, int epoch)
        {
            saving = false;
            bool open = !IsDisposed;
            if (r.Outcome == Outcome.Created)
            {
                done = true;
                if (open) Close();
                if (EventCreated != null) EventCreated(r.Item, epoch);
                return;
            }
            if (r.Outcome == Outcome.Earlier && EventFound != null) EventFound(r.Item, epoch);
            if (!open)
            {
                // Ja s'havia tancat mentre es desava: si no se sap com ha acabat, que Google ho digui
                if (creator.Pending && RefreshWanted != null) RefreshWanted(this, EventArgs.Empty);
                return;
            }
            Buttons();
            Say(r.Message, true);
            if (r.Outcome == Outcome.Reconnect && ReconnectWanted != null) ReconnectWanted(this, EventArgs.Empty);
        }

        // ---- Editar i esborrar ----

        /// <summary>Torna a llegir l'esdeveniment de Google (les dades i l'etag d'ara). No bloqueja la finestra.</summary>
        internal void StartLoad()
        {
            if (editor == null || saving || deleting) return;
            State = Mode.Loading; Buttons(); Say(Reading, false);
            int epoch = store.GoogleEpoch; GoogleAccount acc = Account; ApiSend http = Http;
            Background(delegate
            {
                EditResult r;
                try { r = editor.Load(http, acc); }
                catch (Exception) { r = new EditResult { Outcome = EditOutcome.Failed, Message = ReadCrashed }; }
                post(delegate { Loaded(r, epoch); });
            });
        }

        void Loaded(EditResult r, int epoch)
        {
            if (r.Outcome == EditOutcome.Gone && EventGone != null) EventGone(editor.Id, epoch);
            if (r.Outcome == EditOutcome.Loaded && EventFound != null) EventFound(r.Item, epoch); // la còpia local, al dia
            if (IsDisposed) return;
            switch (r.Outcome)
            {
                case EditOutcome.Loaded: Fill(editor.Base); State = Mode.Ready; break;
                case EditOutcome.Blocked: if (editor.Base != null) Fill(editor.Base); State = Mode.Blocked; break;
                case EditOutcome.Gone: State = Mode.Blocked; break;
                default: State = Mode.Retry; break; // sense connexió, error o cal reconnectar: no es deixa canviar res
            }
            Buttons();
            Say(r.Message ?? "", r.Outcome != EditOutcome.Loaded);
            if (State == Mode.Ready && Visible) title.Box.Focus();
            if (r.Outcome == EditOutcome.Reconnect && ReconnectWanted != null) ReconnectWanted(this, EventArgs.Empty);
        }

        /// <summary>El dia on és l'esdeveniment (per tornar-hi al calendari).</summary>
        DateTime Day { get { return editor.Base != null ? editor.Base.StartDay.Date : target.Start.Date; } }

        void Edited(EditResult r, int epoch)
        {
            saving = false;
            bool open = !IsDisposed;
            switch (r.Outcome)
            {
                case EditOutcome.Saved:
                    done = true;
                    if (open) Close();
                    if (EventSaved != null) EventSaved(r.Item, epoch);
                    return;
                case EditOutcome.NoChanges:
                    done = true;
                    if (open) Close();
                    return;
                case EditOutcome.Deleted: // un intent d'esborrar d'abans sí que l'havia esborrat
                    done = true;
                    if (open) Close();
                    if (EventDeleted != null) EventDeleted(editor.Id, Day, epoch);
                    return;
                case EditOutcome.Gone: if (EventGone != null) EventGone(editor.Id, epoch); break;
            }
            if (!open)
            {
                if (editor.Pending && RefreshWanted != null) RefreshWanted(this, EventArgs.Empty);
                return;
            }
            if (r.Outcome == EditOutcome.Conflict) State = Mode.Conflict;
            else if (r.Outcome == EditOutcome.Blocked || r.Outcome == EditOutcome.Gone) State = Mode.Blocked;
            Buttons();
            Say(r.Message, true);
            if (r.Outcome == EditOutcome.Reconnect && ReconnectWanted != null) ReconnectWanted(this, EventArgs.Empty);
        }

        /// <summary>Després d'un conflicte: posa a la finestra la versió de Google (es perd el que s'havia escrit).</summary>
        internal void UseGoogle()
        {
            if (saving || deleting || State != Mode.Conflict) return;
            editor.TakeGoogle();
            Fill(editor.Base); State = Mode.Ready;
            Buttons(); Say(LoadedLatest, false);
            if (EventFound != null) EventFound(editor.Item, store.GoogleEpoch);
        }

        bool Ask(string q, string caption)
        {
            if (Confirm != null) return Confirm(q);
            return MessageBox.Show(this, q, caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        /// <summary>La pregunta d'esborrar: el títol i la data de <paramref name="item"/> i, si es repeteix, que només és aquest dia.</summary>
        internal string DeleteQuestion(Dictionary<string, object> item, bool changed)
        {
            GEvent e = item == null ? null : GEvent.From(item);
            Draft d = e != null ? Draft.FromEvent(e) : first;
            string t = Draft.Clean(d.Title);
            string when;
            if (d.AllDay) when = d.EndDay.Date > d.StartDay.Date ? DateBox.Format(d.StartDay) + " – " + DateBox.Format(d.EndDay) + ", tot el dia" : DateBox.Format(d.StartDay) + ", tot el dia";
            else when = DateBox.Format(d.StartDay) + ", " + TimeBox.Format(d.StartTime) + " – " + (d.EndDay.Date != d.StartDay.Date ? DateBox.Format(d.EndDay) + " " : "") + TimeBox.Format(d.EndTime);
            string q = (changed ? "Aquest esdeveniment ha canviat des d'un altre lloc. Aquestes són les dades d'ara.\n\n" : "")
                + (editor.Recurring ? "Vols esborrar només aquest dia?" : "Vols esborrar aquest esdeveniment?")
                + "\n\n«" + (t == "" ? "(sense títol)" : t) + "»\n" + when;
            if (editor.Recurring) q += "\n\nEs repeteix: només s'esborrarà el d'aquest dia. La resta de la sèrie es queda a Google Calendar.";
            return q;
        }

        /// <summary>El botó Esborrar: demana confirmació (per defecte, No) i esborra.</summary>
        internal void Delete()
        {
            if (editor == null || saving || deleting || State != Mode.Ready) return;
            if (!Ask(DeleteQuestion(editor.Item, false), "Esborrar esdeveniment")) return;
            RunDelete(false);
        }

        void RunDelete(bool latest)
        {
            deleting = true; Buttons(); Say(Deleting, false);
            int epoch = store.GoogleEpoch; GoogleAccount acc = Account; ApiSend http = Http;
            Background(delegate
            {
                EditResult r;
                try { r = editor.Delete(http, acc, latest); }
                catch (Exception) { r = new EditResult { Outcome = EditOutcome.Unsure, Message = DeleteCrashed + EventEditor.StillUnsure }; }
                post(delegate { DeleteDone(r, epoch); });
            });
        }

        void DeleteDone(EditResult r, int epoch)
        {
            deleting = false;
            bool open = !IsDisposed;
            if (r.Outcome == EditOutcome.Deleted)
            {
                done = true;
                if (open) Close();
                if (EventDeleted != null) EventDeleted(editor.Id, Day, epoch);
                return;
            }
            if (r.Outcome == EditOutcome.Gone && EventGone != null) EventGone(editor.Id, epoch);
            if (!open)
            {
                if (editor.Pending && RefreshWanted != null) RefreshWanted(this, EventArgs.Empty);
                return;
            }
            if (r.Outcome == EditOutcome.Blocked || r.Outcome == EditOutcome.Gone) State = Mode.Blocked;
            Buttons();
            Say(r.Message, true);
            if (r.Outcome == EditOutcome.Reconnect && ReconnectWanted != null) ReconnectWanted(this, EventArgs.Empty);
            // Ha canviat des d'un altre lloc: es torna a preguntar, amb les dades noves
            if (r.Outcome == EditOutcome.Changed && Ask(DeleteQuestion(r.Item, true), "Esborrar esdeveniment")) RunDelete(true);
        }

        /// <summary>L'enllaç de l'esdeveniment a Google Calendar, amb el compte connectat.</summary>
        internal string GoogleLink()
        {
            string link = editor != null && editor.Item != null ? Json.Str(editor.Item, "htmlLink") : null;
            if (string.IsNullOrEmpty(link)) link = target.Link;
            if (string.IsNullOrEmpty(link))
            {
                DateTime d = target.Start;
                return "https://calendar.google.com/calendar/r/day/" + d.Year + "/" + d.Month + "/" + d.Day + store.GoogleUser();
            }
            return Store.WithAuthUser(link, store.Google.Account);
        }

        bool Pending { get { return editor != null ? editor.Pending : creator.Pending; } }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (done || e.CloseReason != CloseReason.UserClosing) return; // si Windows s'apaga, no es pregunta
            string q = CloseQuestion();
            if (q != null && !Ask(q, Text)) { e.Cancel = true; return; }
            unresolved = !saving && !deleting && Pending;
        }

        /// <summary>Què es pregunta abans de tancar, o null si es pot tancar sense preguntar.</summary>
        internal string CloseQuestion()
        {
            if (editor != null)
            {
                if (saving) return "Encara s'està desant. Si tanques la finestra, el canvi es pot desar igualment i sortirà al calendari. Vols tancar-la?";
                if (deleting) return "Encara s'està esborrant. Si tanques la finestra, es pot esborrar igualment. Vols tancar-la?";
                if (editor.Pending)
                    return "No s'ha pogut confirmar si l'últim intent s'ha fet a Google: potser sí. Comprova-ho al calendari."
                        + (CanEdit && Dirty() ? " Es perdrà el que hi has escrit." : "") + "\n\nVols tancar la finestra?";
                return CanEdit && State != Mode.Create && Dirty() ? "Vols descartar els canvis? Es perdrà el que hi has escrit." : null;
            }
            if (saving) return "Encara s'està desant. Si tanques la finestra, l'esdeveniment es pot crear igualment i sortirà al calendari. Vols tancar-la?";
            if (creator.Pending)
                return "No s'ha pogut confirmar si l'últim intent de desar ha creat l'esdeveniment: potser ja s'ha creat. "
                    + "Comprova-ho al calendari abans de tornar-lo a crear.\n\nVols tancar la finestra?";
            return Dirty() ? "Vols descartar aquest esdeveniment? Es perdrà el que hi has escrit." : null;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (unresolved && RefreshWanted != null) RefreshWanted(this, EventArgs.Empty); // Google dirà com ha acabat
        }

        /// <summary>Per a les proves: desa amb un HttpSend fals, sense fils.</summary>
        internal SaveResult SaveWith(HttpSend http, GoogleAccount acc)
        {
            if (!CommitAll()) return null;
            return creator.Save(http, acc, Current(), TimeZoneInfo.Local);
        }
    }
}
