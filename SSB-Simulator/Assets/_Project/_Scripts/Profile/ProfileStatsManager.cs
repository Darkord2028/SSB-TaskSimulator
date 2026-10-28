using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ProfileStatsManager : MonoBehaviour {
    public TMP_Text statusText, totalLevelsText, totalTimeText;
    public Transform statsContainer;
    public TMP_Text statRowPrefab;
    public bool loadOnEnable = true;

    [Serializable] public class Response { public List<CategoryStat> categories; public string message; }
    [Serializable] public class CategoryStat {
        public string code, name;
        public int levels_cleared;
        public long best_duration_ms, total_duration_ms;
        public Furthest furthest;
        public int rank;
    }
    [Serializable] public class Furthest { public string difficulty; public int number; }

    void OnEnable() { if (loadOnEnable) RefreshStats(); }
    public void RefreshStats() { StartCoroutine(LoadStats()); }

    IEnumerator LoadStats() {
        SetStatus("Loading stats...");
        yield return ApiClient.Send("GET", ApiConfig.MeStats, null, true, (code,json) => {
            if (code == 200) {
                try { Render(JsonUtility.FromJson<Response>(json)); SetStatus(""); }
                catch (Exception e) { SetStatus("Could not parse stats."); Debug.LogError(e + "\n" + json); }
            } else SetStatus(code == 401 ? "Session expired. Please log in again." : "Stats failed (HTTP " + code + ").");
        });
    }

    void Render(Response data) {
        if (statsContainer != null)
            for (int i=statsContainer.childCount-1; i>=0; i--) Destroy(statsContainer.GetChild(i).gameObject);
        if (data == null || data.categories == null) return;
        int totalLevels=0; long totalMs=0;
        foreach (var s in data.categories) {
            totalLevels += s.levels_cleared; totalMs += s.total_duration_ms;
            if (statsContainer != null && statRowPrefab != null) {
                var row = Instantiate(statRowPrefab, statsContainer);
                string furthest = s.furthest == null ? "—" : s.furthest.difficulty + " " + s.furthest.number;
                row.text = $"{s.name} ({s.code})\nLevels cleared: {s.levels_cleared}\nBest: {Fmt(s.best_duration_ms)} | Total: {Fmt(s.total_duration_ms)}\nFurthest: {furthest} | Rank: {(s.rank > 0 ? s.rank.ToString() : "—")}";
            }
        }
        if (totalLevelsText != null) totalLevelsText.text = "Total levels cleared: " + totalLevels;
        if (totalTimeText != null) totalTimeText.text = "Total time: " + Fmt(totalMs);
    }
    static string Fmt(long ms) {
        if (ms <= 0) return "—";
        var t = TimeSpan.FromMilliseconds(ms);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes:00}:{t.Seconds:00}.{t.Milliseconds/100}";
    }
    void SetStatus(string s) { if (statusText != null) statusText.text = s; }
}
