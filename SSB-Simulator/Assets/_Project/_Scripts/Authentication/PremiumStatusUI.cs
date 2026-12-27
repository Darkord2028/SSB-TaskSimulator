using SSB;
using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.Purchasing;

public class PremiumStatusUI : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("A single text element to display the combined plan name and remaining time.")]
    [SerializeField] private TextMeshProUGUI premiumInfoText;

    private bool _subscribedToAuth;
    private bool _subscribedToSave;
    private bool _isFetchingAccess;
    private string _lastPurchasedStoreTitle;

    private void OnEnable()
    {
        TrySubscribeEvents();
        StorePage.OnSubscriptionStatusUpdated += HandleStoreSubscriptionUpdated;
        StorePage.OnPurchaseSuccess += HandleStorePurchaseSuccess;

        RefreshUI();
    }

    private void Start()
    {
        // Retry subscriptions in case singletons initialized after OnEnable
        TrySubscribeEvents();
        UpdatePremiumUI(AuthManager.Instance != null ? AuthManager.Instance.CurrentAccess : null);
    }

    private void OnDisable()
    {
        if (_subscribedToAuth && AuthManager.Instance != null)
            AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;
        _subscribedToAuth = false;

        if (_subscribedToSave && SaveManager.Instance != null)
            SaveManager.Instance.OnSubscriptionStatusChanged -= HandleStoreSubscriptionUpdated;
        _subscribedToSave = false;

        StorePage.OnSubscriptionStatusUpdated -= HandleStoreSubscriptionUpdated;
        StorePage.OnPurchaseSuccess -= HandleStorePurchaseSuccess;
    }

    private void TrySubscribeEvents()
    {
        if (!_subscribedToAuth && AuthManager.Instance != null)
        {
            AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;
            _subscribedToAuth = true;
        }

        if (!_subscribedToSave && SaveManager.Instance != null)
        {
            SaveManager.Instance.OnSubscriptionStatusChanged += HandleStoreSubscriptionUpdated;
            _subscribedToSave = true;
        }
    }

    private void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
    {
        UpdatePremiumUI(access);
    }

    private void HandleStoreSubscriptionUpdated(bool isSubscribed)
    {
        UpdatePremiumUI(AuthManager.Instance != null ? AuthManager.Instance.CurrentAccess : null);
    }

    private void HandleStorePurchaseSuccess(Product product)
    {
        _lastPurchasedStoreTitle = GetCleanStoreTitle(product);
        UpdatePremiumUI(AuthManager.Instance != null ? AuthManager.Instance.CurrentAccess : null);
    }

    private async void RefreshUI()
    {
        if (premiumInfoText == null)
            return;

        // 1. Render immediately from cached Auth / Store / Save state
        var cachedAccess = AuthManager.Instance != null ? AuthManager.Instance.CurrentAccess : null;
        UpdatePremiumUI(cachedAccess);

        // 2. Also fetch fresh GET /me/access in the background so backend/LMS updates aren't stale
        if (_isFetchingAccess || AuthManager.Instance == null || string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            return;

        _isFetchingAccess = true;
        try
        {
            var freshAccess = await AuthManager.Instance.GetMyAccess();
            if (this == null || !isActiveAndEnabled) return;

            UpdatePremiumUI(freshAccess ?? AuthManager.Instance.CurrentAccess);
        }
        finally
        {
            _isFetchingAccess = false;
        }
    }

    private void UpdatePremiumUI(AuthManager.PlayerAccessData access)
    {
        if (premiumInfoText == null)
            return;

        // 1. Backend / LMS active access (has exact server plan name & expiry timestamp)
        if (access != null && access.can_play_paid_levels)
        {
            string planName = string.IsNullOrEmpty(access.plan_name) ? "Premium" : access.plan_name;

            if (!string.IsNullOrWhiteSpace(access.valid_until) &&
                DateTimeOffset.TryParse(
                    access.valid_until,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out DateTimeOffset validUntilUtc))
            {
                TimeSpan timeRemaining = validUntilUtc - DateTimeOffset.UtcNow;

                if (timeRemaining.TotalSeconds <= 0)
                {
                    premiumInfoText.text = $"{planName} - Expired";
                    return;
                }

                int daysLeft = (int)timeRemaining.TotalDays;
                if (daysLeft > 0)
                {
                    string unit = daysLeft == 1 ? "Day" : "Days";
                    premiumInfoText.text = $"{planName} - {daysLeft} {unit}";
                }
                else
                {
                    int hoursLeft = timeRemaining.Hours;
                    if (hoursLeft > 0)
                    {
                        string unit = hoursLeft == 1 ? "Hour" : "Hours";
                        premiumInfoText.text = $"{planName} - {hoursLeft} {unit}";
                    }
                    else
                    {
                        premiumInfoText.text = $"{planName} - < 1 Hour";
                    }
                }
            }
            else
            {
                premiumInfoText.text = $"{planName} (Lifetime)";
            }

            return;
        }

        // 2. Active Google Play / Apple IAP / Fake Store subscription
        bool hasStorePremium =
            (StorePage.Instance != null && StorePage.Instance.HasActiveStoreSubscription) ||
            (SaveManager.Instance != null && SaveManager.Instance.HasActivePremiumAccess);

        if (hasStorePremium)
        {
            string label = !string.IsNullOrEmpty(_lastPurchasedStoreTitle)
                ? $"Premium ({_lastPurchasedStoreTitle})"
                : "Premium - Active";

            premiumInfoText.text = label;
            return;
        }

        // 3. No paid access: distinguish between expired subscription and free trial
        if (access != null && string.Equals(access.state, "expired", StringComparison.OrdinalIgnoreCase))
        {
            premiumInfoText.text = "Subscription Expired";
        }
        else
        {
            premiumInfoText.text = "Free Trial";
        }
    }

    private static string GetCleanStoreTitle(Product product)
    {
        string title = product?.metadata?.localizedTitle;
        if (string.IsNullOrEmpty(title)) return null;

        int suffixIndex = title.LastIndexOf(" (", StringComparison.Ordinal);
        if (suffixIndex > 0 && title.EndsWith(")", StringComparison.Ordinal))
        {
            return title.Substring(0, suffixIndex).TrimEnd();
        }

        return title;
    }
}