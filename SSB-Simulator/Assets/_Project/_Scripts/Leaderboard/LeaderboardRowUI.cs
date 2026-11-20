using SSB;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LeaderboardRowUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI levelText;

    [Header("Avatar")]
    [SerializeField] private Image avatarImage;
    [SerializeField] private Sprite defaultAvatarSprite;

    private string _requestedAvatarUrl;

    public void Setup(int rank, string playerName, int durationMs, string category, int level, string profilePictureUrl = null)
    {
        if (rankText != null) rankText.text = rank.ToString();
        if (nameText != null) nameText.text = playerName;

        if (levelText != null) levelText.text = $"{category} - {level}";

        if (timeText != null)
        {
            System.TimeSpan t = System.TimeSpan.FromMilliseconds(durationMs);
            timeText.text = string.Format("{0:D2}:{1:D2}.{2:D2}", t.Minutes, t.Seconds, t.Milliseconds / 10);
        }

        LoadAvatarAsync(profilePictureUrl);
    }

    private async void LoadAvatarAsync(string url)
    {
        if (avatarImage == null) return;

        _requestedAvatarUrl = url;
        avatarImage.sprite = defaultAvatarSprite;

        if (string.IsNullOrWhiteSpace(url)) return;

        Sprite loadedSprite = await ProfilePictureCache.GetLeaderboardAvatarAsync(url);

        if (this == null || avatarImage == null || _requestedAvatarUrl != url)
            return;

        if (loadedSprite != null)
            avatarImage.sprite = loadedSprite;
    }
}