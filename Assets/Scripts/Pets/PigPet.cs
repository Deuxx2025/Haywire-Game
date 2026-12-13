using UnityEditor.Callbacks;
using UnityEngine;

public class PigPet : Pet
{
    [Header("Movement")]
    public float moveSpeed = 6f;

    [Header("The Vizeon Weight")]
    [SerializeField] float setWeight;   //This number shouldn't exceed 1

    public LayerMask EnemyLayer;
    [SerializeField] private Animator animator;
    [SerializeField] Collider2D killZone;
    [SerializeField] Collider2D bodyCollider;
    private Rigidbody2D _rb;
    private Camera cam;
    private int result;
    public float dir;
    public float oppositeSide;
    public float spawnMargin = 2.1f;
    private bool arrived;
    private bool reachedX;
    private float halfWidth;
    private float side;
    private float x;
    private int damage = 9999;
    bool IsGrounded()
    {
        Bounds b = bodyCollider.bounds;
        Vector2 origin = new Vector2(b.center.x, b.min.y);
        return Physics2D.Raycast(origin, Vector2.down, 0.1f, groundLayers).collider != null;
    }

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        cam = Camera.main;
        halfWidth = cam.orthographicSize * cam.aspect;
        side = Random.value < 0.5f ? -1f : 1f;
        x = cam.transform.position.x + side * (halfWidth + spawnMargin);

        oppositeSide = cam.transform.position.x - side * (halfWidth - spawnMargin);
        dir = -side;

        if (TryGetGroundY(x, out float groundY))
        {
            transform.position = new Vector3(x, groundY + 1, 0f);
        }
        else
        {
            transform.position = new Vector3(x, player.position.y, 0f);
        }
        _rb.linearVelocity = Vector2.zero;
        
        result = Random.value < setWeight ? 0 : 1;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        animator.SetBool("reached", arrived);
        animator.SetInteger("isVizeon", result);
    
        if (player == null || arrived) return;

        if (!reachedX)
        {
            if ((oppositeSide - transform.position.x) * dir > 0)
            {
                _rb.linearVelocity = new Vector3(moveSpeed * -side, _rb.linearVelocity.y, 0);
                return;
            }
            reachedX = true;
        }

        _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
        if (IsGrounded())
        {
            Arrive();
        }
    }

    private bool Arrive()
    {
        arrived = true;
        killZone.enabled = false;
        bodyCollider.includeLayers = EnemyLayer;
        _rb.bodyType = RigidbodyType2D.Static;
        return true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (arrived) return;


        if (other.TryGetComponent(out Enemy enemy))
        {
            enemy.TakeDamage(damage);
            print("collided");
        }
    }
}
