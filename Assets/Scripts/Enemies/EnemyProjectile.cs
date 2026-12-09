using UnityEngine;

// Put on the projectile prefab: Rigidbody2D + a Collider2D with "Is Trigger" ticked.
[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    public float lifetime = 5f;

    private int damage;

    public void Launch(Vector2 direction, float speed, int projectileDamage)
    {
        damage = projectileDamage;

        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.linearVelocity = direction.normalized * speed;

        transform.right = direction;    // sprite should face right by default

        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        // Ignore the player's melee trigger, other enemies and pets
        if (other.isTrigger) return;
        if (other.GetComponent<PlatformEffector2D>() != null) return;   // one-way platforms don't stop it
        if (other.GetComponentInParent<Enemy>() != null) return;
        if (other.GetComponentInParent<Pet>() != null) return;

        MeowlMovement player = other.GetComponentInParent<MeowlMovement>();
        if (player != null)
            player.TakeDamage(damage);

        // Hit the player or a wall/floor: either way the projectile is gone
        Destroy(gameObject);
    }
}