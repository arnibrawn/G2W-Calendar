// Colors i funcions de Windows
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace CalendariBarra
{
    public class Theme
    {
        public bool Dark;
        public Color Back, Text, Soft, Faint, Line, Hover, Accent, OnAccent, Due;
        public Color[] Src;

        public static Theme Current()
        {
            const string P = @"Software\Microsoft\Windows\CurrentVersion\";
            bool light = Dword(P + @"Themes\Personalize", "SystemUsesLightTheme", 0) == 1;
            bool tinted = Dword(P + @"Themes\Personalize", "ColorPrevalence", 0) == 1;
            byte[] pal = null;
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(P + @"Explorer\Accent")) if (k != null) pal = k.GetValue("AccentPalette") as byte[]; }
            catch (Exception) { }
            if (pal == null || pal.Length < 28) pal = new byte[] { 153,235,255,0, 76,194,255,0, 0,145,248,0, 0,120,212,0, 0,103,192,0, 0,62,146,0, 0,26,104,0 };
            return Make(!light, tinted && !light, pal);
        }

        static Color Pal(byte[] p, int i) { return Color.FromArgb(p[i * 4], p[i * 4 + 1], p[i * 4 + 2]); }

        public static Theme Make(bool dark, bool tinted, byte[] pal)
        {
            var t = new Theme { Dark = dark };
            if (dark)
            {
                // Si la barra de tasques va del color d'èmfasi, la finestra també
                t.Back = tinted ? Mix(Pal(pal, 5), Color.FromArgb(32, 32, 32), .18) : Color.FromArgb(36, 36, 36);
                t.Text = Color.White;
                t.Soft = Mix(Color.White, t.Back, .24); t.Faint = Mix(Color.White, t.Back, .56);
                t.Line = Mix(Color.White, t.Back, .87); t.Hover = Mix(Color.White, t.Back, .91);
                t.Accent = Pal(pal, 1); t.OnAccent = Color.Black;
                t.Due = Color.FromArgb(255, 176, 92);
                t.Src = new[] { t.Accent, t.Due, Color.FromArgb(190, 170, 255) };
            }
            else
            {
                t.Back = Color.FromArgb(243, 243, 243); t.Text = Color.FromArgb(26, 26, 26);
                t.Soft = Color.FromArgb(90, 90, 90); t.Faint = Color.FromArgb(140, 140, 140);
                t.Line = Color.FromArgb(222, 222, 222); t.Hover = Color.FromArgb(230, 230, 230);
                t.Accent = Pal(pal, 4); t.OnAccent = Color.White;
                t.Due = Color.FromArgb(180, 83, 9);
                t.Src = new[] { t.Accent, t.Due, Color.FromArgb(110, 80, 200) };
            }
            return t;
        }

        public static Color Mix(Color a, Color b, double f)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * f), (int)(a.G + (b.G - a.G) * f), (int)(a.B + (b.B - a.B) * f));
        }

        static int Dword(string path, string name, int def)
        {
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(path)) { object v = k == null ? null : k.GetValue(name); return v is int ? (int)v : def; } }
            catch (Exception) { return def; }
        }
    }

    public static class Win
    {
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr mon, int type, out uint x, out uint y);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point p, uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);

        [DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, uint data, IntPtr extra);

        /// <summary>Windows només deixa passar al davant el programa que ha rebut l'última entrada: se n'envia una de buida.</summary>
        public static void ToFront(IntPtr h) { if (!IsWindows) return; mouse_event(0, 0, 0, 0, IntPtr.Zero); SetForegroundWindow(h); }

        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, IntPtr extra);

        /// <summary>Win + N: el centre de notificacions de Windows 11 (Win + A al Windows 10).</summary>
        public static void Notifications()
        {
            if (!IsWindows) return;
            byte n = (byte)(Environment.OSVersion.Version.Build >= 22000 ? 0x4E : 0x41);
            keybd_event(0x5B, 0, 1, IntPtr.Zero); keybd_event(n, 0, 0, IntPtr.Zero);
            keybd_event(n, 0, 2, IntPtr.Zero); keybd_event(0x5B, 0, 3, IntPtr.Zero);
        }

        [DllImport("user32.dll")] static extern bool SystemParametersInfo(uint action, uint p, ref int v, uint flags);
        /// <summary>Respecta l'opció d'accessibilitat "Efectes d'animació" de Windows.</summary>
        public static bool Animations { get { int v = 1; try { if (IsWindows) SystemParametersInfo(0x1042, 0, ref v, 0); } catch (Exception) { } return v != 0; } }

        public static bool IsWindows { get { return Environment.OSVersion.Platform == PlatformID.Win32NT; } }

        public static void DpiAware() { try { if (IsWindows) SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch (Exception) { } }

        public static float Scale(Point p)
        {
            try
            {
                uint x, y;
                if (IsWindows && GetDpiForMonitor(MonitorFromPoint(p, 2), 0, out x, out y) == 0) return x / 96f;
            }
            catch (Exception) { }
            return 1f;
        }

        public static void Attr(IntPtr h, int attr, int v) { try { if (IsWindows) DwmSetWindowAttribute(h, attr, ref v, 4); } catch (Exception) { } }

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string idList);
        /// <summary>Barres de desplaçament fosques en una llista (Windows 10 1809 o posterior; si no, es queden com són).</summary>
        public static void DarkScroll(IntPtr h) { try { if (IsWindows) SetWindowTheme(h, "DarkMode_Explorer", null); } catch (Exception) { } }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, string l);
        /// <summary>El text gris que es veu en un camp buit.</summary>
        public static void Cue(IntPtr textBox, string text) { try { if (IsWindows) SendMessage(textBox, 0x1501, (IntPtr)1, text); } catch (Exception) { } }

        public static void Open(string url) { TryOpen(url); }

        /// <summary>Obre l'adreça al navegador. Diu si s'ha pogut.</summary>
        public static bool TryOpen(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http")) return false;
            try { using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true })) { } return true; }
            catch (Exception) { return false; }
        }

        public static GraphicsPath Round(RectangleF r, float d)
        {
            var p = new GraphicsPath(); d = Math.Min(d, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
    }

    public static class Cat
    {
        static readonly string[] M = { "gener", "febrer", "març", "abril", "maig", "juny", "juliol", "agost", "setembre", "octubre", "novembre", "desembre" };
        static readonly string[] D = { "diumenge", "dilluns", "dimarts", "dimecres", "dijous", "divendres", "dissabte" };
        public static readonly string[] Short = { "dl", "dt", "dc", "dj", "dv", "ds", "dg" };
        static string Of(int m) { return ("ao".IndexOf(M[m - 1][0]) >= 0 ? "d'" : "de ") + M[m - 1]; }
        public static string Month(DateTime d) { return Up(M[d.Month - 1]) + " del " + d.Year; }
        public static string Day(DateTime d) { return D[(int)d.DayOfWeek] + ", " + d.Day + " " + Of(d.Month); }
        public static string Up(string s) { return char.ToUpper(s[0]) + s.Substring(1); }
        public static string Relative(DateTime d)
        {
            int n = (d.Date - DateTime.Today).Days;
            return n == 0 ? "Avui" : n == 1 ? "Demà" : n == -1 ? "Ahir" : null;
        }
        public static string Time(DateTime t) { return t.Hour == 23 && t.Minute == 59 && t.Second == 59 ? "24:00" : t.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture); }
    }
}
