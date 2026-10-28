using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class ChangePasswordManager : MonoBehaviour {
    public TMP_InputField identifierInput, otpInput, newPasswordInput, confirmPasswordInput;
    public TMP_Text statusText;
    public GameObject requestOtpPanel, enterOtpPanel, loginPanel;
    public UnityEvent onPasswordResetSuccess;
    string resetId="";
    bool busy;

    public void RequestOtpByEmail() { if (!busy) StartCoroutine(RequestOtp("email")); }
    public void RequestOtpByMobile() { if (!busy) StartCoroutine(RequestOtp("mobile")); }

    IEnumerator RequestOtp(string channel) {
        string identifier = identifierInput != null ? identifierInput.text.Trim() : "";
        if (string.IsNullOrWhiteSpace(identifier)) { SetStatus("Enter your verified email or mobile."); yield break; }
        busy=true; SetStatus("Requesting OTP...");
        yield return ApiClient.Send("POST", ApiConfig.PasswordForgot,
            JsonUtility.ToJson(new ForgotBody { channel=channel, identifier=identifier }), false, (code,json) => {
                if (code == 202) {
                    var r = Parse<ForgotResponse>(json); resetId = r != null ? r.reset_id : "";
                    if (!string.IsNullOrEmpty(resetId)) {
                        if (requestOtpPanel != null) requestOtpPanel.SetActive(false);
                        if (enterOtpPanel != null) enterOtpPanel.SetActive(true);
                        SetStatus("If account/channel is eligible, an OTP has been sent.");
                    } else SetStatus("Server response missing reset_id.");
                } else SetStatus("OTP request failed (HTTP " + code + ").");
            });
        busy=false;
    }

    public void ResendOtp() { if (!busy) StartCoroutine(ResendRoutine()); }
    IEnumerator ResendRoutine() {
        if (string.IsNullOrEmpty(resetId)) { SetStatus("Request OTP first."); yield break; }
        busy=true; SetStatus("Resending OTP...");
        yield return ApiClient.Send("POST", ApiConfig.PasswordPrefix + Uri.EscapeDataString(resetId) + "/resend",
            "{}", false, (code,json) => SetStatus(code >= 200 && code < 300 ? "Resend requested." : "Resend failed (HTTP " + code + ")."));
        busy=false;
    }

    public void SubmitNewPassword() { if (!busy) StartCoroutine(ResetRoutine()); }
    IEnumerator ResetRoutine() {
        if (string.IsNullOrEmpty(resetId)) { SetStatus("Request OTP first."); yield break; }
        string otp=otpInput != null ? otpInput.text.Trim() : "";
        string pass=newPasswordInput != null ? newPasswordInput.text : "";
        string confirm=confirmPasswordInput != null ? confirmPasswordInput.text : "";
        if (string.IsNullOrWhiteSpace(otp)) { SetStatus("Enter OTP."); yield break; }
        if (pass.Length < 10 || !HasLetterDigit(pass)) { SetStatus("Password must be 10+ characters with letters and numbers."); yield break; }
        if (pass != confirm) { SetStatus("Passwords do not match."); yield break; }
        busy=true; SetStatus("Verifying OTP and updating password...");
        var payload = new ResetBody { otp=otp, password=pass, password_confirmation=confirm };
        yield return ApiClient.Send("POST", ApiConfig.PasswordPrefix + Uri.EscapeDataString(resetId) + "/reset",
            JsonUtility.ToJson(payload), false, (code,json) => {
                if (code >= 200 && code < 300) {
                    ApiSession.ClearToken();
                    SetStatus("Password updated. Please log in again.");
                    if (enterOtpPanel != null) enterOtpPanel.SetActive(false);
                    if (loginPanel != null) loginPanel.SetActive(true);
                    onPasswordResetSuccess?.Invoke();
                } else if (code == 410) SetStatus("OTP expired. Request a new one.");
                else if (code == 422) SetStatus("Invalid OTP. Check it and retry.");
                else SetStatus("Password reset failed (HTTP " + code + ").");
                Debug.Log("[ChangePasswordManager] " + json);
            });
        busy=false;
    }
    static bool HasLetterDigit(string s) {
        bool l=false,d=false; foreach(char c in s) { if(char.IsLetter(c)) l=true; if(char.IsDigit(c)) d=true; } return l&&d;
    }
    void SetStatus(string s) { if(statusText != null) statusText.text=s; }
    static T Parse<T>(string json) where T:class { try { return JsonUtility.FromJson<T>(json); } catch { return null; } }
    [Serializable] class ForgotBody { public string channel, identifier; }
    [Serializable] class ForgotResponse { public string reset_id; }
    [Serializable] class ResetBody { public string otp, password, password_confirmation; }
}
