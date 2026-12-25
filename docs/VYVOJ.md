# Kami Player – technický popis

Tento dokument je pro toho, kdo bude program upravovat. Návod k použití je v [NAVOD.md](NAVOD.md).

## Přehled

| Část | Technologie |
|---|---|
| okno a ovládání | WPF (.NET Framework 4.8), vzhled v loose XAML bez code-behind |
| přehrávání | libmpv (jádro přehrávače mpv) volané přes P/Invoke |
| jazyk | C# 5, protože překladač `csc.exe` ve Windows novější verzi neumí |
| sestavení | `sestavit.bat`, bez Visual Studia, .NET SDK i NuGetu |

Vyšší verze C# nejsou k dispozici, takže v kódu nesmí být interpolace řetězců (`$"..."`), operátor `?.`, `nameof`, výrazová těla členů ani inicializátory automatických vlastností.

## Sestavení

```
stahnout-jadro.bat   (jednou: stáhne libmpv-2.dll z buildů shinchiro/mpv-winbuild-cmake)
sestavit.bat         (přeloží src\*.cs do KamiPlayer.exe)
```

`window.xaml` se do exe vkládá jako prostředek (`/resource:`) a načítá se `XamlReader.Load`. Ovládací prvky se hledají přes `FindName` a události se připojují v kódu.

`libmpv-2.dll` ani `KamiPlayer.exe` se do gitu neukládají (`.gitignore`). Knihovna má přes 100 MB, což je limit GitHubu.

## Soubory

| Soubor | Obsah |
|---|---|
| `src/Program.cs` | `Main`, kontrola jádra, třída `Settings` (ini v `%APPDATA%\KamiPlayer\nastaveni.ini`), `FileTypes` (zápis do „Otevřít v programu“ v HKCU) |
| `src/Mpv.cs` | `MpvNative` (P/Invoke), `MpvPlayer` (příkazy, vlastnosti, vlákno událostí), `Track` |
| `src/Native.cs` | Win32 volání, `VideoHost`: nativní okno uvnitř WPF, do kterého kreslí mpv, a zpracování myši nad videem |
| `src/PlayerWindow.cs` | hlavní okno: start jádra a jeho volby, stav přehrávání, klávesy, akce, nabídky, celá obrazovka |
| `src/Playlist.cs` | seznam přehrávání (partial třída `PlayerWindow`), čtení a zápis `.m3u8`, `Natural` (řazení), `FolderPicker` |
| `src/Language.cs` | přepínání jazyka (čeština / angličtina): texty prvků z XAML, anglické názvy jazyků stop, nabídka Jazyk / Language |
| `src/Engine.cs` | najde jádro libmpv-2.dll (složka programu nebo %LOCALAPPDATA%\KamiPlayer), a když chybí, po potvrzení ho stáhne s ukazatelem průběhu a vybalí přes `tar.exe` |
| `.github/workflows/vydani.yml` | GitHub Actions: po každém pushi do `main` sestaví exe, přibalí jádro a vytvoří vydání (Release) |
| `src/window.xaml` | vzhled: styly tlačítek a posuvníků, úvodní plocha, panel seznamu, lišta |
| `src/app.manifest` | DPI awareness, verze Windows |
| `src/ikona.ico` | ikona (vygenerovaná skriptem, 16–256 px) |
| `src/stahnout-jadro.ps1` | stažení libmpv přes GitHub API, rozbalení přes `tar.exe` z Windows |

## Jak to funguje

### Video v okně

`VideoHost` (potomek `HwndHost`) vytvoří černé nativní okno vlastní třídy `KamiPlayerVideo`. Jeho handle se předá mpv volbou `wid` ještě před `mpv_initialize`. Jádro se proto spouští až v `ContentRendered`, kdy okno existuje.

Kvůli tzv. airspace problému nejdou WPF prvky kreslit přes nativní okno s videem. Proto:

