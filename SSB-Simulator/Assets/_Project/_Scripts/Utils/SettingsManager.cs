using SSB; // Added for AuthManager, SaveManager, and GameContext
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SettingsManager : MonoBehaviour
{
    [Header("Audio Mixer Configuration")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private string masterVolumeParam = "MasterVolume";
    [SerializeField] private string musicVolumeParam = "MusicVolume";
    [SerializeField] private string sfxVolumeParam = "SFXVolume";

    [Header("Master Volume")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Text masterVolumeText;

    [Header("Music Toggle Buttons")]
    [SerializeField] private Button musicOnButton;
    [SerializeField] private Button musicOffButton;

    [Header("SFX Toggle Buttons")]
    [SerializeField] private Button sfxOnButton;
    [SerializeField] private Button sfxOffButton;

    [Header("Log out")]
    [SerializeField] private Button logOutButton;
    [Tooltip("The exact name of your Login/Auth scene to load after logging out.")]
    [SerializeField] private string authSceneName = "AuthScene"; // Make sure this matches your login scene name!

    [Header("External Links")]
    [SerializeField] private Button linkButton1;
    [SerializeField] private string url1 = "https://example.com/terms";

    [SerializeField] private Button linkButton2;
    [SerializeField] private string url2 = "https://example.com/privacy";

    [SerializeField] private Button linkButton3;
    [SerializeField] private string url3 = "https://example.com/support";

    // PlayerPrefs Keys
    private const string MasterVolKey = "Settings_MasterVolume";
    private const string MusicStateKey = "Settings_MusicState";
    private const string SfxStateKey = "Settings_SFXState";

    private const float MutedDecibels = -80f;
    private const float DefaultDecibels = 0f;

    private void Start()
    {
        InitializeListeners();
        LoadSettings();
    }

    private void InitializeListeners()
    {
        // Slider Listener
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        // Music Buttons
        if (musicOnButton != null)
            musicOnButton.onClick.AddListener(() => SetMusicState(false));

        if (musicOffButton != null)
            musicOffButton.onClick.AddListener(() => SetMusicState(true));

        // SFX Buttons
        if (sfxOnButton != null)
            sfxOnButton.onClick.AddListener(() => SetSfxState(false));

        if (sfxOffButton != null)
            sfxOffButton.onClick.AddListener(() => SetSfxState(true));

        // Web Link Buttons
        if (linkButton1 != null)
            linkButton1.onClick.AddListener(() => OpenURL(url1));

        if (linkButton2 != null)
            linkButton2.onClick.AddListener(() => OpenURL(url2));

        if (linkButton3 != null)
            linkButton3.onClick.AddListener(() => OpenURL(url3));

        // Logout Button
        if (logOutButton != null)
            logOutButton.onClick.AddListener(OnLogoutClicked);
    }

    #region Master Volume

    public void SetMasterVolume(float linearValue)
    {
        linearValue = Mathf.Clamp(linearValue, 0.0001f, 1f);

        // Convert linear 0.0001 - 1.0 slider scale to decibels (-80 dB to 0 dB)
        float decibels = Mathf.Log10(linearValue) * 20f;
        audioMixer.SetFloat(masterVolumeParam, decibels);

        PlayerPrefs.SetFloat(MasterVolKey, linearValue);

        // Calculate and display the percentage
        if (masterVolumeText != null)
        {
            int percent = Mathf.RoundToInt(linearValue * 100f);

            // If the slider is at absolute minimum (0.0001), force it to show 0%
            if (linearValue <= 0.0001f) percent = 0;

            masterVolumeText.text = $"{percent}%";
        }
    }

    public float GetMasterVolume()
    {
        if (audioMixer.GetFloat(masterVolumeParam, out float decibels))
        {
            // Inverse conversion from dB back to linear 0-1
            return Mathf.Pow(10f, decibels / 20f);
        }

        return 1f;
    }

    #endregion

    #region Music & SFX Toggles

    public void SetMusicState(bool isEnabled)
    {
        float targetDb = isEnabled ? DefaultDecibels : MutedDecibels;
        audioMixer.SetFloat(musicVolumeParam, targetDb);

        PlayerPrefs.SetInt(MusicStateKey, isEnabled ? 1 : 0);
        UpdateToggleButtonVisuals(musicOnButton, musicOffButton, isEnabled);
    }

    public void SetSfxState(bool isEnabled)
    {
        float targetDb = isEnabled ? DefaultDecibels : MutedDecibels;
        audioMixer.SetFloat(sfxVolumeParam, targetDb);

        PlayerPrefs.SetInt(SfxStateKey, isEnabled ? 1 : 0);
        UpdateToggleButtonVisuals(sfxOnButton, sfxOffButton, isEnabled);
    }

    private void UpdateToggleButtonVisuals(Button onButton, Button offButton, bool isOn)
    {
        if (onButton != null)
        {
            onButton.gameObject.SetActive(isOn);
        }

        if (offButton != null)
        {
            offButton.gameObject.SetActive(!isOn);
        }
    }

    #endregion

    #region Link Opener

    public void OpenURL(string url)
    {
        if (!string.IsNullOrEmpty(url))
        {
            Application.OpenURL(url);
        }
        else
        {
            Debug.LogWarning("[SettingsManager] Target URL is empty or null.");
        }
    }

    #endregion

    #region Logout

    private async void OnLogoutClicked()
    {
        if (logOutButton != null) logOutButton.interactable = false;

        Debug.Log("[SettingsManager] Logging out...");

        // 1. Tell the backend to revoke the token
        if (AuthManager.Instance != null)
        {
            await AuthManager.Instance.Logout();
        }

        // 2. Clear saved auto-login credentials (Matches keys in AuthUIManager)
        PlayerPrefs.DeleteKey("Game_Auth_ID");
        PlayerPrefs.DeleteKey("Game_Auth_Pass");
        PlayerPrefs.SetInt("Game_Auth_Remember", 0);

        PlayerPrefs.DeleteKey("LMS_Auth_ID");
        PlayerPrefs.DeleteKey("LMS_Auth_Pass");
        PlayerPrefs.SetInt("LMS_Auth_Remember", 0);

        PlayerPrefs.Save();

        // 3. Wipe the local SaveManager data so a new user doesn't inherit progress
        if (SaveManager.Instance != null)
        {
            SaveManager.Instance.DeleteSaveData();
            ProfilePictureCache.ClearCache();
        }

        // 4. Load the Authentication/Login Scene
        if (GameContext.Instance != null)
        {
            GameContext.Instance.SceneLoader.LoadScene(authSceneName);
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(authSceneName);
        }
    }

    #endregion

    #region Persistence

    private void LoadSettings()
    {
        // Load Master Volume
        float savedMasterVol = PlayerPrefs.GetFloat(MasterVolKey, 1f);
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.minValue = 0.0001f;
            masterVolumeSlider.maxValue = 1f;
            masterVolumeSlider.value = savedMasterVol;
        }
        SetMasterVolume(savedMasterVol);

        // Load Music State (Default: 1 = ON)
        bool savedMusicState = PlayerPrefs.GetInt(MusicStateKey, 1) == 1;
        SetMusicState(savedMusicState);

        // Load SFX State (Default: 1 = ON)
        bool savedSfxState = PlayerPrefs.GetInt(SfxStateKey, 1) == 1;
        SetSfxState(savedSfxState);
    }

    #endregion
}