using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class profileUIManager : MonoBehaviour
{
    [Header("Profile Service")]
    [SerializeField] private ProfileManager profileManager;

    [Header("Name")]
    [SerializeField] private TMP_Text nameDisplayText;
    [SerializeField] private TMP_InputField nameInput;
    [Header("Email")]
    [SerializeField] private TMP_Text emailText;
    [SerializeField] private TMP_InputField emailInput;
    [Header("Mobile")]
    [SerializeField] private TMP_Text mobileText;
    [SerializeField] private TMP_InputField mobileInput;
    [Header("Gender")]
    [SerializeField] private TMP_Text genderDisplayText;
    [SerializeField] private TMP_Dropdown genderDropdown;
    [Header("Device (optional)")]
    [SerializeField] private TMP_Text deviceDisplayText;
    [SerializeField] private TMP_Dropdown deviceDropdown;
    [Header("Profile Photo (optional)")]
    [SerializeField] private RawImage profilePhotoPreview;
    [SerializeField] private Button choosePhotoButton;
    [SerializeField] private Texture2D defaultMaleProfilePhoto;
    [SerializeField] private Texture2D defaultFemaleProfilePhoto;
    [Header("Buttons")]
    [SerializeField] private Button editProfileButton;
    [SerializeField] private Button saveProfileButton;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button mainMenuButton;
    [Header("Status (optional)")]
    [SerializeField] private TMP_Text statusText;

    private bool isLoading;
    private bool isEditing;
    private int profileLoadRequestId;
    private string originalName, originalEmail, originalMobile, originalGender, originalDevice, originalAvatarPath;
    private Texture originalPhotoTexture;

    private void OnEnable()
    {
        // OnEnable also runs when returning to this scene/panel. Do not add duplicate listeners.
        if (profileManager == null) profileManager = ProfileManager.Instance;
        ConfigureDropdowns();
        AddButtonListeners();
        if (genderDropdown != null)
        {
            genderDropdown.onValueChanged.RemoveListener(OnGenderChanged);
            genderDropdown.onValueChanged.AddListener(OnGenderChanged);
        }
        if (profileManager == null)
        {
            SetStatus("ProfileManager missing. Add ProfileManager to the scene.");
            return;
        }

        int requestId = ++profileLoadRequestId;
        isLoading = true;
        SetStatus("Loading saved profile from server...");
        // Populate cached PlayerPrefs data immediately, so the UI is not blank while the API responds.
        PopulateFields();
        LoadSavedPhoto();
        SetEditMode(false);

        // Safety fallback: if a callback never arrives, release the UI from loading state.
        StartCoroutine(ProfileLoadWatchdog(requestId, 25f));

        profileManager.LoadProfileFromServer((success, message) =>
        {
            // Ignore callbacks from an older request or after this UI object was disabled/destroyed.
            if (this == null || requestId != profileLoadRequestId) return;

            isLoading = false;
            PopulateFields();
            LoadSavedPhoto();

            if (success)
            {
                SetStatus("Profile loaded.");
            }
            else
            {
                Debug.LogWarning("[ProfileUI] Profile load failed: " + message);
                SetStatus("Showing saved details. " + message);
            }
        });
    }

    private System.Collections.IEnumerator ProfileLoadWatchdog(int requestId, float timeoutSeconds)
    {
        yield return new WaitForSecondsRealtime(timeoutSeconds);

        if (this == null || requestId != profileLoadRequestId || !isLoading)
            yield break;

        isLoading = false;
        PopulateFields();
        LoadSavedPhoto();
        SetStatus("Profile request timed out. Showing saved details; you can still use Edit Profile.");
        Debug.LogWarning("[ProfileUI] Profile loading watchdog released the UI.");
    }

    private void OnDisable()
    {
        // Invalidate callbacks from a previous activation of this panel.
        profileLoadRequestId++;

        if (genderDropdown != null) genderDropdown.onValueChanged.RemoveListener(OnGenderChanged);
        RemoveButtonListeners();
    }

    private void AddButtonListeners()
    {
        AddListener(editProfileButton, BeginEdit);
        AddListener(saveProfileButton, SaveProfile);
        AddListener(cancelButton, CancelEdit);
        AddListener(choosePhotoButton, ChoosePhoto);
       // AddListener(mainMenuButton, ReturnToMainMenu);
    }
    private void RemoveButtonListeners()
    {
        RemoveListener(editProfileButton, BeginEdit);
        RemoveListener(saveProfileButton, SaveProfile);
        RemoveListener(cancelButton, CancelEdit);
        RemoveListener(choosePhotoButton, ChoosePhoto);
     //   RemoveListener(mainMenuButton, ReturnToMainMenu);
    }
    private void AddListener(Button b, UnityEngine.Events.UnityAction a) { if (b != null) { b.onClick.RemoveListener(a); b.onClick.AddListener(a); } }
    private void RemoveListener(Button b, UnityEngine.Events.UnityAction a) { if (b != null) b.onClick.RemoveListener(a); }

    private void ConfigureDropdowns()
    {
        if (genderDropdown != null && genderDropdown.options.Count == 0)
            genderDropdown.AddOptions(new List<string> { "Select Gender", "Male", "Female", "Other" });
        if (deviceDropdown != null && deviceDropdown.options.Count == 0)
            deviceDropdown.AddOptions(new List<string> { "PC / Desktop", "Mobile", "Tablet" });
    }

    private void PopulateFields()
    {
        string identifier = profileManager.CurrentIdentifier ?? "";
        string name = First(profileManager.LoadedName, profileManager.GetProfileValue("Name"), PlayerPrefs.GetString("ProfileRegistration_Name", ""), PlayerPrefs.GetString("profile_name", ""));
        string email = First(profileManager.LoadedEmail, profileManager.GetProfileValue("Email"), PlayerPrefs.GetString("ProfileRegistration_Email", ""), PlayerPrefs.GetString("profile_email", ""));
        string mobile = First(profileManager.LoadedMobile, profileManager.GetProfileValue("Mobile"), PlayerPrefs.GetString("ProfileRegistration_Mobile", ""), PlayerPrefs.GetString("profile_mobile", ""));
        if (string.IsNullOrWhiteSpace(email) && identifier.Contains("@")) email = identifier;
        if (string.IsNullOrWhiteSpace(mobile) && !identifier.Contains("@")) mobile = identifier;

        SetInput(nameInput, name); SetInput(emailInput, email); SetInput(mobileInput, mobile);
        if (nameDisplayText != null) nameDisplayText.text = name;
        if (emailText != null) emailText.text = email;
        if (mobileText != null) mobileText.text = mobile;

        string gender = First(profileManager.GetProfileValue("Gender"), PlayerPrefs.GetString("profile_gender", ""), "Male");
        SetDropdownValue(genderDropdown, gender);
        if (genderDisplayText != null) genderDisplayText.text = DisplayGender(gender);
        ApplyProfilePhotoForGender(gender);

        string device = First(profileManager.GetProfileValue("Device"), PlayerPrefs.GetString("profile_device", ""), Application.isMobilePlatform ? "Mobile" : "PC");
        SetDropdownValue(deviceDropdown, device);
        if (deviceDisplayText != null) deviceDisplayText.text = DisplayDevice(device);
    }

    private void SetEditMode(bool editing)
    {
        isEditing = editing;
        SetActive(nameDisplayText, !editing); SetActive(nameInput, editing);
        if (nameInput != null) nameInput.interactable = editing;
        SetActive(emailText, !editing); SetActive(emailInput, editing);
 Backend-Merge-Test
        if (emailInput != null) { emailInput.interactable = !editing; emailInput.readOnly = !editing; }
        SetActive(mobileText, !editing); SetActive(mobileInput, editing);
        if (mobileInput != null) { mobileInput.interactable = !editing; mobileInput.readOnly = !editing; }

        if (emailInput != null) { emailInput.interactable = editing; emailInput.readOnly = !editing; }
        SetActive(mobileText, !editing); SetActive(mobileInput, editing);
        if (mobileInput != null) { mobileInput.interactable = editing; mobileInput.readOnly = !editing; }
 main
        SetActive(genderDisplayText, !editing); SetActive(genderDropdown, editing);
        if (genderDropdown != null) genderDropdown.interactable = editing;
        SetActive(deviceDisplayText, !editing); SetActive(deviceDropdown, editing);
        if (deviceDropdown != null) deviceDropdown.interactable = editing;
        if (choosePhotoButton != null) { choosePhotoButton.gameObject.SetActive(editing); choosePhotoButton.interactable = editing; }
        if (editProfileButton != null) editProfileButton.gameObject.SetActive(!editing);
        if (saveProfileButton != null) saveProfileButton.gameObject.SetActive(editing);
        if (cancelButton != null) cancelButton.gameObject.SetActive(editing);
    }

    public void BeginEdit()
    {
        if (isLoading || isEditing || profileManager == null) { Debug.Log("[ProfileUI] Edit ignored. Loading=" + isLoading + ", editing=" + isEditing); return; }
        CaptureOriginalValues();
        SetInput(emailInput, originalEmail); SetInput(mobileInput, originalMobile);
        SetEditMode(true);
        SetStatus("Edit your profile, then press Save.");
    }

    public void SaveProfile()
    {
        if (isLoading || !isEditing || profileManager == null) return;
        string name = nameInput != null ? nameInput.text.Trim() : originalName;
        string email = emailInput != null ? emailInput.text.Trim() : originalEmail;
        string mobile = mobileInput != null ? mobileInput.text.Trim() : originalMobile;
        string gender = SelectedGender();
        string device = SelectedDevice();

        if (string.IsNullOrWhiteSpace(name)) { SetStatus("Please enter your name."); return; }
        if (!IsValidEmail(email)) { SetStatus("Please enter a valid email address."); return; }
        if (!IsValidMobile(mobile)) { SetStatus("Please enter a valid mobile number."); return; }
        if (string.IsNullOrWhiteSpace(gender)) { SetStatus("Please select a gender."); return; }

        isLoading = true;
        if (saveProfileButton != null) saveProfileButton.interactable = false;
        SetStatus("Updating profile on server...");
        profileManager.UpdateProfileOnServer(name, gender, (success, message) =>
        {
            if (this == null) return;
            isLoading = false;
            if (saveProfileButton != null) saveProfileButton.interactable = true;
            if (!success) { SetStatus("Server update failed: " + message); return; }

            profileManager.SaveProfile(name, email, mobile, gender, device);
            PlayerPrefs.SetString("ProfileRegistration_Name", name);
            PlayerPrefs.SetString("ProfileRegistration_Email", email);
            PlayerPrefs.SetString("ProfileRegistration_Mobile", mobile);
            PlayerPrefs.SetString("profile_name", name);
            PlayerPrefs.SetString("profile_email", email);
            PlayerPrefs.SetString("profile_mobile", mobile);
            PlayerPrefs.SetString("profile_gender", gender);
            PlayerPrefs.SetString("profile_device", device);
            PlayerPrefs.Save();

            if (nameDisplayText != null) nameDisplayText.text = name;
            if (emailText != null) emailText.text = email;
            if (mobileText != null) mobileText.text = mobile;
            if (genderDisplayText != null) genderDisplayText.text = DisplayGender(gender);
            if (deviceDisplayText != null) deviceDisplayText.text = DisplayDevice(device);
            ApplyProfilePhotoForGender(gender);
            SetInput(nameInput, name); SetInput(emailInput, email); SetInput(mobileInput, mobile);
            CaptureOriginalValues(); SetEditMode(false);
            SetStatus("Profile updated successfully!");
        });
    }

    public void CancelEdit()
    {
        if (!isEditing) return;
        SetInput(nameInput, originalName); SetInput(emailInput, originalEmail); SetInput(mobileInput, originalMobile);
        if (nameDisplayText != null) nameDisplayText.text = originalName;
        if (emailText != null) emailText.text = originalEmail;
        if (mobileText != null) mobileText.text = originalMobile;
        SetDropdownValue(genderDropdown, originalGender);
        if (genderDisplayText != null) genderDisplayText.text = DisplayGender(originalGender);
        SetDropdownValue(deviceDropdown, originalDevice);
        if (deviceDisplayText != null) deviceDisplayText.text = DisplayDevice(originalDevice);
        if (profileManager != null) profileManager.SaveAvatarPath(originalAvatarPath);
        if (profilePhotoPreview != null) profilePhotoPreview.texture = originalPhotoTexture;
        if (profilePhotoPreview != null && originalPhotoTexture == null) ApplyProfilePhotoForGender(originalGender);
        SetEditMode(false); SetStatus("Changes cancelled.");
    }

    public void ChoosePhoto()
    {
        if (!isEditing) { SetStatus("Press Edit Profile before changing your photo."); return; }
#if NATIVE_GALLERY
        NativeGallery.GetImageFromGallery(path =>
        {
            if (string.IsNullOrEmpty(path)) return;
            Texture2D texture = NativeGallery.LoadImageAtPath(path, 1024, false);
            if (texture == null) { SetStatus("Could not load selected image."); return; }
            string safeId = SafeFileName(profileManager.CurrentIdentifier);
            string destination = Path.Combine(Application.persistentDataPath, "profile_" + safeId + ".jpg");
            File.WriteAllBytes(destination, texture.EncodeToJPG(85));
            profileManager.SaveAvatarPath(destination);
            if (profilePhotoPreview != null) profilePhotoPreview.texture = texture;
            SetStatus("Photo selected. Press Save to keep the change.");
        }, "Select Profile Photo", "image/*");
#else
        SetStatus("Gallery plugin not enabled. Install NativeGallery and define NATIVE_GALLERY.");
#endif
    }

    private void LoadSavedPhoto()
    {
        if (profilePhotoPreview == null || profileManager == null) return;
        string path = profileManager.GetAvatarPath();
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            try { byte[] bytes = File.ReadAllBytes(path); Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false); if (texture.LoadImage(bytes)) { profilePhotoPreview.texture = texture; return; } Destroy(texture); }
            catch (System.Exception e) { Debug.LogWarning("[ProfileUI] Photo load: " + e.Message); }
        }
        ApplyDefaultProfilePhoto(GetCurrentGender());
    }
    private void OnGenderChanged(int index)
    {
        string gender = CurrentDropdownValue(genderDropdown, "Male");
        if (genderDisplayText != null) genderDisplayText.text = DisplayGender(gender);
        if (!HasSavedCustomPhoto()) ApplyDefaultProfilePhoto(gender);
    }
    private string GetCurrentGender()
    {
        string selected = CurrentDropdownValue(genderDropdown, "");
        if (!string.IsNullOrWhiteSpace(selected) && selected != "Select Gender") return selected;
        return First(profileManager != null ? profileManager.GetProfileValue("Gender") : "", PlayerPrefs.GetString("profile_gender", ""), "Male");
    }
    private bool HasSavedCustomPhoto() { if (profileManager == null) return false; string p = profileManager.GetAvatarPath(); return !string.IsNullOrWhiteSpace(p) && File.Exists(p); }
    private void ApplyProfilePhotoForGender(string gender) { if (HasSavedCustomPhoto()) LoadSavedPhoto(); else ApplyDefaultProfilePhoto(gender); }
    private void ApplyDefaultProfilePhoto(string gender)
    {
        if (profilePhotoPreview == null) return;
        Texture2D tex = string.Equals(gender, "female", System.StringComparison.OrdinalIgnoreCase) ? defaultFemaleProfilePhoto : defaultMaleProfilePhoto;
        if (tex != null) profilePhotoPreview.texture = tex;
    }

