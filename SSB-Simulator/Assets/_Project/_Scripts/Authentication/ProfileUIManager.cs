using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileUIManager : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI nameText; // Added Name Text
    [SerializeField] private TextMeshProUGUI emailText;
    [SerializeField] private TextMeshProUGUI mobileText;
    [SerializeField] private TextMeshProUGUI joinedDateText;

    [Tooltip("Dropdown Options should be in this exact order: 0 = Null/Prefer not to say, 1 = Male, 2 = Female")]
    [SerializeField] private TMP_Dropdown genderDropdown;

    [SerializeField] private TextMeshProUGUI statusText;

    private bool _isInitializing = false;

    private void Start()
    {
        LoadProfileData();
    }

    private async void LoadProfileData()
    {
        _isInitializing = true;
        ShowStatus("Loading profile...");

        var profile = await AuthManager.Instance.GetPlayerProfile();

        if (profile != null)
        {
            // 1. Assign the Name
            nameText.text = string.IsNullOrEmpty(profile.name) ? "No Name Set" : profile.name;

            // 2. Assign and Mask Contact Info
            emailText.text = string.IsNullOrEmpty(profile.email) ? "No Email Found" : MaskEmail(profile.email);
            mobileText.text = string.IsNullOrEmpty(profile.mobile) ? "No Mobile Found" : MaskMobile(profile.mobile);

            // 3. Sync Gender Dropdown
            if (string.IsNullOrEmpty(profile.gender))
                genderDropdown.value = 0; // Null
            else if (profile.gender.ToLower() == "male")
                genderDropdown.value = 1; // Male
            else if (profile.gender.ToLower() == "female")
                genderDropdown.value = 2; // Female

            // Parse the registration date
            if (!string.IsNullOrEmpty(profile.created_at) && DateTime.TryParse(profile.created_at, out DateTime joinedDate))
            {
                // "MMMM" gives the full month name (e.g., August)
                // "yyyy" gives the 4-digit year (e.g., 2026)
                joinedDateText.text = $"Joined: {joinedDate.ToString("MMMM yyyy")}";
            }
            else
            {
                joinedDateText.text = "Joined: Unknown";
            }

            ShowStatus("Profile loaded.");
        }
        else
        {
            ShowStatus("Failed to load profile.");
        }

        _isInitializing = false;
        genderDropdown.onValueChanged.AddListener(OnGenderChanged);
    }

    private async void OnGenderChanged(int index)
    {
        if (_isInitializing) return;

        string selectedGender = null;
        if (index == 1) selectedGender = "male";
        if (index == 2) selectedGender = "female";

        ShowStatus("Updating gender...");
        genderDropdown.interactable = false;

        bool success = await AuthManager.Instance.UpdatePlayerGender(selectedGender);

        genderDropdown.interactable = true;

        if (success)
        {
            ShowStatus("Gender updated!");
        }
        else
        {
            ShowStatus("Failed to update gender.");
        }
    }

    #region Helper Methods

    private void ShowStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
    }

    private string MaskEmail(string email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains("@")) return email;

        string[] parts = email.Split('@');
        string namePart = parts[0];
        string domainPart = parts[1];

        if (namePart.Length <= 2) return $"*@{domainPart}";

        string maskedName = namePart[0] + new string('*', namePart.Length - 2) + namePart[namePart.Length - 1];
        return $"{maskedName}@{domainPart}";
    }

    private string MaskMobile(string mobile)
    {
        if (string.IsNullOrEmpty(mobile) || mobile.Length < 6) return mobile;

        string start = mobile.Substring(0, 3);
        string end = mobile.Substring(mobile.Length - 4);
        string maskedMiddle = new string('*', mobile.Length - 7);

        return start + maskedMiddle + end;
    }

    #endregion
}