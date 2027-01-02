using System;
<<<<<<< Updated upstream
using System.Collections.Generic;
=======
>>>>>>> Stashed changes
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class AuthManager : MonoBehaviour
{
    public static AuthManager Instance { get; private set; }

    private const string BASE_URL = "https://gameapi.veerashrayaacademy.com/api/v1";

    // PlayerPrefs keys for 30-day session persistence
    private const string TokenPrefsKey = "SSB_Session_Token";
    private const string TokenExpiryPrefsKey = "SSB_Session_ExpiresAt";

    public enum LmsSyncStatus
    {
        NoToken,
        Success,
        Unauthorized, // 401 or 403 -> token cleared, user must sign in again
        Conflict,     // 409 ACCOUNT_LINK_CONFLICT -> contact support
        Unavailable   // 503 or network error -> token preserved, retry later
    }

    public string CurrentBearerToken { get; private set; }
    public string CurrentTokenExpiresAt { get; private set; }
    public string CurrentProfilePictureUrl { get; private set; }
    public bool HasLoadedProfile { get; private set; }
    public PlayerAccessData CurrentAccess { get; private set; }
<<<<<<< Updated upstream
    public CatalogueResponse CurrentCatalogue { get; private set; }
=======
>>>>>>> Stashed changes

    public string LastErrorMessage { get; private set; }
    public int LastRetryAfterSeconds { get; private set; }

    /// <summary>
<<<<<<< Updated upstream
    /// Fired after POST /me/lms/sync, login, or GET /me/access succeeds so Catalogue / SaveManager can refresh paid level locks.
=======
    /// Fired after POST /me/lms/sync succeeds (launch or app resume) so Catalogue / SaveManager can refresh paid level locks.
>>>>>>> Stashed changes
    /// </summary>
    public event Action<PlayerAccessData> OnAccessRefreshed;

    /// <summary>
<<<<<<< Updated upstream
    /// Fired whenever GET /catalogue succeeds so LevelSelectButtons can refresh Locked / Unlocked / Completed states.
    /// </summary>
    public event Action<CatalogueResponse> OnCatalogueRefreshed;

    /// <summary>
=======
>>>>>>> Stashed changes
    /// Fired when a background/resume sync gets 401/403 and clears the saved session, so the game can return to the Auth scene.
    /// </summary>
    public event Action OnSessionExpired;

<<<<<<< Updated upstream
    private readonly Dictionary<string, CatalogueLevel> _catalogueLookup
        = new Dictionary<string, CatalogueLevel>(StringComparer.OrdinalIgnoreCase);

    private Task<CatalogueResponse> _inFlightCatalogueTask;
    private float _lastCatalogueFetchRealtime = -999f;
    private const float CatalogueCacheSeconds = 15f;

=======
>>>>>>> Stashed changes
    private bool _wasPaused;
    private bool _isSyncingLms;
    private float _lastSyncRealtime = -999f;
    private const float ResumeSyncCooldownSeconds = 10f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSavedSession();
    }

    /// <summary>
    /// Automatically refreshes LMS/subscription access when returning from background on Android/iOS.
    /// </summary>
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
        {
            _wasPaused = true;
            return;
        }

        if (!_wasPaused) return;
        _wasPaused = false;

        if (!HasValidSavedSession()) return;
        if (Time.realtimeSinceStartup - _lastSyncRealtime < ResumeSyncCooldownSeconds) return;

        _ = RefreshOnResumeAsync();
    }

    private async Task RefreshOnResumeAsync()
    {
        LmsSyncStatus status = await SyncLMSAccess();
        if (status == LmsSyncStatus.Unauthorized)
        {
            OnSessionExpired?.Invoke();
        }
    }

    #region Session Persistence

    /// <summary>
    /// Returns true if a bearer token is loaded and has not passed its expires_at timestamp.
    /// </summary>
    public bool HasValidSavedSession()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken))
            return false;

        if (string.IsNullOrEmpty(CurrentTokenExpiresAt))
            return true;

        if (DateTimeOffset.TryParse(
                CurrentTokenExpiresAt,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out DateTimeOffset expiryUtc))
        {
            // Keep a 60-second safety margin before actual expiration
            if (DateTimeOffset.UtcNow.AddSeconds(60) >= expiryUtc)
            {
                Debug.Log("[AuthManager] Saved bearer token has expired. Clearing local session.");
                ClearSavedSession();
                return false;
            }
        }

        return true;
    }

    private void SaveSession(string token, string expiresAt)
    {
        CurrentBearerToken = token;
        CurrentTokenExpiresAt = expiresAt ?? "";

        PlayerPrefs.SetString(TokenPrefsKey, CurrentBearerToken);
        PlayerPrefs.SetString(TokenExpiryPrefsKey, CurrentTokenExpiresAt);
        PlayerPrefs.Save();
    }

    private void LoadSavedSession()
    {
        string savedToken = PlayerPrefs.GetString(TokenPrefsKey, "");
        string savedExpiry = PlayerPrefs.GetString(TokenExpiryPrefsKey, "");

        if (string.IsNullOrEmpty(savedToken))
            return;

        CurrentBearerToken = savedToken;
        CurrentTokenExpiresAt = savedExpiry;

        // Validate expiry immediately on boot
        if (!HasValidSavedSession())
        {
            ClearSavedSession();
        }
        else
        {
            Debug.Log($"[AuthManager] Restored saved session token (expires: {CurrentTokenExpiresAt}).");
        }
    }

    public void ClearSavedSession()
    {
        CurrentBearerToken = null;
        CurrentTokenExpiresAt = null;
        CurrentProfilePictureUrl = null;
        HasLoadedProfile = false;
        CurrentAccess = null;
<<<<<<< Updated upstream
        CurrentCatalogue = null;
        _catalogueLookup.Clear();
        _lastCatalogueFetchRealtime = -999f;
=======
>>>>>>> Stashed changes

        PlayerPrefs.DeleteKey(TokenPrefsKey);
        PlayerPrefs.DeleteKey(TokenExpiryPrefsKey);
        PlayerPrefs.Save();
    }

    #endregion

    #region Authentication Endpoints

    /// <summary>
    /// 1A. LMS LOGIN - STEP 1 (Send or Resend Email OTP)
    /// Accepts only an LMS email address. Uses a 45s timeout as specified by the API.
    /// </summary>
    public async Task<LmsOtpSendResponse> SendLmsOtp(string email)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

        var payload = new LmsOtpSendPayload { identifier = email.Trim() };
        string json = JsonUtility.ToJson(payload);

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/lms/otp/send", json))
        {
            request.timeout = 45;

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 202)
            {
                return JsonUtility.FromJson<LmsOtpSendResponse>(request.downloadHandler.text);
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    /// <summary>
    /// 1B. LMS LOGIN - STEP 2 (Verify 6-digit Email OTP & Sign In)
    /// </summary>
    public async Task<bool> LoginViaLMS(string email, string otp)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

        var payload = new LmsLoginPayload
        {
            identifier = email.Trim(),
            otp = otp.Trim()
        };
        string json = JsonUtility.ToJson(payload);

        return await SendAuthRequest($"{BASE_URL}/auth/lms/login", json);
    }

    /// <summary>
    /// 2. GAME LOGIN
    /// </summary>
    public async Task<bool> LoginViaGame(string identifier, string password)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

        var payload = new LoginPayload { identifier = identifier, password = password };
        string json = JsonUtility.ToJson(payload);

        return await SendAuthRequest($"{BASE_URL}/auth/login", json);
    }

    /// <summary>
    /// 3. GAME REGISTRATION - STEP 1 (Request OTPs)
    /// </summary>
    public async Task<string> Register(string name, string email, string mobile, string password)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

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

            if (request.responseCode == 202)
            {
                var response = JsonUtility.FromJson<RegistrationResponse>(request.downloadHandler.text);
                return response?.registration_id;
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    /// <summary>
    /// 4. GAME REGISTRATION - STEP 2 (Verify OTPs)
    /// </summary>
    public async Task<bool> VerifyRegistration(string registrationId, string emailOtp, string mobileOtp)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

        var payload = new VerifyPayload { email_otp = emailOtp, mobile_otp = mobileOtp };
        string json = JsonUtility.ToJson(payload);

        return await SendAuthRequest($"{BASE_URL}/auth/registrations/{registrationId}/verify", json);
    }

    /// <summary>
    /// 5. LOGOUT - Revokes the current device's token and clears the persisted session.
    /// </summary>
    public async Task<bool> Logout()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken))
        {
            ClearSavedSession();
            return true;
        }

        string tokenToRevoke = CurrentBearerToken;

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/logout", "{}"))
        {
            request.SetRequestHeader("Authorization", $"Bearer {tokenToRevoke}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            ClearSavedSession();
            return request.result == UnityWebRequest.Result.Success;
        }
    }

    /// <summary>
    /// 6. REFRESH LMS ACCESS - Call on launch and resume with the saved Game bearer token.
    /// Preserves the token on 503/network failure; clears it only on 401/403.
    /// </summary>
    public async Task<LmsSyncStatus> SyncLMSAccess()
    {
        if (!HasValidSavedSession())
            return LmsSyncStatus.NoToken;

        if (_isSyncingLms)
            return LmsSyncStatus.Success;

        _isSyncingLms = true;
        LastErrorMessage = "";

        try
        {
            using (UnityWebRequest request = CreateRequest($"{BASE_URL}/me/lms/sync", "{}"))
            {
                request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                _lastSyncRealtime = Time.realtimeSinceStartup;

                if (request.responseCode == 200)
                {
                    var response = JsonUtility.FromJson<PlayerAccessResponse>(request.downloadHandler.text);
                    if (response?.access != null)
                    {
                        CurrentAccess = response.access;
                    }

                    Debug.Log($"[AuthManager] LMS Access Sync Successful! Paid levels: {CurrentAccess?.can_play_paid_levels}");
                    OnAccessRefreshed?.Invoke(CurrentAccess);
<<<<<<< Updated upstream
                    _ = GetCatalogue(forceRefresh: true);
=======
>>>>>>> Stashed changes
                    return LmsSyncStatus.Success;
                }

                HandleErrorResponse(request);

                if (request.responseCode == 401 || request.responseCode == 403)
                {
                    ClearSavedSession();
                    return LmsSyncStatus.Unauthorized;
                }

                if (request.responseCode == 409)
                {
                    return LmsSyncStatus.Conflict;
                }

                // 503 or network error: preserve the token per API spec and retry later
                return LmsSyncStatus.Unavailable;
            }
        }
        finally
        {
            _isSyncingLms = false;
        }
    }

    #endregion

    #region Shared Network Logic

    private async Task<bool> SendAuthRequest(string url, string jsonBody)
    {
        using (UnityWebRequest request = CreateRequest(url, jsonBody))
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200 || request.responseCode == 201)
            {
                var response = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
                if (response != null && !string.IsNullOrEmpty(response.token))
                {
                    SaveSession(response.token, response.expires_at);
                    _lastSyncRealtime = Time.realtimeSinceStartup;

                    if (response.player != null)
                    {
                        CurrentProfilePictureUrl = response.player.profile_picture_url;
                        HasLoadedProfile = true;
                    }

                    if (response.access != null)
                    {
                        CurrentAccess = response.access;
                        OnAccessRefreshed?.Invoke(CurrentAccess);
<<<<<<< Updated upstream
                    }

                    _ = GetCatalogue(forceRefresh: true);

=======

                    }

>>>>>>> Stashed changes
                    Debug.Log("[AuthManager] Authentication Successful. Bearer Token saved.");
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

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Accept", "application/json");

        return request;
    }

    private void HandleErrorResponse(UnityWebRequest request)
