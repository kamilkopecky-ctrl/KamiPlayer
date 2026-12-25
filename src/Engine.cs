using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace KamiPlayer
{
    /// <summary>
    /// Jádro přehrávače libmpv-2.dll: najde ho, a když chybí, stáhne ho (je moc velké na to, aby bylo v repozitáři).
    /// </summary>
    static class Engine
    {
        public const string DllName = "libmpv-2.dll";
        /// <summary>Ověřené vydání buildů mpv pro Windows (shinchiro/mpv-winbuild-cmake).</summary>
        const string Url = "https://github.com/shinchiro/mpv-winbuild-cmake/releases/download/20261210/mpv-dev-x86_64-20261210-git-afd386480c.7z";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool SetDllDirectory(string path);

        static string LocalDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KamiPlayer"); } }

        /// <summary>Připraví jádro: vrátí true, když je k dispozici (případně po stažení).</summary>
        public static bool Ensure()
        {
            if (File.Exists(Path.Combine(Program.Dir, DllName))) return true;
            if (File.Exists(Path.Combine(LocalDir, DllName))) { SetDllDirectory(LocalDir); return true; }

            var answer = MessageBox.Show(
                L.T("Při prvním spuštění je potřeba stáhnout jádro přehrávače (asi 30 MB). Stáhnout teď?",
                    "The player engine needs to be downloaded on first start (about 30 MB). Download now?"),
                "Kami Player", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes) return false;

            string target = CanWrite(Program.Dir) ? Program.Dir : LocalDir;
            string error = Download(target);
            if (error == null)
            {
                if (target != Program.Dir) SetDllDirectory(target);
                return true;
            }
            MessageBox.Show(
                L.T("Jádro se nepodařilo stáhnout: ", "The engine could not be downloaded: ") + error + "\n\n" +
                L.T("Zkuste to znovu, nebo spusťte stahnout-jadro.bat ze stránky projektu.",
                    "Try again, or run stahnout-jadro.bat from the project page."),
                "Kami Player", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        static bool CanWrite(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".zapis-test");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        /// <summary>Stáhne archiv s ukazatelem průběhu a vybalí z něj DLL. Vrací null, nebo text chyby.</summary>
        static string Download(string target)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            string tmp = Path.Combine(Path.GetTempPath(), "kamiplayer-jadro-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            string archive = Path.Combine(tmp, "mpv.7z");
            string error = null;

            var bar = new ProgressBar { Height = 14, Minimum = 0, Maximum = 100, Margin = new Thickness(0, 10, 0, 0) };
            var text = new TextBlock { Text = L.T("Stahuji jádro přehrávače…", "Downloading the player engine…"), Foreground = Brushes.White };
            var win = new Window
            {
                Title = "Kami Player", Width = 380, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = new SolidColorBrush(Color.FromRgb(0x16, 0x16, 0x18)),
                Content = new StackPanel { Margin = new Thickness(18), Children = { text, bar } }
            };

            var wc = new WebClient();
            wc.Headers[HttpRequestHeader.UserAgent] = "KamiPlayer";
            wc.DownloadProgressChanged += (s, e) =>
            {
                bar.Value = e.ProgressPercentage;
                text.Text = L.T("Stahuji jádro přehrávače… ", "Downloading the player engine… ") +
                            (e.BytesReceived / 1048576) + " / " + Math.Max(1, e.TotalBytesToReceive / 1048576) + " MB";
            };
            wc.DownloadFileCompleted += (s, e) =>
            {
                if (e.Cancelled) error = L.T("zrušeno", "cancelled");
                else if (e.Error != null) error = e.Error.Message;
                else
                {
                    text.Text = L.T("Rozbaluji…", "Unpacking…");
                    bar.IsIndeterminate = true;
                    error = Extract(archive, tmp, target);
                }
                win.Close();
            };
            win.Closing += (s, e) => { if (wc.IsBusy) wc.CancelAsync(); };
            win.Loaded += (s, e) => wc.DownloadFileAsync(new Uri(Url), archive);
            win.ShowDialog();

            try { Directory.Delete(tmp, true); } catch { }
            return error;
        }

        /// <summary>Vybalí DLL z archivu .7z nástrojem tar, který je součástí Windows.</summary>
        static string Extract(string archive, string tmp, string target)
        {
            try
            {
                string tar = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "tar.exe");
                if (!File.Exists(tar)) return L.T("ve Windows chybí nástroj tar.exe", "tar.exe is missing in Windows");
                var psi = new ProcessStartInfo(tar, "-xf \"" + archive + "\" -C \"" + tmp + "\" " + DllName)
                {
                    UseShellExecute = false, CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit(120000);
                    if (!p.HasExited || p.ExitCode != 0) return L.T("archiv se nepodařilo rozbalit", "the archive could not be unpacked");
                }
                string dll = Path.Combine(tmp, DllName);
                if (!File.Exists(dll)) return L.T("v archivu chybí ", "missing in the archive: ") + DllName;
                Directory.CreateDirectory(target);
                File.Copy(dll, Path.Combine(target, DllName), true);
                return null;
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
