# Localization and copy audit

Status: read-only audit. No script, scene, shader, or settings file was modified.
Scope: `Assets/_Game/Scripts/LastTrain.cs`, `Assets/_Game/Scripts/TrainMemories.cs`,
`Assets/_Game/Scripts/TrainUIPolish.cs`, `Assets/_Game/Editor/TrainUI.cs`.
Date: 2026-12-15.

## 1. What the build ships today

The game currently speaks two languages at once, and the split does not follow any
pattern a player can learn. A single playthrough reads English system chrome next to
Indonesian story text, and the ending card switches language inside itself.

| Surface | Language now | Evidence |
|---|---|---|
| Main menu, pause, credits, HUD, prompts | English | `TrainUI.cs:41-52`, `99-113`, `LastTrain.cs:668-679` |
| Beat whispers | English | `LastTrain.cs:422-428` |
| Loop whispers, denial whispers | Indonesian | `LastTrain.cs:832-839`, `TrainMemories.cs:79-81` |
| Memories (one per door) | Indonesian | `TrainMemories.cs:68-74` |
| Inspection cards and reply flow | Indonesian, with English button keys | `TrainMemories.cs:140-156`, `300-302` |
| Phone notification and status strip | Indonesian, with a forced default of `Tidak ada layanan` | `TrainUI.cs:139`, `153`, `TrainUIPolish.cs:94-95` |
| Ending subtitles | English | `LastTrain.cs:1030`, `1040` |
| Ending tier badge and result line | English badge, Indonesian result | `LastTrain.cs:1115-1136` |
| Ending tracker | English | `TrainMemories.cs:555-556`, `TrainUI.cs:52` |

`Docs/DEVELOPMENT_BRIEF.md:35` sets the intended default: "Default in-game language:
English, with no localization system required for v1." The build has since drifted past
that. The audit below treats **EN as the default surface and ID as the parity surface**,
which matches the brief and keeps the existing Indonesian story text as authored
material rather than throwing it away.

## 2. Rules this catalog follows

1. **EN is default, ID is parity.** Every key has both columns filled. No row is left
   with one language.
2. **`Ibu` and `Bu` stay untranslated in both languages.** They are how Yuna addresses
   her mother, so they read as a name, not a noun. If playtesting shows EN players stall
   on it, the single substitution is `Ibu` to `Mom`, and it only touches prose rows.
3. **Placeholders are literal tokens:** `{key}` is the input glyph (`E`, `A`, `X`, `R`),
   `{car}` is the car label, `{clock}` is the clock string, `{item}` is the item name,
   `{count}` is the endings count. The build already concatenates these by hand, so a
   key that drops a token is a visible bug.
4. **Formatting characters are data, not decoration.** The two-space padding, the `·`
   separator, the `★` and `✓` glyphs, the `“ ”` quotes and the `\n` breaks all carry the
   layout. Keys keep them in both columns so the UI plates do not reflow.
5. **Time strings, numbers, and names are not localized** (see section 5).
6. **No em dash in any new copy.** Two existing strings use one; see F-9.

## 3. Proposed key scheme

```
menu.*        main menu surface
pause.*       pause card
credits.*     credits card
hud.*         in-ride HUD
prompt.*      contextual prompts and inspection buttons
item.*        inspected object names
whisper.*     beat, loop, and denial whispers
memory.*      door memories and the reunion lines
inspect.*     inspection card bodies
phone.*       phone notification and status strip
ending.*      subtitles, tier badge, result lines
sign.*        static in-world door signage
```

A single static lookup is enough for this game. There is no need for an asset-backed
localization package for about 75 keys.

```csharp
// Proposed shape only. No code was changed by this audit.
public static class Loc
{
    public static bool IsIndonesian;
    public static string T(string key) => IsIndonesian ? Id[key] : En[key];
}
```

## 4. Catalog

