using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfileStatsUI : MonoBehaviour
{
    [Header("Service")]
    [SerializeField] private ProfileStatsManager statsManager;

    [Header("Overall")]
    [SerializeField] private TMP_Text totalLevelsClearedText;
    [SerializeField] private TMP_Text overallBestTimeText;

    [Header("PGT")]
    [SerializeField] private TMP_Text pgtLevelsText;
    [SerializeField] private TMP_Text pgtBestTimeText;
    [SerializeField] private TMP_Text pgtTotalTimeText;
    [SerializeField] private TMP_Text pgtRankText;
    [SerializeField] private TMP_Text pgtFurthestText;

    [Header("HGT")]
    [SerializeField] private TMP_Text hgtLevelsText;
    [SerializeField] private TMP_Text hgtBestTimeText;
    [SerializeField] private TMP_Text hgtTotalTimeText;
    [SerializeField] private TMP_Text hgtRankText;
    [SerializeField] private TMP_Text hgtFurthestText;

    [Header("CT")]
    [SerializeField] private TMP_Text ctLevelsText;
    [SerializeField] private TMP_Text ctBestTimeText;
    [SerializeField] private TMP_Text ctTotalTimeText;
    [SerializeField] private TMP_Text ctRankText;
    [SerializeField] private TMP_Text ctFurthestText;

    [Header("FGT")]
    [SerializeField] private TMP_Text fgtLevelsText;
    [SerializeField] private TMP_Text fgtBestTimeText;
    [SerializeField] private TMP_Text fgtTotalTimeText;
    [SerializeField] private TMP_Text fgtRankText;
    [SerializeField] private TMP_Text fgtFurthestText;

    [Header("Status / Refresh")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button refreshButton;
    private bool refreshing;

    private void Awake()
    {
        if (statsManager == null) statsManager = ProfileStatsManager.Instance;
        if (refreshButton != null)
        {
            refreshButton.onClick.RemoveListener(RefreshStats);
            refreshButton.onClick.AddListener(RefreshStats);
        }
    }

    private void Start() { RefreshStats(); }

    public async void RefreshStats()
    {
        if (refreshing) return;
        if (statsManager == null) statsManager = ProfileStatsManager.Instance;
        if (statsManager == null) { SetStatus("ProfileStatsManager missing. Add it to the scene."); return; }

        refreshing = true;
        if (refreshButton != null) refreshButton.interactable = false;
        SetStatus("Loading stats from server...");
        bool success = await statsManager.RefreshStats();
        if (this == null) return;
        refreshing = false;
        if (refreshButton != null) refreshButton.interactable = true;

        if (success) { Render(statsManager.CurrentStats); SetStatus("Stats synced with server."); }
        else SetStatus(statsManager.LastError);
    }

    private void Render(ProfileStatsManager.PlayerStatsResponse stats)
    {
        if (stats == null) return;
        Set(totalLevelsClearedText, stats.totals != null ? stats.totals.levels_cleared.ToString() : SumLevels(stats).ToString());
        Set(overallBestTimeText, stats.totals != null
            ? ProfileStatsManager.FormatDuration(stats.totals.best_duration_ms) : FindBest(stats));

        RenderCategory("PGT", pgtLevelsText, pgtBestTimeText, pgtTotalTimeText, pgtRankText, pgtFurthestText);
        RenderCategory("HGT", hgtLevelsText, hgtBestTimeText, hgtTotalTimeText, hgtRankText, hgtFurthestText);
        RenderCategory("CT", ctLevelsText, ctBestTimeText, ctTotalTimeText, ctRankText, ctFurthestText);
        RenderCategory("FGT", fgtLevelsText, fgtBestTimeText, fgtTotalTimeText, fgtRankText, fgtFurthestText);
    }

    private void RenderCategory(string code, TMP_Text levels, TMP_Text best, TMP_Text total, TMP_Text rank, TMP_Text furthest)
    {
        var c = statsManager.GetCategory(code);
        if (c == null) { Set(levels, "0"); Set(best, "--"); Set(total, "00:00"); Set(rank, "--"); Set(furthest, "--"); return; }
        Set(levels, c.levels_cleared.ToString());
        Set(best, ProfileStatsManager.FormatDuration(c.best_duration_ms));
        Set(total, c.total_duration_ms <= 0 ? "00:00" : ProfileStatsManager.FormatDuration(c.total_duration_ms));
        Set(rank, c.levels_cleared > 0 && c.rank > 0 ? "#" + c.rank : "--");
        Set(furthest, c.furthest != null && !string.IsNullOrWhiteSpace(c.furthest.difficulty)
            ? c.furthest.difficulty + " " + c.furthest.number : "--");
    }

    private int SumLevels(ProfileStatsManager.PlayerStatsResponse s)
    {
        int total = 0;
        if (s.categories != null) foreach (var c in s.categories) if (c != null) total += c.levels_cleared;
        return total;
    }

    private string FindBest(ProfileStatsManager.PlayerStatsResponse s)
    {
        int best = 0;
        if (s.categories != null)
            foreach (var c in s.categories)
                if (c != null && c.best_duration_ms > 0 && (best == 0 || c.best_duration_ms < best)) best = c.best_duration_ms;
        return ProfileStatsManager.FormatDuration(best);
    }

    private void Set(TMP_Text target, string value) { if (target != null) target.text = value ?? ""; }
    private void SetStatus(string value) { if (statusText != null) statusText.text = value ?? ""; Debug.Log("[ProfileStatsUI] " + value); }

    private void OnDestroy()
    {
        if (refreshButton != null) refreshButton.onClick.RemoveListener(RefreshStats);
    }
}
