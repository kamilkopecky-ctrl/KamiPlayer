using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace KamiPlayer
{
    /// <summary>Přepínání jazyka rozhraní (čeština / angličtina) za běhu.</summary>
    partial class PlayerWindow
    {
        /// <summary>Texty a tipy prvků z window.xaml: název prvku, česky, anglicky.</summary>
        static readonly string[,] XamlTexts =
        {
            { "PhHint", "Přetáhněte sem film nebo klikněte a vyberte soubor", "Drop a movie here or click to choose a file" },
            { "PhKeys", "F1 zobrazí klávesové zkratky", "Press F1 for keyboard shortcuts" },
            { "Support", "☕  Líbí se vám Kami Player? Podpořte autora", "☕  Like Kami Player? Support the author" },
            { "ListTitle", "Seznam přehrávání", "Playlist" },
            { "ListEmpty", "Seznam je prázdný.\nPřetáhněte sem filmy nebo celou složku\ns díly, nebo použijte tlačítka dole.",
                           "The playlist is empty.\nDrop movies or a whole folder of episodes\nhere, or use the buttons below." }
        };

        static readonly string[,] XamlTips =
        {
            { "LClose", "Zavřít seznam (E)", "Close playlist (E)" },
            { "LAdd", "Přidat soubory", "Add files" },
            { "LAddFolder", "Přidat složku (třeba celou sérii)", "Add folder (e.g. a whole season)" },
            { "LUp", "Posunout nahoru (Ctrl+↑)", "Move up (Ctrl+↑)" },
            { "LDown", "Posunout dolů (Ctrl+↓)", "Move down (Ctrl+↓)" },
            { "LRemove", "Odebrat ze seznamu (Delete)", "Remove from playlist (Delete)" },
            { "LClear", "Vyprázdnit seznam", "Clear playlist" },
            { "LShuffle", "Zamíchat pořadí", "Shuffle" },
            { "LLoop", "Opakovat seznam dokola", "Repeat playlist" },
            { "LSave", "Uložit seznam do souboru", "Save playlist to a file" },
            { "LOpen", "Otevřít uložený seznam", "Open a saved playlist" },
            { "BOpen", "Otevřít soubor (O)", "Open file (O)" },
            { "BPrev", "Předchozí soubor (P)", "Previous file (P)" },
            { "BPlay", "Přehrát / pozastavit (mezerník)", "Play / pause (Space)" },
            { "BStop", "Zastavit", "Stop" },
            { "BNext", "Další soubor (N)", "Next file (N)" },
            { "BSubs", "Titulky", "Subtitles" },
            { "BAudio", "Zvuková stopa", "Audio track" },
            { "BMute", "Ztlumit (M)", "Mute (M)" },
            { "Vol", "Hlasitost (šipky nahoru a dolů, kolečko myši)", "Volume (up and down arrows, mouse wheel)" },
            { "BList", "Seznam přehrávání (E)", "Playlist (E)" },
            { "BMenu", "Nabídka (pravé tlačítko myši)", "Menu (right mouse button)" },
            { "BFull", "Celá obrazovka (Enter, dvojklik)", "Full screen (Enter, double-click)" },
            { "Support", "buymeacoffee.com/kopeckyk", "buymeacoffee.com/kopeckyk" }
        };

        static readonly Dictionary<string, string> LangsEn = new Dictionary<string, string>
        {
            { "Čeština", "Czech" }, { "Slovenština", "Slovak" }, { "Angličtina", "English" }, { "Němčina", "German" },
            { "Francouzština", "French" }, { "Španělština", "Spanish" }, { "Italština", "Italian" }, { "Polština", "Polish" },
            { "Ruština", "Russian" }, { "Maďarština", "Hungarian" }, { "Ukrajinština", "Ukrainian" }, { "Japonština", "Japanese" },
            { "Korejština", "Korean" }, { "Čínština", "Chinese" }, { "Portugalština", "Portuguese" }, { "Nizozemština", "Dutch" }
        };

        /// <summary>Název jazyka stopy v jazyce rozhraní.</summary>
        static string LangName(string czech)
        {
            string en;
            return L.En && LangsEn.TryGetValue(czech, out en) ? en : czech;
        }

        void ApplyLanguage()
        {
            for (int i = 0; i < XamlTexts.GetLength(0); i++)
            {
                var tb = Win.FindName(XamlTexts[i, 0]) as TextBlock;
                if (tb != null) tb.Text = L.T(XamlTexts[i, 1], XamlTexts[i, 2]);
            }
            for (int i = 0; i < XamlTips.GetLength(0); i++)
            {
                var fe = Win.FindName(XamlTips[i, 0]) as FrameworkElement;
                if (fe != null) fe.ToolTip = L.T(XamlTips[i, 1], XamlTips[i, 2]);
            }
            RefreshList();
        }

        void SetLanguage(string lang)
        {
            set.Language = lang;
            L.Apply(lang);
            ApplyLanguage();
            Osd(L.T("Jazyk: čeština", "Language: English"));
        }

        /// <summary>Přepínač jazyka v nabídce (popisek je dvojjazyčný, aby ho našel každý).</summary>
        void LanguageMenu(ItemsControl m)
        {
            MenuItem lang = Sub(m, "Jazyk / Language");
            Item(lang, "Čeština", null, () => SetLanguage("cs"), true, !L.En);
            Item(lang, "English", null, () => SetLanguage("en"), true, L.En);
        }
    }
}