### 4.1 Main menu

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `menu.kicker` | `TrainUI.cs:41` | `00:00     /     THE LAST SERVICE` | `00:00     /     THE LAST SERVICE` | `00:00     /     LAYANAN TERAKHIR` |
| `menu.title` | `TrainUI.cs:43` | `The Last Train` | `The Last Train` | `Kereta Terakhir` |
| `menu.tagline` | `TrainUI.cs:44` | `Late service. Stay awake until your stop.` | `Late service. Stay awake until your stop.` | `Layanan larut. Tetap terjaga sampai stasiunmu.` |
| `menu.play` | `TrainUI.cs:45` | `Begin journey` | `Begin journey` | `Mulai perjalanan` |
| `menu.sound.on` | `TrainUI.cs:46` | `Sound  /  On` | `Sound  /  On` | `Suara  /  Nyala` |
| `menu.sound.off` | `LastTrain.cs:279` | `Sound  /  Off` | `Sound  /  Off` | `Suara  /  Mati` |
| `menu.motion.full` | `TrainUI.cs:48` | `Motion  /  Full` | `Motion  /  Full` | `Gerak  /  Penuh` |
| `menu.motion.reduced` | `LastTrain.cs:285` | `Motion  /  Reduced` | `Motion  /  Reduced` | `Gerak  /  Dikurangi` |
| `menu.credits` | `TrainUI.cs:49` | `Credits` | `Credits` | `Kredit` |
| `menu.controls` | `TrainUI.cs:50` | `WASD / Stick   Move     E / A   Use     Esc / Start   Pause` | `WASD / Stick   Move     E / A   Use     Esc / Start   Pause` | `WASD / Stick   Gerak     E / A   Pakai     Esc / Start   Jeda` |
| `menu.tracker` | `TrainUI.cs:52` | `Endings  0/3    ·    [01 Bad ?]   [02 Happy ?]   [03 Secret ?]` | `Endings  {count}/3    ·    [01 Bad {e1}]   [02 Happy {e2}]   [03 Secret {e3}]` | `Akhir  {count}/3    ·    [01 Buruk {e1}]   [02 Bahagia {e2}]   [03 Rahasia {e3}]` |

Constraint: the tracker string must keep the literal `0/3` substring, because
`TrainUIPolish.cs:118` dims the label by `text.Contains("0/3")`. Both columns above keep
`{count}/3`, which resolves to `0/3` on a fresh save.

### 4.2 Pause and credits

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `pause.title` | `TrainUI.cs:99` | `Paused` | `Paused` | `Jeda` |
| `pause.resume` | `TrainUI.cs:100` | `Resume` | `Resume` | `Lanjut` |
| `pause.sound.on` | `TrainUI.cs:101` | `Sound  /  On` (mirrors `menu.sound.on`) | `Sound  /  On` | `Suara  /  Nyala` |
| `pause.motion.full` | `TrainUI.cs:102` | `Motion  /  Full` (mirrors `menu.motion.full`) | `Motion  /  Full` | `Gerak  /  Penuh` |
| `pause.restart` | `TrainUI.cs:103` | `Restart journey` | `Restart journey` | `Ulangi perjalanan` |
| `pause.menu` | `TrainUI.cs:104` | `Main menu` | `Main menu` | `Menu utama` |
| `credits.title` | `TrainUI.cs:110` | `Credits` | `Credits` | `Kredit` |
| `credits.body` | `TrainUI.cs:111-112` | `Original character design  /  supplied reference\n\nGame and story  /  The Last Train project\nArt and audio  /  original project assets` | unchanged | `Desain karakter  /  referensi yang disediakan\n\nPermainan dan cerita  /  proyek The Last Train\nSeni dan audio  /  aset proyek orisinal` |
| `credits.back` | `TrainUI.cs:113` | `Back` | `Back` | `Kembali` |

The sound and motion toggles write into two `Text` fields each (`menuAudioText` and
`pauseAudioText`). One key per state, assigned to both fields, prevents the two
surfaces drifting apart later.

### 4.3 Ride HUD and prompts

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `hud.car` | `TrainUIPolish.cs:110` | `GERBONG {car}   /   {clock}` | `CAR {car}   /   {clock}` | `GERBONG {car}   /   {clock}` |
| `hud.carNumber` | `LastTrain.cs:466` | `CAR {car}` and `CAR 00` | `CAR {car}` and `CAR 00` | `GERBONG {car}` and `GERBONG 00` |
| `prompt.forward` | `LastTrain.cs:668` | `{key}   /   Step forward` | `{key}   /   Step forward` | `{key}   /   Maju` |
| `prompt.back` | `LastTrain.cs:674` | `{key}   /   Step back` | `{key}   /   Step back` | `{key}   /   Mundur` |
| `prompt.examine` | `LastTrain.cs:679` | `{key}   /   Examine {item}` | `{key}   /   Examine {item}` | `{key}   /   Periksa {item}` |
| `prompt.reply` | `TrainMemories.cs:153` | `{key}    /    Balas: Bu, aku pulang.` | `{key}    /    Reply: Ibu, I'm coming home.` | `{key}    /    Balas: Bu, aku pulang.` |
| `prompt.close` | `TrainMemories.cs:156` | `{key}    /    Back` | `{key}    /    Back` | `{key}    /    Kembali` |
| `prompt.continue` | `TrainUI.cs:159` | `Reply` (default label before runtime overwrite) | `Reply` | `Balas` |

