using SSB;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using System.Threading.Tasks;

public class AuthUIManager : MonoBehaviour
{
    [Header("Scene Load")]
    [SerializeField] private string sceneName;

    [Header("Feedback UI")]
    [Tooltip("Assign multiple TextMeshProUGUI elements here (e.g., one for Login screen, one for Register screen) to show network status.")]
    [SerializeField] private TextMeshProUGUI[] statusMessageTexts;

    [Header("Game Login UI")]
    [SerializeField] private TMP_InputField gameLoginIdentifier;
    [SerializeField] private TMP_InputField gameLoginPassword;
    [SerializeField] private Button gameLoginEyeBtn;
    [SerializeField] private Toggle gameLoginRememberMe;
    [SerializeField] private Button gameLoginBtn;

    [Header("LMS Login UI (Email OTP)")]
    [SerializeField] private TMP_InputField lmsLoginIdentifier;
    [FormerlySerializedAs("lmsLoginPassword")]
    [SerializeField] private TMP_InputField lmsLoginOtpInput;
    [SerializeField] private Button lmsSendOtpBtn;
    [Tooltip("Optional: auto-detects the TMP_Text child on lmsSendOtpBtn if left empty.")]
    [SerializeField] private TMP_Text lmsSendOtpBtnText;
    [SerializeField] private Toggle lmsLoginRememberMe;
    [SerializeField] private Button lmsLoginBtn;

    [Header("Registration UI: Details")]
    [SerializeField] private TMP_InputField regFullName;
    [SerializeField] private TMP_InputField regEmail;
    [SerializeField] private TMP_InputField regMobile;
    [SerializeField] private TMP_InputField regPassword;
    [SerializeField] private TMP_InputField regConfirmPassword;
    [SerializeField] private Button regPassEyeBtn;
    [SerializeField] private Button regConfirmEyeBtn;

    [Header("Registration UI: OTPs & Actions")]
    [SerializeField] private Button generateEmailOtpBtn;
    [SerializeField] private TMP_InputField emailOtpInput;

    [SerializeField] private Button generateMobileOtpBtn;
    [SerializeField] private TMP_InputField mobileOtpInput;

    [SerializeField] private Button registerBtn;

    // Internal state — Registration
    private string _currentRegistrationId = "";

    // Internal state — LMS Email OTP
    private string _lmsOtpSentEmail = "";
    private bool _isSendingLmsOtp;
    private bool _isLoggingInLms;
    private float _lmsResendCooldownRemaining;
    private int _lastDisplayedCooldownSec = -1;

    private void Start()
    {
        ConfigureLmsOtpUI();
        InitializeListeners();
        LoadSavedCredentials();

        SetOtpFieldsInteractable(false);
        SetLmsOtpState(false);
        ShowStatusMessage("", Color.white);

        if (AuthManager.Instance != null && AuthManager.Instance.HasValidSavedSession())
        {
            _ = TryRestoreSavedSessionAsync();
        }
    }

    private async Task TryRestoreSavedSessionAsync()
    {
        SetLoginInputsInteractable(false);
        ShowStatusMessage("Restoring your session...", Color.yellow);

        var syncStatus = await AuthManager.Instance.SyncLMSAccess();
        if (this == null) return;

        switch (syncStatus)
        {
            case AuthManager.LmsSyncStatus.Success:
                await FinishSessionRestoreAsync();
                return;

            case AuthManager.LmsSyncStatus.Unavailable:
                // Per API spec: 503 preserves the token. Check if the Game API itself is still reachable.
                var profile = await AuthManager.Instance.GetPlayerProfile();
                if (this == null) return;

                if (profile != null)
                {
                    await FinishSessionRestoreAsync();
                    return;
                }

                SetLoginInputsInteractable(true);
                ShowStatusMessage("Could not verify session right now. Please try again.", Color.red);
                return;

            case AuthManager.LmsSyncStatus.Conflict:
                SetLoginInputsInteractable(true);
                ShowStatusMessage(AuthManager.Instance.LastErrorMessage, Color.red);
                return;

            case AuthManager.LmsSyncStatus.Unauthorized:
            case AuthManager.LmsSyncStatus.NoToken:
            default:
                SetLoginInputsInteractable(true);
                ShowStatusMessage("Session expired. Please sign in again.", Color.yellow);
                return;
        }
    }

