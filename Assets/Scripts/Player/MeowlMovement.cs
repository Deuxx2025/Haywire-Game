using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MeowlMovement : MonoBehaviour
{
    public Rigidbody2D rb;
    [SerializeField] Image healthBar;

    private float regenBuffer;
    public float xInput;
    public float hp;
    private float unitHP;
    public float maxHp;
    public float baseMaxHp;
    public float overhealBonus;
    private float baseGravity;
    private float jumpVelocity;
    public AudioClip hitSound;
    public PlayerStats stats;
    public Enemy Enemy;
    //public Image healthBar;

    [Header("Damage")]
    public float invulnerabilityTime = 0.5f;
    private float invulnerableUntil;

    [Header("Trample")]
    [Tooltip("Running at least this fast runs over enemies that have Can Be Trampled ticked.")]
    public float trampleSpeed = 14f;

    public bool CanTrample => Mathf.Abs(velX) >= trampleSpeed;

    [Header("Speed")]
    public float minSpeed = 5;
    public float baseMaxSpeed = 15;
    public float accelRate = 5f;
    public float brakeRate = 20f;
    public float releaseRate = 40f;

    [Header("Speed boost")]
    public float boostDelay = 1.5f;
    public float boostAmount = 2f;
    public int maxBoosts = 1;

    [Header("Slopes")]
    public float slopeCheckDistance = 0.6f;   // how far below the feet to look for the ground
    public float stickSpeed = 2f;             // push into the ground that keeps contact on slopes
    private float jumpLockUntil;              // after a jump it'll stop sticking to the ground briefly
    private Vector2 groundNormal = Vector2.up;
    private readonly Collider2D[] groundHits = new Collider2D[4];

    [Header("Info/Debug")]
    public float velX;
    public float currentMax;
    public int boostsDone;
    public float boostTimer;

    [Header("Jump/Ground")]
    [Tooltip("How high the jump goes, in world units.")]
    public float jumpHeight = 4.6f;
    [Tooltip("Seconds to reach the top of the jump. Lower = snappier.")]
    public float timeToApex = 0.45f;
    [Tooltip("Gravity is multiplied by this while falling, so the drop is faster than the rise.")]
    public float fallGravityMultiplier = 1.5f;
    [Tooltip("Top falling speed, so long drops don't get out of control.")]
    public float maxFallSpeed = 25f;
    public Transform feetPos;
    public bool isGrounded;
    public LayerMask groundLayer;

    public float damageCD;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
        rb = GetComponent<Rigidbody2D>();
        CalculateJump();
    }

    void OnValidate()
    {
        CalculateJump();
    }

    void CalculateJump()
    {
        if (timeToApex <= 0f) return;

        float gravity = 2f * jumpHeight / (timeToApex * timeToApex);
        jumpVelocity = 2f * jumpHeight / timeToApex;

        baseGravity = gravity / Mathf.Abs(Physics2D.gravity.y);
    }

    void Start()
    {
        currentMax = baseMaxSpeed;
        hp = maxHp;
    }

    void Update()
    {
        if (RoundShop.IsOpen) return;

        maxHp = stats.Get(StatType.HealthAugment, baseMaxHp + overhealBonus);

        if (hp > maxHp)
        {
            hp = maxHp;
        }

        unitHP = hp/maxHp;
        healthBar.fillAmount = unitHP;

        xInput = Input.GetAxisRaw("Horizontal");
        CheckGround();

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpVelocity);
            jumpLockUntil = Time.time + 0.2f;
        }

        if (hp <= 0)
        {
            if (GameEndManager.Instance != null)
                GameEndManager.Instance.PlayerDied();
            else
                SceneTransition.LoadScene("MainMenu");

            gameObject.SetActive(false);
            return;
        }

        float lessDense = stats.Get(StatType.GravityScale, baseGravity);
        rb.gravityScale = lessDense;

        regenBuffer += stats.Get(StatType.HealthRegen, 0f) * Time.deltaTime;
        if (regenBuffer > 1f)
        {
            Heal(1);
            regenBuffer -= 1f;
            print("Perk Activated, heling");
        }

    }

    void FixedUpdate()
    {
        CheckGround();
        ApplyGravity();
        CheckGround();

        if (damageCD <= 0)
        {
            // Blocked by a wall = Drop momentum
            if (xInput != 0 && Mathf.Abs(rb.linearVelocity.x) < 0.1f && Mathf.Abs(velX) > 0.1f)
            {
                velX = 0;
                ResetBoost();
            }

            HandleHorizontal();
            bool followGround = isGrounded && Time.time >= jumpLockUntil;

            if (followGround)
            {
                bool onSlope = groundNormal.y < 0.999f;

                if (onSlope)
                {
                    // Move along the surface of the slope, with a slight push into it so the player stays attached
                    Vector2 tangent = new Vector2(groundNormal.y, -groundNormal.x);
                    rb.linearVelocity = tangent * velX - groundNormal * stickSpeed;
                }
                else
                {
                    // Flat ground: move straight sideways, no push into the floor (that caused the shaking)
                    rb.linearVelocity = new Vector2(velX, Mathf.Min(rb.linearVelocity.y, 0f));
                }
            }
        }
        else
        {
            damageCD -= Time.fixedDeltaTime;
            velX = rb.linearVelocity.x;
            ResetBoost();
        }
        if (rb.linearVelocity.y < -maxFallSpeed)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, -maxFallSpeed);
    }

    void CheckGround()
    {
        // checks if anything is touching the feet
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayer);
        filter.useTriggers = false;

        int count = Physics2D.OverlapCircle(feetPos.position, 0.15f, filter, groundHits);

        // the surface directly below, measured from just above the feet.
        RaycastHit2D hit = Physics2D.Raycast(
            (Vector2)feetPos.position + Vector2.up * 0.1f,
            Vector2.down, slopeCheckDistance, groundLayer);

        bool surfaceBelow = hit.collider != null && hit.fraction > 0f && hit.normal.y > 0.5f;

        isGrounded = false;
        for (int i = 0; i < count; i++)
        {
            // a one-way platform only counts when the player's standing on it
            if (groundHits[i].usedByEffector && !(surfaceBelow && hit.collider == groundHits[i]))
                continue;

            isGrounded = true;
            break;
        }

        // flat ground has a normal pointing straight up and a slope tilts it
        groundNormal = (isGrounded && surfaceBelow) ? hit.normal : Vector2.up;
    }

    void HandleHorizontal()
    {
        bool reversing = xInput != 0 && velX != 0 && Mathf.Sign(velX) != xInput;

        if (xInput == 0)
        {
            velX = Mathf.MoveTowards(velX, 0, releaseRate * Time.fixedDeltaTime);
            ResetBoost();
        }
        else if (reversing)
        {
            velX = Mathf.MoveTowards(velX, 0, brakeRate * Time.fixedDeltaTime);
            ResetBoost();
        }
        else
        {
            if (Mathf.Abs(velX) < minSpeed)
                velX = xInput * minSpeed;

            if (isGrounded)
            {
                float speed = Mathf.MoveTowards(Mathf.Abs(velX), currentMax, accelRate * Time.fixedDeltaTime);
                velX = xInput * speed;
                HandleBoost();
            }
        }
    }

    void HandleBoost()
    {
        if (boostsDone >= maxBoosts) return;

        if (Mathf.Abs(velX) >= currentMax - 0.01f)
        {
            boostTimer += Time.fixedDeltaTime;
            if (boostTimer >= boostDelay)
            {
                currentMax += boostAmount;
                velX = xInput * currentMax;
                boostsDone++;
                boostTimer = 0;
            }
        }
    }

    void ResetBoost()
    {
        currentMax = baseMaxSpeed;
        boostsDone = 0;
        boostTimer = 0;
    }

    /*void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Enemy")) return;

        Enemy enemy = collision.gameObject.GetComponentInParent<Enemy>();
        if (enemy == null) return;

        // Trample: at top speed, a trampleable enemy dies and you take no damage
        if (enemy.data != null && enemy.data.canBeTrampled && IsAtMaxSpeed)
        {
            enemy.TakeDamage(enemy.hp);
            rb.linearVelocity = new Vector2(velX, rb.linearVelocity.y);   // keep momentum
            return;
        }

        TakeDamage(enemy.damage);
    }*/

    public void TakeDamage(float amount)
    {
        if (Cheats.Invulnerable) return;
        if (Time.time < invulnerableUntil) return;

        hp -= amount;
        SoundManager.Play(hitSound, 1f, 0.05f);
        invulnerableUntil = Time.time + invulnerabilityTime;
    }

    bool ThickSkinHeal()
    {
        if (stats.Get(StatType.HealthAugment, baseMaxHp) > baseMaxHp + overhealBonus)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public void Heal(float amount)
    {
        float space = maxHp - hp;
        if (stats.Get(StatType.HealthAugment, baseMaxHp) > baseMaxHp + overhealBonus)
        {
            hp += space;
            Debug.Log("Sapo");
        }
        float used = MathF.Min(amount, space);
        hp += used;

        if (space == 0)
        {
            print("maximum reached, not healing");
        }

        float overflow = amount - used;
        if (overflow > 0 && stats.Get(StatType.OverhealActive, 0f) > 0)
        {
            print("is this running");
            overhealBonus += overflow;
            hp += overflow;
        }
    }

    void ApplyGravity()
    {
        // Perks still work: a low-gravity perk modifies this value
        float gravity = stats.Get(StatType.GravityScale, baseGravity);

        bool falling = rb.linearVelocity.y < 0f && !isGrounded;
        rb.gravityScale = falling ? gravity * fallGravityMultiplier : gravity;
    }
}