using System;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Configuration")]
    public EnemyData data;

    [Header("References")]
    public Rigidbody2D _rb;

    [Header("Stats")]
    public int maxHp = 1;
    public int hp = 1;
    public int damage = 1;

    // Fired just before the enemy is destroyed (EnemyExploder listens to this).
    public event Action<Enemy> Died;

    // Fired when an enemy survives its escapeTime (Core Bot).
    // The enemy-adaptation system can subscribe to this later.
    public static event Action<Enemy> Escaped;

    private bool isDead;
    private float escapeTimer;

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
    }

    public void Initialize(EnemyData enemyData, Transform player)
    {
        data = enemyData;

        maxHp = data.maxHp;
        hp = maxHp;
        damage = data.damage;
        isDead = false;
        escapeTimer = data.escapeTime;

        if (data.flies)
            _rb.gravityScale = 0f;

        SteeringAgent steering = GetComponent<SteeringAgent>();

        if (steering != null)
        {
            steering.behavior = data.movementBehavior;
            steering.maxSpeed = data.speed;
            steering.maxForce = data.maxForce;
            steering.detectionRadius = data.detectionRadius;
            steering.canJump = data.canJump && !data.flies;

            steering.flies = data.flies;
            steering.hoverHeight = data.hoverHeight;

            steering.preferredDistance = data.preferredDistance;
            steering.distanceTolerance = data.distanceTolerance;

            steering.SetTarget(player);
        }

        // Add-on behaviours: turned on by the flags in EnemyData
        EnemyShooter shooter = GetComponent<EnemyShooter>();
        if (data.shoots)
        {
            if (shooter != null) shooter.Setup(data, player);
            else Debug.LogError($"{data.enemyName} has Shoots enabled but its prefab has no EnemyShooter component.");
        }
        else if (shooter != null)
        {
            shooter.enabled = false;
        }

        EnemyExploder exploder = GetComponent<EnemyExploder>();
        if (data.explodes)
        {
            if (exploder != null) exploder.Setup(data, player);
            else Debug.LogError($"{data.enemyName} has Explodes enabled but its prefab has no EnemyExploder component.");
        }
        else if (exploder != null)
        {
            exploder.enabled = false;
        }

        // Brain (finite state machine): optional, an enemy without one just uses its steering behavior
        EnemyBrain brain = GetComponent<EnemyBrain>();
        if (brain != null)
            brain.Setup(this, data, player);

        gameObject.SetActive(true);
    }

    void Update()
    {
        if (isDead) return;

        if (hp <= 0)
        {
            Die();
            return;
        }

        if (data != null && data.escapeTime > 0f)
        {
            escapeTimer -= Time.deltaTime;
            if (escapeTimer <= 0f)
                Escape();
        }
    }

    public void Die(bool awardPoints = true)
    {
        if (isDead) return;
        isDead = true;

        if (awardPoints && DataManager.Instance != null)
            DataManager.Instance.points++;

        Died?.Invoke(this);

        // Destroyed instead of disabled so finished enemies don't pile up in the scene
        Destroy(gameObject);
    }

    void Escape()
    {
        isDead = true;
        Escaped?.Invoke(this);
        Destroy(gameObject);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead || data == null) return;

        // AttackDrone: the player's own script applies the damage, the drone just goes away
        if (data.dieOnPlayerHit && collision.gameObject.CompareTag("Player"))
            Die(false);
    }

    public void powerScale(float multiplier)
    {
        if (data == null || !data.scalesWithRound) return;

        maxHp = Mathf.RoundToInt(data.maxHp + multiplier - 1);
        damage = Mathf.RoundToInt(data.damage + multiplier - 1);
        hp = maxHp;
    }

    public void TakeDamage(int amount)
    {
        if (isDead) return;

        hp -= amount;

        if (hp <= 0)
            Die();
    }
}