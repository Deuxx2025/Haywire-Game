using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

// Makes hits feel punchy. Put it on an empty GameObject in the Game scene.
//   Every hit:  small yellow spark + a tiny freeze
//   Every kill: big white spark + a longer freeze + a high-contrast "impact frame"
// Enemy.cs calls EnemyHit() and EnemyKilled().
public class HitFeedback : MonoBehaviour
{
    public static HitFeedback Instance { get; private set; }

    [Header("Spark")]
    [Tooltip("Prefab with a Sprite Renderer (your hit sprite) and the HitSpark script.")]
    public HitSpark sparkPrefab;

    [Header("Hit")]
    public Color hitColor = new Color(1f, 0.9f, 0.2f);
    public float hitSize = 1f;
    [Tooltip("Seconds the game freezes on a hit (real time). 0 = no freeze.")]
    public float hitFreeze = 0.03f;
    [Tooltip("Minimum seconds between two hit freezes, so the Assault Rifle doesn't turn the game into a slideshow.")]
    public float hitFreezeCooldown = 0.12f;

    [Header("Kill")]
    public Color killColor = Color.white;
    public float killSize = 2.5f;
    [Tooltip("Seconds the game freezes on a kill (real time). 0 = no freeze.")]
    public float killFreeze = 0.09f;
    [Tooltip("Optional: a Global Volume with the high-contrast look. It's switched on during the kill freeze.")]
    public Volume impactVolume;

    float freezeUntil;        // all in real (unscaled) time
    float impactUntil;
    float nextHitFreezeAllowed;
    Coroutine freezeRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (impactVolume != null)
            impactVolume.weight = 0f;
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        Time.timeScale = 1f;   // never leave the game frozen (e.g. the player dies mid-freeze and the scene changes)
    }

    public void EnemyHit(Vector3 position)
    {
        Spawn(position, hitColor, hitSize);

        if (Time.unscaledTime >= nextHitFreezeAllowed)
        {
            Freeze(hitFreeze, false);
            nextHitFreezeAllowed = Time.unscaledTime + hitFreezeCooldown;
        }
    }

    public void EnemyKilled(Vector3 position)
    {
        Spawn(position, killColor, killSize);
        Freeze(killFreeze, true);
    }

    void Spawn(Vector3 position, Color color, float size)
    {
        if (sparkPrefab == null) return;

        HitSpark spark = Instantiate(sparkPrefab, position, Quaternion.identity);
        spark.Play(color, size);
    }

    void Freeze(float seconds, bool impactFrame)
    {
        if (seconds <= 0f) return;

        // Several hits at once (shotgun, a slash through a crowd) don't add up: the longest one wins
        freezeUntil = Mathf.Max(freezeUntil, Time.unscaledTime + seconds);

        if (impactFrame && impactVolume != null)
        {
            impactUntil = Mathf.Max(impactUntil, Time.unscaledTime + seconds);
            impactVolume.weight = 1f;
        }

        if (freezeRoutine == null)
            freezeRoutine = StartCoroutine(FreezeRoutine());
    }

    IEnumerator FreezeRoutine()
    {
        Time.timeScale = 0f;

        // "yield return null" still runs every frame while the game is frozen
        while (Time.unscaledTime < freezeUntil)
        {
            if (impactVolume != null && Time.unscaledTime >= impactUntil)
                impactVolume.weight = 0f;

            yield return null;
        }

        if (impactVolume != null)
            impactVolume.weight = 0f;

        // If the player paused during the freeze, stay paused
        Time.timeScale = PauseMenu.IsPaused ? 0f : 1f;
        freezeRoutine = null;
    }
}