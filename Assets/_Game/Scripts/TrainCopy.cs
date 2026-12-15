using System.Collections.Generic;

namespace LastTrainGame
{
    /// <summary>
    /// Lightweight bilingual (EN / ID) lookup table driven by Settings -> LANGUAGE.
    /// Zero-allocation runtime reads for HUD, prompts, whispers, memories, inspection notes, and endings.
    /// </summary>
    public static class TrainCopy
    {
        public static bool IsIndonesian;

        private static readonly Dictionary<string, (string en, string id)> Table = new()
        {
            ["prompt.forward"] = ("Step forward", "Melangkah maju"),
            ["prompt.back"] = ("Step back", "Berbalik"),
            ["prompt.examine"] = ("Examine", "Periksa"),
            ["prompt.close"] = ("Back", "Kembali"),
            ["prompt.reply"] = ("Reply: Ibu, I'm coming home.", "Balas: Bu, aku pulang."),

            ["item.receipt"] = ("receipt", "struk"),
            ["item.phone"] = ("phone", "ponsel"),
            ["item.coat"] = ("coat", "mantel"),
            ["item.cups"] = ("coffee cups", "cangkir kopi"),

            ["whisper.beat1"] = ("Last train home. Just stay awake.", "Kereta terakhir pulang. Tetap terjaga."),
            ["whisper.beat2"] = ("Something is off. Don't walk into it—turn back.", "Ada yang janggal. Jangan maju—berbaliklah."),
            ["whisper.beat3"] = ("Almost past the river.", "Hampir melewati sungai."),
            ["whisper.beat6"] = ("Two more stops.", "Dua stasiun lagi."),
            ["whisper.phoneReminder"] = ("My phone is on the seat... Ibu is still waiting.", "Ponselku di kursi... Ibu masih menunggu kabar."),
            ["whisper.missed"] = ("Too tired... I walked straight into something wrong.", "Aku terlalu lelah... tadi aku melewatkan sesuatu."),

            ["whisper.loop1"] = ("Wait... wasn't that carriage completely normal?", "Tunggu... bukankah gerbong tadi biasa saja?"),
            ["whisper.loop2"] = ("A masked figure beyond the door... its eyes keep following me.", "Sosok bermasker di balik pintu... matanya terus mengikutiku."),
            ["whisper.loop3"] = ("CAR 00. The clock stopped at 00:00. How many times have I looped?", "CAR 00. Jamnya berhenti di 00:00. Berapa kali aku sudah berputar?"),
            ["whisper.loop4"] = ("Twice now. Closer... this train isn't going home anymore.", "Dua kali. Dia makin dekat... kereta ini tidak lagi menuju rumah."),
            ["whisper.loop5"] = ("The rails are fading... one more turn and I cross the line.", "Rel kereta menghilang... satu putaran lagi dan aku melewati batasnya."),

            ["whisper.denial1"] = ("Maybe I'm just too tired... keep moving forward.", "Mungkin aku hanya terlalu lelah... terus saja maju."),
            ["whisper.denial2"] = ("Don't think about it. Almost there.", "Jangan dipikirkan. Sebentar lagi pasti sampai."),
            ["whisper.denial3"] = ("My head is heavy... ignore it and keep walking.", "Kepalaku berat... abaikan saja dan terus melangkah."),

            ["memory.1"] = ("Ibu always tucked a fried egg beneath the rice.", "Ibu selalu menyelipkan telur dadar di balik nasi."),
            ["memory.2"] = ("The umbrella was small. We laughed all the way home.", "Payungnya kecil. Kami malah tertawa sepanjang jalan."),
            ["memory.3"] = ("On that bridge, we used to guess tomorrow's sky.", "Di jembatan itu, kami suka menebak warna langit besok."),
            ["memory.4"] = ("She said she'd sleep early. There were always two mugs.", "Katanya mau tidur duluan. Tapi selalu ada dua cangkir."),
            ["memory.5"] = ("Ibu mended my sleeve while I was still wearing it.", "Ibu menjahit lengan bajuku sambil aku masih memakainya."),
            ["memory.6"] = ("The photo was blurry. Ibu kept it on her lock screen anyway.", "Foto ini buram. Ibu tetap memasangnya di layar ponsel."),
            ["memory.7"] = ("Before I could knock, Ibu had already opened the door.", "Belum sempat aku mengetuk, Ibu sudah membuka pintu."),

            ["memory.homeLine"] = ("“Ibu, I'm home.”", "“Bu, aku pulang.”"),
            ["memory.welcome"] = ("“Welcome home, Yuna.”", "“Selamat pulang, Yuna.”"),
            ["memory.dinner"] = ("For the first time that week, we had dinner together.", "Untuk pertama kalinya minggu itu, kami makan malam bersama."),

            ["inspect.phone.close"] = (
                "Ibu · 19:45  Are you making it home for dinner?\nYuna · 21:18  Almost done, Ibu. One last revision.\nIbu · 23:54  Text me when you're close. I left the door unlocked.",
                "Ibu · 19:45  Yuna, jadi pulang makan malam?\nYuna · 21:18  Bentar lagi Bu, revisi terakhir.\nIbu · 23:54  Kalau sudah dekat, kabari Ibu. Pintu belum dikunci."
            ),
            ["inspect.phone.dinner"] = (
                "Ibu · 19:45  Are you making it home for dinner?\nYuna · 21:18  Almost done, Ibu. One last revision.\nIbu · 23:39  I wrapped your dinner. Warm it up when you get in.",
                "Ibu · 19:45  Yuna, jadi pulang makan malam?\nYuna · 21:18  Bentar lagi Bu, revisi terakhir.\nIbu · 23:39  Ibu bungkuskan makan malam. Hangatkan sebentar, ya."
            ),
            ["inspect.coat"] = ("My house key is still in the pocket.\n\nWhy is my coat already sitting here?", "Di saku mantelku ada kunci rumah.\n\nKenapa mantel ini sudah di sini?"),
            ["inspect.cups"] = ("Four cold coffees. Four times the same name.\n\nYuna   /   19:00    20:00    21:00    22:00", "Empat kopi dingin. Empat nama yang sama.\n\nYuna   /   19:00    20:00    21:00    22:00"),
            ["inspect.receipt.duplicate"] = ("No. 0417    /    23:36\n\nTwo receipts. Same number and second. I only bought one.", "No. 0417    /    23:36\n\nDua struk. Nomor dan waktunya persis sama. Aku hanya membeli satu."),
            ["inspect.receipt.normal"] = ("No. 0417    /    23:36\n\nTwo red bean buns. One for Ibu.", "No. 0417    /    23:36\n\nDua roti kacang merah. Satu untuk Ibu."),
            ["inspect.phone.sent.guilty"] = ("Sent   /   Ibu, I'm coming home.\n\nMy head is heavy... I walked past something wrong earlier.", "Terkirim   /   Bu, aku pulang.\n\nKepalaku berat... tadi aku melewatkan sesuatu di gerbong sebelumnya."),
            ["inspect.phone.sent.clean"] = ("Sent   /   Ibu, I'm coming home. Wait for me.", "Terkirim   /   Bu, aku pulang. Tunggu aku, ya."),
            ["inspect.reply.sent.guilty"] = ("Sent   /   Ibu, I'm coming home.\n\nMy head feels too heavy... I missed the signs along the way.", "Terkirim   /   Bu, aku pulang.\n\nTapi kepalaku terlalu berat... tadi aku melewatkan tanda di gerbong."),
            ["inspect.reply.sent.clean"] = ("Sent   /   Ibu, I'm coming home. Wait for me.\n\nIbu   /   I'll wait by the front door.", "Terkirim   /   Bu, aku pulang. Tunggu aku, ya.\n\nIbu   /   Ibu tunggu di depan pintu."),

            ["ending.line.staff"] = ("Excuse me... final stop.", "Permisi, Mbak... stasiun terakhir."),
            ["ending.line.dispatch"] = ("Dispatch. Carriage seven. She's not breathing.", "Kontrol. Gerbong tujuh. Penumpangnya tidak bernapas."),
            ["ending.secret.line1"] = ("00:00. The last train never stops at a station.", "Pukul 00:00. Kereta terakhir tak pernah berhenti di stasiun."),
            ["ending.secret.line2"] = ("Yuna stepped past the edge of time—lost with the Carriage Keeper.", "Yuna melangkah melewati batas waktu—hilang bersama Penjaga Gerbong."),

            ["ending.tier.secret"] = ("★   SECRET ENDING UNLOCKED   ·   RARE   ★", "★   SECRET ENDING UNLOCKED   ·   LANGKA   ★"),
            ["ending.tier.happy"] = ("HAPPY ENDING   ·   MEDIUM", "HAPPY ENDING   ·   SEDANG"),
            ["ending.tier.bad"] = ("BAD ENDING   ·   EASY", "BAD ENDING   ·   MUDAH"),

            ["ending.result.home"] = (
                "02  /  Homecoming  ·  Yuna stayed lucid, answered Ibu, and made it safely home.",
                "02  /  Pulang  ·  Yuna mendengarkan hatinya dan tiba dengan selamat di rumah."
            ),
            ["ending.result.missing"] = (
                "03  /  Lost at 00:00  ·  You crossed the threshold of Car 00 with the Carriage Keeper.",
                "03  /  Hilang di Jam 00:00  ·  Kamu menemukan rahasia Penjaga Gerbong di balik loop kereta."
            ),
            ["ending.result.bad.ignored"] = (
                "01  /  Final Stop  ·  Yuna pushed through too many red flags and was found exhausted.",
                "01  /  Perhentian Terakhir  ·  Yuna mengabaikan kecurigaannya dan ditemukan kelelahan."
            ),
            ["ending.result.bad.unanswered"] = (
                "01  /  Final Stop  ·  Ibu's message went unanswered.",
                "01  /  Perhentian Terakhir  ·  Pesan Ibu tak sempat terbalas."
            ),

            ["sign.overtime"] = ("OVERTIME", "LEMBUR"),
        };

        public static string Get(string key)
        {
            if (Table.TryGetValue(key, out var pair))
                return IsIndonesian ? pair.id : pair.en;
            return key;
        }
    }
}
