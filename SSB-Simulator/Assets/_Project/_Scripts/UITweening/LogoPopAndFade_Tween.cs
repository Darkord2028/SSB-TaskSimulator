using DG.Tweening;
using SSB;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(CanvasGroup))]
public class LogoPopAndFade_Tween : MonoBehaviour
{
    [Header("Timing & Delays")]
    [Tooltip("Wait time in seconds before the animation begins.")]
    [SerializeField] private float delayBefore = 0.5f;

    [Tooltip("Duration of the pop and fade animation.")]
    [SerializeField] private float duration = 1.2f;

    [Tooltip("Hold time in seconds after the animation finishes before onComplete is invoked.")]
    [SerializeField] private float delayAfter = 1.5f;

    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool ignoreTimeScale = false;

    [Header("Animation Settings")]
    [SerializeField] private Vector3 startScale = Vector3.zero;
    [SerializeField] private Vector3 endScale = Vector3.one;
    [SerializeField] private Ease scaleEase = Ease.OutBack;
    [SerializeField] private Ease fadeEase = Ease.InOutQuad;

    [Header("Unity Events")]
    public UnityEvent onStart;
    public UnityEvent onComplete;

    private CanvasGroup _canvasGroup;
    private Sequence _splashSequence;

    private void Awake()
    {
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private void Start()
    {
        if (playOnStart)
        {
            PlaySplashAnimation();
        }
    }

    public void PlaySplashAnimation()
    {
        // Cancel any active sequence to prevent overlapping
        _splashSequence?.Kill();

        // Reset visual state
        transform.localScale = startScale;
        _canvasGroup.alpha = 0f;

        _splashSequence = DOTween.Sequence();
        _splashSequence.SetUpdate(ignoreTimeScale);

        // 1. Initial delay
        if (delayBefore > 0f)
        {
            _splashSequence.AppendInterval(delayBefore);
        }

        // 2. Main pop & fade (run concurrently via Join)
        _splashSequence.Append(transform.DOScale(endScale, duration).SetEase(scaleEase));
        _splashSequence.Join(_canvasGroup.DOFade(1f, duration).SetEase(fadeEase));

        // 3. Post-animation delay / hold
        if (delayAfter > 0f)
        {
            _splashSequence.AppendInterval(delayAfter);
        }

        // Event hooks
        _splashSequence.OnStart(() => onStart?.Invoke());
        _splashSequence.OnComplete(() => onComplete?.Invoke());
    }

    private void OnDestroy()
    {
        _splashSequence?.Kill();
        transform.DOKill();
        if (_canvasGroup != null) _canvasGroup.DOKill();
    }

    public void LoadScene(string sceneName)
    {
        GameContext.Instance.SceneLoader.LoadScene(sceneName);
    }
}