//    public void ReturnToMainMenu()
// {
//     if (profileManager != null)
//     {
//         profileManager.ReturnToMainMenu();
//         return;
//     }

//     if (ProfileManager.Instance != null)
//     {
//         ProfileManager.Instance.ReturnToMainMenu();
//         return;
//     }

//     Debug.LogError(
//         "[ProfileUIManager] ProfileManager instance not found."
//     );
// }

    private void CaptureOriginalValues()
    {
        originalName = nameInput != null ? nameInput.text : (nameDisplayText != null ? nameDisplayText.text : "");
        originalEmail = emailInput != null ? emailInput.text : (emailText != null ? emailText.text : "");
        originalMobile = mobileInput != null ? mobileInput.text : (mobileText != null ? mobileText.text : "");
        originalGender = CurrentDropdownValue(genderDropdown, "Male"); if (originalGender == "Select Gender") originalGender = "Male";
        originalDevice = CurrentDropdownValue(deviceDropdown, Application.isMobilePlatform ? "Mobile" : "PC"); if (originalDevice.Contains("Desktop")) originalDevice = "PC";
        originalAvatarPath = profileManager != null ? profileManager.GetAvatarPath() : "";
        originalPhotoTexture = profilePhotoPreview != null ? profilePhotoPreview.texture : null;
    }
    private string SelectedGender()
    {
        if (genderDropdown == null) return originalGender;
        if (genderDropdown.value <= 0 || genderDropdown.value >= genderDropdown.options.Count) return "";
        string g = genderDropdown.options[genderDropdown.value].text.Trim().ToLowerInvariant();
        return (g == "male" || g == "female" || g == "other") ? g : "";
    }
    private string SelectedDevice()
    {
        if (deviceDropdown == null || deviceDropdown.options.Count == 0) return originalDevice;
        string v = deviceDropdown.options[deviceDropdown.value].text;
        if (v.Contains("Mobile")) return "Mobile";
        if (v.Contains("Tablet")) return "Tablet";
        return "PC";
    }
    private string CurrentDropdownValue(TMP_Dropdown d, string fallback) => d == null || d.options.Count == 0 || d.value >= d.options.Count ? fallback : d.options[d.value].text;
    private void SetDropdownValue(TMP_Dropdown d, string value)
    {
        if (d == null || d.options.Count == 0) return;
        int index = -1;
        for (int i = 0; i < d.options.Count; i++)
        {
            string option = d.options[i].text;
            if (string.Equals(option, value, System.StringComparison.OrdinalIgnoreCase) || ((value == "PC" || value == "PC / Desktop") && option == "PC / Desktop")) { index = i; break; }
        }
        if (index < 0) index = d.options.Count > 1 ? 1 : 0;
        d.SetValueWithoutNotify(index);
    }
    private bool IsValidEmail(string v) { if (string.IsNullOrWhiteSpace(v)) return false; int at = v.IndexOf('@'), dot = v.LastIndexOf('.'); return at > 0 && dot > at + 1 && dot < v.Length - 1; }
    private bool IsValidMobile(string v) { if (string.IsNullOrWhiteSpace(v)) return false; int digits = 0; foreach (char c in v) if (char.IsDigit(c)) digits++; return digits >= 10 && digits <= 13; }
    private string DisplayGender(string v) => string.IsNullOrWhiteSpace(v) || v == "Select Gender" ? "Not selected" : char.ToUpperInvariant(v[0]) + v.Substring(1);
    private string DisplayDevice(string v) => string.IsNullOrWhiteSpace(v) || v == "PC" ? "PC / Desktop" : v;
    private void SetInput(TMP_InputField f, string v) { if (f != null) f.SetTextWithoutNotify(v ?? ""); }
    private void SetActive(Component c, bool active) { if (c != null) c.gameObject.SetActive(active); }
    private string First(params string[] values) { foreach (string v in values) if (!string.IsNullOrWhiteSpace(v)) return v.Trim(); return ""; }
    private string SafeFileName(string value) { foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_'); return string.IsNullOrWhiteSpace(value) ? "user" : value; }
    private void SetStatus(string message) { if (statusText != null) statusText.text = message; Debug.Log("[ProfileUI] " + message); }
}
