using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Core;
using Unity.Services.Core.Environments;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Security;

public class StorePage : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private bool useCatalog = true;

    // Public Events for UI / Inventory to listen to
    public static event Action<List<Product>> OnStoreReady;
    public static event Action<Product> OnPurchaseSuccess;
    public static event Action<string, string> OnPurchaseFailedEvent; // (productId, reason)

    private StoreController _storeController;
    private CrossPlatformValidator _validator;
    private bool _isPurchasingInProgress;

    // Guard against duplicate fulfillment
    private readonly HashSet<string> _processedTransactionIds = new();

    private async void Awake()
    {
        await InitializeAsync();
    }

    private void OnDestroy()
    {
        UnsubscribeIAPEvents();
    }

    #region Initialization

    private async Task InitializeAsync()
    {
        try
        {
            var options = new InitializationOptions();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            options.SetEnvironmentName("test");
#else
            options.SetEnvironmentName("production");
#endif

            // 1. Initialize Core Services
            await UnityServices.InitializeAsync(options);

            // 2. Setup Receipt Validator
            InitializeReceiptValidator();

            // 3. Obtain Store Controller & Bind Events
            _storeController = UnityIAPServices.StoreController();
            SubscribeIAPEvents();

            // 4. Connect to platform store
            await _storeController.Connect();

            // 5. Build and fetch product definitions
            List<ProductDefinition> products = useCatalog
                ? BuildProductDefinitionsFromCatalog()
                : BuildProductDefinitionsManually();

            if (products.Count > 0)
            {
                _storeController.FetchProducts(products);
            }
            else
            {
                Debug.LogWarning("[IAP] No products configured to fetch.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IAP] Initialization failed: {ex.Message}");
        }
    }

    private void InitializeReceiptValidator()
    {
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
        try
        {
            // Requires running Window > Unity IAP > Receipt Validation Obfuscator
            _validator = new CrossPlatformValidator(
                GooglePlayTangle.Data(),
                AppleTangle.Data(),
                Application.identifier
            );
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[IAP] Receipt validator initialization skipped: {ex.Message}");
        }
#endif
    }

    private List<ProductDefinition> BuildProductDefinitionsFromCatalog()
    {
        var catalog = ProductCatalog.LoadDefaultCatalog();
        if (catalog == null || catalog.allProducts == null || catalog.allProducts.Count == 0)
        {
            Debug.LogWarning("[IAP] IAP Catalog is empty or not found.");
            return new List<ProductDefinition>();
        }

        return catalog.allProducts
            .Select(p => new ProductDefinition(p.id, p.type))
            .ToList();
    }

    private List<ProductDefinition> BuildProductDefinitionsManually()
    {
        // Add manual product declarations here if useCatalog is false
        return new List<ProductDefinition>();
    }

    #endregion

    #region Public API

    /// <summary>
    /// Call this from UI purchase buttons.
    /// </summary>
    public void BuyProduct(string productId)
    {
        if (_isPurchasingInProgress)
        {
            Debug.LogWarning("[IAP] Another transaction is currently in progress.");
            return;
        }

        if (_storeController == null)
        {
            Debug.LogWarning("[IAP] Store is not yet initialized.");
            return;
        }

        var product = _storeController.GetProductById(productId);
        if (product == null)
        {
            Debug.LogError($"[IAP] Product with ID '{productId}' was not found.");
            return;
        }

        _isPurchasingInProgress = true;
        _storeController.PurchaseProduct(product);
    }

    /// <summary>
    /// Required by Apple App Store guidelines for non-consumable and subscription restoration.
    /// </summary>
    public void RestorePurchases()
    {
        if (_storeController == null)
        {
            Debug.LogWarning("[IAP] Store not connected. Cannot restore purchases.");
            return;
        }

        Debug.Log("[IAP] Restoring purchases...");
        _storeController.FetchPurchases();
    }

    #endregion

    #region Store Controller Callbacks

    private void SubscribeIAPEvents()
    {
        if (_storeController == null) return;

        _storeController.OnStoreConnected += OnStoreConnected;
        _storeController.OnStoreDisconnected += OnStoreDisconnected;
        _storeController.OnProductsFetched += OnProductsFetched;
        _storeController.OnProductsFetchFailed += OnProductsFetchFailed;
        _storeController.OnPurchasesFetched += OnPurchasesFetched;
        _storeController.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
        _storeController.OnPurchasePending += OnPurchasePending;
        _storeController.OnPurchaseDeferred += OnPurchaseDeferred;
        _storeController.OnPurchaseConfirmed += OnPurchaseConfirmed;
        _storeController.OnPurchaseFailed += OnPurchaseFailed;
    }

    private void UnsubscribeIAPEvents()
    {
        if (_storeController == null) return;

        _storeController.OnStoreConnected -= OnStoreConnected;
        _storeController.OnStoreDisconnected -= OnStoreDisconnected;
        _storeController.OnProductsFetched -= OnProductsFetched;
        _storeController.OnProductsFetchFailed -= OnProductsFetchFailed;
        _storeController.OnPurchasesFetched -= OnPurchasesFetched;
        _storeController.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
        _storeController.OnPurchasePending -= OnPurchasePending;
        _storeController.OnPurchaseDeferred -= OnPurchaseDeferred;
        _storeController.OnPurchaseConfirmed -= OnPurchaseConfirmed;
        _storeController.OnPurchaseFailed -= OnPurchaseFailed;
    }

    private void OnStoreConnected() => Debug.Log("[IAP] Store connected.");

    private void OnStoreDisconnected(StoreConnectionFailureDescription description)
    {
        _isPurchasingInProgress = false;
        Debug.LogWarning($"[IAP] Store disconnected: {description.message}");
    }

    private void OnProductsFetched(List<Product> products)
    {
        Debug.Log($"[IAP] {products.Count} products successfully fetched.");
        OnStoreReady?.Invoke(products);

        // Check for existing entitlements / restore state on launch
        _storeController.FetchPurchases();
    }

    private void OnProductsFetchFailed(ProductFetchFailed failed)
    {
        Debug.LogError($"[IAP] Failed to fetch products: {failed.FailureReason}");
    }

    private void OnPurchasesFetched(Orders orders)
    {
        if (orders?.PendingOrders == null || orders.PendingOrders.Count == 0)
        {
            Debug.Log("[IAP] No pending orders during sync.");
            return;
        }

        foreach (var order in orders.PendingOrders)
        {
            ProcessOrder(order);
        }
    }

    private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription description)
    {
        Debug.LogWarning($"[IAP] Purchases fetch failed: {description.failureReason}");
    }

    private void OnPurchasePending(PendingOrder order)
    {
        ProcessOrder(order);
    }

    private void OnPurchaseDeferred(DeferredOrder order)
    {
        _isPurchasingInProgress = false;
        var product = order.CartOrdered.Items().FirstOrDefault()?.Product;
        Debug.Log($"[IAP] Purchase deferred (e.g. Parental Control / SCA): {product?.definition.id}");
    }

    private void OnPurchaseConfirmed(Order order)
    {
        var product = order.CartOrdered.Items().FirstOrDefault()?.Product;
        Debug.Log($"[IAP] Transaction finalized with store: {product?.definition.id}");
    }

    private void OnPurchaseFailed(FailedOrder order)
    {
        _isPurchasingInProgress = false;

        var productId = order.CartOrdered?.Items().FirstOrDefault()?.Product?.definition.id ?? "Unknown";
        string reason = order.FailureReason.ToString();

        if (order.FailureReason == PurchaseFailureReason.UserCancelled)
        {
            Debug.Log("[IAP] User cancelled purchase.");
        }
        else
        {
            Debug.LogError($"[IAP] Purchase failed for {productId}: {reason}");
        }

        OnPurchaseFailedEvent?.Invoke(productId, reason);
    }

    #endregion

    #region Order Processing & Validation

    private void ProcessOrder(PendingOrder order)
    {
        try
        {
            var product = order.CartOrdered.Items().FirstOrDefault()?.Product;
            var transactionId = order.Info?.TransactionID;

            if (product == null)
            {
                Debug.LogError("[IAP] Order received without product details.");
                return;
            }

            // Deduplication guard
            if (!string.IsNullOrEmpty(transactionId))
            {
                if (_processedTransactionIds.Contains(transactionId))
                {
                    Debug.LogWarning($"[IAP] Skipping already processed transaction: {transactionId}");
                    return;
                }
                _processedTransactionIds.Add(transactionId);
            }

            // Validate Receipt locally if validator is initialized
            if (!IsValidReceipt(order.Info?.Receipt))
            {
                Debug.LogError($"[IAP] Invalid receipt for product: {product.definition.id}");
                OnPurchaseFailedEvent?.Invoke(product.definition.id, "InvalidReceipt");
                return;
            }

            // Grant Entitlement
            GrantProduct(product);

            // Confirm the transaction to notify the native store
            _storeController.ConfirmPurchase(order);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IAP] Exception during order processing: {ex.Message}");
        }
        finally
        {
            _isPurchasingInProgress = false;
        }
    }

    private bool IsValidReceipt(string receipt)
    {
        if (string.IsNullOrEmpty(receipt)) return false;
        if (_validator == null) return true; // Editor or platforms where validator isn't configured

        try
        {
            _validator.Validate(receipt);
            return true;
        }
        catch (IAPSecurityException)
        {
            return false;
        }
    }

    private void GrantProduct(Product product)
    {
        Debug.Log($"[IAP] Granting entitlement for: {product.definition.id} ({product.definition.type})");

        // Notify inventory, save systems, or UI listeners
        OnPurchaseSuccess?.Invoke(product);
    }

    #endregion
}