using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MeowlMovement : MonoBehaviour
{
    public Rigidbody2D rb;

    private float regenBuffer;
    public float xInput;
    public float hp;
    private float unitHP;
    public float maxHp;
    public float baseGravity = 1f;
    public PlayerStats stats;
    public Enemy Enemy;
    //public Image healthBar;

    [Header("Damage")]
    public float invulnerabilityTime = 0.5f;
    private float invulnerableUntil;

    public bool IsAtMaxSpeed => Mathf.Abs(velX) >= baseMaxSpeed - 0.01f;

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

    [Header("Info/Debug")]
    public float velX;
    public float currentMax;
    public int boostsDone;
    public float boostTimer;

    [Header("Jump/Ground")]
    public float jumpForce = 5;
    public Transform feetPos;
    public bool isGrounded;
    public LayerMask groundLayer;

    public float damageCD;

    void Awake()
    {
        stats = GetComponent<PlayerStats>();
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        currentMax = baseMaxSpeed;
        hp = maxHp;
        //healthBar.fillAmount = maxHp;
    }

    void Update()
    {
        xInput = Input.GetAxisRaw("Horizontal");
        CheckGround();

        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
        }

        if (hp <= 0)
        {
            gameObject.SetActive(false);
            SceneManager.LoadScene("MainMenu");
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

        unitHP = hp/maxHp;
        //healthBar.fillAmount = unitHP;
    }

    void FixedUpdate()
    {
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
            rb.linearVelocity = new Vector2(velX, rb.linearVelocity.y);
        }
        else
        {
            damageCD -= Time.fixedDeltaTime;
            velX = rb.linearVelocity.x;
            ResetBoost();
        }
    }

    void CheckGround()
    {
        isGrounded = Physics2D.OverlapCircle(feetPos.position, 0.15f, groundLayer)
                 && rb.linearVelocity.y <= 0.1f;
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

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Enemy")) return;

        Enemy enemy = collision.gameObject.GetComponentInParent<Enemy>();
        if (enemy == null) return;

        // Trample: at top speed, a trampleable enemy dies and you take no damage
        if (enemy.data != null && enemy.data.canBeTrampled && IsAtMaxSpeed)
        {
            enemy.TakeDamage(enemy.hp);
            rb.linearVelocity = new Vector2(velX, rb.linearVelocity.y);   // keep your momentum
            return;
        }

        TakeDamage(enemy.damage);
    }

    public void TakeDamage(float amount)
    {
        if (Time.time < invulnerableUntil) return;

        hp -= amount;
        invulnerableUntil = Time.time + invulnerabilityTime;
    }

    public void Heal(float amount)
    {
        
        if (hp >= maxHp){
            print("Healed the max amount, returning");
            return;
        }

        print("healing:" + amount);
        hp = Mathf.Min(hp + amount, maxHp);
    }
}