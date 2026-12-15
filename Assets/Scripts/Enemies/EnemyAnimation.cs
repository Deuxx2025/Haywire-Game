using UnityEngine;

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

        bool flies = enemy != null && enemy.data != null && enemy.data.flies;
        float speed = flies ? rb.linearVelocity.magnitude : Mathf.Abs(vx);
        bool moving = speed > 0.1f;

        if (animator != null)
            animator.SetBool("isMoving", moving);

        if (Mathf.Abs(vx) > 0.1f)
            spriteRenderer.flipX = vx < 0;
    }
}