<<<<<<< Updated upstream
    {
        LastRetryAfterSeconds = 0;
        string retryHeader = request.GetResponseHeader("Retry-After");
        if (!string.IsNullOrEmpty(retryHeader) && int.TryParse(retryHeader, out int retrySec))
        {
            LastRetryAfterSeconds = retrySec;
        }

        ErrorResponse error = null;
        string rawBody = request.downloadHandler != null ? request.downloadHandler.text : "";
        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                error = JsonUtility.FromJson<ErrorResponse>(rawBody);
            }
            catch
            {
                // Non-JSON response
            }
        }

        string code = error?.code ?? "UNKNOWN_ERROR";
        string message = !string.IsNullOrEmpty(error?.message) ? error.message : request.error;

        switch (request.responseCode)
        {
            case 400 when code == "LMS_OTP_NOT_REQUESTED":
                LastErrorMessage = "Please request an OTP first.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 401 when code == "LMS_OTP_INVALID":
                LastErrorMessage = "Invalid OTP. Please check the 6-digit code and try again.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 401 when code == "LMS_OTP_EXPIRED":
                LastErrorMessage = "OTP expired. Please request a new code.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 401:
                LastErrorMessage = "Invalid credentials or expired session. Please sign in again.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 403 when code == "ACCOUNT_SUSPENDED":
                LastErrorMessage = "Account suspended. Please contact support.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 403 when code == "LMS_ACCOUNT_INACTIVE":
                LastErrorMessage = "LMS Account is inactive or blocked. Contact support.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 403 when code == "LMS_SUBSCRIPTION_NOT_FOUND":
                LastErrorMessage = "No active eligible LMS course found. Purchase on LMS or register a Game account.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 404 when code == "ACCOUNT_NOT_FOUND":
                LastErrorMessage = "No account found. Please register a new account.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 404 when code == "LMS_ACCOUNT_NOT_FOUND":
                LastErrorMessage = "No LMS account found for this email.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "LMS_LOGIN_REQUIRED":
                LastErrorMessage = "User exists on LMS. Please use the LMS Email Login screen.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "GAME_LOGIN_REQUIRED":
                LastErrorMessage = "This account signs in through Game Login. Please use Game Login.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "GAME_ACCOUNT_EXISTS":
                LastErrorMessage = "Account already exists. Please use the Game Login screen.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "ACCOUNT_LINK_CONFLICT":
                LastErrorMessage = "Account link conflict. Please contact support.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "PURCHASE_REPORT_CONFLICT":
                LastErrorMessage = "This store purchase was already reported with different details.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 422:
                LastErrorMessage = message;
                Debug.LogError($"[AuthManager] Validation Error: {message}");
                break;
            case 429 when code == "LMS_OTP_RESEND_TOO_SOON":
                LastErrorMessage = LastRetryAfterSeconds > 0
                    ? $"Please wait {LastRetryAfterSeconds}s before resending OTP."
                    : "Please wait before requesting another OTP.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 429 when code == "LMS_OTP_ATTEMPTS_EXCEEDED":
                LastErrorMessage = "Too many wrong OTP attempts. Please request a new code.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 429:
                LastErrorMessage = LastRetryAfterSeconds > 0
                    ? $"Too many attempts. Please wait {LastRetryAfterSeconds}s and try again."
                    : "Too many attempts. Please wait a moment and try again.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 502:
                LastErrorMessage = "Could not deliver the OTP email. Please try again.";
                Debug.LogError($"[AuthManager] {LastErrorMessage} ({code})");
                break;
            case 503 when code == "LMS_UNAVAILABLE":
                LastErrorMessage = !string.IsNullOrEmpty(message)
                    ? message
                    : "LMS verification is currently unreachable. Please try again later.";
                Debug.LogWarning($"[AuthManager] 503 LMS_UNAVAILABLE | Raw: {rawBody}");
                break;
            case 503 when code == "LMS_PROFILE_REQUIRED":
                LastErrorMessage = "Upstream error: LMS did not return a valid profile.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 503 when code == "OTP_UNAVAILABLE":
                LastErrorMessage = "SMS/Email provider is currently down. Please retry later.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            default:
                LastErrorMessage = string.IsNullOrEmpty(message) ? "Network error. Please try again." : message;
                Debug.LogError($"[AuthManager] API Error {request.responseCode}: {code} - {message}");
                break;
        }
    }

    #endregion

    #region Gameplay, Catalogue, Password Reset & Profile Endpoints

    /// <summary>
    /// GET /catalogue - Fetches all 4 categories x 3 difficulties x 10 levels with locked, is_free, completed, and best_duration_ms.
    /// Deduplicates simultaneous calls so 30 LevelSelectButtons enabling at once only send 1 HTTP request.
    /// </summary>
    public Task<CatalogueResponse> GetCatalogue(bool forceRefresh = false)
    {
        if (string.IsNullOrEmpty(CurrentBearerToken))
            return Task.FromResult<CatalogueResponse>(null);

        bool cacheIsFresh = CurrentCatalogue != null
            && (Time.realtimeSinceStartup - _lastCatalogueFetchRealtime) < CatalogueCacheSeconds;

        if (!forceRefresh && cacheIsFresh)
            return Task.FromResult(CurrentCatalogue);

        if (_inFlightCatalogueTask != null && !_inFlightCatalogueTask.IsCompleted)
            return _inFlightCatalogueTask;

        _inFlightCatalogueTask = FetchCatalogueInternalAsync();
        return _inFlightCatalogueTask;
    }

    private async Task<CatalogueResponse> FetchCatalogueInternalAsync()