- lišta a panel seznamu jsou v samostatných řádcích a sloupcích mřížky vedle videa,
- na celé obrazovce se lišta přesune do samostatného průhledného okna (`overlay`, vlastněného hlavním oknem), které leží nad videem,
- úvodní plocha je pod videem a ukáže se tím, že se `VideoHost` při nečinnosti skryje (`idle-active`).

### Vstup

- **Myš:** okno mpv při vložení přes `wid` vstup z myši nepřijímá. Zprávy proto dostává `VideoHost.WndProc`, který vyvolává události `DoubleClicked`, `RightClicked`, `MiddleClicked`, `Wheel` a `MouseMoved`. Třída okna má `CS_DBLCLKS`, aby chodily dvojkliky. Skrytí kurzoru na celé obrazovce řeší `WM_SETCURSOR` a příznak `HideCursor`.
- **Klávesy:** zachytává je `PreviewKeyDown` hlavního okna i okna s lištou. `KeyName` je převede na názvy ve stylu mpv (`SPACE`, `Ctrl+LEFT`, `z` …) a `Handle(name)` je jediné místo, kde se klávesy obsluhují. Program navíc zapisuje `input.conf`, kde klávesy posílají `script-message kamiplayer KLÁVESA`. To je pojistka pro případ, že by vstup dostalo okno mpv.
- `ListKey` dává přednost klávesám pro seznam, když je v něm kurzor (Enter, Delete, šipky).
- Tlačítka a posuvníky mají `Focusable=False`, aby mezerník nemačkal tlačítko.

### Komunikace s jádrem

- `MpvPlayer.Command(...)` volá `mpv_command` s poli řetězců v UTF-8 a `Set` a `Get` pracují s vlastnostmi jako s řetězci.
- Vlákno `mpv-udalosti` čeká v `mpv_wait_event` a události posílá do UI vlákna přes `Dispatcher.BeginInvoke`. Sledované vlastnosti: `time-pos`, `duration`, `pause`, `volume`, `mute`, `idle-active`, `media-title`, `playlist-pos`, `playlist-count`, `playlist`.
- Ukončení: `Shutdown()` nastaví příznak `closed`, pošle `quit`, vlákno dostane `SHUTDOWN`, zavolá `mpv_terminate_destroy` a UI na něj počká (`Join`). Po `closed` už veřejné metody jádro nevolají.

### Důležité volby mpv

Nastavují se v `PlayerWindow.Start()`:

| Volba | Proč |
|---|---|
| `config=no`, `input-default-bindings=no`, `osc=no` | přehrávač se nemá řídit konfigurací mpv uživatele |
| `idle=yes`, `force-window=yes`, `keep-open=yes` | okno žije i bez filmu, poslední soubor se na konci nezavře |
| `sub-auto=fuzzy` | automatické načtení titulků s podobným názvem |
| `sub-codepage=cp1250` | titulky, které nejsou v UTF-8, se čtou jako Windows-1250 (UTF-8 má vždy přednost) |
| `slang=cs,cze,…` | výchozí jazyk titulků |
| `save-position-on-quit`, `watch-later-dir`, `watch-later-options` | pamatování místa ve filmu (`%APPDATA%\KamiPlayer\pozice`) |
| `autocreate-playlist=filter`, `directory-filter-types=video,audio` | přidání ostatních souborů ze složky |
| `loop-playlist` | opakování seznamu |

Pozice se ukládá v `SavePosition()` před každou změnou souboru a při zavření. U skončeného filmu, nebo filmu sledovaného méně než 15 s, se uložený záznam maže.

### Seznam přehrávání

Zdrojem pravdy je seznam v mpv (`playlist/N/filename`, `playlist/N/current`). `RefreshList()` podle něj při každé změně vlastnosti `playlist` nebo `playlist-pos` přestaví panel. Položky `ListBoxItem` se přitom znovu používají, takže se neztratí výběr ani posun.

Úpravy se dělají příkazy mpv: `loadfile … append`, `playlist-move`, `playlist-remove`, `playlist-clear`, `playlist-shuffle` a `playlist-play-index`. Pozor na `playlist-move a b`: položka se přesune **před** položku `b`. Posun o jedno dolů je proto `playlist-move i i+2`.

