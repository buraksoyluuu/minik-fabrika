using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>
    /// İlk oturum kuralı: Vida bir şey söylediğinde, o şeyin ekranda NEREDE olduğu da gösterilir.
    /// Coach.Hand: hedefin altından yukarı dokunan, zıplayan el (okuma bilmeyen çocuk için).
    /// </summary>
    public static class Coach
    {
        /// <summary>Hedefin alt ortasına yukarıyı gösteren zıplayan el koyar (hedefle birlikte yok olur).</summary>
        public static Image Hand(Transform target, float size)
        {
            var h = Ui.Image(target, Art.Icon("hand"), size, size, "CoachHand"); h.raycastTarget = false;
            var rt = (RectTransform)h.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(size * 0.15f, size * 0.35f);
            // yerleşim düzenine (layout) karışmasın: düzen grubu olmayan ilk üst katmana taşı (konum korunur)
            h.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Transform up = target.parent;
            while (up != null && up.GetComponent<LayoutGroup>() != null) up = up.parent;
            if (up != null) { rt.SetParent(up, true); rt.SetAsLastSibling(); }
            Fx.To(h, 0.05f, Ease.Linear, _ => { }, () => { if (rt != null) rt.SetAsLastSibling(); }, 0, "top");   // sonradan eklenen kartların da üstünde kal
            Bob(rt, rt.anchoredPosition, size * 0.18f);
            return h;
        }

        /// <summary>Serbest konumlu el (ör. dükkân istasyonları): ebeveyn içinde verilen noktayı gösterir.</summary>
        public static Image HandAt(RectTransform parent, float size)
        {
            var h = Ui.Image(parent, Art.Icon("hand"), size, size, "CoachHand"); h.raycastTarget = false;
            var rt = (RectTransform)h.transform; rt.pivot = new Vector2(0.5f, 1f);
            h.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return h;
        }

        public static void Place(Image hand, RectTransform target)
        {
            if (hand == null || target == null) return;
            var rt = (RectTransform)hand.transform;
            rt.anchorMin = target.anchorMin; rt.anchorMax = target.anchorMax;   // istasyonlarla aynı çapa (yoksa ekran dışına düşer)
            var targetPos = target.anchoredPosition; float targetH = target.sizeDelta.y;
            var p = targetPos + new Vector2(rt.sizeDelta.x * 0.15f, -targetH * 0.15f);
            Fx.Kill(rt); rt.anchoredPosition = p; rt.SetAsLastSibling();
            Bob(rt, p, rt.sizeDelta.y * 0.18f);
        }

        private static void Bob(RectTransform rt, Vector2 basePos, float amp)
        {
            Fx.To(rt, 0.7f, Ease.Linear, t =>
            {
                if (rt == null) return;
                rt.anchoredPosition = basePos + new Vector2(0, -amp * Mathf.Abs(Mathf.Sin(t * Mathf.PI)));
            }, () => { if (rt != null) Bob(rt, basePos, amp); }, 0, "bob");
        }
    }
}
