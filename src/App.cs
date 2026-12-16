// Punt d'entrada: icona de la safata, drecera de teclat i actualitzacions periòdiques.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("TaskbarCal")]
[assembly: AssemblyProduct("TaskbarCal")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
// Les DLL de Windows (DllImport) només es carreguen de System32, mai de la carpeta de l'exe ni de la carpeta actual
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace TaskbarCal
{
    public class App : ApplicationContext
    {
        static readonly string OwnKey = Install.RegKey(Install.Test); // la versió de prova té la seva configuració
        /// <summary>El senyal per obrir el calendari d'una còpia que ja és en marxa.</summary>
        const string Signal = @"Local\TaskbarCal.Obrir";
        /// <summary>
        /// El mateix senyal de la versió antiga (CalendariBarra). TaskbarCal també el té obert: si després s'obre una CalendariBarra.exe,
        /// veu que ja n'hi ha una en marxa, li demana que s'obri i es tanca. Així mai no n'escolten el rellotge dues alhora.
        /// </summary>
        const string OldSignal = @"Local\CalendariBarra.Obrir";
        readonly Store store = new Store();
        readonly Flyout fly; readonly NotifyIcon tray; readonly HotKey key; readonly ClockHook clock;
        readonly System.Windows.Forms.Timer tick;
        readonly Icon appIcon;
        Settings settings; NewEventForm creating; Icon trayIcon; DateTime iconDay, lastTry = DateTime.MinValue;
        int pending, generation;

        [STAThread]
        static void Main(string[] args)
        {
            bool mine, oldMine, oldLeft, replaced = ReplaceOthers(out oldLeft);
            EventWaitHandle old;
            try { old = new EventWaitHandle(false, EventResetMode.AutoReset, OldSignal, out oldMine); }
            catch (Exception) { return; } // la versió antiga és en marxa amb uns altres permisos: no se'n pot obrir una altra al costat
            using (old)
            using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, Signal, out mine))
            {
                if (!mine && !replaced) { signal.Set(); return; } // ja està en marxa: que s'obri
                if (oldLeft || (!oldMine && !replaced)) { old.Set(); return; } // la versió antiga no s'ha pogut tancar: que s'obri ella
                Win.DpiAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var app = new App(Array.IndexOf(args, "--segon-pla") >= 0);
                WaitOrTimerCallback open = delegate
                {
                    try { app.fly.BeginInvoke((Action)app.Show); } catch (InvalidOperationException) { }
                };
                RegisteredWaitHandle w = ThreadPool.RegisterWaitForSingleObject(signal, open, null, -1, false);
                RegisteredWaitHandle wOld = ThreadPool.RegisterWaitForSingleObject(old, open, null, -1, false);
                Application.Run(app);
                w.Unregister(null); wOld.Unregister(null);
            }
        }

        public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

        /// <summary>
        /// Si hi ha oberta una altra versió (una altra còpia de l'exe, o la versió antiga CalendariBarra), la tanca per ocupar-ne el lloc.
        /// Només els processos d'aquesta sessió i que, pel nom de producte del fitxer, són realment aquesta app.
        /// <paramref name="oldLeft"/>: hi ha una versió antiga que no s'ha pogut tancar.
        /// </summary>
        static bool ReplaceOthers(out bool oldLeft)
        {
            bool any = false; oldLeft = false;
            try
            {
                using (Process me = Process.GetCurrentProcess())
                {
                    string mine = me.MainModule.FileName;
                    var names = new List<string> { me.ProcessName };
                    foreach (string n in new[] { Install.Name, Install.OldName })
                        if (!names.Exists(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase))) names.Add(n);
                    foreach (string name in names)
                        foreach (Process p in Process.GetProcessesByName(name))
                            using (p)
                            {
                                bool isOld = false;
                                try
                                {
                                    if (p.Id == me.Id || p.SessionId != me.SessionId) continue;
                                    string exe = p.MainModule.FileName;
                                    // El mateix fitxer no es pot haver canviat mentre és obert: és la mateixa versió
                                    if (string.Equals(exe, mine, StringComparison.OrdinalIgnoreCase)) continue;
                                    string product = FileVersionInfo.GetVersionInfo(exe).ProductName;
                                    if (!IsOurs(product)) continue; // un altre programa amb el mateix nom: no es toca
                                    isOld = product == Install.OldProduct;
                                    p.Kill();
                                    bool gone = p.WaitForExit(5000);
                                    any |= gone;
                                    if (isOld && !gone) oldLeft = true;
                                }
                                catch (Exception)
                                {
                                    // Sense permís per mirar-lo o tancar-lo (o ja s'ha tancat sol): es queda com estava i es miren els altres
                                    if (isOld) try { if (!p.HasExited) oldLeft = true; } catch (Exception) { oldLeft = true; }
                                }
                            }
                }
            }
            catch (Exception) { }
            return any;
        }

        /// <summary>El nom de producte d'un exe és el d'aquesta app (TaskbarCal) o el de la versió antiga.</summary>
        public static bool IsOurs(string product) { return product == Install.Name || product == Install.OldProduct; }

        App(bool quiet)
        {
            Install.Prepare(); // abans de llegir res: la versió instal·lada porta les dades de la versió antiga
            store.Load();
            try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { appIcon = SystemIcons.Application; }
            fly = new Flyout(store);
            IntPtr force = fly.Handle; // cal per poder-hi tornar des d'altres fils
            fly.SettingsWanted += delegate { OpenSettings(); };
            fly.RefreshWanted += delegate { Refresh(); };
            fly.RangeShown += Extend;
            fly.NewWanted += delegate { NewEvent(fly.Selected); };
            fly.EditWanted += EditEvent;

            var menu = new ContextMenuStrip();
            menu.Items.Add("Obrir el calendari", null, delegate { Show(); });
            menu.Items.Add("Actualitzar ara", null, delegate { Refresh(); });
            menu.Items.Add("Configuració…", null, delegate { OpenSettings(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Tancar TaskbarCal", null, delegate { Quit(); });
            tray = new NotifyIcon { ContextMenuStrip = menu, Text = "TaskbarCal" + Install.Tag };
            DayIcon(); tray.Visible = true;
            tray.MouseClick += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Toggle(); };

            key = new HotKey(); key.Pressed += delegate { Toggle(); };
            if (AutoStart) AutoStart = true; // si l'exe instal·lat ha canviat de lloc, actualitza el camí

            clock = new ClockHook { Enabled = OnClock };
            clock.Clicked += delegate(Point p) { Post(delegate { if (fly.Visible) fly.Dismiss(); else Show(p); }); };
            clock.Outside += delegate { Post(delegate { fly.Dismiss(); }); };
            fly.VisibleChanged += delegate { clock.Watch(fly.Visible ? fly.Home : (Rectangle?)null); };
            SystemEvents.DisplaySettingsChanged += Moved;
            SystemEvents.PowerModeChanged += Resumed;

            tick = new System.Windows.Forms.Timer { Interval = 30000 };
            tick.Tick += delegate
            {
                if (iconDay != DateTime.Today) { DayIcon(); if (fly.Visible) fly.Reload(); }
                if (DateTime.Now - lastTry > TimeSpan.FromMinutes(15) || DateTime.Now < lastTry) Refresh();
                else if (fly.Visible) fly.Invalidate();
            };
            tick.Start();
            Refresh();
            if (!quiet) Show();
        }

        void Toggle()
        {
            // En clicar la icona, la finestra ja s'ha amagat sola un instant abans
            if (fly.Visible) { fly.Dismiss(); return; }
            if ((DateTime.UtcNow - fly.HiddenAt).TotalMilliseconds < 400) return;
            Show();
        }

        void Post(Action a) { try { fly.BeginInvoke(a); } catch (InvalidOperationException) { } }
        void Moved(object s, EventArgs e) { clock.Rescan(); }
        void Resumed(object s, PowerModeChangedEventArgs e) { if (e.Mode == PowerModes.Resume) { clock.Rescan(); lastTry = DateTime.MinValue; } }

        void Show() { Show(Cursor.Position); }
        void Show(Point near) { Show(near, DateTime.Today); }
        void Show(Point near, DateTime day)
        {
            fly.Open(near, day);
            if (DateTime.Now - lastTry > TimeSpan.FromMinutes(5)) Refresh();
        }

        void Refresh()
        {
            lastTry = DateTime.Now;
            int gen = ++generation; pending = 0;
            foreach (Source s in store.Sources) if (store.UsesIcal(s)) pending++;
            if (store.Google.Connected) { pending++; RefreshGoogle(gen); }
            fly.Busy = pending > 0 || extending > 0; fly.Invalidate();
            foreach (Source src in store.Sources)
            {
                if (!store.UsesIcal(src)) continue;
                Source s = src; string url = s.Url;
                ThreadPool.QueueUserWorkItem(delegate
                {
                    string err; Calendar c = Store.Fetch(s.Key, url, out err);
                    try
                    {
                        fly.BeginInvoke((Action)delegate
                        {
                            if (gen != generation || s.Url != url) return; // resposta d'una petició antiga
                            if (store.UsesIcal(s)) s.Error = err;
                            if (c != null) { s.Cal = c; store.LastOk = DateTime.Now; }
                            Done();
                        });
                    }
                    catch (InvalidOperationException) { }
                });
            }
        }

        void Done()
        {
            if (pending > 0) pending--;
            fly.Busy = pending > 0 || extending > 0;
            fly.Reload();
        }

        // ---- Google per l'API ----
        int extending; DateTime extendFailed = DateTime.MinValue;
        readonly List<KeyValuePair<DateTime, DateTime>> asking = new List<KeyValuePair<DateTime, DateTime>>();

        /// <summary>D'un any enrere a dos anys endavant.</summary>
        void RefreshGoogle(int gen)
        {
            Source g = store.Sources[0];
            if (store.Google.NeedsReconnect) { g.Error = G.Reconnect; pending--; return; }
            DateTime a, b; GoogleCal.Window(DateTime.Today, out a, out b);
            store.GCal.Fresh.Clear(); // el que s'havia baixat fora de l'interval es tornarà a demanar si es mira
            Ask(a, b, delegate(string err)
            {
                if (gen != generation) return;
                g.Error = err;
                Done();
            });
        }

        /// <summary>El calendari mostra un tros que no s'ha baixat en aquesta sessió: el demana.</summary>
        void Extend(DateTime from, DateTime to)
        {
            if (!store.Google.Connected || store.Google.NeedsReconnect) return;
            if (DateTime.Now - extendFailed < TimeSpan.FromMinutes(2) && DateTime.Now >= extendFailed) return; // sense connexió: no insisteix
            // Mesos sencers, amb un de marge
            DateTime a = Calendar.ToUtc(new DateTime(from.Year, from.Month, 1).AddMonths(-1), null), b = Calendar.ToUtc(new DateTime(to.Year, to.Month, 1).AddMonths(2), null);
            var known = new List<KeyValuePair<DateTime, DateTime>>(store.GCal.Fresh);
            foreach (KeyValuePair<DateTime, DateTime> r in asking) Ranges.Add(known, r.Key, r.Value);
            foreach (KeyValuePair<DateTime, DateTime> gap in Ranges.Missing(known, a, b))
            {
                extending++; fly.Busy = true;
                Ask(gap.Key, gap.Value, delegate(string err)
                {
                    extending--;
                    if (err != null) { extendFailed = DateTime.Now; store.Sources[0].Error = err; }
                    fly.Busy = pending > 0 || extending > 0;
                    fly.Reload();
                });
            }
        }

        /// <summary>Baixa [a, b) en un fil secundari i, en tornar, ho posa al calendari. <paramref name="done"/> rep l'error o null.</summary>
        void Ask(DateTime a, DateTime b, Action<string> done)
        {
            var range = new KeyValuePair<DateTime, DateTime>(a, b);
            asking.Add(range);
            int epoch = store.GoogleEpoch, since = store.GCal.Version; // el que es creï a partir d'ara no hi pot ser
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<Dictionary<string, object>> items = null; string account = null, err = null;
                try { items = GoogleCal.Download(GoogleHttp.Send, store.Google, a, b, out account); }
                catch (GoogleAuthException) { err = G.Reconnect; }
                catch (System.IO.IOException ex) { err = ex.Message; }
                catch (Exception) { err = "No s'ha pogut llegir"; }
                Post(delegate
                {
                    asking.Remove(range);
                    if (epoch != store.GoogleEpoch) { done(null); return; } // s'ha connectat o desconnectat mentrestant
                    if (items != null) { store.MergeGoogle(a, b, items, account, since); store.LastOk = DateTime.Now; }
                    done(err);
                    if (settings != null) settings.GoogleUpdated();
                });
            });
        }

        void GoogleChanged()
        {
            asking.Clear(); extendFailed = DateTime.MinValue;
            fly.Reload(); Refresh();
        }

        void OpenSettings()
        {
            if (settings != null) { settings.Activate(); return; }
            fly.Dismiss();
            settings = new Settings(store, key.Ok ? "Drecera per obrir el calendari: Ctrl + Alt + C" : "La drecera Ctrl + Alt + C ja la fa servir un altre programa.", clock.Enabled && clock.Found == 1 ? " (posició aproximada)" : "", appIcon);
            settings.Saved += delegate { clock.Enabled = OnClock; clock.Rescan(); fly.Reload(); Refresh(); };
            settings.GoogleChanged += delegate { GoogleChanged(); };
            settings.FormClosed += delegate { settings = null; if (store.Configured) Show(); };
            settings.Show(); settings.Activate();
        }

        /// <summary>Obre la finestra per crear un esdeveniment (només una a la vegada). Cal Google connectat.</summary>
        void NewEvent(DateTime day)
        {
            fly.Dismiss();
            if (creating != null) { creating.Activate(); return; }
            if (!store.Google.Connected || store.Google.NeedsReconnect)
            {
                string why = store.Google.Connected
                    ? "Per crear esdeveniments, cal tornar a connectar el compte de Google. Ara s'obrirà la configuració."
                    : "Per crear esdeveniments, primer cal connectar el teu compte de Google. Ara s'obrirà la configuració.";
                MessageBox.Show(why, "Nou esdeveniment", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSettings();
                return;
            }
            creating = new NewEventForm(store, day, appIcon, Post);
            Wire(creating);
            creating.Show(); creating.Activate(); Win.ToFront(creating.Handle);
        }

        /// <summary>Obre un esdeveniment de Google per editar-lo o esborrar-lo. Comparteix lloc amb la de crear: només una a la vegada.</summary>
        void EditEvent(Occ o)
        {
            fly.Dismiss();
            if (creating != null) { creating.Activate(); return; }
            creating = new NewEventForm(store, o, appIcon, Post);
            Wire(creating);
            creating.Show(); creating.Activate(); Win.ToFront(creating.Handle);
            creating.StartLoad(); // la torna a llegir de Google sense bloquejar la finestra
        }

        /// <summary>El que Google ha confirmat es mostra de seguida i es desa a la còpia local; després s'obre el calendari en aquell dia.</summary>
        void Wire(NewEventForm f)
        {
            Action<Dictionary<string, object>, int> shown = delegate(Dictionary<string, object> item, int epoch)
            {
                DateTime? d = store.AddGoogle(item, epoch);
                fly.Reload();
                if (d.HasValue) Post(delegate { Show(Cursor.Position, d.Value); }); // quan la finestra ja s'ha tancat
            };
            f.EventCreated += shown;
            f.EventSaved += shown;
            f.EventFound += delegate(Dictionary<string, object> item, int epoch) { store.AddGoogle(item, epoch); fly.Reload(); };
            f.EventDeleted += delegate(string id, DateTime day, int epoch)
            {
                store.RemoveGoogle(id, epoch);
                fly.Reload();
                Post(delegate { Show(Cursor.Position, day); });
            };
            f.EventGone += delegate(string id, int epoch) { store.RemoveGoogle(id, epoch); fly.Reload(); Refresh(); };
            f.ReconnectWanted += delegate { OpenSettings(); };
            f.RefreshWanted += delegate { Refresh(); };
            f.FormClosed += delegate { if (creating == f) creating = null; };
        }

        void DayIcon()
        {
            iconDay = DateTime.Today;
            int n = Math.Max(16, SystemInformation.SmallIconSize.Width * 2); // Windows la redueix i queda nítida
            using (var bmp = new Bitmap(n, n))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                using (var f = new Font("Segoe UI", n * .56f, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var fm = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (GraphicsPath p = Win.Round(new RectangleF(0, n * .04f, n, n * .92f), n * .36f))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                    g.FillPath(Brushes.White, p);
                    g.DrawString(iconDay.Day.ToString(), f, Brushes.Black, new RectangleF(-n, n * .02f, 3 * n, n), fm);
                }
                IntPtr h = bmp.GetHicon();
                Icon old = trayIcon;
                trayIcon = (Icon)Icon.FromHandle(h).Clone();
                tray.Icon = trayIcon;
                if (Win.IsWindows) Win.DestroyIcon(h);
                if (old != null) old.Dispose();
            }
            tray.Text = "TaskbarCal · " + Cat.Up(Cat.Day(iconDay)) + Install.Tag; // com a molt 63 caràcters
        }

        void Quit() { tray.Visible = false; tick.Stop(); key.Dispose(); clock.Dispose(); SystemEvents.DisplaySettingsChanged -= Moved; SystemEvents.PowerModeChanged -= Resumed; ExitThread(); }

        /// <summary>Clicar l'hora obre aquest calendari en lloc del de Windows.</summary>
        public static bool OnClock
        {
            get { try { using (RegistryKey r = Registry.CurrentUser.OpenSubKey(OwnKey)) return r == null || !Equals(r.GetValue("ClicRellotge"), 0); } catch (Exception) { return true; } }
            set { try { using (RegistryKey r = Registry.CurrentUser.CreateSubKey(OwnKey)) r.SetValue("ClicRellotge", value ? 1 : 0); } catch (Exception) { } }
        }

        /// <summary>Obrir-lo amb Windows. Les versions de prova no el llegeixen ni el toquen mai.</summary>
        public static bool AutoStart
        {
            get { if (Install.Test) return false; try { using (RegistryKey r = Registry.CurrentUser.OpenSubKey(Install.RunKey)) return r != null && r.GetValue(Install.RunName) != null; } catch (Exception) { return false; } }
            set
            {
                if (Install.Test) return;
                try
                {
                    using (RegistryKey r = Registry.CurrentUser.CreateSubKey(Install.RunKey))
                        if (value) r.SetValue(Install.RunName, Install.RunValue(Application.ExecutablePath)); else r.DeleteValue(Install.RunName, false);
                }
                catch (Exception) { }
            }
        }
    }

    /// <summary>Ctrl + Alt + C des de qualsevol lloc.</summary>
    class HotKey : NativeWindow, IDisposable
    {
        public event EventHandler Pressed; public readonly bool Ok;
        public HotKey()
        {
            CreateHandle(new CreateParams { Caption = "TaskbarCal.Drecera" });
            try { Ok = Win.IsWindows && Win.RegisterHotKey(Handle, 1, 0x4000 | 2 | 1, 0x43); } catch (Exception) { }
        }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x312 && Pressed != null) Pressed(this, EventArgs.Empty); base.WndProc(ref m); }
        public void Dispose() { if (Ok) Win.UnregisterHotKey(Handle, 1); DestroyHandle(); }
    }
}