    private async Task FinishSessionRestoreAsync()
    {
        ShowStatusMessage("Syncing progress...", Color.green);

        if (SaveManager.Instance != null)
        {
            await SaveManager.Instance.SyncWithServer();
        }

        if (this == null) return;
        ProceedToMainMenu();
    }

    private void SetLoginInputsInteractable(bool interactable)
    {
        if (gameLoginBtn != null) gameLoginBtn.interactable = interactable;
        if (lmsSendOtpBtn != null) lmsSendOtpBtn.interactable = interactable;
        if (generateEmailOtpBtn != null) generateEmailOtpBtn.interactable = interactable;
        if (generateMobileOtpBtn != null) generateMobileOtpBtn.interactable = interactable;
    }

    private void Update()
    {
        UpdateLmsResendTimer();
    }

    private void ConfigureLmsOtpUI()
    {
        // Repurpose the old password input as a visible 6-digit numeric OTP input
        if (lmsLoginOtpInput != null)
        {
            lmsLoginOtpInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            lmsLoginOtpInput.characterLimit = 6;
            lmsLoginOtpInput.ForceLabelUpdate();
            ResetPlaceholder(lmsLoginOtpInput, "6-Digit Email OTP");
        }

        if (lmsLoginIdentifier != null)
        {
            ResetPlaceholder(lmsLoginIdentifier, "LMS Email");
        }

        if (lmsSendOtpBtnText == null && lmsSendOtpBtn != null)
        {
            lmsSendOtpBtnText = lmsSendOtpBtn.GetComponentInChildren<TMP_Text>();
        }

        UpdateSendOtpButtonLabel();
    }

