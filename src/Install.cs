// Versió instal·lada i versions de prova.
// Només l'exe de la carpeta fixa és la versió instal·lada; qualsevol altre és una versió de prova,
// amb dades i registre a part, i no toca mai l'inici automàtic de Windows.
using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskbarCal
{
    /// <summary>El registre de l'usuari (HKCU). A les proves se substitueix per un de fals, a la memòria.</summary>
    public class Reg
    {
        public static readonly Reg User = new Reg();

        /// <summary>Els noms dels valors de la clau, o null si la clau no existeix.</summary>
        public virtual string[] Names(string key) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key)) return k == null ? null : k.GetValueNames(); }
        /// <summary>El valor tal com està desat (sense expandir variables), o null.</summary>
        public virtual object Get(string key, string name) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key)) return k == null ? null : k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames); }
        public virtual RegistryValueKind Kind(string key, string name) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key)) return k == null ? RegistryValueKind.Unknown : k.GetValueKind(name); }
        public virtual void Set(string key, string name, object value, RegistryValueKind kind) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(key)) k.SetValue(name, value, kind); }
        public virtual void Delete(string key, string name) { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(key, true)) if (k != null) k.DeleteValue(name, false); }

        /// <summary>Dos valors del registre són iguals (també si són llistes de bytes o de textos).</summary>
        public static bool Same(object a, object b)
        {
            var x = a as Array; var y = b as Array;
            if (x == null || y == null) return Equals(a, b);
            if (x.Length != y.Length || x.GetType() != y.GetType()) return false;
            for (int i = 0; i < x.Length; i++) if (!Equals(x.GetValue(i), y.GetValue(i))) return false;
            return true;
        }
    }

    public static class Install
    {
        public const string Name = "TaskbarCal", ExeName = Name + ".exe";
        const string TestName = Name + "-prova";

        /// <summary>
        /// La versió antiga (G2W Calendar) es deia CalendariBarra: CalendariBarra.exe, %LOCALAPPDATA%\CalendariBarra,
        /// Software\CalendariBarra i el valor CalendariBarra de l'inici automàtic. El nom de producte del seu exe era "Calendari a la barra".
        /// </summary>
        public const string OldName = "CalendariBarra", OldProduct = "Calendari a la barra";

        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = Name, OldRunName = OldName;

        public static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        /// <summary>Aquest exe és una versió de prova (no és a la carpeta fixa).</summary>
        public static readonly bool Test = !IsInstalled(Application.ExecutablePath, Local);

        /// <summary>Es posa al costat de la versió i al text de la icona.</summary>
        public static string Tag { get { return Test ? " (prova)" : ""; } }

        /// <summary>%LOCALAPPDATA%\Programs\TaskbarCal\TaskbarCal.exe</summary>
        public static string ExePath(string localAppData) { return Path.Combine(localAppData, "Programs", Name, ExeName); }

        public static bool IsInstalled(string exe, string localAppData)
        {
            if (string.IsNullOrEmpty(exe) || string.IsNullOrEmpty(localAppData)) return false;
            try { return string.Equals(Path.GetFullPath(exe), Path.GetFullPath(ExePath(localAppData)), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; } // camí estrany: millor tractar-lo com a prova
        }

        /// <summary>%LOCALAPPDATA%\TaskbarCal, o TaskbarCal-prova per a les versions de prova.</summary>
        public static string DataFolder(string localAppData, bool test) { return Path.Combine(localAppData, test ? TestName : Name); }
        public static string RegKey(bool test) { return @"Software\" + (test ? TestName : Name); }

        /// <summary>On tenia les dades i la configuració la versió antiga.</summary>
        public static string OldDataFolder(string localAppData) { return Path.Combine(localAppData, OldName); }
        public const string OldRegKey = @"Software\" + OldName;

        /// <summary>El que es desa a l'inici automàtic per obrir aquest exe sense mostrar el calendari.</summary>
        public static string RunValue(string exe) { return "\"" + exe + "\" --segon-pla"; }

        /// <summary>Abans de llegir cap dada: la versió instal·lada porta les de la versió antiga; la de prova prepara les seves.</summary>
        public static void Prepare() { Prepare(Test, Local, Reg.User, Application.ExecutablePath); }

        public static void Prepare(bool test, string localAppData, Reg reg, string exe)
        {
            if (test) PrepareTest(localAppData, reg); // mai no migra res ni toca l'inici automàtic
            else Migration.Run(localAppData, reg, exe);
        }

        /// <summary>
        /// El primer cop que s'obre una versió de prova, s'hi copien els enllaços i la configuració de la versió instal·lada
        /// o, si aquesta no té enllaços, de la versió antiga. D'aquestes només es llegeix.
        /// </summary>
        public static void PrepareTest(string localAppData, Reg reg)
        {
            try
            {
                string installed = DataFolder(localAppData, false), old = OldDataFolder(localAppData);
                bool fromOld = !HasLinks(installed) && HasLinks(old);
                if (!CopyLinks(fromOld ? old : installed, DataFolder(localAppData, true))) return;
                string key = fromOld || reg.Names(RegKey(false)) == null ? OldRegKey : RegKey(false);
                string[] names = reg.Names(key);
                if (names == null) return;
                foreach (string n in names) reg.Set(RegKey(true), n, reg.Get(key, n), reg.Kind(key, n));
            }
            catch (Exception) { } // si no es pot, la versió de prova comença de zero
        }

        static bool HasLinks(string folder) { return Directory.Exists(folder) && Directory.GetFiles(folder, "*.url").Length > 0; }

        /// <summary>Si la carpeta de destinació encara no existeix, la crea i hi copia els enllaços (*.url). Diu si era el primer cop.</summary>
        public static bool CopyLinks(string from, string to)
        {
            if (Directory.Exists(to)) return false;
            Directory.CreateDirectory(to);
            if (Directory.Exists(from))
                foreach (string f in Directory.GetFiles(from))
                    if (string.Equals(Path.GetExtension(f), ".url", StringComparison.OrdinalIgnoreCase))
                        File.Copy(f, Path.Combine(to, Path.GetFileName(f)), false);
            return true;
        }
    }

    /// <summary>
    /// El pas des de la versió antiga (CalendariBarra), només a la versió instal·lada.
    /// Si la carpeta de dades nova encara no té res, s'hi copien un sol cop les dades i la configuració antigues.
    /// Primer es copia tot en una carpeta de treball i es comprova que es pot llegir; només llavors, d'un sol cop, passa a ser la carpeta bona.
    /// Si falla a mig fer, la carpeta nova queda com estava i es torna a provar el proper cop. Les dades antigues no s'esborren mai.
    /// </summary>
    public static class Migration
    {
        /// <summary>Queda a la carpeta nova quan ja s'ha fet (o quan no calia perquè ja tenia dades): no es torna a copiar mai més.</summary>
        public const string Marker = "migracio-feta.txt";

        /// <summary>Tot el que es desa a la carpeta de dades (xifrat amb DPAPI). Cap altre fitxer no es copia.</summary>
        public static readonly string[] Files = {
            "google.url", "moodle.url", "extra.url", "google.cau", "moodle.cau", "extra.cau",
            GoogleAccount.ClientFile, GoogleAccount.TokenFile, GoogleCal.CacheFile };

        public enum Result { Done, Kept, Nothing, Copied, Failed }

        /// <summary>Per a les proves: es crida a cada pas amb el seu nom i la carpeta de treball. Si llança una excepció, la migració s'atura allà.</summary>
        public static Action<string, string> Step;

        public static Result Run(string localAppData, Reg reg, string exe)
        {
            try { SwitchAutoStart(reg, exe); } catch (Exception) { }
            return CopyData(localAppData, reg);
        }

        /// <summary>Si la versió antiga s'obria amb Windows, ara s'obre aquesta: s'hi posa el valor nou i es treu només l'antic.</summary>
        public static bool SwitchAutoStart(Reg reg, string exe)
        {
            if (reg.Get(Install.RunKey, Install.OldRunName) == null) return false;
            string value = Install.RunValue(exe);
            reg.Set(Install.RunKey, Install.RunName, value, RegistryValueKind.String);
            if (!Reg.Same(reg.Get(Install.RunKey, Install.RunName), value)) return false; // no s'ha desat: l'antic es queda
            reg.Delete(Install.RunKey, Install.OldRunName);
            return true;
        }

        public static Result CopyData(string localAppData, Reg reg)
        {
            string to = Install.DataFolder(localAppData, false), from = Install.OldDataFolder(localAppData), work = to + ".migracio";
            try
            {
                if (File.Exists(Path.Combine(to, Marker))) { Remove(work); return Result.Done; }
                if (Directory.Exists(to) && Directory.GetFileSystemEntries(to).Length > 0)
                {
                    // Ja hi ha dades de TaskbarCal: no es trepitgen, i ja no es copiarà mai res
                    File.WriteAllText(Path.Combine(to, Marker), "TaskbarCal ja tenia dades en aquesta carpeta: no s'hi ha copiat res de la versió antiga.\r\n");
                    Remove(work);
                    return Result.Kept;
                }
                if (!Directory.Exists(from) && reg.Names(Install.OldRegKey) == null) return Result.Nothing;

                Remove(work); // el que hagi quedat d'un cop anterior que es va interrompre
                Directory.CreateDirectory(work);
                if (Directory.Exists(from))
                    foreach (string name in Files)
                    {
                        string f = Path.Combine(from, name);
                        if (!File.Exists(f)) continue;
                        byte[] raw = File.ReadAllBytes(f); // si ara no es pot llegir (per exemple, està bloquejat), s'atura i es torna a provar
                        string text;
                        if (!Vault.TryDecrypt(raw, out text)) continue; // malmès o d'un altre usuari: l'app antiga tampoc no el podia fer servir
                        File.WriteAllBytes(Path.Combine(work, name), raw);
                        Report("copiat " + name, work);
                        if (Vault.Read(work, name) != text) throw new IOException("La còpia no es pot llegir.");
                    }

                // La configuració: només els valors que encara no hi són
                string[] names = reg.Names(Install.OldRegKey);
                if (names != null)
                    foreach (string n in names)
                    {
                        object v = reg.Get(Install.OldRegKey, n);
                        if (v == null || reg.Get(Install.RegKey(false), n) != null) continue;
                        reg.Set(Install.RegKey(false), n, v, reg.Kind(Install.OldRegKey, n));
                        if (!Reg.Same(reg.Get(Install.RegKey(false), n), v)) throw new IOException("La configuració no s'ha copiat bé.");
                    }
                Report("registre", work);

                File.WriteAllText(Path.Combine(work, Marker), "Les dades de la versió antiga (CalendariBarra) ja s'han copiat aquí. Les antigues no s'han tocat.\r\n");
                Report("abans d'acabar", work);
                if (Directory.Exists(to)) Directory.Delete(to, false); // és buida (si no, no s'hauria arribat aquí)
                Directory.Move(work, to);
                return Result.Copied;
            }
            catch (Exception)
            {
                Remove(work);
                return Result.Failed; // la carpeta nova es queda com estava; es tornarà a provar el proper cop
            }
        }

        static void Report(string step, string work) { Action<string, string> s = Step; if (s != null) s(step, work); }

        static void Remove(string work) { try { if (Directory.Exists(work)) Directory.Delete(work, true); } catch (Exception) { } }
    }
}
