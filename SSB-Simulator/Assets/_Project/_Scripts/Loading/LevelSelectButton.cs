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

        [Header("Sprites")]
        [SerializeField] private Sprite defaultSprite;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private Sprite completedSprite;
        [SerializeField] private Image lockImage;
        [SerializeField] private Image tickImage;

        private Button _button;
        private Image _image;

        private void Start()
        {
            _button = GetComponent<Button>();
            _image = GetComponent<Image>();

            HandleButtonState(_buttonState);
        }

        public void HandleButtonState(LevelSelectButtonState buttonState)
        {
            _buttonState = buttonState;

            if (buttonState == LevelSelectButtonState.Locked)
            {
                _image.sprite = defaultSprite;
                _button.interactable = false;
                lockImage.enabled = true;
                tickImage.enabled = false;
            }
            if (buttonState == LevelSelectButtonState.Unlocked)
            {
                _image.sprite = defaultSprite;
                _button.interactable = true;
                lockImage.enabled = false;
                tickImage.enabled = false;
            }
            if (buttonState == LevelSelectButtonState.Completed)
            {
                _image.sprite = completedSprite;
                _button.interactable = true;
                lockImage.enabled = false;
                tickImage.enabled = true;
            }
            if (buttonState == LevelSelectButtonState.Selected)
            {
                _image.sprite = selectedSprite;
                lockImage.enabled = false;
                tickImage.enabled = false;
            }
        }

        public void OnSelect(BaseEventData eventData)
        {
            _image.sprite = selectedSprite;
            lockImage.enabled = false;
            tickImage.enabled = false;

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