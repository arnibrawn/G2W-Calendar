// La finestra que surt sobre la barra de tasques: mes a dalt, agenda a baix.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CalendariBarra
{
    public class Flyout : Form
    {
        const int W = 360, MaxH = 720, Pad = 16, GridTop = 128, Row = 40;
        const TextFormatFlags Base = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.PreserveGraphicsClipping;

        readonly Store store;
        public event EventHandler SettingsWanted, RefreshWanted;
        /// <summary>El botó "+" o Ctrl + N: crear un esdeveniment el dia triat (Selected).</summary>
        public event EventHandler NewWanted;
        /// <summary>S'ha clicat un esdeveniment de Google (de l'API): obrir-lo per editar-lo.</summary>
        public event Action<Occ> EditWanted;
        /// <summary>Quins dies es mostren (hora local): si Google no els té baixats, es demanen.</summary>
        public event Action<DateTime, DateTime> RangeShown;
        public DateTime HiddenAt = DateTime.MinValue;
        public bool Busy;

        Theme th = Theme.Current();
        float k = 1f;
        Font fSmall, fText, fBold, fTitle;
        DateTime month, sel = DateTime.Today;
        int scroll, contentH;
        string hover;
        readonly Dictionary<DateTime, List<Occ>> days = new Dictionary<DateTime, List<Occ>>();
        List<Occ> next = new List<Occ>();
        class Hit { public Rectangle R; public string Id; public Action Do; }
        readonly Timer slide = new Timer { Interval = 10 };
        DateTime slideStart; Rectangle home;
        /// <summary>On quedarà la finestra quan acabi l'animació.</summary>
        public Rectangle Home { get { return home; } }
        readonly List<Hit> hits = new List<Hit>();

        public Flyout(Store s)
        {
            store = s;
            Text = "Calendari"; AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; KeyPreview = true;
            StartPosition = FormStartPosition.Manual;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            month = First(DateTime.Today);
            slide.Tick += delegate { Slide(); };
        }

        void Slide()
        {
            double t = Math.Min(1, (DateTime.UtcNow - slideStart).TotalMilliseconds / 160), e = Math.Pow(1 - t, 3);
            Location = new Point(home.X, home.Y + (int)Math.Round(S(40) * e));
            if (t >= 1) slide.Stop();
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; /* fora d'Alt+Tab */ p.ClassStyle |= 0x20000; /* ombra */ return p; }
        }

        static DateTime First(DateTime d) { return new DateTime(d.Year, d.Month, 1); }
        DateTime GridStart { get { return month.AddDays(-(((int)month.DayOfWeek + 6) % 7)); } }
        int S(float v) { return (int)Math.Round(v * k); }

        /// <summary>El dia triat.</summary>
        public DateTime Selected { get { return sel; } }

        public void Open(Point near) { Open(near, DateTime.Today); }

        /// <summary>L'obre amb un dia triat (després de crear-hi un esdeveniment).</summary>
        public void Open(Point near, DateTime day)
        {
            Screen sc = Screen.FromPoint(near);
            k = Win.Scale(new Point(sc.Bounds.X + sc.Bounds.Width / 2, sc.Bounds.Y + sc.Bounds.Height / 2));
            th = Theme.Current(); BackColor = th.Back;
            Fonts();
            sel = day.Date; month = First(sel); scroll = 0; hover = null;
            Reload();
            Rectangle wa = sc.WorkingArea; int m = S(12);
            int h = Math.Min(S(MaxH), wa.Height - 2 * m);
            home = new Rectangle(wa.Right - S(W) - m, wa.Bottom - h - m, S(W), h);
            bool move = !Visible && Win.Animations;
            Bounds = move ? new Rectangle(home.X, home.Y + S(40), home.Width, home.Height) : home;
            Win.Attr(Handle, 33, 2);  // cantonades arrodonides (Windows 11)
            Win.Attr(Handle, 20, th.Dark ? 1 : 0);
            Color b = Theme.Mix(th.Text, th.Back, .8); Win.Attr(Handle, 34, b.R | b.G << 8 | b.B << 16);
            Show(); Activate(); Win.ToFront(Handle);
            Invalidate();
            if (move) { slideStart = DateTime.UtcNow; slide.Start(); }
        }

        void Fonts()
        {
            foreach (Font f in new[] { fSmall, fText, fBold, fTitle }) if (f != null) f.Dispose();
            fSmall = new Font("Segoe UI", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            fText = new Font("Segoe UI", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            fBold = new Font("Segoe UI Semibold", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            fTitle = new Font("Segoe UI Semibold", 20 * k, FontStyle.Regular, GraphicsUnit.Pixel);
        }

        public void Reload()
        {
            days.Clear();
            DateTime a = GridStart, b = a.AddDays(42);
            if (sel < a) a = sel; if (sel >= b) b = sel.AddDays(1);
            foreach (Occ o in store.Between(a, b))
            {
                DateTime last = o.End > o.Start ? o.End.AddTicks(-1).Date : o.Start.Date;
                for (DateTime d = o.Start.Date < a ? a : o.Start.Date; d <= last && d < b; d = d.AddDays(1))
                {
                    List<Occ> l;
                    if (!days.TryGetValue(d, out l)) days[d] = l = new List<Occ>();
                    l.Add(o);
                }
            }
            next = store.Between(sel.AddDays(1), sel.AddDays(60));
            var seen = new HashSet<string>(); // una classe setmanal només hi surt un cop
            next.RemoveAll(delegate(Occ o) { return o.Start.Date <= sel || !seen.Add(o.Source + "|" + o.Title); });
            if (next.Count > 6) next.RemoveRange(6, next.Count - 6);
            Invalidate();
            if (RangeShown != null) RangeShown(a, b > sel.AddDays(61) ? b : sel.AddDays(61));
        }

        void Pick(DateTime d) { sel = d.Date; month = First(d); scroll = 0; Reload(); }
        void Go(int months)
        {
            month = month.AddMonths(months);
            if (month.Year < 1990 || month.Year > 2100) month = First(DateTime.Today);
            Reload();
        }

        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Dismiss(); }
        public void Dismiss() { if (Visible) { HiddenAt = DateTime.UtcNow; slide.Stop(); Hide(); } }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Dismiss(); }
            base.OnFormClosing(e);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            switch (key)
            {
                case Keys.Escape: Dismiss(); return true;
                case Keys.Left: Pick(sel.AddDays(-1)); return true;
                case Keys.Right: Pick(sel.AddDays(1)); return true;
                case Keys.Up: Pick(sel.AddDays(-7)); return true;
                case Keys.Down: Pick(sel.AddDays(7)); return true;
                case Keys.PageUp: Go(-1); return true;
                case Keys.PageDown: Go(1); return true;
                case Keys.Home: Pick(DateTime.Today); return true;
                case Keys.F5: Raise(RefreshWanted); return true;
                case Keys.Control | Keys.N: Raise(NewWanted); return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }

        void Raise(EventHandler h) { if (h != null) h(this, EventArgs.Empty); }

        Hit At(Point p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].R.Contains(p)) return hits[i]; return null; }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Hit h = At(e.Location); string id = h == null ? null : h.Id;
            if (id != hover) { hover = id; Cursor = h != null && (id[0] == 'e' || id[0] == 'l') ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { hover = null; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Hit h = At(e.Location); if (h != null) h.Do(); } }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (e.Y < AgendaTop) { Go(e.Delta > 0 ? -1 : 1); return; }
            scroll = Math.Max(0, Math.Min(Math.Max(0, contentH - AgendaH), scroll - Math.Sign(e.Delta) * S(48)));
            hover = null; Invalidate();
        }

        int AgendaTop { get { return S(GridTop + 6 * Row + 10); } }
        int AgendaH { get { return Height - S(48) - AgendaTop; } }

        void Put(Rectangle r, string id, Action a) { hits.Add(new Hit { R = r, Id = id, Do = a }); }
        void Str(Graphics g, string s, Font f, Color c, Rectangle r, TextFormatFlags fl) { TextRenderer.DrawText(g, s, f, r, c, Base | fl); }
        static void Fill(Graphics g, Color c, RectangleF r, float d) { using (var b = new SolidBrush(c)) using (GraphicsPath p = Win.Round(r, d)) g.FillPath(b, p); }

        void Chevron(Graphics g, Rectangle r, int dir, string id, Action a)
        {
            if (hover == id) Fill(g, th.Hover, r, S(8));
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, u = 4.5f * k;
            using (var p = new Pen(th.Soft, 1.6f * k)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLines(p, new[] { new PointF(cx - u, cy + dir * u / 2), new PointF(cx, cy - dir * u / 2), new PointF(cx + u, cy + dir * u / 2) }); }
            Put(r, id, a);
        }

        const TextFormatFlags Mid = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine, Center = Mid | TextFormatFlags.HorizontalCenter;

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(th.Back); hits.Clear();
            if (fText == null) Fonts();
            int pad = S(Pad), w = Width - 2 * pad;
            DateTime today = DateTime.Today;

            // Capçalera
            // Amb tres botons, els dies amb el nom més llarg no hi cabrien: la lletra s'encongeix una mica
            string head = Cat.Up(Cat.Day(today)); var hr = new Rectangle(pad, S(12), w - S(112), S(36));
            Font hf = fTitle;
            for (float px = 19; px >= 15 && TextRenderer.MeasureText(g, head, hf, Size.Empty, Base).Width > hr.Width; px--)
            {
                if (hf != fTitle) hf.Dispose();
                hf = new Font("Segoe UI Semibold", px * k, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            Str(g, head, hf, th.Text, hr, Mid | TextFormatFlags.EndEllipsis);
            if (hf != fTitle) hf.Dispose();
            var gear = new Rectangle(Width - pad - S(32), S(14), S(32), S(32));
            if (hover == "gear") Fill(g, th.Hover, gear, S(8));
            Gear(g, gear); Put(gear, "gear", delegate { Raise(SettingsWanted); });
            var bell = new Rectangle(gear.X - S(36), gear.Y, gear.Width, gear.Height);
            if (hover == "bell") Fill(g, th.Hover, bell, S(8));
            Bell(g, bell); Put(bell, "bell", delegate { Dismiss(); Win.Notifications(); });
            var plus = new Rectangle(bell.X - S(36), gear.Y, gear.Width, gear.Height);
            if (hover == "plus") Fill(g, th.Hover, plus, S(8));
            Plus(g, plus); Put(plus, "plus", delegate { Raise(NewWanted); });
            using (var p = new Pen(th.Line)) g.DrawLine(p, 0, S(56), Width, S(56));

            // Mes
            var mr = new Rectangle(pad - S(8), S(64), S(210), S(32));
            if (hover == "month") Fill(g, th.Hover, mr, S(8));
            Str(g, Cat.Month(month), fBold, th.Text, new Rectangle(pad, mr.Y, mr.Width, mr.Height), Mid);
            Put(mr, "month", delegate { Pick(DateTime.Today); });
            Chevron(g, new Rectangle(Width - pad - S(68), S(64), S(32), S(32)), 1, "prev", delegate { Go(-1); });
            Chevron(g, new Rectangle(Width - pad - S(32), S(64), S(32), S(32)), -1, "next", delegate { Go(1); });

            float cw = w / 7f;
            for (int i = 0; i < 7; i++)
                Str(g, Cat.Short[i], fSmall, th.Soft, Rectangle.Round(new RectangleF(pad + i * cw, S(102), cw, S(24))), Center);
            DateTime d0 = GridStart;
            for (int i = 0; i < 42; i++)
            {
                DateTime d = d0.AddDays(i);
                var cell = Rectangle.Round(new RectangleF(pad + i % 7 * cw, S(GridTop) + i / 7 * S(Row), cw, S(Row)));
                var disc = new RectangleF(cell.X + cell.Width / 2f - 18 * k, cell.Y + cell.Height / 2f - 18 * k, 36 * k, 36 * k);
                string id = "d" + i; bool isToday = d == today;
                if (isToday) Fill(g, th.Accent, disc, 36 * k);
                else if (hover == id) Fill(g, th.Hover, disc, 36 * k);
                if (d == sel && !isToday) using (var p = new Pen(th.Accent, 1.5f * k)) g.DrawEllipse(p, RectangleF.Inflate(disc, -1, -1));
                List<Occ> l; days.TryGetValue(d, out l);
                Str(g, d.Day.ToString(), isToday ? fBold : fText, isToday ? th.OnAccent : d.Month == month.Month ? th.Text : th.Faint, cell, Center);
                if (l != null)
                {
                    var src = new List<int>();
                    foreach (Occ o in l) if (!src.Contains(o.Source)) src.Add(o.Source);
                    float x = cell.X + cell.Width / 2f - (src.Count * 7 - 2) * k / 2;
                    foreach (int s in src) { using (var b = new SolidBrush(isToday ? th.OnAccent : th.Src[s])) g.FillEllipse(b, x, cell.Y + 30 * k, 5 * k, 5 * k); x += 7 * k; }
                }
                DateTime pick = d;
                Put(cell, id, delegate { Pick(pick); });
            }

            // Agenda
            int top = AgendaTop;
            using (var p = new Pen(th.Line)) g.DrawLine(p, 0, top, Width, top);
            var clip = new Rectangle(0, top + 1, Width, AgendaH - 1);
            g.SetClip(clip);
            int y = top + S(12) - scroll;
            if (!store.Configured)
            {
                Str(g, "Encara no hi ha cap calendari", fBold, th.Text, new Rectangle(pad, y, w, S(24)), Mid); y += S(28);
                Str(g, "Connecta el teu Google Calendar o enganxa-hi els enllaços dels calendaris.", fText, th.Soft, new Rectangle(pad, y, w, S(44)), TextFormatFlags.WordBreak); y += S(54);
                var b = new Rectangle(pad, y, S(168), S(34));
                Fill(g, hover == "setup" ? Theme.Mix(th.Accent, th.Back, .12) : th.Accent, b, S(8));
                Str(g, "Afegir calendaris", fBold, th.OnAccent, b, Center);
                Put(b, "setup", delegate { Raise(SettingsWanted); });
                y += S(40);
            }
            else
            {
                string rel = Cat.Relative(sel);
                Str(g, rel == null ? Cat.Up(Cat.Day(sel)) : rel, fBold, th.Text, new Rectangle(pad, y, w, S(22)), Mid); y += S(28);
                List<Occ> l;
                if (days.TryGetValue(sel, out l)) { int i = 0; foreach (Occ o in l) y = Item(g, o, sel, y, "e" + i++, clip); }
                else { Str(g, "Res programat", fText, th.Soft, new Rectangle(pad, y, w, S(22)), Mid); y += S(30); }
                if (next.Count > 0)
                {
                    y += S(8);
                    Str(g, "Pròximament", fBold, th.Text, new Rectangle(pad, y, w, S(22)), Mid); y += S(28);
                    int i = 0; foreach (Occ o in next) y = Item(g, o, null, y, "en" + i++, clip);
                }
            }
            contentH = y + scroll - top + S(4);
            if (contentH > AgendaH)
            {
                float th2 = AgendaH * (AgendaH / (float)contentH);
                Fill(g, Theme.Mix(th.Faint, th.Back, .35), new RectangleF(Width - 7 * k, top + 3 + (AgendaH - th2 - 6) * scroll / Math.Max(1, contentH - AgendaH), 3 * k, th2), 3 * k);
            }
            g.ResetClip();

            // Peu
            int fy = Height - S(48);
            using (var p = new Pen(th.Line)) g.DrawLine(p, 0, fy, Width, fy);
            string gu = store.GoogleUser();
            Link(g, "Obrir Google Calendar", pad, fy, "lopen", delegate { Win.Open("https://calendar.google.com/calendar/r/day/" + sel.Year + "/" + sel.Month + "/" + sel.Day + gu); Dismiss(); });
            string state = Busy ? "Actualitzant…" : State();
            bool err = !Busy && HasError();
            var sr = new Rectangle(Width / 2, fy, Width / 2 - pad, S(48));
            Str(g, state, fSmall, err ? th.Due : hover == "state" ? th.Text : th.Soft, sr, Mid | TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
            Put(sr, "state", delegate { Raise(store.Google.Connected && store.Google.NeedsReconnect ? SettingsWanted : RefreshWanted); });
        }

        bool HasError() { foreach (Source s in store.Sources) if (store.Active(s) && s.Error != null) return true; return false; }
        string State()
        {
            // Sense permís no és el mateix que sense internet: es diu tal qual i en clicar-hi s'obre la configuració
            if (store.Google.Connected && store.Google.NeedsReconnect) return G.Reconnect;
            foreach (Source s in store.Sources) if (store.Active(s) && s.Error != null) return (s.Key == "google" ? "Google: " : s.Key == "moodle" ? "Moodle: " : "") + s.Error;
            if (store.LastOk == DateTime.MinValue) return "";
            return (store.LastOk.Date == DateTime.Today ? "Actualitzat a les " : "Actualitzat el " + store.LastOk.Day + "/" + store.LastOk.Month + " a les ") + Cat.Time(store.LastOk);
        }

        void Link(Graphics g, string s, int x, int y, string id, Action a)
        {
            var r = new Rectangle(x, y, TextRenderer.MeasureText(g, s, fText, Size.Empty, Base).Width + S(6), S(48));
            Str(g, s, fText, hover == id ? th.Text : th.Accent, r, Mid); Put(r, id, a);
        }

        int Item(Graphics g, Occ o, DateTime? day, int y, string id, Rectangle clip)
        {
            int pad = S(Pad), tx = pad + S(12), tw = Width - tx - pad;
            string when = When(o, day), sub = o.Sub;
            if (sub != "") when += " · " + sub;
            int th1 = Math.Min(2 * TextRenderer.MeasureText(g, "Ag", fText, Size.Empty, Base).Height, TextRenderer.MeasureText(g, o.Title, fText, new Size(tw, 9999), Base | TextFormatFlags.WordBreak).Height);
            int h = th1 + S(18) + S(10);
            var r = new Rectangle(pad - S(6), y, Width - 2 * pad + S(12), h);
            bool past = !o.AllDay && o.End < DateTime.Now || o.AllDay && o.End <= DateTime.Today;
            if (hover == id) Fill(g, th.Hover, r, S(8));
            Fill(g, past ? Theme.Mix(th.Src[o.Source], th.Back, .5) : th.Src[o.Source], new RectangleF(pad, y + 5 * k, 3 * k, h - 10 * k), 3 * k);
            Str(g, o.Title, fText, past ? th.Soft : th.Text, new Rectangle(tx, y + S(4), tw, th1), TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            Str(g, when, fSmall, o.Deadline && !past ? th.Due : th.Soft, new Rectangle(tx, y + S(5) + th1, tw, S(18)), Mid | TextFormatFlags.EndEllipsis);
            string gu = store.GoogleUser(); DateTime d = day ?? o.Start;
            Rectangle hr = Rectangle.Intersect(r, clip);
            if (hr.Height > 0) Put(hr, id, delegate
            {
                // Els de Google per l'API s'obren per editar-los; el Moodle, el tercer calendari i l'iCal de Google, al navegador com sempre
                if (o.Source == 0 && o.Id != null && store.Google.Connected && EditWanted != null) { Dismiss(); EditWanted(o); return; }
                Win.Open(string.IsNullOrEmpty(o.Link) ? "https://calendar.google.com/calendar/r/day/" + d.Year + "/" + d.Month + "/" + d.Day + gu : store.LinkFor(o));
                Dismiss();
            });
            return y + h + S(2);
        }

        static string When(Occ o, DateTime? day)
        {
            string pre = "";
            if (day == null) { pre = Cat.Relative(o.Start) ?? Cat.Up(Cat.Day(o.Start)); if (o.AllDay) return pre; pre += ", "; }
            if (o.AllDay) return "Tot el dia";
            if (o.Deadline) return pre + (day == null ? "venç a les " : "Venç a les ") + Cat.Time(o.Start);
            if (o.End <= o.Start) return pre + Cat.Time(o.Start);
            if (day != null && o.Start.Date < day.Value) return o.End < day.Value.AddDays(1) ? "Fins a les " + Cat.Time(o.End) : "Tot el dia";
            return pre + Cat.Time(o.Start) + " – " + Cat.Time(o.End);
        }

        void Bell(Graphics g, Rectangle r)
        {
            float x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f;
            using (var p = new Pen(th.Soft, 1.5f * k))
            using (var b = new GraphicsPath())
            {
                p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
                b.AddLine(x - 7 * k, y + 4 * k, x - 5 * k, y + 1 * k);
                b.AddLine(x - 5 * k, y + 1 * k, x - 5 * k, y - 2.5f * k);
                b.AddArc(x - 5 * k, y - 7.5f * k, 10 * k, 10 * k, 180, 180);
                b.AddLine(x + 5 * k, y + 1 * k, x + 7 * k, y + 4 * k);
                b.CloseFigure();
                g.DrawPath(p, b);
                g.DrawArc(p, x - 2.2f * k, y + 3.8f * k, 4.4f * k, 3.6f * k, 20, 140);
            }
        }

        void Plus(Graphics g, Rectangle r)
        {
            float x = r.X + r.Width / 2f, y = r.Y + r.Height / 2f, u = 6.5f * k;
            using (var p = new Pen(th.Soft, 1.5f * k))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, x - u, y, x + u, y); g.DrawLine(p, x, y - u, x, y + u);
            }
        }

        void Gear(Graphics g, Rectangle r)
        {
            // Tres controls lliscants: es llegeix bé a qualsevol mida
            using (var p = new Pen(th.Soft, 1.5f * k))
            using (var b = new SolidBrush(hover == "gear" ? th.Hover : th.Back))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                float[] kx = { 19.5f, 12.5f };
                for (int i = 0; i < 2; i++)
                {
                    float y = r.Y + (12 + i * 8) * k;
                    g.DrawLine(p, r.X + 8 * k, y, r.X + 24 * k, y);
                    var c = new RectangleF(r.X + (kx[i] - 2.7f) * k, y - 2.7f * k, 5.4f * k, 5.4f * k);
                    g.FillEllipse(b, c); g.DrawEllipse(p, c);
                }
            }
        }
    }
}
