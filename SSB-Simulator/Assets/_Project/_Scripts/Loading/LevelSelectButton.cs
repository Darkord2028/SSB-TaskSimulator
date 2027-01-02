using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SSB
{
    public enum LevelSelectButtonState
    {
        Locked, Unlocked, Completed, Selected
    }

    [RequireComponent(typeof(Button))]
    public class LevelSelectButton : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private int world;
        [SerializeField] private int level;

        [Header("Flags")]
        [SerializeField] private LevelSelectButtonState _buttonState;
        [Tooltip("Offline fallback only (used before GET /catalogue loads). Once loaded, server locked/is_free controls access.")]
        [SerializeField] private int maxUnlockedLevels;

        [Header("Sprites")]
        [SerializeField] private Color defaultColor;
        [SerializeField] private Color selectedColor;
        [SerializeField] private Color completedColor;
        [SerializeField] private Color lockedColor;
        [SerializeField] private Image lockImage;
        [SerializeField] private Image tickImage;
        [SerializeField] private TextMeshProUGUI levelText;

        private Button _button;
        private Image _image;
        private bool _subscribedToAuth;
        private bool _subscribedToSave;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
        }

        private void OnEnable()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_image == null) _image = GetComponent<Image>();

<<<<<<< Updated upstream
            TrySubscribeEvents();
            StorePage.OnSubscriptionStatusUpdated += HandleSubscriptionChanged;

            // 1. Render immediately from cached catalogue / store state
            RefreshButtonState();

            // 2. Fetch fresh GET /catalogue (deduplicated inside AuthManager so only 1 HTTP call runs)
            RequestCatalogueRefresh();
        }

        private void Start()
        {
            // Retry event hookup in case singletons initialized after OnEnable
            TrySubscribeEvents();
            RefreshButtonState();
            RequestCatalogueRefresh();
        }

        private void OnDisable()
        {
            if (_subscribedToAuth && AuthManager.Instance != null)
            {
                AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;
                AuthManager.Instance.OnCatalogueRefreshed -= HandleCatalogueRefreshed;
            }
            _subscribedToAuth = false;

            if (_subscribedToSave && SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSubscriptionStatusChanged -= HandleSubscriptionChanged;
                SaveManager.Instance.OnCatalogueSynced -= HandleCatalogueSynced;
            }
            _subscribedToSave = false;

            StorePage.OnSubscriptionStatusUpdated -= HandleSubscriptionChanged;
        }

        private void TrySubscribeEvents()
        {
            if (!_subscribedToAuth && AuthManager.Instance != null)
            {
                AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;
                AuthManager.Instance.OnCatalogueRefreshed += HandleCatalogueRefreshed;
                _subscribedToAuth = true;
            }

            if (!_subscribedToSave && SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSubscriptionStatusChanged += HandleSubscriptionChanged;
                SaveManager.Instance.OnCatalogueSynced += HandleCatalogueSynced;
                _subscribedToSave = true;
            }
        }

        private void RequestCatalogueRefresh()
        {
            if (AuthManager.Instance != null && !string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                _ = AuthManager.Instance.GetCatalogue();
            }
=======
            if (AuthManager.Instance != null)
                AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSubscriptionStatusChanged += HandleSubscriptionChanged;
                SaveManager.Instance.OnCatalogueSynced += HandleCatalogueSynced;
            }

            StorePage.OnSubscriptionStatusUpdated += HandleSubscriptionChanged;

            RefreshButtonState();
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
                AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSubscriptionStatusChanged -= HandleSubscriptionChanged;
                SaveManager.Instance.OnCatalogueSynced -= HandleCatalogueSynced;
            }

            StorePage.OnSubscriptionStatusUpdated -= HandleSubscriptionChanged;
>>>>>>> Stashed changes
        }

        private void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
        {
            RefreshButtonState(access);
        }

<<<<<<< Updated upstream
        private void HandleCatalogueRefreshed(AuthManager.CatalogueResponse catalogue)
        {
            RefreshButtonState();
        }

=======
>>>>>>> Stashed changes
        private void HandleSubscriptionChanged(bool isSubscribed)
        {
            RefreshButtonState();
        }

        private void HandleCatalogueSynced()
        {
            RefreshButtonState();
        }

        public void RefreshButtonState(AuthManager.PlayerAccessData liveAccess = null)
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_image == null) _image = GetComponent<Image>();