`Stop` volá `stop keep-playlist`, aby seznam zůstal.

**Soubor seznamu** je `.m3u8` v UTF-8 bez BOM:

```
#EXTM3U
#KAMIPLAYER-DIL:3
#EXTINF:-1,Název dílu
C:\cesta\k\souboru.mkv
```

`#KAMIPLAYER-DIL` je index (od 0) naposledy přehrávaného dílu. Když je seznam otevřený ze souboru (`currentList`), `SaveCurrentList()` ho přepisuje při každé změně dílu nebo seznamu a při zavření. `OpenList` vlastním parserem (m3u, m3u8, pls a relativní cesty) seznam načte, přidá soubory přes `append` a spustí uložený díl.

### Jazyk rozhraní

Každý text, který vidí uživatel, se v kódu píše jako `L.T("česky", "English")`. `L.En` určuje jazyk. Nastavení `jazyk` může být `auto` (podle jazyka Windows: čeština a slovenština → česky, jinak anglicky), `cs` nebo `en`. Texty a tipy z `window.xaml` přepisuje `ApplyLanguage()` (tabulky v `Language.cs`). Nabídky se staví vždy znovu, takže se přepnou samy. Nový text proto vždy pište jako `L.T(...)` a nový prvek v XAML přidejte do tabulky v `Language.cs`.

### Nastavení

`Settings` je jednoduchý ini soubor `klíč=hodnota` v UTF-8. Obsahuje hlasitost, vzhled a kódování titulků, vždy navrchu, viditelnost seznamu, opakování, přidávání ze složky a velikost okna.

## Vydávání

Po každém pushi do `main` spustí GitHub Actions (`.github/workflows/vydani.yml`) na stroji s Windows `sestavit.bat`, stáhne jádro (stejné vydání jako `Engine.cs`), zabalí ZIP s `KamiPlayer.exe`, `libmpv-2.dll`, `LICENSE` a `docs/CTI-ME.txt` a vytvoří vydání `vX.Y.N`. X.Y je hlavní a vedlejší číslo z `AssemblyVersion` v `src/Program.cs` a N je pořadové číslo sestavení. Poznámky k vydání se berou ze zprávy commitu. Při větší změně zvyšte verzi v `AssemblyVersion`.

Sestavený `KamiPlayer.exe` je v repozitáři taky, proto ho po každé změně sestavte a commitněte spolu se zdrojovým kódem. Jádro (123 MB) v repozitáři být nemůže kvůli limitu GitHubu 100 MB na soubor.

Když se mění verze jádra, je potřeba změnit adresu na dvou místech: `Engine.cs` (konstanta `Url`) a `vydani.yml` (`JADRO_URL`). Pak upravte i `docs/CTI-ME.txt`.

## Ladění

Když nastavíte proměnnou prostředí `KAMIPLAYER_LADENI=1`, program zapisuje do `%APPDATA%\KamiPlayer\ladeni.log`, které klávesy přijal a odkud přišly, a změny hlasitosti.

Automatické testy GUI pouštějte vždy se ztlumeným zvukem (v `nastaveni.ini` nastavte `hlasitost=0`). Testy, které posílají klávesy, berou oknu přehrávače fokus, a když uživatel mezitím píše, jeho klávesy skončí v přehrávači. Snímky okna jde pořizovat přes `PrintWindow(h, dc, 2)`, i když je okno překryté.

Po testech smažte `%APPDATA%\KamiPlayer`, ať v nastavení nezůstane testovací stav.

## Nápady na další rozvoj

- stahování titulků z OpenSubtitles,
- spuštění jen jedné instance (otevřený soubor se pošle do běžícího okna),
- náhled snímku při najetí na posuvník,
- ekvalizér, zesílení a normalizace hlasitosti (filtry mpv `af`),
- snímek obrazovky do složky Obrázky (příkaz mpv `screenshot`),
- tmavý styl kontextových nabídek a posuvníku v seznamu.
