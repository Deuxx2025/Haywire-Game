using UnityEngine;

public class CatPet : Pet
{
    [SerializeField] private Animator animator;

   [Header("Movement")]
    public float moveSpeed = 6f;
    public float arriveDistance;

    [Header("Spawn")]
    public float spawnMargin = 2.1f;

    public bool reachedPlayer;
    [SerializeField] Transform healAura;
    [SerializeField] LayerMask blockLayer;
    public MeowlMovement playerHeal;
    public float healTimer;
    public float healInterval;
    public float healamount;
    private Rigidbody2D _rb;
    private float healRadius = 4f;
    private float direction;
    [SerializeField] AudioSource purrSource;
    bool IsBlocked(Vector2 point, float radius = 2f)
    {
        return Physics2D.OverlapCircle(point, radius, blockLayer) != null;
    }

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        Camera cam = Camera.main;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float side = Random.value < 0.5f ? -1f : 1f;
        
        Vector3 spawn = ComputeSpawn(cam, halfWidth, side);

        if (IsBlocked(spawn))
        {
            print("The spawn is blocked");
            spawn = ComputeSpawn(cam, halfWidth, -side);
        }

        transform.position = spawn;
        
        _rb.linearVelocity = Vector2.zero;

        healAura.localScale = Vector3.one * healRadius * 2f;

        playerHeal = player.GetComponent<MeowlMovement>();
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    Vector3 ComputeSpawn(Camera cam, float halfWidth, float side)
    {
        float x = cam.transform.position.x + side * (halfWidth + spawnMargin);

        if (TryGetGroundY(x, out float groundY))
        {
            return new Vector3(x, groundY + 1, 0f);
        }

        return new Vector3(x, player.position.y, 0f);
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
                if (purrSource != null) purrSource.Play();
            }
        }

        animator.SetBool("reached", reachedPlayer);

        if (Mathf.Abs(distanceX) > arriveDistance)
        {
            direction = Mathf.Sign(distanceX);
            _rb.linearVelocity = new Vector2(direction * moveSpeed, _rb.linearVelocity.y);
        }

        if (reachedPlayer)
        {
            _rb.linearVelocity = new Vector2 (0, _rb.linearVelocity.y);
        }

        float dist = Vector2.Distance(transform.position, player.position);
        bool inAura = dist <= healRadius;

        healTimer -= Time.fixedDeltaTime;

        healAura.gameObject.SetActive(inAura);

        if (inAura && healTimer <= 0f)
        {
            print("healing");
            playerHeal.Heal(healamount);
            healTimer = healInterval;
        }
    }
}
