using System.Collections.Generic;
using System.Text;
using MinikFabrika.Core;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// Sağdan sola metin (Arapça). Text.text'e mantıksal sırada yazılır; bu bileşen harfleri birleştirir,
    /// satırları kutu genişliğine göre böler ve her satırı görsel sıraya çevirir. Metin ya da genişlik
    /// değişince yeniden hesaplar (uGUI kendi satır kırmasını tersine çevrilmiş metinde yanlış yapar).
    /// </summary>
    [RequireComponent(typeof(Text))]
    public sealed class RtlText : MonoBehaviour, ILayoutElement
    {
        // Yerleşim: tercih edilen genişlik her zaman tek satırlık (bölünmemiş) metne göre bildirilir; yoksa bir kez
        // bölünen metin daralmış genişlikte kalır (kısır döngü). Yükseklik Text'in kendi hesabına bırakılır.
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        public float minWidth => -1;
        public float preferredWidth => string.IsNullOrEmpty(_logical) || _t == null ? -1 : Measure(Arabic.Shape(_logical).Replace('\n', ' '));
        public float flexibleWidth => -1;
        public float minHeight => -1;
        public float preferredHeight => -1;
        public float flexibleHeight => -1;
        public int layoutPriority => 1;

        private Text _t;
        private string _out, _logical;
        private float _w = -1;
        private readonly TextGenerator _gen = new TextGenerator();

        private void Awake() => _t = GetComponent<Text>();

        private void LateUpdate()
        {
            if (_t == null) return;
            float w = ((RectTransform)transform).rect.width;
            bool changed = _t.text != _out;
            if (!changed && Mathf.Abs(w - _w) < 0.5f) return;
            if (changed) _logical = _t.text;
            _w = w;
            _out = Layout(_logical, w);
            _t.text = _out;
        }

        private string Layout(string logical, float width)
        {
            if (string.IsNullOrEmpty(logical)) return logical;
            var shaped = Arabic.Shape(logical);
            if (_t.horizontalOverflow == HorizontalWrapMode.Overflow || width <= 1) return Join(shaped.Split('\n'));
            // Satır kırma: biçimlenmiş (ama ters çevrilmemiş) metni ölç; kelime sınırlarından böl
            var lines = new List<string>();
            foreach (var para in shaped.Split('\n'))
            {
                var words = para.Split(' ');
                var cur = new StringBuilder();
                foreach (var word in words)
                {
                    var test = cur.Length == 0 ? word : cur + " " + word;
                    if (cur.Length > 0 && Measure(test) > width) { lines.Add(cur.ToString()); cur.Clear(); cur.Append(word); }
                    else { cur.Clear(); cur.Append(test); }
                }
                lines.Add(cur.ToString());
            }
            return Join(lines);
        }

        private static string Join(IEnumerable<string> lines)
        {
            var sb = new StringBuilder();
            foreach (var l in lines) { if (sb.Length > 0) sb.Append('\n'); sb.Append(Arabic.Visual(l)); }
            return sb.ToString();
        }

        private float Measure(string s)
        {
            var set = _t.GetGenerationSettings(new Vector2(100000, 1000));
            return _gen.GetPreferredWidth(s, set) / _t.pixelsPerUnit;
        }
    }
}
