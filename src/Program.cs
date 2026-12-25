using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Text;
using System.Windows;
using Microsoft.Win32;

[assembly: AssemblyTitle("Kami Player")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8")]

namespace KamiPlayer
{
    static class Program
    {
        public static string Dir = AppDomain.CurrentDomain.BaseDirectory;
        public const string SupportUrl = "https://buymeacoffee.com/kopeckyk";

        public static void OpenSupport()
        {
            try { System.Diagnostics.Process.Start(SupportUrl); } catch { }
        }

        public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KamiPlayer");

        [STAThread]
        static void Main(string[] args)
        {
            L.Apply(Settings.Load().Language);
            if (!File.Exists(Path.Combine(Dir, "libmpv-2.dll")))
            {
                MessageBox.Show(L.T("Chybí soubor libmpv-2.dll (jádro přehrávače).\n\nSpusťte stahnout-jadro.bat ve složce programu.", "The file libmpv-2.dll (player engine) is missing.\n\nRun stahnout-jadro.bat in the program folder."),
                    "Kami Player", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            Directory.CreateDirectory(DataDir);
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show(L.T("Nastala chyba: ", "An error occurred: ") + e.Exception.Message, "Kami Player", MessageBoxButton.OK, MessageBoxImage.Warning);
                e.Handled = true;
            };
            app.Run(new PlayerWindow(args).Win);
        }
    }

    /// <summary>Jazyk rozhraní: čeština nebo angličtina, přepíná se za běhu.</summary>
    static class L
    {
        public static bool En;
        public static string T(string cs, string en) { return En ? en : cs; }

        /// <summary>„auto“ = podle jazyka Windows (čeština a slovenština → česky, jinak anglicky).</summary>
        public static void Apply(string setting)
        {
            if (setting == "cs") En = false;
            else if (setting == "en") En = true;
            else
            {
                string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                En = ui != "cs" && ui != "sk";
            }
        }
    }

    /// <summary>Nastavení uložené v %APPDATA%\KamiPlayer\nastaveni.ini.</summary>
    class Settings
    {
        public double Volume = 80, SubScale = 1.0, SubPos = 100, Width = 1000, Height = 620;
        public string SubColor = "#FFFFFF", Codepage = "cp1250", Language = "auto";
        public bool OnTop, ListVisible, LoopList, AutoFolder = true;

        static string FilePath { get { return Path.Combine(Program.DataDir, "nastaveni.ini"); } }
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return s;
                var d = new Dictionary<string, string>();
                foreach (string line in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    int i = line.IndexOf('=');
                    if (i > 0) d[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
                s.Volume = Num(d, "hlasitost", s.Volume);
                s.SubScale = Num(d, "velikost_titulku", s.SubScale);
                s.SubPos = Num(d, "pozice_titulku", s.SubPos);
                s.Width = Num(d, "sirka", s.Width);
                s.Height = Num(d, "vyska", s.Height);
                if (d.ContainsKey("barva_titulku")) s.SubColor = d["barva_titulku"];
                if (d.ContainsKey("kodovani_titulku")) s.Codepage = d["kodovani_titulku"];
                if (d.ContainsKey("jazyk")) s.Language = d["jazyk"];
                s.OnTop = d.ContainsKey("vzdy_navrchu") && d["vzdy_navrchu"] == "ano";
                s.ListVisible = Flag(d, "seznam_zobrazen", s.ListVisible);
                s.LoopList = Flag(d, "opakovat_seznam", s.LoopList);
                s.AutoFolder = Flag(d, "pridavat_ze_slozky", s.AutoFolder);
            }
            catch { }
            return s;
        }

        static bool Flag(Dictionary<string, string> d, string key, bool def)
        {
            return d.ContainsKey(key) ? d[key] == "ano" : def;
        }

        static double Num(Dictionary<string, string> d, string key, double def)
        {
            double v;
            return d.ContainsKey(key) && double.TryParse(d[key], NumberStyles.Float, Inv, out v) ? v : def;
        }

        public void Save()
        {
            try
            {
                File.WriteAllLines(FilePath, new[]
                {
                    "hlasitost=" + Volume.ToString("0", Inv),
                    "velikost_titulku=" + SubScale.ToString("0.0#", Inv),
                    "pozice_titulku=" + SubPos.ToString("0", Inv),
                    "barva_titulku=" + SubColor,
                    "kodovani_titulku=" + Codepage,
                    "jazyk=" + Language,
                    "vzdy_navrchu=" + (OnTop ? "ano" : "ne"),
                    "seznam_zobrazen=" + (ListVisible ? "ano" : "ne"),
                    "opakovat_seznam=" + (LoopList ? "ano" : "ne"),
                    "pridavat_ze_slozky=" + (AutoFolder ? "ano" : "ne"),
                    "sirka=" + Width.ToString("0", Inv),
                    "vyska=" + Height.ToString("0", Inv)
                }, Encoding.UTF8);
            }
            catch { }
        }
    }

    /// <summary>Zápis Kami Playeru do nabídky „Otevřít v programu“ ve Windows (jen pro přihlášeného uživatele).</summary>
    static class FileTypes
    {
        public static readonly string[] Video =
        {
            ".mkv", ".mp4", ".m4v", ".avi", ".mov", ".wmv", ".webm", ".flv", ".mpg", ".mpeg", ".ts", ".m2ts", ".mts",
            ".vob", ".ogv", ".3gp", ".divx", ".xvid", ".rm", ".rmvb", ".asf"
        };

        public static void Register()
        {
            string exe = System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
            string cmd = "\"" + exe + "\" \"%1\"";
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\KamiPlayer.Video"))
            {
                k.SetValue("", "Video (Kami Player)");
                using (RegistryKey i = k.CreateSubKey("DefaultIcon")) i.SetValue("", "\"" + exe + "\",0");
                using (RegistryKey c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd);
            }
            using (RegistryKey app = Registry.CurrentUser.CreateSubKey(@"Software\Classes\Applications\KamiPlayer.exe"))
            {
                app.SetValue("FriendlyAppName", "Kami Player");
                using (RegistryKey c = app.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd);
                using (RegistryKey st = app.CreateSubKey("SupportedTypes"))
                    foreach (string ext in Video) st.SetValue(ext, "");
            }
            foreach (string ext in Video)
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Classes\" + ext + @"\OpenWithProgids"))
                    k.SetValue("KamiPlayer.Video", new byte[0], RegistryValueKind.None);
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        [System.Runtime.InteropServices.DllImport("shell32.dll")]
        static extern void SHChangeNotify(int eventId, int flags, IntPtr item1, IntPtr item2);
    }
}
