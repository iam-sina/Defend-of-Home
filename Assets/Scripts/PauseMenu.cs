using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused = false;

    public GameObject pausePanel;
    public string menuSceneName = "MainMenu";

    void Awake()
    {
        IsPaused = false;   // static values survive scene loads, so reset it
    }

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void OnDestroy()
    {
        IsPaused = false;
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        // No pausing after the match is over (the game over panel has its own buttons)
        if (GameManager.Instance != null && GameManager.Instance.gameOver) return;

        if (IsPaused) Resume();
        else Pause();

        if (HowToPlay.IsShowing) return;

        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        // ...rest stays the same
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
        pausePanel.transform.SetAsLastSibling();   // draw on top of the HUD
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    public void GoToMainMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
    }
}