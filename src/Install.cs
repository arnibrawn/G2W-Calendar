// Versió instal·lada i versions de prova.
// Només l'exe de la carpeta fixa és la versió instal·lada; qualsevol altre és una versió de prova,
// amb dades i registre a part, i no toca mai l'inici automàtic de Windows.
using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CalendariBarra
{
    public static class Install
    {
        public const string ExeName = "CalendariBarra.exe";
        const string Name = "CalendariBarra", TestName = "CalendariBarra-prova";

        public static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        /// <summary>Aquest exe és una versió de prova (no és a la carpeta fixa).</summary>
        public static readonly bool Test = !IsInstalled(Application.ExecutablePath, Local);

        /// <summary>Es posa al costat de la versió i al text de la icona.</summary>
        public static string Tag { get { return Test ? " (prova)" : ""; } }

        /// <summary>%LOCALAPPDATA%\Programs\G2WCalendar\CalendariBarra.exe</summary>
        public static string ExePath(string localAppData) { return Path.Combine(localAppData, "Programs", "G2WCalendar", ExeName); }

        public static bool IsInstalled(string exe, string localAppData)
        {
            if (string.IsNullOrEmpty(exe) || string.IsNullOrEmpty(localAppData)) return false;
            try { return string.Equals(Path.GetFullPath(exe), Path.GetFullPath(ExePath(localAppData)), StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; } // camí estrany: millor tractar-lo com a prova
        }

        /// <summary>La versió instal·lada conserva la carpeta de sempre.</summary>
        public static string DataFolder(string localAppData, bool test) { return Path.Combine(localAppData, test ? TestName : Name); }
        public static string RegKey(bool test) { return @"Software\" + (test ? TestName : Name); }

        /// <summary>
        /// El primer cop que s'obre una versió de prova, s'hi copien els enllaços i la configuració de la versió instal·lada.
        /// De la versió instal·lada només es llegeix.
        /// </summary>
        public static void PrepareTest()
        {
            if (!Test) return;
            try
            {
                if (!CopyLinks(DataFolder(Local, false), DataFolder(Local, true))) return;
                using (RegistryKey from = Registry.CurrentUser.OpenSubKey(RegKey(false)))
                {
                    if (from == null) return;
                    using (RegistryKey to = Registry.CurrentUser.CreateSubKey(RegKey(true)))
                        foreach (string n in from.GetValueNames()) to.SetValue(n, from.GetValue(n), from.GetValueKind(n));
                }
            }
            catch (Exception) { } // si no es pot, la versió de prova comença de zero
        }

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
}
