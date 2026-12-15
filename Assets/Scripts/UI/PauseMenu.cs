using UnityEngine;

public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    public GameObject pausePanel;
    public string mainMenuSceneName = "MainMenu";
    public AudioSource music;

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    void OnDestroy()
    {
        // Leaving the Game scene (quit to menu): never leave the game paused
        if (IsPaused)
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }
    }

    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || SceneTransition.IsTransitioning) return;

        if (IsPaused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (IsPaused || RoundShop.IsOpen) return;
        if (GameEndManager.Instance != null && GameEndManager.Instance.IsEnding) return;

        IsPaused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
        if (music != null) music.Pause();
    }

    public void Resume()
    {
        if (!IsPaused || SceneTransition.IsTransitioning) return;

        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        if (music != null) music.UnPause();
    }

    public void QuitToMainMenu()
    {
        if (SceneTransition.IsTransitioning) return;

        SceneTransition.LoadScene(mainMenuSceneName);
    }
}