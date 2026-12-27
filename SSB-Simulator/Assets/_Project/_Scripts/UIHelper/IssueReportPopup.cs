using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    public class IssueReportPopup : MonoBehaviour
    {
        private const int MaxIssueLength = 5000;

        [Header("Popup UI")]
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private TMP_InputField issueInputField;
        [SerializeField] private TMP_Text characterCountText; // Optional (e.g., "0 / 5000")
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private Button submitButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private GameObject loadingIndicator; // Optional

        [Header("Behavior")]
        [Tooltip("Seconds to show the 201 confirmation message before closing the popup.")]
        [SerializeField] private float closeDelayAfterSuccess = 1.2f;

        /// <summary>
        /// Optional hook if another UI script wants to display a toast after the popup closes.
        /// </summary>
        public event Action<string> OnIssueSubmitted;

        private bool _isSubmitting;
        private float _rateLimitEndUnscaledTime;
        private int _lastDisplayedCooldownSec = -1;
        private int _popupSessionId;

        private void Awake()
        {
            if (issueInputField != null)
            {
                issueInputField.characterLimit = MaxIssueLength;
                issueInputField.onValueChanged.AddListener(HandleInputChanged);
            }

            if (submitButton != null)
                submitButton.onClick.AddListener(HandleSubmitClicked);

            if (cancelButton != null)
                cancelButton.onClick.AddListener(ClosePopup);

            SetLoading(false);
            UpdateCharacterCount("");
        }

        private void OnDestroy()
        {
            if (issueInputField != null)
                issueInputField.onValueChanged.RemoveListener(HandleInputChanged);

            if (submitButton != null)
                submitButton.onClick.RemoveListener(HandleSubmitClicked);

            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(ClosePopup);
        }

        private void Update()
        {
            if (_rateLimitEndUnscaledTime <= 0f)
                return;

            float remaining = _rateLimitEndUnscaledTime - Time.unscaledTime;
            if (remaining <= 0f)
            {
                _rateLimitEndUnscaledTime = 0f;
                _lastDisplayedCooldownSec = -1;
                SetStatus("");
                RefreshInteractableState();
                return;
            }

            int secondsLeft = Mathf.CeilToInt(remaining);
            if (secondsLeft != _lastDisplayedCooldownSec)
            {
                _lastDisplayedCooldownSec = secondsLeft;
                SetStatus($"Too many reports. Please wait {secondsLeft}s before submitting again.");
            }
        }

        /// <summary>
        /// Wire this to your Settings / Pause menu "Report an Issue" button.
        /// </summary>
        public void OpenPopup()
        {
            _popupSessionId++;

            if (popupRoot != null)
                popupRoot.SetActive(true);

            if (issueInputField != null)
                issueInputField.text = "";

            UpdateCharacterCount("");

            if (_rateLimitEndUnscaledTime <= Time.unscaledTime)
            {
                _rateLimitEndUnscaledTime = 0f;
                _lastDisplayedCooldownSec = -1;
                SetStatus("");
            }

            SetLoading(false);
            RefreshInteractableState();
        }

        public void ClosePopup()
        {
            if (_isSubmitting)
                return;

            _popupSessionId++;

            if (popupRoot != null)
                popupRoot.SetActive(false);
        }

        private void HandleInputChanged(string value)
        {
            UpdateCharacterCount(value);

            // Clear non-rate-limit validation message as soon as the player edits
            if (_rateLimitEndUnscaledTime <= 0f && !_isSubmitting)
                SetStatus("");
        }

        private void HandleSubmitClicked()
        {
            if (_isSubmitting)
                return;

            if (Time.unscaledTime < _rateLimitEndUnscaledTime)
                return;

            _ = SubmitIssueAsync();
        }

        private async Task SubmitIssueAsync()
        {
            if (AuthManager.Instance == null)
            {
                SetStatus("Unable to connect right now. Please try again.");
                return;
            }

            string rawText = issueInputField != null ? issueInputField.text : "";
            string trimmed = rawText != null ? rawText.Trim() : "";

            if (string.IsNullOrEmpty(trimmed))
            {
                SetStatus("Please describe the issue before submitting.");
                return;
            }

            if (trimmed.Length > MaxIssueLength)
            {
                SetStatus($"Issue must be {MaxIssueLength} characters or fewer.");
                return;
            }

            int sessionAtStart = _popupSessionId;
            _isSubmitting = true;
            SetLoading(true);
            SetStatus("Submitting...");
            RefreshInteractableState();

            AuthManager.IssueReportResult result = await AuthManager.Instance.ReportIssue(trimmed);

            if (this == null)
                return;

            _isSubmitting = false;
            SetLoading(false);

            switch (result.Status)
            {
                case AuthManager.IssueReportStatus.Success:
                    string confirmation = !string.IsNullOrEmpty(result.Message)
                        ? result.Message
                        : "Your issue has been reported.";

                    if (issueInputField != null)
                        issueInputField.text = "";

                    UpdateCharacterCount("");
                    SetStatus(confirmation);
                    OnIssueSubmitted?.Invoke(confirmation);

                    if (closeDelayAfterSuccess > 0f)
                    {
                        await Task.Delay(TimeSpan.FromSeconds(closeDelayAfterSuccess));
                        if (this == null || _popupSessionId != sessionAtStart)
                            return;
                    }

                    ClosePopup();
                    break;

                case AuthManager.IssueReportStatus.RateLimited:
                    int waitSeconds = Mathf.Max(1, result.RetryAfterSeconds);
                    _rateLimitEndUnscaledTime = Time.unscaledTime + waitSeconds;
                    _lastDisplayedCooldownSec = waitSeconds;
                    SetStatus($"Too many reports. Please wait {waitSeconds}s before submitting again.");
                    RefreshInteractableState();
                    break;

                case AuthManager.IssueReportStatus.Unauthorized:
                    SetStatus("Your session has expired. Please sign in again.");
                    RefreshInteractableState();
                    break;

                case AuthManager.IssueReportStatus.Forbidden:
                    SetStatus("Your account cannot submit issue reports right now.");
                    RefreshInteractableState();
                    break;

                case AuthManager.IssueReportStatus.ValidationFailed:
                    SetStatus(!string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                        ? AuthManager.Instance.LastErrorMessage
                        : "Please enter a valid description (1-5000 characters).");
                    RefreshInteractableState();
                    break;

                case AuthManager.IssueReportStatus.NetworkError:
                default:
                    SetStatus(!string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                        ? AuthManager.Instance.LastErrorMessage
                        : "Could not send report. Check your connection and try again.");
                    RefreshInteractableState();
                    break;
            }
        }

        private void RefreshInteractableState()
        {
            bool rateLimited = Time.unscaledTime < _rateLimitEndUnscaledTime;

            if (submitButton != null)
                submitButton.interactable = !_isSubmitting && !rateLimited;

            if (cancelButton != null)
                cancelButton.interactable = !_isSubmitting;

            if (issueInputField != null)
                issueInputField.interactable = !_isSubmitting;
        }

        private void SetLoading(bool active)
        {
            if (loadingIndicator != null)
                loadingIndicator.SetActive(active);
        }

        private void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message;
        }

        private void UpdateCharacterCount(string value)
        {
            if (characterCountText == null)
                return;

            int len = string.IsNullOrEmpty(value) ? 0 : value.Length;
            characterCountText.text = $"{len} / {MaxIssueLength}";
        }
    }
}