using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Purchasing;

public class StoreItemUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private Button buyButton;

    /// <summary>
    /// Populates the prefab with the product's localized data from the App Store/Google Play.
    /// </summary>
    public void Initialize(Product product, Action<string> onBuyAction)
    {
        // 1. Set the text data pulled from the store catalog
        if (titleText != null) titleText.text = GetCleanTitle(product);
        if (descriptionText != null) descriptionText.text = product.metadata.localizedDescription;
        if (priceText != null) priceText.text = product.metadata.localizedPriceString;

        // 2. Clear old listeners just in case, then add the buy action
        buyButton.onClick.RemoveAllListeners();

        buyButton.onClick.AddListener(() =>
        {
            onBuyAction?.Invoke(product.definition.id);
        });
    }

    private static string GetCleanTitle(Product product)
    {
        string title = product?.metadata?.localizedTitle;
        if (string.IsNullOrEmpty(title))
            return string.Empty;

        // Google Play appends " (App Name)" at the end of localizedTitle on Android
        int suffixIndex = title.LastIndexOf(" (", StringComparison.Ordinal);
        if (suffixIndex > 0 && title.EndsWith(")", StringComparison.Ordinal))
        {
            return title.Substring(0, suffixIndex).TrimEnd();
        }

        return title;
    }
}