using UnityEngine;

// On the enemy root. Flips the sprite to face the way it moves (so you only need
// a "move right" animation) and tells the Animator whether the enemy is moving.
public class EnemyAnimation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;

    private Rigidbody2D rb;
    private Enemy enemy;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        enemy = GetComponent<Enemy>();

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        float vx = rb.linearVelocity.x;

        // Flyers also count as moving when they only move up or down
        bool flies = enemy != null && enemy.data != null && enemy.data.flies;
        float speed = flies ? rb.linearVelocity.magnitude : Mathf.Abs(vx);
        bool moving = speed > 0.1f;

        if (animator != null)
            animator.SetBool("isMoving", moving);

        // Sprites must face RIGHT by default, otherwise the enemy will moonwalk
        if (Mathf.Abs(vx) > 0.1f)
            spriteRenderer.flipX = vx < 0;
    }
}