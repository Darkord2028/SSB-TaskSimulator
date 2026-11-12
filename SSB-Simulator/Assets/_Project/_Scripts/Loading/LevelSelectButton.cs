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

        private void Start()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentData != null)
            {
                LevelRecord record = SaveManager.Instance.CurrentData.GetLevelRecord(level, world);

                bool isPremium = SaveManager.Instance.CurrentData.isPremiumSubscribed || SaveManager.Instance.unlockAllLevels;

                bool isFreeLevel = (level <= maxUnlockedLevels);

                if (record != null && record.isCompleted)
                {
                    _buttonState = LevelSelectButtonState.Completed;
                }
                else
                {
                    if (isFreeLevel)
                    {
                        _buttonState = LevelSelectButtonState.Unlocked;
                    }
                    else
                    {
                        if (isPremium)
                        {
                            _buttonState = LevelSelectButtonState.Unlocked;
                        }
                        else
                        {
                            _buttonState = LevelSelectButtonState.Locked;
                        }
                    }
                }
            }
            else
            {
                _buttonState = level <= maxUnlockedLevels ? LevelSelectButtonState.Unlocked : LevelSelectButtonState.Locked;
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