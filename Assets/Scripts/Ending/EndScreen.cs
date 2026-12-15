using TMPro;
using UnityEngine;

// The end screen scene, used for both endings. Put it on the Canvas of the EndScreen scene.
// It reads what happened from GameResult (filled in by GameEndManager).
public class EndScreen : MonoBehaviour
{
    [Header("Texts")]
    public TMP_Text titleText;
    public TMP_Text scoreText;
    [Tooltip("Optional.")]
    public TMP_Text roundText;

    [Header("Title colour")]
    public Color survivedColor = new Color(0.3f, 0.9f, 0.3f);

    [Header("Newspaper")]
    public UnityEngine.UI.Image newspaper;
    public Sprite survivedNewspaper;
    public Sprite diedNewspaper;

    [Header("Wording ({0} is replaced by the number)")]
    public string survivedTitle = "You survived";
    public string diedTitle = "You died";
    public string scoreFormat = "Score: {0}";
    public string roundFormat = "Round reached: {0}";

    [Header("Keyboard")]
    [Tooltip("Enter (either Enter key) goes back to the main menu.")]
    public bool enterForMainMenu = true;
    [Tooltip("Seconds after the screen appears before Enter works, so it can't be skipped by accident.")]
    public float enterDelay = 0.75f;
    [Tooltip("Scene that Enter goes back to.")]
    public string mainMenuSceneName = "MainMenu";

    [Header("Ambience")]
    public AudioSource ambience;
    public AudioClip survivedAmbience;
    public AudioClip diedAmbience;

    float enterAllowedAt;

    void Update()
    {
        if (!enterForMainMenu || Time.unscaledTime < enterAllowedAt) return;
        if (SceneTransition.IsTransitioning) return;   // still wiping in, or already leaving

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            BackToMenu();
    }

    void Start()
    {
        enterAllowedAt = Time.unscaledTime + enterDelay;

        bool survived = GameResult.Survived;

        if (titleText != null) titleText.text = survived ? survivedTitle : diedTitle;
        if (titleText != null && survived) titleText.color = survivedColor;
        if (scoreText != null) scoreText.text = string.Format(scoreFormat, GameResult.Score);
        if (roundText != null) roundText.text = string.Format(roundFormat, GameResult.RoundReached-1);
        if (newspaper != null) newspaper.sprite = survived ? survivedNewspaper : diedNewspaper;
        if (ambience != null)
        {
            ambience.clip = survived ? survivedAmbience : diedAmbience;
            ambience.loop = true;
            ambience.Play();
        }
    }

    // Hook these to the buttons' On Click
    public void BackToMenu() => SceneTransition.LoadScene(mainMenuSceneName);
}