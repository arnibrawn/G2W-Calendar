// Finestra de configuració: connectar Google, enganxar enllaços i triar si s'obre amb Windows.
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace CalendariBarra
{
    public class Settings : Form
    {
        readonly Store store; readonly Theme th; readonly float k;
        readonly TextBox[] box = new TextBox[3]; readonly Label[] msg = new Label[3];
        readonly CheckBox auto, show, clock; readonly Button save, gConnect, gDisconnect;
        readonly Label gState, icalHelp, version;
        /// <summary>Tot menys el peu: si la finestra no hi cap a la pantalla, es desplaça.</summary>
        internal readonly Panel Body;
        readonly Panel footLine;
        readonly Rectangle work; readonly int bodyH;
        const int FootH = 64;
        GoogleLogin login; string gMsg; bool gMsgBad;
        public event EventHandler Saved, GoogleChanged;
        int S(float v) { return (int)Math.Round(v * k); }

        public Settings(Store s, string hotkey, string clockState, Icon icon)
            : this(s, hotkey, clockState, icon, Win.Scale(Cursor.Position), Screen.FromPoint(Cursor.Position).WorkingArea) { }

        /// <summary>Amb l'escala i l'àrea útil de la pantalla on s'obre (les proves en passen d'inventades).</summary>
        internal Settings(Store s, string hotkey, string clockState, Icon icon, float scale, Rectangle workArea)
        {
            store = s; th = Theme.Current(); k = scale; work = workArea;
            Text = "Configuració del calendari"; Icon = icon; AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.Manual;
            BackColor = th.Back; ForeColor = th.Text; Font = new Font("Segoe UI", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            ClientSize = new Size(S(560), S(508));
            string[] t = { "Google Calendar", "Moodle", "Un altre calendari (opcional)" };
            string[] h = {
                "A Google Calendar: Configuració → el teu calendari → Integra el calendari → Adreça secreta en format iCal.",
                "L'enllaç d'exportació del Moodle, el mateix que vas afegir a Google.",
                "Qualsevol altre enllaç .ics, per exemple un calendari de festius." };
            int y = S(18);
            // Connexió amb Google
            Lab("Compte de Google", y, S(22), th.Text, true);
            Lab("Llegeix el calendari principal directament de Google. Només demana permís per als esdeveniments dels calendaris que són teus.", y + S(22), S(38), th.Soft, false);
            gState = Lab("", y + S(64), S(38), th.Soft, false);
            y += S(108);
            gConnect = new Button { Text = "Connectar amb Google", Width = S(200), Height = S(34), Left = S(20), Top = y, FlatStyle = FlatStyle.Flat, BackColor = th.Accent, ForeColor = th.OnAccent };
            gConnect.FlatAppearance.BorderSize = 0; gConnect.Click += Connect; Controls.Add(gConnect);
            gDisconnect = new Button { Text = "Desconnectar", Width = S(150), Height = S(34), Left = S(230), Top = y, FlatStyle = FlatStyle.Flat, BackColor = Theme.Mix(th.Text, th.Back, .9), ForeColor = th.Text };
            gDisconnect.FlatAppearance.BorderSize = 0; gDisconnect.Click += Disconnect; Controls.Add(gDisconnect);
            y += S(50);
            t[0] = "Google Calendar (enllaç iCal)";
            for (int i = 0; i < 3; i++)
            {
                Lab(t[i], y, S(22), th.Text, true);
                Label help = Lab(h[i], y + S(22), S(i == 0 ? 38 : 20), th.Soft, false);
                if (i == 0) icalHelp = help;
                y += S(22) + help.Height + S(4);
                box[i] = new TextBox { Left = S(20), Top = y, Width = S(520), Text = s.Sources[i].Url, BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Mix(th.Text, th.Back, .93), ForeColor = th.Text, UseSystemPasswordChar = true };
                Controls.Add(box[i]);
                msg[i] = Lab("", box[i].Bottom + S(3), S(20), th.Soft, false);
                y = msg[i].Bottom + S(8);
            }
            show = Check("Mostrar els enllaços", y, false); show.CheckedChanged += delegate { foreach (TextBox b in box) b.UseSystemPasswordChar = !show.Checked; };
            auto = Check("Obrir-lo quan s'engegui l'ordinador" + (Install.Test ? " (només la versió instal·lada)" : ""), y + S(28), App.AutoStart);
            auto.Enabled = !Install.Test;
            clock = Check("Obrir-lo en clicar l'hora de la barra de tasques" + clockState, y + S(56), App.OnClock);
            y += S(28);
            Lab("Els enllaços es guarden xifrats en aquest ordinador. No els comparteixis.", y + S(60), S(20), th.Soft, false);
            Lab(hotkey, y + S(80), S(20), th.Soft, false);
            bodyH = y + S(108);

            // Tot el que hi ha fins aquí va dins del tauler; el peu queda sempre a la vista
            Body = new Panel { Left = 0, Top = 0, Width = S(560), Height = bodyH, BackColor = th.Back };
            var all = new Control[Controls.Count]; Controls.CopyTo(all, 0);
            foreach (Control c in all) { Controls.Remove(c); Body.Controls.Add(c); }
            Controls.Add(Body);
            footLine = new Panel { Left = 0, Height = 1, BackColor = th.Line, Visible = false };
            Controls.Add(footLine);
            version = Lab("Versió " + App.Version + Install.Tag, 0, S(20), th.Faint, false); version.Width = S(200);
            save = new Button { Text = "Comprovar i desar", Width = S(170), Height = S(36), FlatStyle = FlatStyle.Flat, BackColor = th.Accent, ForeColor = th.OnAccent };
            save.FlatAppearance.BorderSize = 0; save.Click += Save; Controls.Add(save); AcceptButton = save;
            Fit();
            ShowGoogle();
            FormClosed += delegate { if (login != null) login.Cancel(); };
        }

        // ---- Google ----

        /// <summary>L'App avisa quan arriba el nom del compte o canvia l'estat.</summary>
        public void GoogleUpdated() { ShowGoogle(); }

        void ShowGoogle()
        {
            GoogleAccount g = store.Google;
            string text; bool bad = false;
            if (login != null) text = "S'ha obert el navegador. Tria el compte i accepta el permís per continuar.";
            else if (!g.Connected) text = "No connectat.";
            else if (g.NeedsReconnect) { text = G.Reconnect + "."; bad = true; }
            else text = "Connectat" + (string.IsNullOrEmpty(g.Account) ? "." : " com a " + g.Account + ".");
            if (gMsg != null) { text += " " + gMsg; bad |= gMsgBad; }
            gState.Text = text; gState.ForeColor = bad ? th.Due : th.Soft;
            gConnect.Text = login != null ? "Cancel·lar" : g.Connected ? "Tornar a connectar" : "Connectar amb Google";
            gConnect.Visible = login != null || !g.Connected || g.NeedsReconnect;
            gDisconnect.Visible = login == null && g.Connected;
            gDisconnect.Left = gConnect.Visible ? S(230) : S(20);
            icalHelp.Text = g.Connected
                ? "Mentre Google estigui connectat, aquest enllaç no es fa servir. Es conserva per si el desconnectes."
                : "A Google Calendar: Configuració → el teu calendari → Integra el calendari → Adreça secreta en format iCal.";
        }

        void Note(string msg, bool bad) { gMsg = msg; gMsgBad = bad; ShowGoogle(); }

        void Connect(object sender, EventArgs e)
        {
            if (login != null) { login.Cancel(); return; }
            gMsg = null;
            if (store.Google.Client == null && !PickClient()) return;
            var l = new GoogleLogin(store.Google.Client, GoogleHttp.Send);
            l.Finished += delegate(GoogleLogin x) { try { BeginInvoke((Action)delegate { LoggedIn(x); }); } catch (InvalidOperationException) { } };
            login = l;
            try { l.Start(delegate(string url) { if (!Win.TryOpen(url)) throw new IOException(); }); } // si falla, el port ja s'ha tancat
            catch (IOException) { login = null; Note("No s'ha pogut obrir el navegador.", true); return; }
            catch (Exception) { login = null; Note("No s'ha pogut obrir la connexió en aquest ordinador.", true); return; }
            ShowGoogle();
        }

        /// <summary>El primer cop: el fitxer JSON del client de Google Cloud. Només es llegeix; se'n desa l'id i el secret, xifrats.</summary>
        bool PickClient()
        {
            using (var d = new OpenFileDialog { Title = "Tria el fitxer JSON del client OAuth (Aplicació d'escriptori)", Filter = "Fitxer JSON (*.json)|*.json", CheckFileExists = true, Multiselect = false, RestoreDirectory = true })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return false;
                try
                {
                    var f = new FileInfo(d.FileName);
                    if (f.Length > 64 * 1024) throw new FormatException("El fitxer és massa gran per ser el JSON d'un client.");
                    string text;
                    using (var r = new StreamReader(new FileStream(d.FileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))) text = r.ReadToEnd();
                    store.Google.SaveClient(GoogleClient.Parse(text));
                    return true;
                }
                catch (FormatException ex) { Note(ex.Message, true); }
                catch (Exception) { Note("No s'ha pogut llegir el fitxer.", true); }
                return false;
            }
        }

        void LoggedIn(GoogleLogin l)
        {
            if (l != login) return;
            login = null;
            if (l.BadClient) store.Google.ForgetClient(); // el proper cop es tornarà a demanar el fitxer
            if (l.Result == null) { Note(l.Error, true); return; }
            try { store.GoogleConnected(l.Result); }
            catch (Exception) { Note("No s'ha pogut desar el permís.", true); return; }
            Note(null, false);
            if (GoogleChanged != null) GoogleChanged(this, EventArgs.Empty);
        }

        void Disconnect(object sender, EventArgs e)
        {
            string q = "Vols desconnectar el compte de Google? S'esborraran el permís i la còpia local del calendari.";
            q += Install.Test
                ? "\n\nAixò és una versió de prova: el permís no es retira a Google, perquè també el fa servir la versió instal·lada."
                : "\n\nTambé es retirarà el permís a Google.";
            if (MessageBox.Show(this, q, "Desconnectar Google", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            string token;
            try { token = store.DisconnectGoogle(); }
            catch (Exception) { Note("No s'ha pogut esborrar el permís desat.", true); return; }
            Note(null, false);
            if (GoogleChanged != null) GoogleChanged(this, EventArgs.Empty);
            if (Install.Test || token == null) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool ok = GoogleAccount.Revoke(GoogleHttp.Send, token);
                if (ok) return;
                try { BeginInvoke((Action)delegate { Note("No s'ha pogut retirar el permís a Google: fes-ho a myaccount.google.com/connections.", true); }); }
                catch (InvalidOperationException) { }
            });
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e); Win.Attr(Handle, 20, th.Dark ? 1 : 0);
            Fit(); // ara ja se sap la mida exacta de la vora i la barra de títol
        }

        int ScrollW
        {
            get
            {
                int w = 0;
                try { w = SystemInformation.GetVerticalScrollBarWidthForDpi((int)Math.Round(96 * k)); } catch (Exception) { }
                return Math.Max(w, S(17));
            }
        }

        /// <summary>
        /// La finestra sencera ha de cabre a l'àrea útil de la pantalla. Si no hi cap, el tauler s'escurça i es desplaça
        /// (només en vertical: s'eixampla el que ocupa la barra) i "Comprovar i desar" queda al peu, sempre a la vista.
        /// </summary>
        void Fit()
        {
            int chrome = Math.Max(0, Height - ClientSize.Height), foot = S(FootH);
            int room = work.Height - chrome;
            bool scroll = bodyH + foot > room;
            int extra = scroll ? ScrollW : 0, w = S(560) + extra;
            int bh = scroll ? Math.Max(S(120), room - foot) : bodyH;
            Body.AutoScroll = false;
            Body.AutoScrollMinSize = scroll ? new Size(0, bodyH) : Size.Empty;
            Body.Size = new Size(w, bh);
            Body.AutoScroll = scroll;
            footLine.Visible = scroll; footLine.Top = bh; footLine.Width = w;
            version.Top = bh + S(26); version.Left = S(18);
            save.Top = bh + S(18); save.Left = w - S(190);
            ClientSize = new Size(w, bh + foot);
            Location = new Point(work.Left + Math.Max(0, (work.Width - Width) / 2), work.Top + Math.Max(0, (work.Height - Height) / 2));
        }

        Label Lab(string s, int y, int h, Color c, bool bold)
        {
            var l = new Label { Text = s, Left = S(18), Top = y, Width = S(524), Height = h, ForeColor = c, AutoSize = false, UseMnemonic = false };
            l.Font = bold ? new Font("Segoe UI Semibold", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel) : new Font("Segoe UI", 12.5f * k, FontStyle.Regular, GraphicsUnit.Pixel);
            Controls.Add(l); return l;
        }
        CheckBox Check(string s, int y, bool v)
        {
            var c = new CheckBox { Text = s, Left = S(20), Top = y, Width = S(520), Height = S(26), Checked = v, ForeColor = th.Text };
            Controls.Add(c); return c;
        }

        void Save(object sender, EventArgs e)
        {
            save.Enabled = false; save.Text = "Comprovant…";
            var url = new string[3];
            for (int i = 0; i < 3; i++) { url[i] = Store.Normalize(box[i].Text); msg[i].Text = ""; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                var err = new string[3]; var n = new int[3];
                for (int i = 0; i < 3; i++)
                {
                    if (url[i] == "") continue;
                    try { n[i] = Calendar.Parse(Store.Download(url[i])).Events.Count; }
                    catch (FormatException ex) { err[i] = ex.Message; }
                    catch (IOException ex) { err[i] = ex.Message; }
                    catch (Exception) { err[i] = "No s'ha pogut llegir"; } // el text original podria portar l'enllaç
                }
                try { BeginInvoke((Action)delegate { Done(url, err, n); }); } catch (InvalidOperationException) { }
            });
        }

        void Done(string[] url, string[] err, int[] n)
        {
            bool ok = true;
            for (int i = 0; i < 3; i++)
            {
                if (url[i] == "") continue;
                if (err[i] != null) ok = false;
                msg[i].ForeColor = err[i] != null ? th.Due : th.Soft;
                msg[i].Text = err[i] ?? "Funciona: " + n[i] + (n[i] == 1 ? " esdeveniment" : " esdeveniments");
            }
            save.Enabled = true; save.Text = "Comprovar i desar";
            try
            {
                for (int i = 0; i < 3; i++) if (err[i] == null) store.SetUrl(store.Sources[i], url[i]);
                if (!Install.Test) App.AutoStart = auto.Checked;
                App.OnClock = clock.Checked;
            }
            catch (Exception) { ok = false; MessageBox.Show(this, "No s'ha pogut desar la configuració en aquest ordinador.", Text); } // sense el text original, que porta camins de fitxers
            if (Saved != null) Saved(this, EventArgs.Empty);
            if (ok && login == null) Close(); // si s'està connectant Google, la finestra es queda oberta
        }
    }
}