    private void InitializeListeners()
    {
        // --- LOGIN ACTIONS ---
        gameLoginBtn.onClick.AddListener(OnGameLoginClicked);
        if (lmsSendOtpBtn != null) lmsSendOtpBtn.onClick.AddListener(OnSendLmsOtpClicked);
        lmsLoginBtn.onClick.AddListener(OnLmsLoginClicked);

        // --- REGISTRATION ACTIONS ---
        generateEmailOtpBtn.onClick.AddListener(OnGenerateOtpsClicked);
        generateMobileOtpBtn.onClick.AddListener(OnGenerateOtpsClicked);
        registerBtn.onClick.AddListener(OnRegisterClicked);

        // --- PASSWORD VISIBILITY ---
        gameLoginEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(gameLoginPassword));
        regPassEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(regPassword));
        regConfirmEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(regConfirmPassword));

        // --- RESET PLACEHOLDERS ON TYPING (LOGIN) ---
        gameLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginIdentifier, "Email or Mobile"));
        gameLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginPassword, "Password"));

        lmsLoginIdentifier.onValueChanged.AddListener(OnLmsEmailChanged);
        lmsLoginOtpInput.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginOtpInput, "6-Digit Email OTP"));

        // --- RESET PLACEHOLDERS ON TYPING (REGISTRATION) ---
        regFullName.onValueChanged.AddListener((val) => ResetPlaceholder(regFullName, "Full Name"));
        regEmail.onValueChanged.AddListener((val) => ResetPlaceholder(regEmail, "Email Address"));
        regMobile.onValueChanged.AddListener((val) => ResetPlaceholder(regMobile, "Mobile Number"));
        regPassword.onValueChanged.AddListener((val) => ResetPlaceholder(regPassword, "Password (min. 10 characters)"));
        regConfirmPassword.onValueChanged.AddListener((val) => ResetPlaceholder(regConfirmPassword, "Confirm Password"));
    }

    #region Login Logic

    private async void OnGameLoginClicked()
    {
        bool isValid = true;
        if (string.IsNullOrEmpty(gameLoginIdentifier.text))
        {
            ShowFieldError(gameLoginIdentifier, "Required!");
            isValid = false;
        }
        if (string.IsNullOrEmpty(gameLoginPassword.text))
        {
            ShowFieldError(gameLoginPassword, "Required!");
            isValid = false;
        }

        if (!isValid)
        {
            ShowStatusMessage("Please fill in all login fields.", Color.red);
            return;
        }

        gameLoginBtn.interactable = false;
        ShowStatusMessage("Attempting Game Login...", Color.yellow);

        string formattedIdentifier = FormatIdentifier(gameLoginIdentifier.text);

        bool success = await AuthManager.Instance.LoginViaGame(formattedIdentifier, gameLoginPassword.text);
        if (this == null) return;

        if (success)
        {
            ShowStatusMessage("Login Successful!", Color.green);
            HandleRememberMe(gameLoginRememberMe.isOn, gameLoginIdentifier.text, gameLoginPassword.text, "Game");
            await SaveManager.Instance.SyncWithServer();
            ProceedToMainMenu();
        }
        else
        {
            gameLoginBtn.interactable = true;

            string error = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "Game Login Failed. Check credentials.";

            ShowStatusMessage(error, Color.red);

            ShowFieldError(gameLoginIdentifier, "Wrong ID!");
            ShowFieldError(gameLoginPassword, "Wrong Password!");
        }
    }

    private void OnLmsEmailChanged(string newValue)
    {
        ResetPlaceholder(lmsLoginIdentifier, "LMS Email");

        // If the user edits the email after sending an OTP, require sending a new OTP for the updated email
        if (!string.IsNullOrEmpty(_lmsOtpSentEmail) &&
            !string.Equals(newValue.Trim(), _lmsOtpSentEmail, System.StringComparison.OrdinalIgnoreCase))
        {
            _lmsOtpSentEmail = "";
            lmsLoginOtpInput.text = "";
            SetLmsOtpState(false);
            UpdateSendOtpButtonLabel();
        }
    }

    private async void OnSendLmsOtpClicked()
    {
        if (_isSendingLmsOtp || _isLoggingInLms || _lmsResendCooldownRemaining > 0f)
            return;

        string email = lmsLoginIdentifier.text.Trim();
        if (string.IsNullOrEmpty(email) || !email.Contains("@") || !email.Contains("."))
        {
            ShowFieldError(lmsLoginIdentifier, "Enter a valid LMS Email!");
            ShowStatusMessage("LMS login requires your registered LMS email address.", Color.red);
            return;
        }

        _isSendingLmsOtp = true;
        if (lmsSendOtpBtn != null) lmsSendOtpBtn.interactable = false;
        if (lmsSendOtpBtnText != null) lmsSendOtpBtnText.text = "Sending...";
        lmsLoginBtn.interactable = false;

        ShowStatusMessage("Sending OTP to your LMS email...", Color.yellow);

        var response = await AuthManager.Instance.SendLmsOtp(email);
        if (this == null) return;

        _isSendingLmsOtp = false;

        if (response != null && response.otp_sent)
        {
            _lmsOtpSentEmail = email;
            lmsLoginOtpInput.text = "";
            SetLmsOtpState(true);

            string maskedEmail = response.sent_to != null ? response.sent_to.email : null;
            string statusMsg = !string.IsNullOrEmpty(maskedEmail)
                ? $"OTP sent to {maskedEmail}. Enter the 6-digit code."
                : (!string.IsNullOrEmpty(response.message) ? response.message : "OTP sent to your LMS email.");

            ShowStatusMessage(statusMsg, Color.green);

            int cooldown = response.resend_after_seconds > 0 ? response.resend_after_seconds : 30;
            StartLmsResendCooldown(cooldown);
        }
        else
        {
            string error = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "Failed to send LMS OTP. Please try again.";

            ShowStatusMessage(error, Color.red);

            // Honor server Retry-After header on 429 rate-limit responses
            if (AuthManager.Instance.LastRetryAfterSeconds > 0)
            {
                StartLmsResendCooldown(AuthManager.Instance.LastRetryAfterSeconds);
            }
            else
            {
                if (lmsSendOtpBtn != null) lmsSendOtpBtn.interactable = true;
                UpdateSendOtpButtonLabel();
            }

            // Re-enable login if an OTP was already sent for this exact email earlier
            bool hasActiveOtp = !string.IsNullOrEmpty(_lmsOtpSentEmail) &&
                                string.Equals(_lmsOtpSentEmail, email, System.StringComparison.OrdinalIgnoreCase);
            SetLmsOtpState(hasActiveOtp);
        }
    }

    private async void OnLmsLoginClicked()
    {
        if (_isLoggingInLms || _isSendingLmsOtp) return;

        string email = lmsLoginIdentifier.text.Trim();
        string otp = lmsLoginOtpInput.text.Trim();

        bool isValid = true;
        if (string.IsNullOrEmpty(email) || !email.Contains("@"))
        {
            ShowFieldError(lmsLoginIdentifier, "Valid LMS Email required!");
            isValid = false;
        }
        if (!IsSixDigitOtp(otp))
        {
            ShowFieldError(lmsLoginOtpInput, "Enter 6-digit OTP!");
            isValid = false;
        }

        if (!isValid)
        {
            ShowStatusMessage("Please enter your LMS email and the 6-digit OTP.", Color.red);
            return;
        }

        _isLoggingInLms = true;
        lmsLoginBtn.interactable = false;
        if (lmsSendOtpBtn != null) lmsSendOtpBtn.interactable = false;
        ShowStatusMessage("Verifying LMS OTP...", Color.yellow);

        bool success = await AuthManager.Instance.LoginViaLMS(email, otp);
        if (this == null) return;

        _isLoggingInLms = false;

        if (success)
        {
            ShowStatusMessage("LMS Login Successful!", Color.green);
            // Only remember LMS email (never cache a one-time OTP)
            HandleRememberMe(lmsLoginRememberMe.isOn, email, "", "LMS");
            await SaveManager.Instance.SyncWithServer();
            ProceedToMainMenu();
        }
        else
        {
            string error = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "LMS Login Failed. Check your OTP and try again.";

            ShowStatusMessage(error, Color.red);
            ShowFieldError(lmsLoginOtpInput, "Invalid OTP!");

            lmsLoginBtn.interactable = true;

            if (AuthManager.Instance.LastRetryAfterSeconds > 0)
            {
                StartLmsResendCooldown(AuthManager.Instance.LastRetryAfterSeconds);
            }
            else if (_lmsResendCooldownRemaining <= 0f)
            {
                if (lmsSendOtpBtn != null) lmsSendOtpBtn.interactable = true;
                UpdateSendOtpButtonLabel();
            }
        }
    }

    private void SetLmsOtpState(bool otpReady)
    {
        if (lmsLoginOtpInput != null) lmsLoginOtpInput.interactable = otpReady;
        if (lmsLoginBtn != null) lmsLoginBtn.interactable = otpReady;
    }

    private void StartLmsResendCooldown(int seconds)
    {
        _lmsResendCooldownRemaining = Mathf.Max(1, seconds);
        _lastDisplayedCooldownSec = -1;
        if (lmsSendOtpBtn != null) lmsSendOtpBtn.interactable = false;
        UpdateLmsResendTimer();
    }

    private void UpdateLmsResendTimer()
    {
        if (_lmsResendCooldownRemaining <= 0f) return;

        _lmsResendCooldownRemaining -= Time.unscaledDeltaTime;

        if (_lmsResendCooldownRemaining <= 0f)
        {
            _lmsResendCooldownRemaining = 0f;
            _lastDisplayedCooldownSec = -1;

            if (lmsSendOtpBtn != null)
                lmsSendOtpBtn.interactable = !_isSendingLmsOtp && !_isLoggingInLms;

            UpdateSendOtpButtonLabel();
            return;
        }

        int secondsLeft = Mathf.CeilToInt(_lmsResendCooldownRemaining);
        if (secondsLeft != _lastDisplayedCooldownSec)
        {
            _lastDisplayedCooldownSec = secondsLeft;
            if (lmsSendOtpBtnText != null)
                lmsSendOtpBtnText.text = $"Resend OTP ({secondsLeft}s)";
        }
    }

    private void UpdateSendOtpButtonLabel()
    {
        if (lmsSendOtpBtnText == null || _lmsResendCooldownRemaining > 0f || _isSendingLmsOtp)
            return;

        lmsSendOtpBtnText.text = string.IsNullOrEmpty(_lmsOtpSentEmail) ? "Send OTP" : "Resend OTP";
    }

    private bool IsSixDigitOtp(string otp)
    {
        if (string.IsNullOrEmpty(otp) || otp.Length != 6) return false;
        for (int i = 0; i < otp.Length; i++)
        {
            if (!char.IsDigit(otp[i])) return false;
        }
        return true;
    }

    #endregion

    #region Registration Logic

    private async void OnGenerateOtpsClicked()
    {
        bool hasError = false;

        if (string.IsNullOrEmpty(regFullName.text))
        {
            ShowFieldError(regFullName, "Full Name is required!");
            hasError = true;
        }

        if (string.IsNullOrEmpty(regEmail.text) || !regEmail.text.Contains("@"))
        {
            ShowFieldError(regEmail, "Invalid or missing Email!");
            hasError = true;
        }

        if (string.IsNullOrEmpty(regMobile.text) || regMobile.text.Trim().Length < 10)
        {
            ShowFieldError(regMobile, "Requires 10-digit mobile!");
            hasError = true;
        }

        if (string.IsNullOrEmpty(regPassword.text))
        {
            ShowFieldError(regPassword, "Password is required!");
            hasError = true;
        }
        else if (regPassword.text.Length < 10)
        {
            ShowFieldError(regPassword, "Too short! Must be 10 characters.");
            hasError = true;
        }

        if (string.IsNullOrEmpty(regConfirmPassword.text))
        {
            ShowFieldError(regConfirmPassword, "Please confirm password!");
            hasError = true;
        }
        else if (regPassword.text != regConfirmPassword.text)
        {
            ShowFieldError(regConfirmPassword, "Passwords do not match!");
            hasError = true;
        }

        if (hasError)
        {
            ShowStatusMessage("Please correct highlighted validation errors.", Color.red);
            return;
        }

        generateEmailOtpBtn.interactable = false;
        generateMobileOtpBtn.interactable = false;
        ShowStatusMessage("Requesting OTPs from server...", Color.yellow);

        string formattedMobile = FormatIdentifier(regMobile.text);
        string formattedEmail = regEmail.text.Trim();

        string regId = await AuthManager.Instance.Register(
            regFullName.text,
            formattedEmail,
            formattedMobile,
            regPassword.text
        );
        if (this == null) return;

        if (!string.IsNullOrEmpty(regId))
        {
            _currentRegistrationId = regId;
            ShowStatusMessage("OTPs Sent! Please check your email and phone.", Color.green);
            SetOtpFieldsInteractable(true);
        }
        else
        {
            generateEmailOtpBtn.interactable = true;
            generateMobileOtpBtn.interactable = true;

            string serverError = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "Server failed to generate OTPs. Please try again.";

            ShowStatusMessage(serverError, Color.red);
        }
    }

    private async void OnRegisterClicked()
    {
        bool hasError = false;
        if (string.IsNullOrEmpty(emailOtpInput.text))
        {
            ShowFieldError(emailOtpInput, "Otp required!");
            hasError = true;
        }
        if (string.IsNullOrEmpty(mobileOtpInput.text))
        {
            ShowFieldError(mobileOtpInput, "Otp required!");
            hasError = true;
        }

        if (hasError || string.IsNullOrEmpty(_currentRegistrationId))
        {
            ShowStatusMessage("OTP codes cannot be blank.", Color.red);
            return;
        }

        registerBtn.interactable = false;
        ShowStatusMessage("Verifying codes...", Color.yellow);

        bool success = await AuthManager.Instance.VerifyRegistration(
            _currentRegistrationId,
            emailOtpInput.text,
            mobileOtpInput.text
        );
        if (this == null) return;

        if (success)
        {
            ShowStatusMessage("Registration Complete! Entering game...", Color.green);
            ProceedToMainMenu();
        }
        else
        {
            registerBtn.interactable = true;

            string serverError = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "Incorrect OTPs. Check your messages and try again.";

            ShowStatusMessage(serverError, Color.red);

            ShowFieldError(emailOtpInput, "Try again");
            ShowFieldError(mobileOtpInput, "Try again");
        }
    }

    private void SetOtpFieldsInteractable(bool state)
    {
        emailOtpInput.interactable = state;
        mobileOtpInput.interactable = state;
        registerBtn.interactable = state;
    }

    #endregion

    #region Helper Methods (Feedback, Password Visibility, Highlight & Remember Me)

    private void ShowStatusMessage(string message, Color color)
    {
        bool messageDisplayed = false;

        if (statusMessageTexts != null && statusMessageTexts.Length > 0)
        {
            foreach (var statusText in statusMessageTexts)
            {
                if (statusText != null)
                {
                    statusText.text = message;
                    statusText.color = color;
                    messageDisplayed = true;
                }
            }
        }

        if (!messageDisplayed && !string.IsNullOrEmpty(message))
        {
            Debug.LogWarning($"[AuthUIManager] Status Message: {message}");
        }
    }

    private void TogglePasswordVisibility(TMP_InputField inputField)
    {
        if (inputField == null) return;

        if (inputField.contentType == TMP_InputField.ContentType.Password)
        {
            inputField.contentType = TMP_InputField.ContentType.Standard;
        }
        else
        {
            inputField.contentType = TMP_InputField.ContentType.Password;
        }

        inputField.ForceLabelUpdate();
    }

    private void HandleRememberMe(bool isRemembered, string identifier, string password, string prefix)
    {
        if (isRemembered)
        {
            PlayerPrefs.SetString($"{prefix}_Auth_ID", identifier);
            if (!string.IsNullOrEmpty(password))
                PlayerPrefs.SetString($"{prefix}_Auth_Pass", password);
            else
                PlayerPrefs.DeleteKey($"{prefix}_Auth_Pass");

            PlayerPrefs.SetInt($"{prefix}_Auth_Remember", 1);
        }
        else
        {
            PlayerPrefs.DeleteKey($"{prefix}_Auth_ID");
            PlayerPrefs.DeleteKey($"{prefix}_Auth_Pass");
            PlayerPrefs.SetInt($"{prefix}_Auth_Remember", 0);
        }
        PlayerPrefs.Save();
    }

    private void LoadSavedCredentials()
    {
        if (PlayerPrefs.GetInt("Game_Auth_Remember", 0) == 1)
        {
            gameLoginRememberMe.isOn = true;
            gameLoginIdentifier.text = PlayerPrefs.GetString("Game_Auth_ID", "");
            gameLoginPassword.text = PlayerPrefs.GetString("Game_Auth_Pass", "");
        }

        if (PlayerPrefs.GetInt("LMS_Auth_Remember", 0) == 1)
        {
            lmsLoginRememberMe.isOn = true;
            lmsLoginIdentifier.text = PlayerPrefs.GetString("LMS_Auth_ID", "");
            // LMS uses one-time OTPs, so we only prefill the email and clear any old cached password
            PlayerPrefs.DeleteKey("LMS_Auth_Pass");
        }
    }

    private void ProceedToMainMenu()
    {
        GameContext.Instance.SceneLoader.LoadScene(sceneName);
    }

    private void ShowFieldError(TMP_InputField field, string errorText)
    {
        field.text = "";
        if (field.placeholder as TextMeshProUGUI != null)
        {
            TextMeshProUGUI placeholder = (TextMeshProUGUI)field.placeholder;
            placeholder.text = errorText;
            placeholder.color = Color.red;
        }
    }

    private void ResetPlaceholder(TMP_InputField field, string originalText)
    {
        if (field.placeholder as TextMeshProUGUI != null)
        {
            TextMeshProUGUI placeholder = (TextMeshProUGUI)field.placeholder;
            placeholder.text = originalText;
            placeholder.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        }
    }

    private string FormatIdentifier(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return input;

        input = input.Trim();

        if (input.Contains("@")) return input;
        if (input.StartsWith("+")) return input;
        if (input.StartsWith("91") && input.Length >= 12) return "+" + input;

        return "+91" + input;
    }

    #endregion
}