=======
>>>>>>> Stashed changes
    {
        LastRetryAfterSeconds = 0;
        string retryHeader = request.GetResponseHeader("Retry-After");
        if (!string.IsNullOrEmpty(retryHeader) && int.TryParse(retryHeader, out int retrySec))
        {
<<<<<<< Updated upstream
            using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/catalogue", "GET"))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Accept", "application/json");
                request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.responseCode == 200)
                {
                    var parsed = JsonUtility.FromJson<CatalogueResponse>(request.downloadHandler.text);
                    if (parsed != null)
                    {
                        CurrentCatalogue = parsed;
                        _lastCatalogueFetchRealtime = Time.realtimeSinceStartup;
                        RebuildCatalogueLookup(parsed);

                        Debug.Log($"[AuthManager] Catalogue synced ({_catalogueLookup.Count} levels, paid={parsed.can_play_paid_levels}).");
                        OnCatalogueRefreshed?.Invoke(CurrentCatalogue);
                        return CurrentCatalogue;
                    }
                }

                HandleErrorResponse(request);
                return null;
            }
        }
        finally
        {
            _inFlightCatalogueTask = null;
        }
    }

    private void RebuildCatalogueLookup(CatalogueResponse catalogue)
    {
        _catalogueLookup.Clear();
        if (catalogue?.categories == null) return;

        foreach (var cat in catalogue.categories)
        {
            if (cat == null || string.IsNullOrEmpty(cat.code) || cat.difficulties == null) continue;

            foreach (var diff in cat.difficulties)
            {
                if (diff == null || string.IsNullOrEmpty(diff.difficulty) || diff.levels == null) continue;

                foreach (var lvl in diff.levels)
                {
                    if (lvl == null) continue;
                    string key = BuildCatalogueKey(cat.code, diff.difficulty, lvl.number);
                    _catalogueLookup[key] = lvl;
                }
            }
        }
    }

    private void MarkCatalogueLevelCompleted(string levelId, int durationMs)
    {
        // Force a fresh server fetch next time the level select screen opens
        _lastCatalogueFetchRealtime = -999f;

        if (string.IsNullOrEmpty(levelId) || _catalogueLookup.Count == 0) return;

        foreach (var lvl in _catalogueLookup.Values)
        {
            if (lvl.id == levelId)
            {
                lvl.completed = true;
                if (lvl.best_duration_ms <= 0 || durationMs < lvl.best_duration_ms)
                    lvl.best_duration_ms = durationMs;
                break;
            }
        }

        if (CurrentCatalogue != null)
            OnCatalogueRefreshed?.Invoke(CurrentCatalogue);
    }

    /// <summary>
    /// Maps Unity world (1-4) and level (1-30) to the API's category + difficulty (easy/medium/hard) + level number (1-10).
    /// </summary>
    public bool TryGetCatalogueLevel(int world, int level, out CatalogueLevel levelData)
    {
        levelData = null;
        if (_catalogueLookup.Count == 0 || level < 1) return false;

        string categoryCode;
        switch (world)
        {
            case 1: categoryCode = "PGT"; break;
            case 2: categoryCode = "HGT"; break;
            case 3: categoryCode = "CT"; break;
            case 4: categoryCode = "FGT"; break;
            default: return false;
        }

        string difficulty;
        int difficultyLevelNumber;

        if (level <= 10)
        {
            difficulty = "easy";
            difficultyLevelNumber = level;
        }
        else if (level <= 20)
        {
            difficulty = "medium";
            difficultyLevelNumber = level - 10;
        }
        else
        {
            difficulty = "hard";
            difficultyLevelNumber = level - 20;
        }

        string key = BuildCatalogueKey(categoryCode, difficulty, difficultyLevelNumber);
        return _catalogueLookup.TryGetValue(key, out levelData);
    }

    private static string BuildCatalogueKey(string categoryCode, string difficulty, int number)
    {
        return $"{categoryCode}:{difficulty}:{number}";
    }
