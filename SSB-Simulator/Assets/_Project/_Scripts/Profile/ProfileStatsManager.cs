using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

public class ProfileStatsManager : MonoBehaviour
{
    private const string BaseUrl = "https://gameapi.veerashrayaacademy.com/api/v1";
    public static ProfileStatsManager Instance { get; private set; }
    public PlayerStatsResponse CurrentStats { get; private set; }
    public string LastError { get; private set; } = "";
    public bool IsLoading { get; private set; }

    [Serializable] public class PlayerStatsResponse
    {
        public CategoryStat[] categories;
        public StatsTotals totals;
        public PlayerStatsResponse data;
    }
    [Serializable] public class StatsTotals { public int levels_cleared; public int best_duration_ms; }
    [Serializable] public class CategoryStat
    {
        public string code;
        public string name;
        public int levels_cleared;
        public int best_duration_ms;
        public int total_duration_ms;
        public FurthestProgress furthest;
        public int rank;
    }
    [Serializable] public class FurthestProgress { public string difficulty; public int number; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public async Task<bool> RefreshStats()
    {
        if (IsLoading) return false;
        IsLoading = true;
        LastError = "";

        string token = AuthManager.Instance != null ? AuthManager.Instance.CurrentBearerToken : "";
        if (string.IsNullOrWhiteSpace(token)) token = PlayerPrefs.GetString("auth_token", "");
        if (string.IsNullOrWhiteSpace(token))
        {
            LastError = "Login session not found. Please log in again.";
            IsLoading = false;
            return false;
        }

        using (UnityWebRequest request = UnityWebRequest.Get(BaseUrl + "/me/stats"))
        {
            request.timeout = 20;
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + token);
            try
            {
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                string body = request.downloadHandler != null ? request.downloadHandler.text : "";
                if (request.responseCode >= 200 && request.responseCode < 300)
                {
                    PlayerStatsResponse parsed = JsonUtility.FromJson<PlayerStatsResponse>(body);
                    if (parsed != null && parsed.data != null && (parsed.categories == null || parsed.categories.Length == 0))
                        parsed = parsed.data;
                    if (parsed == null || parsed.categories == null)
                    {
                        LastError = "Stats response format was not recognized.";
                        Debug.LogError("[ProfileStats] " + LastError + " Response: " + body);
                        return false;
                    }
                    CurrentStats = parsed;
                    Debug.Log("[ProfileStats] Stats loaded. Categories: " + parsed.categories.Length);
                    return true;
                }

                LastError = request.responseCode == 401
                    ? "Session expired. Please log in again."
                    : "Could not load stats (HTTP " + request.responseCode + ").";
                Debug.LogWarning("[ProfileStats] " + LastError + " Response: " + body);
                return false;
            }
            catch (Exception ex)
            {
                LastError = "Network error while loading stats: " + ex.Message;
                Debug.LogError("[ProfileStats] " + LastError);
                return false;
            }
            finally { IsLoading = false; }
        }
    }

    public CategoryStat GetCategory(string code)
    {
        if (CurrentStats == null || CurrentStats.categories == null) return null;
        foreach (var item in CurrentStats.categories)
            if (item != null && string.Equals(item.code, code, StringComparison.OrdinalIgnoreCase)) return item;
        return null;
    }

    public static string FormatDuration(int milliseconds)
    {
        if (milliseconds <= 0) return "--";
        TimeSpan t = TimeSpan.FromMilliseconds(milliseconds);
        return t.TotalHours >= 1
            ? string.Format("{0:D2}:{1:D2}:{2:D2}", (int)t.TotalHours, t.Minutes, t.Seconds)
            : string.Format("{0:D2}:{1:D2}", (int)t.TotalMinutes, t.Seconds);
    }
}
