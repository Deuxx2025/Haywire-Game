using UnityEngine;

public class CoreBotBrain : EnemyBrain
{
    [Tooltip("How long it freezes in surprise before running. Match it to the Startled animation's length.")]
    public float startleTime = 0.5f;

    [Tooltip("Tag on the outer walls it runs through while fleeing.")]
    public string wallTag = "Wall";

    [Tooltip("How far outside MapBounds it must get before it disappears.")]
    public float escapeMargin = 1f;

    Camera cam;
    BoxCollider2D mapBounds;
    Collider2D[] myColliders;

    protected override void OnSetup()
    {
        cam = Camera.main;
        myColliders = GetComponentsInChildren<Collider2D>();
        mapBounds = FindMapBounds();

        if (mapBounds == null)
            Debug.LogWarning("CoreBotBrain couldn't find MapBounds, so it will only escape by its Escape Time.");

        ChangeState(new Wander(this));
    }

    // Prefabs can't hold scene references, so borrow the one RoundSpawnManager already has
    static BoxCollider2D FindMapBounds()
    {
        RoundSpawnManager spawner = FindAnyObjectByType<RoundSpawnManager>();
        if (spawner != null && spawner.mapBounds != null)
            return spawner.mapBounds;

        GameObject obj = GameObject.Find("MapBounds");
        return obj != null ? obj.GetComponent<BoxCollider2D>() : null;
    }

    public bool IsOnScreen()
    {
        if (cam == null) return true;

        Vector3 vp = cam.WorldToViewportPoint(transform.position);
        return vp.x > 0f && vp.x < 1f && vp.y > 0f && vp.y < 1f;
    }

    public bool IsOutsideMap()
    {
        if (mapBounds == null) return false;

        Bounds b = mapBounds.bounds;
        b.Expand(escapeMargin * 2f);
        return !b.Contains(new Vector3(transform.position.x, transform.position.y, b.center.z));
    }

    public float NearestEdgeDirection()
    {
        if (mapBounds != null)
        {
            Bounds b = mapBounds.bounds;
            float toLeft = transform.position.x - b.min.x;
            float toRight = b.max.x - transform.position.x;
            return toLeft < toRight ? -1f : 1f;
        }

        // No MapBounds found: just run away from the player
        return Mathf.Sign(transform.position.x - Player.position.x);
    }

    // Lets it run straight through the outer walls
    public void IgnoreWalls()
    {
        GameObject[] walls;

        try { walls = GameObject.FindGameObjectsWithTag(wallTag); }
        catch (UnityException)
        {
            Debug.LogWarning($"CoreBotBrain: the tag '{wallTag}' doesn't exist, so it can't pass through the walls.");
            return;
        }

        foreach (GameObject wall in walls)
            foreach (Collider2D wallCol in wall.GetComponentsInChildren<Collider2D>())
                foreach (Collider2D mine in myColliders)
                    Physics2D.IgnoreCollision(mine, wallCol, true);
    }

    // Wanders around, ignoring the player until they get close
    class Wander : EnemyState
    {
        private readonly CoreBotBrain owner;

        public Wander(CoreBotBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Wander;
        }

        public override void Tick()
        {
            // Only gets scared while on screen, so it can't run off before the player has seen it
            if (owner.IsOnScreen() && brain.DistanceToPlayer() <= brain.Data.detectionRadius)
                brain.ChangeState(new Startled(owner));
        }
    }

    // Freezes for a moment in surprise
    class Startled : EnemyState
    {
        private readonly CoreBotBrain owner;

        public Startled(CoreBotBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Idle;
            brain.Trigger("Startled");
        }

        public override void Tick()
        {
            if (brain.TimeInState >= owner.startleTime)
                brain.ChangeState(new Flee(owner));
        }
    }

    // Panics: sprints away from the player, through the walls and off the map
    class Flee : EnemyState
    {
        private readonly CoreBotBrain owner;

        public Flee(CoreBotBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.SetBool("isRunning", true);
            owner.IgnoreWalls();

            // Pick the closest map edge once and commit to it, so it never hesitates
            brain.Agent.moveDirection = owner.NearestEdgeDirection();
            brain.Agent.behavior = SteeringAgent.Behavior.MoveDirection;
            brain.Agent.maxSpeed = brain.Data.speed * brain.Data.runSpeedMultiplier;
        }

        public override void Tick()
        {
            if (owner.IsOutsideMap())
                brain.Enemy.Escape();
        }
    }
}