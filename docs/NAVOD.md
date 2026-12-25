# Kami Player – návod k použití

Kami Player je přehrávač filmů a seriálů pro Windows. Přehraje skoro jakýkoli formát videa, umí české titulky, pamatuje si, kde jste skončili, a seriály pustí díl po dílu.

## Obsah

1. [Instalace a spuštění](#1-instalace-a-spuštění)
2. [Přehrání filmu](#2-přehrání-filmu)
3. [Ovládání](#3-ovládání)
4. [Titulky](#4-titulky)
5. [Zvukové stopy](#5-zvukové-stopy)
6. [Seznam přehrávání a seriály](#6-seznam-přehrávání-a-seriály)
7. [Celá obrazovka](#7-celá-obrazovka)
8. [Pokračování tam, kde jste skončili](#8-pokračování-tam-kde-jste-skončili)
9. [Otevírání filmů dvojklikem](#9-otevírání-filmů-dvojklikem)
10. [Klávesové zkratky](#10-klávesové-zkratky)
11. [Řešení potíží](#11-řešení-potíží)
12. [Podpora autora](#12-podpora-autora)

---

## 1. Instalace a spuštění

Program nepotřebuje instalaci.

- **Nejjednodušší:** stáhněte ZIP z [nejnovějšího vydání](https://github.com/kamilkopecky-ctrl/KamiPlayer/releases/latest), rozbalte ho a spusťte `KamiPlayer.exe`.
- **Jen exe:** stáhnete-li samotný `KamiPlayer.exe`, při prvním spuštění se zeptá, jestli může stáhnout jádro přehrávače (asi 30 MB). Po potvrzení ho stáhne a uloží vedle sebe (nebo do `%LOCALAPPDATA%\KamiPlayer`, když do složky programu nemůže zapisovat).

Ve složce programu pak jsou dva soubory: `KamiPlayer.exe` (samotný program) a `libmpv-2.dll` (jádro přehrávače, asi 120 MB).

Na plochu si můžete dát zástupce: klikněte pravým tlačítkem na `KamiPlayer.exe` a zvolte **Zobrazit další možnosti → Odeslat → Plocha (vytvořit zástupce)**.

## 2. Přehrání filmu

Film otevřete jedním z těchto způsobů:

- **přetáhněte** soubor myší do okna přehrávače nebo na jeho ikonu na ploše,
- klikněte na **úvodní plochu** okna, nebo na tlačítko se **složkou** vlevo dole, a soubor vyberte,
- stiskněte klávesu **O**.

Když otevřete jeden díl seriálu, přehrávač do seznamu sám přidá i ostatní filmy ze stejné složky. Po skončení dílu tak rovnou pokračuje dalším. Pokud to nechcete, vypněte to v nabídce **Možnosti seznamu → Přidat další soubory ze složky otevřeného filmu**.

## 3. Ovládání

Lišta ve spodní části okna:

| Tlačítko | Co dělá |
|---|---|
| složka | otevře film |
| ⏮ / ⏭ | předchozí / další soubor v seznamu |
| ▶ / ⏸ | přehrát / pozastavit |
| ⏹ | zastavit (seznam zůstane) |
| CC | titulky: výběr, posun, vzhled |
| nota | výběr zvukové stopy |
| reproduktor | ztlumit, vedle něj je posuvník hlasitosti |
| seznam | otevře nebo zavře seznam přehrávání |
| ··· | hlavní nabídka |
| šipky do rohů | celá obrazovka |

Posuvníkem nad tlačítky se přesouváte ve filmu. Kliknutím skočíte na dané místo, tažením se posouváte plynule.

**Myš nad obrazem:**

- dvojklik přepne celou obrazovku,
- kolečko mění hlasitost,
- prostřední tlačítko pozastaví film,
- pravé tlačítko otevře nabídku.

## 4. Titulky

**Automatické načtení.** Titulky, které jsou ve stejné složce a jmenují se podobně jako film, se načtou samy. Například k `Film.mkv` patří `Film.srt` nebo `Film.cz.srt`. Přednost mají české a slovenské, potom anglické.

**Ruční načtení.** Titulky přetáhněte do okna během přehrávání, nebo stiskněte **L** a soubor vyberte. Podporované formáty jsou SRT, SUB, ASS/SSA, VTT, SMI, IDX a SUP.

**Přepínání a skrytí.** Klávesou **S** přepnete na další titulky, klávesou **V** je skryjete nebo znovu zobrazíte. Konkrétní stopu vyberete tlačítkem **CC**.

**Titulky nesedí s obrazem?** Posuňte je:

- **Z**: titulky o 0,1 s dříve,
- **X**: titulky o 0,1 s později,
- **C**: zruší posun.

Po 1 s se dá posouvat v nabídce **CC → Posun titulků**. Posun si přehrávač u filmu zapamatuje.

**Vzhled** (nabídka **CC → Vzhled titulků**):

- **Ctrl+↑ / Ctrl+↓**: větší nebo menší titulky,
- **Shift+↑ / Shift+↓**: titulky výš nebo níž,
- barva: bílé nebo žluté.

Vzhled platí pro všechny filmy a zůstane uložený.

**Rozsypané háčky a čárky.** Starší české titulky bývají v kódování Windows-1250 a přehrávač je tak čte sám. Když jsou písmena přesto rozbitá, zkuste v nabídce **CC → Kódování titulků** jinou možnost, například ISO-8859-2.

## 5. Zvukové stopy

Filmy často obsahují víc jazyků, třeba český dabing a původní znění. Klávesou **A** přepnete na další stopu. Přehled všech stop s názvy jazyků najdete pod tlačítkem s **notou**.

## 6. Seznam přehrávání a seriály

Seznam přehrávání je řada souborů, které se přehrají jeden po druhém. Otevřete ho klávesou **E** nebo tlačítkem se seznamem vpravo dole. Zobrazí se jako panel vpravo vedle obrazu. Právě přehrávaný soubor je v něm zvýrazněný modře.

### Jak seznam sestavit

- **Přetáhněte** soubory nebo celou složku do panelu. Když je pustíte na konkrétní položku, vloží se před ni.
- Tlačítko **+** přidá vybrané soubory.
- Tlačítko **složka s plusem** přidá celou složku, třeba celou sérii. Soubory se seřadí jako v Průzkumníku, takže Díl 2 je před Dílem 10.

Přidané soubory se samy nespustí. Přehrávání zahájíte dvojklikem na položku nebo mezerníkem.

### Úpravy seznamu

| Akce | Jak |
|---|---|
| přehrát položku | dvojklik, nebo vybrat a stisknout Enter |
| změnit pořadí | přetáhnout položku myší, nebo šipky ↑ ↓ v panelu, nebo Ctrl+↑ ↓ |
| odebrat | tlačítko **−** nebo klávesa Delete (víc položek vyberete s Ctrl nebo Shift) |
| vyprázdnit | tlačítko s **košem** (právě přehrávaný film zůstane) |
| zamíchat | tlačítko s **překříženými šipkami** |
| opakovat dokola | tlačítko s **kruhovými šipkami** (když je zapnuté, svítí modře) |
| zobrazit soubor ve složce | pravé tlačítko na položce |

### Uložení seznamu a pokračování seriálu

Tlačítko s **disketou** uloží seznam do souboru `.m3u8`. Tlačítko s **dokumentem** uložený seznam znovu otevře. Seznam otevřete i tak, že soubor `.m3u8` přetáhnete do okna.

**Uložený seznam si pamatuje, u kterého dílu jste skončili.** Postupně se do něj zapisuje, který díl právě běží. Když seznam příště otevřete, přehrávání začne tímto dílem a uvnitř dílu pokračuje od místa, kde jste přestali.

Doporučený postup pro seriál:

1. Přidejte do seznamu složku se sérií.
2. Uložte seznam, třeba jako `Přátelé – 1. série.m3u8`.
3. Příště stačí otevřít tento soubor a díváte se dál.

Seznam se dá uložit i do jiných programů, formát `.m3u8` čte většina přehrávačů. Kami Player umí otevřít i seznamy `.m3u` a `.pls` z jiných programů.

## 7. Celá obrazovka

Celou obrazovku zapnete klávesou **Enter**, **F** nebo dvojklikem na obraz. Zpět se vrátíte klávesou **Esc** nebo dalším dvojklikem.

Na celé obrazovce se lišta a kurzor myši po chvíli schovají. Stačí pohnout myší a objeví se znovu. Dokud je lišta vidět, titulky se posunou nad ni, aby je nezakrývala.

Volba **Vždy navrchu** (klávesa **T**) nechá okno přehrávače nad ostatními okny. Hodí se, když se díváte při jiné práci.

**Jazyk.** Přehrávač se zobrazí česky nebo anglicky podle jazyka Windows. Přepnout ho můžete v hlavní nabídce volbou **Jazyk / Language**. Změna platí hned a zůstane uložená.

## 8. Pokračování tam, kde jste skončili

Když film zavřete uprostřed, přehrávač si místo zapamatuje. Příště film pokračuje od něj, i se zvolenými titulky, zvukovou stopou a posunem titulků.

U filmu, který skončil, nebo který běžel jen pár vteřin, se místo neukládá a příště začne od začátku.

## 9. Otevírání filmů dvojklikem

Aby se filmy otevíraly v Kami Playeru přímo z Průzkumníku:

1. V hlavní nabídce (tlačítko **···** nebo pravé tlačítko myši) zvolte **Přidat do nabídky „Otevřít v programu“**.
2. Potvrďte, že chcete otevřít nastavení Windows.
3. V **Nastavení → Aplikace → Výchozí aplikace** vyberte Kami Player u přípon `.mkv`, `.mp4`, `.avi` a dalších.

Windows nedovolí programům nastavit se jako výchozí samy, proto je potřeba třetí krok udělat ručně.

## 10. Klávesové zkratky

Seznam zkratek zobrazíte kdykoli klávesou **F1**.

| Klávesa | Akce |
|---|---|
| Mezerník | přehrát / pozastavit |
| ← / → | posun o 5 s zpět / vpřed |
| Shift+← / → | posun o 1 s |
| Ctrl+← / → | posun o 1 minutu |
| ↑ / ↓ | hlasitost |
| M | ztlumit |
| Enter, F | celá obrazovka |
| Esc | zpět z celé obrazovky |
| N / PgDn | další soubor |
| P / PgUp | předchozí soubor |
| O | otevřít film |
| L | načíst titulky |
| S | další titulky |
| V | skrýt / zobrazit titulky |
| Z / X | titulky dříve / později |
| C | zrušit posun titulků |
| Ctrl+↑ / ↓ | velikost titulků |
| Shift+↑ / ↓ | výška titulků |
| A | další zvuková stopa |
| E | seznam přehrávání |
| T | vždy navrchu |
| , / . | o snímek zpět / vpřed |
| F1 | nápověda |

Když je kurzor v seznamu přehrávání, šipky ↑ ↓ pohybují výběrem v seznamu, Enter přehraje vybranou položku a Delete ji odebere.

Fungují i multimediální klávesy na klávesnici (přehrát, další, předchozí, stop).

## 11. Řešení potíží

**Program hlásí, že chybí libmpv-2.dll.** Spusťte `stahnout-jadro.bat` ve složce programu. Potřebuje připojení k internetu.

**Film nejde přehrát.** Přehrávač ukáže hlášku s důvodem. Obvykle jde o poškozený nebo nedostažený soubor.

**Titulky mají rozbité háčky.** Změňte kódování v nabídce **CC → Kódování titulků**.

**Titulky nesedí s řečí.** Posuňte je klávesami **Z** a **X**.

**Film začíná uprostřed, i když ho chci od začátku.** Přehrávač pokračuje od uloženého místa. Stiskněte **Ctrl+←** opakovaně, nebo klikněte na začátek posuvníku.

**Kde jsou uložená nastavení?** Ve složce `%APPDATA%\KamiPlayer`. Když ji smažete, přehrávač začne s výchozím nastavením a zapomene uložená místa ve filmech.

## 12. Podpora autora

Kami Player je zdarma. Jestli se vám líbí, můžete podpořit jeho další vývoj na **[buymeacoffee.com/kopeckyk](https://buymeacoffee.com/kopeckyk)**. Odkaz otevřete i přímo z programu: na úvodní obrazovce kliknutím na **☕ Podpořte autora**, nebo v hlavní nabídce volbou **Podpořit autora**.
