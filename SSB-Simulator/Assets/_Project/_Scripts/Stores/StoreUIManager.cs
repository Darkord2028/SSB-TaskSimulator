using SSB;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

public class StoreUIManager : MonoBehaviour
{
    [Header("UI Spawning")]
    [SerializeField] private StoreItemUI storeItemPrefab;
    [SerializeField] private Transform contentContainer;

    private void OnEnable()
    {
        StorePage.OnStoreReady += BuildStoreUI;
        StorePage.OnPurchaseSuccess += HandlePurchaseSuccess;
        StorePage.OnPurchaseFailedEvent += HandlePurchaseFailed;
    }

    private void Start()
    {
        // 1. If the store already initialized in the Boot scene, the event fired long ago.
        // 2. We bypass the event and pull the products directly from the Singleton.
        if (StorePage.Instance != null && StorePage.Instance.IsStoreReady)
        {
            BuildStoreUI(StorePage.Instance.GetProducts());
            Debug.Log("Store Page Found");
        }
    }

    private void OnDisable()
    {
        StorePage.OnStoreReady -= BuildStoreUI;
        StorePage.OnPurchaseSuccess -= HandlePurchaseSuccess;
        StorePage.OnPurchaseFailedEvent -= HandlePurchaseFailed;
    }

    private void BuildStoreUI(List<Product> availableProducts)
    {
        // Clear old UI items just in case this gets called twice
        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (Product product in availableProducts)
        {
            if (!product.availableToPurchase) continue;

            StoreItemUI newUIItem = Instantiate(storeItemPrefab, contentContainer);
            newUIItem.Initialize(product, StorePage.Instance.BuyProduct);
        }
    }

    private void HandlePurchaseSuccess(Product product)
    {
        Debug.Log($"[StoreUIManager] SUCCESS: Granted {product.definition.id} to player!");

        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.SetSubscriptionStatus(true);
        }

        // TODO: Update your UI to hide the "Buy" buttons since they are now subscribed
    }

    private void HandlePurchaseFailed(string productId, string reason)
    {
        Debug.LogWarning($"[StoreUIManager] FAILED: {productId} because {reason}");
    }
}