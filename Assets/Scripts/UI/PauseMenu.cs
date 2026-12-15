using UnityEngine;

// Pause menu for the Game scene. Put it on the HUD Canvas (not on the pause panel itself).
//   Esc or Resume: pause / resume
//   Quit:          back to the main menu
// Can't pause while the shop is open, during a scene transition, or while the game is ending.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Tooltip("The pause menu: a dark full-screen overlay with the buttons inside. Hidden until the game is paused.")]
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

    // Hook to the Resume button
    public void Resume()
    {
        if (!IsPaused || SceneTransition.IsTransitioning) return;

        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        if (music != null) music.UnPause();
    }

    // Hook to the Quit to Main Menu button
    public void QuitToMainMenu()
    {
        if (SceneTransition.IsTransitioning) return;

        // Stays paused behind the wipe; the transition un-pauses once the main menu has loaded
        SceneTransition.LoadScene(mainMenuSceneName);
    }
}