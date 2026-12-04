using System;
using UnityEngine;
#if MF_IAP
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;
#endif

namespace MinikFabrika.Game
{
    /// <summary>
    /// Tek seferlik "Tam sürüm" satın alması (Unity IAP; App Store + Google Play). Yalnız ebeveyn köşesinden
    /// çağrılır; çocuk ekranlarında fiyat ya da satın al düğmesi yoktur. Unity Gaming Services başlatılmaz
    /// (ek veri gönderimi yok); mağaza kendi makbuzunu tutar, açık/kapalı bilgisi profilde saklanır.
    /// </summary>
    public static class Shop
    {
        public const string FullId = "minikfabrika.full";
        public enum Result { Ok, Pending, Failed, Unavailable }

        public static bool Ready { get; private set; }
        public static string Price { get; private set; } = "";
        public static event Action Changed;

        private static Action<Result> _onBuy;

        public static void Init()
        {
#if MF_IAP
            if (_listener != null) return;
            try
            {
                _listener = new Listener();
                var b = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
                b.AddProduct(FullId, ProductType.NonConsumable);
                UnityPurchasing.Initialize(_listener, b);
            }
            catch (Exception e) { Debug.LogWarning("[Shop] " + e.Message); }
#endif
        }

        public static void BuyFull(Action<Result> done)
        {
#if MF_IAP
            if (!Ready || _ctrl == null) { done?.Invoke(Result.Unavailable); return; }
            _onBuy = done;
            Analytics.Track("iap_start", ("product", FullId));
            _ctrl.InitiatePurchase(FullId);
#else
            done?.Invoke(Result.Unavailable);
#endif
        }

        /// <summary>iOS: geri yükle düğmesi (mağaza kuralı). Android'de satın alımlar açılışta kendiliğinden gelir.</summary>
        public static void Restore(Action<bool> done)
        {
#if MF_IAP
            if (!Ready || _ext == null) { done?.Invoke(false); return; }
            bool before = App.I.Profile.Full;
            Action<bool, string> cb = (ok, _) => Main(() => { Sync(); done?.Invoke(App.I.Profile.Full && (ok || before)); });
            if (Application.platform == RuntimePlatform.IPhonePlayer) _ext.GetExtension<IAppleExtensions>().RestoreTransactions(cb);
            else _ext.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions(cb);
#else
            done?.Invoke(false);
#endif
        }

        private static void Unlock()
        {
            var p = App.I.Profile;
            if (p.Full) return;
            p.Full = true; App.I.Save();
            Analytics.Track("iap_unlock", ("product", FullId));
            Changed?.Invoke();
        }

        // Mağaza geri çağrıları her zaman ana iş parçacığında gelir, ama emin olmak için kuyruğa al
        private static void Main(Action a) { if (App.I != null) App.I.RunNextFrame(a); else a(); }

#if MF_IAP
        private static IStoreController _ctrl;
        private static IExtensionProvider _ext;
        private static Listener _listener;

        private static void Sync()
        {
            var pr = _ctrl?.products.WithID(FullId);
            if (pr == null) return;
            Price = pr.metadata?.localizedPriceString ?? "";
            if (pr.hasReceipt) Unlock();
            Changed?.Invoke();
        }

        private sealed class Listener : IDetailedStoreListener
        {
            public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
            {
                _ctrl = controller; _ext = extensions; Ready = true;
                try
                {
                    // "Satın almayı sor" (Aile Paylaşımı): onay beklenirken çocuğa bekleme kartı gösterilir
                    extensions.GetExtension<IAppleExtensions>()?.RegisterPurchaseDeferredListener(_ => Main(() => { _onBuy?.Invoke(Result.Pending); _onBuy = null; }));
                }
                catch (Exception) { }
                Main(Sync);
            }
            public void OnInitializeFailed(InitializationFailureReason error) => Debug.LogWarning("[Shop] " + error);
            public void OnInitializeFailed(InitializationFailureReason error, string message) => Debug.LogWarning($"[Shop] {error} {message}");
            public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e)
            {
                if (e.purchasedProduct.definition.id == FullId) Main(() => { Unlock(); _onBuy?.Invoke(Result.Ok); _onBuy = null; });
                return PurchaseProcessingResult.Complete;
            }
            public void OnPurchaseFailed(Product product, PurchaseFailureReason reason) => Fail(reason.ToString());
            public void OnPurchaseFailed(Product product, PurchaseFailureDescription d) => Fail(d.reason.ToString());
            private static void Fail(string why)
            {
                Analytics.Track("iap_fail", ("reason", why));
                Main(() => { _onBuy?.Invoke(why == "DuplicateTransaction" ? Result.Ok : Result.Failed); _onBuy = null; if (why == "DuplicateTransaction") Unlock(); });
            }
        }
#endif
    }
}
