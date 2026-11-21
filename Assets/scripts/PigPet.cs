using UnityEditor.Callbacks;
using UnityEngine;

public class PigPet : Pet
{
    [Header("Movement")]
    public float moveSpeed = 6f;

    public LayerMask EnemyLayer;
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

        oppositeSide = cam.transform.position.x - side * (halfWidth - spawnMargin);
        dir = -side;

        transform.position = new Vector3(x, player.position.y, 0);
        _rb.linearVelocity = Vector2.zero;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (player == null) return;

        if (arrived) return;

        if ((oppositeSide - transform.position.x) * dir > 0)
        {
            _rb.linearVelocity = new Vector3(moveSpeed * -side, _rb.linearVelocity.y, 0);
        }
        else
        {
            _rb.linearVelocity = Vector2.zero;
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
