using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

public class ButtonPulse_Tween : MonoBehaviour
{
    [Header("Timing & Delays")]
    [Tooltip("Wait time in seconds before the first pulse starts.")]
    [SerializeField] private float delayBefore = 0f;

    [Tooltip("Total time taken for a single full pulse cycle (expand + contract).")]
    [SerializeField] private float pulseDuration = 0.6f;

    [Tooltip("Pause duration between consecutive pulses (e.g. heartbeat effect).")]
    [SerializeField] private float delayBetweenPulses = 0f;

    [Tooltip("Wait time after the final loop completes before onComplete is invoked (finite loops only).")]
    [SerializeField] private float delayAfter = 0f;

    [Header("Loop Settings")]
    [Tooltip("If true, pulses continuously until stopped via script or disabled.")]
    [SerializeField] private bool infiniteLoop = true;

    [Tooltip("Number of pulses to run when Infinite Loop is disabled.")]
    [SerializeField] private int loopCount = 3;

    [Header("Animation Settings")]
    [SerializeField] private Vector3 pulseScale = new Vector3(1.15f, 1.15f, 1.15f);
    [SerializeField] private Ease pulseEase = Ease.InOutSine;
    [SerializeField] private bool playOnStart = true;
    [SerializeField] private bool ignoreTimeScale = false;

    [Header("Unity Events")]
    public UnityEvent onStart;
    public UnityEvent onComplete;

    private Sequence _pulseSequence;
    private Vector3 _originalScale;

    private void Awake()
    {
        _originalScale = transform.localScale;
    }

    private void Start()
    {
        if (playOnStart)
        {
            StartPulse();
        }
    }

    public void StartPulse()
    {
        _pulseSequence?.Kill();
        transform.localScale = _originalScale;

        float halfDuration = pulseDuration * 0.5f;

        if (infiniteLoop)
        {
            // INFINITE LOOP: Must be the root sequence to avoid DOTween warnings.
            _pulseSequence = DOTween.Sequence();
            _pulseSequence.SetUpdate(ignoreTimeScale);

            _pulseSequence.Append(transform.DOScale(pulseScale, halfDuration).SetEase(pulseEase));
            _pulseSequence.Append(transform.DOScale(_originalScale, halfDuration).SetEase(pulseEase));

            if (delayBetweenPulses > 0f)
            {
                _pulseSequence.AppendInterval(delayBetweenPulses);
            }

            // SetDelay applies a one-time startup wait (it does NOT repeat on loops)
            if (delayBefore > 0f)
            {
                _pulseSequence.SetDelay(delayBefore);
            }

            _pulseSequence.SetLoops(-1); // Safe because this is the outermost root sequence
            _pulseSequence.OnStart(() => onStart?.Invoke());
        }
        else
        {
            // FINITE LOOP: Safe to use a master timeline with a nested cycle.
            _pulseSequence = DOTween.Sequence();
            _pulseSequence.SetUpdate(ignoreTimeScale);

            if (delayBefore > 0f)
            {
                _pulseSequence.AppendInterval(delayBefore);
            }

            Sequence singleCycle = DOTween.Sequence();
            singleCycle.Append(transform.DOScale(pulseScale, halfDuration).SetEase(pulseEase));
            singleCycle.Append(transform.DOScale(_originalScale, halfDuration).SetEase(pulseEase));

            if (delayBetweenPulses > 0f)
            {
                singleCycle.AppendInterval(delayBetweenPulses);
            }

            singleCycle.SetLoops(Mathf.Max(1, loopCount));
            _pulseSequence.Append(singleCycle);

            if (delayAfter > 0f)
            {
                _pulseSequence.AppendInterval(delayAfter);
            }

            _pulseSequence.OnStart(() => onStart?.Invoke());
            _pulseSequence.OnComplete(() => onComplete?.Invoke());
        }
    }

    /// <summary>
    /// Smoothly returns the button to original scale and triggers onComplete.
    /// </summary>
    public void StopPulse(float returnDuration = 0.15f)
    {
        _pulseSequence?.Kill();
        _pulseSequence = null;

        transform.DOScale(_originalScale, returnDuration)
            .SetUpdate(ignoreTimeScale)
            .OnComplete(() => onComplete?.Invoke());
    }

    private void OnDisable()
    {
        _pulseSequence?.Kill();
        transform.localScale = _originalScale;
    }

    private void OnDestroy()
    {
        _pulseSequence?.Kill();
        transform.DOKill();
    }
}