using TMPro;
using UnityEngine;

/// <summary>
/// UI row that displays one player's leaderboard name and score.
/// </summary>
public class LeaderboardEntity : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI displayText;
    [SerializeField] private Color myColor;

    public int Points { get; private set; }

    private string playerName;

    public void Initialise(string playerName, int points, bool isLocalPlayer)
    {
        this.playerName = playerName;

        if (isLocalPlayer)
        {
            displayText.color = myColor;
        }

        UpdatePoints(points);
    }

    public void UpdatePoints(int points)
    {
        Points = points;

        UpdateText();
    }

    public void UpdateText()
    {
        displayText.text = $"{transform.GetSiblingIndex() + 1}. {playerName} ({Points})";
    }
}
