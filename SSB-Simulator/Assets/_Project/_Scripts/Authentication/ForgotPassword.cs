using System;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Game-account forgot password flow:
/// 1) Request reset OTP
/// 2) Resend OTP (optional)
/// 3) Submit OTP + new password
///
/// Enter an email address or mobile number in the same input field.
/// The channel is detected automatically: values containing @ are treated as email; others as mobile.
/// This flow is for Game API accounts, not LMS-only accounts.
/// </summary>
public class ForgotPassword : MonoBehaviour
{
    private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";
    private const int REQUEST_TIMEOUT_SECONDS = 30;

    [Header("Forgot Password - Request OTP") ]
    [SerializeField] private GameObject requestOtpPanel;
    [SerializeField] private TMP_InputField identifierInput;
    [SerializeField] private Button sendOtpButton;

    [Header("OTP Panel")]
    [SerializeField] private GameObject otpPanel;
    [SerializeField] private TMP_InputField otpInput;
    [SerializeField] private Button resendOtpButton;
    [SerializeField] private Button continueButton;

    [Header("Reset Password Panel")]
    [SerializeField] private GameObject resetPasswordPanel;
    [SerializeField] private TMP_InputField newPasswordInput;
    [SerializeField] private TMP_InputField confirmPasswordInput;
    [SerializeField] private Button resetPasswordButton;

