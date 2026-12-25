# Kami Player

**Přehrávač filmů a seriálů pro Windows s důrazem na titulky.** Přehraje skoro jakýkoli formát videa, správně zobrazí české titulky, pamatuje si, kde jste skončili, a seriály pustí díl po dílu.

![Kami Player se seznamem přehrávání](docs/img/okno.png)

## Co umí

### 🎬 Přehraje skoro všechno

- Formáty MKV, MP4, AVI, MOV, WMV, WebM, FLV, MPG, TS, M2TS, VOB, 3GP, DivX, Xvid a další.
- Zvuk MP3, FLAC, OGG, Opus, M4A, WAV.
- Hardwarové dekódování přes grafickou kartu, takže i 4K video běží plynule a šetří procesor.
- Žádné kodeky se nemusí instalovat, všechno je v programu.

### 💬 Titulky

![Titulky s českou diakritikou](docs/img/titulky.png)

- **Načtou se samy.** Stačí, když mají podobný název jako film (`Film.mkv` a `Film.srt`, `Film.cz.srt`).
- **České háčky a čárky jsou správně** i u starých titulků v kódování Windows-1250. Kódování jde přepnout ručně.
- Formáty SRT, SUB, ASS/SSA, VTT, SMI, IDX, SUP a titulky vložené přímo ve filmu (MKV).
- **Posun titulků** klávesami Z a X po 0,1 s, když nesedí s řečí.
- **Vzhled:** velikost, výška na obrazovce, bílá nebo žlutá barva.
- Přednost mají české a slovenské titulky, potom anglické.
- Titulky jde načíst i přetažením souboru do okna.

### 🔊 Zvuk

- Přepínání zvukových stop (dabing nebo původní znění) s názvy jazyků.
- Hlasitost až 130 %, ztlumení, ovládání kolečkem myši.

### 📺 Seriály a seznam přehrávání

- **Další díly se přidají samy.** Otevřete první díl a přehrávač ostatní ze složky zařadí za něj.
- **Seznam přehrávání** v panelu vedle obrazu (klávesa E):
  - přidání souborů nebo celé složky (třeba celé série) tlačítkem nebo přetažením,
  - řazení jako v Průzkumníku, takže Díl 2 je před Dílem 10,
  - změna pořadí tažením myší, odebírání, zamíchání, opakování dokola.
- **Uložené seznamy (.m3u8) si pamatují rozkoukaný díl.** Příště seznam otevřete a pokračujete tam, kde jste přestali.
- Otevře i seznamy .m3u a .pls z jiných přehrávačů.

### ⏯️ Pohodlné sledování

- **Pokračuje tam, kde jste skončili.** Pamatuje si místo ve filmu i zvolené titulky, zvuk a posun titulků.
- **Celá obrazovka:** lišta a kurzor se schovají, při pohybu myši se ukážou a titulky se posunou nad lištu.
- **Vždy navrchu**, když se díváte při jiné práci.
- Krokování po jednotlivých snímcích.
- Multimediální klávesy na klávesnici (přehrát, další, předchozí).
- Při přehrávání se nespustí spořič obrazovky.

### 🖱️ Ovládání

- Dvojklik na obraz přepne celou obrazovku, kolečko mění hlasitost, pravé tlačítko otevře nabídku.
- Vše jde ovládat i klávesami. Přehled zobrazí **F1**.
- Filmy jde otevírat přetažením do okna nebo na ikonu na ploše.
- Přehrávač se dá přidat do nabídky **Otevřít v programu** a nastavit jako výchozí pro filmy.

## Nejpoužívanější klávesy

| Klávesa | Akce |
|---|---|
| Mezerník | přehrát / pozastavit |
| ← → | posun o 5 s (Shift 1 s, Ctrl 1 min) |
| ↑ ↓ | hlasitost |
| Enter, F | celá obrazovka (Esc zpět) |
| N / P | další / předchozí díl |
| Z / X | titulky dříve / později |
| S / A | další titulky / další zvuková stopa |
| V | skrýt titulky |
| E | seznam přehrávání |
| F1 | všechny zkratky |

## Jak začít

1. Spusťte `stahnout-jadro.bat`, stáhne jádro přehrávače `libmpv-2.dll` (jednou, asi 30 MB ke stažení).
2. Spusťte `sestavit.bat`, vytvoří program `KamiPlayer.exe`. Nic dalšího se instalovat nemusí.
3. Spusťte `KamiPlayer.exe` a přetáhněte do něj film.

## Dokumentace

- **[Návod k použití](docs/NAVOD.md):** podrobně všechny funkce, klávesy a řešení potíží.
- **[Technický popis](docs/VYVOJ.md):** pro úpravy programu (jak je postavený, sestavení, ladění).

## Požadavky

Windows 10 nebo 11, 64bitové. Program běží na .NET Frameworku 4.8, který je ve Windows už obsažený.
