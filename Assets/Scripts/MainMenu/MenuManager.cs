using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Put this on an empty GameObject in your menu scene.
/// The Auth, Login and Sign up panels are used twice: first for Player 1,
/// and again for Player 2 when "Start new game" is pressed.
/// </summary>
public class MenuManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] GameObject titlePanel;
    [SerializeField] GameObject authPanel;      // Log in / Sign up / Play as guest
    [SerializeField] GameObject loginPanel;
    [SerializeField] GameObject signupPanel;
    [SerializeField] GameObject menuPanel;      // Main menu
    [SerializeField] GameObject settingsPanel;
    [SerializeField] GameObject historyPanel;
    [SerializeField] GameObject boardPanel;
    [SerializeField] GameObject adminPanel;
    [SerializeField] GameObject adminButton;   // on the main menu, hidden for non-admins

    [Header("Login / Sign up inputs")]
    [SerializeField] TMP_InputField loginUser;
    [SerializeField] TMP_InputField loginPass;
    [SerializeField] TMP_Text loginError;
    [SerializeField] TMP_InputField signupUser;
    [SerializeField] TMP_InputField signupPass;
    [SerializeField] TMP_Text signupError;

    [Header("Auth panel extras (optional but recommended)")]
    [SerializeField] TMP_Text authTitle;          // shows "Player 1" or "Player 2"
    [SerializeField] GameObject authBackButton;   // only visible while choosing Player 2

    [Header("Main menu")]
    [SerializeField] TMP_Text whoLabel;
    [SerializeField] GameObject matchHistoryButton;  // hidden for guests

    [Header("Lists")]
    [SerializeField] TMP_Text historyText;
    [SerializeField] TMP_Text boardText;

    [Header("Scenes")]
    [SerializeField] string gameSceneName = "GameScene";

    GameObject[] allPanels;
    GameObject current;
    bool choosingPlayer2;   // false = the screens are for Player 1, true = for Player 2

    void Awake()
    {
        allPanels = new[] { titlePanel, authPanel, loginPanel, signupPanel, menuPanel,
                    settingsPanel, historyPanel, boardPanel, adminPanel };
    }

    void Start()
    {
        // Coming back from the game scene: skip the title and login screens.
        if (PlayerSession.HasSession) ShowMainMenu();
        else Show(titlePanel);
    }

    void Update()
    {
        // "Press any key" on the title screen (a mouse click or touch also counts)
        if (current == titlePanel && Input.anyKeyDown) OpenAuth();
    }

    void Show(GameObject panel)
    {
        foreach (var p in allPanels) if (p != null) p.SetActive(p == panel);
        current = panel;
    }

    // ---------- Auth / Login / Sign up (used for Player 1 AND Player 2) ----------
    void OpenAuth()
    {
        if (authTitle != null) authTitle.text = choosingPlayer2 ? "Player 2" : "Welcome, soldier";
        if (authBackButton != null) authBackButton.SetActive(choosingPlayer2);
        Show(authPanel);
    }

    public void BackToAuth() { OpenAuth(); }

    public void OpenLogin()
    {
        loginUser.text = ""; loginPass.text = ""; loginError.text = "";
        Show(loginPanel);
    }

    public void OpenSignup()
    {
        signupUser.text = ""; signupPass.text = ""; signupError.text = "";
        Show(signupPanel);
    }

    public void PlayAsGuest()
    {
        Debug.Log("PlayAsGuest pressed | choosingPlayer2=" + choosingPlayer2);
        if (choosingPlayer2) { PlayerSession.SetPlayer2Guest(); LoadGame(); }
        else { PlayerSession.PlayAsGuest(); ShowMainMenu(); }
    }

    public void SubmitLogin()
    {
        string account;
        string error = SaveSystem.Authenticate(loginUser.text, loginPass.text, out account);
        if (error != null) { loginError.text = error; return; }

        if (choosingPlayer2)
        {
            if (PlayerSession.IsLoggedIn && account.Equals(PlayerSession.Username, StringComparison.OrdinalIgnoreCase))
            { loginError.text = "That account is already Player 1."; return; }
            PlayerSession.SetPlayer2Account(account);
            LoadGame();
        }
        else
        {
            PlayerSession.LoginAs(account);
            ShowMainMenu();
        }
    }

    public void SubmitSignup()
    {
        string error = SaveSystem.SignUp(signupUser.text, signupPass.text);
        if (error != null) { signupError.text = error; return; }

        string name = signupUser.text.Trim();
        if (choosingPlayer2) { PlayerSession.SetPlayer2Account(name); LoadGame(); }
        else { PlayerSession.LoginAs(name); ShowMainMenu(); }
    }

    // Wire this to the Back button on the Auth panel (only shown for Player 2).
    public void CancelPlayer2() { ShowMainMenu(); }

    // ---------- Main menu ----------
    public void ShowMainMenu()
    {
        choosingPlayer2 = false;
        PlayerSession.ClearPlayer2();   // every new match asks for Player 2 again
        Debug.Log("ShowMainMenu | IsGuest=" + PlayerSession.IsGuest + " | Username=" + PlayerSession.Username + " | IsLoggedIn=" + PlayerSession.IsLoggedIn);
        whoLabel.text = PlayerSession.IsGuest ? "Playing as guest" : "Signed in as " + PlayerSession.Username;
        matchHistoryButton.SetActive(PlayerSession.IsLoggedIn);   // guests don't see it
        if (adminButton != null) adminButton.SetActive(SaveSystem.IsPlayer1Admin());
        Show(menuPanel);
    }

    // "Start new game": show the Auth panel again, this time for Player 2.
    public void StartNewGame()
    {
        Debug.Log("StartNewGame pressed");
        choosingPlayer2 = true;
        OpenAuth();
    }

    public void OpenSettings() { Show(settingsPanel); }   // intentionally empty for now

    public void OpenHistory()
    {
        if (!PlayerSession.IsLoggedIn) return;            // extra safety
        var list = SaveSystem.GetHistory(PlayerSession.Username);
        var sb = new StringBuilder();
        if (list.Count == 0) sb.Append("No matches yet. Start a new game to play one.");
        for (int i = 0; i < list.Count; i++)
        {
            var m = list[i];
            string opponent = string.IsNullOrEmpty(m.opponent) ? "unknown" : m.opponent;
            sb.AppendLine("#" + (list.Count - i) + "   " + m.result + "   " + m.score + " - " + m.opponentScore
                          + "   vs " + opponent + "   " + m.date);
        }
        historyText.text = sb.ToString();
        Show(historyPanel);
    }

    public void OpenLeaderboard()
    {
        var list = SaveSystem.GetLeaderboard(10);
        var sb = new StringBuilder();
        if (list.Count == 0) sb.Append("No scores yet. Be the first.");
        for (int i = 0; i < list.Count; i++)
            sb.AppendLine((i + 1) + ".  " + list[i].player + "    " + list[i].score + " pts");
        boardText.text = sb.ToString();
        Show(boardPanel);
    }

    public void ExitGame()
    {
        PlayerSession.Clear();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void LoadGame()
    {
        Debug.Log("LoadGame -> scene '" + gameSceneName + "'");
        SceneManager.LoadScene(gameSceneName);
    }
    public void OpenAdmin()
    {
        if (!SaveSystem.IsPlayer1Admin()) return;   // extra safety
        Show(adminPanel);
    }
}