`{key}` resolves to `E` on keyboard and `A` on pad for door and close prompts, and `R`
on keyboard and `X` on pad for the reply prompt. Keep those mappings as they are.

### 4.4 Inspected object names

`TrainMemories.cs:129-130` returns lowercase names that the prompt interpolates, then
`TrainMemories.cs:140` uppercases the same value for the card header. Store the base
form once and let the card uppercase it, so the two cannot disagree.

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `item.receipt` | `TrainMemories.cs:130` | `receipt` | `receipt` | `struk` |
| `item.phone` | `TrainMemories.cs:130` | `phone` | `phone` | `ponsel` |
| `item.coat` | `TrainMemories.cs:130` | `coat` | `coat` | `mantel` |
| `item.cups` | `TrainMemories.cs:129` | `coffee cups` | `coffee cups` | `cangkir kopi` |

### 4.5 Beat whispers

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `whisper.beat1` | `LastTrain.cs:422` | `Last train home. Just stay awake.` | `Last train home. Just stay awake.` | `Kereta terakhir pulang. Jaga matamu tetap terbuka.` |
| `whisper.beat2` | `LastTrain.cs:423` | `Something is off. Don't walk into it\u2014turn back.` | `Something is off. Don't walk into it. Turn back.` | `Ada yang tidak beres. Jangan masuk ke sana. Berbaliklah.` |
| `whisper.beat3` | `LastTrain.cs:424` | `Almost past the river.` | `Almost past the river.` | `Hampir melewati sungai.` |
| `whisper.beat4` | `LastTrain.cs:425` | empty | empty | empty |
| `whisper.beat5` | `LastTrain.cs:426` | empty | empty | empty |
| `whisper.beat6` | `LastTrain.cs:427` | `Two more stops.` | `Two more stops.` | `Dua stasiun lagi.` |
| `whisper.beat7` | `LastTrain.cs:428` | empty | empty | empty |
| `whisper.phoneReminder` | `LastTrain.cs:621` | `Ponselku di kursi... Ibu masih menunggu kabar.` | `My phone is on the seat... Ibu is still waiting to hear from me.` | `Ponselku di kursi... Ibu masih menunggu kabar.` |

Beats 4, 5, and 7 are intentionally silent. An empty key must stay empty, not fall back
to a placeholder.

### 4.6 Loop and denial whispers

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `whisper.loop1` | `LastTrain.cs:834` | `Tunggu... gerbong ini seperti baru saja kulewati.` | `Wait... this carriage feels like one I just walked through.` | `Tunggu... gerbong ini seperti baru saja kulewati.` |
| `whisper.loop2` | `LastTrain.cs:835` | `Ada sosok bermasker di gerbong sebelah... matanya terus mengikutiku.` | `There is a masked figure in the next carriage... its eyes keep following me.` | `Ada sosok bermasker di gerbong sebelah... matanya terus mengikutiku.` |
| `whisper.loop3` | `LastTrain.cs:836` | `Jamnya berhenti di 00:00. Berapa kali aku sudah berputar?` | `The clock has stopped at 00:00. How many times have I gone round?` | `Jamnya berhenti di 00:00. Berapa kali aku sudah berputar?` |
| `whisper.loop4` | `LastTrain.cs:837` | `Dua kali. Dia makin dekat... ada sesuatu di balik loop ini.` | `Twice now. It is getting closer... there is something behind this loop.` | `Dua kali. Dia makin dekat... ada sesuatu di balik loop ini.` |
| `whisper.loop5` | `LastTrain.cs:838` | `Rel kereta menghilang... satu putaran lagi dan aku melewati batasnya.` | `The rails are fading... one more turn and I cross the line.` | `Rel kereta menghilang... satu putaran lagi dan aku melewati batasnya.` |
| `whisper.denial1` | `TrainMemories.cs:79` | `Mungkin aku hanya terlalu lelah... terus saja maju.` | `Maybe I am just too tired... keep moving forward.` | `Mungkin aku hanya terlalu lelah... terus saja maju.` |
| `whisper.denial2` | `TrainMemories.cs:80` | `Jangan dipikirkan. Sebentar lagi pasti sampai.` | `Do not think about it. We will be there soon.` | `Jangan dipikirkan. Sebentar lagi pasti sampai.` |
| `whisper.denial3` | `TrainMemories.cs:81` | `Kepalaku berat... abaikan saja dan terus melangkah.` | `My head is heavy... ignore it and keep walking.` | `Kepalaku berat... abaikan saja dan terus melangkah.` |

