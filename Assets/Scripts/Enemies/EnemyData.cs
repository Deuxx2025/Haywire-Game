using UnityEngine;

[CreateAssetMenu(
    fileName = "NewEnemy",
    menuName = "Haywire/Enemy Data"
)]
public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    public string enemyName;
    public GameObject prefab;

    [Header("Combat")]
    [Tooltip("0 = full knockback, 1 = can't be pushed (big or heavy enemies).")]
    [Range(0f, 1f)] public float knockbackResistance = 0f;
    public int maxHp = 1;
    public int damage = 1;
    [Tooltip("If off, HP and damage ignore the per-round scaling (TinyBot always dies in one hit).")]
    public bool scalesWithRound = true;
    [Tooltip("Destroyed when it touches the player, no points given (AttackDrone).")]
    public bool dieOnPlayerHit;
    [Tooltip("Seconds between hits while an enemy stays in contact with the player.")]
    public float contactDamageInterval = 1f;
    public float explosionDamage = 6f;

    [Header("Death")]
    [Tooltip("Spawned when the enemy is destroyed. Leave empty for the Bomber, which uses its Explosion Effect Prefab.")]
    public GameObject deathEffectPrefab;
    [Tooltip("Size of the death effect. Bigger enemies, bigger boom.")]
    public float deathEffectScale = 1f;
    [Tooltip("Plays when it dies or blows up.")]
    public AudioClip deathSound;
    [Tooltip("Plays when it starts an attack (AttackDrone lunge).")]
    public AudioClip attackSound;

    [Header("Movement")]
    public SteeringAgent.Behavior movementBehavior = SteeringAgent.Behavior.Seek;
    public float speed = 10f;
    public float maxForce = 20f;
    [Tooltip("Chasers need a big value or they stand still when the player is far away.")]
    public float detectionRadius = 10f;
    public bool canJump = true;
    public bool usesPatrolNodes;

    [Header("Flying (only used if Flies is on)")]
    [Tooltip("Height above the player to hover at. 0 = fly straight at the player.")]
    public float hoverHeight;

    [Header("Firing distance (Gunner, Flying Gunner)")]
    [Tooltip("Distance it settles at, used by the ArriveAtRange behavior.")]
    public float preferredDistance = 8f;
    public float distanceTolerance = 1f;

    [Header("Running (Runner, Bomber)")]
    [Tooltip("Starts running when the player is closer than this.")]
    public float runRange = 6f;
    public float runSpeedMultiplier = 2f;

    [Header("Attack timing (AttackDrone, Gunner, Flying Gunner)")]
    [Tooltip("Starts its attack when the player is closer than this.")]
    public float attackRange = 10f;
    [Tooltip("Telegraph time before the attack: drone windup, gunner charge.")]
    public float windupTime = 0.8f;
    [Tooltip("Pause after an attack before it can attack again.")]
    public float attackCooldown = 1.5f;

    [Header("Lunge (AttackDrone)")]
    public float lungeSpeed = 14f;
    public float lungeDuration = 0.8f;

    [Header("Enemy Properties")]
    public bool canBeTrampled;
    public bool explodes;
    public bool shoots;
    public bool flies;

    [Header("Shooting (only used if Shoots is on)")]
    public GameObject projectilePrefab;
    public float projectileSpeed = 8f;
    [Min(1)] public int shotsPerBurst = 1;
    public float shotInterval = 0.25f;

    [Header("Explosion (only used if Explodes is on)")]
    public float explosionRadius = 3f;
    [Tooltip("The Bomber detonates when the player gets this close.")]
    public float explodeTriggerDistance = 1.5f;
    public bool blastHurtsEnemies;
    public GameObject explosionEffectPrefab;

    [Header("Escape (Core Bot)")]
    [Tooltip("Seconds it must survive to count as escaped. 0 = never escapes.")]
    public float escapeTime;

    [Header("Spawning")]
    public int firstRound = 1;
    [Min(1)]
    [Tooltip("How many spawn together. AttackDrone swarm = 3. Each one counts toward the round's enemy count.")]
    public int groupSize = 1;
    [Tooltip("Distance between group members when they spawn.")]
    public float groupSpacing = 1.2f;
}