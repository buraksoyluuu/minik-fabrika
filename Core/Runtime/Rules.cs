using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace MinikFabrika.Core
{
    /// <summary>Uzaktan ayarlanabilir değerler (Spec 2 §4). Varsayılanlar burada; Apply() JSON ile ezer.</summary>
    public sealed class GameConfig
    {
        public int TickMs = 400;
        public int HintAfterFails = 2;
        public int JoinerWaitTicks = 3, StallTicks = 12, LoopRepeat = 3;
        public int CoinBase = 10, CoinPerStar = 5;
        public int BreakDefaultMin = 20, RestMin = 5;
        public int WorkshopFreeSlots = 3, WorkshopClubSlots = 30, WorkshopPublishDaily = 10;
        public int MaxWalls = 6, MaxMachines = 8;
        /// <summary>Ücretsiz bölüm sayısı; sonrası tam sürüm ister.</summary>
        public bool InterOn = false;   // 1.6.6 CEO kararı: ara reklam yok (Remote Config: inter_on = 1 ile açılır)
        public int FreeLevels = 24;   // v0.9.2: Kat 1 (20) + Kat 2nin ilk 4 bölümü bedava; gerisi "Tam Fabrika" (Remote Config: free_levels)
        public int ReportHideThreshold = 3;
        public bool Rewarded13Plus = true;
        public int RewardedDaily = 5;
        public string MinSupportedVersion = "0.0.0", RecommendedVersion = "0.0.0";
        /// <summary>
        /// Canlı reklam anahtarı (Remote Config: ads_live_upto, platforma özel ads_live_upto_android / ads_live_upto_ios).
        /// Boş = her yerde test reklamı. "1.6.2" = sürümü 1.6.2 ve altı olan kurulumlar gerçek reklam görür; daha yeni
        /// (henüz testteki) sürümler test reklamında kalır: test edenler kendi gerçek reklamına dokunmaz.
        /// </summary>
        public string AdsLiveUpTo = "";
        /// <summary>Uzaktan kapatma: ads_live_upto = "off" → derlemede canlı olsa bile test reklamı (acil durum anahtarı).</summary>
        public bool AdsForcedOff => AdsLiveUpTo == "off";
        public bool AdsLiveFor(string appVersion) => !string.IsNullOrEmpty(AdsLiveUpTo) && !AdsForcedOff && CompareVersions(appVersion, AdsLiveUpTo) <= 0;

        public static GameConfig Default => new GameConfig();

        public SimConfig Sim => new SimConfig { JoinerWaitTicks = JoinerWaitTicks, StallTicks = StallTicks, LoopRepeat = LoopRepeat };

        public void Apply(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var d = MiniJson.Parse(json) as Dictionary<string, object>;
            if (d == null) return;
            int I(string k, int cur) => d.TryGetValue(k, out var v) && v != null ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : cur;
            TickMs = I("tick_ms", TickMs);
            HintAfterFails = I("hint_after_fails", HintAfterFails);
            AdRewards.InterGapSec = Math.Max(240, I("ad_gap_sec", AdRewards.InterGapSec));   // alt sınır (1.6.5): 4 dakikadan sık reklam yok
            AdRewards.InterFirstSec = Math.Max(240, I("ad_first_sec", AdRewards.InterFirstSec));
            AdRewards.InterMax = Math.Min(20, I("ad_max_day", AdRewards.InterMax));
            AdRewards.InterMaxYoung = Math.Min(10, I("ad_max_day_young", AdRewards.InterMaxYoung));
            JoinerWaitTicks = I("joiner_wait_ticks", JoinerWaitTicks);
            StallTicks = I("stall_ticks", StallTicks);
            LoopRepeat = I("loop_repeat", LoopRepeat);
            CoinBase = I("coin_base", CoinBase);
            CoinPerStar = I("coin_per_star", CoinPerStar);
            BreakDefaultMin = I("break_default_min", BreakDefaultMin);
            RestMin = I("rest_min", RestMin);
            WorkshopFreeSlots = I("workshop_free_slots", WorkshopFreeSlots);
            WorkshopClubSlots = I("workshop_club_slots", WorkshopClubSlots);
            WorkshopPublishDaily = I("workshop_publish_daily", WorkshopPublishDaily);
            MaxWalls = I("max_walls", MaxWalls);
            FreeLevels = I("free_levels", FreeLevels);
            InterOn = I("inter_on", InterOn ? 1 : 0) == 1;
            MaxMachines = I("max_machines", MaxMachines);
            ReportHideThreshold = I("report_hide_threshold", ReportHideThreshold);
            RewardedDaily = I("rewarded_daily", RewardedDaily);
            if (d.TryGetValue("rewarded_13plus", out var r) && r is bool b) Rewarded13Plus = b;
            if (d.TryGetValue("ads_live_upto", out var al)) AdsLiveUpTo = al as string ?? "";
            if (d.TryGetValue("min_supported_version", out var mv) && mv is string ms) MinSupportedVersion = ms;
            if (d.TryGetValue("recommended_version", out var rv) && rv is string rs) RecommendedVersion = rs;
        }

        /// <summary>"1.2.3" karşılaştırması. a &lt; b ise -1.</summary>
        public static int CompareVersions(string a, string b)
        {
            int[] P(string s) => (s ?? "0").Split('.').Select(x => int.TryParse(x, out var n) ? n : 0).Concat(new[] { 0, 0, 0 }).Take(3).ToArray();
            var x1 = P(a); var y1 = P(b);
            for (int i = 0; i < 3; i++) if (x1[i] != y1[i]) return x1[i] < y1[i] ? -1 : 1;
            return 0;
        }
    }

    public enum AgeBand { Unset, Age5to8, Age9to12, Age13Plus }
    public enum PlayMode { Apprentice, Engineer, Master }

    public static class Ages
    {
        public static AgeBand FromAge(int age) => age >= 13 ? AgeBand.Age13Plus : age >= 9 ? AgeBand.Age9to12 : AgeBand.Age5to8;
        public static PlayMode Mode(AgeBand b) => b == AgeBand.Age5to8 ? PlayMode.Apprentice : b == AgeBand.Age13Plus ? PlayMode.Master : PlayMode.Engineer;
        public static bool IsChild(AgeBand b) => b != AgeBand.Age13Plus;
        public static string Key(AgeBand b) => b == AgeBand.Age5to8 ? "5-8" : b == AgeBand.Age9to12 ? "9-12" : b == AgeBand.Age13Plus ? "13+" : "";
        public static AgeBand Parse(string s) => s == "5-8" ? AgeBand.Age5to8 : s == "9-12" ? AgeBand.Age9to12 : s == "13+" ? AgeBand.Age13Plus : AgeBand.Unset;
    }

    /// <summary>Yıldız, jeton, ipucu ve Çırak kuralları (Spec 2, Sistem panosu).</summary>
    public static class Rules
    {
        /// <summary>1★ sipariş tamam, 2★ parça ≤ par, 3★ parça ≤ par ve ilk Başlat'ta başarı.</summary>
        /// <summary>1★ bitirdi, 2★ az parçayla, 3★ az parçayla + en çok 2 deneme. Küçükler (≤6 yaş): deneme sayısı sayılmaz.</summary>
        public static int Stars(int piecesUsed, int par, int runs, bool little = false)
        {
            int s = 1;
            if (piecesUsed <= par) s++;
            if (piecesUsed <= par && (little || runs <= 2)) s++;
            return s;
        }

        /// <summary>İlk bitirişte taban + yıldız başına; tekrarda yalnız yeni kazanılan yıldızlar.</summary>
        public static int Coins(GameConfig cfg, int oldStars, int newStars)
        {
            if (newStars <= oldStars) return 0;
            int gained = cfg.CoinPerStar * (newStars - oldStars);
            if (oldStars == 0) gained += cfg.CoinBase;
            return gained;
        }

        public static bool HintAvailable(GameConfig cfg, PlayMode mode, int failedRuns)
            => mode == PlayMode.Apprentice ? failedRuns >= 1 : failedRuns >= cfg.HintAfterFails;

        /// <summary>Çözüm sırasında, oyuncunun yerleşiminde eksik ya da yanlış olan ilk hücre.</summary>
        public static Pos? HintCell(Level lv, IList<Cell> placements)
        {
            foreach (var s in lv.StartSolution.Concat(lv.Solution))
            {
                var have = placements.FirstOrDefault(p => p.X == s.X && p.Y == s.Y);
                if (have == null || !have.SameShapeAs(s)) return s.P;
            }
            foreach (var p in placements)
                if (!lv.Solution.Any(s => s.X == p.X && s.Y == p.Y) && !lv.StartSolution.Any(s => s.X == p.X && s.Y == p.Y)) return p.P;
            return null;
        }

        /// <summary>Çözümdeki ilk eksik/yanlış kare (fazladan konmuş parçaları saymaz).</summary>
        public static Pos? MissingCell(Level lv, IList<Cell> placements)
        {
            foreach (var s in lv.StartSolution.Concat(lv.Solution))
            {
                var have = placements.FirstOrDefault(p => p.X == s.X && p.Y == s.Y);
                if (have == null || !have.SameShapeAs(s)) return s.P;
            }
            return null;
        }

        /// <summary>Çırak modunda hazır gelen (kilitli) çözüm parçaları.</summary>
        public static List<Cell> Prefill(Level lv, PlayMode mode)
        {
            if (mode != PlayMode.Apprentice) return new List<Cell>();
            return lv.Solution.Where(s => lv.Prefill.Any(p => p.X == s.X && p.Y == s.Y)).Select(s => s.Clone()).ToList();
        }

        /// <summary>Bölüm tam sürüm gerektiriyor mu.</summary>
        public static bool NeedsFull(GameConfig cfg, Profile p, int levelNumber) => !p.HasFull && levelNumber > cfg.FreeLevels;

        public static int UstaTarget(Level lv) => lv.UstaPar > 0 ? lv.UstaPar : lv.Par;
    }
}
