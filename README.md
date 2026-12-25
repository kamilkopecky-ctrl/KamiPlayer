# Kami Player

Přehrávač filmů s titulky pro Windows, podobný BS Playeru. Okno a ovládání jsou ve WPF (C#). Přehrávání obstarává jádro **libmpv**, které umí prakticky všechny formáty: MKV, MP4, AVI, MOV, WebM, TS a další, včetně hardwarového dekódování.

**Dokumentace:** [návod k použití](docs/NAVOD.md) · [technický popis pro vývoj](docs/VYVOJ.md)

## Spuštění

1. `stahnout-jadro.bat` stáhne `libmpv-2.dll` (asi 120 MB, do repozitáře se nevejde).
2. `sestavit.bat` sestaví `KamiPlayer.exe` překladačem C#, který je součástí Windows. Nic dalšího se instalovat nemusí.
3. Spusťte `KamiPlayer.exe`. Film můžete do okna přetáhnout, otevřít tlačítkem nebo předat na příkazové řádce.

Volba v nabídce **Přidat do nabídky „Otevřít v programu“** zapíše Kami Player k typům video souborů (jen pro přihlášeného uživatele). Výchozím přehrávačem ho pak uděláte v Nastavení Windows.

## Co umí

- Titulky SRT, SUB, ASS/SSA, VTT, SUP a vložené titulky z MKV. Titulky, které se jmenují podobně jako film, se načtou samy.
- České titulky v kódování Windows-1250 se zobrazí správně, kódování jde přepnout v nabídce.
- Posun titulků (Z/X po 0,1 s), velikost, výška, barva (bílé a žluté).
- Výběr zvukové stopy a stopy titulků s názvy jazyků.
- Další filmy ze stejné složky se přidají do seznamu (N/P).
- **Seznam přehrávání** (klávesa E): přidávání souborů a celých složek, přetažení do panelu, změna pořadí tažením nebo Ctrl+↑ ↓, odebrání (Delete), zamíchání, opakování dokola. Seznam jde uložit jako .m3u8 a otevřít. Uložený seznam si pamatuje, u kterého dílu jste skončili, a příště pokračuje od něj (hodí se pro seriály).
- Pamatuje si místo, kde jste film zavřeli, a příště od něj pokračuje.
- Celá obrazovka s lištou, která se ukáže při pohybu myši. Titulky se přitom posunou nad ni.
- Vždy navrchu a ovládání kolečkem myši (hlasitost).

## Klávesy

| Klávesa | Akce |
|---|---|
| Mezerník | přehrát / pozastavit |
| ← → | posun o 5 s (Shift 1 s, Ctrl 1 min) |
| ↑ ↓, kolečko | hlasitost |
| M | ztlumit |
| Enter, F, dvojklik | celá obrazovka (Esc zpět) |
| N / P, PgDn / PgUp | další / předchozí soubor |
| Z / X / C | titulky dříve / později / vynulovat posun |
| V / S / A | skrýt titulky / další titulky / další zvuk |
| Ctrl+↑ ↓ | velikost titulků |
| Shift+↑ ↓ | výška titulků |
| L / O | načíst titulky / otevřít soubor |
| T | vždy navrchu |
| E | seznam přehrávání (Enter přehraje, Delete odebere) |
| , . | snímek zpět / vpřed |
| F1 | nápověda |
| pravé tlačítko | nabídka |

## Uložená data

Nastavení a pozice ve filmech jsou v `%APPDATA%\KamiPlayer`. Když nastavíte proměnnou `KAMIPLAYER_LADENI=1`, program zapisuje do `ladeni.log`, které klávesy dostal.

## Soubory

- `src/Mpv.cs`: volání libmpv a vlákno s událostmi jádra
- `src/Native.cs`: nativní okno pro video a myš nad ním
- `src/PlayerWindow.cs`: ovládání, klávesy, nabídky, celá obrazovka
- `src/Playlist.cs`: seznam přehrávání, ukládání .m3u8, výběr složky
- `src/Program.cs`: spuštění, nastavení, zápis typů souborů
- `src/window.xaml`: vzhled okna
