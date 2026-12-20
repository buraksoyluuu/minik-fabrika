using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Planlama + çalıştırma. Çocuk için üç temel hareket:
    ///  • Parmakla yol çiz: boş karelerde sürükle → bantlar ve dönüşlerde köşeler kendiliğinden yerleşir.
    ///  • Dokun: bant 90° döner; köşe, beslendiği yöne göre iki doğru seçenek arasında geçer.
    ///  • Başlat: parçalar akar, her adım bir nota çalar (müzikli fabrika); başarıda tahtada kutlama.
    /// Başlatmadan önce "hayalet yol" parçanın nereye gideceğini gösterir (Usta modunda kapalı).
    /// Vida rehber çubuğunda konuşur; ekrandaki her cümle sesli okunur.
    /// </summary>
    public sealed class PlanScreen : UiScreen
    {
        private readonly int _n;
        private Level _lv;
        private BoardView _board;
        private readonly List<Cell> _placed = new List<Cell>();
        private List<Cell> _prefill = new List<Cell>();
        private List<Cell> _start = new List<Cell>();
        private readonly Stack<string> _undo = new Stack<string>();
        private string _selected = CellType.Belt;
        private Text _piecesText, _guideText;
        private Image _guideVida;
        private RectTransform _tray, _sheet;
        private Button _startBtn;
        private Coroutine _run;
        private Simulation _sim;
        private Image _ghost;
        private Cell _dragging;
        private bool _readySaid, _userActed;

        // çizim
        private bool _drawing;
        private Pos _drawLast;
        private char? _drawInDir;   // son hücreye giriş yönü (hareket yönü)
        private bool _drawLastIsMine;

        // Atölye (serbest kurma) ve sürpriz sipariş aynı ekranı kullanır
        private readonly bool _ws;
        private readonly Level _custom;
        private bool IsSurprise => _custom != null && !_ws;
        private bool _drawFromMachine;               // çizim şu an oyuncunun makinesinden geçiyor
        private readonly List<string> _made = new List<string>();
        // atölye görevi (null = serbest atölye); rehberli: parlayan kareye dokununca doğru parça kendiliğinden gelir
        private Atolye.Mission _mission;
        private int _wsFails;
        private bool Guided => _mission != null && (Atolye.MissionNo(_mission) == 1 || _wsFails >= 2 || Mode == PlayMode.Apprentice);

        public PlanScreen(int levelNumber) { _n = levelNumber; }
        private PlanScreen(int n, Level custom, bool ws) { _n = n; _custom = custom; _ws = ws; }
        public static PlanScreen Workshop() => new PlanScreen(0, null, true);
        public static PlanScreen Surprise(int afterLevel, Level lv) => new PlanScreen(afterLevel, lv, false);

        private PlayMode Mode => App.Profile.Mode;
        private LevelProgress Prog => App.Profile.P(_lv.Id);
        public static int QaJunk;
        private bool _resumeAsked;
        private bool _together, _startedOnce; private Image _cellHand; private Pos? _handAt;
        private int TogetherAfter => App.Profile.Little ? 3 : Older ? 4 : 3;   // 1.6.5: kayıtta bölüm 10'da 50 sn takıldı; Vida daha erken yardıma gelir
        private bool Older => App.Profile.KidAge >= 9;
        private Transform _hintBtn;
        // 1.6.2 usta hedefi: 7+ yaş çocuk rehberi kapatıp ("Kendim yapacağım") ilk denemede 3 yıldızla bitirirse "Usta işi"
        private bool _solo, _hintUsed; private Button _soloBtn;
        private bool AutoGuide => !_ws && (_n <= 3 || Mode == PlayMode.Apprentice);
        private bool MasterEligible => !_ws && !IsSurprise && App.Profile.KidAge >= 7;
        private float _idle; private bool _pathOk, _idleHelped;

        /// <summary>Hiçbir şey yapmadan beklerse (5–8 yaş 10 sn, 9–13 yaş 20 sn) Vida eksik kareyi elle gösterir — bir kez.</summary>
        public override void Tick()
        {
            if (!Closed) RobotTick();
            if (Closed || Running || _pathOk || _idleHelped || _sheet != null || _ws && _mission == null) return;
            _idle += Time.unscaledDeltaTime;
            if (_idle < (Older ? 20f : 10f)) return;
            var cell = Rules.HintCell(_lv, AllPlaced);
            if (!cell.HasValue) return;
            _idleHelped = true;
            Analytics.Track("idle_hint", ("id", _lv.Id));
            _board.ShowPointer(cell); CellHand(cell);
            var want = _lv.Solution.Concat(_lv.StartSolution).FirstOrDefault(c => c.P == cell.Value);
            _guideVida.sprite = Art.Vida("idle");
            if (want != null) Guide(null, true, Loc.F("tut.apprentice", ("piece", Loc.T("machine." + want.T).ToLowerInvariant())));
        }

        /// <summary>Rehberli modlarda çözüm dışındaki fazladan parçaları sessizce toplar (çocuk "dokununca dönen" bir banda takılmasın).</summary>
        private bool TrimExtras()
        {
            var sol = _lv.Solution.Concat(_lv.StartSolution).ToList();
            var extra = _placed.Where(c => !sol.Any(x => x.P == c.P)).ToList();
            if (extra.Count == 0) return false;
            PushUndo(); foreach (var e in extra) _placed.Remove(e);
            Audio.Play("piece_return", 0.6f); SaveDraft();
            return true;
        }

        /// <summary>Çözümde olmayan (yanlış yere konmuş) oyuncu parçaları.</summary>
        private List<Cell> WrongPieces(string kind) => _placed.Where(c => (kind == null || c.T == kind)
            && !_lv.Solution.Concat(_lv.StartSolution).Any(x => x.P == c.P && x.T == c.T)).ToList();

        /// <summary>Parça bitti ama yanlış yerlerde aynı parçadan var: Vida onları toplayıp tepsiye geri koyar (çocuk takılmasın).</summary>
        private bool Rescue(string kind)
        {
            if (_ws || (!_startedOnce && Prog.FailedRunsSinceWin == 0)) return false;   // önce kendi denesin: hiç başlatmadan Vida düzeltmesin
            var wrong = WrongPieces(kind);
            if (wrong.Count == 0) return false;
            PushUndo();
            foreach (var w in wrong) _placed.Remove(w);
            Audio.Play("piece_return"); Haptic.Medium();
            _guideVida.sprite = Art.Vida("mutlu");
            Guide("plan.rescue", true);
            Analytics.Track("rescue", ("id", _lv.Id), ("n", wrong.Count));
            SaveDraft(); RefreshAll();
            foreach (var w in wrong) _board.PulseCell(w.P);
            return true;
        }

        /// <summary>Çok denedi: "Birlikte yapalım" — yanlış parçalar toplanır, her dokunuşta doğru parça doğru kareye konur.</summary>
        private void EnterTogether()
        {
            if (_ws || _together) return;
            _together = true;
            var wrong = WrongPieces(null);
            if (wrong.Count > 0) { PushUndo(); foreach (var w in wrong) _placed.Remove(w); SaveDraft(); }
            _guideVida.sprite = Art.Vida("mutlu");
            Guide("plan.together", true);
            Analytics.Track("together", ("id", _lv.Id), ("fails", Prog.FailedRunsSinceWin));
            RefreshAll();
        }

        /// <summary>Takılan çocuğa işaret halkasının üstünde zıplayan el.</summary>
        private void CellHand(Pos? p)
        {
            if (_handAt == p && _cellHand != null) return;
            if (_cellHand != null) UnityEngine.Object.Destroy(_cellHand.gameObject);
            _cellHand = null; _handAt = p;
            if (!p.HasValue) return;
            var rt = _board.CellRt(p.Value);
            if (rt == null) return;
            // ekran kökünde (alttaki satırların karoları eli örtmesin), karenin hemen altında yukarıyı gösterir
            float sz = 72 * K;
            _cellHand = Coach.HandAt(Root, sz);
            var hr = (RectTransform)_cellHand.transform;
            hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f);
            hr.position = rt.position;
            var basePos = hr.anchoredPosition + new Vector2(sz * 0.15f, -rt.rect.height * 0.25f);
            hr.anchoredPosition = basePos; hr.SetAsLastSibling();
            Coach.Bob(hr, basePos, sz * 0.18f);
            // tahta yakınlaşma animasyonu bitince yeniden hizala
            var at = p.Value;
            Fx.To(_cellHand, 0.45f, Ease.Linear, _ => { }, () =>
            {
                if (_cellHand == null || hr == null || _handAt != at) return;
                var t2 = _board.CellRt(at); if (t2 == null) return;
                Fx.Kill(hr); hr.position = t2.position;
                var b2 = hr.anchoredPosition + new Vector2(sz * 0.15f, -t2.rect.height * 0.25f);
                hr.anchoredPosition = b2; Coach.Bob(hr, b2, sz * 0.18f);
            }, 0, "realign");
        }
        private float K => App.K;

        public override void Build(RectTransform root)
        {
            if (_ws)
            {
                _mission = Atolye.Current(App.Profile);
                if (_mission != null) { App.Profile.WorkshopA = _mission.A; App.Profile.WorkshopB = _mission.B; _lv = Atolye.BuildMission(_mission); _lv.Id = Atolye.Id + "_" + _mission.Id; }
                else _lv = Atolye.Build(App.Profile.WorkshopA, App.Profile.WorkshopB);
            }
            else _lv = _custom ?? App.Level(_n);
            if (_lv == null) { States.Show(App, "level_error", () => App.Nav.Show(new PlanScreen(Math.Min(_n + 1, Catalog.TotalLevels)))); return; }
            Audio.Track("music_planlama_loop");
            Ui.Panel(root, "Bg", _ws ? Theme.SkyLight : IsSurprise ? Theme.Hex("FFF3CC") : Theme.Cream);
            float k = K, x0 = App.PadX, w = 390 * k, H = App.Height;
            bool wide = App.Width - 390 * k > 120 * k;   // tablet: tahta tüm genişliği kullanır

            // Üst: geri + bölüm adı
            var top = Ui.HStack(root, 14 * k, 0, TextAnchor.MiddleLeft);
            top.Place(x0 + 16 * k, 12 * k, w - 32 * k, 52 * k);
            Ui.IconButton(top, Art.Icon("back"), Loc.T("common.back_factory"), () => { CancelRun(); App.GoHome(); }, 52 * k);
            var title = Ui.Label(top, _ws ? (_mission != null ? Loc.F("atl.mission_n", ("n", Atolye.MissionNo(_mission)), ("m", Atolye.Missions.Length)) : Loc.T("atl.title")) : IsSurprise ? Loc.T("sur.title") : Loc.F("factory.level_n", ("n", Catalog.Display(_n))), (int)(28 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            Ui.Size(title.gameObject, -1, -1, 1);
            // 9–13 yaş: ipucu kendiliğinden gelmez, istediğinde ampule basar (5–8 yaşta otomatik rehber sürer)
            if (!_ws && Older && Mode != PlayMode.Master)
            {
                var hb = Ui.IconButton(top, Art.Icon("hint"), Loc.T("run.hint"), () =>
                {
                    if (Running) return;
                    Analytics.Track("hint_button", ("id", _lv.Id), ("fails", Prog.FailedRunsSinceWin));
                    ShowHint(); CellHand(Rules.HintCell(_lv, AllPlaced));
                }, 52 * k);
                _hintBtn = hb.transform;
            }

            // Sipariş kartı: ne yapılacak + parça sayacı
            var order = Ui.Box(root, "Order", Theme.SoftYellow);
            ((RectTransform)order.transform).Place(x0 + 16 * k, 74 * k, w - 32 * k, 60 * k);
            Ui.Depth(order, Theme.Yellow, 6);
            var orow = Ui.HStack(order.transform, 10 * k, 0, TextAnchor.MiddleLeft);
            ((RectTransform)orow).Stretch(14 * k, 0, 14 * k, 0);
            if (_ws && _mission != null) foreach (var t in _mission.Targets) { var (tsh, tco) = Atolye.Split(t); var ti = Ui.Icon(orow, Art.Part(tsh, tco), 44 * k); Fx.Breathe(ti.transform, 0.06f, 1f); }
            else if (_ws) Ui.Icon(orow, Art.Icon("badge_workshop"), 44 * k);
            else foreach (var o in _lv.Order) { var oi = Ui.Icon(orow, Art.Part(o.Shape, o.Color), 44 * k); if (IsSurprise) Fx.Shimmer(oi); }
            var otext = Ui.Label(orow, _ws ? (_mission != null ? Loc.T("atl.m." + _mission.Id) : Loc.T("atl.order")) : string.Join("  ", _lv.Order.Select(o => Loc.S.OrderItem(o.Shape, o.Color, o.Count))), (int)((_ws ? 15 : 18) * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            Ui.Size(otext.gameObject, -1, -1, 1);
            if (_lv.Par > 0 && Mode != PlayMode.Apprentice)
            {
                var pc = Ui.Box(orow, "Pieces", Theme.A(Color.white, 0.85f), 96 * k, 40 * k, Art.Pill);
                var prow = Ui.HStack(pc.transform, 6 * k, 0, TextAnchor.MiddleCenter); ((RectTransform)prow).Stretch();
                var bi = Ui.Rect(prow, "BeltIcon"); Ui.Size(bi.gameObject, 30 * k, 30 * k);
                var bimg = Ui.Image(bi, Art.Get("tiles/belt_EW"), 44 * k, 55 * k);
                var birt = (RectTransform)bimg.transform; birt.anchorMin = birt.anchorMax = new Vector2(0.5f, 0.5f); birt.anchoredPosition = new Vector2(0, 4 * k);
                _piecesText = Ui.Label(prow, "", (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
                _piecesText.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            if (MasterEligible)
            {
                bool done = App.Profile.Mastered(_lv.Id);
                _soloBtn = Ui.IconButton(orow, Art.Get("dukkan/sapka_tac"), Loc.T("plan.master"), ToggleSolo, 42 * k, done ? Theme.Yellow : Theme.Panel);
                if (!done && AutoGuide) Fx.Breathe(_soloBtn.transform, 0.06f, 1.3f);   // rehberli bölümde: "kendim yapabilirim" seçeneği
            }

            // Alt blok yüksekliği (tasarım pt): rehber 64 + tepsi 92 + başlat 72 + boşluklar
            float bottom = 64 + 10 + 92 + 12 + 72 + 16;
            float hPt = H / k;
            float boardTop = 142, boardH = Mathf.Max(260, hPt - bottom - boardTop - 6);

            var boardArea = Ui.Rect(root, "BoardArea");
            float bx = wide ? 12 * k : x0 + 6 * k, bw = wide ? App.Width - 24 * k : w - 12 * k;
            boardArea.Place(bx, boardTop * k, bw, boardH * k);
            _board = new BoardView(boardArea, _lv, bw, boardH * k);
            var brt = _board.Root; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f); brt.anchoredPosition = Vector2.zero;
            _board.OnTap = OnTap;
            _board.OnDragStart = OnBoardDragStart;
            _board.OnDragMove = OnBoardDragMove;
            BuildHelper(boardArea, bw, boardH * k);
            _board.OnDragEnd = OnBoardDragEnd;

            float y = boardTop + boardH + 6;
            // Rehber çubuğu: Vida + konuşma (dokununca tekrar okur)
            var guide = Ui.Box(root, "Guide", Theme.Panel);
            ((RectTransform)guide.transform).Place(x0 + 16 * k, y * k, w - 32 * k, 64 * k);
            Ui.InkLine(guide, 4);
            var grow = Ui.HStack(guide.transform, 10 * k, 0, TextAnchor.MiddleLeft); ((RectTransform)grow).Stretch(8 * k, 0, 14 * k, 0);
            _guideVida = Ui.Icon(grow, Art.Vida("idle"), 56 * k);
            _guideText = Ui.Label(grow, "", (int)(17 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            _guideText.verticalOverflow = VerticalWrapMode.Truncate; _guideText.resizeTextForBestFit = true; _guideText.resizeTextMinSize = (int)(12 * k); _guideText.resizeTextMaxSize = (int)(17 * k);   // uzun çeviriler (de) balona sığsın
            Ui.Size(_guideText.gameObject, -1, -1, 1);
            Ui.Listen(grow, 30 * k, () => Speech.Replay(_guideText.text));
            var gb = guide.gameObject.AddComponent<Button>(); gb.targetGraphic = guide;
            gb.onClick.AddListener(() => { Fx.Pop(_guideVida.transform); Speech.Repeat(); });
            y += 64 + 10;

            // Tepsi
            var trayBox = Ui.Box(root, "Tray", Theme.Panel);
            ((RectTransform)trayBox.transform).Place(x0 + 16 * k, y * k, w - 32 * k, 92 * k);
            _tray = Ui.HStack(trayBox.transform, 10 * k, (int)(8 * k));
            _tray.Stretch();
            y += 92 + 12;

            // Başlat + hız
            var startRow = Ui.HStack(root, 12 * k, 0, TextAnchor.MiddleCenter);
            startRow.Place(x0 + 16 * k, y * k, w - 32 * k, 72 * k);
            _startBtn = Ui.Button(startRow, Loc.T("common.start"), OnStartPressed, Theme.Red, Theme.Ink, -1, 72 * k, (int)(30 * k), Art.Icon("play"));
            Ui.Size(_startBtn.gameObject, -1, 72 * k, 1);
            var speed = Ui.Button(startRow, Loc.F("plan.speed", ("n", App.Profile.Settings.Speed2x ? 2 : 1)), null, Theme.Panel, Theme.Ink, 88 * k, 72 * k, (int)(26 * k));
            speed.onClick.AddListener(() =>
            {
                App.Profile.Settings.Speed2x = !App.Profile.Settings.Speed2x; App.Save();
                speed.GetComponentInChildren<Text>().text = Loc.F("plan.speed", ("n", App.Profile.Settings.Speed2x ? 2 : 1));
            });

            LoadState();
            RefreshAll();
            if (_ws && _mission != null) Guide(Guided ? "atl.guided" : "atl.m." + _mission.Id, true);
            else if (_ws) Guide(_placed.Count == 0 ? "atl.hint" : "plan.hint_rotate", true);
            else if (IsSurprise) { Guide("sur.vida", false); Speech.SayOnce(Loc.T("sur.vida")); }
            else
            {
                Guide(Loc.S.Has("tut.l" + _n) ? "tut.l" + _n : Mode == PlayMode.Apprentice ? null : "plan.hint_rotate", true);
                if (Mode == PlayMode.Apprentice && !Loc.S.Has("tut.l" + _n)) ShowHint();
            }
            Analytics.Track("level_start", ("id", _lv.Id), ("mode", Mode), ("attempt_no", Prog.Tries + 1));
            // 9–13 yaş: yarım kalmış yol varsa sor (kaldığın yerden / baştan)
            if (!_ws && Older && _placed.Count > 0 && !_resumeAsked)
            {
                _resumeAsked = true;
                App.RunNextFrame(() =>
                {
                    if (Closed) return;
                    var card = App.Nav.Modal(false);
                    Ui.Label(card, Loc.T("plan.resume_q"), 46, Theme.Ink, TextAnchor.MiddleCenter, true);
                    var go = Ui.Button(card, Loc.T("plan.resume_yes"), () => App.Nav.Close(card), Theme.Teal, Color.white, -1, 140, 50, Art.Icon("play"));
                    go.GetComponentInChildren<Text>().color = Color.white;
                    Ui.Button(card, Loc.T("plan.resume_no"), () => { App.Nav.Close(card); PushUndo(); _placed.Clear(); SaveDraft(); RefreshAll(); }, Theme.Neutral, Theme.Ink, -1, 120, 46, Art.Icon("trash"));
                });
            }
            if (!_ws && Prog.FailedRunsSinceWin >= TogetherAfter) Fx.To(_startBtn, 1.2f, Ease.Linear, _ => { }, () => { if (!Closed) EnterTogether(); }, 0, "together0");   // geri döndü, hâlâ takılı
        }

        // ---------------- durum ----------------
        private void LoadState()
        {
            _prefill = Rules.Prefill(_lv, Mode);
            _start = new List<Cell>();   // akış: başlangıç parçası yok, yol hep çizilir
            _placed.Clear();
            // 5–8 yaş: bölüme her girişte temiz tahta (eski hatalı yol kafa karıştırıyordu); 9–13: girişte sorulur
            if (!_ws && !Older && !_resumeAsked) Prog.Draft = new List<Cell>();
            foreach (var d in Prog.Draft)
            {
                var s0 = _start.FirstOrDefault(s => s.P == d.P);
                if (s0 != null) { s0.Dir = d.Dir; s0.In = d.In; s0.Out = d.Out; continue; }
                if (_prefill.Any(p => p.P == d.P) || _lv.FixedAt(d.P) != null) continue;
                _placed.Add(d.Clone());
            }
            foreach (var kind in new[] { CellType.Belt, CellType.Corner, CellType.Bridge })
                while (Remaining(kind) < 0) _placed.Remove(_placed.Last(p => p.T == kind));
#if MF_QA
            // takılma testi: video gibi fazladan bantlar (çözüm dışı karelerde)
            if (QaJunk > 0)
            {
                int left = QaJunk; QaJunk = 0;
                for (int y = _lv.H - 1; y >= 0 && left > 0; y--)
                    for (int x = 0; x < _lv.W && left > 0; x++)
                    {
                        var pp = new Pos(x, y);
                        if (_lv.FixedAt(pp) != null || _lv.Solution.Concat(_lv.StartSolution).Any(c => c.P == pp) || _placed.Any(c => c.P == pp)) continue;
                        _placed.Add(Cell.Belt(x, y, 'E')); left--;
                    }
            }
#endif
        }

        private int Available(string kind) => (_lv.Inventory.TryGetValue(kind, out var n) ? n : 0) - _prefill.Count(p => p.T == kind);
        /// <summary>Akış: yol parçaları (bant/köşe; bölümde varsa köprü) sınırsız — çocuk sayı değil rota düşünür.</summary>
        private int Remaining(string kind) =>
            (kind == CellType.Belt || kind == CellType.Corner) ? 99 :
            kind == CellType.Bridge ? (_lv.Inventory.ContainsKey(CellType.Bridge) ? 99 : 0) :
            Available(kind) - _placed.Count(p => p.T == kind);
        private List<Cell> AllPlaced => _start.Concat(_prefill).Concat(_placed).ToList();

        private void SaveDraft() { Prog.Draft = _start.Concat(_placed).Select(c => c.Clone()).ToList(); App.Save(); }
        private string Snapshot() => MiniJson.Serialize(_start.Concat(_placed).Select(c => (object)c.ToJson()).ToList());
        private void PushUndo() => _undo.Push(Snapshot());

        private void RefreshAll()
        {
            if (_ws) Atolye.SetBasketGoal(_lv, _placed);
            _board.Render(AllPlaced, new HashSet<Pos>(_prefill.Select(p => p.P)), new HashSet<Pos>(_start.Select(s => s.P)));
            if (_piecesText != null) _piecesText.text = Loc.F("plan.pieces_val", ("a", _placed.Count), ("b", _lv.Par));
            if (_piecesText != null) _piecesText.color = _placed.Count > _lv.Par ? Theme.Hex("D9601A") : Theme.Ink;   // fazla parça: yalnız yıldız düşer
            RefreshTray();
            Preview();
        }

        /// <summary>Hayalet yol + rehber halkası + "Hazır!" durumu. Sessiz simülasyon (oyun durumu değişmez).</summary>
        private void Preview()
        {
            if (Running) return;
            var moves = new List<(Pos, Pos)>();
            Pos? fail = null; bool ok = false;
            try
            {
                var sim = new Simulation(_lv, AllPlaced.Select(c => c.Clone()), App.Recipes, App.Config.Sim);
                int guard = 0;
                while (!sim.Done && guard++ < 80)
                    foreach (var e in sim.Step())
                        if (e.Kind == SimEventKind.Move || e.Kind == SimEventKind.Packed) moves.Add((e.From, e.To));
                ok = sim.Result == Fail.Success;
                fail = ok ? (Pos?)null : sim.ResultCell;
                _previewFail = ok ? null : sim.Result; _previewFailCell = fail;
            }
            catch (Exception e) { Debug.LogWarning("[Preview] " + e.Message); }
            bool show = Mode != PlayMode.Master;

            // Rehber halkası: ilk bölümlerde ve Çırak modunda, yol tamamlanana kadar
            Pos? pointer = null;
            _pathOk = ok; _idle = 0;
            if (!ok) _readySaid = false;
            bool stuck = !_ws && ((Prog.FailedRunsSinceWin >= 3 && !Older) || _together);
            if (_hintBtn != null && !ok && Prog.FailedRunsSinceWin >= 2) Fx.Breathe(_hintBtn, 0.08f, 0.9f);   // büyük çocuğa: ipucu orada
            if (!_ws && !ok && (stuck || (!_solo && (_n <= 3 || Mode == PlayMode.Apprentice)))) pointer = Rules.HintCell(_lv, AllPlaced);   // takılan çocuğa 3 denemeden sonra yol göster; "kendim yapacağım" rehberi kapatır
            if (_mission != null && !ok && (Guided || _userActed)) pointer = Rules.HintCell(_lv, AllPlaced);
            // Rehber varken kırmızı "burada düşer" halkası gösterilmez: çocuk dokunacağı yeri tek işaretle görsün
            // (Bölüm 1'de bant yanlış yöne bakarken boş kareye kırmızı halka çıkıyor, çocuk oraya dokunuyordu)
            _board.ShowTrail(show ? moves.Distinct().ToList() : null, pointer.HasValue || App.Profile.Little ? null : fail, ok);
            _board.ShowPointer(pointer);
            CellHand((stuck && Mode != PlayMode.Master) || (_mission != null && Guided) ? pointer : null);   // halka yetmiyordu (Bölüm 8 videosu): üstünde el de zıplasın

            Fx.Kill(_startBtn.transform);
            _startBtn.transform.localScale = Vector3.one;
            if (ok)
            {
                Fx.Breathe(_startBtn.transform, 0.04f, 0.9f);
                // akış: yol tamamlanınca robot kendiliğinden yola çıkar (Başlat'a basmaya gerek yok)
                if (_userActed && !_readySaid) { _readySaid = true; _guideVida.sprite = Art.Vida("mutlu"); Guide("plan.flow_go", true); ScheduleAutorun(); }
            }
        }

        private void Guide(string key, bool speak, string text = null)
        {
            var t = text ?? (key != null ? Loc.T(key) : Loc.T("plan.hint_rotate"));
            _guideText.text = t;
            Fx.Pop(_guideVida.transform, 1.12f, 0.3f);
            if (speak) Speech.Say(t);
        }

        private void RefreshTray()
        {
            Ui.Clear(_tray);
            float k = K;
            // yol parmakla çizilir: tepside yalnız makineler (atölye); fabrikada tepsi yerine kısa ipucu
            var kinds = _ws ? Atolye.Machines.Where(m => Atolye.MachineOpen(App.Profile, m)).ToArray() : new string[0];
            if (kinds.Length == 0 || !kinds.Any(kd => _lv.Inventory.ContainsKey(kd)))
            {
                var tip = Ui.Label(_tray, Loc.T("plan.flow_tip"), (int)(19 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
                Ui.Size(tip.gameObject, -1, -1, 1);
                return;
            }
            foreach (var kind in kinds)
            {
                if (!_lv.Inventory.ContainsKey(kind)) continue;
                int left = Remaining(kind);
                if (left <= 0 && !_ws) continue;   // biten parça tepside "×0" diye durmaz, kaybolur
                bool sel = _selected == kind && left > 0;
                var item = Ui.Box(_tray, "Tray " + kind, sel ? Theme.Yellow : left > 0 ? Theme.Hex("FFF3CC") : Theme.Neutral, -1, 76 * k);
                Ui.Size(item.gameObject, -1, -1, 1);
                var (tile, decal) = BoardView.SpriteFor(Sample(kind));
                // Parça görseli (karo tuvali 160×200, elmas alt-orta): ortalanmış, büyük
                var holder = Ui.Rect(item.transform, "Art");
                holder.anchorMin = holder.anchorMax = new Vector2(0.4f, 0.5f); holder.sizeDelta = Vector2.zero;
                float aw = (kinds.Length > 3 ? 60 : 84) * k, ah = aw * 1.25f;   // dar tepside (atölye) görsel küçülür, kutudan taşmaz
                if (kinds.Length > 3) holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
                var ti = Ui.Image(holder, Art.Get(tile), aw, ah);
                var trt = (RectTransform)ti.transform; trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0.5f); trt.anchoredPosition = new Vector2(0, (kinds.Length > 3 ? 10 : 6) * k);
                if (decal != null)
                {
                    var di = Ui.Image(holder, Art.Get(decal), aw, ah);
                    var drt = (RectTransform)di.transform; drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0.5f); drt.anchoredPosition = trt.anchoredPosition;
                }
                if (left <= 0) ti.color = Theme.A(Color.white, 0.4f);
                bool plenty = _ws;   // atölyede parça bol: sayaç gösterilmez (biten parça soluklaşır)
                var badge = Ui.Box(item.transform, "Count", left > 0 ? Theme.Ink : Theme.InkSoft, 40 * k, 30 * k, Art.Pill);
                badge.gameObject.SetActive(!plenty);
                var brt2 = (RectTransform)badge.transform; brt2.anchorMin = brt2.anchorMax = new Vector2(1, 1); brt2.pivot = new Vector2(1, 1); brt2.anchoredPosition = new Vector2(-4 * k, -4 * k);
                var cnt = Ui.Label(badge.transform, "×" + left, (int)(17 * k), Color.white, TextAnchor.MiddleCenter, true);
                ((RectTransform)cnt.transform).Stretch();
                badge.raycastTarget = false;
                var btn = item.gameObject.AddComponent<Button>(); btn.targetGraphic = item;
                var kk = kind;
                if (kind == HintKind() && _selected != kind) { item.color = Theme.Hex("FFE066"); Fx.Breathe(item.transform, 0.08f, 1.4f); Fx.Shimmer(item); }
                btn.onClick.AddListener(() => { if (Running) return; if (Remaining(kk) <= 0) { Audio.Play("ui_locked"); return; } Audio.Play("piece_pick"); _selected = kk; RefreshTray(); });
                var drag = item.gameObject.AddComponent<TrayDrag>();
                drag.Begin = pos => { if (Running || Remaining(kk) <= 0) return false; _selected = kk; StartGhost(kk, pos); return true; };
                drag.Move = MoveGhost;
                drag.End = pos => { EndGhost(); if (_board.ScreenToCell(pos, out var cell) && cell.HasValue) TryPlace(kk, cell.Value); };
            }
            Ui.IconButton(_tray, Art.Icon("undo"), Loc.T("common.undo"), Undo, (kinds.Length > 3 ? 60 : 76) * k, Theme.Neutral);
            if (kinds.Length > 3) return;   // atölyede yer dar: temizleme yerine her parça tek tek kaldırılır
            var clear = Ui.IconButton(_tray, Art.Icon("trash"), Loc.T("plan.clear_hold"), () => App.Nav.Toast(Loc.T("plan.clear_hold")), 76 * k, Theme.Neutral);
            var hold = clear.gameObject.AddComponent<HoldButton>();
            hold.Seconds = 0.8f; hold.OnHold = ClearBoard;
        }

        private Cell Sample(string kind) =>
            kind == CellType.Belt ? Cell.Belt(0, 0, 'E') : kind == CellType.Corner ? Cell.Corner(0, 0, 'W', 'S')
            : CellType.IsMachine(kind) ? MissionMachine(kind, 0, 0, 'E') : new Cell { T = kind };

        /// <summary>Görevde makine, görevin istediği ayarla gelir (ör. "maviye boya" → mavi boyacı). Serbest atölyede varsayılan.</summary>
        private Cell MissionMachine(string kind, int x, int y, char dir)
        {
            var c = Atolye.NewMachine(kind, x, y, dir);
            var sol = _mission?.Solution.FirstOrDefault(m => m.T == kind);
            if (sol != null) { c.Color = sol.Color; c.To = sol.To; }
            return c;
        }

        /// <summary>Rehberli modda sıradaki parlayan karenin istediği parça türü (tepside parlar).</summary>
        private string HintKind()
        {
            if (_mission == null || !Guided) return null;
            var want = Rules.HintCell(_lv, AllPlaced);
            return want.HasValue ? _lv.Solution.FirstOrDefault(c => c.P == want.Value)?.T : null;
        }

        private bool Running => _run != null;
        private Cell PieceAt(Pos p) => _placed.FirstOrDefault(c => c.P == p);
        private bool InBoard(Pos p) => p.X >= 0 && p.Y >= 0 && p.X < _lv.W && p.Y < _lv.H;
        private bool IsFree(Pos p) => InBoard(p) && _lv.FixedAt(p) == null && PieceAt(p) == null && !_prefill.Any(c => c.P == p) && !_start.Any(c => c.P == p);

        private Cell AnyAt(Pos p) => PieceAt(p) ?? _start.FirstOrDefault(s => s.P == p) ?? _prefill.FirstOrDefault(s => s.P == p) ?? _lv.FixedAt(p);

        /// <summary>Hücrenin çıkış yönü (bant, köşe, kaynak, makine). Yoksa null.</summary>
        private static char? OutDir(Cell c)
        {
            if (c == null) return null;
            if (c.T == CellType.Belt) return c.Dir;
            if (c.T == CellType.Corner) return c.Out;
            if (c.T == CellType.Source || CellType.IsMachine(c.T)) return c.Dir == '\0' ? (char?)null : c.Dir;
            return null;
        }

        /// <summary>Bu hücreye komşudan akış gelen taraf (komşunun çıkışı bu hücreye bakıyorsa).</summary>
        private List<char> FeedingSides(Pos p) =>
            "NESW".Where(s => { var o = OutDir(AnyAt(p.Step(s))); return o.HasValue && o.Value == Dirs.Opp(s); }).ToList();

        // ---------------- dokunma ----------------
        private void OnTap(Pos p)
        {
            if (Running) return;
            CloseSheet();
            if (_mission != null && Guided)
            {
                if (TrimExtras()) { RefreshAll(); }
                var want = Rules.HintCell(_lv, AllPlaced);
                if (want.HasValue && want.Value == p)
                {
                    var sol0 = _lv.Solution.Concat(_lv.StartSolution).FirstOrDefault(c => c.P == p);
                    if (sol0 == null) { var ex = PieceAt(p); if (ex != null) { PushUndo(); _placed.Remove(ex); Audio.Play("piece_return"); SaveDraft(); RefreshAll(); } return; }
                    var sol = sol0.Clone();
                    if (_selected != sol.T && !CellType.IsPlayerPiece(sol.T)) { Audio.Play("ui_locked", 0.5f); Guide("atl.pick_glow", true); RefreshTray(); return; }
                    var old = PieceAt(p); if (old != null) _placed.Remove(old);
                    PushUndo(); _placed.Add(sol);
                    _userActed = true; Audio.Play("piece_place"); Haptic.Medium();
                    SaveDraft(); RefreshAll(); _board.PulseCell(p);
                    if (Rules.HintCell(_lv, AllPlaced) == null) { _guideVida.sprite = Art.Vida("mutlu"); Guide("atl.guided_start", true); }
                    return;
                }
                if (want.HasValue) { Audio.Play("ui_locked", 0.5f); Guide("atl.tap_glow", true); _board.Blink(want.Value, 2); return; }
            }
            if (_ws)
            {
                var fixedCell = _lv.FixedAt(p);
                if (fixedCell != null && fixedCell.T == CellType.Source) { if (_mission != null) { Guide("atl.crate_fixed", true); return; } MaterialPicker(fixedCell); return; }
                var m = PieceAt(p);
                if (m != null && CellType.IsMachine(m.T)) { MachineSheet(m); return; }
            }
            if (_together && TogetherTap(p)) return;
            var mine = PieceAt(p) ?? _start.FirstOrDefault(s => s.P == p);
            if (mine != null && _placed.Contains(mine) && CellType.IsPlayerPiece(mine.T))
            {
                // akış: yola dokununca o kareden sonrası silinir (çevirme yok)
                PushUndo(); EraseFrom(mine, true);
                _userActed = true; Audio.Play("piece_return"); Haptic.Tick();
                SaveDraft(); RefreshAll(); Guide("plan.erased", false);
                return;
            }
            if (mine != null)
            {
                PushUndo();
                SmartRotate(mine);
                _userActed = true; Audio.Play("piece_rotate"); Haptic.Tick();
                SaveDraft(); RefreshAll(); _board.PulseCell(p);
                return;
            }
            if (_prefill.Any(c => c.P == p) || (_lv.FixedAt(p)?.Locked ?? false)) { Audio.Play("ui_locked"); Haptic.Light(); return; }
            if (IsFree(p) && Remaining(_selected) > 0) TryPlace(_selected, p);
            else if (IsFree(p) && !Rescue(_selected)) Guide(_selected == CellType.Corner ? "plan.no_corner" : "plan.no_belt", true);
        }

        /// <summary>Birlikte modu: işaretli kareye dokununca doğru parça doğru yönle konur; başka yere dokununca işaret yanıp söner.</summary>
        private bool TogetherTap(Pos p)
        {
            var want = Rules.HintCell(_lv, AllPlaced);
            if (!want.HasValue) return false;
            if (want.Value != p) { Audio.Play("ui_locked", 0.5f); Guide("plan.together_tap", true); _board.Blink(want.Value, 2); return true; }
            var sol = _lv.Solution.Concat(_lv.StartSolution).FirstOrDefault(c => c.P == p);
            PushUndo();
            var st = _start.FirstOrDefault(c => c.P == p);
            if (sol != null && st != null) { st.Dir = sol.Dir; st.In = sol.In; st.Out = sol.Out; }
            else
            {
                var old = PieceAt(p); if (old != null) _placed.Remove(old);
                if (sol != null)
                {
                    if (Remaining(sol.T) <= 0) foreach (var w in WrongPieces(sol.T)) _placed.Remove(w);
                    if (Remaining(sol.T) > 0) _placed.Add(sol.Clone());
                }
            }
            _userActed = true; Audio.Play("piece_place"); Haptic.Medium();
            SaveDraft(); RefreshAll(); _board.PulseCell(p);
            if (Rules.HintCell(_lv, AllPlaced) == null) { _guideVida.sprite = Art.Vida("mutlu"); Guide("plan.ready", true); }
            else Guide("plan.together_tap", false);
            return true;
        }

        /// <summary>Bant: 90°. Köşe: beslendiği taraf belliyse iki doğru çıkış arasında; değilse 90° döner (4 durum).</summary>
        private void SmartRotate(Cell c)
        {
            if (c.T == CellType.Corner)
            {
                var feed = FeedingSides(c.P);
                if (feed.Count == 1)
                {
                    char f = feed[0];
                    char a = Dirs.Cw(f), b = Dirs.Opp(a);
                    if (c.In != f) { c.In = f; c.Out = a; }
                    else c.Out = c.Out == a ? b : a;
                    return;
                }
                c.In = Dirs.Cw(c.In); c.Out = Dirs.Cw(c.Out);
                return;
            }
            c.RotateCw();
        }

        /// <summary>Yerleştir; akıllı yön: komşudan akış geliyorsa bant onun devamı, köşe onu alacak şekilde.</summary>
        private bool TryPlace(string kind, Pos p)
        {
            if (!IsFree(p) || Remaining(kind) <= 0) { RefreshAll(); return false; }
            PushUndo();
            Cell c;
            var feed = FeedingSides(p);
            if (kind == CellType.Belt) c = Cell.Belt(p.X, p.Y, feed.Count > 0 ? Dirs.Opp(feed[0]) : 'E');
            else if (kind == CellType.Corner) { char i = feed.Count > 0 ? feed[0] : 'W'; c = Cell.Corner(p.X, p.Y, i, Dirs.Cw(i)); }
            else if (CellType.IsMachine(kind)) c = MissionMachine(kind, p.X, p.Y, feed.Count > 0 ? Dirs.Opp(feed[0]) : 'E');
            else c = new Cell { X = p.X, Y = p.Y, T = kind };
            _placed.Add(c);
            _userActed = true; Audio.Play("piece_place"); Haptic.Medium();
            if (Remaining(kind) <= 0) _selected = Remaining(CellType.Belt) > 0 ? CellType.Belt : Remaining(CellType.Corner) > 0 ? CellType.Corner : kind;
            SaveDraft(); RefreshAll(); _board.PulseCell(p);
            return true;
        }

        // ---------------- sürükleme: taşı ya da yol çiz ----------------
        private void OnBoardDragStart(Pos p, Vector2 screen)
        {
            if (Running) return;
            CloseSheet();
            // rehberli atölye / birlikte modu: çizim kapalı (video: tahta yılan gibi bantla doluyordu) — sürükleme dokunma sayılır
            if ((_mission != null && Guided) || _together) { _drawing = false; _dragging = null; OnTap(p); return; }
            var mine = PieceAt(p);
            _drawFromMachine = false;
            if (_ws && mine != null && CellType.IsMachine(mine.T))
            {
                // Atölye: makineden sürükleyince çıkışı o yöne döner ve yol oradan çizilir
                _drawing = true; PushUndo();
                _drawLast = p; _drawLastIsMine = false; _drawInDir = null; _drawFromMachine = true;
                return;
            }
            if (mine != null && CellType.IsPlayerPiece(mine.T) && !IsPathEnd(mine))
            {
                // akış: yolun ortasından tutunca sonrası silinir ve çizim oradan devam eder (parça taşıma yok)
                PushUndo(); EraseFrom(mine, false); RefreshAll();
                _drawing = true; _drawLast = p; _drawLastIsMine = true; _drawInDir = InDirOf(mine); _stroke.Clear(); _stroke.Add(p);
                return;
            }
            if (mine != null && !IsPathEnd(mine))
            {
                _dragging = mine;               // taşı
                PushUndo();
                _placed.Remove(mine);
                RefreshAll();
                StartGhost(mine.T, screen);
                return;
            }
#if MF_QA
            Debug.Log($"[QA] dragStart {p.X},{p.Y} mine={mine != null} anchor={AnyAt(p)?.T} free={IsFree(p)} belt={Remaining(CellType.Belt)}");
#endif
            // yol çiz: makine/kaynak, yol ucu ya da boş kareden başlar
            _drawing = true;
            PushUndo();
            _stroke.Clear(); _stroke.Add(p);
            _drawLast = p;
            _drawLastIsMine = mine != null;
            var anchor = AnyAt(p);
            if (mine != null) { _drawInDir = InDirOf(mine); return; }
            if (anchor != null) { _drawInDir = null; _drawLastIsMine = false; return; }
            if (IsFree(p) && Remaining(CellType.Belt) > 0)
            {
                var feed = FeedingSides(p);
                _drawInDir = feed.Count > 0 ? Dirs.Opp(feed[0]) : (char?)null;
                _placed.Add(Cell.Belt(p.X, p.Y, _drawInDir ?? 'E'));
                _drawLastIsMine = true; _userActed = true;
                Audio.Note(0, 0.45f); RefreshAll();
            }
            else { _drawing = false; if (IsFree(p) && !Rescue(CellType.Belt)) Guide("plan.no_belt", true); }
        }

        /// <summary>Oyuncu parçası yolun ucu mu (çıkışı boş kareye bakıyor): oradan çizime devam edilir.</summary>
        private bool IsPathEnd(Cell c) { var o = OutDir(c); return o.HasValue && IsFree(c.P.Step(o.Value)); }

        private static char? InDirOf(Cell c) => c.T == CellType.Belt ? c.Dir : c.T == CellType.Corner ? Dirs.Opp(c.In) : (char?)null;

        private void OnBoardDragMove(Pos down, Vector2 screen)
        {
            if (_dragging != null) { MoveGhost(screen); return; }
            if (!_drawing) return;
            if (!_board.ScreenToCell(screen, out var cellQ) || !cellQ.HasValue) return;
            var cell = cellQ.Value;
            int guard = 0;
            while (_drawing && cell != _drawLast && guard++ < 16)
            {
                var step = cell.X != _drawLast.X ? new Pos(_drawLast.X + Math.Sign(cell.X - _drawLast.X), _drawLast.Y)
                                                 : new Pos(_drawLast.X, _drawLast.Y + Math.Sign(cell.Y - _drawLast.Y));
                DrawStep(step);
            }
        }

        private static char DirOf(Pos a, Pos b) => b.X > a.X ? 'E' : b.X < a.X ? 'W' : b.Y > a.Y ? 'S' : 'N';

        private readonly List<Pos> _stroke = new List<Pos>();
        /// <summary>Bu hücreden (dahil ya da hariç) sonraki kendi yol parçalarını akış yönünde siler.</summary>
        private void EraseFrom(Cell start, bool includeSelf)
        {
            var cur = start; int guard = 0;
            if (includeSelf) _placed.Remove(start);
            while (cur != null && guard++ < 64)
            {
                var o = OutDir(cur); if (!o.HasValue) break;
                var nx = PieceAt(cur.P.Step(o.Value));
                if (nx == null || !CellType.IsPlayerPiece(nx.T)) break;
                _placed.Remove(nx); cur = nx;
            }
        }

        private void DrawStep(Pos next)
        {
            // geri sarma: parmak bir önceki kareye dönünce son parça kalkar
            if (_stroke.Count >= 2 && next == _stroke[_stroke.Count - 2])
            {
                var last = PieceAt(_drawLast);
                if (last != null && CellType.IsPlayerPiece(last.T) && last.T != CellType.Bridge) _placed.Remove(last);
                _stroke.RemoveAt(_stroke.Count - 1);
                _drawLast = next;
                var back = PieceAt(next);
                _drawLastIsMine = back != null;
                _drawInDir = back != null ? InDirOf(back) : null;
                Audio.Note(Math.Max(0, _placed.Count - 1), 0.3f); Haptic.Tick();
                RefreshAll(); return;
            }
            var before = _drawLast;
            DrawStepInner(next);
            if (_drawLast != before) _stroke.Add(_drawLast);
        }

        private void DrawStepInner(Pos next)
        {
            char d = DirOf(_drawLast, next);
            if (_drawFromMachine)
            {
                var mc = PieceAt(_drawLast);
                if (mc == null || _drawInDir.HasValue && d == Dirs.Opp(_drawInDir.Value)) { _drawing = false; RefreshAll(); return; }
                mc.Dir = d; _drawFromMachine = false;
                Audio.Play("piece_rotate", 0.5f);
            }
#if MF_QA
            Debug.Log($"[QA] step {_drawLast.X},{_drawLast.Y}->{next.X},{next.Y} d={d} mine={_drawLastIsMine} in={_drawInDir} free={IsFree(next)} at={AnyAt(next)?.T}");
#endif
            // sabit sandık/makine yalnız kendi çıkış yönüne verir: başka yöne çizilirse dur ve doğru kareyi göster
            if (!_ws && !_drawLastIsMine)
            {
                var anc = AnyAt(_drawLast); var od = OutDir(anc);
                if (anc != null && PieceAt(_drawLast) == null && (anc.T == CellType.Source || CellType.IsMachine(anc.T)) && od.HasValue && od.Value != d)
                {
                    _drawing = false; var outCell = _drawLast.Step(od.Value);
                    _guideVida.sprite = Art.Vida("idle"); Guide(anc.T == CellType.Source ? "plan.src_dir" : "plan.mach_dir", true);
                    if (InBoard(outCell)) { _board.Blink(outCell, 3); _board.ShowPointer(outCell); }
                    Haptic.Light(); return;
                }
            }
            // köprünün üstünden dönülmez: parça köprüde geldiği yönde devam eder
            if (AnyAt(_drawLast)?.T == CellType.Bridge && _drawInDir.HasValue && d != _drawInDir.Value) { _drawing = false; RefreshAll(); return; }
            if (_drawLastIsMine && PieceAt(_drawLast)?.T != CellType.Bridge)
            {
                var prev = PieceAt(_drawLast);
                if (prev != null && !OrientToward(prev, _drawInDir, d)) { _drawing = false; RefreshAll(); return; }
            }
            if (IsFree(next))
            {
                if (Remaining(CellType.Belt) <= 0) { _drawing = false; if (!Rescue(CellType.Belt)) { Guide("plan.no_belt", true); Haptic.Light(); RefreshAll(); } return; }
                _placed.Add(Cell.Belt(next.X, next.Y, d));
                _drawLast = next; _drawInDir = d; _drawLastIsMine = true;
                Audio.Note(_placed.Count, 0.45f); Haptic.Tick(); _userActed = true;
                RefreshAll();
            }
            else
            {
                // Var olan yol parçasının (hazır/kilitli, başlangıç ya da oyuncunun) üstünden geçerek devam et;
                // makineye, çıkışa ya da duvara ulaşınca çizim biter.
                var there = AnyAt(next);
                // Köprü: var olan köprünün üstünden düz geç; kendi düz bandını dik kesince (köprü varsa) oraya köprü kur
                if (there != null && there.T == CellType.Bridge)
                {
                    _drawLast = next; _drawLastIsMine = false; _drawInDir = d;
                    Audio.Note(_placed.Count + 1, 0.35f); RefreshAll(); return;
                }
                if (there != null && there.T == CellType.Belt && there.Dir != d && there.Dir != Dirs.Opp(d) && PieceAt(next) != null && Remaining(CellType.Bridge) > 0)
                {
                    _placed.Remove(PieceAt(next)); _placed.Add(Cell.Bridge(next.X, next.Y));
                    _drawLast = next; _drawLastIsMine = true; _drawInDir = d;
                    Audio.Play("rare", 0.6f); Haptic.Light(); _userActed = true;
                    RefreshAll(); return;
                }
                bool pathPiece = there != null && (there.T == CellType.Belt || there.T == CellType.Corner);
                bool accepts = pathPiece && (there.T == CellType.Belt ? there.Dir != Dirs.Opp(d) : there.In == Dirs.Opp(d));
                if (pathPiece && accepts)
                {
                    bool mine = PieceAt(next) != null;
                    _drawLast = next; _drawLastIsMine = mine;
                    _drawInDir = mine ? d : OutDir(there);
                    Audio.Note(_placed.Count + 1, 0.35f);
                }
                else if (_ws && there != null && CellType.IsMachine(there.T) && PieceAt(next) != null)
                {
                    // Atölye: yol oyuncunun makinesinin içinden geçer; çıkışı bir sonraki adımda belirlenir
                    if (there.Dir == Dirs.Opp(d)) there.Dir = d;
                    _drawLast = next; _drawLastIsMine = false; _drawInDir = d; _drawFromMachine = true;
                    Audio.Note(_placed.Count + 1, 0.35f);
                }
                else _drawing = false;
                RefreshAll();
            }
        }

        /// <summary>Çizim bitti: yol tamamsa robot kendiliğinden yola çıkar; yanlış makineye/sepete gidiyorsa Vida hemen söyler.</summary>
        private void FlowCheck()
        {
            if (Running || Closed) return;
            if (_pathOk) { ScheduleAutorun(); return; }
            if (_previewFail != null && _previewFail != "dustu" && _previewFailCell.HasValue && _lv.FixedAt(_previewFailCell.Value) != null)
            {
                _guideVida.sprite = Art.Vida("saskin");
                Guide(null, true, Loc.T("fail." + _previewFail));
                _board.Blink(_previewFailCell.Value, 2);
            }
        }
        private string _previewFail; private Pos? _previewFailCell;
        private void ScheduleAutorun()
        {
            Fx.To(_startBtn, 0.9f, Ease.Linear, _ => { }, () =>
            {
                if (Closed || Running || !_pathOk) return;
                if (_drawing) { ScheduleAutorun(); return; }   // parmak hâlâ ekranda: bıraktıktan sonra
                OnStartPressed();
            }, 0, "autorun");
        }

        /// <summary>Hücreyi gelen yönden (inDir) çıkış yönüne (outDir) çevir: düzse bant, dönüşse köşe.</summary>
        private bool OrientToward(Cell c, char? inDir, char outDir)
        {
            if (inDir.HasValue && inDir.Value == Dirs.Opp(outDir)) return false;   // geri dönüş yok
            bool straight = !inDir.HasValue || inDir.Value == outDir;
            if (straight)
            {
                if (c.T == CellType.Corner)
                {
                    if (Remaining(CellType.Belt) <= 0) return false;
                    _placed.Remove(c); _placed.Add(Cell.Belt(c.X, c.Y, outDir));
                }
                else c.Dir = outDir;
                return true;
            }
            if (c.T == CellType.Corner) { c.In = Dirs.Opp(inDir.Value); c.Out = outDir; return true; }
            if (Remaining(CellType.Corner) <= 0) { Guide("plan.no_corner", true); Haptic.Light(); return false; }
            _placed.Remove(c);
            _placed.Add(Cell.Corner(c.X, c.Y, Dirs.Opp(inDir.Value), outDir));
            Audio.Play("piece_rotate", 0.6f);
            return true;
        }

        /// <summary>Sessiz simülasyon puanı: başarı çok yüksek, yoksa parçanın ilerlediği adım sayısı.</summary>
        private int FlowScore()
        {
            try
            {
                var sim = new Simulation(_lv, AllPlaced.Select(c => c.Clone()), App.Recipes, App.Config.Sim);
                int guard = 0, moves = 0;
                while (!sim.Done && guard++ < 80)
                    foreach (var e in sim.Step()) if (e.Kind == SimEventKind.Move || e.Kind == SimEventKind.Packed) moves++;
                return sim.Result == Fail.Success ? 100000 : moves;
            }
            catch { return -1; }
        }

        /// <summary>
        /// Ters çizilen yol kendiliğinden döner (test: çocuk yolu hedeften kaynağa çiziyor, "yol ters" deyip tıkanıyordu).
        /// Oyuncunun her bant zinciri tek tek ters çevrilip denenir; parça daha ileri gidiyorsa (ya da bölüm çözülüyorsa) öyle kalır.
        /// </summary>
        private bool AutoFlip()
        {
            if (_ws || _mission != null) return false;
            bool any = false;
            for (int pass = 0; pass < 3; pass++)
            {
                int baseScore = FlowScore(); if (baseScore >= 100000) break;
                var path = _placed.Where(c => c.T == CellType.Belt || c.T == CellType.Corner).ToList();
                var seen = new HashSet<Cell>(); bool flipped = false;
                foreach (var seed in path)
                {
                    if (seen.Contains(seed)) continue;
                    // zincir: akış komşuluğuyla bağlı parçalar (iki yöne doğru)
                    var chain = new List<Cell>(); var q = new Queue<Cell>(); q.Enqueue(seed); seen.Add(seed);
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue(); chain.Add(c);
                        foreach (var o in path)
                        {
                            if (seen.Contains(o)) continue;
                            bool link = (OutDir(c).HasValue && o.P == c.P.Step(OutDir(c).Value)) || (OutDir(o).HasValue && c.P == o.P.Step(OutDir(o).Value));
                            if (link) { seen.Add(o); q.Enqueue(o); }
                        }
                    }
                    void Flip() { foreach (var c in chain) { if (c.T == CellType.Belt) c.Dir = Dirs.Opp(c.Dir); else { var t = c.In; c.In = c.Out; c.Out = t; } } }
                    Flip();
                    if (FlowScore() > baseScore) { flipped = true; any = true; break; }
                    Flip();   // işe yaramadı: geri al
                }
                if (!flipped) break;
            }
            if (any)
            {
                Audio.Play("piece_rotate", 0.6f); Haptic.Light(); _guideVida.sprite = Art.Vida("mutlu");
                Guide("plan.auto_flip", true); Analytics.Track("auto_flip", ("id", _lv.Id));
            }
            return any;
        }

        private void OnBoardDragEnd(Pos? cell, Vector2 screen)
        {
            if (_drawing) { _drawing = false; RefreshAll(); if (!_pathOk && AutoFlip()) RefreshAll(); SaveDraft(); FlowCheck(); return; }
            EndGhost();
            if (_dragging == null) return;
            var c = _dragging; _dragging = null;
            if (cell.HasValue && IsFree(cell.Value)) { c.X = cell.Value.X; c.Y = cell.Value.Y; _placed.Add(c); Audio.Play("piece_place"); }
            else Audio.Play("piece_return");
            SaveDraft(); RefreshAll();
        }

        private void StartGhost(string kind, Vector2 screen)
        {
            EndGhost();
            var flatTile = BoardView.Flat ? BoardView.FlatSpriteFor(Sample(kind)).tile : null;
            _ghost = flatTile != null && flatTile.StartsWith("flat/")
                ? Ui.Image(App.Nav.Overlay, Art.Get(flatTile), _board.TileW * 0.8f, _board.TileW * 0.8f, "Ghost")
                : Ui.Image(App.Nav.Overlay, Art.Tile(BoardView.SpriteFor(Sample(kind)).tile), _board.TileW * 1.25f, _board.TileW * 1.56f, "Ghost");
            _ghost.color = new Color(1, 1, 1, 0.85f);
            MoveGhost(screen);
        }

        private void MoveGhost(Vector2 screen)
        {
            if (_ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(App.Nav.Overlay, screen, null, out var local);
            var rt = (RectTransform)_ghost.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local + new Vector2(0, _board.TileW * 0.5f);
        }

        private void EndGhost() { if (_ghost != null) UnityEngine.Object.Destroy(_ghost.gameObject); _ghost = null; }

        private void Undo()
        {
            if (Running || _undo.Count == 0) return;
            var list = ((List<object>)MiniJson.Parse(_undo.Pop())).Cast<Dictionary<string, object>>().Select(Cell.FromJson).ToList();
            foreach (var s in _start) { var m = list.FirstOrDefault(c => c.P == s.P); if (m != null) { s.Dir = m.Dir; s.In = m.In; s.Out = m.Out; list.Remove(m); } }
            _placed.Clear(); _placed.AddRange(list);
            Audio.Play("undo");
            SaveDraft(); RefreshAll();
        }

        private void ClearBoard()
        {
            if (Running || _placed.Count == 0) return;
            PushUndo();
            _placed.Clear();
            Audio.Play("clear_board"); Haptic.Medium();
            SaveDraft(); RefreshAll();
        }

        // ---------------- çalıştırma ----------------
        private void OnStartPressed()
        {
            if (Running) { StopRun(true); return; }
            CloseSheet();
            // rehberli atölye / birlikte modu: hat bitmeden başlatırsa boşa hata yaşamasın, eksik kareyi göster
            if ((_mission != null && Guided) || _together)
            {
                if (TrimExtras()) RefreshAll();
                var miss = Rules.MissingCell(_lv, AllPlaced);
                if (miss.HasValue) { Audio.Play("ui_locked", 0.5f); Guide(_together ? "plan.together_tap" : "atl.not_yet", true); _board.Blink(miss.Value, 2); CellHand(miss); return; }
            }
            _startedOnce = true;
            Audio.Play("run_start"); Haptic.Medium();
            _board.SetRunning(true, AllPlaced.Concat(_lv.Cells)); Helper("run");
            _board.ShowTrail(null, null, false);
            _board.ShowPointer(null);
            Fx.Kill(_startBtn.transform); _startBtn.transform.localScale = Vector3.one;
            CellHand(null);
            _sim = new Simulation(_lv, AllPlaced.Select(c => c.Clone()), App.Recipes, App.Config.Sim);
            _run = App.StartCoroutine(RunLoop());
            SetStartLabel(true);
        }

        private void SetStartLabel(bool running)
        {
            var t = _startBtn.GetComponentInChildren<Text>();
            if (t != null) t.text = Loc.T(running ? "common.stop" : "common.start");
            var ic = _startBtn.transform.Find("HStack/Icon")?.GetComponent<Image>();
            if (ic != null) ic.sprite = Art.Icon(running ? "pause" : "play");
        }

        private IEnumerator RunLoop()
        {
            float dur = App.Config.TickMs / 1000f * (App.Profile.Settings.Speed2x ? 0.5f : 1f);
            _board.ClearParts();
            var steps = new Dictionary<int, int>();
            _made.Clear();
            while (!_sim.Done)
            {
                var kinds = _sim.Parts.ToDictionary(pt => pt.Id, pt => Catalog.ToyKey(pt.Shape, pt.Color));
                var ev = _sim.Step();
                foreach (var e in ev) if (e.Kind == SimEventKind.Packed && kinds.TryGetValue(e.PartId, out var key)) _made.Add(key);
                // Müzikli fabrika: her adım tek nota (karmaşa olmasın), parça ilerledikçe melodi yükselir
                int note = -1; float vol = 0.6f;
                foreach (var e in ev)
                {
                    if (e.Kind == SimEventKind.Packed) { note = 7; vol = 0.9f; }
                    else if (e.Kind == SimEventKind.Transform && note < 7) { note = e.Machine == CellType.Cutter ? 4 : 5; vol = 0.8f; Audio.Play(e.Machine == CellType.Cutter ? "cutter" : "painter", 0.5f); }
                    else if (e.Kind == SimEventKind.Join && note < 7) { note = 6; vol = 0.85f; Audio.Play("joiner", 0.5f); }
                    else if (e.Kind == SimEventKind.Emit && note < 0) note = 0;
                    else if (e.Kind == SimEventKind.Move)
                    {
                        steps[e.PartId] = steps.TryGetValue(e.PartId, out var s) ? s + 1 : 1;
                        if (note < 0) note = steps[e.PartId];
                    }
                }
                if (note >= 0) Audio.Note(note, vol);
                _board.SyncParts(_sim.Parts, _sim.HeldParts, ev, dur);
                yield return new WaitForSecondsRealtime(dur);
                if (Closed) yield break;
            }
            _run = null;
            SetStartLabel(false);
            bool ok = _sim.Result == Fail.Success;
            if (!ok) { _board.SetRunning(false, AllPlaced.Concat(_lv.Cells)); Helper("fail"); }
            App.Profile.RecordRun(_lv.Id, ok);
            Analytics.Track("level_run", ("id", _lv.Id), ("pieces", _placed.Count), ("result", _sim.Result), ("ticks", _sim.ResultTick));
            if (ok) App.StartCoroutine(_ws ? WorkshopSuccess() : SuccessMoment()); else OnFail(_sim.Result, _sim.ResultCell);
        }

        // ---- bakımcı robot: tahtanın içinde, kaynağın yanında bekler; hat çalışınca oyuncağı yol boyunca taşır ----
        private Image _helper; private RectTransform _helperRt; private string _robotMode = "idle"; private float _robotT; private Pos? _robotAt;
        private void BuildHelper(RectTransform area, float w, float h)
        {
            float sz = Mathf.Max(52 * K, _board.TileW * 0.8f);
            _helper = Ui.Image(Root, Art.Get("robot/bakimci_a"), sz, sz, "Helper"); _helper.raycastTarget = false; _helper.preserveAspect = true;
            _helperRt = (RectTransform)_helper.transform; _helperRt.anchorMin = _helperRt.anchorMax = new Vector2(0.5f, 0.5f); _helperRt.pivot = new Vector2(0.5f, 0.1f);
            _robotMode = "idle";
            Fx.To(_helper, 0.05f, Ease.Linear, _ => { }, () => { if (_helperRt != null) _helperRt.position = RobotHome(); }, 0, "place");
        }
        private Vector3 RobotHome()
        {
            var src = _lv.Cells.FirstOrDefault(c => c.T == CellType.Source);
            var rt = src != null ? _board.CellRt(src.P) : null;
            if (rt == null) return _helperRt.position;
            // kaynağın hemen yanında (tahtanın içinde, kartın altına düşmez)
            // kaynak kutunun üstünde durur: çizilecek yol karelerini kapatmaz
            var up = rt.TransformVector(new Vector3(0, _board.TileW * 0.18f, 0));
            return rt.position + up;
        }
        private void Helper(string mode)
        {
            if (_helperRt == null) return;
            _robotMode = mode; _robotT = 0;
            _helperRt.localRotation = Quaternion.identity; _helperRt.localScale = Vector3.one;
            if (mode == "fail") { _robotAt = _sim?.ResultCell; _helper.sprite = Art.Get("robot/bakimci_a"); }
            if (mode == "win") { Audio.Note(7, 0.5f); }
        }
        /// <summary>Her kare: boşta süpürür (iki kare) ve hafifçe sallanır; çalışırken ilk oyuncağın üstünde onu taşır; hatada orada omuz silker; başarıda zıplar.</summary>
        private void RobotTick()
        {
            if (_helperRt == null) return;
            float dt = Time.unscaledDeltaTime; _robotT += dt;
            Vector3 target = _helperRt.position;
            if (_robotMode == "run")
            {
                var lead = _board.LeadPart();
                if (lead != null) target = lead.position + lead.TransformVector(new Vector3(0, _board.TileW * 0.12f, 0));
                _helper.sprite = Art.Get(((int)(_robotT * 6)) % 2 == 0 ? "robot/bakimci_a" : "robot/bakimci_b");
                _helperRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_robotT * 14f) * 6f);
            }
            else if (_robotMode == "fail")
            {
                var rt = _robotAt.HasValue ? _board.CellRt(_robotAt.Value) : null;
                if (rt != null) target = rt.position;
                _helperRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_robotT * 10f) * 12f * Mathf.Max(0, 1 - _robotT / 1.5f));   // omuz silker
            }
            else if (_robotMode == "win")
            {
                var outc = _lv.Cells.FirstOrDefault(c => c.T == CellType.Output);
                var rt = outc != null ? _board.CellRt(outc.P) : null;
                if (rt != null) target = rt.position + rt.TransformVector(new Vector3(0, _board.TileW * (0.2f + 0.5f * Mathf.Abs(Mathf.Sin(_robotT * 7f))), 0));
            }
            else
            {
                target = RobotHome();
                _helper.sprite = Art.Get(((int)(_robotT * 2.5f)) % 2 == 0 ? "robot/bakimci_a" : "robot/bakimci_b");
                _helperRt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_robotT * 3f) * 4f);
            }
            _helperRt.position = Vector3.Lerp(_helperRt.position, target, Mathf.Clamp01(dt * (_robotMode == "run" ? 14f : 6f)));
            _helperRt.SetAsLastSibling();
        }

        /// <summary>Durdur ya da arka plana geçiş: planlamaya dönülür. Durdur deneme sayılır, arka plan sayılmaz.</summary>
        public void CancelRun() => StopRun(false);

        private void StopRun(bool countsAsTry)
        {
            if (_run == null) return;
            App.StopCoroutine(_run);
            _run = null;
            if (countsAsTry) { App.Profile.RecordRun(_lv.Id, false); App.Save(); }
            _board.ClearParts();
            _board.SetRunning(false, AllPlaced.Concat(_lv.Cells)); Helper("idle");
            _board.ZoomTo(null);
            SetStartLabel(false);
            RefreshAll();
        }

        /// <summary>Başarı anı tahtada yaşanır: kutu zıplar, konfeti, melodi, Vida sevinir; sonra sonuç ekranı.</summary>
        private IEnumerator SuccessMoment()
        {
            Audio.Play("melody_done"); Audio.Play("success", 0.7f); Haptic.Success();
            var outCell = _lv.Cells.FirstOrDefault(c => c.T == CellType.Output);
            if (outCell != null) _board.Celebrate(outCell.P);
            _board.SetRunning(false, AllPlaced.Concat(_lv.Cells)); Helper("win");
            _guideVida.sprite = Art.Vida("mutlu");
            Guide("result.title", true);
            var runs = Math.Max(1, Prog.FailedRunsSinceWin + 1);
            var result = App.Profile.Complete(_lv, Math.Max(0, _placed.Count - _lv.StartSolution.Count), runs, App.Config);   // hazır gelen (çevrilecek) parçalar sayılmaz: par yalnız çocuğun koyduğu parçalar
            if (MasterEligible && App.Profile.ClaimMaster(_lv.Id, result, runs, _hintUsed || (AutoGuide && !_solo))) Analytics.Track("master_done", ("id", _lv.Id));
            App.Save();
            Analytics.Track("level_complete", ("id", _lv.Id), ("stars", result.Stars), ("pieces", _placed.Count), ("attempts", runs));
            Bag.Count(App.Profile, "puzzles", 1, DateTime.Now);
            yield return new WaitForSecondsRealtime(1.8f);
            if (!Closed) App.Nav.Show(new ResultScreen(_n, result, IsSurprise ? _lv : null));
        }

        /// <summary>Atölye başarısı: puan yok, sergi var. Yapılan oyuncaklar gösterilir; çocuk kurmaya devam eder.</summary>
        private IEnumerator WorkshopSuccess()
        {
            Audio.Play("melody_done"); Audio.Play("success", 0.7f); Haptic.Success();
            var outCell = _lv.Cells.First(c => c.T == CellType.Output);
            _board.Celebrate(outCell.P); _board.SetRunning(false, AllPlaced.Concat(_lv.Cells)); Helper("win");
            _guideVida.sprite = Art.Vida("mutlu");
            Guide("atl.made", true);
            var made = _made.Distinct().ToList();
            if (_mission != null)
            {
                bool done = Atolye.MissionDone(_mission, made);
                if (done) { Atolye.Advance(App.Profile, _mission); _wsFails = 0; } else _wsFails++;
                App.Profile.WorkshopMade.UnionWith(made); SaveDraft();
                Analytics.Track("ws_mission", ("id", _mission.Id), ("done", done));
                yield return new WaitForSecondsRealtime(1.0f);
                if (Closed) yield break;
                var mc = App.Nav.Modal(false);
                Ui.Label(mc, Loc.T(done ? "atl.mission_done" : "atl.mission_almost"), 60, Theme.Ink, TextAnchor.MiddleCenter, true);
                var mrow = Ui.HStack(mc, 24, 0, TextAnchor.MiddleCenter);
                foreach (var t in done ? _mission.Targets : made.Take(3).ToArray()) { var (msh, mco) = Atolye.Split(t); var ic = Ui.Icon(mrow, Art.Part(msh, mco), 240); Fx.PopIn(ic.transform, 0.4f); if (done) Fx.Shimmer(ic); }
                var next = Atolye.Current(App.Profile);
                if (done)
                {
                    App.Profile.Coins += 5; App.Save();
                    Ui.Label(mc, next != null ? Loc.T("atl.next_mission") : Loc.T("atl.all_done"), 42, Theme.InkSoft, TextAnchor.MiddleCenter);
                    var go = Ui.Button(mc, next != null ? Loc.T("atl.go_next") : Loc.T("atl.free"), () => { App.Nav.Close(mc); App.Nav.Show(PlanScreen.Workshop()); }, Theme.Teal, Color.white, -1, 150, 54, Art.Icon("play"));
                    go.GetComponentInChildren<Text>().color = Color.white; Fx.Breathe(go.transform, 0.04f, 1f);
                    Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 40);
                }
                else
                {
                    Ui.Label(mc, Loc.T("atl.mission_hint"), 42, Theme.InkSoft, TextAnchor.MiddleCenter);
                    Ui.Button(mc, Loc.T("atl.try_again"), () => { App.Nav.Close(mc); RefreshAll(); if (Guided) Guide("atl.guided", true); }, Theme.Yellow, Theme.Ink, -1, 140, 50, Art.Icon("undo"));
                }
                Ui.Button(mc, Loc.T("common.back_factory"), () => { App.Nav.Close(mc); App.GoHome(); }, Theme.Neutral, Theme.Ink, -1, 110, 40);
                yield break;
            }
            var fresh = made.Where(m => !App.Profile.WorkshopMade.Contains(m)).ToList();
            App.Profile.WorkshopMade.UnionWith(made);
            SaveDraft();
            Analytics.Track("ws_made", ("items", string.Join(",", made)), ("new", fresh.Count), ("pieces", _placed.Count));
            yield return new WaitForSecondsRealtime(1.2f);
            if (Closed) yield break;
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("atl.made"), 60, Theme.Ink, TextAnchor.MiddleCenter, true);
            var row = Ui.HStack(card, 24, 0, TextAnchor.MiddleCenter);
            foreach (var m in made.Take(4))
            {
                var (shape, color) = Atolye.Split(m);
                var ic = Ui.Icon(row, Art.Part(shape, color), made.Count > 2 ? 200 : 280);
                Fx.PopIn(ic.transform, 0.4f);
                if (fresh.Contains(m)) Fx.Shimmer(ic);
            }
            Ui.Button(card, Loc.T("atl.again"), () => { App.Nav.Close(card); _board.ClearParts(); RefreshAll(); });
            Ui.Button(card, Loc.T("common.back_factory"), () => { App.Nav.Close(card); App.GoHome(); }, Theme.Neutral, Theme.Ink);
            Fx.Confetti(App.Nav.Overlay, new Vector2(0, 300), 30);
        }

        // ---------------- atölye: malzeme ve makine ayarı ----------------
        private void MaterialPicker(Cell source)
        {
            var p = App.Profile;
            bool isA = source.P == Atolye.SourceA;
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("atl.pick"), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            var options = Atolye.Materials.Where(m => Atolye.MaterialOpen(p, m)).ToList();
            if (!isA) options.Insert(0, "");
            RectTransform row = null; int i = 0;
            foreach (var m in options)
            {
                if (i++ % 4 == 0) row = Ui.HStack(card, 18, 0, TextAnchor.MiddleCenter);
                string cur = isA ? p.WorkshopA : p.WorkshopB;
                var box = Ui.Box(row, "Mat " + m, m == cur ? Theme.Yellow : Theme.Neutral, 200, 170);
                var (shape, color) = Atolye.Split(m);
                if (shape != null) { var ic = Ui.Icon(box.transform, Art.Part(shape, color), 130); ((RectTransform)ic.transform).anchoredPosition = Vector2.zero; }
                else { var t = Ui.Label(box.transform, Loc.T("atl.empty"), 38, Theme.InkSoft, TextAnchor.MiddleCenter, true); ((RectTransform)t.transform).Stretch(); }
                var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                var mm = m;
                b.onClick.AddListener(() =>
                {
                    Audio.Play("piece_pick");
                    if (isA) p.WorkshopA = mm; else p.WorkshopB = mm;
                    App.Save(); App.Nav.Close(card);
                    var (sh, co) = Atolye.Split(mm);
                    source.EmitShape = sh ?? "ham"; source.EmitColor = co ?? "none"; source.Count = sh == null ? 0 : Atolye.Emits;
                    _userActed = true; _readySaid = false;
                    RefreshAll(); _board.PulseCell(source.P);
                });
            }
        }

        private void MachineSheet(Cell m)
        {
            var card = App.Nav.Modal(true);
            Ui.Label(card, Loc.T("machine." + m.T), 54, Theme.Ink, TextAnchor.MiddleCenter, true);
            if (m.T == CellType.Painter || m.T == CellType.Cutter)
            {
                var row = Ui.HStack(card, 18, 0, TextAnchor.MiddleCenter);
                var opts = m.T == CellType.Painter ? Atolye.Colors : Atolye.CutTargets;
                foreach (var o in opts)
                {
                    bool sel = m.T == CellType.Painter ? m.Color == o : m.To == o;
                    var box = Ui.Box(row, "Opt " + o, sel ? Theme.Yellow : Theme.Neutral, 180, 170);
                    var sp = m.T == CellType.Painter ? Art.Part("top", o) : Art.Part(o, "none");
                    var ic = Ui.Icon(box.transform, sp, 120); ((RectTransform)ic.transform).anchoredPosition = Vector2.zero;
                    var b = box.gameObject.AddComponent<Button>(); b.targetGraphic = box;
                    var oo = o;
                    b.onClick.AddListener(() =>
                    {
                        PushUndo();
                        if (m.T == CellType.Painter) m.Color = oo; else m.To = oo;
                        Audio.Play(m.T == CellType.Painter ? "painter" : "cutter", 0.6f);
                        App.Nav.Close(card); SaveDraft(); RefreshAll(); _board.PulseCell(m.P);
                    });
                }
            }
            var acts = Ui.HStack(card, 18, 0, TextAnchor.MiddleCenter);
            var rot = Ui.Button(acts, Loc.T("atl.rotate"), () => { PushUndo(); m.Dir = Dirs.Cw(m.Dir); Audio.Play("piece_rotate"); App.Nav.Close(card); SaveDraft(); RefreshAll(); _board.PulseCell(m.P); }, Theme.Yellow, Theme.Ink, 380, 130, 46, Art.Icon("undo"));
            var del = Ui.Button(acts, Loc.T("atl.remove"), () => { PushUndo(); _placed.Remove(m); Audio.Play("piece_return"); App.Nav.Close(card); SaveDraft(); RefreshAll(); }, Theme.Neutral, Theme.Red, 380, 130, 46, Art.Icon("trash"));
        }

        // ---------------- hata ----------------
        private void OnFail(string kind, Pos? cell)
        {
            Audio.Play("fail_soft"); Haptic.Light();
            if (_mission != null) _wsFails++;   // iki denemeden sonra rehberli mod açılır
            App.Save();
            if (cell.HasValue) { _board.SetOverlay(cell.Value, "error"); _board.ZoomTo(cell, 1.18f); }
            bool hint = !_ws && Rules.HintAvailable(App.Config, Mode, Prog.FailedRunsSinceWin);
            _guideVida.sprite = Art.Vida("saskin");
            Guide(null, true, Loc.T(kind == Fail.Dustu && cell.HasValue && IsFree(cell.Value) ? "fail.dustu_here" : "fail." + kind));
            if (!_ws && !_together && Prog.FailedRunsSinceWin >= TogetherAfter)
            {
                // çok denedi: hata sayfası yerine Vida yardıma gelir
                Fx.To(_startBtn, 1.4f, Ease.Linear, _ => { }, () => { if (!Closed) { _board.ZoomTo(null); EnterTogether(); } }, 0, "together");
                return;
            }
            if (Mode == PlayMode.Apprentice && hint) { _board.ZoomTo(null); ShowHint(); return; }
            ShowSheet(hint);
        }

        /// <summary>Alt sayfa: tahtayı (hatanın yerini) kapatmaz; tepsi ve Başlat'ın üstüne gelir.</summary>
        private void ShowSheet(bool hint)
        {
            CloseSheet();
            float k = K, x0 = App.PadX;
            _sheet = Ui.Rect(Root, "FailSheet");
            _sheet.anchorMin = new Vector2(0, 0); _sheet.anchorMax = new Vector2(1, 0); _sheet.pivot = new Vector2(0.5f, 0);
            _sheet.sizeDelta = new Vector2(0, 196 * k); _sheet.anchoredPosition = Vector2.zero;
            var bg = _sheet.gameObject.AddComponent<Image>(); bg.color = Theme.Cream; bg.sprite = Art.Round; bg.type = UnityEngine.UI.Image.Type.Sliced;
            Ui.Depth(bg, Theme.Panel, 14);
            var col = Ui.VStack(_sheet, 10 * k, (int)(16 * k), TextAnchor.UpperCenter); ((RectTransform)col).Stretch(x0, 0, x0, 0);
            Ui.Label(col, Loc.T("run.fail_title"), (int)(24 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
            if (!_ws) Ui.Label(col, Loc.T("run.no_penalty"), (int)(15 * k), Theme.InkSoft, TextAnchor.MiddleCenter);
            var btns = Ui.HStack(col, 12 * k, 0);
            var edit = Ui.Button(btns, Loc.T("run.edit"), () => { CloseSheet(); _board.ZoomTo(null); RefreshAll(); }, Theme.Yellow, Theme.Ink, -1, 64 * k, (int)(24 * k));
            Ui.Size(edit.gameObject, -1, 64 * k, 1);
            var hb = Ui.Button(btns, Loc.T("run.hint"), () =>
            {
                CloseSheet(); _board.ZoomTo(null); RefreshAll(); ShowHint();
            }, hint ? Theme.Teal : Theme.Neutral, hint ? Color.white : Theme.InkSoft, -1, 64 * k, (int)(20 * k), Art.Icon(hint ? "hint" : "lightbulb_off"));
            Ui.Size(hb.gameObject, -1, 64 * k, 1);
            { var ht = hb.GetComponentInChildren<Text>(); ht.resizeTextForBestFit = true; ht.resizeTextMinSize = (int)(12 * k); ht.resizeTextMaxSize = (int)(20 * k); }
            { var et = edit.GetComponentInChildren<Text>(); et.resizeTextForBestFit = true; et.resizeTextMinSize = (int)(14 * k); et.resizeTextMaxSize = (int)(24 * k); }
            hb.interactable = hint;
            hb.gameObject.SetActive(!_ws);
            Fx.Move(_sheet, new Vector2(0, -220 * k), Vector2.zero, 0.3f, Ease.OutCubic);
        }

        private void CloseSheet() { if (_sheet != null) UnityEngine.Object.Destroy(_sheet.gameObject); _sheet = null; }

        /// <summary>Taç düğmesi: rehberli bölümde rehberi kapatır/açar; rehbersiz bölümde hedefi söyler.</summary>
        private void ToggleSolo()
        {
            if (Running) return;
            if (App.Profile.Mastered(_lv.Id)) { Fx.Pop(_soloBtn.transform, 1.2f, 0.3f); Guide("result.master_say", true); return; }
            if (AutoGuide) _solo = !_solo;
            Analytics.Track("master_toggle", ("id", _lv.Id), ("solo", _solo ? 1 : 0));
            var img = _soloBtn.GetComponent<Image>(); if (img != null) img.color = _solo || !AutoGuide ? Theme.Yellow : Theme.Panel;
            Fx.Kill(_soloBtn.transform, "breathe"); _soloBtn.transform.localScale = Vector3.one;
            RefreshAll();
            if (_solo || !AutoGuide) { _guideVida.sprite = Art.Vida("mutlu"); Guide("plan.master", true); }
        }

        private void ShowHint()
        {
            var cell = Rules.HintCell(_lv, AllPlaced);
            if (!cell.HasValue) return;
            _hintUsed = true;
            Analytics.Track("hint_shown", ("id", _lv.Id), ("auto", Mode == PlayMode.Apprentice ? 1 : 0));
            var want = _lv.Solution.Concat(_lv.StartSolution).FirstOrDefault(s => s.P == cell.Value);
            // ipucu sıradaki doğru parçayı yerine koyar (yalnız göstermek yetmiyordu: çocuk yine tıkanıyordu)
            if (want != null && _lv.FixedAt(cell.Value) == null && !_start.Any(c => c.P == cell.Value) && !_prefill.Any(c => c.P == cell.Value))
            {
                PushUndo();
                var old = PieceAt(cell.Value); if (old != null) _placed.Remove(old);
                _placed.Add(want.Clone()); _userActed = true; Audio.Play("piece_place"); Haptic.Light();
                SaveDraft(); RefreshAll();
            }
            _board.Blink(cell.Value);
            _board.ShowPointer(cell);
            _guideVida.sprite = Art.Vida("idle");
            if (want != null) Guide(null, true, Loc.F("tut.apprentice", ("piece", Loc.T("machine." + want.T).ToLowerInvariant())));
        }

        public override bool OnBack() { CancelRun(); App.GoHome(); return true; }
        public override void OnClose() { CellHand(null); EndGhost(); Speech.Stop(); if (_run != null) App.StopCoroutine(_run); _run = null; }
    }

    /// <summary>Tepsiden sürükleme.</summary>
    public sealed class TrayDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Func<Vector2, bool> Begin;
        public Action<Vector2> Move, End;
        private bool _on;
        public void OnBeginDrag(PointerEventData e) { _on = Begin != null && Begin(e.position); }
        public void OnDrag(PointerEventData e) { if (_on) Move?.Invoke(e.position); }
        public void OnEndDrag(PointerEventData e) { if (_on) End?.Invoke(e.position); _on = false; }
    }

    /// <summary>Basılı tutma butonu (Temizle). Kısa dokunuş buton tıklamasıdır.</summary>
    public sealed class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float Seconds = 1f;
        public Action OnHold;
        private float _start = -1;
        public void OnPointerDown(PointerEventData e) => _start = Time.unscaledTime;
        public void OnPointerUp(PointerEventData e) => _start = -1;
        public void OnPointerExit(PointerEventData e) => _start = -1;
        private void Update()
        {
            if (_start < 0 || Time.unscaledTime - _start < Seconds) return;
            _start = -1;
            OnHold?.Invoke();
        }
    }
}
