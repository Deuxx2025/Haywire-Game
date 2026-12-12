using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyProjectile : MonoBehaviour
{
    public float lifetime = 5f;

    [Tooltip("Layers that stop the projectile: the floor and walls. Don't include Platform.")]
    public LayerMask blockingLayers;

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
        Debug.Log($"Bullet touched {other.name} (layer {LayerMask.LayerToName(other.gameObject.layer)}, trigger {other.isTrigger})", other);
        // Triggers never stop it (the player's melee weapon, pet kill zones...)
        if (other.isTrigger) return;

        // Hit the player: damage them and disappear
        MeowlMovement player = other.GetComponentInParent<MeowlMovement>();
        if (player != null)
        {
            player.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        // One-way platforms let it through, even if they share a layer with the floor
        if (other.usedByEffector) return;

        // Hit the floor or a wall: disappear
        if ((blockingLayers.value & (1 << other.gameObject.layer)) != 0)
            Destroy(gameObject);

        // Anything else (enemies, pets, decorations): fly straight through
    }
}