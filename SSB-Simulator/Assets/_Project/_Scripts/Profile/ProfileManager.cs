using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

public class ProfileManager : MonoBehaviour
{
    public static ProfileManager Instance { get; private set; }
    private const string BaseUrl = "https://gameapi.veerashrayaacademy.com/api/v1";

    [Serializable] public class ProfileData
    {
        public string name, full_name, email, mobile, phone, phone_number, gender, avatar_url, profile_photo_url;
    }
    [Serializable] private class ProfileUpdateRequest { public string name; public string gender; }
    [Serializable] private class ProfileResponse { public ProfileData data; public ProfileData user; public string message; }

    public string PlayerName { get; private set; } = "";
    public string PlayerEmail { get; private set; } = "";
    public string PlayerMobile { get; private set; } = "";
    public string PlayerGender { get; private set; } = "";
    public string AvatarUrl { get; private set; } = "";
    public bool IsBusy { get; private set; }

    [Header("Scene Navigation")]
    [SerializeField] private string mainMenuSceneName = "HomeScreen";

    private string Token
    {
        get
        {
            string token = AuthManager.Instance != null ? AuthManager.Instance.CurrentBearerToken : "";
            if (string.IsNullOrWhiteSpace(token)) token = PlayerPrefs.GetString("auth_token", "");
            return token;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        LoadCachedProfile();
    }

    private void LoadCachedProfile()
    {
        PlayerName = PlayerPrefs.GetString("profile_name", "");
        PlayerEmail = PlayerPrefs.GetString("profile_email", "");
        PlayerMobile = PlayerPrefs.GetString("profile_mobile", "");
        PlayerGender = PlayerPrefs.GetString("profile_gender", "");
        AvatarUrl = PlayerPrefs.GetString("profile_avatar_url", "");
    }

    public void LoadProfileFromServer(Action<bool, string> onComplete = null)
    {
        if (IsBusy)
        {
            // Do not leave the UI waiting if another request is already running.
            onComplete?.Invoke(false, "Profile request is already running. Showing saved details.");
            return;
        }

        IsBusy = true;
        StartCoroutine(LoadProfileCoroutine(onComplete));
    }

    private IEnumerator LoadProfileCoroutine(Action<bool, string> onComplete)
    {
        string token = Token;
        if (string.IsNullOrWhiteSpace(token))
        {
            IsBusy = false;
            LoadCachedProfile();
            onComplete?.Invoke(false, "Login token nahi mila. Showing saved details.");
            yield break;
        }

        string profileUrl = BaseUrl + "/me";
        Debug.Log("[ProfileManager] Starting GET /me. Token present: " + (!string.IsNullOrWhiteSpace(token)));

        using (UnityWebRequest request = UnityWebRequest.Get(profileUrl))
        {
            request.timeout = 20;
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.SetRequestHeader("Accept", "application/json");

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();
            float elapsed = 0f;
            while (!operation.isDone && elapsed < 22f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!operation.isDone)
            {
                Debug.LogError("[ProfileManager] GET /me exceeded 22 seconds. Aborting request.");
                request.Abort();
                IsBusy = false;
                LoadCachedProfile();
                onComplete?.Invoke(false, "Profile request timed out. Check network/server and API endpoint.");
                yield break;
            }

            IsBusy = false;
            Debug.Log("[ProfileManager] GET /me completed. HTTP: " + request.responseCode +
                      ", Result: " + request.result + ", Error: " + request.error);

            if (request.result != UnityWebRequest.Result.Success || request.responseCode < 200 || request.responseCode >= 300)
            {
                string detail = request.responseCode == 0
                    ? request.error + " (HTTP response nahi mila; connection/TLS/server check karein)"
                    : "HTTP " + request.responseCode + ": " + request.downloadHandler.text;
                Debug.LogError("[ProfileManager] GET /me failed: " + detail);
                LoadCachedProfile();
                onComplete?.Invoke(false, detail);
                yield break;
            }

            try
            {
                ProfileResponse response = JsonUtility.FromJson<ProfileResponse>(request.downloadHandler.text);
                ProfileData p = response != null ? (response.data != null ? response.data : response.user) : null;
                if (p == null) throw new Exception("Response mein data/user object nahi mila.");

                PlayerName = !string.IsNullOrWhiteSpace(p.name) ? p.name : p.full_name;
                PlayerEmail = p.email ?? "";
                PlayerMobile = !string.IsNullOrWhiteSpace(p.mobile) ? p.mobile :
                    (!string.IsNullOrWhiteSpace(p.phone) ? p.phone : (p.phone_number ?? ""));
                PlayerGender = p.gender ?? "";
                AvatarUrl = !string.IsNullOrWhiteSpace(p.avatar_url) ? p.avatar_url : (p.profile_photo_url ?? "");
                SaveCachedProfile();
                onComplete?.Invoke(true, "Profile loaded.");
            }
            catch (Exception e)
            {
                Debug.LogError("[ProfileManager] Profile parse error: " + e.Message + "\nResponse: " + request.downloadHandler.text);
                LoadCachedProfile();
                onComplete?.Invoke(false, "Profile response parse nahi hua: " + e.Message);
            }
        }
    }

    public void UpdateProfileOnServer(string playerName, string playerGender, Action<bool, string> onComplete)
    {
        if (IsBusy) { onComplete?.Invoke(false, "Request already in progress."); return; }
        if (string.IsNullOrWhiteSpace(playerName)) { onComplete?.Invoke(false, "Name khali nahi ho sakta."); return; }
        StartCoroutine(UpdateProfileCoroutine(playerName.Trim(), playerGender, onComplete));
    }

    private IEnumerator UpdateProfileCoroutine(string playerName, string playerGender, Action<bool, string> onComplete)
    {
        string token = Token;
        if (string.IsNullOrWhiteSpace(token)) { onComplete?.Invoke(false, "Login token nahi mila."); yield break; }

        string normalizedGender = (playerGender ?? "").Trim().ToLowerInvariant();
        if (normalizedGender != "male" && normalizedGender != "female" && normalizedGender != "other")
        { onComplete?.Invoke(false, "Please select a valid gender."); yield break; }

        IsBusy = true;
        ProfileUpdateRequest payload = new ProfileUpdateRequest { name = playerName, gender = normalizedGender };
        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

        using (UnityWebRequest request = new UnityWebRequest(BaseUrl + "/me", "PATCH"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 20;
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            yield return request.SendWebRequest();
            IsBusy = false;

            if (request.result != UnityWebRequest.Result.Success || request.responseCode < 200 || request.responseCode >= 300)
            {
                string detail = request.responseCode == 0 ? request.error : "HTTP " + request.responseCode + ": " + request.downloadHandler.text;
                Debug.LogError("[ProfileManager] PATCH /me failed: " + detail);
                onComplete?.Invoke(false, detail);
                yield break;
            }

            PlayerName = playerName;
            PlayerGender = normalizedGender;
            SaveCachedProfile();
            onComplete?.Invoke(true, "Profile server par update ho gaya.");
        }
    }

    private void SaveCachedProfile()
    {
        PlayerPrefs.SetString("profile_name", PlayerName ?? "");
        PlayerPrefs.SetString("profile_email", PlayerEmail ?? "");
        PlayerPrefs.SetString("profile_mobile", PlayerMobile ?? "");
        PlayerPrefs.SetString("profile_gender", PlayerGender ?? "");
        PlayerPrefs.SetString("profile_avatar_url", AvatarUrl ?? "");
        PlayerPrefs.Save();
    }

    public string CurrentIdentifier
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(PlayerEmail)) return PlayerEmail;
            if (!string.IsNullOrWhiteSpace(PlayerMobile)) return PlayerMobile;
            return PlayerPrefs.GetString("auth_identifier", "");
        }
    }
    public string LoadedName => PlayerName;
    public string LoadedEmail => PlayerEmail;
    public string LoadedMobile => PlayerMobile;

    public string GetProfileValue(string key)
    {
        switch ((key ?? "").ToLowerInvariant())
        {
            case "name": return PlayerName ?? "";
            case "email": return PlayerEmail ?? "";
            case "mobile":
            case "phone": return PlayerMobile ?? "";
            case "gender": return PlayerGender ?? "";
            case "device": return PlayerPrefs.GetString("profile_device", "");
            default: return PlayerPrefs.GetString(key ?? "", "");
        }
    }

    public void SaveProfile(string name, string email, string mobile, string gender, string device)
    {
        PlayerName = name ?? ""; PlayerEmail = email ?? ""; PlayerMobile = mobile ?? ""; PlayerGender = gender ?? "";
        PlayerPrefs.SetString("profile_name", PlayerName);
        PlayerPrefs.SetString("profile_email", PlayerEmail);
        PlayerPrefs.SetString("profile_mobile", PlayerMobile);
        PlayerPrefs.SetString("profile_gender", PlayerGender);
        PlayerPrefs.SetString("profile_device", device ?? "");
        PlayerPrefs.Save();
    }

    public void SaveAvatarPath(string path)
    {
        PlayerPrefs.SetString("profile_avatar_" + CurrentIdentifier, path ?? "");
        PlayerPrefs.SetString("profile_avatar_path", path ?? "");
        PlayerPrefs.Save();
    }
    public string GetAvatarPath() => PlayerPrefs.GetString("profile_avatar_" + CurrentIdentifier, PlayerPrefs.GetString("profile_avatar_path", ""));

//    public void ReturnToMainMenu()
// {
//     if (string.IsNullOrWhiteSpace(mainMenuSceneName))
//         mainMenuSceneName = "HomeScreen";

//     // Already on the main menu? Do not load it again.
//     Scene currentScene = SceneManager.GetActiveScene();

//     if (currentScene.name == mainMenuSceneName)
//     {
//         Debug.Log("[ProfileManager] Already on HomeScreen. Skipping reload.");
//         return;
//     }

//     if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
//     {
//         Debug.LogError(
//             $"[ProfileManager] Scene '{mainMenuSceneName}' is missing from Build Settings."
//         );
//         return;
//     }

//     Debug.Log($"[ProfileManager] Loading main menu: {mainMenuSceneName}");

//     SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
// }
}
