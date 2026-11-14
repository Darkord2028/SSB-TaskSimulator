using System;
using TMPro;
using UnityEngine;

public class PremiumStatusUI : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("A single text element to display the combined plan name and remaining time.")]
    [SerializeField] private TextMeshProUGUI premiumInfoText;

    private async void Start()
    {
        var accessData = await AuthManager.Instance.GetMyAccess();

        if (accessData != null)
        {
            UpdatePremiumUI(accessData);
        }
    }

    private void UpdatePremiumUI(AuthManager.PlayerAccessData access)
    {
        // 1. Free Trial: User cannot play paid levels[cite: 4]
        if (!access.can_play_paid_levels)
        {
            premiumInfoText.text = "Free Trial";
            return;
        }

        // Get the backend plan name, or default to "Premium" if missing[cite: 4]
        string planName = string.IsNullOrEmpty(access.plan_name) ? "Premium" : access.plan_name;

        // 2. Active Subscription: Calculate remaining time from the valid_until timestamp[cite: 4]
        if (!string.IsNullOrEmpty(access.valid_until) && DateTime.TryParse(access.valid_until, out DateTime validUntilDate))
        {
            TimeSpan timeRemaining = validUntilDate.ToUniversalTime() - DateTime.UtcNow;
            int daysLeft = Mathf.Max(0, timeRemaining.Days);

            if (daysLeft > 0)
            {
                premiumInfoText.text = $"{planName} - {daysLeft} Days Left";
            }
            else
            {
                int hoursLeft = Mathf.Max(0, timeRemaining.Hours);
                premiumInfoText.text = $"{planName} - {hoursLeft} Hours Left";
            }
        }
        // 3. Lifetime / Permanent Access: No valid_until date provided[cite: 4]
        else
        {
            premiumInfoText.text = $"{planName} (Lifetime)";
        }
    }
}