### 4.7 Door memories

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `memory.1` | `TrainMemories.cs:68` | `Ibu selalu menyelipkan telur dadar di balik nasi.` | `Ibu always tucked a fried egg behind the rice.` | same as current |
| `memory.2` | `TrainMemories.cs:69` | `Payungnya kecil. Kami malah tertawa sepanjang jalan.` | `The umbrella was small. We laughed the whole way anyway.` | same as current |
| `memory.3` | `TrainMemories.cs:70` | `Di jembatan itu, kami suka menebak warna langit besok.` | `On that bridge, we liked to guess the colour of tomorrow's sky.` | same as current |
| `memory.4` | `TrainMemories.cs:71` | `Katanya mau tidur duluan. Tapi ada dua cangkir di meja.` | `She said she would sleep first. But there were two cups on the table.` | same as current |
| `memory.5` | `TrainMemories.cs:72` | `Ibu menjahit lengan bajuku sambil aku masih memakainya.` | `Ibu mended my sleeve while I was still wearing it.` | same as current |
| `memory.6` | `TrainMemories.cs:73` | `Foto ini buram. Ibu tetap memasangnya di layar ponsel.` | `This photo is blurry. Ibu still kept it on her phone screen.` | same as current |
| `memory.7` | `TrainMemories.cs:74` | `Belum sempat aku mengetuk, Ibu sudah membuka pintu.` | `Before I could knock, Ibu had already opened the door.` | same as current |
| `memory.homeLine` | `TrainMemories.cs:424` | `“Bu, aku pulang.”` | `“Ibu, I'm home.”` | same as current |
| `memory.welcome` | `TrainMemories.cs:439` | `“Selamat pulang, Yuna.”` | `“Welcome home, Yuna.”` | same as current |
| `memory.dinner` | `TrainMemories.cs:439` | `Untuk pertama kalinya minggu itu, kami makan malam bersama.` | `For the first time that week, we had dinner together.` | same as current |

The image files behind these lines are `Assets/_Game/Art/Homecoming/Memory01.png` to
`Memory07.png`. The monochrome illustrations carry no baked text, so they need no
relocalization.

### 4.8 Inspection cards

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `inspect.phone.close` | `TrainMemories.cs:142` | `Ibu    /    23:54\n\nKalau sudah dekat, kabari Ibu. Pintu belum dikunci.` | `Ibu    /    23:54\n\nLet me know when you are close. The door is not locked yet.` | same as current |
| `inspect.phone.dinner` | `TrainMemories.cs:143` | `Ibu    /    23:39\n\nIbu bungkuskan makan malam. Hangatkan sebentar, ya.` | `Ibu    /    23:39\n\nIbu packed your dinner. Warm it up for a bit, okay.` | same as current |
| `inspect.coat` | `TrainMemories.cs:144` | `Di saku mantelku ada kunci rumah.\n\nKenapa mantel ini sudah di sini?` | `There is a house key in my coat pocket.\n\nWhy is this coat already here?` | same as current |
| `inspect.cups` | `TrainMemories.cs:145` | `Empat kopi. Empat nama yang sama.\n\nYuna   /   19:00    20:00    21:00    22:00` | `Four coffees. Four copies of the same name.\n\nYuna   /   19:00    20:00    21:00    22:00` | same as current |
| `inspect.receipt.duplicate` | `TrainMemories.cs:146` | `No. 0417    /    23:36\n\nDua struk. Nomor dan waktunya sama. Aku hanya membeli satu.` | `No. 0417    /    23:36\n\nTwo receipts. Same number, same time. I only bought one.` | same as current |
| `inspect.receipt.normal` | `TrainMemories.cs:147` | `No. 0417    /    23:36\n\nDua roti kacang merah. Satu untuk Ibu.` | `No. 0417    /    23:36\n\nTwo red bean buns. One for Ibu.` | same as current |
| `inspect.phone.sent.guilty` | `TrainMemories.cs:151` | `Terkirim   /   Bu, aku pulang.\n\nKepalaku berat... tadi aku mengabaikan sesuatu di gerbong sebelumnya.` | `Sent   /   Ibu, I'm coming home.\n\nMy head is heavy... I ignored something in the last carriage.` | same as current |
| `inspect.phone.sent.clean` | `TrainMemories.cs:152` | `Terkirim   /   Bu, aku pulang. Tunggu aku, ya.` | `Sent   /   Ibu, I'm coming home. Wait for me, okay.` | same as current |
| `inspect.reply.sent.guilty` | `TrainMemories.cs:301` | `Terkirim   /   Bu, aku pulang.\n\nTapi kepalaku terlalu berat... tadi aku mengabaikan tanda-tanda di gerbong.` | `Sent   /   Ibu, I'm coming home.\n\nBut my head is too heavy... I ignored the signs in the carriage.` | same as current |
| `inspect.reply.sent.clean` | `TrainMemories.cs:302` | `Terkirim   /   Bu, aku pulang. Tunggu aku, ya.\n\nIbu   /   Ibu tunggu di depan pintu.` | `Sent   /   Ibu, I'm coming home. Wait for me, okay.\n\nIbu   /   Ibu is waiting at the front door.` | same as current |

