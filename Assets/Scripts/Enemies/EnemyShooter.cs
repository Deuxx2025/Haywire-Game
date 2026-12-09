using UnityEngine;

// Add-on for enemies with "Shoots" ticked in their EnemyData (Gunner, Flying Gunner).
// It no longer decides WHEN to fire: ShooterBrain calls Fire() from its Fire state.
[RequireComponent(typeof(Enemy))]
public class EnemyShooter : MonoBehaviour
{
    [Tooltip("Optional. Projectiles spawn here. Falls back to the enemy's centre.")]
    [SerializeField] private Transform firePoint;

    private Enemy enemy;
    private EnemyData data;
    private Transform player;

    public void Setup(EnemyData enemyData, Transform playerTransform)
    {
        enemy = GetComponent<Enemy>();
        data = enemyData;
        player = playerTransform;
        enabled = true;
    }

    // Fires one projectile at the player's current position
    public void Fire()
    {
        if (data == null || player == null) return;

        if (data.projectilePrefab == null)
        {
            Debug.LogError($"{data.enemyName} has no Projectile Prefab assigned in its EnemyData.");
            return;
        }

        Vector2 origin = firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        Vector2 direction = ((Vector2)player.position - origin).normalized;

        GameObject instance = Instantiate(data.projectilePrefab, origin, Quaternion.identity);
        EnemyProjectile projectile = instance.GetComponent<EnemyProjectile>();

        if (projectile == null)
        {
            Debug.LogError("The projectile prefab has no EnemyProjectile component.");
            Destroy(instance);
            return;
        }

        // enemy.damage already includes the round scaling
        projectile.Launch(direction, data.projectileSpeed, enemy.damage);
    }
}