using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace SSB
{
    public class StorePurchaseReporter : MonoBehaviour
    {
        public static StorePurchaseReporter Instance { get; private set; }

        [Serializable]
        public class SkuFallbackMapping
        {
            [Tooltip("The product SKU configured in Unity IAP & Play Console / App Store Connect.")]
            public string storeProductId;

            [Tooltip("Matches PlanData.name from GET /plans (e.g. '1 Month', '6 Months', '1 Year') when store_products is null.")]
            public string fallbackPlanName;

            [Tooltip("Optional direct plan_id UUID fallback if GET /plans is unreachable during purchase.")]
            public string fallbackPlanId;
        }

        [Header("Fallback SKU -> Plan Mapping")]
        [Tooltip("Used only when GET /plans returns null in store_products for a platform.")]
        [SerializeField] private List<SkuFallbackMapping> fallbackMappings = new List<SkuFallbackMapping>();

        private static string QueueFilePath =>
            Path.Combine(Application.persistentDataPath, "pending_store_reports.json");

        private readonly List<QueuedReport> _queue = new List<QueuedReport>();
        private AuthManager.PlanData[] _cachedPlans;
        private bool _isFlushing;
        private float _nextRetryRealtime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadQueue();
        }

        private void OnEnable()
        {
            if (AuthManager.Instance != null)
                AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
                AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;
        }

        private void Start()
        {
            if (_queue.Count > 0 && HasAuthToken())
                _ = FlushQueueAsync();
        }

        private void Update()
        {
            if (!_isFlushing && _queue.Count > 0 && _nextRetryRealtime > 0f && Time.realtimeSinceStartup >= _nextRetryRealtime)
            {
                _nextRetryRealtime = 0f;
                if (HasAuthToken())
                    _ = FlushQueueAsync();
            }
        }

        private void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
        {
            if (_queue.Count > 0 && HasAuthToken())
                _ = FlushQueueAsync();
        }

        /// <summary>
        /// Pre-fetches GET /plans so plan_id lookup is instant when a purchase completes.
        /// Call when opening your Subscription / Plans screen or after login.
        /// </summary>
        public async Task<AuthManager.PlanData[]> RefreshPlansAsync()
        {
            if (!HasAuthToken()) return _cachedPlans;

            var plans = await AuthManager.Instance.GetPlans();
            if (plans != null && plans.Length > 0)
                _cachedPlans = plans;

            return _cachedPlans;
        }

        /// <summary>
        /// Convenience entry point for Unity IAP v4/v5: parses Unity's raw receipt JSON,
        /// resolves plan_id, queues the report safely, and submits it to POST /store-purchases.
        /// </summary>
        public async Task ReportFromUnityReceiptAsync(
            string storeProductId,
            string rawUnityReceipt,
            string isoCurrencyCode,
            decimal localizedPrice,
            bool isRestore,
            string appleOriginalTransactionId = null,
            string explicitPlanId = null)
        {
            if (string.IsNullOrWhiteSpace(rawUnityReceipt))
            {
                Debug.LogWarning("[StorePurchaseReporter] Empty receipt; cannot extract order/transaction ID.");
                return;
            }

            UnityReceiptWrapper wrapper;
            try
            {
                wrapper = JsonUtility.FromJson<UnityReceiptWrapper>(rawUnityReceipt);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StorePurchaseReporter] Could not parse Unity receipt: {ex.Message}");
                return;
            }

            if (wrapper == null || string.IsNullOrWhiteSpace(wrapper.Store))
                return;

            if (string.Equals(wrapper.Store, "GooglePlay", StringComparison.OrdinalIgnoreCase))
            {
                string orderId = wrapper.TransactionID;
                string packageName = Application.identifier;
                string productId = storeProductId;

                if (!string.IsNullOrWhiteSpace(wrapper.Payload))
                {
                    try
                    {
                        var gpPayload = JsonUtility.FromJson<GooglePlayPayloadWrapper>(wrapper.Payload);
                        if (!string.IsNullOrWhiteSpace(gpPayload?.json))
                        {
                            var gpData = JsonUtility.FromJson<GooglePlayPurchaseData>(gpPayload.json);
                            if (!string.IsNullOrWhiteSpace(gpData?.orderId)) orderId = gpData.orderId;
                            if (!string.IsNullOrWhiteSpace(gpData?.packageName)) packageName = gpData.packageName;
                            if (!string.IsNullOrWhiteSpace(gpData?.productId)) productId = gpData.productId;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[StorePurchaseReporter] Google payload parse warning: {ex.Message}");
                    }
                }

                await ReportGooglePurchaseAsync(
                    productId,
                    orderId,
                    packageName,
                    isoCurrencyCode,
                    (double)localizedPrice,
                    isRestore,
                    explicitPlanId);
            }
            else if (string.Equals(wrapper.Store, "AppleAppStore", StringComparison.OrdinalIgnoreCase))
            {
                await ReportApplePurchaseAsync(
                    storeProductId,
                    wrapper.TransactionID,
                    appleOriginalTransactionId,
                    isoCurrencyCode,
                    (double)localizedPrice,
                    isRestore,
                    explicitPlanId);
            }
            else
            {
                Debug.Log($"[StorePurchaseReporter] Skipping non-production store '{wrapper.Store}'.");
            }
        }

        /// <summary>
        /// Direct entry point for Google Play purchases (or Unity IAP v5 PendingOrder).
        /// </summary>
        public async Task ReportGooglePurchaseAsync(
            string productId,
            string orderId,
            string packageName,
            string isoCurrencyCode,
            double localizedPrice,
            bool isRestore,
            string explicitPlanId = null)
        {
            if (string.IsNullOrWhiteSpace(orderId) || string.IsNullOrWhiteSpace(productId))
            {
                Debug.LogWarning("[StorePurchaseReporter] Missing orderId or productId for Google report.");
                return;
            }

            string planId = await ResolvePlanIdAsync("google", productId, explicitPlanId);
            if (string.IsNullOrWhiteSpace(planId))
            {
                Debug.LogError($"[StorePurchaseReporter] Could not resolve plan_id for Google SKU '{productId}'.");
                return;
            }

            EnqueueReport(new QueuedReport
            {
                platform = "google",
                plan_id = planId,
                product_id = Truncate(productId.Trim(), 255),
                currency = NormalizeCurrency(isoCurrencyCode),
                localized_price = ClampPrice(localizedPrice),
                is_restore = isRestore,
                order_id = Truncate(orderId.Trim(), 128),
                package_name = Truncate(string.IsNullOrWhiteSpace(packageName) ? Application.identifier : packageName.Trim(), 255)
            });

            await FlushQueueAsync();
        }

        /// <summary>
        /// Direct entry point for Apple App Store purchases (ideal for Unity IAP v5 StoreKit 2 order.Info.Apple).
        /// </summary>
        public async Task ReportApplePurchaseAsync(
            string productId,
            string transactionId,
            string originalTransactionId,
            string isoCurrencyCode,
            double localizedPrice,
            bool isRestore,
            string explicitPlanId = null)
        {
            if (string.IsNullOrWhiteSpace(transactionId) || string.IsNullOrWhiteSpace(productId))
            {
                Debug.LogWarning("[StorePurchaseReporter] Missing transactionId or productId for Apple report.");
                return;
            }

            string planId = await ResolvePlanIdAsync("apple", productId, explicitPlanId);
            if (string.IsNullOrWhiteSpace(planId))
            {
                Debug.LogError($"[StorePurchaseReporter] Could not resolve plan_id for Apple SKU '{productId}'.");
                return;
            }

            EnqueueReport(new QueuedReport
            {
                platform = "apple",
                plan_id = planId,
                product_id = Truncate(productId.Trim(), 255),
                currency = NormalizeCurrency(isoCurrencyCode),
                localized_price = ClampPrice(localizedPrice),
                is_restore = isRestore,
                transaction_id = Truncate(transactionId.Trim(), 128),
                original_transaction_id = string.IsNullOrWhiteSpace(originalTransactionId)
                    ? null
                    : Truncate(originalTransactionId.Trim(), 128)
            });

            await FlushQueueAsync();
        }

        public async Task FlushQueueAsync()
        {
            if (_isFlushing || _queue.Count == 0 || !HasAuthToken())
                return;

            _isFlushing = true;
            try
            {
                int index = 0;
                while (index < _queue.Count)
                {
                    QueuedReport item = _queue[index];
                    AuthManager.StorePurchaseReportResult result;

                    if (item.platform == "google")
                    {
                        result = await AuthManager.Instance.ReportGoogleStorePurchase(new AuthManager.GoogleStorePurchasePayload
                        {
                            platform = "google",
                            plan_id = item.plan_id,
                            product_id = item.product_id,
                            currency = item.currency,
                            localized_price = item.localized_price,
                            is_restore = item.is_restore,
                            order_id = item.order_id,
                            package_name = item.package_name
                        });
                    }
                    else
                    {
                        result = await AuthManager.Instance.ReportAppleStorePurchase(new AuthManager.AppleStorePurchasePayload
                        {
                            platform = "apple",
                            plan_id = item.plan_id,
                            product_id = item.product_id,
                            currency = item.currency,
                            localized_price = item.localized_price,
                            is_restore = item.is_restore,
                            transaction_id = item.transaction_id,
                            original_transaction_id = item.original_transaction_id
                        });
                    }

                    switch (result.Status)
                    {
                        case AuthManager.StorePurchaseReportStatus.Created:
                        case AuthManager.StorePurchaseReportStatus.AlreadyRecorded:
                            Debug.Log($"[StorePurchaseReporter] Purchase reported ({result.Status}). Report ID: {result.Data?.id}");
                            _queue.RemoveAt(index);
                            SaveQueue();
                            break;

                        case AuthManager.StorePurchaseReportStatus.Conflict:
                        case AuthManager.StorePurchaseReportStatus.ValidationFailed:
                            // Permanent failure; do not loop forever
                            Debug.LogError($"[StorePurchaseReporter] Dropping unrecoverable report ({result.Status}): {AuthManager.Instance.LastErrorMessage}");
                            _queue.RemoveAt(index);
                            SaveQueue();
                            break;

                        case AuthManager.StorePurchaseReportStatus.RateLimited:
                            _nextRetryRealtime = Time.realtimeSinceStartup + Mathf.Max(1, result.RetryAfterSeconds);
                            return;

                        case AuthManager.StorePurchaseReportStatus.Unauthorized:
                            // Keep queued until the player signs back in
                            return;

                        case AuthManager.StorePurchaseReportStatus.TransientError:
                        default:
                            item.retryCount++;
                            SaveQueue();
                            float backoff = Mathf.Min(300f, 5f * Mathf.Pow(2f, Mathf.Min(item.retryCount, 5)));
                            _nextRetryRealtime = Time.realtimeSinceStartup + backoff;
                            return;
                    }
                }
            }
            finally
            {
                _isFlushing = false;
            }
        }

        private async Task<string> ResolvePlanIdAsync(string platform, string productId, string explicitPlanId)
        {
            if (!string.IsNullOrWhiteSpace(explicitPlanId))
                return explicitPlanId.Trim();

            if (_cachedPlans == null || _cachedPlans.Length == 0)
                await RefreshPlansAsync();

            // 1. Authoritative match against store_products from GET /plans
            if (_cachedPlans != null)
            {
                foreach (var plan in _cachedPlans)
                {
                    string serverSku = platform == "google"
                        ? plan.store_products?.google
                        : plan.store_products?.apple;

                    if (!string.IsNullOrWhiteSpace(serverSku) &&
                        string.Equals(serverSku.Trim(), productId.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return plan.id;
                    }
                }
            }

            // 2. Fallback mapping when store_products is null on the server
            var mapping = fallbackMappings.Find(m =>
                string.Equals(m.storeProductId?.Trim(), productId.Trim(), StringComparison.OrdinalIgnoreCase));

            if (mapping != null)
            {
                if (_cachedPlans != null && !string.IsNullOrWhiteSpace(mapping.fallbackPlanName))
                {
                    foreach (var plan in _cachedPlans)
                    {
                        if (string.Equals(plan.name?.Trim(), mapping.fallbackPlanName.Trim(), StringComparison.OrdinalIgnoreCase))
                            return plan.id;
                    }
                }

                if (!string.IsNullOrWhiteSpace(mapping.fallbackPlanId))
                    return mapping.fallbackPlanId.Trim();
            }

            return null;
        }

        private void EnqueueReport(QueuedReport report)
        {
            string reference = report.platform == "google" ? report.order_id : report.transaction_id;

            // Avoid duplicating an already-queued reference
            bool exists = _queue.Exists(q =>
                q.platform == report.platform &&
                (q.platform == "google" ? q.order_id : q.transaction_id) == reference);

            if (!exists)
            {
                _queue.Add(report);
                SaveQueue();
            }
        }

        private bool HasAuthToken()
        {
            return AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken);
        }

        private static string NormalizeCurrency(string currency)
        {
            if (string.IsNullOrWhiteSpace(currency)) return "INR";
            string upper = currency.Trim().ToUpperInvariant();
            return upper.Length == 3 ? upper : "INR";
        }

        private static double ClampPrice(double price)
        {
            double clamped = Math.Max(0.0, Math.Min(99999999999.9999, price));
            return Math.Round(clamped, 4);
        }

        private static string Truncate(string value, int maxLen)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return value.Length <= maxLen ? value : value.Substring(0, maxLen);
        }

        private void LoadQueue()
        {
            _queue.Clear();
            if (!File.Exists(QueueFilePath)) return;

            try
            {
                string json = File.ReadAllText(QueueFilePath);
                var wrapper = JsonUtility.FromJson<QueuedReportList>(json);
                if (wrapper?.items != null)
                    _queue.AddRange(wrapper.items);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StorePurchaseReporter] Could not load pending report queue: {ex.Message}");
            }
        }

        private void SaveQueue()
        {
            try
            {
                if (_queue.Count == 0)
                {
                    if (File.Exists(QueueFilePath)) File.Delete(QueueFilePath);
                    return;
                }

                string json = JsonUtility.ToJson(new QueuedReportList { items = _queue.ToArray() });
                File.WriteAllText(QueueFilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[StorePurchaseReporter] Could not save pending report queue: {ex.Message}");
            }
        }

        [Serializable]
        private class QueuedReportList
        {
            public QueuedReport[] items;
        }

        [Serializable]
        private class QueuedReport
        {
            public string platform;
            public string plan_id;
            public string product_id;
            public string currency;
            public double localized_price;
            public bool is_restore;
            public string order_id;
            public string package_name;
            public string transaction_id;
            public string original_transaction_id;
            public int retryCount;
        }

        [Serializable]
        private class UnityReceiptWrapper
        {
            public string Store;
            public string TransactionID;
            public string Payload;
        }

        [Serializable]
        private class GooglePlayPayloadWrapper
        {
            public string json;
            public string signature;
        }

        [Serializable]
        private class GooglePlayPurchaseData
        {
            public string orderId;
            public string packageName;
            public string productId;
        }
    }
}