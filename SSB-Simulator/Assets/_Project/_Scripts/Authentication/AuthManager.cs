using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance { get; private set; }

    private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";
    private const int REQUEST_TIMEOUT_SECONDS = 30;

    public string CurrentBearerToken { get; private set; }
    public string LastErrorMessage { get; private set; }
    public long LastResponseCode { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public async Task<bool> LoginViaLMS(string identifier, string password)
    {
        // The backend documentation says this endpoint may return 503 until LMS integration is enabled.
        return await Login($"{BASE_URL}/auth/lms/login", identifier, password);
    }

    public async Task<bool> LoginViaGame(string identifier, string password)
    {
        return await Login($"{BASE_URL}/auth/login", identifier, password);
    }

    private async Task<bool> Login(string url, string identifier, string password)
    {
        LastErrorMessage = null;
        LastResponseCode = 0;

        identifier = NormalizeIdentifier(identifier);
        if (string.IsNullOrWhiteSpace(identifier))
        {
            LastErrorMessage = "Please enter your email or mobile number.";
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            LastErrorMessage = "Please enter your password.";
            return false;
        }

        var payload = new LoginPayload
        {
            identifier = identifier,
            password = password
        };

        return await SendAuthRequest(url, JsonUtility.ToJson(payload));
    }

    private string NormalizeIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
            return string.Empty;

        identifier = identifier.Trim();

        // Normalize Indian mobile numbers only. Leave email addresses unchanged.
        if (identifier.Contains("@"))
            return identifier;

        string digits = identifier.Replace(" ", "")
                                  .Replace("-", "")
                                  .Replace("(", "")
                                  .Replace(")", "");

        if (digits.StartsWith("+"))
        {
            string rest = digits.Substring(1);
            if (IsDigitsOnly(rest))
                return "+" + rest;
            return identifier;
        }

        if (!IsDigitsOnly(digits))
            return identifier;

        if (digits.Length == 10)
            return "+91" + digits;

        if (digits.Length == 12 && digits.StartsWith("91"))
            return "+" + digits;

        return digits;
    }

    private bool IsDigitsOnly(string value)
    {
        if (string.IsNullOrEmpty(value))
            return false;

        for (int i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
                return false;
        }

        return true;
    }

    public async Task<string> Register(string name, string email, string mobile, string password)
    {
        LastErrorMessage = null;
        LastResponseCode = 0;

        var payload = new RegisterPayload
        {
            name = (name ?? string.Empty).Trim(),
            email = (email ?? string.Empty).Trim(),
            mobile = NormalizeIdentifier(mobile),
            password = password ?? string.Empty,
            password_confirmation = password ?? string.Empty
        };

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/registrations", JsonUtility.ToJson(payload)))
        {
            await SendRequest(request);

            if (request.responseCode == 202)
            {
                RegistrationResponse response = TryParse<RegistrationResponse>(GetResponseText(request));
                if (response != null && !string.IsNullOrWhiteSpace(response.registration_id))
                    return response.registration_id;

                LastErrorMessage = "The server accepted the registration request but did not return a registration ID.";
                Debug.LogError("[AuthManager] " + LastErrorMessage + " Response: " + SafeResponseForLog(request));
                return null;
            }

            SetErrorFromResponse(request);
            return null;
        }
    }

    public async Task<bool> VerifyRegistration(string registrationId, string emailOtp, string mobileOtp)
    {
        if (string.IsNullOrWhiteSpace(registrationId))
        {
            LastErrorMessage = "Registration session is missing. Please request OTPs again.";
            return false;
        }

        var payload = new VerifyPayload
        {
            email_otp = (emailOtp ?? string.Empty).Trim(),
            mobile_otp = (mobileOtp ?? string.Empty).Trim()
        };

        return await SendAuthRequest(
            $"{BASE_URL}/auth/registrations/{UnityWebRequest.EscapeURL(registrationId)}/verify",
            JsonUtility.ToJson(payload),
            allowSuccessWithoutToken: true);
    }

    // Called after the password-reset API succeeds; backend revokes all player tokens.
    public void ClearLocalSessionAfterPasswordReset()
    {
        CurrentBearerToken = null;
        PlayerPrefs.DeleteKey("auth_token");
        PlayerPrefs.Save();
    }

    public async Task<bool> Logout()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken))
        {
            CurrentBearerToken = null;
            PlayerPrefs.DeleteKey("auth_token");
            PlayerPrefs.Save();
            return true;
        }

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/logout", "{}"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");
            await SendRequest(request);

            bool success = request.responseCode >= 200 && request.responseCode < 300;
            CurrentBearerToken = null;
            PlayerPrefs.DeleteKey("auth_token");
            PlayerPrefs.Save();

            if (!success)
                SetErrorFromResponse(request);

            return success;
        }
    }

    private async Task<bool> SendAuthRequest(string url, string jsonBody, bool allowSuccessWithoutToken = false)
    {
        LastErrorMessage = null;
        LastResponseCode = 0;

        using (UnityWebRequest request = CreateRequest(url, jsonBody))
        {
            await SendRequest(request);

            if (request.responseCode >= 200 && request.responseCode < 300)
            {
                AuthResponse response = TryParse<AuthResponse>(GetResponseText(request));
                string token = response != null ? response.token : null;

                if (string.IsNullOrWhiteSpace(token) && response != null)
                    token = response.access_token;

                if (string.IsNullOrWhiteSpace(token) && response != null && response.data != null)
                {
                    token = !string.IsNullOrWhiteSpace(response.data.token)
                        ? response.data.token
                        : response.data.access_token;
                }

                if (!string.IsNullOrWhiteSpace(token))
                {
                    CurrentBearerToken = token;
                    PlayerPrefs.SetString("auth_token", token);
                    PlayerPrefs.Save();
                    Debug.Log("[AuthManager] Authentication request succeeded and token was saved.");
                    return true;
                }

                if (allowSuccessWithoutToken)
                {
                    Debug.Log("[AuthManager] Request succeeded. No token was returned by this endpoint.");
                    return true;
                }

                LastErrorMessage = "The server returned success but no authentication token was found in the response.";
                Debug.LogError("[AuthManager] " + LastErrorMessage + " Response: " + SafeResponseForLog(request));
                return false;
            }

            SetErrorFromResponse(request);
            return false;
        }
    }

    private UnityWebRequest CreateRequest(string url, string json)
    {
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json ?? "{}");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = REQUEST_TIMEOUT_SECONDS;
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Accept", "application/json");
        return request;
    }

    private async Task SendRequest(UnityWebRequest request)
    {
        try
        {
            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            while (!operation.isDone)
                await Task.Yield();

            LastResponseCode = request.responseCode;
        }
        catch (Exception ex)
        {
            LastErrorMessage = "Network request failed: " + ex.Message;
            Debug.LogError("[AuthManager] " + LastErrorMessage);
        }
    }

    private void SetErrorFromResponse(UnityWebRequest request)
    {
        LastResponseCode = request != null ? request.responseCode : 0;
        ErrorResponse error = request != null ? TryParse<ErrorResponse>(GetResponseText(request)) : null;

        string code = error != null
            ? FirstNonEmpty(error.code, error.error)
            : null;

        string message = error != null
            ? FirstNonEmpty(error.message, error.error_description)
            : null;

        if (string.IsNullOrWhiteSpace(message))
        {
            if (request != null && request.result == UnityWebRequest.Result.ConnectionError)
                message = "Could not connect to the server. Check your internet connection.";
            else if (request != null && request.responseCode == 401)
                message = "Incorrect email/mobile or password.";
            else if (request != null && request.responseCode == 404)
                message = "Account or API endpoint was not found.";
            else if (request != null && request.responseCode == 403)
                message = "Access denied. Your account may be suspended.";
            else if (request != null && request.responseCode == 429)
                message = "Too many attempts. Please wait and try again.";
            else if (request != null && request.responseCode == 503)
                message = "This service is temporarily unavailable. LMS login may not be enabled yet.";
            else if (request != null)
                message = "Request failed (HTTP " + request.responseCode + "). Please try again.";
            else
                message = "An unexpected network error occurred.";
        }

        LastErrorMessage = string.IsNullOrWhiteSpace(code) ? message : code + ": " + message;
        Debug.LogError("[AuthManager] " + LastErrorMessage +
                       (request != null ? " Response: " + SafeResponseForLog(request) : string.Empty));
    }

    private string SafeResponseForLog(UnityWebRequest request)
    {
        // Do not log request bodies, passwords, or bearer tokens.
        string text = GetResponseText(request);
        if (string.IsNullOrWhiteSpace(text))
            return "(empty response)";
        return text.Length > 1000 ? text.Substring(0, 1000) : text;
    }

    private string GetResponseText(UnityWebRequest request)
    {
        return request != null && request.downloadHandler != null
            ? request.downloadHandler.text
            : string.Empty;
    }

    private T TryParse<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            return JsonUtility.FromJson<T>(json);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[AuthManager] Could not parse API response JSON: " + ex.Message);
            return null;
        }
    }

    private string FirstNonEmpty(params string[] values)
    {
        foreach (string value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }
        return null;
    }

    public async Task<LeaderboardResponse> GetLeaderboard(string categoryCode, int page = 1)
    {
        string safeCategory = UnityWebRequest.EscapeURL(categoryCode ?? string.Empty);
        string url = $"{BASE_URL}/leaderboard?category={safeCategory}&page={Mathf.Max(1, page)}";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = REQUEST_TIMEOUT_SECONDS;
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");

            if (!string.IsNullOrWhiteSpace(CurrentBearerToken))
                request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            await SendRequest(request);

            if (request.responseCode == 200)
                return TryParse<LeaderboardResponse>(GetResponseText(request));

            SetErrorFromResponse(request);
            return null;
        }
    }

    public async Task<bool> SubmitLevelRun(string levelId, int durationMs, string uniqueRunId = "")
    {
        var payload = new LevelCompletePayload
        {
            level_id = levelId,
            duration_ms = durationMs,
            client_reference = uniqueRunId
        };

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/levels/complete", JsonUtility.ToJson(payload)))
        {
            if (!string.IsNullOrWhiteSpace(CurrentBearerToken))
                request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            await SendRequest(request);

            if (request.responseCode == 201)
                return true;

            SetErrorFromResponse(request);
            return false;
        }
    }

    [Serializable]
    private class LoginPayload
    {
        public string identifier;
        public string password;
    }

    [Serializable]
    private class VerifyPayload
    {
        public string email_otp;
        public string mobile_otp;
    }

    [Serializable]
    private class RegisterPayload
    {
        public string name;
        public string email;
        public string mobile;
        public string password;
        public string password_confirmation;
    }

    [Serializable]
    private class AuthResponse
    {
        public string token;
        public string access_token;
        public AuthTokenData data;
    }

    [Serializable]
    private class AuthTokenData
    {
        public string token;
        public string access_token;
    }

    [Serializable]
    private class RegistrationResponse
    {
        public string registration_id;
    }

    [Serializable]
    private class ErrorResponse
    {
        public string code;
        public string message;
        public string error;
        public string error_description;
    }

    [Serializable]
    public class LeaderboardResponse
    {
        public string category;
        public string ranked_by;
        public LeaderboardEntry[] top_three;
        public LeaderboardEntry[] entries;
        public LeaderboardEntry me;
        public int page;
        public int per_page;
        public int total;
        public bool has_more;
    }

    [Serializable]
    public class LeaderboardEntry
    {
        public int rank;
        public string player_id;
        public string name;
        public int levels_cleared;
        public string difficulty;
        public int level;
        public int total_duration_ms;
        public int best_duration_ms;
    }

    [Serializable]
    private class LevelCompletePayload
    {
        public string level_id;
        public int duration_ms;
        public string client_reference;
    }
}
