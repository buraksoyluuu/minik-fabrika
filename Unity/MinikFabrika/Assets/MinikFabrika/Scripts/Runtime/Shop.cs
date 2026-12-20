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
        /// <summary>Tema paketleri (tek seferlik) ve "Hepsi + reklamsız" paketi.</summary>
        public const string PackPrefix = "minikfabrika.pack.", AllId = "minikfabrika.allpacks";
        public static string PackId(string pack) => pack == "all" ? AllId : PackPrefix + pack;
        private static readonly System.Collections.Generic.Dictionary<string, string> _prices = new System.Collections.Generic.Dictionary<string, string>();
        /// <summary>Mağazanın yerel fiyat yazısı (yüklenmediyse boş).</summary>
        public static string PriceOf(string productId) => _prices.TryGetValue(productId, out var v) ? v : "";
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
                foreach (var pk in Core.Tasarim.Packs) b.AddProduct(PackId(pk.id), ProductType.NonConsumable);
                b.AddProduct(AllId, ProductType.NonConsumable);
                foreach (var cp in Core.CoinPacks.All) b.AddProduct(cp.id, ProductType.Consumable);   // 1.6.5: ebeveynin aldığı jeton paketleri
                UnityPurchasing.Initialize(_listener, b);
            }
            catch (Exception e) { Debug.LogWarning("[Shop] " + e.Message); }
#endif
        }

        public static void BuyFull(Action<Result> done) => Buy(FullId, done);

        /// <summary>Herhangi bir ürünü satın al (yalnız ebeveyn kapısının arkasından çağrılır).</summary>
        public static void Buy(string productId, Action<Result> done)
        {
#if MF_IAP
            if (!Ready || _ctrl == null || _ctrl.products.WithID(productId) == null) { done?.Invoke(Result.Unavailable); return; }
            _onBuy = done;
            Analytics.Track("iap_start", ("product", productId));
            _ctrl.InitiatePurchase(productId);
#else
            done?.Invoke(Result.Unavailable);
#endif
        }

        /// <summary>iOS: geri yükle düğmesi (mağaza kuralı). Android'de satın alımlar açılışta kendiliğinden gelir.</summary>
        public static void Restore(Action<bool> done)
        {
#if MF_IAP
            if (!Ready || _ext == null) { done?.Invoke(false); return; }
            bool before = App.I.Profile.Full || App.I.Profile.Packs.Count > 0;
            Action<bool, string> cb = (ok, _) => Main(() => { Sync(); var pp = App.I.Profile; done?.Invoke((pp.Full || pp.Packs.Count > 0) && (ok || before)); });
            if (Application.platform == RuntimePlatform.IPhonePlayer) _ext.GetExtension<IAppleExtensions>().RestoreTransactions(cb);
            else _ext.GetExtension<IGooglePlayStoreExtensions>().RestoreTransactions(cb);
#else
            done?.Invoke(false);
#endif
        }

        private static void Unlock() => Grant(FullId);

        /// <summary>Ürünün karşılığını profile işle (tekrar çağrılırsa zararsız).</summary>
        private static void Grant(string id)
        {
            var p = App.I.Profile;
            bool changed = false;
            if (id == FullId) { if (!p.Full) { p.Full = true; changed = true; } }
            else if (id == AllId) { if (!p.Full || p.Packs.Count < Core.Tasarim.Packs.Length) { Core.Tasarim.GrantPack(p, "all"); changed = true; } }
            else if (id.StartsWith(PackPrefix)) { var pk = id.Substring(PackPrefix.Length); if (!p.Packs.Contains(pk)) { Core.Tasarim.GrantPack(p, pk); changed = true; } }
            if (!changed) return;
            App.I.Save();
            Analytics.Track("iap_unlock", ("product", id));
            Changed?.Invoke();
        }

        /// <summary>Jeton paketi: aynı işlem kimliği iki kez gelirse ikinci kez verilmez.</summary>
        private static void GrantCoins(string id, string tx)
        {
            var p = App.I.Profile;
            if (!Core.CoinPacks.Grant(p, id, tx)) return;
            App.I.Save();
            Analytics.Track("iap_coins", ("product", id), ("coins", Core.CoinPacks.CoinsOf(id)));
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
            if (_ctrl == null) return;
            foreach (var pr in _ctrl.products.all)
            {
                if (pr == null) continue;
                var id = pr.definition.id;
                _prices[id] = pr.metadata?.localizedPriceString ?? "";
                if (id == FullId) Price = _prices[id];
                if (pr.hasReceipt && !Core.CoinPacks.Is(id)) Grant(id);   // tüketilebilir jeton yalnız ProcessPurchase'ta (işlem kimliğiyle) verilir
            }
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
                var pid = e.purchasedProduct.definition.id;
                var md = e.purchasedProduct.metadata;
                double price = md != null ? (double)md.localizedPrice : 0; string cur = md?.isoCurrencyCode ?? "";
                Main(() =>
                {
                    // yalnız ebeveynin başlattığı satın alma gelir olarak sayılır (geri yükleme / açılıştaki eski işlemler değil)
                    if (_onBuy != null) Analytics.Track("iap_purchase", ("product", pid), ("value", price), ("currency", cur));
                    if (Core.CoinPacks.Is(pid)) GrantCoins(pid, e.purchasedProduct.transactionID);
                    else Grant(pid);
                    _onBuy?.Invoke(Result.Ok); _onBuy = null;
                });
                return PurchaseProcessingResult.Complete;
            }
            public void OnPurchaseFailed(Product product, PurchaseFailureReason reason) => Fail(reason.ToString());
            public void OnPurchaseFailed(Product product, PurchaseFailureDescription d) => Fail(d.reason.ToString());
            private static void Fail(string why)
            {
                Analytics.Track("iap_fail", ("reason", why));
                Main(() => { _onBuy?.Invoke(why == "DuplicateTransaction" ? Result.Ok : Result.Failed); _onBuy = null; if (why == "DuplicateTransaction") Sync(); });
            }
        }
#endif
    }
}
