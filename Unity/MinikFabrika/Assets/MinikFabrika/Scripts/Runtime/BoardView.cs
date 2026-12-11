using System;
using System.Collections.Generic;
using System.Linq;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// İzometrik ızgara çizimi ve girdi (görsel kit: karo 128×64, tuval 160×200, pivot elmas merkezi).
    /// Ekran konumu: x = (gx − gy)·tw/2, y = −(gx + gy)·tw/4; çizim sırası (gx + gy), sonra gx.
    /// </summary>
    public sealed class BoardView
    {
        public readonly RectTransform Root;
        private readonly RectTransform _cells, _trail, _parts, _fx;
        private readonly Level _lv;
        private readonly float _tw;
        private readonly Vector2 _center;
        private readonly Dictionary<Pos, (Image tile, Image decal, Image over, Image badge)> _view = new Dictionary<Pos, (Image, Image, Image, Image)>();
        private readonly Dictionary<int, Image> _partImgs = new Dictionary<int, Image>();

        public Action<Pos> OnTap;
        public Action<Pos, Vector2> OnDragStart, OnDragMove;
        public Action<Pos?, Vector2> OnDragEnd;

        public float TileW => _tw;
        /// <summary>
        /// Üstten görünüm: kare hücreler (eğik görünüme göre dokunma alanı ~2 kat). Çocuk testinde eğik tahtada
        /// karelerin küçük ve okların zor yerleştirildiği görüldü; varsayılan artık üstten.
        /// </summary>
        public static bool Flat = true;
        private float _c;   // üstten görünümde hücre kenarı

        public BoardView(Transform parent, Level lv, float maxW, float maxH)
        {
            _lv = lv;
            int s = lv.W + lv.H;
            // genişlik: s·tw/2 + kenar; yükseklik: s·tw/4 + makine boyu (~0.9 tw)
            _tw = Mathf.Min(maxW * 2f / (s + 0.5f), (maxH - 20) / (s / 4f + 1.1f));
            if (Flat) { _c = Mathf.Min((maxW - 8) / lv.W, (maxH - 8) / lv.H); _tw = _c * 1.25f; }
            Root = Ui.Rect(parent, "Board");
            Root.sizeDelta = new Vector2(maxW, maxH);
            _cells = Ui.Rect(Root, "Cells").Stretch();
            _trail = Ui.Rect(Root, "Trail").Stretch();
            _parts = Ui.Rect(Root, "Parts").Stretch();
            _fx = Ui.Rect(Root, "Fx").Stretch();
            float cx = (lv.W - lv.H) * _tw / 4f;
            float cy = -(lv.W + lv.H - 2) * _tw / 8f;
            _center = new Vector2(-cx, -cy - _tw * 0.12f);
            if (Flat) _center = new Vector2(-(lv.W - 1) * _c / 2f, (lv.H - 1) * _c / 2f);
            var catcher = Root.gameObject.AddComponent<Image>();
            catcher.color = new Color(0, 0, 0, 0);
            var input = Root.gameObject.AddComponent<BoardInput>();
            input.Board = this;
        }

        public Vector2 CellPos(Pos p) => Flat ? _center + new Vector2(p.X * _c, -p.Y * _c) : _center + new Vector2((p.X - p.Y) * _tw / 2f, -(p.X + p.Y) * _tw / 4f);

        /// <summary>Kök yerel koordinatından hücre (karonun üst yüzü, slab yüksekliği dahil).</summary>
        public Pos? CellAt(Vector2 local)
        {
            var d = local - _center;
            if (Flat)
            {
                int fx = Mathf.FloorToInt(d.x / _c + 0.5f), fy = Mathf.FloorToInt(-d.y / _c + 0.5f);
                if (fx < 0 || fy < 0 || fx >= _lv.W || fy >= _lv.H) return null;
                return new Pos(fx, fy);
            }
            float lift = _tw * 14f / 128f;
            d.y -= lift;
            float a = d.x / (_tw / 2f), b = -d.y / (_tw / 4f);
            int x = Mathf.FloorToInt((a + b) / 2f + 0.5f), y = Mathf.FloorToInt((b - a) / 2f + 0.5f);
            if (x < 0 || y < 0 || x >= _lv.W || y >= _lv.H) return null;
            return new Pos(x, y);
        }

        public bool ScreenToCell(Vector2 screen, out Pos? cell)
        {
            cell = null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var local)) return false;
            cell = CellAt(local);
            return true;
        }

        private Image TileImage(Transform parent, string spriteName, string name)
        {
            var rt = Ui.Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = spriteName == null ? null : Art.Tile(spriteName);
            img.enabled = img.sprite != null;
            img.raycastTarget = false;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            if (Flat)
            {
                rt.pivot = new Vector2(0.5f, 0.5f);
                bool obj = spriteName != null && spriteName.StartsWith("machines/");
                img.preserveAspect = obj;
                rt.sizeDelta = obj ? new Vector2(_c * 1.12f, _c * 1.12f) : new Vector2(_c, _c);
                if (obj) rt.anchoredPosition = new Vector2(0, _c * 0.06f);
                if (spriteName != null && spriteName.StartsWith("flat/")) img.sprite = Art.Get(spriteName);
                img.enabled = img.sprite != null;
                return img;
            }
            rt.pivot = new Vector2(0.5f, 0.25f);
            rt.sizeDelta = new Vector2(_tw * 160f / 128f, _tw * 200f / 128f);
            return img;
        }

        /// <summary>Tüm hücreleri yeniden çizer. placed: oyuncu + Çırak + start parçaları.</summary>
        public void Render(IList<Cell> placed, ICollection<Pos> prefill, ICollection<Pos> startCells)
        {
            Ui.Clear(_cells);
            _view.Clear();
            var byPos = new Dictionary<Pos, Cell>();
            foreach (var c in _lv.Cells) byPos[c.P] = c;
            foreach (var c in placed) byPos[c.P] = c;
            var order = new List<Pos>();
            for (int x = 0; x < _lv.W; x++) for (int y = 0; y < _lv.H; y++) order.Add(new Pos(x, y));
            foreach (var p in order.OrderBy(q => q.X + q.Y).ThenBy(q => q.X))
            {
                var holder = Ui.Rect(_cells, $"Cell {p.X},{p.Y}");
                holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 0.5f);
                holder.sizeDelta = Vector2.zero;
                holder.anchoredPosition = CellPos(p);
                byPos.TryGetValue(p, out var c);
                var (tile, decal) = Flat ? FlatSpriteFor(c) : SpriteFor(c);
                if (Flat) { var fi = TileImage(holder, "flat/floor", "Floor"); fi.color = FloorTint(((p.X + p.Y) & 1) == 0); }   // kata göre sakin, dama dokulu zemin
                var ti = TileImage(holder, tile, "Tile");
                if (c != null && (c.T == CellType.Belt || c.T == CellType.Corner)) ti.color = BeltTint;   // kata göre bant rengi
                var di = TileImage(holder, decal, "Decal");
                var oi = TileImage(holder, null, "Over");
                if (prefill.Contains(p)) { oi.sprite = Flat ? Art.Get("flat/over_prefill") : Art.Tile("overlays/prefill"); oi.enabled = true; }
                var bi = TileImage(holder, (prefill.Contains(p) && !Flat ? "overlays/lock" : null), "Badge");
                if (Flat && prefill.Contains(p)) { bi.sprite = Art.Icon("lock"); bi.enabled = true; var brt = (RectTransform)bi.transform; brt.sizeDelta = new Vector2(_c * 0.3f, _c * 0.3f); brt.anchoredPosition = new Vector2(_c * 0.32f, -_c * 0.32f); }
                _view[p] = (ti, di, oi, bi);
                if (c != null && c.T == CellType.Source)
                {
                    if (c.Count > 0)
                    {
                        var icon = Ui.Image(holder, Art.Part(c.EmitShape, c.EmitColor), _tw * 0.34f, _tw * 0.34f, "Emits");
                        ((RectTransform)icon.transform).anchoredPosition = Flat ? new Vector2(_c * 0.3f, _c * 0.3f) : new Vector2(0, _tw * 0.78f);
                    }
                    else ti.color = new Color(1, 1, 1, 0.45f);   // atölyede boş sandık
                }
                // Kesicinin üstünde hangi şekli yaptığı görünür (okuma bilmeyen çocuk için)
                if (c != null && c.T == CellType.Cutter && !string.IsNullOrEmpty(c.To))
                {
                    var icon = Ui.Image(holder, Art.Part(c.To, "none"), _tw * 0.3f, _tw * 0.3f, "Makes");
                    ((RectTransform)icon.transform).anchoredPosition = Flat ? new Vector2(_c * 0.3f, _c * 0.3f) : new Vector2(0, _tw * 0.8f);
                }
            }
        }

        public static (string tile, string decal) SpriteFor(Cell c)
        {
            if (c == null) return ("tiles/cell_empty", null);
            switch (c.T)
            {
                case CellType.Belt: return (c.Dir == 'E' || c.Dir == 'W' ? "tiles/belt_EW" : "tiles/belt_NS", "decals/arrow_" + c.Dir);
                case CellType.Corner: return ("tiles/corner_" + CornerKey(c.In, c.Out), $"decals/corner_arrow_{c.In}_{c.Out}");
                case CellType.Bridge: return ("tiles/bridge", null);
                case CellType.Wall: return ("tiles/wall", null);
                case CellType.Source: return ("machines/source", "decals/port_" + c.Dir);
                case CellType.Output: return ("machines/output", null);
                case CellType.Cutter: return ("machines/cutter", "decals/port_" + c.Dir);
                case CellType.Painter: return ("machines/painter_" + c.Color, "decals/port_" + c.Dir);
                case CellType.Joiner: return ("machines/joiner", "decals/port_" + c.Dir);
                case CellType.Splitter: return ("machines/splitter_" + c.Color, "decals/port_" + c.DirMatch);
                case CellType.Timer: return ("machines/timer", "decals/port_" + c.Dir);
                default: return ("tiles/cell_empty", null);
            }
        }

        /// <summary>Üstten görünüm karoları: bant/köşe/duvar/köprü düz çizim; makineler aynı resim (zemin üstünde nesne).</summary>
        public static (string tile, string decal) FlatSpriteFor(Cell c)
        {
            if (c == null) return (null, null);
            switch (c.T)
            {
                case CellType.Belt: return (c.Dir == 'E' || c.Dir == 'W' ? "flat/belt_EW" : "flat/belt_NS", "flat/arrow_" + c.Dir);
                case CellType.Corner: return ("flat/corner_" + CornerKey(c.In, c.Out), $"flat/corner_arrow_{c.In}_{c.Out}");
                case CellType.Bridge: return ("flat/bridge", null);
                case CellType.Wall: return ("flat/wall", null);
                default:
                    var (t, d) = SpriteFor(c);
                    return (t, d != null && d.StartsWith("decals/port_") ? "flat/port_" + d.Substring(12) : null);
            }
        }

        /// <summary>Köşe karosu adı: iki kenarın çifti (NE, ES, SW, WN).</summary>
        public static string CornerKey(char i, char o)
        {
            bool Has(char d) => i == d || o == d;
            if (Has('N') && Has('E')) return "NE";
            if (Has('E') && Has('S')) return "ES";
            if (Has('S') && Has('W')) return "SW";
            return "WN";
        }

        // ---- kat teması: zemin ve bant ----
        private int FloorNo => _lv.Id.StartsWith("k2") ? 2 : _lv.Id.StartsWith("k3") ? 3 : _lv.Id.StartsWith("ws") ? 0 : 1;
        /// <summary>Zemin: sakin, kata uygun iki tonlu dama (parçalar ve bantlar öne çıksın).</summary>
        private Color FloorTint(bool even)
        {
            var c = FloorNo == 2 ? new Color(1f, 0.94f, 0.95f) : FloorNo == 3 ? new Color(0.92f, 0.96f, 1f) : FloorNo == 0 ? new Color(0.95f, 0.98f, 0.93f) : new Color(0.98f, 0.96f, 0.92f);
            return even ? c : new Color(c.r * 0.955f, c.g * 0.955f, c.b * 0.955f, 1f);
        }
        /// <summary>Bant: 1. kat klasik metal, Şekerci pembe-krem, Tren Atölyesi mavi-çelik.</summary>
        private Color BeltTint => FloorNo == 2 ? new Color(1f, 0.68f, 0.78f) : FloorNo == 3 ? new Color(0.62f, 0.84f, 1f) : Color.white;

        /// <summary>Hat çalışırken bant okları akış yönünde kayar ve parlar (hareket hissi); durunca yerine döner.</summary>
        public void SetRunning(bool on, IEnumerable<Cell> cells)
        {
            foreach (var c in cells)
            {
                if (c == null || (c.T != CellType.Belt && c.T != CellType.Corner)) continue;
                if (!_view.TryGetValue(c.P, out var v) || v.decal == null || !v.decal.enabled) continue;
                var drt = (RectTransform)v.decal.transform; var img = v.decal;
                Fx.Kill(drt); drt.anchoredPosition = Vector2.zero; img.color = Color.white;
                if (!on) continue;
                var dir = c.T == CellType.Belt ? Dirs.Vec(c.Dir) : Dirs.Vec(c.Out);
                var step = new Vector2(dir.X, -dir.Y) * _c * 0.22f;
                March(drt, img, step, (c.P.X + c.P.Y) * 0.08f);
            }
        }
        private static void March(RectTransform rt, Image img, Vector2 step, float delay)
        {
            Fx.To(rt, 0.5f, Ease.Linear, t =>
            {
                if (rt == null) return;
                rt.anchoredPosition = Vector2.Lerp(-step, step, t);
                img.color = new Color(1, 1, 1, Mathf.Sin(t * Mathf.PI) * 0.6f + 0.4f);
            }, () => { if (rt != null) March(rt, img, step, 0); }, delay, "march");
        }

        public void SetOverlay(Pos p, string overlay)
        {
            if (!_view.TryGetValue(p, out var v)) return;
            v.over.sprite = overlay == null ? null : Flat ? Art.Get("flat/over_" + overlay) ?? Art.Get("flat/over_hint") : Art.Tile("overlays/" + overlay);
            v.over.enabled = v.over.sprite != null;
            v.over.color = Color.white;
        }

        public void Blink(Pos p, int times = 3)
        {
            if (!_view.TryGetValue(p, out var v)) return;
            v.over.sprite = Flat ? Art.Get("flat/over_hint") : Art.Tile("overlays/hint"); v.over.enabled = true;
            var img = v.over;
            Fx.To(img, 0.5f * times, Ease.Linear, k => { if (img != null) img.color = new Color(1, 1, 1, Mathf.Floor(k * times * 2) % 2 == 0 ? 1 : 0); },
                () => { if (img != null) img.enabled = false; });
            for (int i = 0; i < times; i++) Fx.To(img, 0.01f, Ease.Linear, _ => { }, () => Audio.Play("hint_blink", 0.7f), i * 0.5f, "blinkSnd" + i);
        }

        /// <summary>Hattaki ilk (en eski) parçanın görseli: robot onu taşır gibi izler.</summary>
        public RectTransform LeadPart()
        {
            int best = int.MaxValue; Image img = null;
            foreach (var kv in _partImgs) if (kv.Value != null && kv.Value.gameObject.activeInHierarchy && kv.Key < best) { best = kv.Key; img = kv.Value; }
            return img != null ? (RectTransform)img.transform : null;
        }
        public RectTransform CellRt(Pos p) => _view.TryGetValue(p, out var v) ? (RectTransform)v.tile.transform : null;

        public void PulseCell(Pos p)
        {
            if (!_view.TryGetValue(p, out var v)) return;
            Fx.Pop(v.tile.transform, 1.08f, 0.25f);
        }

        // ---------------- parçalar ----------------
        private Vector2 PartPos(Pos p) => Flat ? CellPos(p) : CellPos(p) + new Vector2(0, _tw * 0.30f);

        public void ClearParts() { Ui.Clear(_parts); _partImgs.Clear(); }

        /// <summary>Simülasyon durumunu parçalara yansıtır; konum değişimi dur saniyede kayar.</summary>
        public void SyncParts(IReadOnlyList<Part> parts, IEnumerable<Part> held, List<SimEvent> events, float dur)
        {
            var alive = new HashSet<int>(parts.Select(p => p.Id));
            foreach (var pk in events.Where(e => e.Kind == SimEventKind.Packed))
                if (_partImgs.TryGetValue(pk.PartId, out var img))
                {
                    var rt = (RectTransform)img.transform;
                    Fx.Move(rt, rt.anchoredPosition, PartPos(pk.To), dur, Ease.InOutQuad, 0, () => { if (rt != null) Fx.Scale(rt, 1, 0, 0.18f, Ease.InBack, 0, () => { if (rt != null) UnityEngine.Object.Destroy(rt.gameObject); }); });
                    _partImgs.Remove(pk.PartId);
                    Audio.Play("box_in");
                    Haptic.Medium();
                }
            var heldIds = new HashSet<int>(held.Select(h => h.Id));
            foreach (var id in _partImgs.Keys.ToList())
            {
                if (alive.Contains(id)) continue;
                var img = _partImgs[id];
                _partImgs.Remove(id);
                var rt = (RectTransform)img.transform;
                var moved = events.FirstOrDefault(e => e.PartId == id && e.Kind == SimEventKind.Move);
                if (moved.Kind == SimEventKind.Move) Fx.Move(rt, rt.anchoredPosition, PartPos(moved.To), dur, Ease.InOutQuad);
                Fx.Scale(rt, 1, heldIds.Contains(id) ? 0.7f : 0f, dur, Ease.InQuad, dur * 0.5f, () => { if (rt != null && !heldIds.Contains(id)) UnityEngine.Object.Destroy(rt.gameObject); });
                if (heldIds.Contains(id)) _heldImgs[id] = img;
            }
            foreach (var h in _heldImgs.Keys.ToList())
                if (!heldIds.Contains(h)) { if (_heldImgs[h] != null) UnityEngine.Object.Destroy(_heldImgs[h].gameObject); _heldImgs.Remove(h); }
            foreach (var p in parts)
            {
                if (!_partImgs.TryGetValue(p.Id, out var img))
                {
                    img = Ui.Image(_parts, Art.Part(p.Shape, p.Color), Flat ? _c * 0.62f : _tw * 0.5f, Flat ? _c * 0.62f : _tw * 0.5f, "Part " + p.Id);
                    var rt0 = (RectTransform)img.transform;
                    rt0.anchorMin = rt0.anchorMax = new Vector2(0.5f, 0.5f);
                    rt0.anchoredPosition = PartPos(p.Pos);
                    _partImgs[p.Id] = img;
                    Fx.PopIn(rt0, 0.25f);
                    continue;
                }
                var rt = (RectTransform)img.transform;
                var target = PartPos(p.Pos);
                if ((rt.anchoredPosition - target).sqrMagnitude > 1) Fx.Move(rt, rt.anchoredPosition, target, dur, Ease.InOutQuad);
                var want = Art.Part(p.Shape, p.Color);
                if (img.sprite != want) { var im = img; Fx.To(im, dur * 0.5f, Ease.Linear, _ => { }, () => { if (im != null) { im.sprite = want; Fx.Pop(im.transform); } }); }
            }
        }
        private readonly Dictionary<int, Image> _heldImgs = new Dictionary<int, Image>();

        /// <summary>Hata hücresine yakınlaşma hissi: tahta o hücreye doğru hafifçe büyür.</summary>
        public void ZoomTo(Pos? p, float scale = 1.25f)
        {
            var target = p.HasValue ? -CellPos(p.Value) * (scale - 1f) : Vector2.zero;
            var s0 = _cells.localScale.x;
            var from0 = _cells.anchoredPosition;
            foreach (var layer in new[] { _cells, _trail, _parts, _fx })
            {
                var l = layer;
                Fx.To(l, 0.3f, Ease.OutCubic, k =>
                {
                    float s = Mathf.Lerp(s0, p.HasValue ? scale : 1f, k);
                    l.localScale = new Vector3(s, s, 1);
                    l.anchoredPosition = Vector2.Lerp(from0, target, k);
                }, null, 0, "zoom");
            }
        }

        public RectTransform FxLayer => _fx;

        /// <summary>Hücrenin FX katmanındaki konumu (kutlama, halka).</summary>
        public Vector2 FxPos(Pos p) => Flat ? CellPos(p) : CellPos(p) + new Vector2(0, _tw * 0.12f);

        // ---------------- yol önizlemesi (hayalet top) ----------------
        private Pos? _trailFail;

        /// <summary>
        /// Başlat'a basmadan parçanın gideceği yol: hücreler arası noktalar sırayla yanıp söner.
        /// fail: parçanın düşeceği/takılacağı hücre (kırmızı halka). Boş liste: önizleme yok.
        /// </summary>
        public void ShowTrail(IList<(Pos from, Pos to)> moves, Pos? fail, bool success)
        {
            Ui.Clear(_trail);
            if (_trailFail.HasValue && _view.ContainsKey(_trailFail.Value)) SetOverlay(_trailFail.Value, null);
            _trailFail = null;
            if (moves == null) return;
            var col = success ? Theme.Green : Theme.Yellow;
            int i = 0;
            foreach (var (a, b) in moves)
            {
                for (int k = 1; k <= 2; k++)
                {
                    var pos = Vector2.Lerp(PartPos(a), PartPos(b), k / 3f) - (Flat ? Vector2.zero : new Vector2(0, _tw * 0.16f));
                    var d = Ui.Image(_trail, Art.Dot, _tw * 0.13f, _tw * 0.13f, "TrailDot");
                    var rt = (RectTransform)d.transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = pos;
                    d.color = Theme.A(col, 0.9f);
                    float phase = i * 0.12f;
                    var img = d;
                    Fx.To(img, 1.4f, Ease.Linear, t => { if (img != null) img.color = Theme.A(col, 0.35f + 0.6f * Mathf.Abs(Mathf.Sin((t * 1.4f - phase) * 2.2f))); }, null, 0, "trail");
                    Breathe(img.transform, phase);
                    i++;
                }
            }
            if (fail.HasValue && !success)
            {
                _trailFail = fail;
                var ring = Ui.Image(_trail, Art.Ring, Flat ? _c * 0.9f : _tw * 0.62f, Flat ? _c * 0.9f : _tw * 0.31f, "FailRing");
                var rt = (RectTransform)ring.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = CellPos(fail.Value);
                ring.color = Theme.A(Theme.Red, 0.9f);
                Fx.Pulse(ring, Theme.A(Theme.Red, 0.35f), Theme.A(Theme.Red, 0.95f), 0.8f);
            }
        }

        private static void Breathe(Transform t, float phase)
        {
            Fx.To(t, 1.2f, Ease.Linear, k => { if (t != null) { float s = 1f + 0.18f * Mathf.Sin((k * 1.2f + phase) * 5f); t.localScale = new Vector3(s, s, 1); } }, () => { if (t != null) Breathe(t, phase); }, 0, "br");
        }

        // ---------------- dokunma halkası (rehber) ----------------
        private RectTransform _pointer;

        /// <summary>Çocuğa "buraya dokun / buradan başla" gösteren genişleyen halka. null: gizle.</summary>
        public void ShowPointer(Pos? p)
        {
            if (_pointer != null) UnityEngine.Object.Destroy(_pointer.gameObject);
            _pointer = null;
            if (!p.HasValue) return;
            _pointer = Ui.Rect(_fx, "Pointer");
            _pointer.anchorMin = _pointer.anchorMax = new Vector2(0.5f, 0.5f);
            _pointer.anchoredPosition = CellPos(p.Value);
            for (int i = 0; i < 2; i++)
            {
                var ring = Ui.Image(_pointer, Art.Ring, Flat ? _c * 1.1f : _tw * 0.9f, Flat ? _c * 1.1f : _tw * 0.45f, "Ring");
                ((RectTransform)ring.transform).anchoredPosition = Vector2.zero;
                var r = ring; float delay = i * 0.6f;
                Loop(r, delay);
            }
            var dot = Ui.Image(_pointer, Art.Dot, _tw * 0.22f, _tw * 0.22f, "Finger");
            dot.color = Theme.A(Color.white, 0.95f);
            ((RectTransform)dot.transform).anchoredPosition = new Vector2(0, _tw * 0.05f);
            Fx.Breathe(dot.transform, 0.15f, 0.9f);
        }

        private static void Loop(Image r, float delay)
        {
            Fx.To(r, 1.2f, Ease.OutCubic, k =>
            {
                if (r == null) return;
                float s = 0.5f + 0.8f * k;
                r.transform.localScale = new Vector3(s, s, 1);
                r.color = new Color(1, 1, 1, 1 - k);
            }, () => { if (r != null) Loop(r, 0); }, delay, "ring");
        }

        /// <summary>Başarı: çıkış kutusu zıplar, konfeti saçılır.</summary>
        public void Celebrate(Pos output)
        {
            if (_view.TryGetValue(output, out var v)) { Fx.Pop(v.tile.transform, 1.3f, 0.45f); Fx.Pop(v.tile.transform, 1.15f, 0.35f, 0.5f); }
            Fx.Confetti(_fx, FxPos(output), 60, 1.2f);
            Fx.Sparkles(_fx, FxPos(output), 12, Theme.Yellow, _tw * 1.2f);
        }
    }

    /// <summary>Tahta girdisi: dokunma = OnTap, sürükleme eşiği aşılınca OnDragStart/Move/End.</summary>
    public sealed class BoardInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        public BoardView Board;
        private Pos? _down;
        private bool _dragging;

        public void OnPointerDown(PointerEventData e)
        {
            Board.ScreenToCell(e.position, out _down);
            _dragging = false;
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (_down == null) return;
            _dragging = true;
            Board.OnDragStart?.Invoke(_down.Value, e.position);
        }

        public void OnDrag(PointerEventData e) { if (_dragging && _down.HasValue) Board.OnDragMove?.Invoke(_down.Value, e.position); }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            Board.ScreenToCell(e.position, out var cell);
            Board.OnDragEnd?.Invoke(cell, e.position);
            _down = null;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (_dragging) return;
            if (_down.HasValue) { Board.ScreenToCell(e.position, out var up); if (up.HasValue && up.Value == _down.Value) Board.OnTap?.Invoke(up.Value); }
            _down = null;
        }
    }
}
