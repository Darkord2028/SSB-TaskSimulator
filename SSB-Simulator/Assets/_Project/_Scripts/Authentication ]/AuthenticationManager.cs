
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AuthenticationManager : MonoBehaviour
{
    private const string BaseUrl =
        "https://gameapi.veerashrayaacademy.com/api/v1";

    private const string TokenKey = "SSB_AUTH_TOKEN";

    [Header("Login UI")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private TMP_Text statusText;

    [Header("Next Scene")]
    [SerializeField] private string nextSceneName = "HomeScreen";
    [SerializeField] private bool loadNextSceneAfterLogin = false;

    private bool isLoggingIn;

    // Login API request body
    [Serializable]
    private class LoginRequest
    {
        public string identifier;
        public string password;
    }

    // Successful login response
    [Serializable]
    private class LoginResponse
    {
        public PlayerData player;
        public string token_type;
        public string token;
        public string expires_at;
    }

    // Player information
    [Serializable]
    private class PlayerData
    {
        public string id;
        public string name;
        public string email;
        public string mobile;
        public string source;
        public string status;
        public bool lms_linked;
        public bool has_game_password;
    }

    // Error response
    [Serializable]
    private class ApiError
    {
        public string code;
        public string message;
    }

    private void Start()
    {
        if (loginButton != null)
        {
            loginButton.onClick.AddListener(OnLoginButtonClicked);
        }

        SetStatus("Enter your email and password.");
    }

    private void OnDestroy()
    {
        if (loginButton != null)
        {
            loginButton.onClick.RemoveListener(OnLoginButtonClicked);
        }
    }

    public void OnLoginButtonClicked()
    {
        if (isLoggingIn)
            return;

        if (emailInput == null || passwordInput == null)
        {
            SetStatus("Login UI references are missing.");
            Debug.LogError(
                "Assign Email Input and Password Input in LoginManager Inspector."
            );
            return;
        }

       string identifier = NormalizeIdentifier(emailInput.text);
        string password = passwordInput.text;

        if (string.IsNullOrWhiteSpace(identifier))
        {
            SetStatus("Please enter your email or mobile number.");
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            SetStatus("Please enter your password.");
            return;
        }

        StartCoroutine(LoginRequestCoroutine(identifier, password));
    }
private string NormalizeIdentifier(string input)
{
    input = input.Trim();

    // Email ko as-is rehne do.
    if (input.Contains("@"))
        return input;

    // Phone number se spaces aur common separators hatao.
    string phone = input
        .Replace(" ", "")
        .Replace("-", "")
        .Replace("(", "")
        .Replace(")", "");

    // Agar number mein country code nahi hai,
    // toh India ka +91 add karo.
    if (phone.StartsWith("+"))
        return phone;

    if (phone.StartsWith("91") && phone.Length == 12)
        return "+" + phone;

    if (phone.Length == 10)
        return "+91" + phone;

    // Unexpected format ko silently modify mat karo.
    return phone;
}
    private IEnumerator LoginRequestCoroutine(
        string identifier,
        string password)
    {
        isLoggingIn = true;

        if (loginButton != null)
            loginButton.interactable = false;

        SetStatus("Signing in...");

        LoginRequest requestData = new LoginRequest
        {
            identifier = identifier,
            password = password
        };

        string json = JsonUtility.ToJson(requestData);

        byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(
            BaseUrl + "/auth/login", "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 20;

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.SetRequestHeader(
                "Accept", "application/json");

            yield return request.SendWebRequest();

            long responseCode = request.responseCode;
            string responseBody = request.downloadHandler.text;

            Debug.Log("Login HTTP Status: " + responseCode);

            if (request.result != UnityWebRequest.Result.Success)
            {
                HandleLoginError(responseCode, responseBody);

                FinishLoginRequest();
                yield break;
            }

            LoginResponse response = null;

            try
            {
                response = JsonUtility.FromJson<LoginResponse>(
                    responseBody
                );
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "Could not parse login response: " + exception.Message
                );
            }

            if (response == null ||
                string.IsNullOrWhiteSpace(response.token))
            {
                Debug.LogError("Unexpected login response: " + responseBody);

                SetStatus("Login response was invalid. Please try again.");

                FinishLoginRequest();
                yield break;
            }

            // Save the token locally.
            PlayerPrefs.SetString(TokenKey, response.token);
            PlayerPrefs.Save();

            Debug.Log("Login successful.");
            Debug.Log("Player ID: " + response.player?.id);
            Debug.Log("Player Email: " + response.player?.email);

            SetStatus("Login successful! Checking player profile...");

            // Verify that the token works with the protected profile API.
            yield return StartCoroutine(
                VerifyPlayerProfileCoroutine()
            );

            if (loadNextSceneAfterLogin)
            {
                if (UnityEngine.SceneManagement.SceneUtility
                    .GetBuildIndexByScenePath(nextSceneName) >= 0)
                {
                    UnityEngine.SceneManagement.SceneManager
                        .LoadScene(nextSceneName);
                }
                else
                {
                    Debug.LogWarning(
                        "Check the next scene name and add it to Build Profiles."
                    );

                    SetStatus(
                        "Login successful, but the next scene is not configured."
                    );
                }
            }
            else
            {
                SetStatus("Login successful! You are signed in.");
            }
        }

        FinishLoginRequest();
    }

    private IEnumerator VerifyPlayerProfileCoroutine()
    {
        string token = PlayerPrefs.GetString(TokenKey, "");

        if (string.IsNullOrWhiteSpace(token))
        {
            SetStatus("Login token was not found.");
            yield break;
        }

        using (UnityWebRequest request = UnityWebRequest.Get(
            BaseUrl + "/me"))
        {
            request.timeout = 20;

            request.SetRequestHeader(
                "Authorization", "Bearer " + token);

            request.SetRequestHeader(
                "Accept", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("Player profile verified successfully.");
                Debug.Log("Profile response: " +
                          request.downloadHandler.text);
            }
            else
            {
                Debug.LogError(
                    "Profile request failed. HTTP: " +
                    request.responseCode +
                    " | Response: " +
                    request.downloadHandler.text
                );

                if (request.responseCode == 401)
                {
                    PlayerPrefs.DeleteKey(TokenKey);
                    PlayerPrefs.Save();

                    SetStatus(
                        "Session expired. Please sign in again."
                    );

                    yield break;
                }

                SetStatus(
                    "Login returned a token, but profile verification failed. Check Console."
                );
            }
        }
    }

    private void HandleLoginError(long statusCode, string responseBody)
    {
        ApiError error = null;

        try
        {
            error = JsonUtility.FromJson<ApiError>(responseBody);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "Could not parse API error: " + exception.Message
            );
        }

        string code = error != null ? error.code : "";

        Debug.LogWarning(
            "Login failed. HTTP: " + statusCode +
            " | Code: " + code +
            " | Response: " + responseBody
        );

        switch (code)
        {
            case "INVALID_CREDENTIALS":
                SetStatus("Incorrect email/mobile or password.");
                break;

            case "ACCOUNT_NOT_FOUND":
                SetStatus(
                    "No game account found. Please register first."
                );
                break;

            case "LMS_LOGIN_REQUIRED":
                SetStatus(
                    "This account uses LMS login. Use the LMS login option."
                );
                break;

            case "ACCOUNT_SUSPENDED":
                SetStatus(
                    "This account is suspended. Please contact support."
                );
                break;

            case "VERIFICATION_REQUIRED":
                SetStatus(
                    "Please complete your account verification."
                );
                break;

            case "LMS_UNAVAILABLE":
                SetStatus(
                    "LMS login is temporarily unavailable."
                );
                break;

            default:
                if (statusCode == 429)
                {
                    SetStatus(
                        "Too many login attempts. Please wait and try again."
                    );
                }
                else if (statusCode == 0)
                {
                    SetStatus(
                        "Unable to connect. Check your internet connection."
                    );
                }
                else
                {
                    SetStatus(
                        "Login failed (HTTP " + statusCode +
                        "). Check the Console for details."
                    );
                }

                break;
        }
    }

    private void FinishLoginRequest()
    {
        isLoggingIn = false;

        if (loginButton != null)
            loginButton.interactable = true;
    }

    private void SetStatus(string message)
    {
        Debug.Log("[LoginManager] " + message);

        if (statusText != null)
            statusText.text = message;
    }

    // Can be called by other scripts when the player logs out.
    public void LogoutLocally()
    {
        PlayerPrefs.DeleteKey(TokenKey);
        PlayerPrefs.Save();

        SetStatus("Signed out.");
    }

    // Other authenticated API scripts can retrieve the saved token.
    public static string GetAuthToken()
    {
        return PlayerPrefs.GetString(TokenKey, "");
    }
}