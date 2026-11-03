using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class LMSLoginManager : MonoBehaviour
{
    [Header("Input Fields")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField passwordInput;

    [Header("UI")]
    [SerializeField] private Button loginButton;
    [SerializeField] private TMP_Text statusText;

    [Serializable]
    private class LMSLoginRequest
    {
        public string email;
        public string password;
    }

    private bool isRequestRunning;

    public void OnLoginButtonClicked()
    {
        if (isRequestRunning)
            return;

        if (APIClient.Instance == null)
        {
            SetStatus("APIClient scene mein nahi mila.");
            return;
        }

        if (emailInput == null || passwordInput == null)
        {
            SetStatus("Login input fields assign nahi hain.");
            return;
        }

        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        if (string.IsNullOrWhiteSpace(email))
        {
            SetStatus("Please enter your email.");
            return;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            SetStatus("Please enter your password.");
            return;
        }

        LMSLoginRequest payload = new LMSLoginRequest
        {
            email = email,
            password = password
        };

        string json = JsonUtility.ToJson(payload);

        StartCoroutine(LoginCoroutine(json));
    }

    private IEnumerator LoginCoroutine(string json)
    {
        isRequestRunning = true;

        if (loginButton != null)
            loginButton.interactable = false;

        SetStatus("Signing in...");

        yield return APIClient.Instance.Post(
            APIConfig.LMSLoginEndpoint,
            json,
            (success, statusCode, response) =>
            {
                if (success)
                {
                    SetStatus("Login request successful. Response received.");
                    Debug.Log("[LMSLoginManager] Response: " + response);

                    // TODO:
                    // Parse the actual backend response.
                    // Save the returned session/token securely as appropriate.
                    // Navigate to the next screen only after validating the response.
                }
                else
                {
                    SetStatus(
                        $"Login failed. HTTP {statusCode}. Check Console.");
                }
            });

        isRequestRunning = false;

        if (loginButton != null)
            loginButton.interactable = true;
    }

    private void SetStatus(string message)
    {
        Debug.Log("[LMSLoginManager] " + message);

        if (statusText != null)
            statusText.text = message;
    }
}