### 4.9 Phone notification and status strip

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `phone.sender` | `TrainUI.cs:141` | `Ibu` | `Ibu` | `Ibu` |
| `phone.body` | `TrainUI.cs:139` | `Yuna, kamu di mana? Kamu nggak pulang hari ini?` | `Yuna, where are you? You are not coming home today?` | same as current |
| `phone.status.noservice` | `TrainUI.cs:153`, `TrainUIPolish.cs:95` | `{clock}   ·   Tidak ada layanan   ·   4%` | `{clock}   ·   No service   ·   4%` | same as current |
| `phone.status.sent` | `TrainUIPolish.cs:94` | `{clock}   ·   Terkirim   ·   4%` | `{clock}   ·   Sent   ·   4%` | same as current |

The `4%` is a story beat, not a live battery read. Keep it identical in both languages.

### 4.10 Endings

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `ending.line.staff` | `LastTrain.cs:1030` | `Excuse me... final stop.` | `Excuse me... final stop.` | `Permisi... ini perhentian terakhir.` |
| `ending.line.dispatch` | `LastTrain.cs:1040` | `Dispatch. Carriage seven. She's not breathing.` | `Dispatch. Carriage seven. She's not breathing.` | `Pusat. Gerbong tujuh. Dia sudah tidak bernapas.` |
| `ending.secret.line1` | `TrainMemories.cs:483` | `Pukul 00:00. Kereta terakhir tak pernah berhenti di stasiun.` | `00:00. The last train never stops at a station.` | same as current |
| `ending.secret.line2` | `TrainMemories.cs:484` | `Yuna melangkah melewati batas waktu, hilang bersama Penjaga Gerbong.` (see F-9) | `Yuna steps past the edge of time, lost with the Carriage Keeper.` | `Yuna melangkah melewati batas waktu, hilang bersama Penjaga Gerbong.` |
| `ending.tier.secret` | `LastTrain.cs:1115` | `★   SECRET ENDING UNLOCKED   ·   LANGKA   ★` | `★   SECRET ENDING   ·   RARE   ★` | `★   AKHIR RAHASIA TERBUKA   ·   LANGKA   ★` |
| `ending.tier.happy` | `LastTrain.cs:1121` | `HAPPY ENDING   ·   SEDANG` | `HAPPY ENDING   ·   MEDIUM` | `AKHIR BAHAGIA   ·   SEDANG` |
| `ending.tier.bad` | `LastTrain.cs:1126` | `BAD ENDING   ·   MUDAH` | `BAD ENDING   ·   EASY` | `AKHIR BURUK   ·   MUDAH` |
| `ending.result.home` | `LastTrain.cs:1131` | `02  /  Pulang  ·  Yuna mendengarkan hatinya dan tiba dengan selamat di rumah.` | `02  /  Homecoming  ·  Yuna listened to her heart and arrived safely home.` | same as current |
| `ending.result.missing` | `LastTrain.cs:1133` | `03  /  Hilang di Jam 00:00  ·  Kamu menemukan rahasia Penjaga Gerbong setelah tersesat lama di loop kereta.` | `03  /  Lost at 00:00  ·  You uncovered the secret of the Carriage Keeper after wandering the train's loop for too long.` | same as current |
| `ending.result.bad.ignored` | `LastTrain.cs:1135` | `01  /  Perhentian Terakhir  ·  Yuna mengabaikan kecurigaannya dan ditemukan kelelahan.` | `01  /  Last Stop  ·  Yuna ignored her suspicions and was found exhausted.` | same as current |
| `ending.result.bad.unanswered` | `LastTrain.cs:1136` | `01  /  Perhentian Terakhir  ·  Pesan Ibu tak sempat terbalas.` | `01  /  Last Stop  ·  Ibu's message went unanswered.` | same as current |
| `ending.tracker` | `TrainMemories.cs:555-556` | `Endings  {count}/3    ·    [01 Bad {e1}]   [02 Happy {e2}]   [03 Secret {e3}]` | same as current | `Akhir  {count}/3    ·    [01 Buruk {e1}]   [02 Bahagia {e2}]   [03 Rahasia {e3}]` |
| `endcard.title` | `TrainUI.cs:130` | `The Last Train` | `The Last Train` | `Kereta Terakhir` |
| `endcard.replay` | `TrainUI.cs:133` | `Replay` | `Replay` | `Main lagi` |
| `endcard.menu` | `TrainUI.cs:134` | `Main menu` | `Main menu` | `Menu utama` |
| `endcard.credits` | `TrainUI.cs:135` | `Credits` | `Credits` | `Kredit` |

