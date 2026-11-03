using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class OTPVerification : MonoBehaviour
{
    [Header("User Details")]
    [SerializeField] private TMP_InputField emailInput;
    [SerializeField] private TMP_InputField phoneInput;

    [Header("OTP Inputs")]
    [SerializeField] private TMP_InputField emailOTPInput;
    [SerializeField] private TMP_InputField phoneOTPInput;

    [Header("Buttons")]
    [SerializeField] private Button sendEmailOTPButton;
    [SerializeField] private Button sendPhoneOTPButton;
    [SerializeField] private Button verifyEmailOTPButton;
    [SerializeField] private Button verifyPhoneOTPButton;

    [Header("Status")]
    [SerializeField] private TMP_Text statusText;

    [Header("Backend Endpoints")]
    [SerializeField] private string sendEmailEndpoint =
        APIConfig.SendEmailOtpEndpoint;

    [SerializeField] private string sendPhoneEndpoint =
        APIConfig.SendPhoneOtpEndpoint;

    [SerializeField] private string verifyEmailEndpoint =
        APIConfig.VerifyEmailOtpEndpoint;

    [SerializeField] private string verifyPhoneEndpoint =
        APIConfig.VerifyPhoneOtpEndpoint;

    public bool IsEmailVerified { get; private set; }
    public bool IsPhoneVerified { get; private set; }

    [Serializable]
    private class SendOTPRequest
    {
        public string email;
        public string phone;
    }

    [Serializable]
    private class VerifyOTPRequest
    {
        public string email;
        public string phone;
        public string otp;
    }

    public void SendEmailOTP()
    {
        if (emailInput == null ||
            string.IsNullOrWhiteSpace(emailInput.text))
        {
            SetStatus("Please enter your email first.");
            return;
        }

        SendOTPRequest payload = new SendOTPRequest
        {
            email = emailInput.text.Trim()
        };

        StartRequest(sendEmailEndpoint, JsonUtility.ToJson(payload),
            "Email OTP request");
    }

    public void SendPhoneOTP()
    {
        if (phoneInput == null ||
            string.IsNullOrWhiteSpace(phoneInput.text))
        {
            SetStatus("Please enter your mobile number first.");
            return;
        }

        SendOTPRequest payload = new SendOTPRequest
        {
            phone = phoneInput.text.Trim()
        };

        StartRequest(sendPhoneEndpoint, JsonUtility.ToJson(payload),
            "Phone OTP request");
    }

    public void VerifyEmailOTP()
    {
        if (emailOTPInput == null ||
            string.IsNullOrWhiteSpace(emailOTPInput.text))
        {
            SetStatus("Please enter the email OTP.");
            return;
        }

        VerifyOTPRequest payload = new VerifyOTPRequest
        {
            email = emailInput.text.Trim(),
            otp = emailOTPInput.text.Trim()
        };

        StartCoroutine(VerifyCoroutine(
            verifyEmailEndpoint,
            JsonUtility.ToJson(payload),
            true));
    }

    public void VerifyPhoneOTP()
    {
        if (phoneOTPInput == null ||
            string.IsNullOrWhiteSpace(phoneOTPInput.text))
        {
            SetStatus("Please enter the phone OTP.");
            return;
        }

        VerifyOTPRequest payload = new VerifyOTPRequest
        {
            phone = phoneInput.text.Trim(),
            otp = phoneOTPInput.text.Trim()
        };

        StartCoroutine(VerifyCoroutine(
            verifyPhoneEndpoint,
            JsonUtility.ToJson(payload),
            false));
    }

    private void StartRequest(
        string endpoint,
        string json,
        string operation)
    {
        if (APIClient.Instance == null)
        {
            SetStatus("APIClient scene mein nahi mila.");
            return;
        }

        StartCoroutine(SendCoroutine(endpoint, json, operation));
    }

    private IEnumerator SendCoroutine(
        string endpoint,
        string json,
        string operation)
    {
        SetStatus(operation + " sending...");

        yield return APIClient.Instance.Post(
            endpoint, json,
            (success, statusCode, response) =>
            {
                if (success)
                {
                    SetStatus(
                        operation + " accepted. " +
                        "Check email/SMS and backend response.");

                    Debug.Log("[OTPVerification] " + response);
                }
                else
                {
                    SetStatus(
                        operation + " failed. HTTP " + statusCode);

                    Debug.LogWarning(
                        "[OTPVerification] " + response);
                }
            });
    }

    private IEnumerator VerifyCoroutine(
        string endpoint,
        string json,
        bool isEmail)
    {
        if (APIClient.Instance == null)
        {
            SetStatus("APIClient scene mein nahi mila.");
            yield break;
        }

        SetStatus("Verifying OTP...");

        yield return APIClient.Instance.Post(
            endpoint, json,
            (success, statusCode, response) =>
            {
                if (success)
                {
                    if (isEmail)
                        IsEmailVerified = true;
                    else
                        IsPhoneVerified = true;

                    SetStatus(
                        (isEmail ? "Email" : "Phone") +
                        " OTP request succeeded. Confirm backend response.");

                    Debug.Log("[OTPVerification] " + response);
                }
                else
                {
                    SetStatus(
                        "OTP verification failed. HTTP " + statusCode);

                    Debug.LogWarning(
                        "[OTPVerification] " + response);
                }
            });
    }

    private void SetStatus(string message)
    {
        Debug.Log("[OTPVerification] " + message);

        if (statusText != null)
            statusText.text = message;
    }
}