=======
            LastRetryAfterSeconds = retrySec;
        }

        ErrorResponse error = null;
        string rawBody = request.downloadHandler != null ? request.downloadHandler.text : "";
        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            try
            {
                error = JsonUtility.FromJson<ErrorResponse>(rawBody);
            }
            catch
            {
                // Non-JSON response
            }
        }

        string code = error?.code ?? "UNKNOWN_ERROR";
        string message = !string.IsNullOrEmpty(error?.message) ? error.message : request.error;

        switch (request.responseCode)
        {
            case 400 when code == "LMS_OTP_NOT_REQUESTED":
                LastErrorMessage = "Please request an OTP first.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 401 when code == "LMS_OTP_INVALID":
                LastErrorMessage = "Invalid OTP. Please check the 6-digit code and try again.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 401 when code == "LMS_OTP_EXPIRED":
                LastErrorMessage = "OTP expired. Please request a new code.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 401:
                LastErrorMessage = "Invalid credentials or expired session. Please sign in again.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 403 when code == "ACCOUNT_SUSPENDED":
                LastErrorMessage = "Account suspended. Please contact support.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 403 when code == "LMS_ACCOUNT_INACTIVE":
                LastErrorMessage = "LMS Account is inactive or blocked. Contact support.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 403 when code == "LMS_SUBSCRIPTION_NOT_FOUND":
                LastErrorMessage = "No active eligible LMS course found. Purchase on LMS or register a Game account.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 404 when code == "ACCOUNT_NOT_FOUND":
                LastErrorMessage = "No account found. Please register a new account.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 404 when code == "LMS_ACCOUNT_NOT_FOUND":
                LastErrorMessage = "No LMS account found for this email.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "LMS_LOGIN_REQUIRED":
                LastErrorMessage = "User exists on LMS. Please use the LMS Email Login screen.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "GAME_LOGIN_REQUIRED":
                LastErrorMessage = "This account signs in through Game Login. Please use Game Login.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "GAME_ACCOUNT_EXISTS":
                LastErrorMessage = "Account already exists. Please use the Game Login screen.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "ACCOUNT_LINK_CONFLICT":
                LastErrorMessage = "Account link conflict. Please contact support.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 409 when code == "PURCHASE_REPORT_CONFLICT":
                LastErrorMessage = "This store purchase was already reported with different details.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 422:
                LastErrorMessage = message;
                Debug.LogError($"[AuthManager] Validation Error: {message}");
                break;
            case 429 when code == "LMS_OTP_RESEND_TOO_SOON":
                LastErrorMessage = LastRetryAfterSeconds > 0
                    ? $"Please wait {LastRetryAfterSeconds}s before resending OTP."
                    : "Please wait before requesting another OTP.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 429 when code == "LMS_OTP_ATTEMPTS_EXCEEDED":
                LastErrorMessage = "Too many wrong OTP attempts. Please request a new code.";
                Debug.LogWarning($"[AuthManager] {LastErrorMessage}");
                break;
            case 429:
                LastErrorMessage = LastRetryAfterSeconds > 0
                    ? $"Too many attempts. Please wait {LastRetryAfterSeconds}s and try again."
                    : "Too many attempts. Please wait a moment and try again.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 502:
                LastErrorMessage = "Could not deliver the OTP email. Please try again.";
                Debug.LogError($"[AuthManager] {LastErrorMessage} ({code})");
                break;
            case 503 when code == "LMS_UNAVAILABLE":
                LastErrorMessage = !string.IsNullOrEmpty(message)
                    ? message
                    : "LMS verification is currently unreachable. Please try again later.";
                Debug.LogWarning($"[AuthManager] 503 LMS_UNAVAILABLE | Raw: {rawBody}");
                break;
            case 503 when code == "LMS_PROFILE_REQUIRED":
                LastErrorMessage = "Upstream error: LMS did not return a valid profile.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            case 503 when code == "OTP_UNAVAILABLE":
                LastErrorMessage = "SMS/Email provider is currently down. Please retry later.";
                Debug.LogError($"[AuthManager] {LastErrorMessage}");
                break;
            default:
                LastErrorMessage = string.IsNullOrEmpty(message) ? "Network error. Please try again." : message;
                Debug.LogError($"[AuthManager] API Error {request.responseCode}: {code} - {message}");
                break;
        }
    }

    #endregion

    #region Gameplay, Password Reset & Profile Endpoints
