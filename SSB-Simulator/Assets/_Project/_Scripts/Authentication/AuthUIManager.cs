using System;
using SSB;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

public class AuthUIManager : MonoBehaviour
{
    [Header("Scene Load")]
    [SerializeField] private string sceneName; // Main Menu scene
    [SerializeField] private string profileSceneName = "ProfileScene"; // First-login profile scene

    [Header("Panel Navigation")]
    [SerializeField] private GameObject gameLoginPanel;
    [SerializeField] private GameObject lmsLoginPanel;
    [SerializeField] private GameObject registrationPanel;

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

    [Header("Optional Status Message")]
    [SerializeField] private TMP_Text statusText;

    private string _currentRegistrationId = "";
    private bool _loginInProgress;
    private bool _registrationInProgress;

    private void Start()
    {
        InitializeListeners();
        LoadSavedCredentials();
        SetOtpFieldsInteractable(false);
        SetStatus(string.Empty);
    }

    private void InitializeListeners()
    {
        AddListener(gameLoginBtn, OnGameLoginClicked);
        AddListener(lmsLoginBtn, OnLmsLoginClicked);

        AddListener(generateEmailOtpBtn, OnGenerateOtpsClicked);
        AddListener(generateMobileOtpBtn, OnGenerateOtpsClicked);
        AddListener(registerBtn, OnRegisterClicked);

        AddListener(gameLoginEyeBtn, () => TogglePasswordVisibility(gameLoginPassword));
        AddListener(lmsLoginEyeBtn, () => TogglePasswordVisibility(lmsLoginPassword));
        AddListener(regPassEyeBtn, () => TogglePasswordVisibility(regPassword));
        AddListener(regConfirmEyeBtn, () => TogglePasswordVisibility(regConfirmPassword));

        AddValueListener(gameLoginIdentifier, _ => ResetPlaceholder(gameLoginIdentifier, "Email or Mobile"));
        AddValueListener(gameLoginPassword, _ => ResetPlaceholder(gameLoginPassword, "Password"));
        AddValueListener(lmsLoginIdentifier, _ => ResetPlaceholder(lmsLoginIdentifier, "LMS Identifier"));
        AddValueListener(lmsLoginPassword, _ => ResetPlaceholder(lmsLoginPassword, "Password"));
    }

