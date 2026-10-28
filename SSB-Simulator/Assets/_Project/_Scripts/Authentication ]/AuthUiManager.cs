using UnityEngine;

public class AuthUIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject registrationPanel;
    [SerializeField] private GameObject otpPanel;

    public void ShowLoginPanel()
    {
        SetPanels(true, false, false);
    }

    public void ShowRegistrationPanel()
    {
        SetPanels(false, true, false);
    }

    public void ShowOTPPanel()
    {
        SetPanels(false, false, true);
    }

    public void BackToLogin()
    {
        ShowLoginPanel();
    }

    private void SetPanels(
        bool showLogin,
        bool showRegistration,
        bool showOTP)
    {
        if (loginPanel != null)
            loginPanel.SetActive(showLogin);

        if (registrationPanel != null)
            registrationPanel.SetActive(showRegistration);

        if (otpPanel != null)
            otpPanel.SetActive(showOTP);
    }
}