using UnityEngine;

public static class APIConfig
{
    public const string BaseURL =
        "https://gameapi.veerashrayaacademy.com/api/v1";

    // Registration endpoints
    public const string RegisterEndpoint =
        "/auth/registrations";

    public const string VerifyRegistrationEndpoint =
        "/auth/registrations";

    public const string ResendRegistrationOtpEndpoint =
        "/auth/registrations";

    // Login endpoint
    public const string LoginEndpoint =
        "/auth/login";

    // These endpoints are not yet verified against your documentation.
    public const string SendEmailOtpEndpoint =
        "/auth/send-email-otp";

    public const string SendPhoneOtpEndpoint =
        "/auth/send-phone-otp";

    public const string VerifyEmailOtpEndpoint =
        "/auth/verify-email-otp";

    public const string VerifyPhoneOtpEndpoint =
        "/auth/verify-phone-otp";

    public const string LMSLoginEndpoint =
        "/lms/login";

    public static string BuildURL(string endpoint)
    {
        return BaseURL.TrimEnd('/') + "/" +
               endpoint.TrimStart('/');
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ValidateConfiguration()
    {
        Debug.Log("[APIConfig] Base URL: " + BaseURL);
        Debug.Log("[APIConfig] Register URL: " +
                  BuildURL(RegisterEndpoint));
    }
}