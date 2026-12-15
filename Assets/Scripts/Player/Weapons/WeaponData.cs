using UnityEngine;

public enum WeaponType { Slash, Pierce, Ranged }
public enum ShotPattern { Straight, Cone }

// One asset per weapon (Baseball Bat, Trowel, Pitchfork, Pistol, Assault Rifle, Shotgun).
// Create with: right-click in the Project window > Create > Haywire > Weapon Data
[CreateAssetMenu(fileName = "NewWeapon", menuName = "Haywire/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Identity")]
    public string weaponName;
    [Tooltip("Slash and Pierce are melee weapons, Ranged is a gun.")]
    public WeaponType type = WeaponType.Slash;
    [Tooltip("Optional sprite for the UI and the shop.")]
    public Sprite icon;

    [Header("Sounds")]
    [Tooltip("Ranged: plays on every shot.")]
    public AudioClip shootSound;
    [Tooltip("Ranged: plays when a reload starts.")]
    public AudioClip reloadSound;
    [Tooltip("Melee: plays when a swing hits at least one enemy.")]
    public AudioClip hitSound;

    [Header("Shop")]
    [Tooltip("Text on the shop card when it's offered as a new weapon.")]
    [TextArea] public string description;
    [Tooltip("Optional. Text on the shop card when it's offered as an upgrade. Empty = written automatically (Damage 3 > 3.6).")]
    [TextArea] public string upgradeDescription;
    [Tooltip("How often it shows up in the shop compared with other offers. 0 = never.")]
    [Min(0)] public int shopWeight = 10;

    [Header("Damage")]
    [Min(0)] public float baseDamage = 2f;
    [Tooltip("Each upgrade adds this fraction of the base damage. 0.2 = +20% per upgrade.")]
    [Min(0)] public float damagePerUpgrade = 0.2f;
    [Min(0)] public int maxUpgrades = 4;

    [Header("Knockback")]
    [Tooltip("How hard enemies are pushed back (speed in units per second). 0 = none.")]
    [Min(0)] public float knockback = 0f;
    [Tooltip("How long a pushed enemy loses control, in seconds.")]
    [Min(0)] public float knockbackStun = 0.25f;

    [Header("Melee (Slash, Pierce)")]
    [Tooltip("Seconds before it can attack again. 0 = as fast as you can click.")]
    [Min(0)] public float cooldown = 0.5f;
    [Tooltip("How far it reaches, in world units. Also stretches the attack animation.")]
    [Min(0.1f)] public float range = 2f;
    [Tooltip("Slash only: how wide the swing is, in degrees.")]
    [Range(10f, 360f)] public float slashArc = 120f;
    [Tooltip("Pierce only: how thick the thrust is.")]
    [Min(0.1f)] public float pierceWidth = 0.6f;
    [Tooltip("Seconds between the click and the hit, to line up with the animation's impact frame.")]
    [Min(0)] public float hitDelay = 0.05f;

    [Header("Ranged")]
    [Tooltip("Bullets before a reload.")]
    [Min(1)] public int magazineSize = 6;
    [Tooltip("Seconds to reload a full magazine.")]
    [Min(0)] public float reloadTime = 1f;
    [Tooltip("Seconds between shots (fire rate).")]
    [Min(0.01f)] public float timeBetweenShots = 0.25f;
    [Tooltip("Hold the mouse button to keep firing (Assault Rifle).")]
    public bool automatic;
    public ShotPattern shotPattern = ShotPattern.Straight;
    [Tooltip("Cone only: bullets per shot. Each one deals its own damage.")]
    [Min(1)] public int pellets = 3;
    [Tooltip("Cone: total width of the cone. Straight: random inaccuracy. In degrees.")]
    [Min(0)] public float spreadAngle = 0f;
    [Tooltip("How far bullets travel.")]
    [Min(1)] public float shotRange = 30f;

    public bool IsMelee => type != WeaponType.Ranged;

    // finalDamage = baseDamage + baseDamage * damagePerUpgrade * timesUpgraded
    // With 0.2 per upgrade and 4 upgrades: 100% > 120% > 140% > 160% > 180%
    public float DamageAt(int timesUpgraded)
    {
        int upgrades = Mathf.Clamp(timesUpgraded, 0, maxUpgrades);
        return baseDamage * (1f + damagePerUpgrade * upgrades);
    }
}