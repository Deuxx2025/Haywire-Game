using System.Collections;
using UnityEngine;

// What the end screen shows. Filled in by GameEndManager just before the scene changes.
public static class GameResult
{
    public static bool Survived;
    public static int Score;
    public static int RoundReached;
}

// Both endings of a run. Put it on an empty object in the Game scene.
//   End of the exit round (10): the exit door appears, with a message at the bottom of the
//     screen that disappears after a few rounds. The door stays.
//   Player reaches the door: they vanish, every enemy blows up, explosions fill the screen,
//     it fades to black and the end screen says "You survived".
//   Player dies: one second later, the end screen says "You died".
public class GameEndManager : MonoBehaviour
{
    public static GameEndManager Instance { get; private set; }

    [Header("References")]
    public RoundSpawnManager spawner;
    public GameObject player;
    [Tooltip("The exit door, already placed in the map. It's hidden until the exit round ends.")]
    public GameObject exitDoor;
    [Tooltip("The message at the bottom of the screen (e.g. \"An exit has appeared!\"). Hidden until then.")]
    public GameObject exitMessage;

    [Header("Exit")]
    [Tooltip("The door appears at the end of this round.")]
    public int exitRound = 10;
    [Tooltip("How many rounds the message stays on screen.")]
    public int messageRounds = 3;
    [Tooltip("Optional effect played where the door appears (a puff of smoke, an explosion...).")]
    public GameObject doorAppearEffect;

    [Header("Escape sequence")]
    [Tooltip("Explosion effects spawned all over the screen (with OneShotEffect on them). One is picked at random each time.")]
    public GameObject[] explosionPrefabs;
    [Tooltip("Seconds between explosions.")]
    public float explosionInterval = 0.1f;
    [Tooltip("Random size range of the explosions.")]
    public Vector2 explosionSize = new Vector2(1f, 2.5f);
    [Tooltip("Seconds of explosions before the screen starts fading to black.")]
    public float explosionsBeforeFade = 1.5f;
    [Tooltip("Seconds the fade to black takes. The explosions keep going during it.")]
    public float fadeDuration = 1.2f;

    [Header("Death")]
    [Tooltip("Seconds between dying and the transition to the end screen.")]
    public float deathDelay = 1f;

    [Header("End scene")]
    public string endSceneName = "EndScreen";

    [Tooltip("One is picked at random for each explosion.")]
    public AudioClip[] explosionSounds;

    int scoreAtStart;
    int messageShownAtRound = -1;
    bool ending;
    public bool IsEnding => ending;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        // DataManager keeps its points between runs, so the score of THIS run is the difference
        scoreAtStart = DataManager.Instance != null ? DataManager.Instance.points : 0;

        if (exitDoor != null) exitDoor.SetActive(false);
        if (exitMessage != null) exitMessage.SetActive(false);
    }

    void Update()
    {
        // The message goes away after its rounds (shown after round 10 -> visible in rounds 11, 12 and 13)
        if (exitMessage != null && exitMessage.activeSelf && messageShownAtRound >= 0 &&
            spawner != null && spawner.currentRound > messageShownAtRound + messageRounds)
        {
            exitMessage.SetActive(false);
        }
    }

    // ---------- The exit ----------

    // RoundSpawnManager calls this every time a round ends
    public void OnRoundComplete(int round)
    {
        if (round != exitRound || exitDoor == null || exitDoor.activeSelf) return;

        exitDoor.SetActive(true);

        if (doorAppearEffect != null)
            Instantiate(doorAppearEffect, exitDoor.transform.position, Quaternion.identity);

        if (exitMessage != null)
        {
            exitMessage.SetActive(true);
            messageShownAtRound = round;
        }
    }

    // ExitDoor calls this when the player touches it
    public void PlayerEscaped()
    {
        if (ending) return;
        ending = true;

        SaveResult(true);
        StartCoroutine(EscapeSequence());
    }

    IEnumerator EscapeSequence()
    {
        if (spawner != null) spawner.StopRounds();
        if (exitMessage != null) exitMessage.SetActive(false);
        if (player != null) player.SetActive(false);   // the farmer is out

        // Every robot goes up with the datacenter (no points, the score is already saved)
        foreach (Enemy enemy in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
            enemy.Die(false);

        StartCoroutine(SpawnExplosions());   // keeps going until the scene changes

        yield return new WaitForSecondsRealtime(explosionsBeforeFade);
        SceneTransition.FadeAndLoad(endSceneName, fadeDuration);
    }

    IEnumerator SpawnExplosions()
    {
        Camera cam = Camera.main;

        while (true)
        {
            if (cam != null && explosionPrefabs != null && explosionPrefabs.Length > 0)
            {
                GameObject prefab = explosionPrefabs[Random.Range(0, explosionPrefabs.Length)];

                if (prefab != null)
                {
                    // A random spot on screen
                    Vector3 position = cam.ViewportToWorldPoint(new Vector3(Random.value, Random.value, 0f));
                    position.z = 0f;

                    GameObject fx = Instantiate(prefab, position, Quaternion.identity);
                    fx.transform.localScale *= Random.Range(explosionSize.x, explosionSize.y);
                    if (explosionSounds != null && explosionSounds.Length > 0)
                        SoundManager.Play(explosionSounds[Random.Range(0, explosionSounds.Length)], 0.8f, 0.15f);
                }
            }

            yield return new WaitForSecondsRealtime(explosionInterval);
        }
    }

    // ---------- Death ----------

    // MeowlMovement calls this when HP reaches 0
    public void PlayerDied()
    {
        if (ending) return;
        ending = true;

        SaveResult(false);
        if (spawner != null) spawner.StopRounds();

        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        yield return new WaitForSecondsRealtime(deathDelay);
        SceneTransition.LoadScene(endSceneName);
    }

    void SaveResult(bool survived)
    {
        int points = DataManager.Instance != null ? DataManager.Instance.points : 0;

        GameResult.Survived = survived;
        GameResult.Score = points - scoreAtStart;
        GameResult.RoundReached = spawner != null ? spawner.currentRound : 0;
    }
}