<<<<<<< Updated upstream
            var auth = AuthManager.Instance;
            var save = SaveManager.Instance;
            var access = liveAccess ?? (auth != null ? auth.CurrentAccess : null);

            bool debugUnlockAll = save != null && save.unlockAllLevels;
            bool hasStoreSubscription = StorePage.Instance != null && StorePage.Instance.HasActiveStoreSubscription;

            bool isUnlocked;
            bool isCompleted;

            // PRIMARY SOURCE: Live GET /catalogue data (locked, is_free, completed)
            if (auth != null && auth.TryGetCatalogueLevel(world, level, out var catalogueLevel))
            {
                bool serverPaidAccess =
                    (auth.CurrentCatalogue != null && auth.CurrentCatalogue.can_play_paid_levels) ||
                    (access != null && access.can_play_paid_levels);

                // Unlocked if server says locked == false, OR player has active Store IAP / paid access / debug toggle
                isUnlocked = debugUnlockAll || !catalogueLevel.locked || hasStoreSubscription || serverPaidAccess;

                // Completed if server catalogue says completed == true (also reflects instant local completion)
                isCompleted = catalogueLevel.completed
                    || (save != null && save.IsLevelCompleted(world, level));
            }
            else
            {
                // FALLBACK: Offline or before GET /catalogue finishes loading
                bool isFreeLevel = (level <= maxUnlockedLevels);
                bool hasPremium =
                    hasStoreSubscription ||
                    (save != null && save.HasActivePremiumAccess) ||
                    (access != null && access.can_play_paid_levels);

                isUnlocked = debugUnlockAll || hasPremium || isFreeLevel
                    || (save != null && access == null && save.IsLevelUnlocked(world, level));

                isCompleted = save != null && save.IsLevelCompleted(world, level);
=======
            var access = liveAccess ?? (AuthManager.Instance != null ? AuthManager.Instance.CurrentAccess : null);
            bool isFreeLevel = (level <= maxUnlockedLevels);
            bool isCompleted = SaveManager.Instance != null && SaveManager.Instance.IsLevelCompleted(world, level);
            bool debugUnlockAll = SaveManager.Instance != null && SaveManager.Instance.unlockAllLevels;

            bool hasPremium =
                (SaveManager.Instance != null && SaveManager.Instance.HasActivePremiumAccess) ||
                (StorePage.Instance != null && StorePage.Instance.HasActiveStoreSubscription) ||
                (access != null && access.can_play_paid_levels);

            bool isUnlocked;
            if (debugUnlockAll || hasPremium || isFreeLevel)
            {
                isUnlocked = true;
            }
            else if (access != null)
            {
                // Logged in without active store or LMS subscription: only unlock if server catalogue explicitly allows it
                isUnlocked = SaveManager.Instance != null && SaveManager.Instance.IsServerLevelUnlocked(world, level);
            }
            else if (SaveManager.Instance != null)
            {
                // Offline / pre-login fallback
                isUnlocked = SaveManager.Instance.IsLevelUnlocked(world, level);
            }
            else
            {
                isUnlocked = false;
>>>>>>> Stashed changes
            }

            // Always evaluate Locked before Completed so expired subscriptions cannot replay paid levels
            if (!isUnlocked)
            {
                _buttonState = LevelSelectButtonState.Locked;
            }
            else if (isCompleted)
            {
                _buttonState = LevelSelectButtonState.Completed;
            }
            else
            {
                _buttonState = LevelSelectButtonState.Unlocked;
            }

            HandleButtonState(_buttonState);
        }

        public void HandleButtonState(LevelSelectButtonState buttonState)
        {
            _buttonState = buttonState;

            if (buttonState == LevelSelectButtonState.Locked)
            {
                _image.color = lockedColor;
                _button.interactable = false;
                if (lockImage != null) lockImage.enabled = true;
                if (tickImage != null) tickImage.enabled = false;
                if (levelText != null) levelText.enabled = false;
            }
            else if (buttonState == LevelSelectButtonState.Unlocked)
            {
                _image.color = defaultColor;
                _button.interactable = true;
                if (lockImage != null) lockImage.enabled = false;
                if (tickImage != null) tickImage.enabled = false;
                if (levelText != null) levelText.enabled = true;
            }
            else if (buttonState == LevelSelectButtonState.Completed)
            {
                _image.color = completedColor;
                _button.interactable = true;
                if (lockImage != null) lockImage.enabled = false;
                if (tickImage != null) tickImage.enabled = true;
                if (levelText != null) levelText.enabled = true;
            }
            else if (buttonState == LevelSelectButtonState.Selected)
            {
                _image.color = selectedColor;
                if (lockImage != null) lockImage.enabled = false;
                if (tickImage != null) tickImage.enabled = false;
                if (levelText != null) levelText.enabled = true;
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (_buttonState == LevelSelectButtonState.Locked) return;

            _image.color = selectedColor;
            if (lockImage != null) lockImage.enabled = false;
            if (tickImage != null) tickImage.enabled = false;

            LevelLoader.Instance.SetLevel(world, level, this);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            HandleButtonState(_buttonState);
        }

        public void SetButtonState(LevelSelectButtonState buttonState)
        {
            _buttonState = buttonState;
            HandleButtonState(_buttonState);
        }

        public LevelSelectButtonState GetButtonState()
        {
            return _buttonState;
        }
    }
}