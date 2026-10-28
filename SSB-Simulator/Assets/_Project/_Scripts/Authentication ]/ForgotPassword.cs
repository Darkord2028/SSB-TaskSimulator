using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using TMPro;

public class ForgotPassword : MonoBehaviour
{
    [Header("UI - Forgot Password")]
    [SerializeField] private TMP_InputField identifierInput;
    [SerializeField] private TMP_Dropdown channelDropdown;
    [SerializeField] private Button sendOtpButton;

    [Header("UI - OTP Verification")]
    [SerializeField] private GameObject otpPanel;
    [SerializeField] private TMP_InputField otpInput;
    [SerializeField] private Button verifyOtpButton;
    [SerializeField] private Button resendOtpButton;

    [Header("UI - New Password")]
    [SerializeField] private GameObject resetPasswordPanel;
    [SerializeField] private TMP_InputField newPasswordInput;
    [SerializeField] private TMP_InputField confirmPasswordInput;
    [SerializeField] private Button resetPasswordButton;

    [Header("UI - Status")]
    [SerializeField] private TMP_Text statusText;

    private string resetId;
    private bool isRequestRunning;

    private const string BaseUrl =
        "https://gameapi.veerashrayaacademy.com/api/v1";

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
        if (otpPanel != null)
            otpPanel.SetActive(false);

        if (resetPasswordPanel != null)
            resetPasswordPanel.SetActive(false);

        if (sendOtpButton != null)
            sendOtpButton.onClick.AddListener(RequestOtp);

        if (verifyOtpButton != null)
            verifyOtpButton.onClick.AddListener(ShowResetPasswordPanel);

        if (resendOtpButton != null)
            resendOtpButton.onClick.AddListener(ResendOtp);

