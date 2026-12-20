// Unity IAP 4.x imza taslağı: yalnız tip kontrolü için (MF_IAP tanımlıyken Shop.cs derlensin diye)
using System;
namespace UnityEngine.Purchasing
{
    public enum ProductType { Consumable, NonConsumable, Subscription }
    public enum PurchaseProcessingResult { Complete, Pending }
    public enum PurchaseFailureReason { PurchasingUnavailable, ExistingPurchasePending, ProductUnavailable, SignatureInvalid, UserCancelled, PaymentDeclined, DuplicateTransaction, Unknown }
    public enum InitializationFailureReason { PurchasingUnavailable, NoProductsAvailable, AppNotKnown }
    public interface IPurchasingModule { }
    public sealed class StandardPurchasingModule : IPurchasingModule { public static StandardPurchasingModule Instance() => null; }
    public sealed class ConfigurationBuilder { public static ConfigurationBuilder Instance(IPurchasingModule m) => null; public ConfigurationBuilder AddProduct(string id, ProductType t) => this; }
    public sealed class ProductDefinition { public string id; }
    public sealed class ProductMetadata { public string localizedPriceString; public decimal localizedPrice; public string isoCurrencyCode; }
    public sealed class Product { public ProductDefinition definition; public ProductMetadata metadata; public bool hasReceipt; public string transactionID; }
    public sealed class ProductCollection { public Product WithID(string id) => null; public Product[] all => new Product[0]; }
    public interface IStoreController { ProductCollection products { get; } void InitiatePurchase(string id); }
    public interface IStoreExtension { }
    public interface IExtensionProvider { T GetExtension<T>() where T : IStoreExtension; }
    public interface IAppleExtensions : IStoreExtension { void RestoreTransactions(Action<bool, string> cb); void RegisterPurchaseDeferredListener(Action<Product> cb); }
    public interface IGooglePlayStoreExtensions : IStoreExtension { void RestoreTransactions(Action<bool, string> cb); }
    public sealed class PurchaseEventArgs { public Product purchasedProduct; }
    public interface IStoreListener
    {
        void OnInitialized(IStoreController controller, IExtensionProvider extensions);
        void OnInitializeFailed(InitializationFailureReason error);
        void OnInitializeFailed(InitializationFailureReason error, string message);
        PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs e);
        void OnPurchaseFailed(Product product, PurchaseFailureReason reason);
    }
    public interface IDetailedStoreListener : IStoreListener { void OnPurchaseFailed(Product product, Extension.PurchaseFailureDescription d); }
    public static class UnityPurchasing { public static void Initialize(IDetailedStoreListener l, ConfigurationBuilder b) { } }
}
namespace UnityEngine.Purchasing.Extension
{
    public sealed class PurchaseFailureDescription { public PurchaseFailureReason reason; }
}
