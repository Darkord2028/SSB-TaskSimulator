using System.Collections.Generic;
using System.Threading.Tasks;
using SSB;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class CategoryUI
{
    public string categoryCode; // e.g., "PGT"

    [Header("Panels")]
    [Tooltip("The main container holding the Top 3 and the Scroll View")]
    public GameObject mainDataContainer;
    [Tooltip("The panel to show when there are 0 players on this leaderboard")]
    public GameObject infoPanel;

    [Header("Top 3 Podiums")]
    [Tooltip("Index 0 = Rank 1, Index 1 = Rank 2, Index 2 = Rank 3")]
    public TextMeshProUGUI[] topThreeNames;
    public TextMeshProUGUI[] topThreeTimes;
    public Image[] topThreeAvatars;

    [Header("Scroll View")]
    public Transform scrollViewContent;
}

public class LeaderboardManager : MonoBehaviour
{
    [Header("Category Configuration")]
    [SerializeField] private List<CategoryUI> categoryUIs = new List<CategoryUI>();

    [Header("Prefabs & Fallbacks")]
    [SerializeField] private LeaderboardRowUI rowPrefab;
    [SerializeField] private Sprite defaultAvatarSprite;

    [Header("Boot Settings")]
    [Tooltip("The category to load automatically on Start (e.g., PGT)")]
    [SerializeField] private string defaultCategoryOnStart = "PGT";

    private readonly HashSet<string> _loadedCategories = new HashSet<string>();
    private readonly Dictionary<Image, string> _podiumAvatarRequests = new Dictionary<Image, string>();

    private void Start()
    {
        LoadCategoryData(defaultCategoryOnStart);
    }

    /// <summary>
    /// Call this from your Tab Buttons' OnClick events in the Inspector.
    /// Pass the category string ("PGT", "HGT", "CT", or "FGT") as the parameter.
    /// </summary>
    public async void LoadCategoryData(string categoryCode)
    {
        CategoryUI ui = categoryUIs.Find(x => x.categoryCode == categoryCode);
        if (ui == null)
        {
            Debug.LogError($"[Leaderboard] No UI configured for category: {categoryCode}");
            return;
        }

        if (_loadedCategories.Contains(categoryCode)) return;

        AuthManager.LeaderboardResponse data = await AuthManager.Instance.GetLeaderboard(categoryCode, 1);

        // Guard in case the player left the scene while the request was in flight
        if (this == null) return;

        if (data == null || data.entries == null || data.entries.Length == 0)
        {
            ShowEmptyState(ui);
        }
        else
        {
            _loadedCategories.Add(categoryCode);
            PopulateData(ui, data);
        }
    }

    private void ShowEmptyState(CategoryUI ui)
    {
        ui.mainDataContainer.SetActive(false);
        ui.infoPanel.SetActive(true);
    }

    private void PopulateData(CategoryUI ui, AuthManager.LeaderboardResponse data)
    {
        ui.mainDataContainer.SetActive(true);
        ui.infoPanel.SetActive(false);

        // 1. Populate Top 3
        if (data.top_three != null)
        {
            for (int i = 0; i < 3; i++)
            {
                if (i < data.top_three.Length)
                {
                    var player = data.top_three[i];
                    SetTopThreeData(ui, i, player.name, player.best_duration_ms, player.profile_picture_url);
                }
                else
                {
                    SetTopThreeData(ui, i, "---", 0, null);
                }
            }
        }

        // 2. Clear old scroll view items (in case of a manual refresh)
        foreach (Transform child in ui.scrollViewContent)
        {
            Destroy(child.gameObject);
        }

        // 3. Populate Scroll View (Ranks 4-50)
        foreach (var entry in data.entries)
        {
            if (entry.rank <= 3) continue;

            LeaderboardRowUI newRow = Instantiate(rowPrefab, ui.scrollViewContent);
            newRow.Setup(
                entry.rank,
                entry.name,
                entry.best_duration_ms,
                data.category,
                entry.level,
                entry.profile_picture_url
            );
        }
    }

    private void SetTopThreeData(CategoryUI ui, int index, string playerName, int durationMs, string profilePictureUrl)
    {
        if (ui.topThreeNames != null && index < ui.topThreeNames.Length && ui.topThreeNames[index] != null)
        {
            ui.topThreeNames[index].text = playerName;
        }

        if (ui.topThreeTimes != null && index < ui.topThreeTimes.Length && ui.topThreeTimes[index] != null)
        {
            if (durationMs > 0)
            {
                System.TimeSpan t = System.TimeSpan.FromMilliseconds(durationMs);
                ui.topThreeTimes[index].text = string.Format("{0:D2}:{1:D2}.{2:D2}", t.Minutes, t.Seconds, t.Milliseconds / 10);
            }
            else
            {
                ui.topThreeTimes[index].text = "--:--.--";
            }
        }

        if (ui.topThreeAvatars != null && index < ui.topThreeAvatars.Length && ui.topThreeAvatars[index] != null)
        {
            LoadPodiumAvatarAsync(ui.topThreeAvatars[index], profilePictureUrl);
        }
    }

    private async void LoadPodiumAvatarAsync(Image targetImage, string url)
    {
        _podiumAvatarRequests[targetImage] = url;
        targetImage.sprite = defaultAvatarSprite;

        if (string.IsNullOrWhiteSpace(url)) return;

        Sprite loadedSprite = await ProfilePictureCache.GetLeaderboardAvatarAsync(url);

        if (this == null || targetImage == null) return;
        if (!_podiumAvatarRequests.TryGetValue(targetImage, out string latestUrl) || latestUrl != url) return;

        if (loadedSprite != null)
            targetImage.sprite = loadedSprite;
    }

    /// <summary>
    /// Forces a redownload of the data next time the tab is opened.
    /// Call this after completing a level or uploading a new profile picture.
    /// </summary>
    public void InvalidateCache()
    {
        _loadedCategories.Clear();
    }
}