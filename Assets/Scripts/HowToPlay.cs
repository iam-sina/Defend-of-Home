using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class HowToPlay : MonoBehaviour
{
    public static bool IsShowing = false;

    public GameObject panel;
    public TMP_Text guideText;
    public KeyCode reopenKey = KeyCode.H;
    public bool onlyFirstMatchPerLaunch = false;   // tick it to skip the guide on rematches

    [Header("Drag the two player objects here")]
    public Player1 player1;
    public Player1 player2;

    private static bool shownBefore = false;
    private string builtText = "";

    void Start()
    {
        builtText = BuildText();

        if (onlyFirstMatchPerLaunch && shownBefore)
        {
            panel.SetActive(false);
            return;
        }
        shownBefore = true;
        Show();
    }

    void Update()
    {
        if (IsShowing)
        {
            if (Input.GetKeyDown(KeyCode.Return)) Close();
            return;
        }

        // Reopen the guide any time with H (not while paused or after game over)
        bool gameOver = GameManager.Instance != null && GameManager.Instance.gameOver;
        if (Input.GetKeyDown(reopenKey) && !PauseMenu.IsPaused && !gameOver) Show();
    }

    public void Show()
    {
        guideText.text = builtText;
        panel.SetActive(true);
        panel.transform.SetAsLastSibling();
        IsShowing = true;
        PauseMenu.IsPaused = true;    // Player1 and WeaponSystem already stop when this is true
        Time.timeScale = 0f;
    }

    public void Close()    // the OK button calls this
    {
        panel.SetActive(false);
        IsShowing = false;
        PauseMenu.IsPaused = false;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        IsShowing = false;
    }

    // ---------- Text ----------

    static string Key(KeyCode k)
    {
        return k.ToString().Replace("Arrow", " Arrow").Replace("Control", "Ctrl").Replace("Alpha", "");
    }

    string PlayerLines(string title, Player1 p)
    {
        if (p == null) return "";
        WeaponSystem w = p.GetComponentInChildren<WeaponSystem>();

        string s = "<b>" + title + "</b>\n";
        s += "Move: " + Key(p.leftKey) + " / " + Key(p.rightKey) +
             "     Jump: " + Key(p.jumpKey) + " (press twice for a double jump)\n";
        s += "Switch aim (enemy / home): " + Key(p.aimSwitchKey);
        if (w != null)
            s += "     Shoot: " + Key(w.shootKey) + "     Switch bullet: " + Key(w.switchBulletKey);
        return s + "\n\n";
    }

    string BuildText()
    {
        GameManager gm = GameManager.Instance;
        string n1 = (gm != null) ? gm.player1Name : "Player 1";
        string n2 = (gm != null) ? gm.player2Name : "Player 2";

        string t = "<b>HOW TO PLAY</b>\n\n";
        t += "<b>Goal:</b> destroy the enemy's home before they destroy yours.\n\n";

        t += PlayerLines("Player 1 - " + n1, player1);
        t += PlayerLines("Player 2 - " + n2, player2);

        WeaponSystem w = (player1 != null) ? player1.GetComponentInChildren<WeaponSystem>() : null;
        int ammo = (w != null) ? w.bouncyMaxShots : 10;
        float reload = (w != null) ? w.bouncyReloadTime : 5f;

        t += "<b>Bullets</b>\n";
        t += "Normal bullet: unlimited, disappears when it hits something.\n";
        t += "Bouncy bullet: bounces off floors and walls. Limited to " + ammo +
             " shots, then it reloads for " + reload.ToString("0") + " seconds.\n\n";

        t += "<b>Aiming:</b> your gun aims automatically. Switch between the enemy player and the enemy home.\n";
        t += "<b>Healing:</b> stand on a healing platform to recover health.\n";
        t += "<b>Respawn:</b> if you die you come back after a few seconds.\n\n";

        if (gm != null)
        {
            t += "<b>Score:</b> +" + gm.hitScore + " per hit, +" + gm.killScore + " per kill, " +
                 gm.deathScore + " per death, +" + gm.homeDestroyScore + " for destroying the home.\n\n";
        }

        t += "ESC = pause menu     " + Key(reopenKey) + " = show this guide again\n";
        t += "Press Enter to start!";
        return t;
    }
}