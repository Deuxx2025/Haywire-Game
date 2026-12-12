using System.Collections.Generic;
using UnityEngine;

// Add-on for enemies with "Explodes" ticked in their EnemyData (Bomber).
// The blast happens whenever the enemy dies, so killing a Bomber still sets it off.
// RunnerBrain decides when it blows itself up by calling Detonate().
[RequireComponent(typeof(Enemy))]
public class EnemyExploder : MonoBehaviour
{
    private Enemy enemy;
    private EnemyData data;
    private bool exploded;

    public void Setup(EnemyData enemyData, Transform playerTransform)
    {
        enemy = GetComponent<Enemy>();
        data = enemyData;

        enemy.Died += OnEnemyDied;
    }

    // Blow up on purpose (no points, since the player didn't kill it)
    public void Detonate()
    {
        if (!exploded)
            enemy.Die(false);
    }

    void OnEnemyDied(Enemy dead)
    {
        Explode();
    }

    void Explode()
    {
        if (exploded) return;
        exploded = true;

        if (data.explosionEffectPrefab != null)
        {
            GameObject fx = Instantiate(data.explosionEffectPrefab, transform.position, Quaternion.identity);
            Destroy(fx, 2f);
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, data.explosionRadius);

        bool playerHit = false;
        HashSet<Enemy> enemiesHit = new HashSet<Enemy>();

        foreach (Collider2D hit in hits)
        {
            // The player has several colliders (body, weapons), so only damage once
            MeowlMovement playerScript = hit.GetComponentInParent<MeowlMovement>();
            if (playerScript != null)
            {
                if (!playerHit)
                {
                    playerScript.TakeDamage(data.explosionDamage);
                    playerHit = true;
                }
                continue;
            }

            if (data.blastHurtsEnemies)
            {
                Enemy other = hit.GetComponentInParent<Enemy>();
                if (other != null && other != enemy && enemiesHit.Add(other))
                    other.TakeDamage(data.explosionDamage);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (data == null) return;

        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, data.explosionRadius);
        Gizmos.color = new Color(1f, 0f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, data.explodeTriggerDistance);
    }
}