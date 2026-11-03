using UnityEngine;
public static class ApiSession {
    const string TokenKey = "game_api_token";
    public static string Token {
        get => PlayerPrefs.GetString(TokenKey, "");
        set { PlayerPrefs.SetString(TokenKey, value ?? ""); PlayerPrefs.Save(); }
    }
    public static void SetToken(string token) => Token = token;
    public static void ClearToken() => Token = "";
}
