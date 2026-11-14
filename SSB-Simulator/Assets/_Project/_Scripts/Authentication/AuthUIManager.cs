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
    [Tooltip("Assign a TextMeshProUGUI element here to show network status and errors to the player.")]
    [SerializeField] private TextMeshProUGUI statusMessageText;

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
        ShowStatusMessage("", Color.white); // Clear message on start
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

        // --- RESET PLACEHOLDERS ON TYPING ---
        gameLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginIdentifier, "Email or Mobile"));
        gameLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginPassword, "Password"));

        lmsLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginIdentifier, "LMS Identifier"));
        lmsLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginPassword, "Password"));
    }

    #region Login Logic

    private async void OnGameLoginClicked()
    {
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
            ShowStatusMessage("Game Login Failed. Check credentials.", Color.red);

            ShowLoginError(gameLoginIdentifier);
            ShowLoginError(gameLoginPassword);
        }
    }

    private async void OnLmsLoginClicked()
    {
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
            ShowStatusMessage("LMS Login Failed. Check credentials.", Color.red);

            ShowLoginError(lmsLoginIdentifier);
            ShowLoginError(lmsLoginPassword);
        }
    }

    #endregion

    #region Registration Logic

    private async void OnGenerateOtpsClicked()
    {
        // Basic local validation before hitting the server
        if (string.IsNullOrEmpty(regFullName.text) || string.IsNullOrEmpty(regEmail.text) || string.IsNullOrEmpty(regMobile.text))
        {
            ShowStatusMessage("Please fill in Name, Email, and Mobile first.", Color.red);
            return;
        }

        if (regPassword.text != regConfirmPassword.text)
        {
            ShowStatusMessage("Passwords do not match.", Color.red);
            return;
        }

        generateEmailOtpBtn.interactable = false;
        generateMobileOtpBtn.interactable = false;
        ShowStatusMessage("Requesting OTPs from server...", Color.yellow);

        string formattedMobile = FormatIdentifier(regMobile.text);
        string formattedEmail = regEmail.text.Trim();

        // Calls AuthManager. The server checks for duplicates and fires both SMS and Email codes.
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
            ShowStatusMessage("Failed to send OTPs. Wait 60s and try again.", Color.red);
        }
    }

    private async void OnRegisterClicked()
    {
        if (string.IsNullOrEmpty(_currentRegistrationId)) return;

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
            ShowStatusMessage("Incorrect OTPs. Please check and try again.", Color.red);
        }
    }

    private void SetOtpFieldsInteractable(bool state)
    {
        emailOtpInput.interactable = state;
        mobileOtpInput.interactable = state;
        registerBtn.interactable = state;
    }

    #endregion

    #region Helper Methods (Feedback, Password Visibility & Remember Me)

    private void ShowStatusMessage(string message, Color color)
    {
        if (statusMessageText != null)
        {
            statusMessageText.text = message;
            statusMessageText.color = color;
        }
        else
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

    private void ShowLoginError(TMP_InputField field)
    {
        field.text = "";
        if (field.placeholder as TextMeshProUGUI != null)
        {
            TextMeshProUGUI placeholder = (TextMeshProUGUI)field.placeholder;
            placeholder.text = "Wrong Credentials!";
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