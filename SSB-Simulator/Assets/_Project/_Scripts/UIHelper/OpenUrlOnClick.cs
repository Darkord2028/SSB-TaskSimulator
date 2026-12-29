using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SSB
{
    /// <summary>
    /// Plays a looping bouncy DOTween animation on the text/UI element
    /// and opens a website in the device's default browser when clicked.
    /// </summary>
    public class OpenUrlOnClick : MonoBehaviour, IPointerClickHandler
    {
        [Header("Link")]
        [SerializeField] private string url = "https://www.veerashrayaacademy.com";

        [Header("Bouncy Animation (DOTween)")]
        [Tooltip("Leave empty to animate this GameObject, or assign a child TMP_Text RectTransform.")]
        [SerializeField] private Transform animatedTarget;
        [SerializeField] private bool playBounceOnEnable = true;
        [SerializeField] private float bounceScale = 1.08f;
        [SerializeField] private float bounceDuration = 0.6f;
        [SerializeField] private float pauseBetweenBounces = 0.8f;

        private Button _button;
        private Transform _target;
        private Vector3 _originalScale;
        private Sequence _bounceSequence;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _target = animatedTarget != null ? animatedTarget : transform;
            _originalScale = _target.localScale;
        }

        private void OnEnable()
        {
            if (_button != null)
                _button.onClick.AddListener(OpenUrl);

            if (playBounceOnEnable)
                StartBounceAnimation();
        }

        private void OnDisable()
        {
            if (_button != null)
                _button.onClick.RemoveListener(OpenUrl);

            StopBounceAnimation();
        }

        private void OnDestroy()
        {
            StopBounceAnimation();
        }

        public void StartBounceAnimation()
        {
            StopBounceAnimation();

            _target.localScale = _originalScale;

            _bounceSequence = DOTween.Sequence()
                .Append(_target.DOScale(_originalScale * bounceScale, bounceDuration * 0.35f).SetEase(Ease.OutQuad))
                .Append(_target.DOScale(_originalScale, bounceDuration * 0.65f).SetEase(Ease.OutBounce))
                .AppendInterval(pauseBetweenBounces)
                .SetLoops(-1)
                .SetUpdate(true);
        }

        public void StopBounceAnimation()
        {
            if (_bounceSequence != null && _bounceSequence.IsActive())
            {
                _bounceSequence.Kill();
                _bounceSequence = null;
            }

            if (_target != null)
                _target.localScale = _originalScale;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_button != null) return;

            OpenUrl();
        }

        public void OpenUrl()
        {
            OpenUrl(url);
        }

        public void OpenUrl(string targetUrl)
        {
            if (string.IsNullOrWhiteSpace(targetUrl))
            {
                Debug.LogWarning($"[OpenUrlOnClick] URL is empty on '{name}'.");
                return;
            }

            string formattedUrl = targetUrl.Trim();

            if (!formattedUrl.StartsWith("http://", System.StringComparison.OrdinalIgnoreCase) &&
                !formattedUrl.StartsWith("https://", System.StringComparison.OrdinalIgnoreCase))
            {
                formattedUrl = "https://" + formattedUrl;
            }

            Application.OpenURL(formattedUrl);
        }
    }
}