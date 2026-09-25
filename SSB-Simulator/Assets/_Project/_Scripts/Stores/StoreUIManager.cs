using SSB;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UI;

public class StoreUIManager : MonoBehaviour
{
    [Header("UI Spawning")]
    [SerializeField] private StoreItemUI storeItemPrefab;
    [SerializeField] private Transform contentContainer;

    [Header("Canvas References")]
    [SerializeField] private GameObject _subscriptionCanvas;
    [SerializeField] private GameObject _subscribedCanvas;
    [SerializeField] private GameObject _paymentSuccessCanvas;
    [SerializeField] private GameObject _paymentFailedCanvas;

    [Header("Button References")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button tryAgainButton;
    [SerializeField] private Button restorePurchaseButton;

    [Header("Scene Navigation")]
    [Tooltip("The exact name of the Main Menu scene in the Build Settings.")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private void OnEnable()
    {
        StorePage.OnStoreReady += BuildStoreUI;
        StorePage.OnPurchaseSuccess += HandlePurchaseSuccess;
        StorePage.OnPurchaseFailedEvent += HandlePurchaseFailed;

        if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
        if (tryAgainButton != null) tryAgainButton.onClick.AddListener(OnTryAgainClicked);
        if (restorePurchaseButton != null) restorePurchaseButton.onClick.AddListener(StorePage.Instance.RestorePurchases);

    }

    private void Start()
    {
        DetermineInitialCanvas();

        if (StorePage.Instance != null && StorePage.Instance.IsStoreReady)
        {
            BuildStoreUI(StorePage.Instance.GetProducts());
        }
    }

    private void OnDisable()
    {
        StorePage.OnStoreReady -= BuildStoreUI;
        StorePage.OnPurchaseSuccess -= HandlePurchaseSuccess;
        StorePage.OnPurchaseFailedEvent -= HandlePurchaseFailed;

        if (continueButton != null) continueButton.onClick.RemoveListener(OnContinueClicked);
        if (tryAgainButton != null) tryAgainButton.onClick.RemoveListener(OnTryAgainClicked);
        if (restorePurchaseButton != null) restorePurchaseButton.onClick.RemoveListener(StorePage.Instance.RestorePurchases);
    }

    private void DetermineInitialCanvas()
    {
        bool isPremium = false;

        if (SaveManager.Instance != null && SaveManager.Instance.CurrentData != null)
        {
            isPremium = SaveManager.Instance.CurrentData.isPremiumSubscribed;
        }

        ShowCanvas(isPremium ? _subscribedCanvas : _subscriptionCanvas);
    }

    private void BuildStoreUI(List<Product> availableProducts)
    {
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

        ShowCanvas(_paymentSuccessCanvas);
    }

    private void HandlePurchaseFailed(string productId, string reason)
    {
        Debug.LogWarning($"[StoreUIManager] FAILED: {productId} because {reason}");

        ShowCanvas(_paymentFailedCanvas);
    }

    private void OnContinueClicked()
    {
        GameContext.Instance.SceneLoader.LoadScene(mainMenuSceneName);
    }

    private void OnTryAgainClicked()
    {
        ShowCanvas(_subscriptionCanvas);
    }

    private void ShowCanvas(GameObject targetCanvas)
    {
        if (_subscriptionCanvas != null) _subscriptionCanvas.SetActive(false);
        if (_subscribedCanvas != null) _subscribedCanvas.SetActive(false);
        if (_paymentSuccessCanvas != null) _paymentSuccessCanvas.SetActive(false);
        if (_paymentFailedCanvas != null) _paymentFailedCanvas.SetActive(false);

        if (targetCanvas != null) targetCanvas.SetActive(true);
    }
}