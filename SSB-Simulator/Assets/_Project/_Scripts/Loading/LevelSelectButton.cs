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
            {
                AuthManager.Instance.OnAccessRefreshed += HandleAccessRefreshed;
            }

            RefreshButtonState();
        }

        private void OnDisable()
        {
            if (AuthManager.Instance != null)
            {
                AuthManager.Instance.OnAccessRefreshed -= HandleAccessRefreshed;
            }
        }

        private void HandleAccessRefreshed(AuthManager.PlayerAccessData access)
        {
            RefreshButtonState(access);
        }

        public void RefreshButtonState(AuthManager.PlayerAccessData liveAccess = null)
        {
            if (_button == null) _button = GetComponent<Button>();
            if (_image == null) _image = GetComponent<Image>();

            var access = liveAccess ?? (AuthManager.Instance != null ? AuthManager.Instance.CurrentAccess : null);
            bool isFreeLevel = (level <= maxUnlockedLevels);
            bool isCompleted = SaveManager.Instance != null && SaveManager.Instance.IsLevelCompleted(world, level);

            bool isUnlocked;
            if (access != null)
            {
                // Gate paid levels strictly by can_play_paid_levels, while keeping free levels unlocked.
                // Also respect server-unlocked levels from SaveManager when not freshly revoked by a resume sync.
                bool unlockedBySave = liveAccess == null
                    && SaveManager.Instance != null
                    && SaveManager.Instance.IsLevelUnlocked(world, level);

                isUnlocked = access.can_play_paid_levels || isFreeLevel || unlockedBySave;
            }
            else if (SaveManager.Instance != null)
            {
                isUnlocked = SaveManager.Instance.IsLevelUnlocked(world, level) || isFreeLevel;
            }
            else
            {
                isUnlocked = isFreeLevel;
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