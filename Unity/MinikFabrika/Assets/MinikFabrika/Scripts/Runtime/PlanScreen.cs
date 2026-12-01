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
    /// Planlama + çalıştırma (Ekran 04, 05, 17). Yerleştir, döndür, taşı, geri al, temizle, Başlat/Durdur,
    /// hata anı, ipucu, Çırak hazır parçaları. Kurallar Core.Rules ve Core.Simulation'da.
    /// </summary>
    public sealed class PlanScreen : UiScreen
    {
        private readonly int _n;
        private Level _lv;
        private BoardView _board;
        private readonly List<Cell> _placed = new List<Cell>();      // oyuncunun koyduğu (sayaç bunlar)
        private List<Cell> _prefill = new List<Cell>();               // Çırak hazırları (kilitli)
        private List<Cell> _start = new List<Cell>();                 // bölüm 1 gibi döndürülebilir hazırlar
        private readonly Stack<string> _undo = new Stack<string>();
        private string _selected;                                     // tepside seçili tür
        private Text _piecesText, _triesText, _hintLine;
        private RectTransform _tray;
        private Button _startBtn;
        private Coroutine _run;
        private Simulation _sim;
        private int _runsThisVisit;
        private Image _ghost;
        private Cell _dragging;

        public PlanScreen(int levelNumber) { _n = levelNumber; }

        private PlayMode Mode => App.Profile.Mode;
        private LevelProgress Prog => App.Profile.P(_lv.Id);

        public override void Build(RectTransform root)
        {
            _lv = App.Level(_n);
            if (_lv == null) { States.Show(App, "level_error", () => App.Nav.Show(new PlanScreen(Math.Min(_n + 1, Catalog.Floor1Levels)))); return; }
            Audio.Track("music_planlama_loop");
            Ui.Panel(root, "Bg", Theme.Cream);
            float k = App.K;

            // Üst çubuk: geri, bölüm adı, sipariş
            var top = Ui.HStack(root, 20, 0, TextAnchor.MiddleLeft);
            top.Place(16 * k, 16 * k, App.Width - 32 * k, 48 * k);
            Ui.IconButton(top, Art.Icon("back"), Loc.T("common.back_factory"), () => { CancelRun(); App.GoHome(); }, 48 * k);
            var title = Ui.Label(top, Loc.F("factory.level_n", ("n", _n)), (int)(26 * k), Theme.Ink, TextAnchor.MiddleLeft, true);
            Ui.Size(title.gameObject, -1, -1, 1);
            var order = Ui.Box(top, "Order", Theme.Yellow, -1, 48 * k);
            var orow = Ui.HStack(order.transform, 8 * k, (int)(10 * k));
            orow.Stretch();
            var o = _lv.Order[0];
            Ui.Icon(orow, Art.Part(o.Shape, o.Color), 32 * k);
            Ui.Label(orow, Loc.S.OrderItem(o.Shape, o.Color, o.Count), (int)(15 * k), Theme.Ink, TextAnchor.MiddleLeft, true).horizontalOverflow = HorizontalWrapMode.Overflow;
            var ofit = order.gameObject.AddComponent<ContentSizeFitter>(); ofit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            orow.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Sayaçlar
            var stats = Ui.HStack(root, 8 * k, 0, TextAnchor.MiddleCenter);
            stats.Place(16 * k, 74 * k, App.Width - 32 * k, 36 * k);
            _piecesText = Stat(stats, Loc.T("plan.pieces"));
            _triesText = Stat(stats, Loc.T("plan.tries"));

            // Tahta
            var boardArea = Ui.Rect(root, "BoardArea");
            boardArea.Place(8 * k, 120 * k, App.Width - 16 * k, 400 * k);
            _board = new BoardView(boardArea, _lv, App.Width - 16 * k, 400 * k);
            var brt = _board.Root; brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f); brt.anchoredPosition = Vector2.zero;
            _board.OnTap = OnTap;
            _board.OnDragStart = OnBoardDragStart;
            _board.OnDragMove = (_, pos) => MoveGhost(pos);
            _board.OnDragEnd = OnBoardDragEnd;

            _hintLine = Ui.Label(root, Loc.T("plan.hint_rotate"), (int)(14 * k), Theme.InkSoft, TextAnchor.MiddleCenter, true);
            ((RectTransform)_hintLine.transform).Place(16 * k, 528 * k, App.Width - 32 * k, 24 * k);

            // Tepsi
            var trayBox = Ui.Box(root, "Tray", Theme.Panel);
            ((RectTransform)trayBox.transform).Place(16 * k, 560 * k, App.Width - 32 * k, 96 * k);
            _tray = Ui.HStack(trayBox.transform, 10 * k, (int)(10 * k));
            _tray.Stretch();

            // Başlat
            _startBtn = Ui.Button(root, Loc.T("common.start"), OnStartPressed, Theme.Red, Theme.Ink, -1, 72 * k, (int)(30 * k), Art.Icon("play"));
            ((RectTransform)_startBtn.transform).Place(16 * k, 676 * k, App.Width - 32 * k, 72 * k);
            var speed = Ui.IconButton(root, Art.Icon(App.Profile.Settings.Speed2x ? "speed2x" : "speed1x"), Loc.T("settings.speed"), null, 56 * k);
            ((RectTransform)speed.transform).Place(App.Width - 72 * k, 600 * k + 160 * k, 56 * k, 56 * k);
            speed.onClick.AddListener(() =>
            {
                App.Profile.Settings.Speed2x = !App.Profile.Settings.Speed2x; App.Save();
                speed.transform.Find("Icon").GetComponent<Image>().sprite = Art.Icon(App.Profile.Settings.Speed2x ? "speed2x" : "speed1x");
            });

            LoadState();
            RefreshAll();
            if (_n <= 4 || Catalog.NewElementIntro.ContainsKey(_n)) Tutorial();
            Analytics.Track("level_start", ("id", _lv.Id), ("mode", Mode), ("attempt_no", Prog.Tries + 1));
        }

        private Text Stat(Transform parent, string label)
        {
            var b = Ui.Box(parent, "Stat", Theme.Panel, -1, 36 * App.K);
            Ui.Size(b.gameObject, -1, -1, 1);
            var row = Ui.HStack(b.transform, 0, (int)(12 * App.K), TextAnchor.MiddleCenter); row.Stretch();
            var l = Ui.Label(row, label, (int)(15 * App.K), Theme.Ink, TextAnchor.MiddleLeft, true); Ui.Size(l.gameObject, -1, -1, 1);
            return Ui.Label(row, "", (int)(15 * App.K), Theme.Ink, TextAnchor.MiddleRight, true);
        }

        private void LoadState()
        {
            _prefill = Rules.Prefill(_lv, Mode);
            _start = _lv.Start.Select(c => c.Clone()).ToList();
            _placed.Clear();
            foreach (var d in Prog.Draft)
            {
                if (_start.Any(s => s.P == d.P)) { var s0 = _start.First(s => s.P == d.P); s0.Dir = d.Dir; s0.In = d.In; s0.Out = d.Out; continue; }
                if (_prefill.Any(p => p.P == d.P) || _lv.FixedAt(d.P) != null) continue;
                _placed.Add(d.Clone());
            }
            // Envanteri aşan taslak parçalar atılır (envanter değiştiyse)
            foreach (var kind in new[] { CellType.Belt, CellType.Corner, CellType.Bridge })
                while (Remaining(kind) < 0) _placed.Remove(_placed.Last(p => p.T == kind));
        }

        private int Available(string kind) => (_lv.Inventory.TryGetValue(kind, out var n) ? n : 0) - _prefill.Count(p => p.T == kind);
        private int Remaining(string kind) => Available(kind) - _placed.Count(p => p.T == kind);
        private IList<Cell> AllPlaced => _start.Concat(_prefill).Concat(_placed).ToList();

        private void SaveDraft()
        {
            Prog.Draft = _start.Concat(_placed).Select(c => c.Clone()).ToList();
            App.Save();
        }

        private string Snapshot() => MiniJson.Serialize(_start.Concat(_placed).Select(c => (object)c.ToJson()).ToList());

        private void PushUndo() => _undo.Push(Snapshot());

        private void RefreshAll()
        {
            _board.Render(AllPlaced, new HashSet<Pos>(_prefill.Select(p => p.P)), new HashSet<Pos>(_start.Select(s => s.P)));
            _piecesText.text = Loc.F("plan.pieces_val", ("a", _placed.Count), ("b", _lv.Par));
            _triesText.text = Prog.Tries.ToString();
            RefreshTray();
        }

        private void RefreshTray()
        {
            Ui.Clear(_tray);
            float k = App.K;
            foreach (var kind in new[] { CellType.Belt, CellType.Corner, CellType.Bridge })
            {
                if (!_lv.Inventory.ContainsKey(kind)) continue;
                int left = Remaining(kind);
                bool sel = _selected == kind;
                var item = Ui.Box(_tray, "Tray " + kind, sel ? Theme.Yellow : Theme.Hex("FFF3CC"), -1, 76 * k);
                Ui.Size(item.gameObject, -1, -1, 1);
                if (sel) Ui.InkLine(item, 4);
                var col = Ui.VStack(item.transform, 2, 4, TextAnchor.MiddleCenter); col.Stretch();
                var sample = kind == CellType.Belt ? Cell.Belt(0, 0, 'E') : kind == CellType.Corner ? Cell.Corner(0, 0, 'W', 'S') : new Cell { T = CellType.Bridge };
                var (tile, decal) = BoardView.SpriteFor(sample);
                var holder = Ui.Rect(col, "Art"); Ui.Size(holder.gameObject, 50 * k, 46 * k);
                var ti = Ui.Image(holder, Art.Get(tile), 50 * k, 60 * k); ((RectTransform)ti.transform).anchoredPosition = Vector2.zero;
                if (decal != null) { var di = Ui.Image(holder, Art.Get(decal), 50 * k, 60 * k); ((RectTransform)di.transform).anchoredPosition = Vector2.zero; }
                Ui.Label(col, Loc.F("plan.tray_item", ("name", Loc.T("machine." + kind)), ("n", left)), (int)(13 * k), Theme.Ink, TextAnchor.MiddleCenter, true);
                var btn = item.gameObject.AddComponent<Button>();
                var kk = kind;
                btn.onClick.AddListener(() => { if (Running) return; Audio.Play("piece_pick"); _selected = _selected == kk ? null : kk; RefreshTray(); });
                btn.interactable = left > 0;
                var drag = item.gameObject.AddComponent<TrayDrag>();
                drag.Begin = pos => { if (Running || Remaining(kk) <= 0) return false; _selected = kk; StartGhost(kk, pos); return true; };
                drag.Move = MoveGhost;
                drag.End = pos => { EndGhost(); if (_board.ScreenToCell(pos, out var cell) && cell.HasValue) TryPlace(kk, cell.Value); };
            }
            var undo = Ui.IconButton(_tray, Art.Icon("undo"), Loc.T("common.undo"), Undo, 76 * k, Theme.Neutral);
            var clear = Ui.IconButton(_tray, Art.Icon("trash"), Loc.T("plan.clear_hold"), () => App.Nav.Toast(Loc.T("plan.clear_hold")), 76 * k, Theme.Neutral);
            var hold = clear.gameObject.AddComponent<HoldButton>();
            hold.Seconds = 1f; hold.OnHold = ClearBoard;
        }

        private bool Running => _run != null;

        private Cell PieceAt(Pos p) => _placed.FirstOrDefault(c => c.P == p);

        private bool IsFree(Pos p) => _lv.FixedAt(p) == null && PieceAt(p) == null && !_prefill.Any(c => c.P == p) && !_start.Any(c => c.P == p);

        private void OnTap(Pos p)
        {
            if (Running) return;
            ClearMarks();
            var mine = PieceAt(p) ?? _start.FirstOrDefault(s => s.P == p);
            if (mine != null)
            {
                PushUndo();
                mine.RotateCw();
                Audio.Play("piece_rotate"); Haptic.Tick();
                SaveDraft(); RefreshAll(); _board.PulseCell(p);
                return;
            }
            if (_prefill.Any(c => c.P == p) || (_lv.FixedAt(p)?.Locked ?? false))
            {
                Audio.Play("ui_locked"); Haptic.Light();
                _board.SetOverlay(p, "lock");
                Fx.To(_board.Root, 1f, Ease.Linear, _ => { }, () => { if (!Closed) _board.SetOverlay(p, _prefill.Any(c => c.P == p) ? "prefill" : null); }, 0, "lockbadge");
                return;
            }
            if (_selected != null && IsFree(p)) TryPlace(_selected, p);
        }

        private void TryPlace(string kind, Pos p)
        {
            if (!IsFree(p) || Remaining(kind) <= 0) { RefreshAll(); return; }
            PushUndo();
            var c = kind == CellType.Belt ? Cell.Belt(p.X, p.Y, 'E') : kind == CellType.Corner ? Cell.Corner(p.X, p.Y, Cell.CornerOrients[0].In, Cell.CornerOrients[0].Out) : new Cell { X = p.X, Y = p.Y, T = kind };
            _placed.Add(c);
            Audio.Play("piece_place"); Haptic.Medium();
            if (Remaining(kind) <= 0) _selected = null;
            SaveDraft(); RefreshAll(); _board.PulseCell(p);
        }

        private void OnBoardDragStart(Pos p, Vector2 screen)
        {
            if (Running) return;
            var mine = PieceAt(p);
            if (mine == null) return;
            _dragging = mine;
            PushUndo();
            _placed.Remove(mine);
            RefreshAll();
            StartGhost(mine.T, screen);
        }

        private void OnBoardDragEnd(Pos? cell, Vector2 screen)
        {
            EndGhost();
            if (_dragging == null) return;
            var c = _dragging; _dragging = null;
            if (cell.HasValue && IsFree(cell.Value)) { c.X = cell.Value.X; c.Y = cell.Value.Y; _placed.Add(c); Audio.Play("piece_place"); }
            else Audio.Play("piece_return");   // tahta dışı ya da dolu hücre: tepsiye döner
            SaveDraft(); RefreshAll();
        }

        private void StartGhost(string kind, Vector2 screen)
        {
            EndGhost();
            var sample = kind == CellType.Belt ? Cell.Belt(0, 0, 'E') : Cell.Corner(0, 0, 'W', 'S');
            _ghost = Ui.Image(App.Nav.Overlay, Art.Tile(BoardView.SpriteFor(sample).tile), _board.TileW * 1.25f, _board.TileW * 1.56f, "Ghost");
            _ghost.color = new Color(1, 1, 1, 0.85f);
            MoveGhost(screen);
        }

        private void MoveGhost(Vector2 screen)
        {
            if (_ghost == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(App.Nav.Overlay, screen, null, out var local);
            var rt = (RectTransform)_ghost.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = local + new Vector2(0, _board.TileW * 0.4f);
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

        private void ClearMarks()
        {
            for (int x = 0; x < _lv.W; x++) for (int y = 0; y < _lv.H; y++)
                { var p = new Pos(x, y); if (!_prefill.Any(c => c.P == p)) _board.SetOverlay(p, null); }
        }

        // ---------------- çalıştırma ----------------
        private void OnStartPressed()
        {
            if (Running) { StopRun(true); return; }
            ClearMarks();
            Audio.Play("run_start"); Haptic.Medium();
            _runsThisVisit++;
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
            while (!_sim.Done)
            {
                var ev = _sim.Step();
                foreach (var e in ev)
                {
                    if (e.Kind == SimEventKind.Emit) Audio.Play("source_emit", 0.6f);
                    if (e.Kind == SimEventKind.Transform) Audio.Play(e.Machine == CellType.Cutter ? "cutter" : "painter");
                    if (e.Kind == SimEventKind.Join) Audio.Play("joiner");
                    if (e.Kind == SimEventKind.Packed) Audio.Play("box_in");
                    if (e.Kind == SimEventKind.JoinWait) Audio.Play("joiner_wait", 0.6f);
                }
                if (ev.Any(e => e.Kind == SimEventKind.Move)) Audio.Play("tick_belt", 0.4f);
                _board.SyncParts(_sim.Parts, _sim.HeldParts, ev, dur);
                yield return new WaitForSecondsRealtime(dur);
                if (Closed) yield break;
            }
            _run = null;
            SetStartLabel(false);
            bool ok = _sim.Result == Fail.Success;
            App.Profile.RecordRun(_lv.Id, ok);
            Analytics.Track("level_run", ("id", _lv.Id), ("pieces", _placed.Count), ("result", _sim.Result), ("ticks", _sim.ResultTick));
            if (ok) OnSuccess(); else OnFail(_sim.Result, _sim.ResultCell);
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
            _board.ZoomTo(null);
            SetStartLabel(false);
            RefreshAll();
        }

        private void OnSuccess()
        {
            Audio.Play("success"); Haptic.Success();
            var runs = Math.Max(1, Prog.FailedRunsSinceWin + 1);
            var result = App.Profile.Complete(_lv, _placed.Count, runs, App.Config);
            App.Save();
            Analytics.Track("level_complete", ("id", _lv.Id), ("stars", result.Stars), ("pieces", _placed.Count), ("attempts", runs));
            Fx.To(_board.Root, 0.5f, Ease.Linear, _ => { }, () => { if (!Closed) App.Nav.Show(new ResultScreen(_n, result)); });
        }

        private void OnFail(string kind, Pos? cell)
        {
            Audio.Play("fail_soft"); Haptic.Light();
            App.Save();
            if (cell.HasValue) { _board.SetOverlay(cell.Value, "error"); _board.ZoomTo(cell); }
            int fails = Prog.FailedRunsSinceWin;
            bool hint = Rules.HintAvailable(App.Config, Mode, fails);
            RefreshAllKeepMarks(cell);
            var card = App.Nav.Modal();
            var row = Ui.HStack(card, 24, 0, TextAnchor.MiddleLeft);
            Ui.Icon(row, Art.Vida("saskin"), 200);
            var col = Ui.VStack(row, 10, 0, TextAnchor.MiddleLeft); Ui.Size(col.gameObject, -1, -1, 1);
            Ui.Label(col, Loc.T("run.fail_title"), 62, Theme.Ink, TextAnchor.MiddleLeft, true);
            Ui.Label(col, Loc.T("fail." + kind), 44, Theme.InkSoft);
            Speech.Say(Loc.T("fail." + kind));
            var note = Ui.Box(card, "Note", Theme.SkyLight);
            var nl = Ui.Label(note.transform, Loc.T("run.no_penalty"), 36, Theme.Ink); ((RectTransform)nl.transform).Stretch(30, 18, 30, 18);
            Ui.Size(note.gameObject, -1, 130);
            var btns = Ui.HStack(card, 24, 0);
            var edit = Ui.Button(btns, Loc.T("run.edit"), () => { App.Nav.Close(card); _board.ZoomTo(null); }, Theme.Yellow, Theme.Ink, -1, 150, 54, Art.Icon("check"));
            Ui.Size(edit.gameObject, -1, -1, 1);
            var hb = Ui.Button(btns, hint ? Loc.T("run.hint") : Loc.F("run.hint_locked", ("n", App.Config.HintAfterFails)), () =>
            {
                App.Nav.Close(card); _board.ZoomTo(null);
                ShowHint();
            }, Theme.Neutral, Theme.Ink, -1, 150, 44, Art.Icon(hint ? "hint" : "lightbulb_off"));
            Ui.Size(hb.gameObject, -1, -1, 1);
            hb.interactable = hint;
            if (Mode == PlayMode.Apprentice && hint) { App.Nav.Close(card); _board.ZoomTo(null); ShowHint(); App.Nav.Toast(Loc.T("fail." + kind)); }
        }

        private void RefreshAllKeepMarks(Pos? cell)
        {
            _triesText.text = Prog.Tries.ToString();
        }

        private void ShowHint()
        {
            var cell = Rules.HintCell(_lv, AllPlaced);
            if (!cell.HasValue) return;
            Analytics.Track("hint_shown", ("id", _lv.Id), ("auto", Mode == PlayMode.Apprentice ? 1 : 0));
            _board.Blink(cell.Value);
            Audio.Play("hint_blink");
            var want = _lv.Solution.Concat(_lv.StartSolution).FirstOrDefault(s => s.P == cell.Value);
            if (Mode == PlayMode.Apprentice && want != null)
            {
                _hintLine.text = Loc.F("tut.apprentice", ("piece", Loc.T("machine." + want.T).ToLowerInvariant()));
                Speech.Say(_hintLine.text);
            }
        }

        private void Tutorial()
        {
            string key = "tut.l" + _n;
            if (!Loc.S.Has(key)) return;
            var vida = Ui.Rect(Root, "Coach");
            vida.Place(16 * App.K, 450 * App.K, App.Width - 32 * App.K, 90 * App.K);
            var row = Ui.HStack(vida, 12 * App.K, 0, TextAnchor.MiddleLeft); row.Stretch();
            Ui.Icon(row, Art.Vida("idle"), 80 * App.K);
            var b = Ui.Bubble(row, Loc.T(key), App.Width - 140 * App.K);
            b.fontSize = (int)(15 * App.K);
            Speech.Say(Loc.T(key));
            Fx.PopIn(vida);
            var cg = vida.gameObject.AddComponent<CanvasGroup>(); cg.blocksRaycasts = false;
            Fx.To(cg, 0.4f, Ease.Linear, k2 => { if (cg != null) cg.alpha = 1 - k2; }, () => { if (vida != null) UnityEngine.Object.Destroy(vida.gameObject); }, 6f, "coachOut");
        }

        public override bool OnBack() { CancelRun(); App.GoHome(); return true; }
        public override void OnClose() { EndGhost(); if (_run != null) App.StopCoroutine(_run); _run = null; }
    }

    /// <summary>Tepsiden sürükleme (Ekran 04: "Sürükle: taşı").</summary>
    public sealed class TrayDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Func<Vector2, bool> Begin;
        public Action<Vector2> Move, End;
        private bool _on;
        public void OnBeginDrag(PointerEventData e) { _on = Begin != null && Begin(e.position); }
        public void OnDrag(PointerEventData e) { if (_on) Move?.Invoke(e.position); }
        public void OnEndDrag(PointerEventData e) { if (_on) End?.Invoke(e.position); _on = false; }
    }

    /// <summary>Basılı tutma butonu (Temizle: 1 sn). Kısa dokunuş buton tıklamasıdır.</summary>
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
