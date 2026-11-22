using UnityEngine;

public class ChickenPet : Pet
{
    public float moveSpeed = 6f;
    public float spawnMargin = 2.1f;
    public float flySpeed = 12f;
    public float startFallSpeed = 2f;
    public float maxFallSpeed = 3f;
    public Vector2 yOffSet = new Vector2(0, 1f);
    private Rigidbody2D _rb;
    private Transform target;
    private Rigidbody2D player_rb;
    private float direction;
    private float baseGravity;
    private bool flying;

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        Camera cam = Camera.main;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float side = Random.value < 0.5f ? -1f : 1f;
        float x = cam.transform.position.x + side * (halfWidth + spawnMargin);

        transform.position = new Vector3(x, player.position.y, 0f);
        _rb.linearVelocity = Vector2.zero;

        target = player;
        player_rb = player.GetComponent<Rigidbody2D>();
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        float distanceX = target.position.x - transform.position.x;
    }
}
