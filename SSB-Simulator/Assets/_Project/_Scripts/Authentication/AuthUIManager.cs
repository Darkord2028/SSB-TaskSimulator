using SSB;
using TMPro;
using UnityEngine;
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

    [Header("LMS Login UI")]
    [SerializeField] private TMP_InputField lmsLoginIdentifier;
    [SerializeField] private TMP_InputField lmsLoginPassword;
    [SerializeField] private Button lmsLoginEyeBtn;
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

    // Internal state
    private string _currentRegistrationId = "";

    private void Start()
    {
        InitializeListeners();
        LoadSavedCredentials();

        SetOtpFieldsInteractable(false);
        ShowStatusMessage("", Color.white); // Clear messages on start
    }

    private void InitializeListeners()
    {
        // --- LOGIN ACTIONS ---
        gameLoginBtn.onClick.AddListener(OnGameLoginClicked);
        lmsLoginBtn.onClick.AddListener(OnLmsLoginClicked);

        // --- REGISTRATION ACTIONS ---
        generateEmailOtpBtn.onClick.AddListener(OnGenerateOtpsClicked);
        generateMobileOtpBtn.onClick.AddListener(OnGenerateOtpsClicked);
        registerBtn.onClick.AddListener(OnRegisterClicked);

        // --- PASSWORD VISIBILITY ---
        gameLoginEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(gameLoginPassword));
        lmsLoginEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(lmsLoginPassword));
        regPassEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(regPassword));
        regConfirmEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(regConfirmPassword));

        // --- RESET PLACEHOLDERS ON TYPING (LOGIN) ---
        gameLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginIdentifier, "Email or Mobile"));
        gameLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginPassword, "Password"));

        lmsLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginIdentifier, "LMS Identifier"));
        lmsLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginPassword, "Password"));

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
        // Simple Login Form Validation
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

            // Pull the exact error from AuthManager
            string error = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "Game Login Failed. Check credentials.";

            ShowStatusMessage(error, Color.red);

            ShowFieldError(gameLoginIdentifier, "Wrong ID!");
            ShowFieldError(gameLoginPassword, "Wrong Password!");
        }
    }

    private async void OnLmsLoginClicked()
    {
        // Simple LMS Login Form Validation
        bool isValid = true;
        if (string.IsNullOrEmpty(lmsLoginIdentifier.text))
        {
            ShowFieldError(lmsLoginIdentifier, "Required!");
            isValid = false;
        }
        if (string.IsNullOrEmpty(lmsLoginPassword.text))
        {
            ShowFieldError(lmsLoginPassword, "Required!");
            isValid = false;
        }

        if (!isValid)
        {
            ShowStatusMessage("Please fill in all login fields.", Color.red);
            return;
        }

        lmsLoginBtn.interactable = false;
        ShowStatusMessage("Attempting LMS Login...", Color.yellow);

        string formattedIdentifier = FormatIdentifier(lmsLoginIdentifier.text);

        bool success = await AuthManager.Instance.LoginViaLMS(formattedIdentifier, lmsLoginPassword.text);

        if (success)
        {
            ShowStatusMessage("LMS Login Successful!", Color.green);
            HandleRememberMe(lmsLoginRememberMe.isOn, lmsLoginIdentifier.text, lmsLoginPassword.text, "LMS");
            await SaveManager.Instance.SyncWithServer();
            ProceedToMainMenu();
        }
        else
        {
            lmsLoginBtn.interactable = true;

            // Pull the exact error from AuthManager
            string error = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "LMS Login Failed. Check credentials.";

            ShowStatusMessage(error, Color.red);

            ShowFieldError(lmsLoginIdentifier, "Wrong ID!");
            ShowFieldError(lmsLoginPassword, "Wrong Password!");
        }
    }

    #endregion

    #region Registration Logic

    private async void OnGenerateOtpsClicked()
    {
        // PRECISE CLIENT-SIDE FORM VALIDATION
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

        // Interrupt workflow and notify player of granular issues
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

        // Send registration data to verification API
        string regId = await AuthManager.Instance.Register(
            regFullName.text,
            formattedEmail,
            formattedMobile,
            regPassword.text
        );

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

            // Server error fallback - Pulls the exact error (e.g. "Account already exists")
            string serverError = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                ? AuthManager.Instance.LastErrorMessage
                : "Server failed to generate OTPs. Try again in 60s.";

            ShowStatusMessage(serverError, Color.red);
        }
    }

    private async void OnRegisterClicked()
    {
        // Simple OTP Fields validation 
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

        if (success)
        {
            ShowStatusMessage("Registration Complete! Entering game...", Color.green);
            ProceedToMainMenu();
        }
        else
        {
            registerBtn.interactable = true;

            // Server error fallback - Pulls the exact error (e.g. "Invalid OTP")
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

        // Fallback to console if no UI texts are assigned or found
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
            PlayerPrefs.SetString($"{prefix}_Auth_Pass", password);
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
            lmsLoginPassword.text = PlayerPrefs.GetString("LMS_Auth_Pass", "");
        }
    }

    private void ProceedToMainMenu()
    {
        GameContext.Instance.SceneLoader.LoadScene(sceneName);
    }

    /// <summary>
    /// Highlights the TMP_InputField with red text and descriptive error in placeholder.
    /// </summary>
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

        // 1. If it's an email, return it exactly as is
        if (input.Contains("@")) return input;

        // 2. If it already starts with a '+', the user typed their own country code
        if (input.StartsWith("+")) return input;

        // 3. If they typed '91' but forgot the '+', just prepend the '+'
        if (input.StartsWith("91") && input.Length >= 12)
        {
            return "+" + input;
        }

        // 4. Otherwise, assume it is a standard 10-digit local number and add +91
        return "+91" + input;
    }

    #endregion
}