`ending.tier.secret` is 41 characters in EN and 40 in ID, close enough for the centred
badge at font size 19. Check the card at 1280x720 after the swap (see section 7).

### 4.11 Static in-world signage

| Key | Source | Current | EN | ID |
|---|---|---|---|---|
| `sign.exit` | `LastTrain.cs:422-428`, `594`, `855` | `EXIT` | `EXIT` | `EXIT` |
| `sign.overtime` | `LastTrain.cs:426` | `OVERTIME` | `OVERTIME` | `LEMBUR` |

`EXIT` stays as `EXIT` in Indonesian because Indonesian rail and building signage uses
the English word. `OVERTIME` is the anomaly, so translating it to `LEMBUR` in ID keeps
the joke readable. Both are rendered on the door plate at font size 41, so `LEMBUR`
fits in the same space as `EXIT`.

## 5. Strings that must not be localized

| Class | Values | Reason |
|---|---|---|
| Clock readings | `23:42`, `23:47`, `23:51`, `23:54`, `00:00`, `00:18`, `25:60` | Story data. `25:60` is an anomaly and must stay malformed. |
| Glitch clocks | `--:--`, `0#:!8`, `*(#$%` | Deliberate corruption. Any translation destroys the effect. |
| Battery | `4%` | Story beat. |
| Receipt number | `No. 0417`, `23:36` | Prop detail. |
| Cup timestamps | `19:00`, `20:00`, `21:00`, `22:00` | Prop detail. |
| Character names | `Yuna`, `Ibu`, `Penjaga Gerbong` (in EN copy only) | Names. |
| Debug markers | `[Last Train QA]`, `Draw Calls Count`, `Triangles Count` | Player never sees them. |
| Pref keys | `LastTrain.Ending.01` to `.03` | Save data. Renaming breaks existing saves. |
| Scene and object names | `The Last Train.unity`, `Train · Carriage 00`, `Passing exterior · shared contrast` | Editor identifiers. |

## 6. Findings

**F-1 (high). The HUD car badge and the door car number disagree in English.**
`TrainUIPolish.cs:110` writes `GERBONG {car}`, while `LastTrain.cs:466` writes `CAR {car}`
for the same concept. A player who turns on the badge and then reads a door plate sees
two vocabularies for one thing. Fix by sharing `hud.car` and `hud.carNumber` keys.

**F-2 (high). The ending card swaps language inside itself.**
`LastTrain.cs:1115-1126` writes an English tier badge, then `1131-1136` writes an
Indonesian result line directly below it, on the same card. This is the single most
visible language break in the build because both strings are on screen at once.

**F-3 (high). The phone status strip is selected by an English string equality test.**
`TrainUIPolish.cs:87` reads `journey.detailLabel.text == "PHONE"` to decide whether to
show the status strip. Localizing `inspect.label.phone` silently kills the diegetic
strip in one or both languages. Replace the comparison with a boolean on the journal,
or compare against the active key rather than the rendered text, in the same change as
the string swap.

