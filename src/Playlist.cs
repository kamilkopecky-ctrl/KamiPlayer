using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace KamiPlayer
{
    /// <summary>Seznam přehrávání: panel vpravo, řazení, ukládání do .m3u8 a pamatování dílu.</summary>
    partial class PlayerWindow
    {
        Border listPanel;
        ListBox list;
        TextBlock listInfo, listEmpty;
        Button bList, lLoop;
        Brush accent, fg;

        /// <summary>Soubor seznamu, který se průběžně ukládá (i s rozkoukaným dílem).</summary>
        string currentList;
        long lastPlayed;
        int pendingSelect = -1;
        Point dragStart;
        int dragIndex = -1;

        const string DragFormat = "KamiPlayerPolozka";
        const string PosMark = "#KAMIPLAYER-DIL:";
        static readonly string[] ListExt = { ".m3u", ".m3u8", ".pls" };

        static bool IsList(string f) { return ListExt.Contains(Path.GetExtension(f).ToLowerInvariant()); }

        void InitList()
        {
            listPanel = (Border)Win.FindName("ListPanel");
            list = (ListBox)Win.FindName("List");
            listInfo = (TextBlock)Win.FindName("ListInfo");
            listEmpty = (TextBlock)Win.FindName("ListEmpty");
            bList = (Button)Win.FindName("BList");
            lLoop = (Button)Win.FindName("LLoop");
            accent = (Brush)Win.Resources["Accent"];
            fg = (Brush)Win.Resources["Fg"];

            bList.Click += (s, e) => ToggleList();
            Click("LClose", ToggleList);
            Click("LAdd", AddFiles);
            Click("LAddFolder", AddFolder);
            Click("LUp", () => MoveSelected(-1));
            Click("LDown", () => MoveSelected(1));
            Click("LRemove", RemoveSelected);
            Click("LClear", ClearList);
            Click("LShuffle", () => { if (mpv != null && playlistCount > 1) { mpv.Command("playlist-shuffle"); Osd(L.T("Pořadí zamícháno", "Shuffled")); } });
            Click("LLoop", ToggleLoop);
            Click("LSave", SaveListAs);
            Click("LOpen", OpenListDialog);

            listPanel.Visibility = set.ListVisible ? Visibility.Visible : Visibility.Collapsed;
            UpdateListButtons();

            list.MouseDoubleClick += (s, e) =>
            {
                int i = IndexAt(e.OriginalSource);
                if (i >= 0) PlayIndex(i);
            };
            list.PreviewMouseLeftButtonDown += (s, e) => { dragStart = e.GetPosition(list); dragIndex = IndexAt(e.OriginalSource); };
            list.PreviewMouseMove += (s, e) =>
            {
                if (e.LeftButton != MouseButtonState.Pressed || dragIndex < 0) return;
                Vector d = e.GetPosition(list) - dragStart;
                if (Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;
                int from = dragIndex;
                dragIndex = -1;
                DragDrop.DoDragDrop(list, new DataObject(DragFormat, from), DragDropEffects.Move);
            };
            list.DragOver += (s, e) =>
            {
                e.Effects = e.Data.GetDataPresent(DragFormat) ? DragDropEffects.Move
                    : e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
                e.Handled = true;
            };
            list.Drop += OnListDrop;
            list.MouseRightButtonUp += (s, e) =>
            {
                int i = IndexAt(e.OriginalSource);
                if (i < 0) return;
                if (!((ListBoxItem)list.Items[i]).IsSelected) list.SelectedIndex = i;
                var m = new ContextMenu();
                Item(m, L.T("Přehrát", "Play"), "Enter", () => PlayIndex(i));
                Item(m, L.T("Odebrat ze seznamu", "Remove from playlist"), "Delete", RemoveSelected);
                Item(m, L.T("Zobrazit ve složce", "Show in folder"), null, () => ShowInFolder(i));
                OpenMenu(m, null);
                e.Handled = true;
            };
        }

        void Click(string name, Action a) { ((Button)Win.FindName(name)).Click += (s, e) => a(); }

        int IndexAt(object source)
        {
            var d = source as DependencyObject;
            while (d != null && !(d is ListBoxItem))
                d = d is Visual || d is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
            return d == null ? -1 : list.Items.IndexOf(d);
        }

        // ---------- Zobrazení ----------

        void ToggleList()
        {
            if (full) ExitFull();
            set.ListVisible = !set.ListVisible;
            listPanel.Visibility = set.ListVisible ? Visibility.Visible : Visibility.Collapsed;
            // V normálním okně panel okno rozšíří, aby se obraz nezmenšil.
            if (Win.WindowState == WindowState.Normal)
            {
                double w = listPanel.Width;
                if (set.ListVisible && Win.Left + Win.Width + w <= SystemParameters.WorkArea.Right) Win.Width += w;
                else if (!set.ListVisible && Win.Width - w >= 640) Win.Width -= w;
            }
            UpdateListButtons();
            if (set.ListVisible) { RefreshList(); list.Focus(); }
        }

        void UpdateListButtons()
        {
            bList.Foreground = set.ListVisible ? accent : fg;
            lLoop.Foreground = set.LoopList ? accent : fg;
        }

        static string Files(int n)
        {
            if (L.En) return n + (n == 1 ? " file" : " files");
            return n + (n == 1 ? " soubor" : n >= 2 && n <= 4 ? " soubory" : " souborů");
        }

        static string DisplayName(string file, string title)
        {
            if (!string.IsNullOrEmpty(title)) return title;
            if (file.Contains("://")) return file;
            return Path.GetFileNameWithoutExtension(file.TrimEnd('\\', '/'));
        }

        void RefreshList()
        {
            if (list == null || mpv == null) return;
            int n = (int)mpv.GetDouble("playlist-count", 0);
            while (list.Items.Count > n) list.Items.RemoveAt(list.Items.Count - 1);
            while (list.Items.Count < n) list.Items.Add(new ListBoxItem());

            for (int i = 0; i < n; i++)
            {
                string p = "playlist/" + i + "/";
                string file = mpv.Get(p + "filename") ?? "";
                bool cur = mpv.Get(p + "current") == "yes" && !idle;
                var item = (ListBoxItem)list.Items[i];

                var g = new Grid();
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                g.ColumnDefinitions.Add(new ColumnDefinition());
                var num = new TextBlock
                {
                    Text = cur ? "\uE768" : (i + 1).ToString(CultureInfo.InvariantCulture),
                    Foreground = cur ? accent : (Brush)Win.Resources["FgDim"],
                    FontSize = 12, VerticalAlignment = VerticalAlignment.Center
                };
                if (cur) num.FontFamily = (FontFamily)Win.Resources["Icons"];
                var name = new TextBlock
                {
                    Text = DisplayName(file, mpv.Get(p + "title")),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    Foreground = cur ? accent : fg,
                    FontWeight = cur ? FontWeights.SemiBold : FontWeights.Normal
                };
                Grid.SetColumn(name, 1);
                g.Children.Add(num);
                g.Children.Add(name);
                item.Content = g;
                item.ToolTip = file;
            }

            listEmpty.Visibility = n == 0 ? Visibility.Visible : Visibility.Collapsed;
            listInfo.Text = n == 0 ? "" : Files(n) + (currentList != null ? "  ·  " + Path.GetFileName(currentList) : "");
            if (pendingSelect >= 0 && pendingSelect < n)
            {
                list.SelectedIndex = pendingSelect;
                list.ScrollIntoView(list.Items[pendingSelect]);
            }
            pendingSelect = -1;
            SaveCurrentList();
        }

        // ---------- Úpravy seznamu ----------

        void PlayIndex(long i)
        {
            if (mpv == null || i < 0) return;
            if (!idle) SavePosition();
            mpv.Command("playlist-play-index", i.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>Přidá soubory na konec seznamu; když nic nehraje, nic se samo nespustí.</summary>
        void Append(IEnumerable<string> files, int insertAt)
        {
            if (mpv == null) return;
            int before = (int)mpv.GetDouble("playlist-count", 0);
            foreach (string f in files)
            {
                if (IsList(f)) { foreach (string e in ParseList(f).Item1) mpv.Command("loadfile", e, "append"); }
                else mpv.Command("loadfile", f, "append");
            }
            int added = (int)mpv.GetDouble("playlist-count", 0) - before;
            if (insertAt >= 0 && insertAt < before)
                for (int k = 0; k < added; k++)
                    mpv.Command("playlist-move", (before + k).ToString(CultureInfo.InvariantCulture), (insertAt + k).ToString(CultureInfo.InvariantCulture));
            if (added > 0) Osd(L.T("Přidáno do seznamu: ", "Added to playlist: ") + Files(added));
        }

        void OnListDrop(object sender, DragEventArgs e)
        {
            e.Handled = true;
            if (mpv == null) return;
            int target = IndexAt(e.OriginalSource);
            int n = list.Items.Count;
            if (target < 0) target = n;
            if (e.Data.GetDataPresent(DragFormat))
            {
                int from = (int)e.Data.GetData(DragFormat);
                if (target == from || target == from + 1) return;
                mpv.Command("playlist-move", from.ToString(CultureInfo.InvariantCulture), target.ToString(CultureInfo.InvariantCulture));
                pendingSelect = target > from ? target - 1 : target;
                return;
            }
            var files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files != null) Append(files.OrderBy(f => f, Natural.Instance), target);
        }

        void AddFiles()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = L.T("Přidat do seznamu", "Add to playlist"),
                Multiselect = true,
                Filter = "Video|" + string.Join(";", VideoExt.Select(x => "*" + x)) + L.T("|Zvuk|*.mp3;*.flac;*.ogg;*.opus;*.m4a;*.wav;*.wma|Všechny soubory|*.*", "|Audio|*.mp3;*.flac;*.ogg;*.opus;*.m4a;*.wav;*.wma|All files|*.*")
            };
            if (dlg.ShowDialog(Win) == true) Append(dlg.FileNames.OrderBy(f => f, Natural.Instance), -1);
        }

        void AddFolder()
        {
            string dir = FolderPicker.Pick(Win, L.T("Vyberte složku s filmy nebo díly seriálu", "Choose a folder with movies or episodes"));
            if (dir != null) Append(new[] { dir }, -1);
        }

        void MoveSelected(int dir)
        {
            int i = list.SelectedIndex, n = list.Items.Count;
            if (mpv == null || i < 0) return;
            if (dir < 0 && i > 0) { mpv.Command("playlist-move", i.ToString(), (i - 1).ToString()); pendingSelect = i - 1; }
            else if (dir > 0 && i < n - 1) { mpv.Command("playlist-move", i.ToString(), (i + 2).ToString()); pendingSelect = i + 1; }
        }

        void RemoveSelected()
        {
            if (mpv == null) return;
            var idx = list.SelectedItems.Cast<ListBoxItem>().Select(x => list.Items.IndexOf(x)).Where(x => x >= 0).OrderByDescending(x => x).ToList();
            if (idx.Count == 0) return;
            foreach (int i in idx) mpv.Command("playlist-remove", i.ToString(CultureInfo.InvariantCulture));
            pendingSelect = Math.Min(idx.Last(), list.Items.Count - 1 - idx.Count);
        }

        void ClearList()
        {
            if (mpv == null || playlistCount == 0) return;
            currentList = null;
            mpv.Command("playlist-clear");
            if (idle && mpv.GetDouble("playlist-count", 0) > 0) mpv.Command("playlist-remove", "0");
            lastPlayed = 0;
            RefreshList();
        }

        void ToggleLoop()
        {
            set.LoopList = !set.LoopList;
            if (mpv != null) mpv.Set("loop-playlist", set.LoopList ? "inf" : "no");
            UpdateListButtons();
            Osd(set.LoopList ? L.T("Seznam se bude opakovat dokola", "Playlist will repeat") : L.T("Opakování seznamu vypnuto", "Playlist repeat off"));
        }

        void ToggleAutoFolder()
        {
            set.AutoFolder = !set.AutoFolder;
            if (mpv != null) mpv.Set("autocreate-playlist", set.AutoFolder ? "filter" : "no");
        }

        void ShowInFolder(int i)
        {
            string f = mpv == null ? null : mpv.Get("playlist/" + i + "/filename");
            if (f != null && File.Exists(f)) System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + f + "\"");
        }

        // ---------- Ukládání a otevírání ----------

        void SaveListAs()
        {
            if (mpv == null || playlistCount == 0) return;
            string first = mpv.Get("playlist/0/filename") ?? "";
            string suggested = L.T("Seznam", "Playlist");
            try { if (File.Exists(first)) suggested = Path.GetFileName(Path.GetDirectoryName(first)); } catch { }
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = L.T("Uložit seznam přehrávání", "Save playlist"),
                Filter = L.T("Seznam přehrávání (*.m3u8)|*.m3u8", "Playlist (*.m3u8)|*.m3u8"),
                FileName = string.IsNullOrEmpty(suggested) ? L.T("Seznam", "Playlist") : suggested,
                DefaultExt = ".m3u8", AddExtension = true
            };
            if (currentList != null) { dlg.InitialDirectory = Path.GetDirectoryName(currentList); dlg.FileName = Path.GetFileName(currentList); }
            if (dlg.ShowDialog(Win) != true) return;
            try
            {
                WriteList(dlg.FileName);
                currentList = dlg.FileName;
                RefreshList();
                Osd(L.T("Seznam uložen", "Playlist saved"));
            }
            catch (Exception ex)
            {
                MessageBox.Show(Win, L.T("Seznam se nepodařilo uložit: ", "Could not save the playlist: ") + ex.Message, "Kami Player", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        void WriteList(string path)
        {
            int n = (int)mpv.GetDouble("playlist-count", 0);
            long pos = idle || playlistPos < 0 ? lastPlayed : playlistPos;
            var sb = new StringBuilder("#EXTM3U\r\n");
            sb.Append(PosMark).Append(pos.ToString(CultureInfo.InvariantCulture)).Append("\r\n");
            for (int i = 0; i < n; i++)
            {
                string f = mpv.Get("playlist/" + i + "/filename");
                if (string.IsNullOrEmpty(f)) continue;
                sb.Append("#EXTINF:-1,").Append(DisplayName(f, mpv.Get("playlist/" + i + "/title"))).Append("\r\n");
                sb.Append(f).Append("\r\n");
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>Průběžně ukládá otevřený seznam, aby si pamatoval, u kterého dílu jste skončili.</summary>
        void SaveCurrentList()
        {
            if (currentList == null || mpv == null || playlistCount == 0) return;
            try { WriteList(currentList); } catch { }
        }

        void OpenListDialog()
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Title = L.T("Otevřít seznam přehrávání", "Open playlist"),
                Filter = L.T("Seznamy přehrávání|*.m3u8;*.m3u;*.pls|Všechny soubory|*.*", "Playlists|*.m3u8;*.m3u;*.pls|All files|*.*")
            };
            if (dlg.ShowDialog(Win) == true) OpenList(dlg.FileName);
        }

        void OpenList(string path)
        {
            if (mpv == null) return;
            Tuple<List<string>, int> parsed;
            try { parsed = ParseList(path); }
            catch (Exception ex)
            {
                MessageBox.Show(Win, L.T("Seznam se nepodařilo otevřít: ", "Could not open the playlist: ") + ex.Message, "Kami Player", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (parsed.Item1.Count == 0) { MessageBox.Show(Win, L.T("Seznam je prázdný.", "The playlist is empty."), "Kami Player"); return; }

            if (!idle) SavePosition();
            currentList = null;
            mpv.Command("stop");
            foreach (string f in parsed.Item1) mpv.Command("loadfile", f, "append");
            int pos = parsed.Item2 >= 0 && parsed.Item2 < parsed.Item1.Count ? parsed.Item2 : 0;
            lastPlayed = pos;
            currentList = path.EndsWith(".pls", StringComparison.OrdinalIgnoreCase) ? null : path;
            mpv.Command("playlist-play-index", pos.ToString(CultureInfo.InvariantCulture));
            if (!set.ListVisible) ToggleList();
            if (pos > 0) Osd(L.T("Pokračuji dílem ", "Continuing with episode ") + (pos + 1), 2500);
        }

        /// <summary>Načte .m3u, .m3u8 nebo .pls: seznam souborů a uložený díl (−1, když není).</summary>
        static Tuple<List<string>, int> ParseList(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text;
            try { text = new UTF8Encoding(false, true).GetString(bytes); }
            catch (DecoderFallbackException) { text = Encoding.Default.GetString(bytes); }
            text = text.TrimStart('\uFEFF');
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            var files = new List<string>();
            int pos = -1;
            bool pls = path.EndsWith(".pls", StringComparison.OrdinalIgnoreCase);
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string entry = null;
                if (pls)
                {
                    if (line.StartsWith("File", StringComparison.OrdinalIgnoreCase) && line.Contains("="))
                        entry = line.Substring(line.IndexOf('=') + 1).Trim();
                }
                else if (line.StartsWith(PosMark))
                {
                    int.TryParse(line.Substring(PosMark.Length), out pos);
                    continue;
                }
                else if (!line.StartsWith("#")) entry = line;
                if (entry == null) continue;
                if (entry.StartsWith("file:///", StringComparison.OrdinalIgnoreCase))
                    entry = Uri.UnescapeDataString(entry.Substring(8)).Replace('/', '\\');
                if (!entry.Contains("://") && !Path.IsPathRooted(entry))
                    entry = Path.GetFullPath(Path.Combine(dir, entry));
                files.Add(entry);
            }
            return Tuple.Create(files, pos);
        }

        // ---------- Klávesy v seznamu ----------

        /// <summary>Klávesy, které patří seznamu, když je v něm kurzor.</summary>
        bool ListKey(KeyEventArgs e)
        {
            if (list == null || !list.IsKeyboardFocusWithin) return false;
            ModifierKeys m = Keyboard.Modifiers;
            switch (e.Key)
            {
                case Key.Enter:
                    if (list.SelectedIndex >= 0) PlayIndex(list.SelectedIndex);
                    e.Handled = true;
                    return true;
                case Key.Delete:
                    RemoveSelected();
                    e.Handled = true;
                    return true;
                case Key.Up:
                case Key.Down:
                    if (m == ModifierKeys.Control) { MoveSelected(e.Key == Key.Up ? -1 : 1); e.Handled = true; }
                    return true;
                case Key.Home:
                case Key.End:
                case Key.PageUp:
                case Key.PageDown:
                    return true;
                case Key.A:
                    if (m == ModifierKeys.Control) { list.SelectAll(); e.Handled = true; return true; }
                    return false;
            }
            return false;
        }
    }

    /// <summary>Řazení jako v Průzkumníku: „Díl 2“ před „Díl 10“.</summary>
    class Natural : IComparer<string>
    {
        public static readonly Natural Instance = new Natural();
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int StrCmpLogicalW(string a, string b);
        public int Compare(string a, string b) { return StrCmpLogicalW(a ?? "", b ?? ""); }
    }

    /// <summary>Moderní dialog Windows pro výběr složky.</summary>
    static class FolderPicker
    {
        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")] class FileOpenDialogCom { }

        [ComImport, Guid("42f85136-db7e-439c-85f1-e4075d135fc8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IFileOpenDialog
        {
            [PreserveSig] int Show(IntPtr parent);
            void SetFileTypes(uint c, IntPtr specs);
            void SetFileTypeIndex(uint i);
            void GetFileTypeIndex(out uint i);
            void Advise(IntPtr sink, out uint cookie);
            void Unadvise(uint cookie);
            void SetOptions(uint fos);
            void GetOptions(out uint fos);
            void SetDefaultFolder(IShellItem si);
            void SetFolder(IShellItem si);
            void GetFolder(out IShellItem si);
            void GetCurrentSelection(out IShellItem si);
            void SetFileName([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetFileName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
            void SetOkButtonLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void SetFileNameLabel([MarshalAs(UnmanagedType.LPWStr)] string text);
            void GetResult(out IShellItem si);
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
            void GetParent(out IShellItem si);
            void GetDisplayName(uint sigdn, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        }

        public static string Pick(Window owner, string title)
        {
            var dlg = (IFileOpenDialog)new FileOpenDialogCom();
            try
            {
                uint opts;
                dlg.GetOptions(out opts);
                dlg.SetOptions(opts | 0x20 | 0x40); // FOS_PICKFOLDERS | FOS_FORCEFILESYSTEM
                dlg.SetTitle(title);
                if (dlg.Show(new System.Windows.Interop.WindowInteropHelper(owner).Handle) != 0) return null;
                IShellItem item;
                dlg.GetResult(out item);
                string path;
                item.GetDisplayName(0x80058000, out path); // SIGDN_FILESYSPATH
                return path;
            }
            finally { Marshal.ReleaseComObject(dlg); }
        }
    }
}
