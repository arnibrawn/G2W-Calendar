// Fa que clicar l'hora de la barra de tasques obri el nostre calendari.
// Un fil busca on és el rellotge i un altre escolta els clics; només s'aturen els que cauen a sobre del rellotge.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace CalendariBarra
{
    public class ClockHook : IDisposable
    {
        /// <summary>Clic a l'hora. S'avisa des del fil del ratolí: cal tornar de seguida.</summary>
        public event Action<Point> Clicked;
        /// <summary>Clic fora de la finestra del calendari mentre és oberta.</summary>
        public event Action Outside;

        public volatile bool Enabled;
        /// <summary>0 = no trobat, 1 = posició aproximada, 2 = trobat.</summary>
        public volatile int Found;

        class Box { public Rectangle R; }
        volatile Rectangle[] zones = new Rectangle[0];
        volatile Box open; // on és la finestra oberta; null si és tancada
        public void Watch(Rectangle? r) { open = r.HasValue ? new Box { R = r.Value } : null; }

        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly HookProc proc; // referència fixa: Windows la fa servir mentre duri el ganxo
        IntPtr hook; uint threadId; bool swallow; volatile bool closing;

        public ClockHook()
        {
            proc = OnMouse;
            if (!Win.IsWindows) return;
            new Thread(MouseLoop) { IsBackground = true, Name = "ratoli", Priority = ThreadPriority.AboveNormal }.Start();
            var t = new Thread(FindLoop) { IsBackground = true, Name = "rellotge" };
            t.SetApartmentState(ApartmentState.MTA); t.Start();
        }

        /// <summary>Torna a buscar el rellotge (canvi de pantalla, tornada de suspensió…).</summary>
        public void Rescan()
        {
            wake.Set();
            if (threadId != 0) PostThreadMessage(threadId, WM_APP, IntPtr.Zero, IntPtr.Zero);
        }

        public void Dispose()
        {
            closing = true; Enabled = false; wake.Set();
            if (threadId != 0) PostThreadMessage(threadId, WM_QUIT, IntPtr.Zero, IntPtr.Zero);
        }

        // ---- Clics ----

        void MouseLoop()
        {
            threadId = GetCurrentThreadId();
            hook = SetWindowsHookEx(14, proc, GetModuleHandle(null), 0);
            MSG m;
            while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                if (m.message != WM_APP) continue;
                // Després de suspendre l'ordinador, Windows pot haver desconnectat el ganxo sense avisar
                if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
                hook = SetWindowsHookEx(14, proc, GetModuleHandle(null), 0);
            }
            if (hook != IntPtr.Zero) UnhookWindowsHookEx(hook);
        }

        IntPtr OnMouse(int code, IntPtr wParam, IntPtr lParam)
        {
            if (code >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == 0x202 && swallow) { swallow = false; return new IntPtr(1); } // en deixar anar el botó
                if (msg == 0x201 || msg == 0x204 || msg == 0x207)
                {
                    var p = new Point(Marshal.ReadInt32(lParam, 0), Marshal.ReadInt32(lParam, 4));
                    if (msg == 0x201 && Enabled && InZone(p) && IsTaskbar(WindowFromPoint(p)))
                    {
                        swallow = true;
                        if (Clicked != null) Clicked(p);
                        return new IntPtr(1);
                    }
                    Box b = open;
                    if (b != null && !b.R.Contains(p) && Outside != null) Outside();
                }
            }
            return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
        }

        bool InZone(Point p) { foreach (Rectangle r in zones) if (r.Contains(p)) return true; return false; }

        static bool IsTaskbar(IntPtr h)
        {
            var b = new StringBuilder(64);
            GetClassName(GetAncestor(h, 2), b, 64);
            string c = b.ToString();
            return c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd";
        }

        // ---- On és el rellotge ----

        void FindLoop()
        {
            Uia uia = null;
            var last = new Dictionary<IntPtr, Rectangle>();
            while (!closing)
            {
                if (Enabled)
                {
                    try
                    {
                        if (uia == null) uia = Uia.Create();
                        Find(uia, last);
                    }
                    catch (Exception) { } // l'explorador es pot estar reiniciant: es torna a provar
                }
                wake.WaitOne(Found == 2 ? 20000 : 4000);
            }
        }

        void Find(Uia uia, Dictionary<IntPtr, Rectangle> last)
        {
            var bars = new List<IntPtr>();
            IntPtr main = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null), h = IntPtr.Zero;
            if (main != IntPtr.Zero) bars.Add(main);
            while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) bars.Add(h);

            int found = 0; var now = new List<Rectangle>();
            foreach (IntPtr bar in bars)
            {
                RECT rc; Rectangle r = Rectangle.Empty;
                if (!GetWindowRect(bar, out rc)) continue;
                var b = Rectangle.FromLTRB(rc.L, rc.T, rc.R, rc.B);
                float k = Win.Scale(new Point(b.Right - 1, b.Y + b.Height / 2));
                // Amb una pantalla completa a sobre no es pot mirar: val l'última posició
                var probe = new Point(b.Right - (int)(40 * k), b.Y + b.Height / 2);
                if (GetAncestor(WindowFromPoint(probe), 2) != bar) { if (last.TryGetValue(bar, out r)) { now.Add(r); found = 2; } continue; }
                if (uia != null) r = uia.Clock(b, k);
                if (!r.IsEmpty) { last[bar] = r; found = 2; }
                else if (last.ContainsKey(bar)) { r = last[bar]; found = 2; }
                else if (bar == main)
                {
                    r = new Rectangle(b.Right - (int)(98 * k), b.Y, (int)(90 * k), b.Height);
                    found = Math.Max(found, 1);
                }
                if (!r.IsEmpty) now.Add(r);
            }
            zones = now.ToArray(); Found = found;
        }

        /// <summary>El nom accessible del rellotge porta l'hora ("Reloj 18:05 15/12/2026"): es comprova que sigui la d'ara.</summary>
        public static bool IsClockName(string name, DateTime now)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (Match m in Regex.Matches(name, @"(?<!\d)(\d{1,2})\D{1,3}(\d{2})(?!\d)"))
            {
                int h = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), min = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                for (int i = -1; i <= 1; i++)
                {
                    DateTime t = now.AddMinutes(i);
                    if (min == t.Minute && (h == t.Hour || h == (t.Hour + 11) % 12 + 1)) return true;
                }
            }
            return false;
        }

        // ---- Windows ----

        const uint WM_QUIT = 0x12, WM_APP = 0x8000;
        delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr hwnd; public uint message; public IntPtr w, l; public uint time; public int x, y; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, HookProc f, IntPtr mod, uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread, uint msg, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder b, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    }

    /// <summary>El mínim d'UI Automation (accessibilitat de Windows) per trobar el botó del rellotge.</summary>
    class Uia
    {
        readonly IUIAutomation a; readonly IUIAutomationTreeWalker walk;
        Uia(IUIAutomation x) { a = x; a.ControlViewWalker(out walk); }

        public static Uia Create()
        {
            var x = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("ff48dba4-60ef-4201-aa87-54103eef594e"))) as IUIAutomation;
            return x == null ? null : new Uia(x);
        }

        /// <summary>Recorre la barra de dreta a esquerra fins que troba un element amb l'hora d'ara.</summary>
        public Rectangle Clock(Rectangle bar, float k)
        {
            for (int x = bar.Right - (int)(12 * k); x > bar.Right - 420 * k && x > bar.X; x -= (int)(14 * k))
            {
                IUIAutomationElement e;
                if (a.ElementFromPoint(new Point(x, bar.Y + bar.Height / 2), out e) != 0 || e == null) continue;
                Rectangle hit = Rectangle.Empty;
                for (int up = 0; up < 4 && e != null; up++)
                {
                    Rectangle r = Rectangle.Intersect(Bounds(e), bar);
                    bool fits = r.Width > 10 && r.Width < 260 * k;
                    if (fits && ClockHook.IsClockName(Prop(e, 30005) as string, DateTime.Now)) hit = r;
                    // El text de l'hora és dins d'un botó: es vol tot el botó
                    if (!hit.IsEmpty && fits && Equals(Prop(e, 30003), 50000)) { Marshal.ReleaseComObject(e); return r; }
                    IUIAutomationElement parent = null;
                    if (walk == null || walk.GetParentElement(e, out parent) != 0) parent = null;
                    Marshal.ReleaseComObject(e); e = parent;
                }
                if (e != null) Marshal.ReleaseComObject(e);
                if (!hit.IsEmpty) return hit;
            }
            return Rectangle.Empty;
        }

        static object Prop(IUIAutomationElement e, int id) { object v; return e.GetCurrentPropertyValue(id, out v) == 0 ? v : null; }
        static Rectangle Bounds(IUIAutomationElement e)
        {
            var d = Prop(e, 30001) as double[];
            return d == null || d.Length < 4 || double.IsInfinity(d[0]) || double.IsNaN(d[0]) ? Rectangle.Empty : new Rectangle((int)d[0], (int)d[1], (int)d[2], (int)d[3]);
        }

        // Només es criden els mètodes amb nom; els altres hi són per respectar l'ordre de la interfície
        [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IUIAutomation
        {
            void M1(); void M2(); void M3(); void M4();
            [PreserveSig] int ElementFromPoint(Point p, out IUIAutomationElement e);
            void M6(); void M7(); void M8(); void M9(); void M10(); void M11();
            [PreserveSig] int ControlViewWalker(out IUIAutomationTreeWalker w);
        }
        [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IUIAutomationElement
        {
            void M1(); void M2(); void M3(); void M4(); void M5(); void M6(); void M7();
            [PreserveSig] int GetCurrentPropertyValue(int id, [MarshalAs(UnmanagedType.Struct)] out object v);
        }
        [ComImport, Guid("4042c624-389c-4afc-a630-9df854a541fc"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IUIAutomationTreeWalker
        {
            [PreserveSig] int GetParentElement(IUIAutomationElement e, out IUIAutomationElement parent);
        }
    }
}
