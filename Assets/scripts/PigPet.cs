using UnityEditor.Callbacks;
using UnityEngine;

public class PigPet : Pet
{
    [Header("Movement")]
    public float moveSpeed = 6f;

    public LayerMask EnemyLayer;
    private Rigidbody2D _rb;
    private Camera cam;
    public float dir;
    public float oppositeSide;
    public float spawnMargin = 2.1f;
    private float halfWidth;
    private float side;
    private float x;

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

        if ((oppositeSide - transform.position.x) * dir > 0)
        {
            _rb.linearVelocity = new Vector3(moveSpeed * -side, _rb.linearVelocity.y, 0);
        }
        else
        {
            _rb.linearVelocity = Vector2.zero;
        }
        
    }
}
