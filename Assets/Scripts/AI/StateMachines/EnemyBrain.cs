using UnityEngine;

public abstract class EnemyState
{
    protected readonly EnemyBrain brain;

    protected EnemyState(EnemyBrain brain)
    {
        this.brain = brain;
    }

    public virtual void Enter() { }   // runs once when the state starts
    public virtual void Tick() { }    // runs every frame while the state is active
    public virtual void Exit() { }    // runs once when the state ends
}

[RequireComponent(typeof(Enemy))]
public abstract class EnemyBrain : MonoBehaviour
{
    [Header("Debug (read only)")]
    [Tooltip("The state the enemy is in right now, so the decision is visible while playing.")]
    public string currentStateName;

    public Enemy Enemy { get; private set; }
    public EnemyData Data { get; private set; }
    public Transform Player { get; private set; }
    public SteeringAgent Agent { get; private set; }
    public Rigidbody2D Rb { get; private set; }
    public float TimeInState { get; private set; }

    private Animator animator;
    private EnemyState current;
    private SpriteRenderer sprite;
    private Color baseColor = Color.white;

    public void Setup(Enemy owner, EnemyData enemyData, Transform playerTransform)
    {
        Enemy = owner;
        Data = enemyData;
        Player = playerTransform;
        Agent = GetComponent<SteeringAgent>();
        Rb = GetComponent<Rigidbody2D>();

        sprite = GetComponentInChildren<SpriteRenderer>();
        if (sprite != null) baseColor = sprite.color;

        animator = GetComponentInChildren<Animator>();

        enabled = true;
        OnSetup();
    }

    // Each brain creates its states here and picks the first one with ChangeState()
    protected abstract void OnSetup();

    public void ChangeState(EnemyState next)
    {
        if (current != null) current.Exit();

        current = next;
        TimeInState = 0f;
        currentStateName = next.GetType().Name;

        current.Enter();
    }

    void Update()
    {
        if (current == null || Player == null) return;

        TimeInState += Time.deltaTime;
        current.Tick();
    }

    public float DistanceToPlayer()
    {
        return Vector2.Distance(transform.position, Player.position);
    }

    public void Tint(Color color)
    {
        if (sprite != null) sprite.color = color;
    }

    public void SetBool(string parameterName, bool value)
    {
        if (animator != null) animator.SetBool(parameterName, value);
    }
    public void Trigger(string triggerName)
    {
        if (animator != null) animator.SetTrigger(triggerName);
    }

    public void ResetTint()
    {
        if (sprite != null) sprite.color = baseColor;
    }
}