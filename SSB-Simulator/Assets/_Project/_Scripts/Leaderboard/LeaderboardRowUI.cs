using UnityEngine;
using TMPro;

public class LeaderboardRowUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI rankText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI timeText;
    [SerializeField] private TextMeshProUGUI levelText;

    public void Setup(int rank, string playerName, int durationMs, string category, int level)
    {
        if (rankText != null) rankText.text = rank.ToString();
        if (nameText != null) nameText.text = playerName;

        if (levelText != null) levelText.text = $"{category} - {level}";

        if (timeText != null)
        {
            System.TimeSpan t = System.TimeSpan.FromMilliseconds(durationMs);
            timeText.text = string.Format("{0:D2}:{1:D2}.{2:D2}", t.Minutes, t.Seconds, t.Milliseconds / 10);
        }
    }
}