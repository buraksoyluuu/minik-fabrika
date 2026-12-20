using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MinikFabrika.Game
{
    /// <summary>Ekran temel sınıfı. Build kökün içine kurar; Tick her karede (sayaçlar için).</summary>
    public abstract class UiScreen
    {
        protected App App => App.I;
        public RectTransform Root { get; internal set; }
        /// <summary>Ekran kapandı (yerine başka ekran geldi). Gecikmeli işler bu ekrana bağlıysa artık çalışmaz.</summary>
        public bool Closed { get; internal set; }
        public abstract void Build(RectTransform root);
        public virtual void Tick() { }
        public virtual void OnClose() { }
        /// <summary>Android geri tuşu. true = ele alındı.</summary>
        public virtual bool OnBack() => false;
    }

    /// <summary>Tek aktif ekran + üstünde modallar + toast. Ekran değişince eskisi yok edilir.</summary>
    public sealed class Navigator
    {
        private readonly App _app;
        private readonly RectTransform _screenLayer;
        private readonly RectTransform _modalLayer;
        private readonly RectTransform _toastLayer;
        private readonly RectTransform _overlay;
        private readonly List<RectTransform> _modals = new List<RectTransform>();
        public UiScreen Current { get; private set; }

        /// <summary>Sürüklenen parça gibi üst katman görselleri için (ekranın üstünde, modalın altında).</summary>
        public RectTransform Overlay => _overlay;
        /// <summary>Ekran katmanı (Juice.Shake bunu sarsar).</summary>
        public RectTransform ScreenLayer => _screenLayer;

        public Navigator(App app, RectTransform safeRoot, RectTransform canvasRoot)
        {
            _app = app;
            _screenLayer = Ui.Rect(safeRoot, "Screens").Stretch();
            _overlay = Ui.Rect(canvasRoot, "Overlay").Stretch();
            _modalLayer = Ui.Rect(canvasRoot, "Modals").Stretch();
            _toastLayer = Ui.Rect(canvasRoot, "Toasts").Stretch();
            app.gameObject.AddComponent<NavigatorTicker>().Nav = this;
        }

        public bool HasModal => _modals.Count > 0;

        public void Show(UiScreen s)
        {
            CloseAllModals(); _queue.Clear();
            if (Current != null)
            {
                Speech.Stop();   // ekran değişince önceki ekranın konuşması susar (sesler üst üste binmesin)
                Current.Closed = true;
                Current.OnClose();
                // eski ekran hemen silinmez: yenisinin altında 0,2 sn'de söner (boş ekran parlaması olmasın)
                var old = Current.Root.gameObject;
                var og = old.GetComponent<CanvasGroup>() ?? old.AddComponent<CanvasGroup>();
                og.interactable = false; og.blocksRaycasts = false;
                old.transform.SetAsFirstSibling();
                Fx.Kill(old.transform);
                Fx.To(og, 0.2f, Ease.Linear, k => { if (og != null) og.alpha = 1 - k; }, () => { if (old != null) UnityEngine.Object.Destroy(old); }, 0, "leave");
            }
            Ui.Clear(_overlay);
            ToastY = 0.2f; _app.SetBackdropTop(null);
            var root = Ui.Rect(_screenLayer, s.GetType().Name).Stretch();
            s.Root = root;
            Current = s;
            Analytics.EnterMode(Analytics.ModeOf(s));
            s.Build(root);
            if (Current != s) return;   // Build içinde başka ekrana geçildi (ör. paydos bitmiş → ana ekran): eski ekranın zemin rengi yeni ekrana bulaşmasın
            // Çentik/durum çubuğu bölgesi ekranın zeminiyle aynı renk olsun
            for (int i = 0; i < root.childCount; i++)
            {
                var img = root.GetChild(i).GetComponent<Image>();
                if (img != null && img.color.a > 0.9f) { _app.SetBackdrop(img.color); break; }
            }
            // Geçiş: yeni ekran hafifçe aşağıdan kayarak ve belirerek gelir.
            var g = root.gameObject.AddComponent<CanvasGroup>();
            Fx.Fade(g, 0, 1, 0.2f);
            Fx.To(root, 0.28f, Ease.OutCubic, k => { if (root != null) { root.offsetMin = new Vector2(0, -36 * (1 - k)); root.offsetMax = new Vector2(0, -36 * (1 - k)); } }, null, 0, "enter");
        }

        // 1.6.5: kendiliğinden açılan pencereler sıraya girer (oyun kaydı: rozet → takvim → puan zinciri üst üste biniyordu).
        // Ekranda pencere varken bekler; son pencere kapanınca 0,6 sn sonra sıradaki açılır. Ekran değişince sıra boşalır.
        private readonly List<(UiScreen owner, Action run)> _queue = new List<(UiScreen, Action)>();
        private float _queueWait;
        public void Queue(Action run) { if (run != null) _queue.Add((Current, run)); }
        private void TickQueue()
        {
            if (_queue.Count == 0) return;
            if (HasModal) { _queueWait = 0.6f; return; }
            if ((_queueWait -= Time.unscaledDeltaTime) > 0) return;
            var (owner, run) = _queue[0]; _queue.RemoveAt(0);
            if (owner == Current && owner != null && !owner.Closed) run();
            _queueWait = 0.6f;
        }

        internal void Tick()
        {
            TickQueue();
            Current?.Tick();
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (HasModal) return; // modal kendi butonlarıyla kapanır
                Current?.OnBack();
            }
        }

        /// <summary>Boş modal kartı açar; içeriği çağıran doldurur. Dönen kart kökü (VStack).</summary>
        public RectTransform Modal(bool dimTapCloses = false)
        {
            var dim = Ui.Panel(_modalLayer, "Modal", Theme.Dim);
            _modals.Add(dim);
            if (dimTapCloses)
            {
                // Ayrı kardeş "yakalayıcı": karta tıklama üst nesneye kabarıp modalı kapatmasın.
                var catcher = Ui.Box(dim, "Catcher", new Color(0, 0, 0, 0));
                ((RectTransform)catcher.transform).Stretch();
                catcher.gameObject.AddComponent<Button>().onClick.AddListener(() => Close(dim));
            }
            var card = Ui.Card(dim, 28, 52);
            card.anchorMin = new Vector2(0.06f, 0.5f);
            card.anchorMax = new Vector2(0.94f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.GetComponent<Image>().color = Theme.Cream;
            var fit = card.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            card.gameObject.AddComponent<FitScreen>();   // 1.6.5: uzun kart (gün sonu) ekrana sığmazsa orantılı küçülür
            // Açılış: karartma belirir, kart esneyerek büyür.
            var dg = dim.gameObject.AddComponent<CanvasGroup>();
            Fx.Fade(dg, 0, 1, 0.18f);
            card.localScale = new Vector3(0.86f, 0.86f, 1);
            Fx.Scale(card, 0.86f, 1f, 0.34f, Ease.OutBack);
            return card;
        }

        public void Close(RectTransform modalOrCard)
        {
            var t = modalOrCard;
            while (t != null && !_modals.Contains(t)) t = t.parent as RectTransform;
            if (t == null) return;
            _modals.Remove(t);
            UnityEngine.Object.Destroy(t.gameObject);
        }

        public void CloseAllModals()
        {
            foreach (var m in _modals) if (m != null) UnityEngine.Object.Destroy(m.gameObject);
            _modals.Clear();
        }

        /// <summary>
        /// İki seçenekli onay. İkinci buton (vazgeç) birinciyle eşit boyda; çocuğu bir seçeneğe itmez.
        /// </summary>
        public void Confirm(string title, string body, string yes, Action onYes, string no, Action onNo)
        {
            var card = Modal();
            Ui.Label(card, title, 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            if (!string.IsNullOrEmpty(body)) Ui.Label(card, body, 38, Theme.InkSoft, TextAnchor.MiddleCenter, false, -1);
            Ui.Button(card, yes, () => { Close(card); onYes?.Invoke(); });
            if (no != null) Ui.Button(card, no, () => { Close(card); onNo?.Invoke(); }, Theme.Neutral, Theme.Ink);
        }

        public void Choice(string title, string body, (string label, Action action)[] options)
        {
            var card = Modal();
            Ui.Label(card, title, 52, Theme.Ink, TextAnchor.MiddleCenter, true);
            if (!string.IsNullOrEmpty(body)) Ui.Label(card, body, 38, Theme.InkSoft);
            for (int i = 0; i < options.Length; i++)
            {
                var (label, action) = options[i];
                Ui.Button(card, label, () => { Close(card); action?.Invoke(); },
                    i == 0 ? Theme.Primary : Theme.Neutral, Theme.Ink);
            }
        }

        /// <summary>Bildirim şeridinin ekrandaki yüksekliği (0 = alt, 1 = üst). Her ekran, oyun alanını örtmeyen
        /// kendi güvenli bölgesini verir; ekran değişince varsayılana (0,2) döner.</summary>
        public float ToastY = 0.2f;

        public void Toast(string text, float seconds = 2.2f)
        {
            Ui.Clear(_toastLayer); // üst üste binmesin
            var box = Ui.Box(_toastLayer, "Toast", Theme.A(Theme.Ink, 0.94f));
            var rt = (RectTransform)box.transform;
            // ToastY ekranın (güvenli alanın) kesridir; şerit tuvalin tamamında durduğu için çentik/ana çubuk payı eklenir
            float ty = ToastY;
            if (_screenLayer.parent is RectTransform safe) ty = Mathf.Lerp(safe.anchorMin.y, safe.anchorMax.y, ToastY);
            rt.anchorMin = new Vector2(0.08f, ty);   // ekranın güvenli bölgesi (kova, parça, oyuncak örtülmez)
            rt.anchorMax = new Vector2(0.92f, ty);
            rt.sizeDelta = new Vector2(0, 130);
            box.raycastTarget = false;
            var t = Ui.Label(box.transform, text, 44, Color.white, TextAnchor.MiddleCenter);
            ((RectTransform)t.transform).Stretch(28, 0, 28, 0);
            var g = box.gameObject.AddComponent<CanvasGroup>();
            Fx.Fade(g, 0, 1, 0.18f);
            Fx.Move(rt, new Vector2(0, -60), Vector2.zero, 0.3f, Ease.OutBack);
            Fx.To(g, 0.25f, Ease.OutQuad, k => g.alpha = 1 - k, () => { if (box != null) UnityEngine.Object.Destroy(box.gameObject); }, seconds, "out");
        }
    }

    /// <summary>Kart ekrandan uzunsa ölçeği küçültür (açılış animasyonunun ölçeğiyle çarpılır).</summary>
    public sealed class FitScreen : MonoBehaviour
    {
        private float _base = 1f, _written = -1f;
        private void LateUpdate()
        {
            var rt = (RectTransform)transform; var parent = rt.parent as RectTransform;
            if (parent == null || rt.rect.height <= 1) return;
            // bu karede ölçeği başkası (açılış/pop animasyonu) yazdıysa o temel ölçektir; yoksa önceki temel sürer
            if (!Mathf.Approximately(rt.localScale.x, _written)) _base = rt.localScale.x;
            float fit = Mathf.Min(1f, parent.rect.height * 0.96f / rt.rect.height);
            _written = _base * fit;
            rt.localScale = new Vector3(_written, _written, 1);
        }
    }

    public sealed class NavigatorTicker : MonoBehaviour
    {
        public Navigator Nav;
        private void Update() => Nav?.Tick();
    }
}
