using TMPro;
using UnityEngine;

public class StatsUIManager : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private TextMeshProUGUI bestTimeText;
    [SerializeField] private TextMeshProUGUI furthestLevelText;
    [SerializeField] private TextMeshProUGUI favoriteCategoryText;
    [SerializeField] private TextMeshProUGUI bestRankText;

    [Header("Homepage")]
    [SerializeField] private TextMeshProUGUI lastPlayedText;

    private async void Start()
    {
        var stats = await AuthManager.Instance.GetPlayerStats();

        if (stats != null)
        {
            DisplayStats(stats);
        }
        else
        {
            Debug.LogError("Failed to load player stats.");
        }
    }

    private void DisplayStats(AuthManager.PlayerStatsResponse stats)
    {
        // 1. BEST TIME (Overall)
        if (stats.totals.best_duration_ms > 0)
        {
            float seconds = stats.totals.best_duration_ms / 1000f;
            bestTimeText.text = $"Best Time: {seconds:F2}s";
        }
        else
        {
            bestTimeText.text = "No runs completed";
        }

        // 2. FAVORITE CATEGORY (Most levels cleared) & BEST RANK (Lowest number)
        string favoriteCat = "None";
        int maxCleared = 0;

        int bestRank = int.MaxValue;
        string bestRankCategory = "";

        AuthManager.FurthestLevel overallFurthest = null;
        string furthestCategoryName = "";

        foreach (var cat in stats.categories)
        {
            // Find Favorite
            if (cat.levels_cleared > maxCleared)
            {
                maxCleared = cat.levels_cleared;
                favoriteCat = cat.name;
            }

            // Find Best Rank (Parse the string safely, ignoring nulls or empty strings)
            if (!string.IsNullOrEmpty(cat.rank) && int.TryParse(cat.rank, out int currentRank))
            {
                if (currentRank < bestRank)
                {
                    bestRank = currentRank;
                    bestRankCategory = cat.code;
                }
            }

            // Optional: Grab the furthest level from their favorite category to display
            if (favoriteCat == cat.name && cat.furthest != null && cat.furthest.number > 0)
            {
                overallFurthest = cat.furthest;
                furthestCategoryName = cat.code;
            }
        }

        favoriteCategoryText.text = favoriteCat;

        // 3. BEST RANK 
        if (bestRank == int.MaxValue)
        {
            bestRankText.text = "Unranked";
        }
        else
        {
            bestRankText.text = $"#{bestRank} (in {bestRankCategory})";
        }

        // 4. FURTHEST LEVEL
        if (overallFurthest != null && overallFurthest.number > 0)
        {
            // Capitalize the difficulty string (e.g. "medium" -> "Medium")
            string diff = char.ToUpper(overallFurthest.difficulty[0]) + overallFurthest.difficulty.Substring(1);
            furthestLevelText.text = $"{furthestCategoryName} {diff} Level {overallFurthest.number}";
        }
        else
        {
            furthestLevelText.text = "Not started";
        }

        if (lastPlayedText != null && overallFurthest.number > 0)
        {
            lastPlayedText.text = $"Last Played: {furthestCategoryName} Level {overallFurthest.number}";
        }
        else
        {
            if (lastPlayedText != null)
            {
                lastPlayedText.text = "Begin with PGT Level 1";
            }
        }

    }
}