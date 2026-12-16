// Finestra per crear un esdeveniment al calendari principal de Google.
// No es tanca en clicar a fora; Enter desa i Esc tanca (si hi ha canvis, ho pregunta). Desar no bloqueja la finestra.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CalendariBarra
{
    public class NewEventForm : Form
    {
        const int W = 460, Pad = 20, LabelW = 64, RowH = 34, Gap = 12, FootH = 68;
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
        /// <summary>Tots els textos fixos que poden sortir a l'espai del missatge (els de Google els dóna EventCreator).</summary>
        internal static readonly string[] Texts = { DateBad, TimeBad, Saving, Crashed, Crashed + EventCreator.StillUnsure, Draft.BadDate, Draft.EndBeforeStart };
        readonly Draft first, state;
        readonly EventCreator creator = new EventCreator();
        readonly List<IDisposable> fonts = new List<IDisposable>();
        bool saving, done, unresolved;
        /// <summary>Pregunta abans de tancar. Les proves la substitueixen per no obrir cap missatge.</summary>
        internal Func<string, bool> Confirm = null;

        /// <summary>Google l'ha creat: l'esdeveniment i el GoogleEpoch de quan es va desar.</summary>
        public event Action<Dictionary<string, object>, int> EventCreated;
        /// <summary>Ja existia, creat per un intent anterior amb les dades d'abans.</summary>
        public event Action<Dictionary<string, object>, int> EventFound;
        public event EventHandler ReconnectWanted;
        /// <summary>S'ha tancat sense saber si un intent l'ha creat: cal actualitzar Google per veure-ho.</summary>
        public event EventHandler RefreshWanted;

        int S(float v) { return (int)Math.Round(v * k); }
        internal Field TitleField { get { return title; } }
        internal Field PlaceField { get { return place; } }

        public NewEventForm(Store s, DateTime day, Icon icon, Action<Action> post)
            : this(s, day, DateTime.Now, icon, post, Win.Scale(Cursor.Position), Screen.FromPoint(Cursor.Position).WorkingArea) { }

        /// <summary>Amb l'hora, l'escala i l'àrea útil de la pantalla (les proves en passen d'inventades).</summary>
        internal NewEventForm(Store s, DateTime day, DateTime now, Icon icon, Action<Action> post, float scale, Rectangle workArea)
        {
            store = s; th = Theme.Current(); k = scale; work = workArea; this.post = post;
            Text = "Nou esdeveniment"; Icon = icon; AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.Manual; ShowInTaskbar = true;
            BackColor = th.Back; ForeColor = th.Text;
            Font text = F("Segoe UI", 14), label = F("Segoe UI Semibold", 14), small = F("Segoe UI", 12.5f);
            Font = text;

            first = Draft.For(day, now); state = first.Copy();
            int x = S(Pad + LabelW + 8), fw = S(W - Pad) - x, dw = S(196), tx = x + dw + S(10), tw = S(W - Pad) - tx;
            int y = S(20), tab = 0;

            Lab("Títol", y, label);
            title = new Field(th, k, text, false, "Títol") { Left = x, Top = y, Width = fw, Height = S(RowH), TabIndex = tab++ };
            title.Box.HandleCreated += delegate { Win.Cue(title.Box.Handle, "Afegeix un títol"); };
            title.Box.MaxLength = 1024;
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
            Controls.Add(place);
            y += S(RowH + 8);

            msgTop = y;
            MsgArea = new Panel { Left = S(Pad), Top = y, Width = S(W - 2 * Pad), Height = S(40), BackColor = th.Back, TabStop = false };
            msg = new Label { Left = 0, Top = 0, Width = MsgArea.Width, Height = S(40), Font = small, ForeColor = th.Soft, UseMnemonic = false, AutoSize = false, UseCompatibleTextRendering = false };
            MsgArea.Controls.Add(msg);
            Controls.Add(MsgArea);

            footLine = new Panel { Left = 0, Width = S(W), Height = 1, BackColor = th.Line };
            Controls.Add(footLine);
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
            int rest = msgTop + S(6) + S(FootH);               // tot menys el missatge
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
            footLine.Top = y; SaveButton.Top = CancelBtn.Top = y + S(16);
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

        /// <summary>Diu de seguida si el final és abans de l'inici.</summary>
        void Check()
        {
            if (saving) return;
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
                && MsgArea.Bottom <= footLine.Top && SaveButton.Bottom <= ClientSize.Height && work.Contains(Bounds);
        }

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

        protected override bool ProcessDialogKey(Keys key)
        {
            // Enter desa des de qualsevol camp (si el focus és en un botó, el botó fa la seva feina)
            if (key == Keys.Enter && !(ActiveControl is Button)) { Save(); return true; }
            return base.ProcessDialogKey(key);
        }

        internal void Save()
        {
            if (saving) return;
            if (!CommitAll()) return;
            TimeZoneInfo tz = TimeZoneInfo.Local;
            Draft d = Current();
            string p = d.Problem(tz);
            if (p != null) { Say(p, true); return; }
            saving = true; Busy(true);
            Say(Saving, false);
            int epoch = store.GoogleEpoch; GoogleAccount acc = store.Google;
            ThreadPool.QueueUserWorkItem(delegate
            {
                SaveResult r;
                try { r = creator.Save(GoogleHttp.Send, acc, d, tz); }
                catch (Exception) { r = new SaveResult { Outcome = creator.Pending ? Outcome.Unsure : Outcome.Failed, Message = creator.Pending ? Crashed + EventCreator.StillUnsure : Crashed }; }
                post(delegate { Finish(r, epoch); });
            });
        }

        void Busy(bool b)
        {
            foreach (Field f in new Field[] { title, StartDay, StartTime, EndDay, EndTime, place }) f.ReadOnly = b;
            AllDay.Enabled = !b;
            SaveButton.Enabled = !b; SaveButton.Text = b ? "Desant…" : "Desar";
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
            Busy(false);
            Say(r.Message, true);
            if (r.Outcome == Outcome.Reconnect && ReconnectWanted != null) ReconnectWanted(this, EventArgs.Empty);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (done || e.CloseReason != CloseReason.UserClosing) return; // si Windows s'apaga, no es pregunta
            string q = CloseQuestion();
            if (q != null && !(Confirm != null ? Confirm(q) : MessageBox.Show(this, q, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)) { e.Cancel = true; return; }
            unresolved = !saving && creator.Pending;
        }

        /// <summary>Què es pregunta abans de tancar, o null si es pot tancar sense preguntar.</summary>
        internal string CloseQuestion()
        {
            if (saving) return "Encara s'està desant. Si tanques la finestra, l'esdeveniment es pot crear igualment i sortirà al calendari. Vols tancar-la?";
            if (creator.Pending)
                return "No s'ha pogut confirmar si l'últim intent de desar ha creat l'esdeveniment: potser ja s'ha creat. "
                    + "Comprova-ho al calendari abans de tornar-lo a crear.\n\nVols tancar la finestra?";
            return Dirty() ? "Vols descartar aquest esdeveniment? Es perdrà el que hi has escrit." : null;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            base.OnFormClosed(e);
            if (unresolved && RefreshWanted != null) RefreshWanted(this, EventArgs.Empty); // Google dirà si s'ha creat
        }

        /// <summary>Per a les proves: desa amb un HttpSend fals, sense fils.</summary>
        internal SaveResult SaveWith(HttpSend http, GoogleAccount acc)
        {
            if (!CommitAll()) return null;
            return creator.Save(http, acc, Current(), TimeZoneInfo.Local);
        }
    }
}
