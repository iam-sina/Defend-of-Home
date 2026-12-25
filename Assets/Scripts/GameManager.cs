using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Players")]
    public GameObject player1;
    public GameObject player2;
    [HideInInspector] public string player1Name;
    [HideInInspector] public string player2Name;

    [Header("UI")]
    public Text timerText;
    public GameObject gameOverPanel;
    public TMP_Text winnerText;
    public Text player1NameLabel;
    public Text player2NameLabel;
    public Text player1ScoreText;
    public Text player2ScoreText;

    [Header("Scoring")]
    public int hitScore = 10;
    public int killScore = 100;
    public int deathScore = -100;
    public int homeHitScore = 5;
    public int homeDestroyScore = 500;

    [Header("Scenes")]
    public string menuSceneName = "MainMenu";

    [HideInInspector] public PlayerStats stats1 = new PlayerStats();
    [HideInInspector] public PlayerStats stats2 = new PlayerStats();
    [HideInInspector] public float matchTime = 0f;
    [HideInInspector] public bool gameOver = false;
    private System.DateTime matchStart;
    private UserInfo user1, user2;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        matchStart = System.DateTime.Now;

        user1 = SaveSystem.GetPlayer1User();
        user2 = SaveSystem.GetPlayer2User();
        player1Name = user1.username;
        player2Name = user2.username;
        stats1.playerName = player1Name;
        stats2.playerName = player2Name;
    }

    void Start()
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (player1NameLabel != null) player1NameLabel.text = player1Name;
        if (player2NameLabel != null) player2NameLabel.text = player2Name;
        UpdateScoreUI();
    }

    void Update()
    {
        if (gameOver) return;

        matchTime += Time.deltaTime;
        if (timerText != null) timerText.text = FormatTime(matchTime);
    }

    string FormatTime(float t)
    {
        int minutes = (int)(t / 60f);
        int seconds = (int)(t % 60f);
        return string.Format("{0:00}:{1:00}", minutes, seconds);
    }

    // ---------- SCORING ----------

    PlayerStats StatsFor(GameObject p)
    {
        if (p == player1) return stats1;
        if (p == player2) return stats2;
        return null;
    }

    // attacker's bullet hit an enemy player
    public void PlayerHit(GameObject attacker)
    {
        if (gameOver) return;
        PlayerStats s = StatsFor(attacker);
        if (s == null) return;
        s.hits++;
        s.score += hitScore;
        UpdateScoreUI();
    }

    // victim died. attacker is null if they fell off the map
    public void PlayerKilled(GameObject attacker, GameObject victim)
    {
        if (gameOver) return;

        PlayerStats v = StatsFor(victim);
        if (v != null)
        {
            v.deaths++;
            v.score += deathScore;
        }

        PlayerStats a = StatsFor(attacker);
        if (a != null && attacker != victim)
        {
            a.kills++;
            a.score += killScore;
        }
        UpdateScoreUI();
    }

    public void HomeHit(GameObject attacker)
    {
        if (gameOver) return;
        PlayerStats s = StatsFor(attacker);
        if (s == null) return;
        s.homeHits++;
        s.score += homeHitScore;
        UpdateScoreUI();
    }

    void UpdateScoreUI()
    {
        if (player1ScoreText != null)
            player1ScoreText.text = player1Name + "  Score: " + stats1.score +
                                    "\n  K/D: " + stats1.kills + "/" + stats1.deaths;

        if (player2ScoreText != null)
            player2ScoreText.text = player2Name + "  Score: " + stats2.score +
                                    "\n  K/D: " + stats2.kills + "/" + stats2.deaths;
    }

    // ---------- GAME OVER ----------

    public void HomeDestroyed(GameObject homeOwner)
    {
        if (gameOver) return;

        GameObject winnerObject = (homeOwner == player1) ? player2 : player1;
        string winner = (winnerObject == player1) ? player1Name : player2Name;

        // bonus for destroying the home
        PlayerStats ws = StatsFor(winnerObject);
        if (ws != null) ws.score += homeDestroyScore;
        UpdateScoreUI();

        gameOver = true;
        SaveMatchToDatabase(winnerObject == player1 ? 1 : 2);

        DisablePlayer(player1);
        DisablePlayer(player2);

        if (winnerText != null)
        {
           winnerText.text = winner + " Wins!\nTime: " + FormatTime(matchTime) +
                  "\n" + player1Name + ": " + stats1.score + "  (K/D " + stats1.kills + "/" + stats1.deaths + ")" +
                  "\n" + player2Name + ": " + stats2.score + "  (K/D " + stats2.kills + "/" + stats2.deaths + ")";
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();
        }

        Debug.Log("GAME OVER. Winner: " + winner + " | Time: " + FormatTime(matchTime));
        LogStats(stats1);
        LogStats(stats2);

        Time.timeScale = 0f;
    }
    void SaveMatchToDatabase(int winnerSlot)
    {
        bool ok = Database.SaveMatch(matchStart, System.DateTime.Now, Mathf.RoundToInt(matchTime),
                                    winnerSlot, user1, stats1, user2, stats2);
        Debug.Log(ok ? "Match saved to database." : "Match could NOT be saved, see the error above.");
    }

    void LogStats(PlayerStats s)
    {
        Debug.Log(s.playerName + " | score " + s.score + " | hits " + s.hits +
                  " | kills " + s.kills + " | deaths " + s.deaths + " | homeHits " + s.homeHits);
    }

    void DisablePlayer(GameObject p)
    {
        if (p == null) return;
        Player1 move = p.GetComponent<Player1>();
        if (move != null) move.enabled = false;
        WeaponSystem weapon = p.GetComponentInChildren<WeaponSystem>();
        if (weapon != null) weapon.enabled = false;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}