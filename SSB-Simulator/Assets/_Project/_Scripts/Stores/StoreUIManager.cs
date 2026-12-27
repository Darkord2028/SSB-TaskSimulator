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

    private bool _showingPurchaseOutcome;

    private void OnEnable()
    {
        StorePage.OnStoreReady += BuildStoreUI;
        StorePage.OnPurchaseSuccess += HandlePurchaseSuccess;
        StorePage.OnPurchaseFailedEvent += HandlePurchaseFailed;
        StorePage.OnSubscriptionStatusUpdated += HandleSubscriptionStatusUpdated;

        if (AuthManager.Instance != null)
            AuthManager.Instance.OnAccessRefreshed += HandleBackendAccessRefreshed;

        if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
        if (tryAgainButton != null) tryAgainButton.onClick.AddListener(OnTryAgainClicked);
        if (restorePurchaseButton != null) restorePurchaseButton.onClick.AddListener(OnRestoreClicked);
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
        StorePage.OnSubscriptionStatusUpdated -= HandleSubscriptionStatusUpdated;

        if (AuthManager.Instance != null)
            AuthManager.Instance.OnAccessRefreshed -= HandleBackendAccessRefreshed;

        if (continueButton != null) continueButton.onClick.RemoveListener(OnContinueClicked);
        if (tryAgainButton != null) tryAgainButton.onClick.RemoveListener(OnTryAgainClicked);
        if (restorePurchaseButton != null) restorePurchaseButton.onClick.RemoveListener(OnRestoreClicked);
    }

    private bool IsUserPremium()
    {
        bool savedPremium = SaveManager.Instance != null
            && SaveManager.Instance.CurrentData != null
            && SaveManager.Instance.CurrentData.isPremiumSubscribed;

        bool storePremium = StorePage.Instance != null
            && StorePage.Instance.HasActiveStoreSubscription;

        bool backendPremium = AuthManager.Instance != null
            && AuthManager.Instance.CurrentAccess != null
            && AuthManager.Instance.CurrentAccess.can_play_paid_levels;

        return savedPremium || storePremium || backendPremium;
    }

    private void DetermineInitialCanvas()
    {
        _showingPurchaseOutcome = false;
        ShowCanvas(IsUserPremium() ? _subscribedCanvas : _subscriptionCanvas);
    }

    private void BuildStoreUI(List<Product> availableProducts)
    {
        if (contentContainer == null || storeItemPrefab == null) return;

        foreach (Transform child in contentContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (Product product in availableProducts)
        {
            if (!product.availableToPurchase) continue;

            StoreItemUI newUIItem = Instantiate(storeItemPrefab, contentContainer);
            newUIItem.Initialize(product, id => StorePage.Instance?.BuyProduct(id));
        }
    }

    private void HandleSubscriptionStatusUpdated(bool isSubscribed)
    {
        // Don't interrupt the Payment Success screen right after a purchase
        if (_showingPurchaseOutcome) return;

        ShowCanvas(IsUserPremium() ? _subscribedCanvas : _subscriptionCanvas);
    }

    private void HandleBackendAccessRefreshed(AuthManager.PlayerAccessData access)
    {
        if (_showingPurchaseOutcome) return;

        ShowCanvas(IsUserPremium() ? _subscribedCanvas : _subscriptionCanvas);
    }

    private void HandlePurchaseSuccess(Product product)
    {
        Debug.Log($"[StoreUIManager] SUCCESS: Granted {product.definition.id} to player!");
        _showingPurchaseOutcome = true;
        ShowCanvas(_paymentSuccessCanvas);
    }

    private void HandlePurchaseFailed(string productId, string reason)
    {
        Debug.LogWarning($"[StoreUIManager] FAILED: {productId} because {reason}");
        _showingPurchaseOutcome = true;
        ShowCanvas(_paymentFailedCanvas);
    }

    private void OnRestoreClicked()
    {
        _showingPurchaseOutcome = false;
        StorePage.Instance?.RestorePurchases();
    }

    private void OnContinueClicked()
    {
        _showingPurchaseOutcome = false;
        GameContext.Instance.SceneLoader.LoadScene(mainMenuSceneName);
    }

    private void OnTryAgainClicked()
    {
        _showingPurchaseOutcome = false;
        ShowCanvas(_subscriptionCanvas);
    }

    private void ShowCanvas(GameObject targetCanvas)
    {
        SetCanvasActive(_subscriptionCanvas, targetCanvas == _subscriptionCanvas);
        SetCanvasActive(_subscribedCanvas, targetCanvas == _subscribedCanvas);
        SetCanvasActive(_paymentSuccessCanvas, targetCanvas == _paymentSuccessCanvas);
        SetCanvasActive(_paymentFailedCanvas, targetCanvas == _paymentFailedCanvas);
    }

    private static void SetCanvasActive(GameObject canvas, bool active)
    {
        if (canvas != null && canvas.activeSelf != active)
        {
            canvas.SetActive(active);
        }
    }
}