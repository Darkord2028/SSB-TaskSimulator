using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class LevelCompletionReporter : MonoBehaviour {
    public ProfileStatsManager statsManager;
    public TMP_Text statusText;
    public UnityEvent onLevelSubmitted;
    bool busy;

    [Serializable] class CompleteBody { public string level_id; public long duration_ms; }

    public void ReportLevelComplete(string levelId, long durationMs) {
        if (!busy) StartCoroutine(Submit(levelId, durationMs));
    }
    IEnumerator Submit(string id, long ms) {
        if (string.IsNullOrWhiteSpace(id)) { SetStatus("Missing server level ID."); yield break; }
        busy=true; SetStatus("Saving progress...");
        yield return ApiClient.Send("POST", ApiConfig.LevelComplete,
            JsonUtility.ToJson(new CompleteBody { level_id=id, duration_ms=Math.Max(0,ms) }), true, (code,json) => {
                if (code >= 200 && code < 300) {
                    SetStatus("Progress saved."); onLevelSubmitted?.Invoke();
                    if (statsManager != null) statsManager.RefreshStats();
                } else SetStatus(code == 401 ? "Session expired. Log in again." : "Save failed (HTTP " + code + ").");
                Debug.Log("[LevelCompletionReporter] " + json);
            });
        busy=false;
    }
    void SetStatus(string s) { if(statusText != null) statusText.text=s; }
}
