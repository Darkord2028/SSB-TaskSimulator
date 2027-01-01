using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    /// <summary>
    /// Guided spotlight tutorial for the entire Home Screen.
    /// Overlays a 4-quadrant dimmed backdrop around target UI elements and positions
    /// a floating tooltip card with smooth transitions, progress bar, and directional pointer.
    /// </summary>
    public class HomeGuidedTutorialController : MonoBehaviour
    {
        private const string CompletedPrefKey = "SSB_HomeGuidedTutorial_Completed";

        [Serializable]
        public class GuidedStep
        {
            public string title;

            [TextArea(2, 5)]
            public string description;

            [Tooltip("One or more RectTransforms to highlight together. Leave empty for a centered welcome step.")]
            public RectTransform[] targets;

            [Tooltip("Extra padding around the highlighted target rect in canvas units.")]
            public float padding = 18f;
        }

        [Header("Behaviour")]
        [SerializeField] private bool showAutomaticallyOnFirstVisit = true;
        [SerializeField] private bool alwaysShowInEditorForTesting = false;
        [SerializeField] private float cardMarginFromTarget = 26f;
        [SerializeField] private float screenEdgeMargin = 32f;
        [SerializeField] private float transitionSpeed = 12f;

        [Header("Overlay References")]
        [SerializeField] private RectTransform canvasRect;
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private CanvasGroup overlayCanvasGroup;
        [SerializeField] private RectTransform dimTop;
        [SerializeField] private RectTransform dimBottom;
        [SerializeField] private RectTransform dimLeft;
        [SerializeField] private RectTransform dimRight;
        [SerializeField] private RectTransform highlightFrame;
        [SerializeField] private UnityEngine.UI.Image highlightFrameImage;

        [Header("Tooltip Card")]
        [SerializeField] private RectTransform tooltipCard;
        [SerializeField] private CanvasGroup tooltipCardCanvasGroup;
        [SerializeField] private RectTransform pointerArrow;
        [SerializeField] private RectTransform progressBarFill;
        [SerializeField] private TMP_Text stepCounterText;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private UnityEngine.UI.Button backButton;
        [SerializeField] private UnityEngine.UI.Button nextButton;
        [SerializeField] private TMP_Text nextButtonText;
        [SerializeField] private UnityEngine.UI.Button skipButton;

        [Header("Replay Trigger")]
        [SerializeField] private UnityEngine.UI.Button replayTutorialButton;

        [Header("Steps")]
        [SerializeField] private List<GuidedStep> steps = new List<GuidedStep>();

        private int _currentStepIndex;
        private bool _isActive;
        private float _cardAnimProgress = 1f;
        private float _targetProgressFill = 1f;
        private float _currentProgressFill;
        private Camera _uiCamera;
        private Canvas _rootCanvas;
        private Sprite _runtimeBorderSprite;

        private enum CardPlacement
        {
            Centered,
            Below,
            Above,
            Right,
            Left
        }

        private void Awake()
        {
            _rootCanvas = GetComponentInParent<Canvas>();
            if (_rootCanvas != null && canvasRect == null)
            {
                canvasRect = _rootCanvas.GetComponent<RectTransform>();
            }

            if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                _uiCamera = _rootCanvas.worldCamera != null ? _rootCanvas.worldCamera : Camera.main;
            }

            EnsureRoundedHighlightBorderSprite();

            if (backButton != null) backButton.onClick.AddListener(PreviousStep);
            if (nextButton != null) nextButton.onClick.AddListener(NextStep);
            if (skipButton != null) skipButton.onClick.AddListener(FinishTutorial);
            if (replayTutorialButton != null) replayTutorialButton.onClick.AddListener(StartTutorial);
        }

        private void Start()
        {
            bool hasCompleted = PlayerPrefs.GetInt(CompletedPrefKey, 0) == 1;
            bool shouldShow = showAutomaticallyOnFirstVisit && !hasCompleted;

#if UNITY_EDITOR
            if (alwaysShowInEditorForTesting)
            {
                shouldShow = true;
            }
#endif

            if (shouldShow && steps.Count > 0)
            {
                StartTutorial();
            }
            else
            {
                SetOverlayActive(false);
            }
        }

        private void LateUpdate()
        {
            if (!_isActive || steps.Count == 0)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (overlayCanvasGroup != null && overlayCanvasGroup.alpha < 1f)
            {
                overlayCanvasGroup.alpha = Mathf.MoveTowards(overlayCanvasGroup.alpha, 1f, dt * transitionSpeed);
            }

            if (_cardAnimProgress < 1f)
            {
                _cardAnimProgress = Mathf.MoveTowards(_cardAnimProgress, 1f, dt * transitionSpeed);
                float eased = 1f - Mathf.Pow(1f - _cardAnimProgress, 3f);

                if (tooltipCard != null)
                {
                    float s = Mathf.Lerp(0.95f, 1f, eased);
                    tooltipCard.localScale = new Vector3(s, s, 1f);
                }

                if (tooltipCardCanvasGroup != null)
                {
                    tooltipCardCanvasGroup.alpha = eased;
                }
            }

            if (progressBarFill != null && !Mathf.Approximately(_currentProgressFill, _targetProgressFill))
            {
                _currentProgressFill = Mathf.MoveTowards(_currentProgressFill, _targetProgressFill, dt * 4f);
                progressBarFill.anchorMax = new Vector2(_currentProgressFill, 1f);
            }

            if (highlightFrame != null && highlightFrame.gameObject.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3.5f) * 0.01f;
                highlightFrame.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public void StartTutorial()
        {
            if (steps == null || steps.Count == 0)
            {
                return;
            }

            Canvas.ForceUpdateCanvases();
            _currentStepIndex = 0;
            _currentProgressFill = 0f;
            if (overlayCanvasGroup != null) overlayCanvasGroup.alpha = 0f;
            SetOverlayActive(true);
            ShowStep(_currentStepIndex);
        }

        public void NextStep()
        {
            if (_currentStepIndex < steps.Count - 1)
            {
                ShowStep(_currentStepIndex + 1);
            }
            else
            {
                FinishTutorial();
            }
        }

        public void PreviousStep()
        {
            if (_currentStepIndex > 0)
            {
                ShowStep(_currentStepIndex - 1);
            }
        }

        public void FinishTutorial()
        {
            PlayerPrefs.SetInt(CompletedPrefKey, 1);
            PlayerPrefs.Save();
            SetOverlayActive(false);
        }

        public void ResetTutorialProgress()
        {
            PlayerPrefs.DeleteKey(CompletedPrefKey);
            PlayerPrefs.Save();
        }

        private void SetOverlayActive(bool active)
        {
            _isActive = active;
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(active);
            }

            if (replayTutorialButton != null)
            {
                replayTutorialButton.gameObject.SetActive(!active);
            }
        }

        private void ShowStep(int index)
        {
            _currentStepIndex = Mathf.Clamp(index, 0, steps.Count - 1);
            GuidedStep step = steps[_currentStepIndex];

            _cardAnimProgress = 0f;
            _targetProgressFill = (float)(_currentStepIndex + 1) / steps.Count;

            if (stepCounterText != null)
            {
                stepCounterText.text = $"STEP {_currentStepIndex + 1} OF {steps.Count}";
            }

            if (titleText != null)
            {
                titleText.text = step.title;
            }

            if (descriptionText != null)
            {
                descriptionText.text = step.description;
            }

            if (backButton != null)
            {
                backButton.interactable = _currentStepIndex > 0;
                CanvasGroup backGroup = backButton.GetComponent<CanvasGroup>();
                if (backGroup != null)
                {
                    backGroup.alpha = _currentStepIndex > 0 ? 1f : 0.35f;
                }
            }

            if (nextButtonText != null)
            {
                nextButtonText.text = _currentStepIndex == steps.Count - 1 ? "Finish" : "Next";
            }

            UpdateSpotlightAndCard(step);
        }

        private void UpdateSpotlightAndCard(GuidedStep step)
        {
            if (canvasRect == null)
            {
                return;
            }

            Rect canvasBounds = canvasRect.rect;

            if (TryGetCombinedCanvasRect(step.targets, step.padding, out Rect targetRect))
            {
                float minX = Mathf.Max(canvasBounds.xMin, targetRect.xMin);
                float maxX = Mathf.Min(canvasBounds.xMax, targetRect.xMax);
                float minY = Mathf.Max(canvasBounds.yMin, targetRect.yMin);
                float maxY = Mathf.Min(canvasBounds.yMax, targetRect.yMax);

                ApplyDimPanels(canvasBounds, minX, maxX, minY, maxY);

                if (highlightFrame != null)
                {
                    highlightFrame.gameObject.SetActive(true);
                    highlightFrame.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
                    highlightFrame.sizeDelta = new Vector2(Mathf.Max(0f, maxX - minX), Mathf.Max(0f, maxY - minY));
                    highlightFrame.localScale = Vector3.one;
                }

                PositionTooltipCardNearTarget(canvasBounds, new Rect(minX, minY, maxX - minX, maxY - minY));
            }
            else
            {
                ApplyDimPanels(canvasBounds, 0f, 0f, 0f, 0f);

                if (highlightFrame != null)
                {
                    highlightFrame.gameObject.SetActive(false);
                }

                if (tooltipCard != null)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipCard);
                    tooltipCard.anchoredPosition = Vector2.zero;
                }

                UpdatePointerArrow(CardPlacement.Centered, default, Vector2.zero, Vector2.zero);
            }
        }

        private void ApplyDimPanels(Rect bounds, float holeMinX, float holeMaxX, float holeMinY, float holeMaxY)
        {
            bool hasHole = holeMaxX > holeMinX && holeMaxY > holeMinY;

            if (!hasHole)
            {
                SetPanelRect(dimTop, bounds.xMin, bounds.xMax, bounds.yMin, bounds.yMax);
                SetPanelRect(dimBottom, 0f, 0f, 0f, 0f);
                SetPanelRect(dimLeft, 0f, 0f, 0f, 0f);
                SetPanelRect(dimRight, 0f, 0f, 0f, 0f);
                return;
            }

            SetPanelRect(dimTop, bounds.xMin, bounds.xMax, holeMaxY, bounds.yMax);
            SetPanelRect(dimBottom, bounds.xMin, bounds.xMax, bounds.yMin, holeMinY);
            SetPanelRect(dimLeft, bounds.xMin, holeMinX, holeMinY, holeMaxY);
            SetPanelRect(dimRight, holeMaxX, bounds.xMax, holeMinY, holeMaxY);
        }

        private static void SetPanelRect(RectTransform panel, float minX, float maxX, float minY, float maxY)
        {
            if (panel == null)
            {
                return;
            }

            float width = Mathf.Max(0f, maxX - minX);
            float height = Mathf.Max(0f, maxY - minY);
            panel.gameObject.SetActive(width > 0.5f && height > 0.5f);
            panel.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
            panel.sizeDelta = new Vector2(width, height);
        }

        private void PositionTooltipCardNearTarget(Rect canvasBounds, Rect target)
        {
            if (tooltipCard == null)
            {
                return;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipCard);
            Vector2 cardSize = tooltipCard.rect.size;
            if (cardSize.x <= 0f) cardSize.x = 560f;
            if (cardSize.y <= 0f) cardSize.y = 280f;

            float halfW = cardSize.x * 0.5f;
            float halfH = cardSize.y * 0.5f;

            float spaceAbove = canvasBounds.yMax - target.yMax - screenEdgeMargin;
            float spaceBelow = target.yMin - canvasBounds.yMin - screenEdgeMargin;
            float spaceRight = canvasBounds.xMax - target.xMax - screenEdgeMargin;
            float spaceLeft = target.xMin - canvasBounds.xMin - screenEdgeMargin;

            CardPlacement placement;
            Vector2 desiredPos;

            if (spaceBelow >= cardSize.y + cardMarginFromTarget)
            {
                placement = CardPlacement.Below;
                desiredPos = new Vector2(target.center.x, target.yMin - cardMarginFromTarget - halfH);
            }
            else if (spaceAbove >= cardSize.y + cardMarginFromTarget)
            {
                placement = CardPlacement.Above;
                desiredPos = new Vector2(target.center.x, target.yMax + cardMarginFromTarget + halfH);
            }
            else if (spaceRight >= cardSize.x + cardMarginFromTarget)
            {
                placement = CardPlacement.Right;
                desiredPos = new Vector2(target.xMax + cardMarginFromTarget + halfW, target.center.y);
            }
            else if (spaceLeft >= cardSize.x + cardMarginFromTarget)
            {
                placement = CardPlacement.Left;
                desiredPos = new Vector2(target.xMin - cardMarginFromTarget - halfW, target.center.y);
            }
            else
            {
                placement = CardPlacement.Centered;
                desiredPos = Vector2.zero;
            }

            float clampedX = Mathf.Clamp(
                desiredPos.x,
                canvasBounds.xMin + screenEdgeMargin + halfW,
                canvasBounds.xMax - screenEdgeMargin - halfW);
            float clampedY = Mathf.Clamp(
                desiredPos.y,
                canvasBounds.yMin + screenEdgeMargin + halfH,
                canvasBounds.yMax - screenEdgeMargin - halfH);

            Vector2 finalPos = new Vector2(clampedX, clampedY);
            tooltipCard.anchoredPosition = finalPos;
            UpdatePointerArrow(placement, target, finalPos, cardSize);
        }

        private void UpdatePointerArrow(CardPlacement placement, Rect target, Vector2 cardCenter, Vector2 cardSize)
        {
            if (pointerArrow == null)
            {
                return;
            }

            if (placement == CardPlacement.Centered)
            {
                pointerArrow.gameObject.SetActive(false);
                return;
            }

            pointerArrow.gameObject.SetActive(true);
            float halfW = cardSize.x * 0.5f;
            float halfH = cardSize.y * 0.5f;
            const float cornerInset = 36f;

            switch (placement)
            {
                case CardPlacement.Below:
                    float topX = Mathf.Clamp(target.center.x - cardCenter.x, -halfW + cornerInset, halfW - cornerInset);
                    pointerArrow.anchoredPosition = new Vector2(topX, halfH);
                    break;
                case CardPlacement.Above:
                    float botX = Mathf.Clamp(target.center.x - cardCenter.x, -halfW + cornerInset, halfW - cornerInset);
                    pointerArrow.anchoredPosition = new Vector2(botX, -halfH);
                    break;
                case CardPlacement.Right:
                    float leftY = Mathf.Clamp(target.center.y - cardCenter.y, -halfH + cornerInset, halfH - cornerInset);
                    pointerArrow.anchoredPosition = new Vector2(-halfW, leftY);
                    break;
                case CardPlacement.Left:
                    float rightY = Mathf.Clamp(target.center.y - cardCenter.y, -halfH + cornerInset, halfH - cornerInset);
                    pointerArrow.anchoredPosition = new Vector2(halfW, rightY);
                    break;
            }
        }

        private bool TryGetCombinedCanvasRect(RectTransform[] targets, float padding, out Rect combined)
        {
            combined = default;
            if (targets == null || targets.Length == 0 || canvasRect == null)
            {
                return false;
            }

            bool foundAny = false;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            Vector3[] corners = new Vector3[4];

            foreach (RectTransform target in targets)
            {
                if (target == null || !target.gameObject.activeInHierarchy)
                {
                    continue;
                }

                target.GetWorldCorners(corners);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(_uiCamera, corners[i]);
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, _uiCamera, out Vector2 localPoint))
                    {
                        min = Vector2.Min(min, localPoint);
                        max = Vector2.Max(max, localPoint);
                        foundAny = true;
                    }
                }
            }

            if (!foundAny)
            {
                return false;
            }

            min -= new Vector2(padding, padding);
            max += new Vector2(padding, padding);
            combined = new Rect(min.x, min.y, max.x - min.x, max.y - min.y);
            return true;
        }

        private void EnsureRoundedHighlightBorderSprite()
        {
            if (highlightFrameImage == null || highlightFrameImage.sprite != null)
            {
                return;
            }

            const int size = 64;
            const int borderSlice = 18;
            const float radius = 14f;
            const float stroke = 3.2f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "GuidedTutorialRoundedBorder",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            float boxHalf = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(Mathf.Abs(x - half) - boxHalf, 0f);
                    float dy = Mathf.Max(Mathf.Abs(y - half) - boxHalf, 0f);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;

                    // Outer edge at dist = 0, inner edge at dist = -stroke
                    float outerAlpha = Mathf.Clamp01(0.5f - dist);
                    float innerAlpha = Mathf.Clamp01(dist + stroke + 0.5f);
                    float alpha = outerAlpha * innerAlpha;

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            _runtimeBorderSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(borderSlice, borderSlice, borderSlice, borderSlice));

            highlightFrameImage.sprite = _runtimeBorderSprite;
            highlightFrameImage.type = UnityEngine.UI.Image.Type.Sliced;
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_isActive && steps != null && _currentStepIndex >= 0 && _currentStepIndex < steps.Count)
            {
                UpdateSpotlightAndCard(steps[_currentStepIndex]);
            }
        }

        private void OnDestroy()
        {
            if (backButton != null) backButton.onClick.RemoveListener(PreviousStep);
            if (nextButton != null) nextButton.onClick.RemoveListener(NextStep);
            if (skipButton != null) skipButton.onClick.RemoveListener(FinishTutorial);
            if (replayTutorialButton != null) replayTutorialButton.onClick.RemoveListener(StartTutorial);

            if (_runtimeBorderSprite != null)
            {
                if (_runtimeBorderSprite.texture != null)
                {
                    Destroy(_runtimeBorderSprite.texture);
                }
                Destroy(_runtimeBorderSprite);
            }
        }
    }
}
