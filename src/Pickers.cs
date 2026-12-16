// Camps de text, data i hora amb els colors de l'app (els de Windows Forms no es poden posar foscos).
// Amb el teclat: s'hi pot escriure, les fletxes amunt i avall canvien el valor i Alt + avall o F4 obre el desplegable.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace CalendariBarra
{
    /// <summary>Un camp de text amb la vora arrodonida. Si té desplegable, hi dibuixa la fletxa.</summary>
    class Field : Control
    {
        public readonly TextBox Box;
        protected readonly Theme th; protected readonly float k;
        readonly bool drop;
        bool bad, readOnly;
        Pop pop; DateTime popClosed = DateTime.MinValue;

        protected int S(float v) { return (int)Math.Round(v * k); }

        public Field(Theme th, float k, Font font, bool drop, string name)
        {
            this.th = th; this.k = k; this.drop = drop;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            TabStop = false; BackColor = th.Back; Font = font;
            Box = new TextBox { BorderStyle = BorderStyle.None, Font = font, BackColor = Inside(th), ForeColor = th.Text, AccessibleName = name, TabIndex = 0 };
            Box.GotFocus += delegate { Invalidate(); };
            Box.LostFocus += delegate { Invalidate(); };
            Box.KeyDown += Key;
            Controls.Add(Box);
            Cursor = Cursors.IBeam;
        }

        public static Color Inside(Theme th) { return Theme.Mix(th.Text, th.Back, .93); }

        /// <summary>No es pot canviar (mentre es desa).</summary>
        public bool ReadOnly { get { return readOnly; } set { readOnly = value; Box.ReadOnly = value; Box.BackColor = Inside(th); Invalidate(); } }

        /// <summary>El text no s'entén: la vora es posa del color d'avís.</summary>
        public bool Bad { get { return bad; } protected set { if (bad != value) { bad = value; Invalidate(); } } }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            if (Box == null) return; // encara s'està construint
            int right = drop ? S(32) : S(10);
            Box.SetBounds(S(10), Math.Max(0, (Height - Box.Height) / 2), Math.Max(S(20), Width - S(10) - right), Box.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            bool focus = Box.Focused;
            float w = focus || bad ? 2f * k : Math.Max(1f, k);
            var r = new RectangleF(w / 2, w / 2, Width - w - .5f, Height - w - .5f);
            using (GraphicsPath p = Win.Round(r, 8 * k))
            using (var b = new SolidBrush(Inside(th)))
            using (var pen = new Pen(bad ? th.Due : focus ? th.Accent : Theme.Mix(th.Text, th.Back, .72), w))
            {
                g.FillPath(b, p); g.DrawPath(pen, p);
            }
            if (drop)
            {
                float cx = Width - S(17), cy = Height / 2f, u = 4f * k;
                using (var p = new Pen(readOnly ? th.Faint : th.Soft, 1.5f * k))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    g.DrawLines(p, new[] { new PointF(cx - u, cy - u / 2), new PointF(cx, cy + u / 2), new PointF(cx + u, cy - u / 2) });
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Cursor = drop && e.X >= Width - S(34) ? Cursors.Default : Cursors.IBeam;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Box.Focus();
            // Si el desplegable s'acaba de tancar perquè s'ha clicat aquí, no es torna a obrir
            if (drop && e.Button == MouseButtons.Left && e.X >= Width - S(34) && (DateTime.UtcNow - popClosed).TotalMilliseconds > 250) Open();
        }

        void Key(object sender, KeyEventArgs e)
        {
            if (readOnly) return;
            if (drop && ((e.Alt && e.KeyCode == Keys.Down) || e.KeyCode == Keys.F4)) { e.Handled = e.SuppressKeyPress = true; Open(); return; }
            if (e.Alt || e.Control) return;
            int dir = e.KeyCode == Keys.Up || e.KeyCode == Keys.PageUp ? 1 : e.KeyCode == Keys.Down || e.KeyCode == Keys.PageDown ? -1 : 0;
            if (dir == 0) return;
            e.Handled = e.SuppressKeyPress = true;
            Step(dir, e.KeyCode == Keys.PageUp || e.KeyCode == Keys.PageDown);
        }

        /// <summary>Fletxa amunt (+1) o avall (-1); <paramref name="big"/> amb Re Pàg i Av Pàg.</summary>
        protected virtual void Step(int dir, bool big) { }
        /// <summary>El contingut del desplegable, o null.</summary>
        protected virtual Control Popup(Action<object> pick) { return null; }
        protected virtual void Picked(object value) { }

        void Open()
        {
            if (readOnly || pop != null) return;
            Commit();
            Pop p = null;
            Control c = Popup(delegate(object v) { if (p != null) p.Close(); Picked(v); Box.Focus(); Box.SelectAll(); });
            if (c == null) return;
            p = new Pop(this, c, th);
            p.FormClosed += delegate { pop = null; popClosed = DateTime.UtcNow; };
            pop = p;
            p.Show(FindForm());
        }

        /// <summary>Llegeix el que s'ha escrit. Diu si s'entén.</summary>
        public virtual bool Commit() { return true; }
    }

    /// <summary>Un dia. Es mostra com "dc. 16/12/2026"; s'hi pot escriure 16/12/2026, 16/12/26, 16/12 o 2026-12-16.</summary>
    class DateBox : Field
    {
        DateTime value;
        public event EventHandler ValueChanged;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public DateBox(Theme th, float k, Font font, string name, DateTime v) : base(th, k, font, true, name)
        {
            value = v.Date; Box.Text = Format(value);
            Box.Leave += delegate { Commit(); };
        }

        public DateTime Value { get { return value; } }

        public static string Format(DateTime d) { return Cat.Short[((int)d.DayOfWeek + 6) % 7] + ". " + d.ToString("dd/MM/yyyy", Inv); }

        /// <summary>Posa un valor. Només avisa amb ValueChanged si <paramref name="notify"/> i ha canviat.</summary>
        public void Set(DateTime d, bool notify)
        {
            bool changed = d.Date != value;
            value = d.Date; Box.Text = Format(value); Bad = false;
            if (changed && notify && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        public override bool Commit()
        {
            DateTime d;
            if (!Parse(Box.Text, DateTime.Today, out d)) { Bad = true; return false; }
            Set(d, true);
            return true;
        }

        protected override void Step(int dir, bool big)
        {
            if (!Commit()) return;
            Set(big ? value.AddMonths(dir) : value.AddDays(dir), true);
            Box.SelectAll();
        }

        protected override Control Popup(Action<object> pick)
        {
            var g = new MonthGrid(th, k, value);
            g.Picked += delegate(DateTime d) { pick(d); };
            return g;
        }

        protected override void Picked(object v) { Set((DateTime)v, true); }

        public static bool Parse(string s, DateTime today, out DateTime d)
        {
            d = DateTime.MinValue;
            s = (s ?? "").Trim();
            int i = 0;
            while (i < s.Length && !char.IsDigit(s[i])) i++; // "dc. 16/12/2026": el dia de la setmana no compta
            string[] p = s.Substring(i).Split(new[] { '/', '-', '.', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 2 || p.Length > 3) return false;
            var n = new int[p.Length];
            for (int j = 0; j < p.Length; j++) if (p[j].Length > 4 || !int.TryParse(p[j], NumberStyles.None, Inv, out n[j])) return false;
            int day, mon, year;
            if (p[0].Length == 4) { if (p.Length != 3) return false; year = n[0]; mon = n[1]; day = n[2]; }
            else { day = n[0]; mon = n[1]; year = p.Length == 3 ? n[2] : today.Year; if (p.Length == 3 && p[2].Length <= 2) year += 2000; }
            if (year < 1971 || year > 2200 || mon < 1 || mon > 12 || day < 1 || day > DateTime.DaysInMonth(year, mon)) return false;
            d = new DateTime(year, mon, day);
            return true;
        }
    }

    /// <summary>Una hora del dia. S'hi pot escriure 9:30, 9.30, 9h30, 930 o 9.</summary>
    class TimeBox : Field
    {
        TimeSpan value;
        public event EventHandler ValueChanged;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public TimeBox(Theme th, float k, Font font, string name, TimeSpan v) : base(th, k, font, true, name)
        {
            value = v; Box.Text = Format(value);
            Box.Leave += delegate { Commit(); };
        }

        public TimeSpan Value { get { return value; } }

        public static string Format(TimeSpan t) { return ((int)t.TotalHours % 24).ToString("00", Inv) + ":" + t.Minutes.ToString("00", Inv); }

        public void Set(TimeSpan t, bool notify)
        {
            bool changed = t != value;
            value = t; Box.Text = Format(value); Bad = false;
            if (changed && notify && ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }

        public override bool Commit()
        {
            TimeSpan t;
            if (!Parse(Box.Text, out t)) { Bad = true; return false; }
            Set(t, true);
            return true;
        }

        protected override void Step(int dir, bool big)
        {
            if (!Commit()) return;
            Set(Stepped(value, dir, big), true);
            Box.SelectAll();
        }

        /// <summary>A la següent (o l'anterior) hora múltiple de 15 minuts; d'una hora sencera, si <paramref name="big"/>.</summary>
        public static TimeSpan Stepped(TimeSpan v, int dir, bool big)
        {
            int min = (int)v.TotalMinutes, step = big ? 60 : 15;
            int n = dir > 0 ? (min / step + 1) * step : ((min + step - 1) / step - 1) * step;
            n = ((n % 1440) + 1440) % 1440;
            return TimeSpan.FromMinutes(n);
        }

        protected override Control Popup(Action<object> pick)
        {
            var l = new TimeList(th, k, Font, value);
            l.Picked += delegate(TimeSpan t) { pick(t); };
            return l;
        }

        protected override void Picked(object v) { Set((TimeSpan)v, true); }

        public static bool Parse(string s, out TimeSpan t)
        {
            t = TimeSpan.Zero;
            s = (s ?? "").Trim().ToLowerInvariant().Replace(" ", "");
            if (s.EndsWith("h")) s = s.Substring(0, s.Length - 1);
            string hs, ms;
            int sep = s.IndexOfAny(new[] { ':', '.', 'h', ',' });
            if (sep >= 0) { hs = s.Substring(0, sep); ms = s.Substring(sep + 1); if (ms == "") ms = "00"; }
            else if (s.Length <= 2) { hs = s; ms = "00"; }
            else if (s.Length <= 4) { hs = s.Substring(0, s.Length - 2); ms = s.Substring(s.Length - 2); }
            else return false;
            int h, m;
            if (hs.Length == 0 || hs.Length > 2 || ms.Length != 2) return false;
            if (!int.TryParse(hs, NumberStyles.None, Inv, out h) || !int.TryParse(ms, NumberStyles.None, Inv, out m) || h > 23 || m > 59) return false;
            t = new TimeSpan(h, m, 0);
            return true;
        }
    }

    /// <summary>La finestreta del desplegable. Es tanca en triar, amb Esc o en clicar a fora.</summary>
    class Pop : Form
    {
        readonly Control content; readonly Theme th;
        bool closing;
        public Pop(Control field, Control content, Theme th)
        {
            this.content = content; this.th = th;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; KeyPreview = true;
            AutoScaleMode = AutoScaleMode.None; BackColor = th.Back;
            ClientSize = content.Size; content.Location = Point.Empty;
            Controls.Add(content);
            Rectangle wa = Screen.FromControl(field).WorkingArea;
            Point top = field.PointToScreen(Point.Empty);
            int y = top.Y + field.Height + 4;
            if (y + Height > wa.Bottom) y = top.Y - Height - 4; // no hi cap a sota: a sobre
            Location = new Point(Math.Max(wa.Left, Math.Min(top.X, wa.Right - Width)), Math.Max(wa.Top, y));
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams p = base.CreateParams; p.ExStyle |= 0x80; p.ClassStyle |= 0x20000; return p; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Win.Attr(Handle, 33, 2); Win.Attr(Handle, 20, th.Dark ? 1 : 0);
            Color b = Theme.Mix(th.Text, th.Back, .8); Win.Attr(Handle, 34, b.R | b.G << 8 | b.B << 16);
        }

        protected override void OnShown(EventArgs e) { base.OnShown(e); content.Focus(); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!closing) Close(); }
        protected override void OnFormClosing(FormClosingEventArgs e) { closing = true; base.OnFormClosing(e); }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape) { Close(); return true; }
            if (key == Keys.Enter || key == Keys.Space) { var c = content as IPick; if (c != null) { c.PickCurrent(); return true; } }
            return base.ProcessCmdKey(ref msg, key);
        }
    }

    interface IPick { void PickCurrent(); }

    /// <summary>Un mes per triar-hi un dia, com el del calendari.</summary>
    class MonthGrid : Control, IPick
    {
        const int Cell = 36, Pad = 8, Head = 40, Week = 24;
        readonly Theme th; readonly float k; readonly Font fText, fBold, fSmall;
        DateTime month, cur; int hover = -1;
        public event Action<DateTime> Picked;
        int S(float v) { return (int)Math.Round(v * k); }

        public MonthGrid(Theme th, float k, DateTime value)
        {
            this.th = th; this.k = k;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
            TabStop = true; BackColor = th.Back; AccessibleName = "Tria un dia"; AccessibleRole = AccessibleRole.Table;
            fText = new Font("Segoe UI", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            fBold = new Font("Segoe UI Semibold", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            fSmall = new Font("Segoe UI", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel);
            Size = new Size(S(2 * Pad + 7 * Cell), S(Head + Week + 6 * Cell + Pad));
            Go(value.Date);
        }

        protected override void Dispose(bool disposing) { if (disposing) { fText.Dispose(); fBold.Dispose(); fSmall.Dispose(); } base.Dispose(disposing); }

        DateTime GridStart { get { return month.AddDays(-(((int)month.DayOfWeek + 6) % 7)); } }
        Rectangle CellAt(int i) { return new Rectangle(S(Pad) + i % 7 * S(Cell), S(Head + Week) + i / 7 * S(Cell), S(Cell), S(Cell)); }
        Rectangle Prev { get { return new Rectangle(Width - S(Pad) - S(68), S(4), S(32), S(32)); } }
        Rectangle Next { get { return new Rectangle(Width - S(Pad) - S(32), S(4), S(32), S(32)); } }

        void Go(DateTime d)
        {
            if (d.Year < 1971 || d.Year > 2200) return;
            cur = d; month = new DateTime(d.Year, d.Month, 1);
            AccessibleDescription = Cat.Day(cur) + " del " + cur.Year;
            Invalidate();
        }

        public void PickCurrent() { if (Picked != null) Picked(cur); }

        protected override bool IsInputKey(Keys k2)
        {
            switch (k2 & Keys.KeyCode) { case Keys.Left: case Keys.Right: case Keys.Up: case Keys.Down: case Keys.PageUp: case Keys.PageDown: case Keys.Home: return true; }
            return base.IsInputKey(k2);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Left: Go(cur.AddDays(-1)); break;
                case Keys.Right: Go(cur.AddDays(1)); break;
                case Keys.Up: Go(cur.AddDays(-7)); break;
                case Keys.Down: Go(cur.AddDays(7)); break;
                case Keys.PageUp: Go(cur.AddMonths(-1)); break;
                case Keys.PageDown: Go(cur.AddMonths(1)); break;
                case Keys.Home: Go(DateTime.Today); break;
                default: base.OnKeyDown(e); return;
            }
            e.Handled = true;
        }

        int At(Point p)
        {
            if (Prev.Contains(p)) return 100;
            if (Next.Contains(p)) return 101;
            for (int i = 0; i < 42; i++) if (CellAt(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.Location); if (h != hover) { hover = h; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button != MouseButtons.Left) return;
            int h = At(e.Location);
            if (h == 100) Go(cur.AddMonths(-1));
            else if (h == 101) Go(cur.AddMonths(1));
            else if (h >= 0) { cur = GridStart.AddDays(h); PickCurrent(); }
        }
        protected override void OnMouseWheel(MouseEventArgs e) { Go(cur.AddMonths(e.Delta > 0 ? -1 : 1)); }

        static void Fill(Graphics g, Color c, RectangleF r, float d) { using (var b = new SolidBrush(c)) using (GraphicsPath p = Win.Round(r, d)) g.FillPath(b, p); }
        const TextFormatFlags Mid = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine, Center = Mid | TextFormatFlags.HorizontalCenter;

        void Chevron(Graphics g, Rectangle r, int dir, bool on)
        {
            if (on) Fill(g, th.Hover, r, S(8));
            float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f, u = 4.5f * k;
            using (var p = new Pen(th.Soft, 1.6f * k)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLines(p, new[] { new PointF(cx - u, cy + dir * u / 2), new PointF(cx, cy - dir * u / 2), new PointF(cx + u, cy + dir * u / 2) }); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(th.Back);
            TextRenderer.DrawText(g, Cat.Month(month), fBold, new Rectangle(S(Pad + 6), S(4), Width - S(90), S(32)), th.Text, Mid);
            Chevron(g, Prev, 1, hover == 100); Chevron(g, Next, -1, hover == 101);
            for (int i = 0; i < 7; i++) TextRenderer.DrawText(g, Cat.Short[i], fSmall, new Rectangle(S(Pad) + i * S(Cell), S(Head), S(Cell), S(Week)), th.Soft, Center);
            DateTime d0 = GridStart, today = DateTime.Today;
            for (int i = 0; i < 42; i++)
            {
                DateTime d = d0.AddDays(i); Rectangle c = CellAt(i);
                var disc = new RectangleF(c.X + c.Width / 2f - 16 * k, c.Y + c.Height / 2f - 16 * k, 32 * k, 32 * k);
                bool on = d == cur;
                if (on) Fill(g, th.Accent, disc, 32 * k);
                else if (hover == i) Fill(g, th.Hover, disc, 32 * k);
                if (d == today && !on) using (var p = new Pen(th.Accent, 1.5f * k)) g.DrawEllipse(p, RectangleF.Inflate(disc, -1, -1));
                TextRenderer.DrawText(g, d.Day.ToString(), on ? fBold : fText, c, on ? th.OnAccent : d.Month == month.Month ? th.Text : th.Faint, Center);
            }
            if (Focused) using (var p = new Pen(th.Accent, Math.Max(1f, k))) { p.DashStyle = DashStyle.Dot; g.DrawRectangle(p, CellAt((cur - d0).Days)); }
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    }

    /// <summary>Les hores del dia cada mitja hora.</summary>
    class TimeList : ListBox, IPick
    {
        readonly Theme th; readonly float k; readonly int start;
        public event Action<TimeSpan> Picked;

        public TimeList(Theme th, float k, Font font, TimeSpan value)
        {
            this.th = th; this.k = k;
            DrawMode = DrawMode.OwnerDrawFixed; BorderStyle = BorderStyle.None; IntegralHeight = false;
            Font = font; ItemHeight = (int)Math.Round(30 * k); BackColor = th.Back; ForeColor = th.Text; AccessibleName = "Tria una hora";
            for (int m = 0; m < 1440; m += 30) Items.Add(TimeBox.Format(TimeSpan.FromMinutes(m)));
            start = Math.Min(47, (int)Math.Ceiling(value.TotalMinutes / 30));
            Size = new Size((int)Math.Round(120 * k), ItemHeight * 8);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (th.Dark) Win.DarkScroll(Handle);
            SelectedIndex = start; TopIndex = Math.Max(0, start - 3);
        }

        public void PickCurrent() { if (SelectedIndex >= 0 && Picked != null) Picked(TimeSpan.FromMinutes(30 * SelectedIndex)); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int i = IndexFromPoint(e.Location);
            if (e.Button == MouseButtons.Left && i >= 0) { SelectedIndex = i; PickCurrent(); }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool on = (e.State & DrawItemState.Selected) != 0;
            using (var b = new SolidBrush(on ? th.Accent : th.Back)) e.Graphics.FillRectangle(b, e.Bounds);
            var r = new Rectangle(e.Bounds.X + (int)Math.Round(14 * k), e.Bounds.Y, e.Bounds.Width, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, (string)Items[e.Index], Font, r, on ? th.OnAccent : th.Text, TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }
}
