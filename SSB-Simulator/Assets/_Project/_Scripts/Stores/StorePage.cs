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

    private List<Product> _cachedProducts = new List<Product>();

    private readonly HashSet<string> _processedTransactionIds = new();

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

        // 2. Sync this to your LMS Backend so it's backed up to their Google Auth account
        // LmsNetworkManager.Instance.SyncSubscription(SaveManager.Instance.CurrentData);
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
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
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
        _storeController.FetchPurchases();
    }

    #endregion

    #region Public State Access

    #region Public State Access

    public bool IsStoreReady => _storeController != null && _cachedProducts.Count > 0;

    public List<Product> GetProducts()
    {
        return _cachedProducts;
    }

    #endregion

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
        Debug.LogWarning($"[IAP] Store disconnected: {description.message}");
    }

    private void OnProductsFetched(List<Product> products)
    {
        Debug.Log($"[IAP] {products.Count} products successfully fetched.");

        // --- ADD THIS: Cache the products for the UI Manager ---
        _cachedProducts = products;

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

    private void HandleEntitlementCheck(Entitlement entitlement)
    {
        // 1. Did this specific product come back as actively owned?
        if (entitlement.Status == EntitlementStatus.FullyEntitled)
        {
            Debug.Log($"[IAP] Active subscription verified for: {entitlement.Product.definition.id}");
            _hasFoundActiveSubscription = true;
        }
        else
        {
            Debug.Log($"[IAP] No active entitlement for: {entitlement.Product.definition.id} (Status: {entitlement.Status})");
        }

        // 2. Decrement the counter
        _entitlementChecksPending--;

        // 3. Once ALL subscription checks have returned, we finally update the SaveManager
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

                // This is a void method. It asks the OS to verify and will fire HandleEntitlementCheck when ready.
                _storeController.CheckEntitlement(product);
            }
        }

        // Edge case: If there are no subscription products in the catalog at all
        if (_entitlementChecksPending == 0 && SaveManager.Instance != null)
        {
            SaveManager.Instance.SetSubscriptionStatus(false);
        }
    }

    #endregion
}