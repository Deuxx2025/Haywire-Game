using TMPro;
using UnityEngine;

public class Cheats : MonoBehaviour
{
    public static bool Invulnerable { get; private set; }

    [Tooltip("Untick to turn every cheat off.")]
    public bool cheatsEnabled = true;

    [Header("Keys")]
    public KeyCode invulnerableKey = KeyCode.F1;
    public KeyCode skipToExitKey = KeyCode.F2;

    [Header("References")]
    public RoundSpawnManager spawner;
    public GameEndManager gameEnd;
    [Tooltip("Optional: a small text that shows INVULNERABLE while that cheat is on.")]
    public TMP_Text statusText;

    void Start()
    {
        Invulnerable = false;   // every run starts without cheats
        UpdateStatusText();
    }

    void OnDestroy()
    {
        Invulnerable = false;
    }

    void Update()
    {
        if (!cheatsEnabled) return;

        // Not while a menu is open, during a transition, or once the game is ending
        if (RoundShop.IsOpen || PauseMenu.IsPaused || SceneTransition.IsTransitioning) return;
        if (gameEnd != null && gameEnd.IsEnding) return;

        if (Input.GetKeyDown(invulnerableKey))
        {
            Invulnerable = !Invulnerable;
            UpdateStatusText();
            Debug.Log($"CHEATS ENABLED");
        }

        if (Input.GetKeyDown(skipToExitKey) && spawner != null)
        {
            int exitRound = gameEnd != null ? gameEnd.exitRound : 10;

            if (spawner.currentRound <= exitRound)
            {
                spawner.SkipToAfterRound(exitRound);
                Debug.Log($"CHEATS ENABLED");
            }
        }
    }

    void UpdateStatusText()
    {
        if (statusText != null)
            statusText.text = Invulnerable ? "CHEATS ENABLED" : "";
    }
}