**F-4 (high). Automated QA asserts exact rendered strings.**
`Assets/_Game/Editor/TrainPlaytest.cs` matches `"Excuse me... final stop."` (line 309),
`"Dispatch"` (312), `"Ibu"` and `"Yuna, kamu di mana? Kamu nggak pulang hari ini?"`
(317), `"BAD ENDING"` and `"[01 Bad ✓]"` (329), and `"Terkirim"` (420). Any copy change
must update these assertions in the same commit, or the loop fails on text rather than
on behaviour.

**F-5 (medium). The tracker format is sampled by substring.**
`TrainUIPolish.cs:118` uses `menuTrackerLabel.text.Contains("0/3")` for its alpha. The
ID tracker must keep `0/3` literally. Section 4.1 keeps it.

**F-6 (medium). Beat 2 whispers a malformed sentence.**
`LastTrain.cs:423` emits `Don't walk into it\u2014turn back.` The em dash escape renders
as a long dash inside a short bar. Replace with a period: `Don't walk into it. Turn back.`

**F-7 (medium). Reply button hides the interaction key on pad.**
`TrainMemories.cs:153` uses `X` for pad while every other pad prompt in the game uses
`A` (`LastTrain.cs:668`). `X` is the pad reply binding (`LastTrain.cs:197`), so this is
correct at runtime, but it is the only place the player is told about it. Worth a note
in the controls legend rather than a change.

**F-8 (low). `Reply` has a real default label that never shows.**
`TrainUI.cs:159` authors `Reply`, then `TrainMemories.cs:153` overwrites it on first
inspect. If the reply button is ever enabled by another path, the player sees an
untranslated `Reply`.

**F-9 (low). One em dash in shipped copy.**
`TrainMemories.cs:484` contains a literal em dash inside the secret ending line. Replace
with a comma for consistency with the rest of the prose and to keep house style clean.

**F-10 (low). The credits body credits a supplied reference in English only.**
`TrainUI.cs:111-112` is three English lines. Translate all three or leave all three.

## 7. Implementation notes for the Language toggle

1. **Order of operations.** Swap strings first with a single `Loc.T` call site per
   surface, keep the QA assertions passing by updating them in the same commit (F-4),
   then add the toggle to menu and pause.
2. **Persist the choice** with `PlayerPrefs` under a new key, for example
   `LastTrain.Language`, and read it in `Start()` before `OpenMenu()`. Do not reuse the
   ending keys at `TrainMemories.cs:62-64`.
3. **Author-time vs runtime.** `TrainUI.cs` runs in the editor and bakes literal strings
   into the scene. Two options: bake the EN default and let `Loc` overwrite at runtime
   in `Start()` and on toggle, or have `TrainUI` call `Loc.T(...)` while authoring. The
   first is safer, because the scene already exists and a rebuild is not required.
4. **Text width.** Every ID string in this catalog is longer than its EN source except
   `menu.controls`, `sign.exit` and the clocks. The tightest plates are the menu tracker
   (429 px at font 14) and the result line (710 px at font 22, two lines available).
   Check both in the Game view at 1280x720 and at 1024x768, which is still the player
   default (`ProjectSettings.asset: defaultScreenWidth`).
5. **Glyph coverage.** `LegacyRuntime.ttf` is the only font in the UI (`TrainUI.cs:280`).
   It covers Latin, `★`, `·`, `✓`, and the curly quotes. If ID copy ever needs a
   character outside that set, the font has to change, which is a layout risk.
6. **Do not translate** the keys in section 5.
7. **One key, one owner.** `Sound  /  On` currently exists as two independent text
   objects. Assign both from `menu.sound.on` so the pause card cannot drift.

## 8. Counts

| Group | Keys |
|---|---:|
| Main menu | 11 |
| Pause and credits | 9 |
| HUD and prompts | 8 |
| Item names | 4 |
| Beat whispers | 8 |
| Loop and denial whispers | 8 |
| Memories | 10 |
| Inspection cards | 10 |
| Phone | 4 |
| Endings | 16 |
| Signage | 2 |
| **Total** | **90** |

Reusable keys cut the surface further: `menu.sound.on` serves the menu and pause cards,
and `menu.motion.full` does the same. The real distinct copy count is about 75 strings
across four files.