    private void AddListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }

    private void AddValueListener(TMP_InputField field, UnityEngine.Events.UnityAction<string> action)
    {
        if (field != null)
            field.onValueChanged.AddListener(action);
    }

    private async void OnGameLoginClicked()
    {
        if (_loginInProgress)
            return;

        if (!ValidateLoginFields(gameLoginIdentifier, gameLoginPassword))
            return;

        if (AuthManager.Instance == null)
        {
            SetStatus("Authentication service is missing from the scene.");
            Debug.LogError("[AuthUIManager] AuthManager.Instance is null. Add AuthManager to the scene.");
            return;
        }

        _loginInProgress = true;
        if (gameLoginBtn != null) gameLoginBtn.interactable = false;
        SetStatus("Signing in...");

        try
        {
            bool success = await AuthManager.Instance.LoginViaGame(
                gameLoginIdentifier.text,
                gameLoginPassword.text);

            if (success)
            {
                HandleRememberMe(gameLoginRememberMe != null && gameLoginRememberMe.isOn,
                    gameLoginIdentifier.text, "Game");
                PlayerPrefs.SetString("Profile_CurrentIdentifier", gameLoginIdentifier.text.Trim());
                PlayerPrefs.SetString("Profile_LoginType", "Game");
                PlayerPrefs.Save();
                SetStatus("Login successful.");
                RouteAfterLogin(gameLoginIdentifier.text);
            }
            else
            {
                string message = AuthManager.Instance.LastErrorMessage ?? "Login failed. Please try again.";
                SetStatus(message);
                Debug.LogWarning("[AuthUIManager] Game login failed: " + message);
                ShowLoginError(gameLoginIdentifier, "Email or Mobile");
                // Keep the password field intact so the user can correct the identifier if needed.
            }
        }
        catch (Exception ex)
        {
            SetStatus("Login failed unexpectedly. Please try again.");
            Debug.LogException(ex);
        }
        finally
        {
            _loginInProgress = false;
            if (gameLoginBtn != null) gameLoginBtn.interactable = true;
        }
    }

    private async void OnLmsLoginClicked()
    {
        if (_loginInProgress)
            return;

        if (!ValidateLoginFields(lmsLoginIdentifier, lmsLoginPassword))
            return;

        if (AuthManager.Instance == null)
        {
            SetStatus("Authentication service is missing from the scene.");
            Debug.LogError("[AuthUIManager] AuthManager.Instance is null. Add AuthManager to the scene.");
            return;
        }

        _loginInProgress = true;
        if (lmsLoginBtn != null) lmsLoginBtn.interactable = false;
        SetStatus("Signing in to LMS...");

        try
        {
            bool success = await AuthManager.Instance.LoginViaLMS(
                lmsLoginIdentifier.text,
                lmsLoginPassword.text);

            if (success)
            {
                HandleRememberMe(lmsLoginRememberMe != null && lmsLoginRememberMe.isOn,
                    lmsLoginIdentifier.text, "LMS");
                PlayerPrefs.SetString("Profile_CurrentIdentifier", lmsLoginIdentifier.text.Trim());
                PlayerPrefs.SetString("Profile_LoginType", "LMS");
                PlayerPrefs.Save();
                SetStatus("LMS login successful.");
                RouteAfterLogin(lmsLoginIdentifier.text);
            }
            else
            {
                string message = AuthManager.Instance.LastErrorMessage ?? "LMS login failed. Please try again.";
                SetStatus(message);
                Debug.LogWarning("[AuthUIManager] LMS login failed: " + message);
                ShowLoginError(lmsLoginIdentifier, "LMS Identifier");
            }
        }
        catch (Exception ex)
        {
            SetStatus("LMS login failed unexpectedly. Please try again.");
            Debug.LogException(ex);
        }
        finally
        {
            _loginInProgress = false;
            if (lmsLoginBtn != null) lmsLoginBtn.interactable = true;
        }
    }

    private bool ValidateLoginFields(TMP_InputField identifier, TMP_InputField password)
    {
        if (identifier == null || password == null)
        {
            SetStatus("Login UI is not fully assigned. Check AuthUIManager Inspector references.");
            Debug.LogError("[AuthUIManager] Login identifier/password InputField is not assigned.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(identifier.text))
        {
            SetStatus("Please enter your email or mobile number.");
            identifier.Select();
            identifier.ActivateInputField();
            return false;
        }

        if (string.IsNullOrEmpty(password.text))
        {
            SetStatus("Please enter your password.");
            password.Select();
            password.ActivateInputField();
            return false;
        }

        return true;
    }

    private async void OnGenerateOtpsClicked()
    {
        if (_registrationInProgress)
            return;

        if (AuthManager.Instance == null)
        {
            SetStatus("Authentication service is missing from the scene.");
            return;
        }

        if (regFullName == null || regEmail == null || regMobile == null ||
            regPassword == null || regConfirmPassword == null)
        {
            SetStatus("Registration UI is not fully assigned. Check Inspector references.");
            return;
        }

        if (string.IsNullOrWhiteSpace(regFullName.text) ||
            string.IsNullOrWhiteSpace(regEmail.text) ||
            string.IsNullOrWhiteSpace(regMobile.text))
        {
            SetStatus("Please fill in Name, Email, and Mobile before requesting OTPs.");
            return;
        }

        if (string.IsNullOrEmpty(regPassword.text))
        {
            SetStatus("Please enter a password.");
            return;
        }

        if (regPassword.text != regConfirmPassword.text)
        {
            SetStatus("Passwords do not match.");
            return;
        }

        _registrationInProgress = true;
        if (generateEmailOtpBtn != null) generateEmailOtpBtn.interactable = false;
        if (generateMobileOtpBtn != null) generateMobileOtpBtn.interactable = false;
        SetStatus("Requesting OTPs...");

        try
        {
            string registrationId = await AuthManager.Instance.Register(
                regFullName.text, regEmail.text, regMobile.text, regPassword.text);

            if (!string.IsNullOrWhiteSpace(registrationId))
            {
                _currentRegistrationId = registrationId;
                SetOtpFieldsInteractable(true);
                SetStatus("OTP request accepted. Check your email and mobile.");
            }
            else
            {
                SetStatus(AuthManager.Instance.LastErrorMessage ?? "Could not request OTPs. Please try again.");
                if (generateEmailOtpBtn != null) generateEmailOtpBtn.interactable = true;
                if (generateMobileOtpBtn != null) generateMobileOtpBtn.interactable = true;
            }
        }
        catch (Exception ex)
        {
            SetStatus("Could not request OTPs. Please try again.");
            Debug.LogException(ex);
            if (generateEmailOtpBtn != null) generateEmailOtpBtn.interactable = true;
            if (generateMobileOtpBtn != null) generateMobileOtpBtn.interactable = true;
        }
        finally
        {
            _registrationInProgress = false;
        }
    }

    private async void OnRegisterClicked()
    {
        if (_registrationInProgress)
            return;

        if (string.IsNullOrWhiteSpace(_currentRegistrationId))
        {
            SetStatus("Please request OTPs first.");
            return;
        }

        if (emailOtpInput == null || mobileOtpInput == null)
        {
            SetStatus("OTP input fields are not assigned in the Inspector.");
            return;
        }

        if (string.IsNullOrWhiteSpace(emailOtpInput.text) || string.IsNullOrWhiteSpace(mobileOtpInput.text))
        {
            SetStatus("Please enter both email and mobile OTPs.");
            return;
        }

        if (AuthManager.Instance == null)
        {
            SetStatus("Authentication service is missing from the scene.");
            return;
        }

        _registrationInProgress = true;
        if (registerBtn != null) registerBtn.interactable = false;
        SetStatus("Verifying OTPs...");

        try
        {
            bool success = await AuthManager.Instance.VerifyRegistration(
                _currentRegistrationId, emailOtpInput.text, mobileOtpInput.text);

            if (success)
            {
                // Registration/OTP verification is complete, but the player must log in explicitly.
                // Do not route to ProfileScene or Main Menu from this method.
                SetStatus("Registration successful! Please log in with your credentials.");
                ShowGameLoginPanelAfterRegistration();
            }
            else
            {
                SetStatus(AuthManager.Instance.LastErrorMessage ?? "OTP verification failed. Please try again.");
            }
        }
        catch (Exception ex)
        {
            SetStatus("OTP verification failed unexpectedly.");
            Debug.LogException(ex);
        }
        finally
        {
            _registrationInProgress = false;
            if (registerBtn != null) registerBtn.interactable = true;
        }
    }


   private void ShowGameLoginPanelAfterRegistration()
{
    if (registrationPanel != null)
        registrationPanel.SetActive(false);

    if (lmsLoginPanel != null)
        lmsLoginPanel.SetActive(false);

    if (gameLoginPanel != null)
        gameLoginPanel.SetActive(true);
    else
        Debug.LogWarning(
            "[AuthUIManager] Game Login Panel is not assigned in the Inspector.");

    if (gameLoginIdentifier != null && regEmail != null)
        gameLoginIdentifier.text = regEmail.text.Trim();

    if (gameLoginPassword != null)
        gameLoginPassword.text = string.Empty;
}

    private void SetOtpFieldsInteractable(bool state)
    {
        if (emailOtpInput != null) emailOtpInput.interactable = state;
        if (mobileOtpInput != null) mobileOtpInput.interactable = state;
        if (registerBtn != null) registerBtn.interactable = state;
    }

    private void TogglePasswordVisibility(TMP_InputField inputField)
    {
        if (inputField == null)
            return;

        inputField.contentType = inputField.contentType == TMP_InputField.ContentType.Password
            ? TMP_InputField.ContentType.Standard
            : TMP_InputField.ContentType.Password;

        inputField.ForceLabelUpdate();
    }

    private void HandleRememberMe(bool isRemembered, string identifier, string prefix)
    {
        string idKey = $"{prefix}_Auth_ID";
        string rememberKey = $"{prefix}_Auth_Remember";
        string passwordKey = $"{prefix}_Auth_Pass";

        if (isRemembered)
        {
            PlayerPrefs.SetString(idKey, (identifier ?? string.Empty).Trim());
            PlayerPrefs.SetInt(rememberKey, 1);
        }
        else
        {
            PlayerPrefs.DeleteKey(idKey);
            PlayerPrefs.SetInt(rememberKey, 0);
        }

        // Never store a password in PlayerPrefs. Remove any old plaintext password.
        PlayerPrefs.DeleteKey(passwordKey);
        PlayerPrefs.Save();
    }

    private void LoadSavedCredentials()
    {
        if (gameLoginRememberMe != null && gameLoginIdentifier != null &&
            PlayerPrefs.GetInt("Game_Auth_Remember", 0) == 1)
        {
            gameLoginRememberMe.isOn = true;
            gameLoginIdentifier.text = PlayerPrefs.GetString("Game_Auth_ID", "");
        }

        if (lmsLoginRememberMe != null && lmsLoginIdentifier != null &&
            PlayerPrefs.GetInt("LMS_Auth_Remember", 0) == 1)
        {
            lmsLoginRememberMe.isOn = true;
            lmsLoginIdentifier.text = PlayerPrefs.GetString("LMS_Auth_ID", "");
        }

        // Remove legacy plaintext saved passwords from earlier versions.
        PlayerPrefs.DeleteKey("Game_Auth_Pass");
        PlayerPrefs.DeleteKey("LMS_Auth_Pass");
        PlayerPrefs.Save();
    }

    private void RouteAfterLogin(string identifier)
    {
        string profileKey = GetProfileCompletedKey(identifier);
        bool profileCompleted = PlayerPrefs.GetInt(profileKey, 0) == 1;

        if (!profileCompleted)
            LoadSceneByName(profileSceneName, "Profile Scene");
        else
            ProceedToMainMenu();
    }

    public static string GetProfileCompletedKey(string identifier)
    {
        // Local-device completion flag, scoped per account identifier.
        string safe = (identifier ?? string.Empty).Trim().ToLowerInvariant();
        return "Profile_Completed_" + safe;
    }

    private void LoadSceneByName(string targetScene, string label)
    {
        if (string.IsNullOrWhiteSpace(targetScene))
        {
            SetStatus(label + " name is not set in the Inspector.");
            Debug.LogError("[AuthUIManager] " + label + " name is empty.");
            return;
        }

        if (GameContext.Instance != null && GameContext.Instance.SceneLoader != null)
            GameContext.Instance.SceneLoader.LoadScene(targetScene);
        else
            SceneManager.LoadScene(targetScene);
    }

    private void ProceedToMainMenu()
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            SetStatus("Login succeeded, but the Main Menu scene name is not set.");
            Debug.LogError("[AuthUIManager] Scene Name is empty. Set it in the Inspector.");
            return;
        }

        if (GameContext.Instance != null && GameContext.Instance.SceneLoader != null)
        {
            GameContext.Instance.SceneLoader.LoadScene(sceneName);
        }
        else
        {
            Debug.LogWarning("[AuthUIManager] GameContext/SceneLoader not found. Using Unity SceneManager.");
            SceneManager.LoadScene(sceneName);
        }
    }

    private void ShowLoginError(TMP_InputField field, string originalPlaceholder)
    {
        if (field == null)
            return;

        // Do not clear the user's input; preserve it so it can be corrected.
        if (field.placeholder is TextMeshProUGUI placeholder)
        {
            placeholder.text = originalPlaceholder;
            placeholder.color = Color.red;
        }
    }

    private void ResetPlaceholder(TMP_InputField field, string originalText)
    {
        if (field != null && field.placeholder is TextMeshProUGUI placeholder)
        {
            placeholder.text = originalText;
            placeholder.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(message))
            Debug.Log("[AuthUIManager] " + message);
    }
}