>>>>>>> Stashed changes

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
<<<<<<< Updated upstream
                MarkCatalogueLevelCompleted(levelId, durationMs);
=======
>>>>>>> Stashed changes
                return true;
            }

            Debug.LogError($"[Network] Failed to submit run: {request.responseCode} | Server says: {request.downloadHandler.text}");
            return false;
        }
    }

    public async Task<string> RequestPasswordReset(string channel, string identifier)
    {
        LastErrorMessage = "";
        var payload = new ForgotPasswordPayload { channel = channel, identifier = identifier };
        string json = JsonUtility.ToJson(payload);

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/password/forgot", json))
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 202)
            {
                var response = JsonUtility.FromJson<ForgotPasswordResponse>(request.downloadHandler.text);
                return response?.reset_id;
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    public async Task<bool> ConfirmPasswordReset(string resetId, string otp, string password)
    {
        LastErrorMessage = "";
        var payload = new ResetPasswordPayload
        {
            otp = otp,
            password = password,
            password_confirmation = password
        };
        string json = JsonUtility.ToJson(payload);

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/password/{resetId}/reset", json))
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                ClearSavedSession();
                Debug.Log("[AuthManager] Password reset successfully!");
                return true;
            }

            HandleErrorResponse(request);
            return false;
        }
    }

    public async Task<string> ResendPasswordResetOtp(string resetId)
    {
        LastErrorMessage = "";
        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/auth/password/{resetId}/resend", "{}"))
        {
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 202)
            {
                var response = JsonUtility.FromJson<ForgotPasswordResponse>(request.downloadHandler.text);
                return response?.reset_id;
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    public async Task<PlayerProfileData> GetPlayerProfile()
    {
        LastErrorMessage = "";
        if (string.IsNullOrEmpty(CurrentBearerToken)) return null;

        using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/me", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                var response = JsonUtility.FromJson<PlayerProfileResponse>(request.downloadHandler.text);
                if (response?.data != null)
                {
                    CurrentProfilePictureUrl = response.data.profile_picture_url;
                    HasLoadedProfile = true;
                }
                return response?.data;
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    public async Task<string> UploadProfilePicture(byte[] imageBytes, string contentType = "image/jpeg")
    {
        LastErrorMessage = "";

        if (string.IsNullOrEmpty(CurrentBearerToken))
        {
            LastErrorMessage = "You must be logged in to upload a profile picture.";
            return null;
        }

        if (imageBytes == null || imageBytes.Length == 0)
        {
            LastErrorMessage = "Selected image is empty.";
            return null;
        }

        if (imageBytes.Length >= 10_000_000)
        {
            LastErrorMessage = "Image must be smaller than 10 MB.";
            return null;
        }

        using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/me/profile-picture", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(imageBytes);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Content-Type", contentType);

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                var response = JsonUtility.FromJson<PlayerProfileResponse>(request.downloadHandler.text);
                if (response?.data != null)
                {
                    CurrentProfilePictureUrl = response.data.profile_picture_url;
                    HasLoadedProfile = true;
                    Debug.Log($"[AuthManager] Profile picture uploaded: {CurrentProfilePictureUrl}");
                    return CurrentProfilePictureUrl;
                }
            }

            switch (request.responseCode)
            {
                case 413:
                    LastErrorMessage = "Image file is too large for the server.";
                    Debug.LogError($"[AuthManager] {LastErrorMessage}");
                    break;
                case 415:
                    LastErrorMessage = "Unsupported image format. Please use JPG or PNG.";
                    Debug.LogError($"[AuthManager] {LastErrorMessage}");
                    break;
                case 503:
                    LastErrorMessage = "Picture storage is temporarily unavailable. Please try again.";
                    Debug.LogError($"[AuthManager] {LastErrorMessage}");
                    break;
                default:
                    HandleErrorResponse(request);
                    break;
            }

            return null;
        }
    }

    public async Task<bool> UpdatePlayerGender(string gender)
    {
        LastErrorMessage = "";
        if (string.IsNullOrEmpty(CurrentBearerToken)) return false;

        string json = string.IsNullOrEmpty(gender) || gender.ToLower() == "null"
            ? "{\"gender\": null}"
            : $"{{\"gender\": \"{gender.ToLower()}\"}}";

        using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/me", "PATCH"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                Debug.Log("[AuthManager] Profile updated successfully.");
                return true;
            }

            HandleErrorResponse(request);
            return false;
        }
    }

    public async Task<PlayerStatsResponse> GetPlayerStats()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken)) return null;

        using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/me/stats", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                return JsonUtility.FromJson<PlayerStatsResponse>(request.downloadHandler.text);
            }

            Debug.LogError($"[AuthManager] Failed to fetch stats: {request.responseCode}");
            return null;
        }
    }

    public async Task<PlayerAccessData> GetMyAccess()
    {
        if (string.IsNullOrEmpty(CurrentBearerToken)) return null;

        using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/me/access", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                var response = JsonUtility.FromJson<PlayerAccessResponse>(request.downloadHandler.text);
                if (response?.access != null)
                {
                    CurrentAccess = response.access;
                    OnAccessRefreshed?.Invoke(CurrentAccess);
                }
                return response?.access;
            }

            Debug.LogError($"[AuthManager] Failed to fetch access: {request.responseCode}");
            return null;
        }
    }

    #endregion

