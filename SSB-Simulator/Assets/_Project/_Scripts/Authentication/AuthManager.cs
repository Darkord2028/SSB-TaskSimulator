using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance { get; private set; }

    // The live Game API host as specified in the Swagger/Postman documentation
    private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";

    public string CurrentBearerToken { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

    /// <summary>
    /// 1. LMS LOGIN
    /// Now correctly routed through the Game API to securely fetch the Game Token.
    /// </summary>
    public async Task<bool> LoginViaLMS(string identifier, string password)
    {
        var payload = new LoginPayload { identifier = identifier, password = password };
        string json = JsonUtility.ToJson(payload);

        return await SendAuthRequest($"{BASE_URL}/auth/lms/login", json);
    }

    /// <summary>
    /// 2. GAME LOGIN
    /// </summary>
    public async Task<bool> LoginViaGame(string identifier, string password)
    {
        var payload = new LoginPayload { identifier = identifier, password = password };
        string json = JsonUtility.ToJson(payload);

        return await SendAuthRequest($"{BASE_URL}/auth/login", json);
    }

    /// <summary>
    /// 3. GAME REGISTRATION - STEP 1 (Request OTPs)
    /// Validates details and sends both email and mobile OTPs.
    /// </summary>
    public async Task<string> Register(string name, string email, string mobile, string password)
    {
        var payload = new RegisterPayload
        {
            name = name,
            email = email,
            mobile = mobile,
            password = password,
            password_confirmation = password
        };

        string json = JsonUtility.ToJson(payload);

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/registrations", json))
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            // Registration Step 1 returns 202 Accepted on success
            if (request.responseCode == 202)
            {
                var response = JsonUtility.FromJson<RegistrationResponse>(request.downloadHandler.text);
                return response.registration_id;
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    /// <summary>
    /// 4. GAME REGISTRATION - STEP 2 (Verify OTPs)
    /// Submits both OTPs simultaneously.
    /// </summary>
    public async Task<bool> VerifyRegistration(string registrationId, string emailOtp, string mobileOtp)
    {
        var payload = new VerifyPayload { email_otp = emailOtp, mobile_otp = mobileOtp };
        string json = JsonUtility.ToJson(payload);

        return await SendAuthRequest($"{BASE_URL}/auth/registrations/{registrationId}/verify", json);
    }

    /// <summary>
    /// 5. LOGOUT
    /// Revokes the current device's token.
    /// </summary>
    public async Task<bool> Logout()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken)) return true;

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/logout", "{}"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            CurrentBearerToken = null;
            return request.result == UnityWebRequest.Result.Success;
        }
    }

    /// <summary>
    /// 6. REFRESH LMS ACCESS
    /// Force-refreshes LMS course eligibility on app launch/resume.
    /// </summary>
    public async Task<bool> SyncLMSAccess()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken)) return false;

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/me/lms/sync", "{}"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                Debug.Log("[AuthManager] LMS Access Sync Successful!");
                return true;
            }

            Debug.LogError($"[AuthManager] LMS Sync Failed: {request.responseCode} - {request.downloadHandler.text}");
            return false;
        }
    }

    // --- SHARED NETWORK LOGIC ---

    private async Task<bool> SendAuthRequest(string url, string jsonBody)
    {
        using (UnityWebRequest request = CreateRequest(url, jsonBody))
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            // Login and Verify endpoints return 200 OK or 201 Created on success
            if (request.responseCode == 200 || request.responseCode == 201)
            {
                var response = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
                if (!string.IsNullOrEmpty(response.token))
                {
                    CurrentBearerToken = response.token;
                    Debug.Log("[AuthManager] Authentication Successful. Bearer Token captured.");
                    return true;
                }
            }

            HandleErrorResponse(request);
            return false;
        }
    }

    private UnityWebRequest CreateRequest(string url, string json)
    {
        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        // Headers explicitly required by the Game API
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Accept", "application/json");

        return request;
    }

    private void HandleErrorResponse(UnityWebRequest request)
    {
        var error = JsonUtility.FromJson<ErrorResponse>(request.downloadHandler.text);
        string code = error?.code ?? "UNKNOWN_ERROR";
        string message = error?.message ?? request.error;

        // Branch strictly on the "code" as per API documentation rules
        switch (request.responseCode)
        {
            case 409 when code == "LMS_LOGIN_REQUIRED":
                Debug.LogWarning("[AuthManager] User exists on LMS. Direct them to the LMS login screen.");
                break;
            case 409 when code == "GAME_ACCOUNT_EXISTS":
                Debug.LogWarning("[AuthManager] Account already exists. Direct them to Game Login.");
                break;
            case 409 when code == "ACCOUNT_LINK_CONFLICT":
                Debug.LogError("[AuthManager] Account link conflict. Support needed to map LMS ID.");
                break;
            case 404 when code == "ACCOUNT_NOT_FOUND":
                Debug.LogWarning("[AuthManager] No account found. Direct them to Registration.");
                break;
            case 401:
                // Handles both INVALID_CREDENTIALS and LMS_INVALID_CREDENTIALS
                Debug.LogError("[AuthManager] Wrong password.");
                break;
            case 403 when code == "ACCOUNT_SUSPENDED":
                Debug.LogError("[AuthManager] Account suspended. Contact support.");
                break;
            case 403 when code == "LMS_ACCOUNT_INACTIVE":
                Debug.LogError("[AuthManager] LMS Account is inactive or blocked. Contact support.");
                break;
            case 503 when code == "LMS_UNAVAILABLE":
                Debug.LogWarning("[AuthManager] LMS verification endpoint is currently unreachable.");
                break;
            case 503 when code == "LMS_PROFILE_REQUIRED":
                Debug.LogError("[AuthManager] Upstream error: LMS did not return no-course profile.");
                break;
            case 503 when code == "OTP_UNAVAILABLE":
                Debug.LogError("[AuthManager] SMS/Email provider down. Please retry.");
                break;
            case 422:
                Debug.LogError($"[AuthManager] Validation Error: {message}");
                break;
            case 429:
                Debug.LogError("[AuthManager] Rate limited. Too many attempts.");
                break;
            default:
                Debug.LogError($"[AuthManager] API Error {request.responseCode}: {code} - {message}");
                break;
        }
    }

    public async Task<LeaderboardResponse> GetLeaderboard(string categoryCode, int page = 1)
    {
        string url = $"{BASE_URL}/leaderboard?category={categoryCode}&page={page}";

        using (UnityWebRequest request = new UnityWebRequest(url, "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                return JsonUtility.FromJson<LeaderboardResponse>(request.downloadHandler.text);
            }

            Debug.LogError($"[Network] Leaderboard fetch failed: {request.responseCode}");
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
        string json = JsonUtility.ToJson(payload);

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/levels/complete", json))
        {
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 201)
            {
                Debug.Log("[Network] Run submitted successfully!");
                return true;
            }

            // Un-hide the exact error message so you can see if it's anti-cheat (422) or missing sub (402)
            Debug.LogError($"[Network] Failed to submit run: {request.responseCode} | Server says: {request.downloadHandler.text}");
            return false;
        }
    }

    // --- JSON SERIALIZATION STRUCTS ---

    [Serializable]
    private struct LoginPayload
    {
        public string identifier;
        public string password;
    }

    [Serializable]
    private struct VerifyPayload
    {
        public string email_otp;
        public string mobile_otp;
    }

    [Serializable]
    private struct RegisterPayload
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
    private struct LevelCompletePayload
    {
        public string level_id;
        public int duration_ms;
        public string client_reference;
    }
}