        if (resetPasswordButton != null)
            resetPasswordButton.onClick.AddListener(ResetPassword);
    }

    // STEP 1: Request OTP
    public void RequestOtp()
    {
        if (isRequestRunning)
            return;

        string identifier = identifierInput.text.Trim();

        if (string.IsNullOrEmpty(identifier))
        {
            ShowStatus("Please enter your email or mobile number.");
            return;
        }

        string channel = channelDropdown.value == 0
            ? "email"
            : "mobile";

        if (channel == "email")
        {
            if (!identifier.Contains("@"))
            {
                ShowStatus("Please enter a valid email address.");
                return;
            }
        }
        else
        {
            identifier = NormalizeMobile(identifier);

            if (identifier.Length < 10)
            {
                ShowStatus("Please enter a valid mobile number.");
                return;
            }
        }

        StartCoroutine(RequestOtpCoroutine(channel, identifier));
    }

    private IEnumerator RequestOtpCoroutine(
        string channel,
        string identifier)
    {
        isRequestRunning = true;
        SetButtonsInteractable(false);
        ShowStatus("Requesting OTP...");

        ForgotRequest request = new ForgotRequest
        {
            channel = channel,
            identifier = identifier
        };

        string json = JsonUtility.ToJson(request);

        using (UnityWebRequest webRequest = new UnityWebRequest(
            BaseUrl + "/auth/password/forgot", "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);

            webRequest.uploadHandler = new UploadHandlerRaw(body);
            webRequest.downloadHandler = new DownloadHandlerBuffer();

            webRequest.SetRequestHeader(
                "Content-Type", "application/json");

            webRequest.SetRequestHeader(
                "Accept", "application/json");

            yield return webRequest.SendWebRequest();

            long statusCode = webRequest.responseCode;
            string response = webRequest.downloadHandler.text;

            Debug.Log("Forgot Password HTTP: " + statusCode);
            Debug.Log("Forgot Password Response: " + response);

            if (statusCode == 202)
            {
                ForgotResponse data =
                    JsonUtility.FromJson<ForgotResponse>(response);

                if (data != null &&
                    !string.IsNullOrEmpty(data.reset_id))
                {
                    resetId = data.reset_id;

                    if (otpPanel != null)
                        otpPanel.SetActive(true);

                    ShowStatus(
                        "If your account and verified contact are eligible, " +
                        "an OTP will be sent. Check your email or SMS.");
                }
                else
                {
                    ShowStatus("Invalid server response.");
                }
            }
            else
            {
                ShowStatus(GetApiError(response, statusCode));
            }
        }

        isRequestRunning = false;
        SetButtonsInteractable(true);
    }

    // STEP 2: Resend OTP
    public void ResendOtp()
    {
        if (isRequestRunning)
            return;

        if (string.IsNullOrEmpty(resetId))
        {
            ShowStatus("Please request an OTP first.");
            return;
        }

        StartCoroutine(ResendOtpCoroutine());
    }

    private IEnumerator ResendOtpCoroutine()
    {
        isRequestRunning = true;
        SetButtonsInteractable(false);
        ShowStatus("Resending OTP...");

        string url = BaseUrl + "/auth/password/" +
                     UnityWebRequest.EscapeURL(resetId) + "/resend";

        using (UnityWebRequest webRequest =
               new UnityWebRequest(url, "POST"))
        {
            webRequest.uploadHandler =
                new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}"));

            webRequest.downloadHandler = new DownloadHandlerBuffer();

            webRequest.SetRequestHeader(
                "Content-Type", "application/json");

            webRequest.SetRequestHeader(
                "Accept", "application/json");

            yield return webRequest.SendWebRequest();

            long statusCode = webRequest.responseCode;
            string response = webRequest.downloadHandler.text;

            Debug.Log("Resend OTP HTTP: " + statusCode);
            Debug.Log("Resend OTP Response: " + response);

            if (statusCode >= 200 && statusCode < 300)
            {
                ShowStatus("If eligible, a new OTP has been sent.");
            }
            else
            {
                ShowStatus(GetApiError(response, statusCode));
            }
        }

        isRequestRunning = false;
        SetButtonsInteractable(true);
    }

    // STEP 3: Move to reset password panel
    // This only changes the UI. The server verifies the OTP
    // when the reset request is submitted.
    public void ShowResetPasswordPanel()
    {
        if (string.IsNullOrEmpty(otpInput.text.Trim()))
        {
            ShowStatus("Please enter the OTP.");
            return;
        }

        if (otpPanel != null)
            otpPanel.SetActive(false);

        if (resetPasswordPanel != null)
            resetPasswordPanel.SetActive(true);

        ShowStatus("Enter your new password.");
    }

    // STEP 4: Reset password
    public void ResetPassword()
    {
        if (isRequestRunning)
            return;

        string otp = otpInput.text.Trim();
        string newPassword = newPasswordInput.text;
        string confirmPassword = confirmPasswordInput.text;

        if (string.IsNullOrEmpty(resetId))
        {
            ShowStatus("Please request an OTP first.");
            return;
        }

        if (string.IsNullOrEmpty(otp))
        {
            ShowStatus("Please enter the OTP.");
            return;
        }

        if (string.IsNullOrEmpty(newPassword))
        {
            ShowStatus("Please enter a new password.");
            return;
        }

        if (newPassword != confirmPassword)
        {
            ShowStatus("Passwords do not match.");
            return;
        }

        if (newPassword.Length < 10 ||
            !ContainsLetter(newPassword) ||
            !ContainsDigit(newPassword))
        {
            ShowStatus(
                "Password must be at least 10 characters " +
                "and contain letters and numbers.");
            return;
        }

        StartCoroutine(ResetPasswordCoroutine(otp, newPassword));
    }

    private IEnumerator ResetPasswordCoroutine(
        string otp,
        string newPassword)
    {
        isRequestRunning = true;
        SetButtonsInteractable(false);
        ShowStatus("Resetting password...");

        ResetPasswordRequest request = new ResetPasswordRequest
        {
            otp = otp,
            password = newPassword,
            password_confirmation = newPassword
        };

        string json = JsonUtility.ToJson(request);

        string url = BaseUrl + "/auth/password/" +
                     UnityWebRequest.EscapeURL(resetId) + "/reset";

        using (UnityWebRequest webRequest =
               new UnityWebRequest(url, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);

            webRequest.uploadHandler = new UploadHandlerRaw(body);
            webRequest.downloadHandler = new DownloadHandlerBuffer();

            webRequest.SetRequestHeader(
                "Content-Type", "application/json");

            webRequest.SetRequestHeader(
                "Accept", "application/json");

            yield return webRequest.SendWebRequest();

            long statusCode = webRequest.responseCode;
            string response = webRequest.downloadHandler.text;

            Debug.Log("Reset Password HTTP: " + statusCode);
            Debug.Log("Reset Password Response: " + response);

            if (statusCode >= 200 && statusCode < 300)
            {
                ShowStatus(
                    "Password reset successful! Please log in again.");

                // Password reset revokes every token.
                // Clear the locally saved game token.
                PlayerPrefs.DeleteKey("auth_token");
                PlayerPrefs.Save();

                resetId = string.Empty;

                if (otpPanel != null)
                    otpPanel.SetActive(false);

                if (resetPasswordPanel != null)
                    resetPasswordPanel.SetActive(false);

                if (newPasswordInput != null)
                    newPasswordInput.text = string.Empty;

                if (confirmPasswordInput != null)
                    confirmPasswordInput.text = string.Empty;

                if (otpInput != null)
                    otpInput.text = string.Empty;
            }
            else
            {
                ShowStatus(GetApiError(response, statusCode));
            }
        }

        isRequestRunning = false;
        SetButtonsInteractable(true);
    }

    private string NormalizeMobile(string mobile)
    {
        mobile = mobile.Trim().Replace(" ", "")
                             .Replace("-", "");

        if (mobile.StartsWith("+"))
            return mobile;

        if (mobile.Length == 10)
            return "+91" + mobile;

        if (mobile.Length == 12 && mobile.StartsWith("91"))
            return "+" + mobile;

        return mobile;
    }

    private bool ContainsLetter(string value)
    {
        foreach (char c in value)
        {
            if (char.IsLetter(c))
                return true;
        }

        return false;
    }

    private bool ContainsDigit(string value)
    {
        foreach (char c in value)
        {
            if (char.IsDigit(c))
                return true;
        }

        return false;
    }

    private string GetApiError(string response, long statusCode)
    {
        try
        {
            ApiError error = JsonUtility.FromJson<ApiError>(response);

            if (error != null)
            {
                if (!string.IsNullOrEmpty(error.message))
                    return error.message;

                if (!string.IsNullOrEmpty(error.error))
                    return error.error;

                if (!string.IsNullOrEmpty(error.code))
                    return error.code;
            }
        }
        catch (Exception)
        {
            // Response may not be JSON.
        }

        switch (statusCode)
        {
            case 410:
                return "OTP expired or already used. Request a new OTP.";

            case 422:
                return "Invalid OTP or reset request.";

            case 429:
                return "Too many attempts. Please try again later.";

            default:
                return "Request failed (HTTP " + statusCode + ").";
        }
    }

    private void ShowStatus(string message)
    {
        Debug.Log("[ForgotPassword] " + message);

        if (statusText != null)
            statusText.text = message;
    }

    private void SetButtonsInteractable(bool value)
    {
        if (sendOtpButton != null)
            sendOtpButton.interactable = value;

        if (verifyOtpButton != null)
            verifyOtpButton.interactable = value;

        if (resendOtpButton != null)
            resendOtpButton.interactable = value;

        if (resetPasswordButton != null)
            resetPasswordButton.interactable = value;
    }

    private void OnDestroy()
    {
        if (sendOtpButton != null)
            sendOtpButton.onClick.RemoveListener(RequestOtp);

        if (verifyOtpButton != null)
            verifyOtpButton.onClick.RemoveListener(ShowResetPasswordPanel);

        if (resendOtpButton != null)
            resendOtpButton.onClick.RemoveListener(ResendOtp);

        if (resetPasswordButton != null)
            resetPasswordButton.onClick.RemoveListener(ResetPassword);
    }
}