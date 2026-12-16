// Finestra de configuració: enganxar enllaços i triar si s'obre amb Windows.
using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CalendariBarra
{
    public class Settings : Form
    {
        readonly Store store; readonly Theme th; readonly float k;
        readonly TextBox[] box = new TextBox[3]; readonly Label[] msg = new Label[3];
        readonly CheckBox auto, show, clock; readonly Button save;
        public event EventHandler Saved;
        int S(float v) { return (int)Math.Round(v * k); }

        public Settings(Store s, string hotkey, string clockState, Icon icon)
        {
            store = s; th = Theme.Current(); k = Win.Scale(Cursor.Position);
            Text = "Configuració del calendari"; Icon = icon; AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterScreen;
            BackColor = th.Back; ForeColor = th.Text; Font = new Font("Segoe UI", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            ClientSize = new Size(S(560), S(508));
            string[] t = { "Google Calendar", "Moodle", "Un altre calendari (opcional)" };
            string[] h = {
                "A Google Calendar: Configuració → el teu calendari → Integra el calendari → Adreça secreta en format iCal.",
                "L'enllaç d'exportació del Moodle, el mateix que vas afegir a Google.",
                "Qualsevol altre enllaç .ics, per exemple un calendari de festius." };
            int y = S(18);
            for (int i = 0; i < 3; i++)
            {
                Lab(t[i], y, S(22), th.Text, true);
                Label help = Lab(h[i], y + S(22), S(i == 0 ? 38 : 20), th.Soft, false);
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
            Lab("Versió " + App.Version + Install.Tag, y + S(116), S(20), th.Faint, false).Width = S(200);
            save = new Button { Text = "Comprovar i desar", Width = S(170), Height = S(36), Left = S(370), Top = y + S(108), FlatStyle = FlatStyle.Flat, BackColor = th.Accent, ForeColor = th.OnAccent };
            save.FlatAppearance.BorderSize = 0; save.Click += Save; Controls.Add(save); AcceptButton = save;
            ClientSize = new Size(S(560), save.Bottom + S(20));
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Win.Attr(Handle, 20, th.Dark ? 1 : 0); }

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
                    catch (Exception ex) { err[i] = ex.Message; }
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
            catch (Exception ex) { ok = false; MessageBox.Show(this, "No s'ha pogut desar: " + ex.Message, Text); }
            if (Saved != null) Saved(this, EventArgs.Empty);
            if (ok) Close();
        }
    }
}
