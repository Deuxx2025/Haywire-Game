using Unity.VisualScripting;
using UnityEngine;

public class CowPet : Pet
{
    public float moveSpeed = 6f;

    public LayerMask EnemyLayer;
    [SerializeField] private Animator animator;
    [SerializeField] Collider2D killZone;
    [SerializeField] Collider2D bodyCollider;
    private Rigidbody2D _rb;
    private Camera cam;
    public float dir;
    public float oppositeSide;
    public float spawnMargin = 2.1f;
    private bool arrived;
    private float halfWidth;
    private float side;
    private float x;
    private int damage = 9999;

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        cam = Camera.main;
        halfWidth = cam.orthographicSize * cam.aspect;
        side = Random.value < 0.5f ? -1f : 1f;
        x = cam.transform.position.x + side * (halfWidth + spawnMargin);
        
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
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (player == null) return;

        oppositeSide = cam.transform.position.x - side * (halfWidth + spawnMargin);

        if ((oppositeSide - transform.position.x) * dir > 0)
        {
            _rb.linearVelocity = new Vector3(moveSpeed * -side, _rb.linearVelocity.y, 0);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out Enemy enemy))
        {
            enemy.TakeDamage(damage);
            print("trampled");
        }
    }
}
