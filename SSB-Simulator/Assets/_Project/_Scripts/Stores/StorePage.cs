using SSB;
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
    public static StorePage Instance { get; private set; }

    [Header("Configuration")]
    [SerializeField] private bool useCatalog = true;

    public static event Action<List<Product>> OnStoreReady;
    public static event Action<Product> OnPurchaseSuccess;
    public static event Action<string, string> OnPurchaseFailedEvent; // (productId, reason)

    private StoreController _storeController;
    private CrossPlatformValidator _validator;
    private bool _isPurchasingInProgress;
    private bool _isRestoringPurchases;

    private List<Product> _cachedProducts = new List<Product>();

    private readonly HashSet<string> _processedTransactionIds = new();
    private readonly Dictionary<string, PendingOrder> _pendingOrdersForReporting = new();

    private int _entitlementChecksPending = 0;
    private bool _hasFoundActiveSubscription = false;

    private async void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        await InitializeAsync();
    }

    private void Start()
    {
        OnPurchaseSuccess += HandlePurchaseSuccess;
    }

    private void OnDestroy()
    {
        UnsubscribeIAPEvents();
        OnPurchaseSuccess -= HandlePurchaseSuccess;
    }

    #region Handle Methods

    private void HandlePurchaseSuccess(Product product)
    {
        Debug.Log($"[StoreUIManager] SUCCESS: Granted {product.definition.id} to player!");
    }

    #endregion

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
            await UnityServices.InitializeAsync(options);

            InitializeReceiptValidator();

            _storeController = UnityIAPServices.StoreController();
            SubscribeIAPEvents();

            await _storeController.Connect();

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
                SaveManager.Instance?.SetSubscriptionStatus(false);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IAP] Initialization failed (Offline or network error): {ex.Message}");

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SetSubscriptionStatus(false);
                Debug.Log("[IAP] Store unavailable offline. Premium features locked.");
            }
        }
    }

    private void InitializeReceiptValidator()
    {
#if !UNITY_EDITOR && UNITY_ANDROID
        // Note: In IAP v5, StoreKit 2 validates receipts natively on iOS and CrossPlatformValidator
        // with AppleTangle is deprecated. Keep local validator for Google Play only.
        try
        {
            _validator = new CrossPlatformValidator(
                GooglePlayTangle.Data(),
                AppleTangle.Data(),
                Application.identifier
            );

            Debug.Log("[IAP] Receipt validator initialized successfully.");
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
        _isRestoringPurchases = true;

#if UNITY_IOS && !UNITY_EDITOR
        // IAP v5 on iOS: syncs StoreKit transactions (may prompt Apple ID) before fetching purchases
        _storeController.RestoreTransactions((success, error) =>
        {
            if (success)
            {
                Debug.Log("[IAP] Apple RestoreTransactions succeeded. Fetching purchases...");
                _storeController.FetchPurchases();
            }
            else
            {
                _isRestoringPurchases = false;
                Debug.LogWarning($"[IAP] Apple RestoreTransactions failed: {error}");
            }
        });
#else
        _storeController.FetchPurchases();
#endif
    }

    #endregion

    #region Public State Access

    public bool IsStoreReady => _storeController != null && _cachedProducts.Count > 0;

    public List<Product> GetProducts()
    {
        return _cachedProducts;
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
        _storeController.OnCheckEntitlement += HandleEntitlementCheck;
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
        _storeController.OnCheckEntitlement -= HandleEntitlementCheck;
    }

    private void OnStoreConnected() => Debug.Log("[IAP] Store connected.");

    private void OnStoreDisconnected(StoreConnectionFailureDescription description)
    {
        _isPurchasingInProgress = false;
        _isRestoringPurchases = false;
        Debug.LogWarning($"[IAP] Store disconnected: {description.message}");
    }

    private void OnProductsFetched(List<Product> products)
    {
        Debug.Log($"[IAP] {products.Count} products successfully fetched.");

        _cachedProducts = products;

        // Pre-fetch GET /plans so plan_id lookup is ready before any purchase/restore
        if (StorePurchaseReporter.Instance != null)
        {
            _ = StorePurchaseReporter.Instance.RefreshPlansAsync();
        }

        // IAP v5: Verify subscription status immediately on boot
        VerifyActiveSubscriptions(products);

        OnStoreReady?.Invoke(products);
        _storeController.FetchPurchases();
    }

    private void OnProductsFetchFailed(ProductFetchFailed failed)
    {
        Debug.LogError($"[IAP] Failed to fetch products: {failed.FailureReason}");
    }

    private void OnPurchasesFetched(Orders orders)
    {
        bool wasRestore = _isRestoringPurchases;
        _isRestoringPurchases = false;

        if (orders?.PendingOrders != null && orders.PendingOrders.Count > 0)
        {
            foreach (var pendingOrder in orders.PendingOrders)
            {
                ProcessOrder(pendingOrder);
            }
        }
        else
        {
            Debug.Log("[IAP] No pending orders during sync.");
        }

        // In IAP v5, restored / previously acknowledged subscriptions arrive in ConfirmedOrders
        if (wasRestore)
        {
            if (orders?.ConfirmedOrders != null && orders.ConfirmedOrders.Count > 0)
            {
                foreach (var confirmedOrder in orders.ConfirmedOrders)
                {
                    ReportOrderToBackend(confirmedOrder, isRestore: true);
                }
            }

            if (_cachedProducts.Count > 0)
            {
                VerifyActiveSubscriptions(_cachedProducts);
            }
        }
    }

    private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription description)
    {
        _isRestoringPurchases = false;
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
        var product = order.CartOrdered?.Items()?.FirstOrDefault()?.Product;

        if (order is ConfirmedOrder confirmedOrder)
        {
            Debug.Log($"[IAP] Transaction finalized with store: {product?.definition.id}");

            PendingOrder pendingSnapshot = null;
            string orderKey = GetOrderReportingKey(confirmedOrder);
            if (!string.IsNullOrEmpty(orderKey) && _pendingOrdersForReporting.TryGetValue(orderKey, out pendingSnapshot))
            {
                _pendingOrdersForReporting.Remove(orderKey);
            }

            ReportOrderToBackend(confirmedOrder, isRestore: false, fallbackPendingOrder: pendingSnapshot);
        }
        else if (order is FailedOrder failedOrder)
        {
            Debug.LogError($"[IAP] Transaction confirmation failed for {product?.definition.id}: {failedOrder.FailureReason}");
        }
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

    private void HandleEntitlementCheck(Entitlement entitlement)
    {
        if (entitlement.Status == EntitlementStatus.FullyEntitled)
        {
            Debug.Log($"[IAP] Active subscription verified for: {entitlement.Product.definition.id}");
            _hasFoundActiveSubscription = true;
        }
        else
        {
            Debug.Log($"[IAP] No active entitlement for: {entitlement.Product.definition.id} (Status: {entitlement.Status})");
        }

        _entitlementChecksPending--;

        if (_entitlementChecksPending <= 0)
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SetSubscriptionStatus(_hasFoundActiveSubscription);
                Debug.Log($"[IAP] Entitlement checks complete. Final Premium Status: {_hasFoundActiveSubscription}");
            }
        }
    }

    #endregion

    #region Order Processing, Reporting & Validation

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

            // Cache snapshot in case ConfirmedOrder clears Receipt/TransactionID after ConfirmPurchase
            string orderKey = GetOrderReportingKey(order);
            if (!string.IsNullOrEmpty(orderKey))
            {
                _pendingOrdersForReporting[orderKey] = order;
            }

            // Grant Entitlement
            GrantProduct(product);

            // Confirm the transaction to notify the native store (triggers OnPurchaseConfirmed)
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

    private void ReportOrderToBackend(Order order, bool isRestore, PendingOrder fallbackPendingOrder = null)
    {
        if (StorePurchaseReporter.Instance == null || order == null)
            return;

        var product = order.CartOrdered?.Items()?.FirstOrDefault()?.Product
            ?? fallbackPendingOrder?.CartOrdered?.Items()?.FirstOrDefault()?.Product;

        if (product == null)
            return;

        string storeProductId = !string.IsNullOrEmpty(product.definition.storeSpecificId)
            ? product.definition.storeSpecificId
            : product.definition.id;

        string currency = product.metadata?.isoCurrencyCode;
        decimal localizedPrice = product.metadata != null ? product.metadata.localizedPrice : 0m;

        IOrderInfo info = order.Info;
        IOrderInfo fallbackInfo = fallbackPendingOrder?.Info;

        string receipt = !string.IsNullOrEmpty(info?.Receipt) ? info.Receipt : fallbackInfo?.Receipt;
        string transactionId = !string.IsNullOrEmpty(info?.TransactionID) ? info.TransactionID : fallbackInfo?.TransactionID;
        IAppleOrderInfo appleInfo = info?.Apple ?? fallbackInfo?.Apple;

#if UNITY_IOS && !UNITY_EDITOR
        if (!string.IsNullOrEmpty(transactionId))
        {
            _ = StorePurchaseReporter.Instance.ReportApplePurchaseAsync(
                productId: storeProductId,
                transactionId: transactionId,
                originalTransactionId: appleInfo?.OriginalTransactionID,
                isoCurrencyCode: currency,
                localizedPrice: (double)localizedPrice,
                isRestore: isRestore
            );
        }
        else if (!string.IsNullOrEmpty(receipt))
        {
            _ = StorePurchaseReporter.Instance.ReportFromUnityReceiptAsync(
                storeProductId: storeProductId,
                rawUnityReceipt: receipt,
                isoCurrencyCode: currency,
                localizedPrice: localizedPrice,
                isRestore: isRestore,
                appleOriginalTransactionId: appleInfo?.OriginalTransactionID
            );
        }
#else
        if (!string.IsNullOrEmpty(receipt))
        {
            _ = StorePurchaseReporter.Instance.ReportFromUnityReceiptAsync(
                storeProductId: storeProductId,
                rawUnityReceipt: receipt,
                isoCurrencyCode: currency,
                localizedPrice: localizedPrice,
                isRestore: isRestore,
                appleOriginalTransactionId: appleInfo?.OriginalTransactionID
            );
        }
#endif
    }

    private static string GetOrderReportingKey(Order order)
    {
        if (order == null) return null;
        if (!string.IsNullOrEmpty(order.Info?.TransactionID))
            return order.Info.TransactionID;

        return order.CartOrdered?.Items()?.FirstOrDefault()?.Product?.definition.id;
    }

    private bool IsValidReceipt(string receipt)
    {
        if (string.IsNullOrEmpty(receipt)) return false;
        if (_validator == null) return true;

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

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SetSubscriptionStatus(true);
            Debug.Log("[IAP] SaveManager successfully notified of Premium status.");
        }
        else
        {
            Debug.LogError("[IAP] CRITICAL: SaveManager is NULL! The purchase cannot be saved.");
        }

        OnPurchaseSuccess?.Invoke(product);
    }

    private void VerifyActiveSubscriptions(List<Product> products)
    {
        _entitlementChecksPending = 0;
        _hasFoundActiveSubscription = false;

        foreach (var product in products)
        {
            if (product.definition.type == ProductType.Subscription)
            {
                _entitlementChecksPending++;
                _storeController.CheckEntitlement(product);
            }
        }

        if (_entitlementChecksPending == 0 && SaveManager.Instance != null)
        {
            SaveManager.Instance.SetSubscriptionStatus(false);
        }
    }

    #endregion
}