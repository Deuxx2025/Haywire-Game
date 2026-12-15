using System;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Header("Configuration")]
    public EnemyData data;

    [Header("References")]
    public Rigidbody2D _rb;

    [Header("Stats")]
    public float maxHp = 1;
    public float hp = 1;
    public int damage = 1;

    // Fired just before the enemy is destroyed (EnemyExploder listens to this).
    public event Action<Enemy> Died;

    // Fired when an enemy survives its escapeTime (Core Bot).
    // The enemy-adaptation system can subscribe to this later.
    public static event Action<Enemy> Escaped;

    private bool isDead;
    private float escapeTimer;
    const float ContactTolerance = 0.05f;

    // Contact damage
    private Collider2D myCollider;
    private Collider2D playerBody;
    private MeowlMovement playerScript;
    private float contactTimer;

    // Centre of the body, not the pivot
    Vector3 BodyCentre()
    {
        return myCollider != null ? myCollider.bounds.center : transform.position;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        myCollider = FindBodyCollider(transform);
    }

    public void Initialize(EnemyData enemyData, Transform player)
    {
        data = enemyData;

        maxHp = data.maxHp;
        hp = maxHp;
        damage = data.damage;
        isDead = false;
        escapeTimer = data.escapeTime;
        contactTimer = 0f;

        playerScript = player.GetComponent<MeowlMovement>();
        playerBody = FindBodyCollider(player);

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

    static Collider2D FindBodyCollider(Transform root)
    {
        Collider2D fallback = null;

        foreach (Collider2D c in root.GetComponentsInChildren<Collider2D>())
        {
            if (!c.isTrigger) return c;
            if (fallback == null) fallback = c;
        }

        return fallback;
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

        if (isDead) return;

        CheckPlayerContact();
    }

    // Contact is checked by overlapping the two colliders' bounds, so it works even when
    // Enemy/Player collision is switched off in the Layer Collision Matrix.
    void CheckPlayerContact()
    {
        if (data == null || myCollider == null || playerBody == null || playerScript == null)
            return;

        if (!playerScript.gameObject.activeInHierarchy)
            return;

        contactTimer -= Time.deltaTime;

        // Real distance between the two shapes. Works whether or not they physically collide.
        ColliderDistance2D gap = myCollider.Distance(playerBody);
        if (!gap.isValid || gap.distance > ContactTolerance)
            return;

        // Trample: running fast enough kills a trampleable enemy and costs no HP
        if (data.canBeTrampled && playerScript.CanTrample)
        {
            TakeDamage(hp);
            return;
        }

        // Hits on the first touch, then once every contactDamageInterval seconds while still touching
        if (contactTimer > 0f)
            return;

        playerScript.TakeDamage(damage);
        contactTimer = data.contactDamageInterval;

        // AttackDrone: crashes into the player and is destroyed
        if (data.dieOnPlayerHit)
            Die(false);
    }

    public void Die(bool awardPoints = true)
    {
        if (isDead) return;
        isDead = true;

        SoundManager.Play(data != null ? data.deathSound : null, 1f, 0.1f);

        if (awardPoints && HitFeedback.Instance != null)
            HitFeedback.Instance.EnemyKilled(BodyCentre());

        if (awardPoints && DataManager.Instance != null)
            DataManager.Instance.points++;

        SpawnDeathEffect();
        Died?.Invoke(this);

        // Destroyed instead of disabled so finished enemies don't pile up in the scene
        Destroy(gameObject);
    }

    void SpawnDeathEffect()
    {
        if (data == null || data.deathEffectPrefab == null) return;

        // Centre of the body, not the pivot (which is often at the feet)
        Vector3 position = myCollider != null ? myCollider.bounds.center : transform.position;

        GameObject fx = Instantiate(data.deathEffectPrefab, position, Quaternion.identity);
        fx.transform.localScale *= data.deathEffectScale;
    }

    public void Escape()
    {
        if (isDead) return;
        isDead = true;

        Escaped?.Invoke(this);
        Destroy(gameObject);
    }

    public void powerScale(float multiplier)
    {
        if (data == null || !data.scalesWithRound) return;

        maxHp = Mathf.RoundToInt(data.maxHp + multiplier - 1);
        damage = Mathf.RoundToInt(data.damage + multiplier - 1);
        hp = maxHp;
    }

    public void TakeDamage(float amount)
    {
        if (isDead) return;

        hp -= amount;

        if (hp <= 0)
        {
            Die();          // the kill effect plays instead of the hit effect
            return;
        }

        if (HitFeedback.Instance != null)
            HitFeedback.Instance.EnemyHit(BodyCentre());
    }

    public void ApplyKnockback(Vector2 direction, float force, float stunTime)
    {
        if (isDead || _rb == null || force <= 0f) return;

        float resistance = data != null ? data.knockbackResistance : 0f;
        float strength = force * (1f - Mathf.Clamp01(resistance));
        if (strength <= 0f) return;

        Vector2 push = direction.normalized;

        // Walkers get a small hop so they don't just grind along the floor
        if (data == null || !data.flies)
            push = (push + Vector2.up * 0.3f).normalized;

        _rb.linearVelocity = Vector2.zero;
        _rb.AddForce(push * strength * _rb.mass, ForceMode2D.Impulse);

        SteeringAgent agent = GetComponent<SteeringAgent>();
        if (agent != null) agent.Stun(stunTime);
    }

    public void AddBonus(int bonusHp, int bonusDamage)
    {
        if (data == null || !data.scalesWithRound) return;

        maxHp += bonusHp;
        hp += bonusHp;
        damage += bonusDamage;
    }
}