<<<<<<< Updated upstream
    #region Plans, Store Purchases & Issue Reports

=======
>>>>>>> Stashed changes
    /// <summary>
    /// GET /plans - Fetches subscription plans, including plan_id UUIDs and store_products SKUs.
    /// </summary>
    public async Task<PlanData[]> GetPlans()
    {
        LastErrorMessage = "";
        if (string.IsNullOrEmpty(CurrentBearerToken)) return null;

        using (UnityWebRequest request = new UnityWebRequest($"{BASE_URL}/plans", "GET"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            if (request.responseCode == 200)
            {
                var response = JsonUtility.FromJson<PlansResponse>(request.downloadHandler.text);
                return response?.data;
            }

            HandleErrorResponse(request);
            return null;
        }
    }

    /// <summary>
    /// POST /store-purchases (Google Play)
    /// </summary>
    public Task<StorePurchaseReportResult> ReportGoogleStorePurchase(GoogleStorePurchasePayload payload)
    {
        string json = JsonUtility.ToJson(payload);
        return SendStorePurchaseReportAsync(json);
    }

    /// <summary>
    /// POST /store-purchases (Apple App Store)
    /// Omits original_transaction_id cleanly when null/empty so nullable validation never fails on "".
    /// </summary>
    public Task<StorePurchaseReportResult> ReportAppleStorePurchase(AppleStorePurchasePayload payload)
    {
        string json;
        if (string.IsNullOrWhiteSpace(payload.original_transaction_id))
        {
            var withoutOriginal = new AppleStorePurchaseNoOriginalPayload
            {
                platform = payload.platform,
                plan_id = payload.plan_id,
                product_id = payload.product_id,
                currency = payload.currency,
                localized_price = payload.localized_price,
                is_restore = payload.is_restore,
                transaction_id = payload.transaction_id
            };
            json = JsonUtility.ToJson(withoutOriginal);
        }
        else
        {
            json = JsonUtility.ToJson(payload);
        }

        return SendStorePurchaseReportAsync(json);
    }

    private async Task<StorePurchaseReportResult> SendStorePurchaseReportAsync(string json)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

        if (string.IsNullOrEmpty(CurrentBearerToken))
        {
            return new StorePurchaseReportResult { Status = StorePurchaseReportStatus.Unauthorized };
        }

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/store-purchases", json))
        {
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            long code = request.responseCode;

            if (code == 201 || code == 200)
            {
                var parsed = JsonUtility.FromJson<StorePurchaseReportResponse>(request.downloadHandler.text);
                return new StorePurchaseReportResult
                {
                    Status = code == 201
                        ? StorePurchaseReportStatus.Created
                        : StorePurchaseReportStatus.AlreadyRecorded,
                    Data = parsed?.data
                };
            }

            HandleErrorResponse(request);

            if (code == 401 || code == 403)
                return new StorePurchaseReportResult { Status = StorePurchaseReportStatus.Unauthorized };

            if (code == 409)
                return new StorePurchaseReportResult { Status = StorePurchaseReportStatus.Conflict };

            if (code == 422)
                return new StorePurchaseReportResult { Status = StorePurchaseReportStatus.ValidationFailed };

            if (code == 429)
            {
                return new StorePurchaseReportResult
                {
                    Status = StorePurchaseReportStatus.RateLimited,
                    RetryAfterSeconds = LastRetryAfterSeconds > 0 ? LastRetryAfterSeconds : 30
                };
            }

            // Network failure (code == 0) or 5xx -> caller should retry with the exact same reference
            return new StorePurchaseReportResult { Status = StorePurchaseReportStatus.TransientError };
        }
    }

    /// <summary>
    /// POST /issue-reports - Submits a plain-text bug or issue report (1-5000 chars) for the signed-in player.
    /// Does not auto-retry on 201 or transient errors; caller handles UI feedback and 429 Retry-After cooldown.
    /// </summary>
    public async Task<IssueReportResult> ReportIssue(string issueText)
    {
        LastErrorMessage = "";
        LastRetryAfterSeconds = 0;

        if (string.IsNullOrEmpty(CurrentBearerToken))
        {
            LastErrorMessage = "You must be signed in to report an issue.";
            return new IssueReportResult { Status = IssueReportStatus.Unauthorized };
        }

        string trimmed = issueText != null ? issueText.Trim() : "";
        if (string.IsNullOrEmpty(trimmed))
        {
            LastErrorMessage = "Please describe the issue before submitting.";
            return new IssueReportResult { Status = IssueReportStatus.ValidationFailed };
        }

        if (trimmed.Length > 5000)
        {
            LastErrorMessage = "Issue description cannot exceed 5000 characters.";
            return new IssueReportResult { Status = IssueReportStatus.ValidationFailed };
        }

        var payload = new IssueReportPayload { issue = trimmed };
        string json = JsonUtility.ToJson(payload);

        using (UnityWebRequest request = CreateRequest($"{BASE_URL}/issue-reports", json))
        {
            request.SetRequestHeader("Authorization", $"Bearer {CurrentBearerToken}");

            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();

            long code = request.responseCode;

            if (code == 201)
            {
                IssueReportResponse parsed = null;
                try
                {
                    parsed = JsonUtility.FromJson<IssueReportResponse>(request.downloadHandler.text);
                }
                catch
                {
                    // Still treat 201 as confirmed even if response body fails to parse
                }

                return new IssueReportResult
                {
                    Status = IssueReportStatus.Success,
                    Message = !string.IsNullOrEmpty(parsed?.message)
                        ? parsed.message
                        : "Your issue has been reported.",
                    Data = parsed?.data
                };
            }

            HandleErrorResponse(request);

            if (code == 401)
                return new IssueReportResult { Status = IssueReportStatus.Unauthorized };

            if (code == 403)
                return new IssueReportResult { Status = IssueReportStatus.Forbidden };

            if (code == 422)
                return new IssueReportResult { Status = IssueReportStatus.ValidationFailed };

            if (code == 429)
            {
                return new IssueReportResult
                {
                    Status = IssueReportStatus.RateLimited,
                    RetryAfterSeconds = LastRetryAfterSeconds > 0 ? LastRetryAfterSeconds : 60
                };
            }

            return new IssueReportResult { Status = IssueReportStatus.NetworkError };
        }
    }

