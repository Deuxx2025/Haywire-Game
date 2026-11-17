using UnityEngine;

public class CatPet : Pet
{
   [Header("Movement")]
    public float moveSpeed = 6f;
    public float arriveDistance;

    [Header("Spawn")]
    public float spawnMargin = 2.1f;

    public bool reachedPlayer;
    private Rigidbody2D _rb;
    private float direction;

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        Camera cam = Camera.main;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float side = Random.value < 0.5f ? -1f : 1f;
        float x = cam.transform.position.x + side * (halfWidth + spawnMargin);

        transform.position = new Vector3(x, player.position.y, 0f);
        _rb.linearVelocity = Vector2.zero;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (player == null) return;

        Transform goal = player;

        float distanceX = goal.position.x - transform.position.x;

        if (!reachedPlayer)
        {
            if (Mathf.Abs(player.position.x - transform.position.x) < arriveDistance)
            {
                reachedPlayer = true;
            }
        }

        if (Mathf.Abs(distanceX) > arriveDistance)
        {
            direction = Mathf.Sign(distanceX);
            _rb.linearVelocity = new Vector2(direction * moveSpeed, _rb.linearVelocity.y);
        }

        if (reachedPlayer)
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }
}
