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

        private void Awake()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();
        }

        private void OnEnable()
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_image == null) _image = GetComponent<Image>();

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
        }

        private void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
        {
            RefreshButtonState(access);
        }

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