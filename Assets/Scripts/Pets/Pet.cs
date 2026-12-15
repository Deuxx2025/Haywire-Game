using UnityEngine;

public abstract class Pet : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Seconds the pet stays. 0 = until it leaves on its own.")]
    public float duration = 15f;
    [Tooltip("Seconds after the pet leaves before it can be summoned again.")]
    public float cooldown = 20f;

    [SerializeField] protected LayerMask groundLayers;

    [Header("Sounds")]
    [Tooltip("Plays once when the pet is summoned.")]
    public AudioClip summonSound;

    [Header("Shop")]
    public string petName;
    public Sprite icon;
    [Tooltip("Text on the shop card when it's offered as a new pet.")]
    [TextArea] public string description;
    [Tooltip("Optional. Text on the shop card when it's offered as an upgrade. Empty = written automatically.")]
    [TextArea] public string upgradeDescription;
    [Tooltip("How often it shows up in the shop. 0 = never.")]
    [Min(0)] public int shopWeight = 10;
    [Min(0)] public int maxUpgrades = 4;

    [Header("Upgrades (per level)")]
    [Tooltip("Extra seconds it stays per upgrade.")]
    public float durationPerUpgrade = 3f;
    [Tooltip("Seconds taken off the cooldown per upgrade.")]
    public float cooldownReductionPerUpgrade = 2f;

    // 0 = not upgraded. Set by GameManager before Init(), so a pet's own script can use it
    // to scale its power too (e.g. CatPet: healamount * (1 + 0.25f * Level)).
    public int Level { get; private set; }

    protected Transform player;

    public float DurationAt(int level)
    {
        return duration > 0f ? duration + durationPerUpgrade * level : 0f;
    }

    public float CooldownAt(int level)
    {
        return Mathf.Max(0f, cooldown - cooldownReductionPerUpgrade * level);
    }

    public void SetLevel(int level)
    {
        Level = level;
    }

    public virtual void Init(Transform playerTransform)
    {
        player = playerTransform;

        float stay = DurationAt(Level);
        if (stay > 0f) Destroy(gameObject, stay);
        SoundManager.Play(summonSound);
    }

    protected bool TryGetGroundY(float x, out float groundY)
    {
        Vector2 origin = new Vector2(x, player.position.y + 5f);
        groundY = 0;
        float bestDist = float.PositiveInfinity;

        foreach (RaycastHit2D hit in Physics2D.RaycastAll(origin, Vector2.down, 40f, groundLayers))
        {
            if (hit.fraction <= 0f || hit.normal.y <= 0.5f) continue;

            float dist = Mathf.Abs(hit.point.y - player.position.y);
            if (dist < bestDist)
            {
                bestDist = dist;
                groundY = hit.point.y;
            }
        }

        return !float.IsPositiveInfinity(bestDist);
    }
}