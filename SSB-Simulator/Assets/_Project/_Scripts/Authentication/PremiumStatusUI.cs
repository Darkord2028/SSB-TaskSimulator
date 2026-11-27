using System;
using System.Globalization;
using TMPro;
using UnityEngine;

public class PremiumStatusUI : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("A single text element to display the combined plan name and remaining time.")]
    [SerializeField] private TextMeshProUGUI premiumInfoText;

    private void OnEnable()
    {
        if (AuthManager.Instance != null)
        {
            AuthManager.Instance.OnAccessRefreshed += UpdatePremiumUI;
        }

        RefreshUI();
    }

    private void OnDisable()
    {
        if (AuthManager.Instance != null)
        {
            AuthManager.Instance.OnAccessRefreshed -= UpdatePremiumUI;
        }
    }

    private async void RefreshUI()
    {
        if (premiumInfoText == null || AuthManager.Instance == null)
            return;

        // Use access data already captured from Login or POST /me/lms/sync
        if (AuthManager.Instance.CurrentAccess != null)
        {
            UpdatePremiumUI(AuthManager.Instance.CurrentAccess);
            return;
        }

        // Fallback if opened before CurrentAccess was populated
        if (!string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
        {
            var accessData = await AuthManager.Instance.GetMyAccess();
            if (this == null || !isActiveAndEnabled) return;

            if (accessData != null)
            {
                UpdatePremiumUI(accessData);
            }
        }
    }

    private void UpdatePremiumUI(AuthManager.PlayerAccessData access)
    {
        if (premiumInfoText == null || access == null)
            return;

        // 1. No Paid Access: distinguish between expired subscription and free trial
        if (!access.can_play_paid_levels)
        {
            bool isExpired = string.Equals(access.state, "expired", StringComparison.OrdinalIgnoreCase);
            premiumInfoText.text = isExpired ? "Subscription Expired" : "Free Trial";
            return;
        }

        string planName = string.IsNullOrEmpty(access.plan_name) ? "Premium" : access.plan_name;

        // 2. Active Subscription with an expiry timestamp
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
        // 3. Lifetime / Permanent Access: valid_until is null while active
        else
        {
            premiumInfoText.text = $"{planName} (Lifetime)";
        }
    }
}