    [Header("Optional UI")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button backToLoginButton;
    [SerializeField] private GameObject forgotPasswordRoot;
    [SerializeField] private GameObject loginRoot;

    private string _resetId = string.Empty;
    private bool _requestInProgress;
    private bool _otpRequested;

    [Serializable]
    private class ForgotRequest
    {
        public string channel;
        public string identifier;
    }

    [Serializable]
    private class ForgotResponse
    {
        public string reset_id;
        public string message;
    }

    [Serializable]
    private class ResendResponse
    {
        public string message;
    }

    [Serializable]
    private class ResetPasswordRequest
    {
        public string otp;
        public string password;
        public string password_confirmation;
    }

    [Serializable]
    private class ApiError
    {
        public string code;
        public string message;
        public string error;
    }

    private void Start()
    {
        if (sendOtpButton != null)
            sendOtpButton.onClick.AddListener(OnSendOtpClicked);
        if (resendOtpButton != null)
            resendOtpButton.onClick.AddListener(OnResendOtpClicked);
        if (continueButton != null)
            continueButton.onClick.AddListener(OnContinueClicked);
        if (resetPasswordButton != null)
            resetPasswordButton.onClick.AddListener(OnResetPasswordClicked);
        if (backToLoginButton != null)
            backToLoginButton.onClick.AddListener(OnBackToLoginClicked);

        // Configure the child panels so only the first step is visible.
        // Do not force the Forgot Password root active here; it may be hidden
        // while the normal Login panel is showing.
        SetStepPanels(1);
        SetStatus(string.Empty);
    }

    private void OnDestroy()
    {
        if (sendOtpButton != null)
            sendOtpButton.onClick.RemoveListener(OnSendOtpClicked);
        if (resendOtpButton != null)
            resendOtpButton.onClick.RemoveListener(OnResendOtpClicked);
        if (continueButton != null)
            continueButton.onClick.RemoveListener(OnContinueClicked);
        if (resetPasswordButton != null)
            resetPasswordButton.onClick.RemoveListener(OnResetPasswordClicked);
        if (backToLoginButton != null)
            backToLoginButton.onClick.RemoveListener(OnBackToLoginClicked);
    }

    private async void OnSendOtpClicked()
    {
        if (_requestInProgress)
            return;

        if (identifierInput == null)
        {
            SetStatus("Forgot Password UI references are missing. Check the Inspector.");
            return;
        }

        string rawIdentifier = identifierInput.text == null ? string.Empty : identifierInput.text.Trim();
        string channel = rawIdentifier.Contains("@") ? "email" : "mobile";
        string identifier = NormalizeIdentifier(rawIdentifier, channel);

        if (string.IsNullOrWhiteSpace(identifier))
        {
            SetStatus(channel == "email"
                ? "Please enter your email address."
                : "Please enter your mobile number.");
            return;
        }

        if (channel == "email" && !identifier.Contains("@"))
        {
            SetStatus("Please enter a valid email address.");
            return;
        }

        if (channel == "mobile" && !IsLikelyPhoneNumber(identifier))
        {
            SetStatus("Please enter a valid mobile number, including country code if needed.");
            return;
        }

        _requestInProgress = true;
        SetButtonsInteractable(false);
        SetStatus("Requesting reset code...");

        try
        {
            var payload = new ForgotRequest { channel = channel, identifier = identifier };
            string json = JsonUtility.ToJson(payload);

            using (UnityWebRequest request = CreatePost($"{BASE_URL}/auth/password/forgot", json))
            {
                await SendRequest(request);

                // API intentionally returns 202 even if the account/channel is not eligible.
                if (request.responseCode == 202)
                {
                    ForgotResponse response = TryParse<ForgotResponse>(request.downloadHandler.text);
                    _resetId = response != null ? response.reset_id : null;

                    if (string.IsNullOrWhiteSpace(_resetId))
                    {
                        SetStatus("The server accepted the request but did not return a reset session. Please try again.");
                        return;
                    }

                    _otpRequested = true;
                    // Step 1 -> Step 2: show OTP panel only.
                    ShowForgotPasswordStep(2);

                    SetStatus("If this account has a verified " + channel +
                              " and is eligible for game password reset, a code will be sent. Check your inbox/messages.");
                }
                else
                {
                    SetStatus(GetApiError(request));
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetStatus("Could not request a reset code. Check your internet connection and try again.");
        }
        finally
        {
            _requestInProgress = false;
            SetButtonsInteractable(true);
        }
    }

    private async void OnResendOtpClicked()
    {
        if (_requestInProgress)
            return;

        if (string.IsNullOrWhiteSpace(_resetId))
        {
            SetStatus("Please request a reset code first.");
            return;
        }

        _requestInProgress = true;
        SetButtonsInteractable(false);
        SetStatus("Resending reset code...");

        try
        {
            using (UnityWebRequest request = CreatePost(
                $"{BASE_URL}/auth/password/{UnityWebRequest.EscapeURL(_resetId)}/resend", "{}"))
            {
                await SendRequest(request);

                if (request.responseCode >= 200 && request.responseCode < 300)
                    SetStatus("If the reset session is eligible, a new code has been sent.");
                else
                    SetStatus(GetApiError(request));
            }
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetStatus("Could not resend the code. Please try again.");
        }
        finally
        {
            _requestInProgress = false;
            SetButtonsInteractable(true);
        }
    }

    private void OnContinueClicked()
    {
        if (!_otpRequested || string.IsNullOrWhiteSpace(_resetId))
        {
            SetStatus("Please request a reset code first.");
            return;
        }

        if (otpInput == null || string.IsNullOrWhiteSpace(otpInput.text))
        {
            SetStatus("Please enter the OTP you received.");
            return;
        }

        // Step 2 -> Step 3: show reset-password panel only.
        // OTP is validated by the server on the final reset request.
        ShowForgotPasswordStep(3);
        SetStatus("Enter your new password and confirm it, then select Reset Password.");
    }

    private async void OnResetPasswordClicked()
    {
        if (_requestInProgress)
            return;

        if (string.IsNullOrWhiteSpace(_resetId))
        {
            SetStatus("Reset session expired or missing. Please request a new code.");
            return;
        }

        if (otpInput == null || newPasswordInput == null || confirmPasswordInput == null)
        {
            SetStatus("Reset Password UI references are missing. Check the Inspector.");
            return;
        }

        string otp = (otpInput.text ?? string.Empty).Trim();
        string newPassword = newPasswordInput.text ?? string.Empty;
        string confirmPassword = confirmPasswordInput.text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(otp))
        {
            SetStatus("Please enter the OTP.");
            return;
        }

        if (newPassword.Length < 10)
        {
            SetStatus("Password must be at least 10 characters long.");
            return;
        }

        bool hasLetter = false;
        bool hasDigit = false;
        foreach (char c in newPassword)
        {
            if (char.IsLetter(c)) hasLetter = true;
            if (char.IsDigit(c)) hasDigit = true;
        }

        if (!hasLetter || !hasDigit)
        {
            SetStatus("Password must contain at least one letter and one number.");
            return;
        }

        if (newPassword != confirmPassword)
        {
            SetStatus("New password and confirmation do not match.");
            return;
        }

        _requestInProgress = true;
        SetButtonsInteractable(false);
        SetStatus("Resetting password...");

        try
        {
            var payload = new ResetPasswordRequest
            {
                otp = otp,
                password = newPassword,
                password_confirmation = confirmPassword
            };

            using (UnityWebRequest request = CreatePost(
                $"{BASE_URL}/auth/password/{UnityWebRequest.EscapeURL(_resetId)}/reset",
                JsonUtility.ToJson(payload)))
            {
                await SendRequest(request);

                if (request.responseCode >= 200 && request.responseCode < 300)
                {
                    // Password reset invalidates all server tokens; clear local game token too.
                    if (AuthManager.Instance != null)
                    {
                        // Clear in-memory token; the server has already revoked it.
                        // Logout is intentionally not called here because it could issue another request.
                        AuthManager.Instance.ClearLocalSessionAfterPasswordReset();
                    }
                    else
                    {
                        PlayerPrefs.DeleteKey("auth_token");
                        PlayerPrefs.Save();
                    }

                    SetStatus("Password reset successful. Please log in with your new password.");
                    _resetId = string.Empty;
                    _otpRequested = false;

                    if (otpInput != null) otpInput.text = string.Empty;
                    if (newPasswordInput != null) newPasswordInput.text = string.Empty;
                    if (confirmPasswordInput != null) confirmPasswordInput.text = string.Empty;
                    SetStepPanels(0);
                    if (forgotPasswordRoot != null) forgotPasswordRoot.SetActive(false);
                    if (loginRoot != null) loginRoot.SetActive(true);
                }
                else
                {
                    SetStatus(GetApiError(request));
                    if (request.responseCode == 410)
                    {
                        _resetId = string.Empty;
                        _otpRequested = false;
                        ShowForgotPasswordStep(1);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            SetStatus("Could not reset password. Please check your connection and try again.");
        }
        finally
        {
            _requestInProgress = false;
            SetButtonsInteractable(true);
        }
    }

    private void OnBackToLoginClicked()
    {
        ResetPanelsToFirstStep();
        if (forgotPasswordRoot != null)
            forgotPasswordRoot.SetActive(false);
        if (loginRoot != null)
            loginRoot.SetActive(true);
    }

    private void ResetPanelsToFirstStep()
    {
        _resetId = string.Empty;
        _otpRequested = false;
        SetStepPanels(1);
        if (otpInput != null) otpInput.text = string.Empty;
        if (newPasswordInput != null) newPasswordInput.text = string.Empty;
        if (confirmPasswordInput != null) confirmPasswordInput.text = string.Empty;
    }

    /// <summary>
    /// Opens the Forgot Password flow and displays exactly one step:
    /// 1 = enter email/mobile, 2 = enter OTP, 3 = set new password, 0 = hide all steps.
    /// Assign requestOtpPanel, otpPanel and resetPasswordPanel to separate child panels
    /// inside forgotPasswordRoot (not to the root itself).
    /// </summary>
    public void ShowForgotPasswordStep(int step)
    {
        if (forgotPasswordRoot != null)
            forgotPasswordRoot.SetActive(true);

        SetStepPanels(step);

        // Keep the login panel hidden while the Forgot Password flow is open.
        if (loginRoot != null)
            loginRoot.SetActive(false);
    }

    private void SetStepPanels(int step)
    {
        if (requestOtpPanel != null) requestOtpPanel.SetActive(step == 1);
        if (otpPanel != null) otpPanel.SetActive(step == 2);
        if (resetPasswordPanel != null) resetPasswordPanel.SetActive(step == 3);
    }

    private UnityWebRequest CreatePost(string url, string json)
    {
        var request = new UnityWebRequest(url, "POST");
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json ?? "{}"));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = REQUEST_TIMEOUT_SECONDS;
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Accept", "application/json");
        return request;
    }

    private async Task SendRequest(UnityWebRequest request)
    {
        UnityWebRequestAsyncOperation operation = request.SendWebRequest();
        while (!operation.isDone)
            await Task.Yield();
    }

    private string GetApiError(UnityWebRequest request)
    {
        ApiError error = TryParse<ApiError>(
            request != null && request.downloadHandler != null
                ? request.downloadHandler.text
                : string.Empty);

        string code = error != null
            ? (!string.IsNullOrWhiteSpace(error.code) ? error.code : error.error)
            : null;
        string message = error != null ? error.message : null;

        if (request != null && request.responseCode == 410)
            return "This reset code has expired or was already used. Request a new code.";
        if (request != null && request.responseCode == 422)
            return "Invalid OTP or reset request. Check the code and try again.";
        if (request != null && request.responseCode == 429)
            return "Too many requests. Please wait before trying again.";
        if (request != null && request.result == UnityWebRequest.Result.ConnectionError)
            return "Network error. Check your internet connection.";
        if (!string.IsNullOrWhiteSpace(message))
            return string.IsNullOrWhiteSpace(code) ? message : code + ": " + message;
        return "Request failed (HTTP " + (request != null ? request.responseCode.ToString() : "unknown") + "). Please try again.";
    }

    private T TryParse<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try { return JsonUtility.FromJson<T>(json); }
        catch (Exception ex)
        {
            Debug.LogWarning("[ForgotPassword] Could not parse response JSON: " + ex.Message);
            return null;
        }
    }

    private string NormalizeIdentifier(string input, string channel)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        string value = input.Trim();
        if (channel == "email")
            return value;

        value = value.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");

        if (value.StartsWith("+"))
            return value;

        bool digitsOnly = true;
        foreach (char c in value)
        {
            if (!char.IsDigit(c))
            {
                digitsOnly = false;
                break;
            }
        }

        if (!digitsOnly)
            return value;

        if (value.Length == 10)
            return "+91" + value;
        if (value.Length == 12 && value.StartsWith("91"))
            return "+" + value;

        return value;
    }

    private bool IsLikelyPhoneNumber(string value)
    {
        string digits = value.StartsWith("+") ? value.Substring(1) : value;
        if (digits.Length < 10 || digits.Length > 15)
            return false;

        foreach (char c in digits)
        {
            if (!char.IsDigit(c))
                return false;
        }
        return true;
    }

    private void SetButtonsInteractable(bool state)
    {
        if (sendOtpButton != null) sendOtpButton.interactable = state;
        if (resendOtpButton != null) resendOtpButton.interactable = state;
        if (continueButton != null) continueButton.interactable = state;
        if (resetPasswordButton != null) resetPasswordButton.interactable = state;
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(message))
            Debug.Log("[ForgotPassword] " + message);
    }
}
