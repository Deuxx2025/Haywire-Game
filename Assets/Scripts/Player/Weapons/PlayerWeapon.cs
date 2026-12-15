using UnityEngine;

public abstract class PlayerWeapon : MonoBehaviour
{
    [Header("Weapon")]
    [Tooltip("Used when no weapon was picked in a menu (WeaponLoadout).")]
    public WeaponData defaultWeapon;

    [Header("Runtime (read only)")]
    public WeaponData data;
    public int timesUpgraded;

    protected Transform player;
    protected PlayerStats stats;
    protected Vector2 aimDirection = Vector2.right;

    protected abstract WeaponData SelectedFromLoadout { get; }

protected virtual void Awake()
    {
        MeowlMovement owner = GetComponentInParent<MeowlMovement>();
        player = owner != null ? owner.transform : transform;
        stats = GetComponentInParent<PlayerStats>();

        WeaponData startWeapon = SelectedFromLoadout != null ? SelectedFromLoadout : defaultWeapon;

        if (startWeapon == null)
        {
            Debug.LogError($"{name} has no weapon. Assign a Default Weapon.");
            enabled = false;
            return;
        }

        Equip(startWeapon);
    }

    public virtual void Equip(WeaponData newWeapon)
    {
        data = newWeapon;
        timesUpgraded = 0;
    }

    //Upgrades

    public bool CanUpgrade => data != null && timesUpgraded < data.maxUpgrades;

    // Returns false if it's already fully upgraded
    public bool Upgrade()
    {
        if (!CanUpgrade) return false;
        timesUpgraded++;
        return true;
    }

    // Weapon damage with its upgrades, then the WeaponDamage perk on top
    public float CurrentDamage()
    {
        float damage = data.DamageAt(timesUpgraded);
        return stats != null ? stats.Get(StatType.WeaponDamage, damage) : damage;
    }

    //Aiming

    protected Vector2 AimOrigin => player.position;

    protected void UpdateAim()
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 mouse = cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 toMouse = mouse - AimOrigin;

        if (toMouse.sqrMagnitude > 0.0001f)
            aimDirection = toMouse.normalized;
    }

    protected static float AimAngle(Vector2 direction)
    {
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    //Hitting

    protected void HitEnemy(Enemy enemy, Vector2 pushDirection)
    {
        enemy.TakeDamage(CurrentDamage());

        if (data.knockback > 0f)
            enemy.ApplyKnockback(pushDirection, data.knockback, data.knockbackStun);
    }
}