using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class RegistrationManager : MonoBehaviour
{
    [Header("API Configuration")]
    [SerializeField]
    private string baseUrl =
        "https://gameapi.veerashrayaacademy.com/api/v1";

    private const string RegisterEndpoint =
        "/auth/registrations";

    [Header("Registration Input Fields")]
    [SerializeField] private TMP_InputField fullNameInput;
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField mobileInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_InputField confirmPasswordInput;

    [Header("OTP Input Fields")]
    [SerializeField] private TMP_InputField emailOtpInput;
    [SerializeField] private TMP_InputField mobileOtpInput;

    [Header("Buttons")]
    [SerializeField] private Button registerButton;
    [SerializeField] private Button verifyButton;
    [SerializeField] private Button resendOtpButton;

    [Header("Feedback")]
    [SerializeField] private TMP_Text statusText;

    private bool isBusy;
    private string registrationId;

    // --------------------------------------------------
    // REQUEST MODELS
    // --------------------------------------------------

    [Serializable]
    private class RegisterRequest
    {
        public string name;
        public string email;
        public string mobile;
        public string password;
        public string password_confirmation;
    }

    [Serializable]
    private class VerifyOtpRequest
    {
        public string email_otp;
        public string mobile_otp;
    }

    // Used for reading common API response fields.
    [Serializable]
    private class ApiResponse
    {
        public bool success;
        public string message;
        public string code;
        public string registration_id;
        public string token;
        public string expires_at;
    }

    // --------------------------------------------------
    // UNITY LIFECYCLE
    // --------------------------------------------------

    private void Awake()
    {
        if (registerButton != null)
        {
            registerButton.onClick.AddListener(
                OnRegisterClicked
            );
        }

        if (verifyButton != null)
        {
            verifyButton.onClick.AddListener(
                OnVerifyClicked
            );
        }

        if (resendOtpButton != null)
        {
            resendOtpButton.onClick.AddListener(
                OnResendOtpClicked
            );
        }
    }

    private void OnDestroy()
    {
        if (registerButton != null)
        {
            registerButton.onClick.RemoveListener(
                OnRegisterClicked
            );
        }

        if (verifyButton != null)
        {
            verifyButton.onClick.RemoveListener(
                OnVerifyClicked
            );
        }

        if (resendOtpButton != null)
        {
            resendOtpButton.onClick.RemoveListener(
                OnResendOtpClicked
            );
        }
    }

    // --------------------------------------------------
    // STEP 1: REGISTER
    // --------------------------------------------------

    public void OnRegisterClicked()
    {
        if (isBusy)
            return;

        if (!AreRegistrationFieldsAssigned())
        {
            SetStatus(
                "Registration UI references are missing. " +
                "Check the Inspector."
            );

            Debug.LogError(
                "[RegistrationManager] Assign all registration " +
                "input fields and the Register Button."
            );

            return;
        }

        string fullName = fullNameInput.text.Trim();
        string email = emailInput.text.Trim().ToLowerInvariant();
        string rawMobile = mobileInput.text.Trim();
        string password = passwordInput.text;
        string confirmPassword = confirmPasswordInput.text;

        if (string.IsNullOrWhiteSpace(fullName))
        {
            SetStatus("Please enter your full name.");
            return;
        }

        if (!IsValidEmail(email))
        {
            SetStatus("Please enter a valid email address.");
            return;
        }

        string normalizedMobile = NormalizeIndianMobile(
            rawMobile
        );

        if (string.IsNullOrEmpty(normalizedMobile))
        {
            SetStatus(
                "Enter a valid Indian mobile number. " +
                "Use 10 digits, 91 followed by 10 digits, " +
                "or +91 followed by 10 digits."
            );

            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            SetStatus("Please enter a password.");
            return;
        }

        // According to the Postman collection:
        // Password must have at least 10 characters
        // and contain letters and numbers.
        if (!IsValidPassword(password))
        {
            SetStatus(
                "Password must contain at least 10 characters, " +
                "including letters and numbers."
            );

            return;
        }

        if (password != confirmPassword)
        {
            SetStatus(
                "Password and confirm password do not match."
            );

            return;
        }

        StartCoroutine(
            RegisterCoroutine(
                fullName,
                email,
                normalizedMobile,
                password,
                confirmPassword
            )
        );
    }

    private IEnumerator RegisterCoroutine(
        string fullName,
        string email,
        string mobile,
        string password,
        string confirmPassword)
    {
        isBusy = true;
        SetButtonsInteractable(false);

        SetStatus("Creating registration request...");

        RegisterRequest payload = new RegisterRequest
        {
            name = fullName,
            email = email,
            mobile = mobile,
            password = password,

            // This field is required by the API.
            password_confirmation = confirmPassword
        };

        string json = JsonUtility.ToJson(payload);

        string url = BuildUrl(RegisterEndpoint);

        using (UnityWebRequest request = CreatePostRequest(
            url,
            json
        ))
        {
            yield return request.SendWebRequest();

            long statusCode = request.responseCode;
            string responseBody =
                request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

            Debug.Log(
                "[RegistrationManager] Register HTTP: " +
                statusCode
            );

            Debug.Log(
                "[RegistrationManager] Register response: " +
                responseBody
            );

            if (statusCode == 202 &&
                request.result == UnityWebRequest.Result.Success)
            {
                ApiResponse response =
                    ParseResponse(responseBody);

                if (response != null &&
                    !string.IsNullOrWhiteSpace(
                        response.registration_id
                    ))
                {
                    registrationId =
                        response.registration_id.Trim();

                    SetStatus(
                        "OTP sent to your email and mobile. " +
                        "Enter both OTPs and press Verify."
                    );

                    Debug.Log(
                        "[RegistrationManager] Registration ID received."
                    );
                }
                else
                {
                    SetStatus(
                        "Registration request was accepted, " +
                        "but registration_id was missing. " +
                        "Check the Console response."
                    );

                    Debug.LogError(
                        "[RegistrationManager] Missing registration_id."
                    );
                }
            }
            else
            {
                HandleApiError(
                    statusCode,
                    responseBody,
                    "Registration"
                );
            }
        }

        isBusy = false;
        SetButtonsInteractable(true);
    }

    // --------------------------------------------------
    // STEP 2: VERIFY BOTH OTPs
    // --------------------------------------------------

    public void OnVerifyClicked()
    {
        if (isBusy)
            return;

        if (string.IsNullOrWhiteSpace(registrationId))
        {
            SetStatus(
                "Please register first. Registration ID is missing."
            );

            return;
        }

        if (emailOtpInput == null ||
            mobileOtpInput == null)
        {
            SetStatus(
                "Assign the email and mobile OTP fields " +
                "in the Inspector."
            );

            return;
        }

        string emailOtp = emailOtpInput.text.Trim();
        string mobileOtp = mobileOtpInput.text.Trim();

        if (!IsValidOtp(emailOtp))
        {
            SetStatus("Enter the 6-digit email OTP.");
            return;
        }

        if (!IsValidOtp(mobileOtp))
        {
            SetStatus("Enter the 6-digit mobile OTP.");
            return;
        }

        StartCoroutine(
            VerifyOtpCoroutine(emailOtp, mobileOtp)
        );
    }

    private IEnumerator VerifyOtpCoroutine(
        string emailOtp,
        string mobileOtp)
    {
        isBusy = true;
        SetButtonsInteractable(false);

        SetStatus("Verifying email and mobile OTPs...");

        VerifyOtpRequest payload = new VerifyOtpRequest
        {
            email_otp = emailOtp,
            mobile_otp = mobileOtp
        };

        string json = JsonUtility.ToJson(payload);

        string endpoint =
            RegisterEndpoint + "/" +
            UnityWebRequest.EscapeURL(registrationId) +
            "/verify";

        string url = BuildUrl(endpoint);

        using (UnityWebRequest request = CreatePostRequest(
            url,
            json
        ))
        {
            yield return request.SendWebRequest();

            long statusCode = request.responseCode;
            string responseBody =
                request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

            Debug.Log(
                "[RegistrationManager] Verify HTTP: " +
                statusCode
            );

            Debug.Log(
                "[RegistrationManager] Verify response: " +
                responseBody
            );

            if (statusCode == 201 &&
                request.result == UnityWebRequest.Result.Success)
            {
                ApiResponse response =
                    ParseResponse(responseBody);

                if (response != null &&
                    !string.IsNullOrWhiteSpace(response.token))
                {
                    // Store the token for the next authenticated API call.
                    PlayerPrefs.SetString(
                        "auth_token",
                        response.token
                    );

                    PlayerPrefs.Save();

                    SetStatus(
                        "Account created and verified successfully!"
                    );

                    Debug.Log(
                        "[RegistrationManager] Account verified. " +
                        "Authentication token saved."
                    );
                }
                else
                {
                    SetStatus(
                        "Verification returned HTTP 201, " +
                        "but the token was missing. " +
                        "Check the Console response."
                    );

                    Debug.LogWarning(
                        "[RegistrationManager] No token in response."
                    );
                }
            }
            else
            {
                HandleApiError(
                    statusCode,
                    responseBody,
                    "OTP verification"
                );
            }
        }

        isBusy = false;
        SetButtonsInteractable(true);
    }

    // --------------------------------------------------
    // STEP 3: RESEND OTPs
    // --------------------------------------------------

    public void OnResendOtpClicked()
    {
        if (isBusy)
            return;

        if (string.IsNullOrWhiteSpace(registrationId))
        {
            SetStatus(
                "Register first before requesting new OTPs."
            );

            return;
        }

        StartCoroutine(ResendOtpCoroutine());
    }

    private IEnumerator ResendOtpCoroutine()
    {
        isBusy = true;
        SetButtonsInteractable(false);

        SetStatus("Requesting new OTPs...");

        string endpoint =
            RegisterEndpoint + "/" +
            UnityWebRequest.EscapeURL(registrationId) +
            "/resend";

        string url = BuildUrl(endpoint);

        // The documented resend request does not require a body.
        using (UnityWebRequest request =
               UnityWebRequest.Post(
                   url,
                   new WWWForm()
               ))
        {
            request.timeout = 20;

            request.SetRequestHeader(
                "Accept",
                "application/json"
            );

            yield return request.SendWebRequest();

            long statusCode = request.responseCode;
            string responseBody =
                request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

            Debug.Log(
                "[RegistrationManager] Resend HTTP: " +
                statusCode
            );

            Debug.Log(
                "[RegistrationManager] Resend response: " +
                responseBody
            );

            if (request.result == UnityWebRequest.Result.Success)
            {
                SetStatus(
                    "Resend request completed. Check your email " +
                    "and mobile for the new OTPs."
                );

                // A resend invalidates the previous codes.
                if (emailOtpInput != null)
                    emailOtpInput.text = string.Empty;

                if (mobileOtpInput != null)
                    mobileOtpInput.text = string.Empty;
            }
            else
            {
                HandleApiError(
                    statusCode,
                    responseBody,
                    "Resend OTP"
                );
            }
        }

        isBusy = false;
        SetButtonsInteractable(true);
    }

    // --------------------------------------------------
    // MOBILE NORMALIZATION
    // --------------------------------------------------

    private string NormalizeIndianMobile(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        StringBuilder digits = new StringBuilder();

        // Allow spaces, +, hyphens and parentheses in the UI.
        // Validate the actual digits after removing formatting.
        foreach (char c in input)
        {
            if (c >= '0' && c <= '9')
            {
                digits.Append(c);
            }
            else if (c == '+' ||
                     c == ' ' ||
                     c == '-' ||
                     c == '(' ||
                     c == ')')
            {
                continue;
            }
            else
            {
                return null;
            }
        }

        string number = digits.ToString();

        // 9876543210 -> +919876543210
        if (number.Length == 10)
        {
            return "+91" + number;
        }

        // 919876543210 -> +919876543210
        if (number.Length == 12 &&
            number.StartsWith("91", StringComparison.Ordinal))
        {
            string nationalNumber = number.Substring(2);

            if (IsTenDigitNumber(nationalNumber))
                return "+" + number;

            return null;
        }

        //  +919876543210 is normalized to digits above.
        // Accept the country code only when followed by 10 digits.
        return null;
    }

    private bool IsTenDigitNumber(string number)
    {
        if (string.IsNullOrEmpty(number) ||
            number.Length != 10)
        {
            return false;
        }

        for (int i = 0; i < number.Length; i++)
        {
            if (number[i] < '0' || number[i] > '9')
                return false;
        }

        return true;
    }

    // --------------------------------------------------
    // VALIDATION
    // --------------------------------------------------

    private bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            System.Net.Mail.MailAddress address =
                new System.Net.Mail.MailAddress(email);

            return address.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private bool IsValidPassword(string password)
    {
        if (string.IsNullOrEmpty(password) ||
            password.Length < 10)
        {
            return false;
        }

        bool hasLetter = false;
        bool hasDigit = false;

        foreach (char c in password)
        {
            if (char.IsLetter(c))
                hasLetter = true;

            if (c >= '0' && c <= '9')
                hasDigit = true;
        }

        return hasLetter && hasDigit;
    }

    private bool IsValidOtp(string otp)
    {
        if (string.IsNullOrEmpty(otp) ||
            otp.Length != 6)
        {
            return false;
        }

        foreach (char c in otp)
        {
            if (c < '0' || c > '9')
                return false;
        }

        return true;
    }

    private bool AreRegistrationFieldsAssigned()
    {
        return fullNameInput != null &&
               emailInput != null &&
               mobileInput != null &&
               passwordInput != null &&
               confirmPasswordInput != null &&
               registerButton != null;
    }

    // --------------------------------------------------
    // NETWORK HELPERS
    // --------------------------------------------------

    private string BuildUrl(string endpoint)
    {
        return baseUrl.TrimEnd('/') + "/" +
               endpoint.TrimStart('/');
    }

    private UnityWebRequest CreatePostRequest(
        string url,
        string json)
    {
        byte[] body = Encoding.UTF8.GetBytes(json);

        UnityWebRequest request =
            new UnityWebRequest(url, "POST");

        request.uploadHandler = new UploadHandlerRaw(body);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = 20;

        request.SetRequestHeader(
            "Content-Type",
            "application/json"
        );

        request.SetRequestHeader(
            "Accept",
            "application/json"
        );

        return request;
    }

    private ApiResponse ParseResponse(string responseBody)
    {
        if (string.IsNullOrWhiteSpace(responseBody))
            return null;

        try
        {
            return JsonUtility.FromJson<ApiResponse>(
                responseBody
            );
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[RegistrationManager] Could not parse API response: " +
                exception.Message
            );

            return null;
        }
    }

    private void HandleApiError(
        long statusCode,
        string responseBody,
        string operation)
    {
        Debug.LogError(
            "[RegistrationManager] " + operation +
            " failed. HTTP " + statusCode +
            "\nResponse: " + responseBody
        );

        if (statusCode == 0)
        {
            SetStatus(
                "Network error. Check your internet connection."
            );
        }
        else if (statusCode == 409)
        {
            SetStatus(
                "Account conflict. The account may already exist " +
                "or may require LMS login. Check the Console."
            );
        }
        else if (statusCode == 410)
        {
            SetStatus(
                "Registration or OTP has expired. " +
                "Please start registration again."
            );
        }
        else if (statusCode == 422)
        {
            SetStatus(
                "The server rejected the details or OTP. " +
                "Check the Console for the exact validation error."
            );
        }
        else if (statusCode == 429)
        {
            SetStatus(
                "Too many attempts. Please wait before trying again."
            );
        }
        else if (statusCode == 503)
        {
            SetStatus(
                "A required server service is temporarily unavailable. " +
                "Please try again later."
            );
        }
        else
        {
            SetStatus(
                operation + " failed (HTTP " + statusCode +
                "). Check the Console."
            );
        }
    }

    // --------------------------------------------------
    // UI HELPERS
    // --------------------------------------------------

    private void SetButtonsInteractable(bool interactable)
    {
        if (registerButton != null)
            registerButton.interactable = interactable;

        if (verifyButton != null)
            verifyButton.interactable = interactable;

        if (resendOtpButton != null)
            resendOtpButton.interactable = interactable;
    }

    private void SetStatus(string message)
    {
        Debug.Log("[RegistrationManager] " + message);

        if (statusText != null)
            statusText.text = message;
    }
}