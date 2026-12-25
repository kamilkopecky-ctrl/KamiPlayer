# Kami Player

[Čeština](#čeština) · [English](#english)

**[⬇ Stáhnout / Download](https://github.com/kamilkopecky-ctrl/KamiPlayer/releases/latest)**

[![Buy Me a Coffee](https://img.shields.io/badge/Buy%20Me%20a%20Coffee-podpořit%20%2F%20support-FFDD00?logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/kopeckyk)

![Kami Player](docs/img/okno.png)

---

## Čeština

**Přehrávač filmů a seriálů pro Windows s důrazem na titulky.** Přehraje skoro jakýkoli formát videa, správně zobrazí české titulky, pamatuje si, kde jste skončili, a seriály pustí díl po dílu.

### Co umí

#### 🎬 Přehraje skoro všechno

- Formáty MKV, MP4, AVI, MOV, WMV, WebM, FLV, MPG, TS, M2TS, VOB, 3GP, DivX, Xvid a další.
- Zvuk MP3, FLAC, OGG, Opus, M4A, WAV.
- Hardwarové dekódování přes grafickou kartu, takže i 4K video běží plynule a šetří procesor.
- Žádné kodeky se nemusí instalovat, všechno je v programu.

#### 💬 Titulky

![Titulky s českou diakritikou](docs/img/titulky.png)

- **Načtou se samy.** Stačí, když mají podobný název jako film (`Film.mkv` a `Film.srt`, `Film.cz.srt`).
- **České háčky a čárky jsou správně** i u starých titulků v kódování Windows-1250. Kódování jde přepnout ručně.
- Formáty SRT, SUB, ASS/SSA, VTT, SMI, IDX, SUP a titulky vložené přímo ve filmu (MKV).
- **Posun titulků** klávesami Z a X po 0,1 s, když nesedí s řečí.
- **Vzhled:** velikost, výška na obrazovce, bílá nebo žlutá barva.
- Přednost mají české a slovenské titulky, potom anglické.
- Titulky jde načíst i přetažením souboru do okna.

#### 🔊 Zvuk

- Přepínání zvukových stop (dabing nebo původní znění) s názvy jazyků.
- Hlasitost až 130 %, ztlumení, ovládání kolečkem myši.

#### 📺 Seriály a seznam přehrávání

- **Další díly se přidají samy.** Otevřete první díl a přehrávač ostatní ze složky zařadí za něj.
- **Seznam přehrávání** v panelu vedle obrazu (klávesa E):
  - přidání souborů nebo celé složky (třeba celé série) tlačítkem nebo přetažením,
  - řazení jako v Průzkumníku, takže Díl 2 je před Dílem 10,
  - změna pořadí tažením myší, odebírání, zamíchání, opakování dokola.
- **Uložené seznamy (.m3u8) si pamatují rozkoukaný díl.** Příště seznam otevřete a pokračujete tam, kde jste přestali.
- Otevře i seznamy .m3u a .pls z jiných přehrávačů.

#### ⏯️ Pohodlné sledování

- **Pokračuje tam, kde jste skončili.** Pamatuje si místo ve filmu i zvolené titulky, zvuk a posun titulků.
- **Celá obrazovka:** lišta a kurzor se schovají, při pohybu myši se ukážou a titulky se posunou nad lištu.
- **Vždy navrchu**, když se díváte při jiné práci.
- Krokování po jednotlivých snímcích.
- Multimediální klávesy na klávesnici (přehrát, další, předchozí).
- Při přehrávání se nespustí spořič obrazovky.

#### 🖱️ Ovládání

- Dvojklik na obraz přepne celou obrazovku, kolečko mění hlasitost, pravé tlačítko otevře nabídku.
- Vše jde ovládat i klávesami. Přehled zobrazí **F1**.
- Filmy jde otevírat přetažením do okna nebo na ikonu na ploše.
- Přehrávač se dá přidat do nabídky **Otevřít v programu** a nastavit jako výchozí pro filmy.
- **Česky i anglicky:** jazyk se vybere podle Windows a jde přepnout v nabídce **Jazyk / Language**.

### Nejpoužívanější klávesy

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

### Stažení a spuštění

**[⬇ Stáhnout nejnovější verzi](https://github.com/kamilkopecky-ctrl/KamiPlayer/releases/latest)**: ZIP rozbalte a spusťte `KamiPlayer.exe`. Nic se neinstaluje.

Stačí i samotný [`KamiPlayer.exe`](KamiPlayer.exe) z repozitáře. Jádro přehrávače (asi 30 MB) si stáhne při prvním spuštění.

Kdo chce program sestavit sám ze zdrojového kódu, spustí `sestavit.bat` (a pro jádro `stahnout-jadro.bat`).

Požadavky: Windows 10 nebo 11, 64bitové. Program běží na .NET Frameworku 4.8, který je ve Windows už obsažený.

### Dokumentace

- **[Návod k použití](docs/NAVOD.md):** podrobně všechny funkce, klávesy a řešení potíží.
- **[Technický popis](docs/VYVOJ.md):** pro úpravy programu (jak je postavený, sestavení, ladění).

### ☕ Podpořte vývoj

Kami Player je zdarma. Jestli se vám líbí a chcete podpořit jeho další vývoj, můžete mi koupit kávu na **[buymeacoffee.com/kopeckyk](https://buymeacoffee.com/kopeckyk)**. Odkaz najdete i přímo v programu, na úvodní obrazovce a v nabídce. Děkuji!

### Licence

Kami Player je svobodný software pod licencí **[GNU GPL v3](LICENSE)**. Můžete ho zdarma používat, šířit i upravovat. Upravené verze ale musí zůstat otevřené pod stejnou licencí. Jádro přehrávače [mpv / libmpv](https://mpv.io) je samostatný projekt s vlastní licencí.

---

## English

**A movie and TV series player for Windows, built around subtitles.** It plays almost any video format, displays subtitles correctly (including Central European characters), remembers where you stopped, and plays series episode after episode.

> The user interface is available in **English and Czech**. It follows the Windows language and can be switched in the menu (**Jazyk / Language**).

### Features

#### 🎬 Plays almost everything

- MKV, MP4, AVI, MOV, WMV, WebM, FLV, MPG, TS, M2TS, VOB, 3GP, DivX, Xvid and more.
- Audio files: MP3, FLAC, OGG, Opus, M4A, WAV.
- Hardware decoding on the graphics card, so even 4K video plays smoothly and leaves the CPU free.
- No codecs to install, everything is built in.

#### 💬 Subtitles

- **Loaded automatically** when the file name matches the movie (`Movie.mkv` and `Movie.srt`, `Movie.en.srt`).
- **Correct accented characters** even in old subtitles saved in Windows-1250. The encoding can also be switched manually.
- SRT, SUB, ASS/SSA, VTT, SMI, IDX, SUP, and subtitles embedded in the video (MKV).
- **Subtitle timing** can be adjusted in 0.1 s steps with Z and X when subtitles do not match the speech.
- **Appearance:** size, vertical position, white or yellow colour.
- Czech and Slovak subtitles are preferred, then English.
- Subtitles can also be loaded by dragging the file into the window.

#### 🔊 Audio

- Switching between audio tracks (dubbing or original) with language names.
- Volume up to 130 %, mute, mouse wheel control.

#### 📺 Series and playlists

- **Next episodes are added automatically.** Open the first episode and the player queues the rest of the folder after it.
- **Playlist** in a side panel next to the video (key E):
  - add files or a whole folder (e.g. a full season) with a button or by drag and drop,
  - natural sorting like in File Explorer, so Episode 2 comes before Episode 10,
  - reorder by dragging, remove, shuffle, repeat.
- **Saved playlists (.m3u8) remember the episode you were watching.** Open the playlist next time and continue where you left off.
- Also opens .m3u and .pls playlists from other players.

#### ⏯️ Comfortable viewing

- **Resumes where you stopped.** It remembers the position in the movie together with the selected subtitles, audio track and subtitle delay.
- **Full screen:** the control bar and mouse cursor hide automatically and reappear when you move the mouse. Subtitles move above the bar while it is visible.
- **Always on top** for watching while you work.
- Frame-by-frame stepping.
- Multimedia keys on the keyboard (play, next, previous).
- The screen saver does not start during playback.

#### 🖱️ Controls

- Double-click the video for full screen, use the mouse wheel for volume, right-click for the menu.
- Everything can be controlled from the keyboard. Press **F1** for the list of shortcuts.
- Open movies by dragging them into the window or onto the desktop icon.
- The player can add itself to the **Open with** menu in Windows and be set as the default video player.
- **English and Czech** user interface, switchable in the menu.

### Main keyboard shortcuts

| Key | Action |
|---|---|
| Space | play / pause |
| ← → | seek 5 s (Shift 1 s, Ctrl 1 min) |
| ↑ ↓ | volume |
| Enter, F | full screen (Esc to exit) |
| N / P | next / previous episode |
| Z / X | subtitles earlier / later |
| S / A | next subtitle track / next audio track |
| V | hide subtitles |
| E | playlist |
| F1 | all shortcuts |

### Download and run

**[⬇ Download the latest version](https://github.com/kamilkopecky-ctrl/KamiPlayer/releases/latest)**: unzip it and run `KamiPlayer.exe`. No installation needed.

The standalone [`KamiPlayer.exe`](KamiPlayer.exe) from the repository works too. It downloads the player engine (about 30 MB) on first start.

To build it yourself from source, run `sestavit.bat` (and `stahnout-jadro.bat` for the engine).

Requirements: 64-bit Windows 10 or 11. The program runs on .NET Framework 4.8, which is part of Windows.

### Documentation

The detailed documentation is in Czech:

- **[User guide](docs/NAVOD.md):** all features, shortcuts and troubleshooting.
- **[Technical description](docs/VYVOJ.md):** for developers (architecture, building, debugging).

### ☕ Support

Kami Player is free. If you like it and want to support further development, you can buy me a coffee at **[buymeacoffee.com/kopeckyk](https://buymeacoffee.com/kopeckyk)**. The link is also in the program, on the start screen and in the menu. Thank you!

### License

Kami Player is free software licensed under the **[GNU GPL v3](LICENSE)**. You may use, share and modify it free of charge. Modified versions must stay open under the same license. The player engine [mpv / libmpv](https://mpv.io) is a separate project with its own license.
