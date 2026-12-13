using UnityEngine;

[CreateAssetMenu(menuName = "Perks/Perk")]
public class Perks : ScriptableObject
{
    [Header("Effect")]
    [SerializeField] public StatType stat;
    public float add;
    public float mult = 1f;
    [Tooltip("Seconds it lasts when used (key 4). 0 = passive, always on.")]
    public float duration;
    [Tooltip("Seconds after it ends before it can be used again.")]
    public float cooldown = 20f;
    public bool healOnApply;

    [Header("Shop")]
    public string perkName;
    public Sprite icon;
    [Tooltip("Text on the shop card when it's offered as a new perk.")]
    [TextArea] public string description;
    [Tooltip("Optional. Text on the shop card when it's offered as an upgrade. Empty = written automatically.")]
    [TextArea] public string upgradeDescription;
    [Tooltip("How often it shows up in the shop. 0 = never.")]
    [Min(0)] public int shopWeight = 10;
    [Min(0)] public int maxUpgrades = 4;

    [Header("Upgrades (per level)")]
    [Tooltip("How much stronger the effect gets per upgrade. 0.25 = +25% per level.")]
    public float effectPerUpgrade = 0.25f;
    [Tooltip("Extra seconds it lasts per upgrade (active perks only).")]
    public float durationPerUpgrade = 1f;
    [Tooltip("Seconds taken off the cooldown per upgrade (active perks only).")]
    public float cooldownReductionPerUpgrade = 2f;

    public float AddAt(int level)
    {
        return add * (1f + effectPerUpgrade * level);
    }

    // Grows the difference from 1: a x1.5 perk becomes x1.625 at level 1, a x0.5 perk becomes x0.375
    public float MultAt(int level)
    {
        return Mathf.Max(0f, 1f + (mult - 1f) * (1f + effectPerUpgrade * level));
    }

    public float DurationAt(int level)
    {
        return duration > 0f ? duration + durationPerUpgrade * level : 0f;
    }

    public float CooldownAt(int level)
    {
        return Mathf.Max(0f, cooldown - cooldownReductionPerUpgrade * level);
    }
}
