using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    public class ForgotPasswordUIManager : MonoBehaviour
    {
        [Header("Status Feedback")]
        [SerializeField] private TextMeshProUGUI statusMessageText;

        [Header("Container 1: Request OTP")]
        [SerializeField] private GameObject requestContainer;
        [SerializeField] private TMP_InputField identifierInput;
        [SerializeField] private Button sendOtpBtn;

        [Header("Container 2: Reset Password")]
        [SerializeField] private GameObject resetContainer;
        [SerializeField] private TMP_InputField otpInput;
        [SerializeField] private TMP_InputField newPasswordInput;
        [SerializeField] private TMP_InputField confirmPasswordInput;
        [SerializeField] private Button newPasswordEyeBtn;
        [SerializeField] private Button confirmPasswordEyeBtn;
        [SerializeField] private Button verifyAndResetBtn;
        [SerializeField] private Button resendOtpBtn;
        [SerializeField] private TextMeshProUGUI resendBtnText;

        [Header("Navigation")]
        [SerializeField] private GameObject gameLoginCanvas;
        [SerializeField] private GameObject forgetPasswordCanvas;


        private string _currentResetId = "";
        private float _resendCooldownTimer = 0f;

        private void Start()
        {
            // Set initial state
            SwitchToContainer(1);
            ShowStatusMessage("Enter your email or mobile number.", Color.white);

            InitializeListeners();
            ValidateStep1Inputs();
            ValidateStep2Inputs();
        }

        private void Update()
        {
            // Handle the 60-second Resend OTP Cooldown timer
            if (_resendCooldownTimer > 0)
            {
                _resendCooldownTimer -= Time.deltaTime;
                resendOtpBtn.interactable = false;
                resendBtnText.text = $"Resend OTP ({Mathf.CeilToInt(_resendCooldownTimer)}s)";
            }
            else if (!resendOtpBtn.interactable && !string.IsNullOrEmpty(_currentResetId))
            {
                resendOtpBtn.interactable = true;
                resendBtnText.text = "Resend OTP";
            }
        }

        private void InitializeListeners()
        {
            // Container 1 Actions
            sendOtpBtn.onClick.AddListener(OnSendOtpClicked);
            identifierInput.onValueChanged.AddListener(delegate { ValidateStep1Inputs(); });

            // Container 2 Actions
            verifyAndResetBtn.onClick.AddListener(OnVerifyAndResetClicked);
            resendOtpBtn.onClick.AddListener(OnResendOtpClicked);

            otpInput.onValueChanged.AddListener(delegate { ValidateStep2Inputs(); });
            newPasswordInput.onValueChanged.AddListener(delegate { ValidateStep2Inputs(); });
            confirmPasswordInput.onValueChanged.AddListener(delegate { ValidateStep2Inputs(); });

            newPasswordEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(newPasswordInput));
            confirmPasswordEyeBtn.onClick.AddListener(() => TogglePasswordVisibility(confirmPasswordInput));
        }

        #region Input Validation

        private void ValidateStep1Inputs()
        {
            // Disable Send OTP button if the field is empty
            sendOtpBtn.interactable = !string.IsNullOrWhiteSpace(identifierInput.text);
        }

        private void ValidateStep2Inputs()
        {
            // Disable Reset button if any field is empty, or if passwords do not match
            bool isFilled = !string.IsNullOrWhiteSpace(otpInput.text) &&
                            !string.IsNullOrWhiteSpace(newPasswordInput.text) &&
                            !string.IsNullOrWhiteSpace(confirmPasswordInput.text);

            bool passwordsMatch = newPasswordInput.text == confirmPasswordInput.text;

            verifyAndResetBtn.interactable = isFilled && passwordsMatch;
        }

        #endregion

        #region API Calls & Button Logic

        private async void OnSendOtpClicked()
        {
            sendOtpBtn.interactable = false;
            ShowStatusMessage("Requesting code...", Color.yellow);

            string rawInput = identifierInput.text.Trim();
            string channel = rawInput.Contains("@") ? "email" : "mobile";
            string formattedIdentifier = FormatIdentifier(rawInput, channel);

            string resetId = await AuthManager.Instance.RequestPasswordReset(channel, formattedIdentifier);

            // The API ALWAYS returns a 202 Accepted (even for fake/LMS accounts) for security.
            if (!string.IsNullOrEmpty(resetId))
            {
                _currentResetId = resetId;
                _resendCooldownTimer = 60f; // Start the 60-second cooldown lock

                ShowStatusMessage("Code sent! (LMS users must reset via the Academy website).", Color.green);
                SwitchToContainer(2);
            }
            else
            {
                sendOtpBtn.interactable = true;
                ShowStatusMessage("Network error. Please try again.", Color.red);
            }
        }

        private async void OnVerifyAndResetClicked()
        {
            if (string.IsNullOrEmpty(_currentResetId)) return;

            verifyAndResetBtn.interactable = false;
            ShowStatusMessage("Verifying OTP & resetting password...", Color.yellow);

            bool success = await AuthManager.Instance.ConfirmPasswordReset(
                _currentResetId,
                otpInput.text,
                newPasswordInput.text
            );

            if (success)
            {
                ShowStatusMessage("Password updated! Returning to login...", Color.green);

                // Clear fields for security
                otpInput.text = "";
                newPasswordInput.text = "";
                confirmPasswordInput.text = "";

                // Delay for 2 seconds so the user can read the success message, then click the back button via code
                Invoke(nameof(ReturnToLogin), 2f);
            }
            else
            {
                verifyAndResetBtn.interactable = true;
                ShowStatusMessage("Invalid OTP or Password doesn't meet requirements.", Color.red);
            }
        }

        private async void OnResendOtpClicked()
        {
            if (string.IsNullOrEmpty(_currentResetId)) return;

            resendOtpBtn.interactable = false;
            ShowStatusMessage("Resending code...", Color.yellow);

            string newResetId = await AuthManager.Instance.ResendPasswordResetOtp(_currentResetId);

            if (!string.IsNullOrEmpty(newResetId))
            {
                _currentResetId = newResetId; // Update in case the server gave us a fresh one
                _resendCooldownTimer = 60f;
                ShowStatusMessage("A new code was sent.", Color.green);
            }
            else
            {
                _resendCooldownTimer = 10f; // Brief cooldown on network fail to prevent spam
                ShowStatusMessage("Failed to resend. Try again shortly.", Color.red);
            }
        }

        #endregion

        #region Helpers

        private string FormatIdentifier(string input, string channel)
        {
            if (channel == "email") return input;

            if (input.StartsWith("+")) return input;

            if (input.StartsWith("91") && input.Length >= 12)
            {
                return "+" + input;
            }

            return "+91" + input;
        }

        private void SwitchToContainer(int stepNumber)
        {
            requestContainer.SetActive(stepNumber == 1);
            resetContainer.SetActive(stepNumber == 2);
        }

        private void TogglePasswordVisibility(TMP_InputField inputField)
        {
            if (inputField == null) return;

            if (inputField.contentType == TMP_InputField.ContentType.Password)
                inputField.contentType = TMP_InputField.ContentType.Standard;
            else
                inputField.contentType = TMP_InputField.ContentType.Password;

            inputField.ForceLabelUpdate();
        }

        private void ShowStatusMessage(string msg, Color color)
        {
            if (statusMessageText != null)
            {
                statusMessageText.text = msg;
                statusMessageText.color = color;
            }
        }

        private void ReturnToLogin()
        {
            gameLoginCanvas.SetActive(true);
            forgetPasswordCanvas.SetActive(false);
        }

        #endregion
    }
}