using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>Atölyede takılan bir parça: konum gövde biriminde (-1..1), boyut çarpanı, boya (null = boyanmamış).</summary>
    public sealed class DesignPart
    {
        public string K; public float X, Y, S = 1f; public string C;
        public DesignPart Clone() => new DesignPart { K = K, X = X, Y = Y, S = S, C = C };
        public Dictionary<string, object> ToJson() => new Dictionary<string, object>
        { ["k"] = K, ["x"] = (int)Math.Round(X * 100), ["y"] = (int)Math.Round(Y * 100), ["s"] = (int)Math.Round(S * 100), ["c"] = C ?? "" };
        public static DesignPart FromJson(Dictionary<string, object> j)
        {
            int I(string k, int d) => j.TryGetValue(k, out var v) && v != null ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : d;
            var c = j.TryGetValue("c", out var cv) ? cv as string : null;
            return new DesignPart { K = j.TryGetValue("k", out var kv) ? kv as string ?? "" : "", X = I("x", 0) / 100f, Y = I("y", 0) / 100f, S = I("s", 100) / 100f, C = string.IsNullOrEmpty(c) ? null : c };
        }
    }

    /// <summary>Çocuğun kendi tasarladığı oyuncak: gövde + renk + parçalar + seçtiği isim.</summary>
    public sealed class Design
    {
        public string Body = "top", Color = "red", Day = ""; public int Name; public bool Fav, Sold;
        /// <summary>1.6.5: gövde deseni ("" | nokta | cizgi | yildiz | kalp) ve canlanma hareketi ("" | zipla | don | salla | ucus).</summary>
        public string Pat = "", Mot = "";
        /// <summary>Çocuğun kendi yazdığı isim (boşsa hazır isim Name kullanılır). Yalnız cihazda kalır; analitiğe gönderilmez.</summary>
        public string Custom = "";
        public List<DesignPart> Parts = new List<DesignPart>();
        public Design Clone() => new Design { Body = Body, Color = Color, Pat = Pat, Mot = Mot, Day = Day, Name = Name, Custom = Custom, Fav = Fav, Sold = Sold, Parts = Parts.Select(p => p.Clone()).ToList() };
        public Dictionary<string, object> ToJson() => new Dictionary<string, object>
        { ["b"] = Body, ["c"] = Color, ["pt"] = Pat ?? "", ["mo"] = Mot ?? "", ["d"] = Day, ["n"] = Name, ["cn"] = Custom ?? "", ["f"] = Fav ? 1 : 0, ["s"] = Sold ? 1 : 0, ["p"] = Parts.Select(p => (object)p.ToJson()).ToList() };
        public static Design FromJson(Dictionary<string, object> j)
        {
            var d = new Design
            {
                Body = j.TryGetValue("b", out var b) ? b as string ?? "top" : "top",
                Color = j.TryGetValue("c", out var c) ? c as string ?? "red" : "red",
                Pat = j.TryGetValue("pt", out var pt) ? pt as string ?? "" : "",
                Mot = j.TryGetValue("mo", out var mo) ? mo as string ?? "" : "",
                Day = j.TryGetValue("d", out var dd) ? dd as string ?? "" : "",
                Name = j.TryGetValue("n", out var n) && n != null ? Convert.ToInt32(n, CultureInfo.InvariantCulture) : 0,
                Custom = j.TryGetValue("cn", out var cn) ? cn as string ?? "" : "",
                Fav = j.TryGetValue("f", out var f) && f != null && Convert.ToInt32(f, CultureInfo.InvariantCulture) != 0,
                Sold = j.TryGetValue("s", out var so) && so != null && Convert.ToInt32(so, CultureInfo.InvariantCulture) != 0,
            };
            if (j.TryGetValue("p", out var ps) && ps is List<object> pl)
                foreach (var o in pl) if (o is Dictionary<string, object> pd) d.Parts.Add(DesignPart.FromJson(pd));
            return d;
        }
    }

    /// <summary>
    /// Serbest Atölye kuralları: hata yok, süre yok. Gövdeler fabrikada ilerledikçe, parçalar jetonla açılır (gerçek para yok).
    /// Günün ilk tasarımı ve "Vida'nın fikri" küçük jeton ödülü verir.
    /// </summary>
    public static class Tasarim
    {
        public const int MaxParts = 12, MaxSaved = 30, FirstOfDayCoins = 10, IdeaCoins = 20, NameCount = 16;
        /// <summary>Bu oyuncu için parça sınırı (atölye 5. seviyede +3).</summary>
        public static int MaxPartsFor(Profile p) => MaxParts + (Kasaba.LevelOf(p, "atolye") >= 5 ? Kasaba.ExtraParts : 0);
        public static readonly string[] Bodies = { "top", "blok", "govde", "vagon" };
        public static readonly string[] Colors = { "red", "orange", "yellow", "green", "blue", "purple", "none" };
        /// <summary>Parçalar: anahtar, sanat yolu, boyanabilir mi, açma bedeli (0 = baştan açık).</summary>
        public static readonly (string key, string art, bool paint, int cost)[] Parts =
        {
            ("goz", "atolye/goz", false, 0), ("agiz", "atolye/agiz", false, 0), ("teker", "parts/teker", false, 0),
            ("yildiz", "atolye/yildiz", true, 0), ("kalp", "atolye/kalp", true, 0), ("burun", "atolye/burun", true, 0),
            ("sapka_parti", "dukkan/sapka_parti", false, 0), ("anten", "atolye/anten", true, 15),
            ("kanat", "atolye/kanat", true, 20), ("pervane", "atolye/pervane", true, 20), ("bayrak", "atolye/bayrak", true, 15),
            ("sapka_tac", "dukkan/sapka_tac", false, 30), ("sapka_fiyonk", "dukkan/sapka_fiyonk", false, 20),
            ("sapka_sihir", "dukkan/sapka_sihir", false, 30), ("sapka_cicek", "dukkan/sapka_cicek", false, 25), ("sapka_kep", "dukkan/sapka_kep", false, 20),
            // kasaba büyüdükçe gelen parçalar (jetonsuz; Kasaba.PartGates)
            ("gozluk", "atolye/gozluk", true, 0), ("kulak", "atolye/kulak", true, 0), ("kuyruk", "atolye/kuyruk", true, 0),
            // tema paketleri (gerçek parayla, ebeveyn satın alır): Packs
            ("dikenler", "atolye/dikenler", true, 0), ("yumurta", "atolye/yumurta", true, 0), ("kemik", "atolye/kemik", true, 0), ("yaprak", "atolye/yaprak", true, 0),
            ("kask", "atolye/kask", false, 0), ("alev", "atolye/alev", true, 0), ("uydu", "atolye/uydu", true, 0), ("gezegen", "atolye/gezegen", true, 0),
            ("boynuz", "atolye/boynuz", true, 0), ("pelerin", "atolye/pelerin", true, 0), ("asa", "atolye/asa", true, 0), ("peri_kanat", "atolye/peri_kanat", true, 0),
            ("yuzgec", "atolye/yuzgec", true, 0), ("dokunac", "atolye/dokunac", true, 0), ("baloncuk", "atolye/baloncuk", true, 0), ("periskop", "atolye/periskop", true, 0),
        };
        /// <summary>Teker yüksekliği: araba gövdesi alçak (alt kenarı -0,34), diğerleri gövdenin altına oturur.</summary>
        public static float WheelY(string body) => body == "govde" ? -0.5f : -0.85f;
        /// <summary>Tema paketleri: kimlik, gövde, 4 parça. Mağaza ürünü: minikfabrika.pack.&lt;kimlik&gt;; "Hepsi" paketi hepsini + reklamsızı açar.</summary>
        public static readonly (string id, string body, string[] parts)[] Packs =
        {
            ("dino", "dino", new[] { "dikenler", "yumurta", "kemik", "yaprak" }),
            ("uzay", "roket", new[] { "kask", "alev", "uydu", "gezegen" }),
            ("masal", "masal", new[] { "boynuz", "pelerin", "asa", "peri_kanat" }),
            ("deniz", "denizalti", new[] { "yuzgec", "dokunac", "baloncuk", "periskop" }),
        };
        public static string PackOfPart(string key) { foreach (var pk in Packs) if (Array.IndexOf(pk.parts, key) >= 0) return pk.id; return null; }
        public static string PackOfBody(string body) { foreach (var pk in Packs) if (pk.body == body) return pk.id; return null; }
        /// <summary>Çocuğun yazdığı ismi temizle: yalnız harf/rakam/boşluk, en çok 12 karakter. Uygun değilse boş döner.</summary>
        public static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (var ch in raw.Trim()) { if (char.IsLetterOrDigit(ch) || (ch == ' ' && sb.Length > 0 && sb[sb.Length - 1] != ' ')) sb.Append(ch); if (sb.Length >= 12) break; }
            var t = sb.ToString().Trim();
            return t.Any(char.IsLetter) ? t : "";
        }
        /// <summary>Sahip olunmayan paket gövdesi/parçası tasarımdan çıkarılır (tadımlık bitince). Değiştiyse true.</summary>
        public static bool Sanitize(Profile p, Design d)
        {
            bool ch = false;
            if (!PackOwned(p, PackOfBody(d.Body))) { d.Body = "top"; ch = true; }
            if (d.Parts.RemoveAll(x => !PackOwned(p, PackOfPart(x.K))) > 0) ch = true;
            return ch;
        }
        public static bool PackOwned(Profile p, string id) => id == null || p.Packs.Contains(id) || (p.TrialActive != null && p.TrialActive == id);   // tadımlık: tek tasarımlık
        /// <summary>Paket satın alındı (ya da "Hepsi" paketi).</summary>
        public static void GrantPack(Profile p, string id)
        {
            if (id == "all") { foreach (var pk in Packs) p.Packs.Add(pk.id); p.Full = true; return; }
            p.Packs.Add(id);
        }
        /// <summary>Paketin vitrin/ön izleme tasarımı.</summary>
        public static Design PackPreview(string id)
        {
            var d = new Design();
            switch (id)
            {
                case "dino": d.Body = "dino"; d.Color = "green"; d.Parts.Add(new DesignPart { K = "dikenler", X = 0, Y = 0.85f, S = 1f, C = "orange" }); d.Parts.Add(new DesignPart { K = "yumurta", X = -0.75f, Y = -0.6f, S = 0.55f, C = "yellow" }); break;
                case "uzay": d.Body = "roket"; d.Color = "red"; d.Parts.Add(new DesignPart { K = "alev", X = 0, Y = -1.05f, S = 0.8f, C = "orange" }); d.Parts.Add(new DesignPart { K = "gezegen", X = 0.75f, Y = 0.7f, S = 0.55f, C = "purple" }); break;
                case "masal": d.Body = "masal"; d.Color = "purple"; d.Parts.Add(new DesignPart { K = "boynuz", X = 0, Y = 0.95f, S = 0.7f, C = "yellow" }); d.Parts.Add(new DesignPart { K = "asa", X = 0.8f, Y = -0.25f, S = 0.65f, C = "yellow" }); break;
                default: d.Body = "denizalti"; d.Color = "yellow"; d.Parts.Add(new DesignPart { K = "periskop", X = -0.25f, Y = 0.9f, S = 0.75f, C = "blue" }); d.Parts.Add(new DesignPart { K = "baloncuk", X = 0.75f, Y = 0.65f, S = 0.6f }); break;
            }
            d.Parts.Add(new DesignPart { K = "goz", X = 0, Y = id == "deniz" ? 0.0f : 0.15f, S = 0.8f });
            d.Parts.Add(new DesignPart { K = "agiz", X = 0, Y = id == "deniz" ? -0.35f : -0.3f, S = 0.55f });
            return d;
        }
        public static bool Paintable(string key) => Parts.Any(p => p.key == key && p.paint);
        public static string ArtOf(string key) => Parts.FirstOrDefault(p => p.key == key).art ?? "atolye/yildiz";
        public static int CostOf(string key) => Parts.FirstOrDefault(p => p.key == key).cost;
        public static bool PartOpen(Profile p, string key) => PackOwned(p, PackOfPart(key)) && Kasaba.PartGateOpen(p, key) && (CostOf(key) == 0 || p.SeenIntros.Contains("atl2.part:" + key));
        /// <summary>Gövdeler fabrikayla açılır: araba gövdesi birleştiriciyle (1. kat 11. bölüm), vagon 3. katta.</summary>
        public static string BodyUnlockLevel(string body) => body == "govde" ? "k1_011" : body == "vagon" ? "k3_009" : null;
        public static bool BodyOpen(Profile p, string body)
        {
            if (!PackOwned(p, PackOfBody(body))) return false;
            var lv = BodyUnlockLevel(body);
            return lv == null || (p.Levels.TryGetValue(lv, out var pr) && pr.Stars > 0);
        }
        /// <summary>Parça satın al: yeterli jeton varsa düşer ve kalıcı açılır.</summary>
        public static bool Buy(Profile p, string key)
        {
            int c = CostOf(key);
            if (PartOpen(p, key) || p.Coins < c) return false;
            p.Coins -= c; p.SeenIntros.Add("atl2.part:" + key); return true;
        }

        /// <summary>Vida'nın günlük fikri (tarihten belirlenir): renk + gövde + parça.</summary>
        public static (string body, string color, string part) Idea(Profile p, DateTime now)
        {
            int seed = now.Year * 400 + now.DayOfYear;
            var bodies = Bodies.Where(b => BodyOpen(p, b) && b != "vagon").ToArray();
            var parts = new[] { "kanat", "sapka_parti", "anten", "yildiz", "kalp", "pervane", "teker", "goz" };
            var cols = Colors.Take(6).ToArray();
            return (bodies[seed % bodies.Length], cols[(seed / 3) % cols.Length], parts[(seed / 7) % parts.Length]);
        }
        public static bool Matches(Design d, (string body, string color, string part) idea) =>
            d.Body == idea.body && d.Color == idea.color && d.Parts.Any(x => x.K == idea.part);
        /// <summary>1.6.5: fikrin kaç parçası tuttu (gövde, renk, parça: 0–3).</summary>
        public static int IdeaScore(Design d, (string body, string color, string part) idea) =>
            (d.Body == idea.body ? 1 : 0) + (d.Color == idea.color ? 1 : 0) + (d.Parts.Any(x => x.K == idea.part) ? 1 : 0);
        /// <summary>1.6.5: fikre çok yaklaştı (3'te 2) ama tam değil: günde bir kez yarım ödül. Tam fikir ödülü yine alınabilir.</summary>
        public static int IdeaHalf(Profile p, Design d, DateTime now)
        {
            string day = now.ToString("yyyy-MM-dd");
            if (p.SeenIntros.Contains("atl2.idea:" + day) || p.SeenIntros.Contains("atl2.ideahalf:" + day)) return 0;
            if (IdeaScore(d, Idea(p, now)) != 2) return 0;
            p.SeenIntros.Add("atl2.ideahalf:" + day); p.Coins += IdeaCoins / 2; return IdeaCoins / 2;
        }

        /// <summary>Tasarım üretildi: rafa eklenir (en yeni başta). Ödüller: günün ilk tasarımı +10, fikir +20 (günde bir).</summary>
        public static (int coins, bool first, bool idea) Save(Profile p, Design d, DateTime now)
        {
            string day = now.ToString("yyyy-MM-dd");
            d.Day = day;
            var keep = d.Clone(); keep.Fav = false;
            p.Designs.Insert(0, keep); p.DesignsMade = Math.Max(p.DesignsMade, p.Designs.Count - 1) + 1;
            // raf dolunca en eski favori olmayan gider (vitrindekiler korunur)
            while (p.Designs.Count > MaxSaved) { int i = p.Designs.FindLastIndex(x => !x.Fav); p.Designs.RemoveAt(i < 0 ? p.Designs.Count - 1 : i); }
            int coins = 0; bool first = false, idea = false;
            if (!p.SeenIntros.Contains("atl2.first:" + day)) { p.SeenIntros.Add("atl2.first:" + day); coins += FirstOfDayCoins; first = true; }
            if (Matches(d, Idea(p, now)) && !p.SeenIntros.Contains("atl2.idea:" + day)) { p.SeenIntros.Add("atl2.idea:" + day); coins += IdeaCoins; idea = true; p.IdeasDone++; }
            p.Coins += coins;
            return (coins, first, idea);
        }

        // ---------------- dükkândan tasarım siparişi ----------------
        public const int OrderCoins = 30;
        public static readonly string[] OrderParts = { "kanat", "teker", "sapka_parti", "anten", "yildiz", "kalp", "pervane", "bayrak", "gozluk", "kulak", "kuyruk" };
        public static (string cust, string color, string part)? Order(Profile p)
        {
            var a = (p.DesignOrder ?? "").Split('|');
            if ((a.Length != 3 && a.Length != 4) || a[0] == "") return null;   // 4. alan: paket siparişinin geldiği dükkân günü
            return (a[0], a[1], a[2]);
        }
        /// <summary>Dükkân günü bitince (2. günden sonra, tek günlerde) bekleyen sipariş yoksa yeni sipariş gelir. İstenen parça açık olmalı.</summary>
        public static bool MaybeNewOrder(Profile p, int day, string customer, Random r)
        {
            DropImpossibleOrder(p);
            // paket siparişi 3 gün yapılmadıysa (çocuk denemek istemiyor) yerini normal siparişe bırakır
            if (OrderPack(p) != null && !PackOwned(p, OrderPack(p)) && p.TrialActive == null && day - OrderDay(p) >= PackOrderDays) p.DesignOrder = "";
            if (Order(p) != null || day < 2) return false;   // 1.6: 2. günden itibaren her gün bir sipariş (yapmak çocuğun seçimi)
            // 1.6.2: ara sıra (4 siparişte bir) müşteri tema paketinden parça ister; paket bir kez ücretsiz denenir (baskı yok, en çok paket sayısı kadar)
            if (p.OrdersDone % PackOrderEvery == PackOrderEvery - 2)
                foreach (var pk in Packs)
                    if (Bag.CanTry(p, pk.id) && !p.SeenIntros.Contains("packorder:" + pk.id))
                    {
                        p.SeenIntros.Add("packorder:" + pk.id);   // her paket için en çok bir kez istenir
                        p.DesignOrder = customer + "|" + Colors[r.Next(6)] + "|" + pk.parts[r.Next(pk.parts.Length)] + "|" + day; return true;
                    }
            var parts = OrderParts.Where(k => PartOpen(p, k)).ToArray();
            if (parts.Length == 0) return false;
            p.DesignOrder = customer + "|" + Colors[r.Next(6)] + "|" + parts[r.Next(parts.Length)];
            return true;
        }
        public const int PackOrderEvery = 4, PackOrderDays = 3;
        public static int OrderDay(Profile p) { var a = (p.DesignOrder ?? "").Split('|'); return a.Length == 4 && int.TryParse(a[3], out var d) ? d : 0; }
        /// <summary>Siparişin istediği parça bir tema paketindense o paket (yoksa null).</summary>
        public static string OrderPack(Profile p) { var o = Order(p); return o == null ? null : PackOfPart(o.Value.part); }
        /// <summary>Paket parçalı sipariş hâlâ yapılabilir mi: paket alınmış, deneme sürüyor ya da deneme hakkı duruyor.</summary>
        public static bool OrderPossible(Profile p)
        {
            var pk = OrderPack(p);
            return pk == null || PackOwned(p, pk) || Bag.CanTry(p, pk);
        }
        /// <summary>Deneme hakkı başka oyuncağa harcandıysa paket siparişi düşer (çocuk yapılamayan siparişte takılmaz).</summary>
        public static bool DropImpossibleOrder(Profile p)
        {
            if (Order(p) == null || OrderPossible(p)) return false;
            p.DesignOrder = ""; return true;
        }
        public static bool OrderMatches(Design d, (string cust, string color, string part) o) =>
            d.Color == o.color && d.Parts.Any(x => x.K == o.part);
        /// <summary>Tasarım siparişe uyuyorsa teslim: jeton ödülü, sipariş kapanır.</summary>
        public static bool Deliver(Profile p, Design d)
        {
            var o = Order(p);
            if (o == null || !OrderMatches(d, o.Value)) return false;
            p.DesignOrder = ""; p.OrdersDone++; p.Coins += OrderCoins;
            return true;
        }

        /// <summary>Sürpriz tasarım (ilham): açık gövde/parçalardan rastgele, yerleri güzel duran noktalara.</summary>
        public static Design Surprise(Profile p, Random r)
        {
            var bodies = Bodies.Where(b => BodyOpen(p, b)).ToArray();
            var d = new Design { Body = bodies[r.Next(bodies.Length)], Color = Colors[r.Next(6)], Name = r.Next(NameCount) };
            var open = Parts.Where(x => PartOpen(p, x.key)).Select(x => x.key).ToList();
            d.Parts.Add(new DesignPart { K = "goz", X = 0, Y = 0.15f, S = 0.9f });
            if (r.Next(2) == 0) d.Parts.Add(new DesignPart { K = "agiz", X = 0, Y = -0.3f, S = 0.6f });
            var hats = open.Where(k => k.StartsWith("sapka") || k == "anten" || k == "pervane").ToList();
            if (hats.Count > 0) d.Parts.Add(new DesignPart { K = hats[r.Next(hats.Count)], X = 0, Y = 0.85f, S = 1f, C = Colors[r.Next(6)] });
            if (open.Contains("kanat") && r.Next(2) == 0) { d.Parts.Add(new DesignPart { K = "kanat", X = -0.85f, Y = 0.1f, C = Colors[r.Next(6)] }); d.Parts.Add(new DesignPart { K = "kanat", X = 0.85f, Y = 0.1f, C = d.Parts[d.Parts.Count - 1].C }); }
            else if (d.Body != "vagon") { d.Parts.Add(new DesignPart { K = "teker", X = -0.5f, Y = WheelY(d.Body), S = 0.8f }); d.Parts.Add(new DesignPart { K = "teker", X = 0.5f, Y = WheelY(d.Body), S = 0.8f }); }
            var stick = open.Where(k => k == "yildiz" || k == "kalp").ToList();
            if (stick.Count > 0 && r.Next(2) == 0) d.Parts.Add(new DesignPart { K = stick[r.Next(stick.Count)], X = 0.55f, Y = 0.55f, S = 0.5f, C = Colors[r.Next(6)] });
            return d;
        }
    }
}
