using UnityEngine;

public class SheepPet : Pet
{
    public float moveSpeed = 6f;
    public float arriveDistance = 2.5f;
    public float spawnMargin = 2.1f;
    public float bounceForce = 5;
    [SerializeField] private Animator animator;
    public Collider2D bounceBox;
    private Rigidbody2D _rb;
    private Rigidbody2D player_rb;
    private Transform target;
    private float direction = 1f;
    private bool bouncyPlayer;

    public AudioClip bounceSound;

    public override void Init(Transform playerTransform)
    {
        base.Init(playerTransform);

        Camera cam = Camera.main;
        float halfWidth = cam.orthographicSize * cam.aspect;
        float side = Random.value < 0.5f ? -1f : 1f;
        float x = cam.transform.position.x + side * (halfWidth + spawnMargin);

        if (TryGetGroundY(x, out float groundY))
        {
            transform.position = new Vector3(x, groundY + 1, 0f);
        }
        else
        {
            transform.position = new Vector3(x, player.position.y, 0f);
        }
        _rb.linearVelocity = Vector2.zero;
        SoundManager.Play(bounceSound, 1f, 0.1f);

        target = player;
        player_rb = player.GetComponent<Rigidbody2D>();
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {

        if (player_rb == null)
        {
            Debug.Log("No rb to the player");
        }
        
        float distanceX = target.position.x - transform.position.x;

        animator.SetBool("isBouncing", bouncyPlayer);


        if (Mathf.Abs(distanceX) > arriveDistance)
        {
            direction = Mathf.Sign(distanceX);
            _rb.linearVelocity = new Vector2(direction * moveSpeed, _rb.linearVelocity.y);
        }
        else
        {
            _rb.linearVelocity = Vector2.zero;
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.otherCollider != bounceBox) return;

        ContactPoint2D contact = collision.GetContact(0);
        bool landedOnTop = contact.normal.y < -0.5f;

        bouncyPlayer = true;
        
        if (!landedOnTop) return;

        player_rb.linearVelocity = new Vector2(player_rb.linearVelocity.x, bounceForce);

        Debug.Log($"mine: {collision.otherCollider.name}  other: {collision.collider.name}");
    }

    void OnCollisionExit2D(Collision2D collision)
    {

        if (collision.otherCollider != bounceBox) return;

        if (collision.collider.CompareTag("Player"))
        {
            bouncyPlayer = false;
        }
    }

}
