using SSB;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

public class AuthUIManager : MonoBehaviour
{
    [Header("Scene Load")]
    [SerializeField] private string sceneName;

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

        // Lock OTP fields and Register button until OTPs are generated
        SetOtpFieldsInteractable(false);
    }

    private void InitializeListeners()
    {
        // --- LOGIN ACTIONS ---
        gameLoginBtn.onClick.AddListener(OnGameLoginClicked);
        lmsLoginBtn.onClick.AddListener(OnLmsLoginClicked);

        // --- REGISTRATION ACTIONS ---
        // Both generate buttons call the same API endpoint to send both OTPs
        generateEmailOtpBtn.onClick.AddListener(OnGenerateOtpsClicked);
        generateMobileOtpBtn.onClick.AddListener(OnGenerateOtpsClicked);
        registerBtn.onClick.AddListener(OnRegisterClicked);

        // --- PASSWORD VISIBILITY ---
        gameLoginEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(gameLoginPassword));
        lmsLoginEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(lmsLoginPassword));
        regPassEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(regPassword));
        regConfirmEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(regConfirmPassword));

        // --- RESET PLACEHOLDERS ON TYPING ---
        // When the user starts typing again, reset the placeholder to normal
        gameLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginIdentifier, "Email or Mobile"));
        gameLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(gameLoginPassword, "Password"));

        lmsLoginIdentifier.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginIdentifier, "LMS Identifier"));
        lmsLoginPassword.onValueChanged.AddListener((val) => ResetPlaceholder(lmsLoginPassword, "Password"));
    }

    #region Login Logic

    private async void OnGameLoginClicked()
    {
        gameLoginBtn.interactable = false;

        bool success = await AuthManager.Instance.LoginViaGame(gameLoginIdentifier.text, gameLoginPassword.text);

        if (success)
        {
            HandleRememberMe(gameLoginRememberMe.isOn, gameLoginIdentifier.text, gameLoginPassword.text, "Game");
            ProceedToMainMenu();
        }
        else
        {
            gameLoginBtn.interactable = true;

            // Trigger the red error state on both fields
            ShowLoginError(gameLoginIdentifier);
            ShowLoginError(gameLoginPassword);
        }
    }

    private async void OnLmsLoginClicked()
    {
        lmsLoginBtn.interactable = false;

        bool success = await AuthManager.Instance.LoginViaLMS(lmsLoginIdentifier.text, lmsLoginPassword.text);

        if (success)
        {
            HandleRememberMe(lmsLoginRememberMe.isOn, lmsLoginIdentifier.text, lmsLoginPassword.text, "LMS");
            ProceedToMainMenu();
        }
        else
        {
            lmsLoginBtn.interactable = true;

            // Trigger the red error state on both fields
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
            Debug.LogError("Please fill in Name, Email, and Mobile before generating OTPs.");
            return;
        }

        if (regPassword.text != regConfirmPassword.text)
        {
            Debug.LogError("Passwords do not match.");
            return;
        }

        generateEmailOtpBtn.interactable = false;
        generateMobileOtpBtn.interactable = false;

        // Calls AuthManager. The server checks for duplicates and fires both SMS and Email codes.
        string regId = await AuthManager.Instance.Register(
            regFullName.text,
            regEmail.text,
            regMobile.text,
            regPassword.text
        );

        if (!string.IsNullOrEmpty(regId))
        {
            _currentRegistrationId = regId;
            Debug.Log("OTPs Sent Successfully! Please check email and phone.");
            SetOtpFieldsInteractable(true);
        }
        else
        {
            generateEmailOtpBtn.interactable = true;
            generateMobileOtpBtn.interactable = true;
        }
    }

    private async void OnRegisterClicked()
    {
        if (string.IsNullOrEmpty(_currentRegistrationId)) return;

        registerBtn.interactable = false;

        bool success = await AuthManager.Instance.VerifyRegistration(
            _currentRegistrationId,
            emailOtpInput.text,
            mobileOtpInput.text
        );

        if (success)
        {
            Debug.Log("Registration Complete! Logging in...");
            ProceedToMainMenu();
        }
        else
        {
            registerBtn.interactable = true;
            Debug.LogError("Failed to verify OTPs. Please try again.");
        }
    }

    private void SetOtpFieldsInteractable(bool state)
    {
        emailOtpInput.interactable = state;
        mobileOtpInput.interactable = state;
        registerBtn.interactable = state;
    }

    #endregion

    #region Helper Methods (Password Visiblity & Remember Me)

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

        // Forces TMPro to re-render the text with or without the asterisks
        inputField.ForceLabelUpdate();
    }

    private void HandleRememberMe(bool isRemembered, string identifier, string password, string prefix)
    {
        // Tokens expire in 24 hours with no refresh endpoint, so we store credentials locally to auto-fill.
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
        // Load Game Login
        if (PlayerPrefs.GetInt("Game_Auth_Remember", 0) == 1)
        {
            gameLoginRememberMe.isOn = true;
            gameLoginIdentifier.text = PlayerPrefs.GetString("Game_Auth_ID", "");
            gameLoginPassword.text = PlayerPrefs.GetString("Game_Auth_Pass", "");
        }

        // Load LMS Login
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

    #endregion

    #region Extra Methods

    private void ShowLoginError(TMP_InputField field)
    {
        // 1. Clear whatever the user typed
        field.text = "";

        // 2. Grab the placeholder and change it to red text
        if (field.placeholder as TextMeshProUGUI != null)
        {
            TextMeshProUGUI placeholder = (TextMeshProUGUI)field.placeholder;
            placeholder.text = "Wrong Credentials, Try Again!";
            placeholder.color = Color.red;
        }
    }

    private void ResetPlaceholder(TMP_InputField field, string originalText)
    {
        if (field.placeholder as TextMeshProUGUI != null)
        {
            TextMeshProUGUI placeholder = (TextMeshProUGUI)field.placeholder;
            placeholder.text = originalText;

            // Revert to standard TMPro placeholder color (Dark gray, 50% opacity)
            placeholder.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        }
    }

    #endregion
}