<<<<<<< Updated upstream
    #endregion

=======
>>>>>>> Stashed changes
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
        public string expires_at;
        public PlayerProfileData player;
        public PlayerAccessData access;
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
<<<<<<< Updated upstream
    }

    [Serializable]
    public class CatalogueResponse
    {
        public bool can_play_paid_levels;
        public CatalogueCategory[] categories;
    }

    [Serializable]
    public class CatalogueCategory
    {
        public string code;
        public string name;
        public string description;
        public CatalogueCategoryStats stats;
        public CatalogueDifficulty[] difficulties;
    }

    [Serializable]
    public class CatalogueCategoryStats
    {
        public int levels_cleared;
        public int best_duration_ms;
        public int total_duration_ms;
        public FurthestLevel furthest;
    }

    [Serializable]
    public class CatalogueDifficulty
    {
        public string difficulty;
        public CatalogueLevel[] levels;
    }

    [Serializable]
    public class CatalogueLevel
    {
        public string id;
        public int number;
        public bool is_free;
        public bool locked;
        public bool completed;
        public int best_duration_ms;
=======
>>>>>>> Stashed changes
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
        public string profile_picture_url;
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

    [Serializable]
    private struct ForgotPasswordPayload
    {
        public string channel;
        public string identifier;
    }

    [Serializable]
    private struct ResetPasswordPayload
    {
        public string otp;
        public string password;
        public string password_confirmation;
    }

    [Serializable]
    private class ForgotPasswordResponse
    {
        public string reset_id;
        public string message;
    }

    [Serializable]
    public class PlayerProfileResponse
    {
        public PlayerProfileData data;
    }

    [Serializable]
    public class PlayerProfileData
    {
        public string id;
        public string name;
        public string email;
        public string mobile;
        public string source;
        public string status;
        public string gender;
        public bool lms_linked;
        public string registered_at;
        public string created_at;
        public string profile_picture_url;
    }

    [Serializable]
    public class PlayerStatsResponse
    {
        public StatsCategory[] categories;
        public StatsTotals totals;
    }

    [Serializable]
    public class StatsCategory
    {
        public string code;
        public string name;
        public int levels_cleared;
        public int best_duration_ms;
        public int total_duration_ms;
        public string rank;
        public FurthestLevel furthest;
    }

    [Serializable]
    public class FurthestLevel
    {
        public string difficulty;
        public int number;
    }

    [Serializable]
    public class StatsTotals
    {
        public int levels_cleared;
        public int best_duration_ms;
    }

    [Serializable]
    public class PlayerAccessResponse
    {
        public PlayerAccessData access;
    }

    [Serializable]
    public class PlayerAccessData
    {
        public string state;
        public bool can_play_paid_levels;
        public string valid_until;
        public string source;
        public string plan_name;
        public string[] sources;
    }

    [Serializable]
    private struct LmsOtpSendPayload
    {
        public string identifier;
    }

    [Serializable]
    private struct LmsLoginPayload
    {
        public string identifier;
        public string otp;
    }

    [Serializable]
    public class LmsOtpSendResponse
    {
        public bool otp_sent;
        public string[] channels;
        public LmsOtpSentTo sent_to;
        public int expires_in_seconds;
        public int resend_after_seconds;
        public string message;
    }

    [Serializable]
    public class LmsOtpSentTo
    {
        public string email;
        public string phone;
    }

    public enum StorePurchaseReportStatus
    {
        Created,          // 201
        AlreadyRecorded,  // 200
        Conflict,         // 409 PURCHASE_REPORT_CONFLICT
        ValidationFailed, // 422
        Unauthorized,     // 401 / 403
        RateLimited,      // 429 (honor RetryAfterSeconds)
        TransientError    // Network error / 5xx (retry with same reference)
    }

    public class StorePurchaseReportResult
    {
        public StorePurchaseReportStatus Status;
        public StorePurchaseReportData Data;
        public int RetryAfterSeconds;
    }

    [Serializable]
    public class PlansResponse
    {
        public PlanData[] data;
    }

    [Serializable]
    public class PlanData
    {
        public string id;
        public string name;
        public string description;
        public string[] benefits;
        public string icon;
        public int price;
        public int discount_price;
        public int payable;
        public string currency;
        public PlanDuration duration;
        public PlanStoreProducts store_products;
        public bool available;
        public string reason;
    }

    [Serializable]
    public class PlanDuration
    {
        public int value;
        public string unit;
    }

    [Serializable]
    public class PlanStoreProducts
    {
        public string google;
        public string apple;
    }

    [Serializable]
    public class GoogleStorePurchasePayload
    {
        public string platform = "google";
        public string plan_id;
        public string product_id;
        public string currency;
        public double localized_price;
        public bool is_restore;
        public string order_id;
        public string package_name;
    }

    [Serializable]
    public class AppleStorePurchasePayload
    {
        public string platform = "apple";
        public string plan_id;
        public string product_id;
        public string currency;
        public double localized_price;
        public bool is_restore;
        public string transaction_id;
        public string original_transaction_id;
    }

    [Serializable]
    private class AppleStorePurchaseNoOriginalPayload
    {
        public string platform = "apple";
        public string plan_id;
        public string product_id;
        public string currency;
        public double localized_price;
        public bool is_restore;
        public string transaction_id;
    }

    [Serializable]
    public class StorePurchaseReportResponse
    {
        public StorePurchaseReportData data;
    }

    [Serializable]
    public class StorePurchaseReportData
    {
        public string id;
        public string status;
        public bool verified;
    }

    public enum IssueReportStatus
    {
        Success,          // 201
        Unauthorized,     // 401
        Forbidden,        // 403
        ValidationFailed, // 422
        RateLimited,      // 429 (honor RetryAfterSeconds)
        NetworkError      // Offline / 5xx
    }

    public class IssueReportResult
    {
        public IssueReportStatus Status;
        public string Message;
        public IssueReportData Data;
        public int RetryAfterSeconds;
    }

    [Serializable]
    private struct IssueReportPayload
    {
        public string issue;
    }

    [Serializable]
    public class IssueReportResponse
    {
        public string message;
        public IssueReportData data;
    }

    [Serializable]
    public class IssueReportData
    {
        public string id;
        public string issue;
        public string created_at;
    }
}