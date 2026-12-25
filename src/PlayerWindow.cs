using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;

namespace KamiPlayer
{
    partial class PlayerWindow
    {
        public Window Win;
        readonly Settings set = Settings.Load();
        MpvPlayer mpv;
        readonly VideoHost host = new VideoHost();
        readonly string[] startFiles;

        Grid placeholder;
        Border hostSlot, barSlot, bar;
        Slider seek, vol;
        TextBlock timeCur, timeTotal, info;
        Button bPlay, bMute, bFull, bPrev, bNext, bSubs, bAudio, bMenu, bOpen, bStop;

        double duration, position;
        long playlistPos, playlistCount;
        string title = "";
        bool paused = true, idle = true, muted, dragging, settingSeek, settingVol, started;
        bool full;
        WindowState stateBeforeFull;
        Window overlay;
        ContextMenu menu;
        readonly DispatcherTimer hideTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) };
        readonly DispatcherTimer cursorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly CultureInfo Cs = new CultureInfo("cs-CZ");

        static readonly string[] VideoExt = FileTypes.Video;
        static readonly string[] SubExt = { ".srt", ".sub", ".ass", ".ssa", ".vtt", ".smi", ".idx", ".sup" };

        /// <summary>Klávesy a tlačítka myši, které jádro mpv posílá zpět programu.</summary>
        static readonly string[] MpvKeys =
        {
            "SPACE", "ENTER", "KP_ENTER", "Alt+ENTER", "ESC", "LEFT", "RIGHT", "UP", "DOWN",
            "Shift+LEFT", "Shift+RIGHT", "Ctrl+LEFT", "Ctrl+RIGHT", "Ctrl+UP", "Ctrl+DOWN", "Shift+UP", "Shift+DOWN",
            "PGUP", "PGDWN", "F1", ".", ",", "a", "c", "f", "l", "m", "n", "o", "p", "s", "t", "v", "x", "z", "e",
            "MBTN_LEFT_DBL", "MBTN_RIGHT", "MBTN_MID", "WHEEL_UP", "WHEEL_DOWN", "MOUSE_MOVE",
            "PLAYPAUSE", "PLAY", "PAUSE", "STOP", "NEXT", "PREV"
        };

        public PlayerWindow(string[] args)
        {
            startFiles = args;
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("window.xaml"))
                Win = (Window)XamlReader.Load(s);

            placeholder = (Grid)Win.FindName("Placeholder");
            hostSlot = (Border)Win.FindName("HostSlot");
            barSlot = (Border)Win.FindName("BarSlot");
            bar = (Border)Win.FindName("Bar");
            seek = (Slider)Win.FindName("Seek");
            vol = (Slider)Win.FindName("Vol");
            timeCur = (TextBlock)Win.FindName("TimeCur");
            timeTotal = (TextBlock)Win.FindName("TimeTotal");
            info = (TextBlock)Win.FindName("Info");
            bPlay = (Button)Win.FindName("BPlay");
            bMute = (Button)Win.FindName("BMute");
            bFull = (Button)Win.FindName("BFull");
            bPrev = (Button)Win.FindName("BPrev");
            bNext = (Button)Win.FindName("BNext");
            bSubs = (Button)Win.FindName("BSubs");
            bAudio = (Button)Win.FindName("BAudio");
            bMenu = (Button)Win.FindName("BMenu");
            bOpen = (Button)Win.FindName("BOpen");
            bStop = (Button)Win.FindName("BStop");

            Win.Width = Math.Max(520, set.Width);
            Win.Height = Math.Max(320, set.Height);
            Win.Topmost = set.OnTop;
            hostSlot.Child = host;
            InitList();
            ApplyLanguage();
            vol.Value = set.Volume;
            UpdateButtons();

            Win.ContentRendered += (s, e) => Start();
            Win.Closing += (s, e) => Close();
            Win.PreviewKeyDown += OnKey;
            Win.Drop += OnDrop;
            Win.PreviewMouseWheel += (s, e) => { if ((menu == null || !menu.IsOpen) && !listPanel.IsMouseOver) Volume(e.Delta > 0 ? 5 : -5); };
            placeholder.MouseLeftButtonUp += (s, e) => Open();
            placeholder.MouseRightButtonUp += (s, e) => ShowMenu(null);
            var support = (TextBlock)Win.FindName("Support");
            support.MouseLeftButtonUp += (s, e) => { e.Handled = true; Program.OpenSupport(); };
            support.MouseEnter += (s, e) => support.Foreground = (Brush)Win.Resources["Accent"];
            support.MouseLeave += (s, e) => support.Foreground = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x90));

            bOpen.Click += (s, e) => Open();
            bPlay.Click += (s, e) => TogglePause();
            bStop.Click += (s, e) => Stop();
            bPrev.Click += (s, e) => Prev();
            bNext.Click += (s, e) => Next();
            bMute.Click += (s, e) => ToggleMute();
            bFull.Click += (s, e) => ToggleFull();
            bMenu.Click += (s, e) => ShowMenu(bMenu);
            bSubs.Click += (s, e) => { var m = new ContextMenu(); FillSubs(m); OpenMenu(m, bSubs); };
            bAudio.Click += (s, e) => { var m = new ContextMenu(); FillAudio(m); OpenMenu(m, bAudio); };

            seek.ValueChanged += (s, e) =>
            {
                if (settingSeek || mpv == null || idle) return;
                mpv.Command("seek", seek.Value.ToString("0.###", Inv), dragging ? "absolute+keyframes" : "absolute");
                timeCur.Text = Fmt(seek.Value);
            };
            seek.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((s, e) => dragging = true));
            seek.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler((s, e) =>
            {
                dragging = false;
                if (mpv != null && !idle) mpv.Command("seek", seek.Value.ToString("0.###", Inv), "absolute");
            }));
            vol.ValueChanged += (s, e) => { Log("vol " + e.OldValue + " -> " + e.NewValue + (settingVol ? " (z mpv)" : "")); if (!settingVol && mpv != null) mpv.Set("volume", Math.Round(vol.Value)); };

            hideTimer.Tick += (s, e) => HideOverlay();
            cursorTimer.Tick += (s, e) =>
            {
                cursorTimer.Stop();
                if (full && overlay != null && !overlay.IsMouseOver && (menu == null || !menu.IsOpen)) { host.HideCursor = true; Win32.SetCursor(IntPtr.Zero); }
            };
            host.MouseMoved += () =>
            {
                host.HideCursor = false;
                if (!full) return;
                ShowOverlay();
                cursorTimer.Stop();
                cursorTimer.Start();
            };
            host.DoubleClicked += ToggleFull;
            host.RightClicked += () => ShowMenu(null);
            host.MiddleClicked += TogglePause;
            host.Wheel += d => Volume(d > 0 ? 5 : -5);
        }

        // ---------- Spuštění a ukončení jádra ----------

        void Start()
        {
            if (started) return;
            started = true;
            mpv = new MpvPlayer();
            mpv.SetWindow(host.Child);

            string conf = Path.Combine(Program.DataDir, "input.conf");
            var sb = new StringBuilder();
            foreach (string k in MpvKeys) sb.Append(k).Append(" script-message kamiplayer ").Append(k).Append('\n');
            File.WriteAllText(conf, sb.ToString(), new UTF8Encoding(false));
            string later = Path.Combine(Program.DataDir, "pozice");
            Directory.CreateDirectory(later);

            var opts = new[,]
            {
                { "config", "no" }, { "terminal", "no" }, { "osc", "no" }, { "ytdl", "no" },
                { "input-default-bindings", "no" }, { "input-vo-keyboard", "yes" }, { "input-conf", conf },
                { "idle", "yes" }, { "force-window", "yes" }, { "keep-open", "yes" },
                { "hwdec", "auto-safe" }, { "cursor-autohide", "1000" },
                { "volume", Math.Round(set.Volume).ToString(Inv) }, { "volume-max", "130" },
                { "sub-auto", "fuzzy" }, { "sub-codepage", set.Codepage },
                { "slang", "cs,cze,ces,sk,slo,slk,en,eng" },
                { "sub-font", "Arial" }, { "sub-bold", "yes" }, { "sub-font-size", "46" },
                { "sub-border-size", "3" }, { "sub-shadow-offset", "1" },
                { "sub-color", set.SubColor }, { "sub-scale", set.SubScale.ToString("0.0#", Inv) },
                { "sub-pos", set.SubPos.ToString("0", Inv) },
                { "osd-font", "Segoe UI" }, { "osd-font-size", "30" }, { "osd-duration", "1500" }, { "osd-bar-h", "2.5" },
                { "save-position-on-quit", "yes" }, { "watch-later-dir", later },
                { "watch-later-options", "start,sid,aid,sub-delay,audio-delay" },
                { "autocreate-playlist", set.AutoFolder ? "filter" : "no" }, { "loop-playlist", set.LoopList ? "inf" : "no" }, { "directory-filter-types", "video,audio" }
            };
            for (int i = 0; i < opts.GetLength(0); i++) mpv.SetOption(opts[i, 0], opts[i, 1]);
            mpv.Initialize();

            mpv.Observe("time-pos", MpvPlayer.FmtDouble);
            mpv.Observe("duration", MpvPlayer.FmtDouble);
            mpv.Observe("pause", MpvPlayer.FmtFlag);
            mpv.Observe("volume", MpvPlayer.FmtDouble);
            mpv.Observe("mute", MpvPlayer.FmtFlag);
            mpv.Observe("idle-active", MpvPlayer.FmtFlag);
            mpv.Observe("media-title", MpvPlayer.FmtString);
            mpv.Observe("playlist-pos", MpvPlayer.FmtInt64);
            mpv.Observe("playlist-count", MpvPlayer.FmtInt64);
            mpv.Observe("playlist", MpvPlayer.FmtString);
            mpv.PropertyChanged += OnProp;
            mpv.ClientMessage += a => { if (a.Length >= 2 && a[0] == "kamiplayer") { Log("z mpv"); Handle(a[1]); } };
            mpv.EndFile += (reason, err) =>
            {
                if (reason == 4)
                    MessageBox.Show(Win, L.T("Soubor se nepodařilo přehrát", "The file could not be played") + (err == null ? "." : ": " + err), "Kami Player",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
            };
            mpv.Start(Win.Dispatcher);

            if (startFiles.Length > 0) Load(startFiles, false);
        }

        void Close()
        {
            if (mpv == null) return;
            SavePosition();
            SaveCurrentList();
            set.Volume = mpv.GetDouble("volume", set.Volume);
            Rect r = Win.WindowState == WindowState.Normal && !full ? new Rect(0, 0, Win.Width, Win.Height) : Win.RestoreBounds;
            if (!r.IsEmpty && r.Width > 0) { set.Width = r.Width; set.Height = r.Height; }
            set.Save();
            if (overlay != null) { overlay.Content = null; overlay.Close(); }
            mpv.Shutdown();
            mpv = null;
        }

        // ---------- Stav přehrávání ----------

        void OnProp(string name, object v)
        {
            switch (name)
            {
                case "time-pos":
                    position = v is double ? (double)v : 0;
                    if (!dragging)
                    {
                        settingSeek = true;
                        seek.Value = Math.Min(position, seek.Maximum);
                        settingSeek = false;
                        timeCur.Text = Fmt(position);
                    }
                    break;
                case "duration":
                    duration = v is double ? (double)v : 0;
                    settingSeek = true;
                    seek.Maximum = Math.Max(duration, 1);
                    settingSeek = false;
                    timeTotal.Text = Fmt(duration);
                    break;
                case "pause":
                    paused = v is bool && (bool)v;
                    UpdatePlayIcon();
                    break;
                case "volume":
                    if (v is double) { settingVol = true; vol.Value = (double)v; settingVol = false; }
                    break;
                case "mute":
                    muted = v is bool && (bool)v;
                    bMute.Content = muted ? "\uE74F" : "\uE767";
                    break;
                case "idle-active":
                    idle = v is bool && (bool)v;
                    host.Visibility = idle ? Visibility.Hidden : Visibility.Visible;
                    placeholder.Visibility = idle ? Visibility.Visible : Visibility.Hidden;
                    if (idle)
                    {
                        title = "";
                        position = duration = 0;
                        settingSeek = true; seek.Value = 0; settingSeek = false;
                        timeCur.Text = timeTotal.Text = "0:00";
                        if (full) ExitFull();
                    }
                    UpdateTitle();
                    UpdateButtons();
                    UpdatePlayIcon();
                    break;
                case "media-title":
                    title = v as string ?? "";
                    UpdateTitle();
                    break;
                case "playlist-pos":
                    playlistPos = v is long ? (long)v : -1;
                    UpdateTitle();
                    if (playlistPos >= 0) lastPlayed = playlistPos;
                    RefreshList();
                    SaveCurrentList();
                    break;
                case "playlist-count":
                    playlistCount = v is long ? (long)v : 0;
                    UpdateTitle();
                    UpdateButtons();
                    break;
                case "playlist":
                    RefreshList();
                    break;
            }
        }

        void UpdateTitle()
        {
            if (idle || title == "") { Win.Title = "Kami Player"; info.Text = ""; return; }
            Win.Title = title + " – Kami Player";
            info.Text = playlistCount > 1 ? title + "   (" + (playlistPos + 1) + "/" + playlistCount + ")" : title;
        }

        void UpdatePlayIcon() { bPlay.Content = paused || idle ? "\uE768" : "\uE769"; }

        void UpdateButtons()
        {
            bPrev.IsEnabled = bNext.IsEnabled = playlistCount > 1;
            bStop.IsEnabled = bSubs.IsEnabled = bAudio.IsEnabled = !idle;
        }

        static string Fmt(double sec)
        {
            TimeSpan t = TimeSpan.FromSeconds(Math.Max(0, sec));
            return t.TotalHours >= 1
                ? string.Format("{0}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds)
                : string.Format("{0}:{1:00}", t.Minutes, t.Seconds);
        }

        void Osd(string text, int ms = 1500)
        {
            if (mpv != null && !idle) mpv.Command("show-text", text, ms.ToString(Inv));
        }

        // ---------- Klávesy ----------

        void OnKey(object sender, KeyEventArgs e)
        {
            if (menu != null && menu.IsOpen) return;
            if (ListKey(e)) return;
            string name = KeyName(e);
            if (name == null) return;
            e.Handled = true;
            Handle(name);
        }

        static string KeyName(KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            ModifierKeys m = Keyboard.Modifiers;
            string b = null;
            switch (k)
            {
                case Key.Space: b = "SPACE"; break;
                case Key.Enter: b = "ENTER"; break;
                case Key.Escape: b = "ESC"; break;
                case Key.Left: b = "LEFT"; break;
                case Key.Right: b = "RIGHT"; break;
                case Key.Up: b = "UP"; break;
                case Key.Down: b = "DOWN"; break;
                case Key.PageUp: b = "PGUP"; break;
                case Key.PageDown: b = "PGDWN"; break;
                case Key.F1: b = "F1"; break;
                case Key.OemPeriod: b = "."; break;
                case Key.OemComma: b = ","; break;
                case Key.MediaPlayPause: b = "PLAYPAUSE"; break;
                case Key.MediaStop: b = "STOP"; break;
                case Key.MediaNextTrack: b = "NEXT"; break;
                case Key.MediaPreviousTrack: b = "PREV"; break;
                default:
                    if (k >= Key.A && k <= Key.Z && (m & (ModifierKeys.Control | ModifierKeys.Alt)) == 0)
                        return ((char)('a' + (k - Key.A))).ToString();
                    return null;
            }
            if (b == "ENTER") return b;
            if (m == ModifierKeys.Control) return "Ctrl+" + b;
            if (m == ModifierKeys.Shift) return "Shift+" + b;
            return m == ModifierKeys.None ? b : null;
        }

        void Handle(string key)
        {
            Log("klavesa " + key);
            if (mpv == null) return;
            switch (key)
            {
                case "SPACE": case "PLAYPAUSE": case "PLAY": case "PAUSE": case "MBTN_MID": TogglePause(); break;
                case "ENTER": case "KP_ENTER": case "Alt+ENTER": case "f": case "MBTN_LEFT_DBL": ToggleFull(); break;
                case "ESC": if (full) ExitFull(); break;
                case "LEFT": SeekBy(-5); break;
                case "RIGHT": SeekBy(5); break;
                case "Shift+LEFT": SeekBy(-1); break;
                case "Shift+RIGHT": SeekBy(1); break;
                case "Ctrl+LEFT": SeekBy(-60); break;
                case "Ctrl+RIGHT": SeekBy(60); break;
                case "UP": case "WHEEL_UP": Volume(5); break;
                case "DOWN": case "WHEEL_DOWN": Volume(-5); break;
                case "m": ToggleMute(); break;
                case "z": SubDelay(-0.1); break;
                case "x": SubDelay(0.1); break;
                case "c": SubDelay(0); break;
                case "Ctrl+UP": SubScale(0.1); break;
                case "Ctrl+DOWN": SubScale(-0.1); break;
                case "Shift+UP": SubPos(-3); break;
                case "Shift+DOWN": SubPos(3); break;
                case "v": ToggleSubs(); break;
                case "s": CycleTrack("sub"); break;
                case "a": CycleTrack("audio"); break;
                case "n": case "PGDWN": case "NEXT": Next(); break;
                case "p": case "PGUP": case "PREV": Prev(); break;
                case "STOP": Stop(); break;
                case "o": Open(); break;
                case "l": LoadSubs(); break;
                case "t": ToggleOnTop(); break;
                case "e": ToggleList(); break;
                case "F1": Help(); break;
                case ".": if (!idle) mpv.Command("frame-step"); break;
                case ",": if (!idle) mpv.Command("frame-back-step"); break;
                case "MBTN_RIGHT": ShowMenu(null); break;
                case "MOUSE_MOVE": ShowOverlay(); break;
            }
        }

        static readonly bool Debug = Environment.GetEnvironmentVariable("KAMIPLAYER_LADENI") == "1";
        static void Log(string s)
        {
            if (Debug) File.AppendAllText(Path.Combine(Program.DataDir, "ladeni.log"), DateTime.Now.ToString("HH:mm:ss.fff ") + s + "\r\n");
        }

        // ---------- Akce ----------

        static bool IsSub(string f) { return SubExt.Contains(Path.GetExtension(f).ToLowerInvariant()); }

        void Load(IEnumerable<string> files, bool append)
        {
            if (mpv == null) return;
            if (!idle && !append) SavePosition();
            var items = files.ToList();
            if (!append && items.Count == 1 && IsList(items[0])) { OpenList(items[0]); return; }
            if (!append) currentList = null;
            bool first = !append;
            foreach (string f in items)
            {
                if (IsList(f)) { mpv.Command("loadlist", f, first ? "replace" : "append-play"); first = false; continue; }
                mpv.Command("loadfile", f, first ? "replace" : "append-play");
                first = false;
            }
        }

        /// <summary>Zapamatuje místo ve filmu; u dokoukaného nebo sotva začatého ho zapomene.</summary>
        void SavePosition()
        {
            if (mpv == null || idle) return;
            bool atEnd = mpv.GetFlag("eof-reached") || (duration > 0 && position > duration - 30);
            mpv.Command(atEnd || position < 15 ? "delete-watch-later-config" : "write-watch-later-config");
        }

        void Open()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = L.T("Otevřít film", "Open movie"),
                Multiselect = true,
                Filter = "Video|" + string.Join(";", VideoExt.Select(x => "*" + x)) + L.T("|Zvuk|*.mp3;*.flac;*.ogg;*.opus;*.m4a;*.wav;*.wma|Všechny soubory|*.*", "|Audio|*.mp3;*.flac;*.ogg;*.opus;*.m4a;*.wav;*.wma|All files|*.*")
            };
            if (dlg.ShowDialog(Win) == true)
                Load(dlg.FileNames.OrderBy(f => f, Natural.Instance), false);
        }

        void LoadSubs()
        {
            if (idle) return;
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = L.T("Načíst titulky", "Load subtitles"),
                Multiselect = true,
                Filter = L.T("Titulky|", "Subtitles|") + string.Join(";", SubExt.Select(x => "*" + x)) + L.T("|Všechny soubory|*.*", "|All files|*.*")
            };
            string path = mpv.Get("path");
            try { if (path != null && File.Exists(path)) dlg.InitialDirectory = Path.GetDirectoryName(path); } catch { }
            if (dlg.ShowDialog(Win) == true)
                foreach (string f in dlg.FileNames) mpv.Command("sub-add", f, "select");
        }

        void OnDrop(object sender, DragEventArgs e)
        {
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            if (!idle && files.All(IsSub))
                foreach (string f in files) mpv.Command("sub-add", f, "select");
            else
                Load(files.OrderBy(f => f, Natural.Instance), (Keyboard.Modifiers & ModifierKeys.Shift) != 0);
        }

        void TogglePause()
        {
            if (idle)
            {
                if (playlistCount > 0) PlayIndex(Math.Min(Math.Max(lastPlayed, 0), playlistCount - 1));
                else Open();
                return;
            }
            mpv.Command("cycle", "pause");
        }

        void Stop() { if (idle) return; SavePosition(); mpv.Command("stop", "keep-playlist"); }
        void Next() { if (playlistCount < 2) return; if (idle) { PlayIndex(Math.Min(lastPlayed + 1, playlistCount - 1)); return; } if (playlistPos >= playlistCount - 1 && !set.LoopList) return; SavePosition(); mpv.Command("playlist-next"); }
        void Prev() { if (playlistCount < 2) return; if (idle) { PlayIndex(Math.Max(lastPlayed - 1, 0)); return; } if (playlistPos <= 0 && !set.LoopList) return; SavePosition(); mpv.Command("playlist-prev"); }

        void SeekBy(double s)
        {
            if (idle) return;
            mpv.Command("osd-msg-bar", "seek", s.ToString(Inv), "relative");
        }

        void Volume(double d)
        {
            if (mpv == null) return;
            double v = Math.Max(0, Math.Min(130, Math.Round(mpv.GetDouble("volume", vol.Value) + d)));
            mpv.Set("volume", v);
            if (muted && d > 0) mpv.Set("mute", "no");
            Osd(L.T("Hlasitost ", "Volume ") + v.ToString("0", Inv) + " %");
        }

        void ToggleMute()
        {
            mpv.Command("cycle", "mute");
            Osd(mpv.GetFlag("mute") ? L.T("Zvuk ztlumen", "Muted") : L.T("Zvuk zapnut", "Sound on"));
        }

        void SubDelay(double d)
        {
            if (idle) return;
            if (d == 0) mpv.Set("sub-delay", "0");
            else mpv.Command("add", "sub-delay", d.ToString(Inv));
            Osd(L.T("Posun titulků ", "Subtitle delay ") + SubDelayText());
        }

        string SubDelayText()
        {
            return mpv.GetDouble("sub-delay", 0).ToString("+0.0;−0.0;0.0", L.En ? Inv : Cs) + " s";
        }

        void SubScale(double d)
        {
            set.SubScale = Math.Max(0.4, Math.Min(3, Math.Round(set.SubScale + d, 2)));
            mpv.Set("sub-scale", set.SubScale);
            Osd(L.T("Velikost titulků ", "Subtitle size ") + Math.Round(set.SubScale * 100) + " %");
        }

        void SubPos(double d)
        {
            set.SubPos = Math.Max(10, Math.Min(150, set.SubPos + d));
            mpv.Set("sub-pos", set.SubPos);
            Osd(set.SubPos <= 100 ? L.T("Titulky výš/níž: ", "Subtitle position: ") + set.SubPos.ToString("0", Inv) : L.T("Titulky pod obrazem: ", "Subtitle position (below video): ") + set.SubPos.ToString("0", Inv));
        }

        void SetSubColor(string c) { set.SubColor = c; mpv.Set("sub-color", c); }

        void SetCodepage(string cp)
        {
            set.Codepage = cp;
            mpv.Set("sub-codepage", cp);
            mpv.Command("sub-reload");
        }

        void ToggleSubs()
        {
            if (idle) return;
            mpv.Command("cycle", "sub-visibility");
            Osd(mpv.GetFlag("sub-visibility") ? L.T("Titulky zobrazené", "Subtitles shown") : L.T("Titulky skryté", "Subtitles hidden"));
        }

        void CycleTrack(string type)
        {
            if (idle) return;
            mpv.Command("cycle", type);
            Track t = mpv.Tracks(type).FirstOrDefault(x => x.Selected);
            Osd((type == "sub" ? L.T("Titulky: ", "Subtitles: ") : L.T("Zvuk: ", "Audio: ")) + (t == null ? "vypnuto" : Label(t)));
        }

        void ToggleOnTop()
        {
            set.OnTop = !set.OnTop;
            Win.Topmost = set.OnTop;
            if (overlay != null) overlay.Topmost = set.OnTop;
            Osd(set.OnTop ? L.T("Vždy navrchu", "Always on top") : L.T("Vždy navrchu vypnuto", "Always on top off"));
        }

        void Help()
        {
            string text =
                L.T("Mezerník – přehrát / pozastavit\n", "Space – play / pause\n") +
                L.T("← → – posun o 5 s  (Shift 1 s, Ctrl 1 min)\n", "← → – seek 5 s  (Shift 1 s, Ctrl 1 min)\n") +
                L.T("↑ ↓ nebo kolečko – hlasitost,  M – ztlumit\n", "↑ ↓ or mouse wheel – volume,  M – mute\n") +
                L.T("Enter, F, dvojklik – celá obrazovka,  Esc – zpět\n", "Enter, F, double-click – full screen,  Esc – back\n") +
                L.T("N / P – další / předchozí soubor\n", "N / P – next / previous file\n") +
                L.T("Z / X – titulky o 0,1 s dříve / později,  C – vynulovat\n", "Z / X – subtitles 0.1 s earlier / later,  C – reset\n") +
                L.T("V – skrýt titulky,  S – další titulky,  A – další zvuk\n", "V – hide subtitles,  S – next subtitles,  A – next audio\n") +
                L.T("Ctrl+↑ ↓ – velikost titulků,  Shift+↑ ↓ – výška titulků\n", "Ctrl+↑ ↓ – subtitle size,  Shift+↑ ↓ – subtitle position\n") +
                L.T("L – načíst titulky,  O – otevřít,  T – vždy navrchu\n", "L – load subtitles,  O – open,  T – always on top\n") +
                L.T(", . – snímek zpět / vpřed,  pravé tlačítko – nabídka", ", . – frame back / forward,  right click – menu");
            if (idle) MessageBox.Show(Win, text, L.T("Klávesové zkratky", "Keyboard shortcuts"), MessageBoxButton.OK, MessageBoxImage.Information);
            else Osd(text, 8000);
        }

        // ---------- Stopy ----------

        static readonly Dictionary<string, string> Langs = new Dictionary<string, string>
        {
            { "cs", "Čeština" }, { "cze", "Čeština" }, { "ces", "Čeština" }, { "sk", "Slovenština" }, { "slo", "Slovenština" }, { "slk", "Slovenština" },
            { "en", "Angličtina" }, { "eng", "Angličtina" }, { "de", "Němčina" }, { "ger", "Němčina" }, { "deu", "Němčina" },
            { "fr", "Francouzština" }, { "fre", "Francouzština" }, { "fra", "Francouzština" }, { "es", "Španělština" }, { "spa", "Španělština" },
            { "it", "Italština" }, { "ita", "Italština" }, { "pl", "Polština" }, { "pol", "Polština" }, { "ru", "Ruština" }, { "rus", "Ruština" },
            { "hu", "Maďarština" }, { "hun", "Maďarština" }, { "uk", "Ukrajinština" }, { "ukr", "Ukrajinština" },
            { "ja", "Japonština" }, { "jpn", "Japonština" }, { "ko", "Korejština" }, { "kor", "Korejština" }, { "zh", "Čínština" }, { "chi", "Čínština" },
            { "pt", "Portugalština" }, { "por", "Portugalština" }, { "nl", "Nizozemština" }, { "dut", "Nizozemština" }, { "nld", "Nizozemština" }
        };

        static string Label(Track t)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(t.Lang))
            {
                string l;
                parts.Add(Langs.TryGetValue(t.Lang.ToLowerInvariant(), out l) ? LangName(l) : t.Lang);
            }
            if (!string.IsNullOrEmpty(t.Title)) parts.Add(t.Title);
            string s = parts.Count > 0 ? string.Join(" – ", parts) : L.T("Stopa ", "Track ") + t.Id;
            if (t.External) s += L.T("  (soubor)", "  (file)");
            else if (!string.IsNullOrEmpty(t.Codec)) s += "  (" + t.Codec + ")";
            return s;
        }

        // ---------- Nabídky ----------

        static MenuItem Item(ItemsControl parent, string header, string gesture, Action a, bool enabled = true, bool isChecked = false)
        {
            var mi = new MenuItem { Header = header.Replace("_", "__"), InputGestureText = gesture ?? "", IsEnabled = enabled, IsChecked = isChecked };
            mi.Click += (s, e) => a();
            parent.Items.Add(mi);
            return mi;
        }

        static MenuItem Sub(ItemsControl parent, string header, bool enabled = true)
        {
            var mi = new MenuItem { Header = header, IsEnabled = enabled };
            parent.Items.Add(mi);
            return mi;
        }

        void FillSubs(ItemsControl m)
        {
            List<Track> tracks = idle ? new List<Track>() : mpv.Tracks("sub");
            Item(m, L.T("Vypnout titulky", "Subtitles off"), null, () => mpv.Set("sid", "no"), !idle, !idle && !tracks.Any(t => t.Selected));
            foreach (Track t in tracks)
            {
                long id = t.Id;
                Item(m, Label(t), null, () => mpv.Set("sid", id.ToString(Inv)), true, t.Selected);
            }
            m.Items.Add(new Separator());
            Item(m, L.T("Načíst ze souboru…", "Load from file…"), "L", LoadSubs, !idle);
            Item(m, L.T("Zobrazovat titulky", "Show subtitles"), "V", ToggleSubs, !idle, idle || mpv.GetFlag("sub-visibility"));

            MenuItem delay = Sub(m, L.T("Posun titulků", "Subtitle delay") + (idle ? "" : "   (" + SubDelayText() + ")"), !idle);
            Item(delay, L.T("O 0,1 s dříve", "0.1 s earlier"), "Z", () => SubDelay(-0.1));
            Item(delay, L.T("O 0,1 s později", "0.1 s later"), "X", () => SubDelay(0.1));
            Item(delay, L.T("O 1 s dříve", "1 s earlier"), null, () => SubDelay(-1));
            Item(delay, L.T("O 1 s později", "1 s later"), null, () => SubDelay(1));
            Item(delay, L.T("Vynulovat", "Reset"), "C", () => SubDelay(0));

            MenuItem look = Sub(m, L.T("Vzhled titulků", "Subtitle appearance"));
            Item(look, L.T("Větší", "Larger"), "Ctrl+↑", () => SubScale(0.1));
            Item(look, L.T("Menší", "Smaller"), "Ctrl+↓", () => SubScale(-0.1));
            Item(look, L.T("Výš", "Higher"), "Shift+↑", () => SubPos(-3));
            Item(look, L.T("Níž", "Lower"), "Shift+↓", () => SubPos(3));
            look.Items.Add(new Separator());
            Item(look, L.T("Bílé", "White"), null, () => SetSubColor("#FFFFFF"), true, set.SubColor == "#FFFFFF");
            Item(look, L.T("Žluté", "Yellow"), null, () => SetSubColor("#FFE94D"), true, set.SubColor == "#FFE94D");
            look.Items.Add(new Separator());
            Item(look, L.T("Výchozí velikost a výška", "Default size and position"), null, () =>
            {
                set.SubScale = 1; set.SubPos = 100;
                mpv.Set("sub-scale", 1); mpv.Set("sub-pos", 100);
            });

            MenuItem enc = Sub(m, L.T("Kódování titulků", "Subtitle encoding"));
            var cps = new[,]
            {
                { L.T("Středoevropské – Windows-1250 (doporučeno)", "Central European – Windows-1250 (recommended)"), "cp1250" }, { L.T("Středoevropské – ISO-8859-2", "Central European – ISO-8859-2"), "iso-8859-2" },
                { L.T("Západoevropské – Windows-1252", "Western European – Windows-1252"), "cp1252" }, { L.T("Azbuka – Windows-1251", "Cyrillic – Windows-1251"), "cp1251" }, { L.T("Zjistit automaticky", "Detect automatically"), "auto" }
            };
            for (int i = 0; i < cps.GetLength(0); i++)
            {
                string cp = cps[i, 1];
                Item(enc, cps[i, 0], null, () => SetCodepage(cp), true, set.Codepage == cp);
            }
        }

        void FillAudio(ItemsControl m)
        {
            List<Track> tracks = idle ? new List<Track>() : mpv.Tracks("audio");
            if (tracks.Count == 0) Item(m, L.T("Žádná zvuková stopa", "No audio track"), null, () => { }, false);
            foreach (Track t in tracks)
            {
                long id = t.Id;
                Item(m, Label(t), null, () => mpv.Set("aid", id.ToString(Inv)), true, t.Selected);
            }
        }

        void ShowMenu(UIElement anchor)
        {
            var m = new ContextMenu();
            Item(m, L.T("Otevřít soubor…", "Open file…"), "O", Open);
            Item(m, L.T("Zastavit", "Stop"), null, Stop, !idle);
            m.Items.Add(new Separator());
            FillSubs(Sub(m, L.T("Titulky", "Subtitles")));
            FillAudio(Sub(m, L.T("Zvuková stopa", "Audio track"), !idle));
            m.Items.Add(new Separator());
            Item(m, L.T("Celá obrazovka", "Full screen"), "Enter", ToggleFull, true, full);
            Item(m, L.T("Seznam přehrávání", "Playlist"), "E", ToggleList, true, set.ListVisible);
            MenuItem pl = Sub(m, L.T("Možnosti seznamu", "Playlist options"));
            Item(pl, L.T("Opakovat seznam dokola", "Repeat playlist"), null, ToggleLoop, true, set.LoopList);
            Item(pl, L.T("Přidat další soubory ze složky otevřeného filmu", "Add other files from the movie's folder"), null, ToggleAutoFolder, true, set.AutoFolder);
            Item(pl, L.T("Uložit seznam…", "Save playlist…"), null, SaveListAs, playlistCount > 0);
            Item(pl, L.T("Otevřít seznam…", "Open playlist…"), null, OpenListDialog);
            Item(m, L.T("Vždy navrchu", "Always on top"), "T", ToggleOnTop, true, set.OnTop);
            m.Items.Add(new Separator());
            Item(m, L.T("Přidat do nabídky „Otevřít v programu“", "Add to the “Open with” menu"), null, RegisterTypes);
            LanguageMenu(m);
            Item(m, L.T("Klávesové zkratky", "Keyboard shortcuts"), "F1", Help);
            Item(m, L.T("☕ Podpořit autora (Buy Me a Coffee)", "☕ Support the author (Buy Me a Coffee)"), null, Program.OpenSupport);
            Item(m, L.T("Konec", "Exit"), "Alt+F4", () => Win.Close());
            OpenMenu(m, anchor);
        }

        void OpenMenu(ContextMenu m, UIElement anchor)
        {
            if (menu != null) menu.IsOpen = false;
            menu = m;
            if (anchor != null) { m.PlacementTarget = anchor; m.Placement = PlacementMode.Top; }
            else { m.PlacementTarget = Win; m.Placement = PlacementMode.MousePoint; }
            m.Closed += (s, e) => { if (full) hideTimer.Start(); };
            m.IsOpen = true;
        }

        void RegisterTypes()
        {
            try
            {
                FileTypes.Register();
                if (MessageBox.Show(Win,
                        L.T("Kami Player je v nabídce „Otevřít v programu“ u filmů.\n\nChcete ho nastavit jako výchozí přehrávač? Otevřu nastavení Windows, kde vyberte Kami Player u přípon .mkv, .mp4, .avi a dalších.", "Kami Player is now in the “Open with” menu for videos.\n\nDo you want to make it the default player? Windows Settings will open; choose Kami Player for .mkv, .mp4, .avi and other extensions."),
                        "Kami Player", MessageBoxButton.YesNo, MessageBoxImage.Information) == MessageBoxResult.Yes)
                    System.Diagnostics.Process.Start("ms-settings:defaultapps");
            }
            catch (Exception ex)
            {
                MessageBox.Show(Win, L.T("Zápis se nepodařil: ", "Registration failed: ") + ex.Message, "Kami Player", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ---------- Celá obrazovka ----------

        void ToggleFull() { if (full) ExitFull(); else EnterFull(); }

        void EnterFull()
        {
            if (full) return;
            full = true;
            stateBeforeFull = Win.WindowState;
            Win.WindowStyle = WindowStyle.None;
            Win.ResizeMode = ResizeMode.NoResize;
            if (Win.WindowState == WindowState.Maximized) Win.WindowState = WindowState.Normal;
            Win.WindowState = WindowState.Maximized;

            listPanel.Visibility = Visibility.Collapsed;
            barSlot.Child = null;
            overlay = new Window
            {
                WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
                ShowInTaskbar = false, ShowActivated = false, ResizeMode = ResizeMode.NoResize,
                SizeToContent = SizeToContent.Height, Owner = Win, Topmost = Win.Topmost, Content = bar
            };
            overlay.PreviewKeyDown += OnKey;
            overlay.MouseMove += (s, e) => ShowOverlay();
            overlay.PreviewMouseWheel += (s, e) => Volume(e.Delta > 0 ? 5 : -5);
            bFull.Content = "\uE73F";
            ShowOverlay();
        }

        void ExitFull()
        {
            if (!full) return;
            full = false;
            hideTimer.Stop();
            cursorTimer.Stop();
            host.HideCursor = false;
            if (mpv != null) mpv.Set("sub-margin-y", "22");
            if (overlay != null) { overlay.Content = null; overlay.Close(); overlay = null; }
            barSlot.Child = bar;
            listPanel.Visibility = set.ListVisible ? Visibility.Visible : Visibility.Collapsed;
            Win.WindowStyle = WindowStyle.SingleBorderWindow;
            Win.ResizeMode = ResizeMode.CanResize;
            Win.WindowState = stateBeforeFull;
            bFull.Content = "\uE740";
            Win.Activate();
        }

        void ShowOverlay()
        {
            if (!full || overlay == null) return;
            var hwnd = new System.Windows.Interop.WindowInteropHelper(Win).Handle;
            Win32.RECT r = Win32.MonitorOf(hwnd);
            var src = PresentationSource.FromVisual(Win);
            Matrix t = src != null ? src.CompositionTarget.TransformFromDevice : Matrix.Identity;
            Point tl = t.Transform(new Point(r.Left, r.Top)), br = t.Transform(new Point(r.Right, r.Bottom));
            overlay.Left = tl.X;
            overlay.Width = br.X - tl.X;
            if (!overlay.IsVisible) overlay.Show();
            overlay.UpdateLayout();
            overlay.Top = br.Y - overlay.ActualHeight;
            if (mpv != null) mpv.Set("sub-margin-y", Math.Round(22 + overlay.ActualHeight / (br.Y - tl.Y) * 720));
            hideTimer.Stop();
            hideTimer.Start();
        }

        void HideOverlay()
        {
            hideTimer.Stop();
            if (overlay == null) return;
            if (overlay.IsMouseOver || (menu != null && menu.IsOpen)) { hideTimer.Start(); return; }
            overlay.Hide();
            if (mpv != null) mpv.Set("sub-margin-y", "22");
        }
    }
}
