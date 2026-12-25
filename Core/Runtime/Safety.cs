using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MinikFabrika.Core
{
    /// <summary>Kayıt kodlayıcı: "MF1 &lt;crc32&gt;\n&lt;json&gt;". A/B iki dosya; en yüksek seq'li sağlam olan okunur (Spec 1 §9).</summary>
    public static class SaveCodec
    {
        public static string Encode(Profile p)
        {
            var json = MiniJson.Serialize(p.ToJson());
            return $"MF1 {Crc32(json):x8}\n{json}";
        }

        public static Profile Decode(string text)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith("MF1 ")) return null;
            int nl = text.IndexOf('\n');
            if (nl < 0) return null;
            var head = text.Substring(4, nl - 4).Trim();
            var json = text.Substring(nl + 1);
            if (!uint.TryParse(head, System.Globalization.NumberStyles.HexNumber, null, out var crc) || crc != Crc32(json)) return null;
            try { return Profile.FromJson((Dictionary<string, object>)MiniJson.Parse(json)); }
            catch { return null; }
        }

        public static uint Crc32(string s)
        {
            uint crc = 0xFFFFFFFF;
            foreach (var b in Encoding.UTF8.GetBytes(s))
            {
                crc ^= b;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
            return ~crc;
        }

        public enum Source { A, B, Cloud, Fresh }

        /// <summary>A ve B'den sağlam ve en yeni olanı seçer; ikisi de bozuksa bulut; o da yoksa yeni profil.</summary>
        public static (Profile profile, Source source, bool recovered) Choose(string a, string b, string cloud)
        {
            var pa = Decode(a); var pb = Decode(b);
            bool broken = (!string.IsNullOrEmpty(a) && pa == null) || (!string.IsNullOrEmpty(b) && pb == null);
            if (pa != null && (pb == null || pa.Seq >= pb.Seq)) return (pa, Source.A, broken);
            if (pb != null) return (pb, Source.B, broken);
            var pc = Decode(cloud);
            if (pc != null) return (pc, Source.Cloud, broken);
            return (new Profile(), Source.Fresh, broken);
        }

        /// <summary>Bir sonraki yazımın hedefi: seq çiftse A, tekse B (son sağlam dosya hiç üzerine yazılmaz).</summary>
        public static string NextSlot(Profile p) => p.Seq % 2 == 0 ? "A" : "B";
    }

    /// <summary>
    /// Ebeveyn kapısı: yazıyla verilen sayı rakamla yazılır. Yanlışta yeni sayı; 3 yanlışta 30 sn bekleme.
    /// </summary>
    public sealed class ParentGate
    {
        private readonly Random _rng;
        private int _wrong;
        private double _lockedUntil;
        public int Number { get; private set; }

        public ParentGate(int seed = 0) { _rng = seed == 0 ? new Random() : new Random(seed); NewNumber(); }

        public void NewNumber() { Number = _rng.Next(21, 100); if (Number % 10 == 0) Number++; }

        public double LockSecondsLeft(double now) => Math.Max(0, _lockedUntil - now);

        public enum Answer { Ok, Wrong, Locked }

        public Answer Check(string input, double now)
        {
            if (now < _lockedUntil) return Answer.Locked;
            if (int.TryParse(input, out var n) && n == Number) { _wrong = 0; return Answer.Ok; }
            _wrong++;
            NewNumber();
            if (_wrong >= 3) { _wrong = 0; _lockedUntil = now + 30; return Answer.Locked; }
            return Answer.Wrong;
        }

        private static readonly string[] TrOnes = { "", "bir", "iki", "üç", "dört", "beş", "altı", "yedi", "sekiz", "dokuz" };
        private static readonly string[] TrTens = { "", "on", "yirmi", "otuz", "kırk", "elli", "altmış", "yetmiş", "seksen", "doksan" };
        private static readonly string[] EnOnes = { "", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine" };
        private static readonly string[] EnTens = { "", "ten", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety" };

        public static string Words(int n, string lang)
        {
            int t = n / 10, o = n % 10;
            if (lang == "tr") return (TrTens[t] + " " + TrOnes[o]).Trim();
            return o == 0 ? EnTens[t] : EnTens[t] + "-" + EnOnes[o];
        }
    }

    /// <summary>
    /// Paydos: yalnız ön planda oynanan süre sayılır; süre dolunca bölüm ortasında kesmez, bölüm bitince
    /// dinlenme başlar. Dinlenme bitiş zamanı duvar saatiyle saklanır ama en fazla rest_min kadar ileri olabilir
    /// (saat geri alınarak uzatılamaz, uygulama kapatılarak sıfırlanamaz).
    /// </summary>
    /// <summary>
    /// Ebeveyn şifresi (4 hane). Kelimeyle yazılan sayı kapısını okuyabilen çocuk paydosu atlamasın diye.
    /// Şifre düz saklanmaz: kurulum kimliğiyle tuzlanmış SHA-256. 3 yanlışta kilit (30 sn, 60 sn, 120 sn …).
    /// Unutulursa: iki basamaklı çarpma (ör. 37×24) ile sıfırlanır; 5–10 yaş bunu yapamaz.
    /// </summary>
    public sealed class ParentPinGate
    {
        public const int Length = 4;
        private int _fails, _lockLevel; private double _lockedUntil;
        public static string Hash(string pin, string salt)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var b = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes("mf-pin|" + salt + "|" + pin));
                return BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
            }
        }
        public static bool Valid(string pin) => pin != null && pin.Length == Length && pin.All(char.IsDigit) && pin.Distinct().Count() > 1;
        public double LockSecondsLeft(double now) => Math.Max(0, _lockedUntil - now);
        public ParentGate.Answer Check(Profile p, string typed, double now)
        {
            if (now < _lockedUntil) return ParentGate.Answer.Locked;
            if (Hash(typed ?? "", p.InstallId) == p.ParentPin) { _fails = 0; _lockLevel = 0; return ParentGate.Answer.Ok; }
            if (++_fails >= 3) { _fails = 0; _lockedUntil = now + 30 * Math.Pow(2, Math.Min(_lockLevel++, 4)); return ParentGate.Answer.Locked; }
            return ParentGate.Answer.Wrong;
        }
        /// <summary>Unutma sorusu: (a, b) iki basamaklı, cevap a×b.</summary>
        public static (int a, int b) ResetQuestion(Random r) => (r.Next(13, 50), r.Next(13, 50));
    }

    public static class BreakRules
    {
        public static void AddForeground(Profile p, double seconds) { if (seconds > 0 && seconds < 3600) p.PlayedSec += seconds; }

        /// <summary>
        /// 1.6.7 (testçi hatası): oyun süresi günler boyunca birikiyordu; dün 18 dk oynayan çocuk bugün 2 dk sonra paydos görüyordu.
        /// Oyun en az paydos süresi kadar (varsayılan 5 dk) kapalı kaldıysa ya da gün değiştiyse bu doğal bir aradır: sayaç sıfırlanır.
        /// Paydos ekranındayken süre işlemez. Her karede çağrılır.
        /// </summary>
        public static void Tick(Profile p, GameConfig cfg, long nowUnix, double seconds, int utcOffsetMin = 0)
        {
            if (p.LastActiveUnix > 0)
            {
                long gap = nowUnix - p.LastActiveUnix;
                bool newDay = (p.LastActiveUnix + utcOffsetMin * 60L) / 86400 != (nowUnix + utcOffsetMin * 60L) / 86400;
                if (gap >= Math.Max(60, cfg.RestMin * 60L) || newDay || gap < 0) p.PlayedSec = 0;
            }
            p.LastActiveUnix = nowUnix;
            if (p.RestUntilUnix > nowUnix) return;
            // arka plandan dönüşteki ilk kare, arka planda geçen süreyi tek seferde taşıyabilir: bir kare en fazla 1 sn sayılır
            AddForeground(p, Math.Min(seconds, 1.0));
        }

        public static bool Due(Profile p) => p.Settings.BreakEnabled && p.PlayedSec >= p.Settings.BreakMinutes * 60.0;

        /// <summary>Paydosa 2 dakika kaldı mı (uyarı bir kez gösterilir; bölüm ortasında kesilmez, sıradaki bölüm başlarken paydos olur).</summary>
        public static bool WarnNow(Profile p) => p.Settings.BreakEnabled && p.Settings.BreakMinutes > 3
            && p.PlayedSec >= p.Settings.BreakMinutes * 60.0 - 120 && p.PlayedSec < p.Settings.BreakMinutes * 60.0;

        public static void StartRest(Profile p, GameConfig cfg, long nowUnix)
        {
            p.RestUntilUnix = nowUnix + cfg.RestMin * 60L;
            p.PlayedSec = 0;
        }

        public static int RestSecondsLeft(Profile p, GameConfig cfg, long nowUnix)
        {
            if (p.RestUntilUnix <= 0) return 0;
            long left = p.RestUntilUnix - nowUnix;
            long cap = cfg.RestMin * 60L;
            if (left > cap) { p.RestUntilUnix = nowUnix + cap; left = cap; }
            if (left <= 0) { p.RestUntilUnix = 0; return 0; }
            return (int)left;
        }
    }

    /// <summary>Atölye yardımcıları (Spec 1 §8): kod alfabesi, isim indeksleri, sınır kontrolü.</summary>
    public static class Workshop
    {
        public const string CodeAlphabet = "BCDFGHJKLMNPQRSTVWXZ23456789";
        public const int Adjectives = 24, Nouns = 24;

        public static string NewCode(Random rng) => new string(Enumerable.Range(0, 6).Select(_ => CodeAlphabet[rng.Next(CodeAlphabet.Length)]).ToArray());

        public static string Display(string code) => code.Length == 6 ? $"FAB-{code.Substring(0, 3)}{code.Substring(3)}" : code;

        /// <summary>Kullanıcının yazdığını kanonik koda çevirir (boşluk, tire, FAB- öneki, küçük harf, 0→O hatası).</summary>
        public static string Normalize(string input)
        {
            var s = (input ?? "").ToUpperInvariant().Replace("FAB", "").Replace("-", "").Replace(" ", "");
            return s.Length == 6 && s.All(ch => CodeAlphabet.IndexOf(ch) >= 0) ? s : null;
        }

        public static int[] RandomName(Random rng) => new[] { rng.Next(Adjectives), rng.Next(Nouns), rng.Next(1, 100) };

        public static string NameText(int[] idx, Func<string, string> str)
            => $"{str($"name.adj.{idx[0]:00}")} {str($"name.noun.{idx[1]:00}")} {idx[2]}";

        public static List<string> Validate(Level lv, GameConfig cfg)
        {
            var errs = new List<string>();
            if (lv.W < 4 || lv.H < 4 || lv.W > 8 || lv.H > 8) errs.Add("grid");
            if (lv.Cells.Count(c => c.T == CellType.Wall) > cfg.MaxWalls) errs.Add("walls");
            if (lv.Cells.Count(c => CellType.IsMachine(c.T)) > cfg.MaxMachines) errs.Add("machines");
            if (!lv.Cells.Any(c => c.T == CellType.Source)) errs.Add("source");
            if (!lv.Cells.Any(c => c.T == CellType.Output)) errs.Add("output");
            if (lv.Order.Count == 0) errs.Add("order");
            return errs;
        }

        public static int Slots(Profile p, GameConfig cfg) => p.Club ? cfg.WorkshopClubSlots : cfg.WorkshopFreeSlots;
    }

    /// <summary>Metin tablosu: anahtar → metin; {ad} yer tutucuları doldurulur.</summary>
    public sealed class Strings
    {
        private readonly Dictionary<string, string> _map;
        public string Lang { get; }
        public Strings(string lang, string json)
        {
            Lang = lang;
            _map = ((Dictionary<string, object>)MiniJson.Parse(json)).ToDictionary(k => k.Key, k => k.Value as string ?? "");
        }
        public bool Has(string key) => _map.ContainsKey(key);
        public string this[string key] => _map.TryGetValue(key, out var v) ? v : key;
        public string F(string key, params (string name, object value)[] args)
        {
            var s = this[key];
            foreach (var (n, v) in args) s = s.Replace("{" + n + "}", Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture));
            return s;
        }
        /// <summary>"kırmızı top ×1": renk yoksa sıfat düşer.</summary>
        public string OrderItem(string shape, string color, int n)
        {
            var c = color == "none" || string.IsNullOrEmpty(color) ? "" : Has($"color.{color}.{shape}") ? this[$"color.{color}.{shape}"] : this["color." + color];   // cinsiyet/çekim (es, de, ar)
            var s = this["shape." + shape];
            var txt = System.Text.RegularExpressions.Regex.Replace(F("order.item", ("color", c), ("shape", s), ("n", n)), " {2,}", " ").Trim();
            return txt.Length > 0 ? char.ToUpper(txt[0], Lang == "tr" ? new System.Globalization.CultureInfo("tr-TR") : System.Globalization.CultureInfo.InvariantCulture) + txt.Substring(1) : txt;
        }
    }
}
