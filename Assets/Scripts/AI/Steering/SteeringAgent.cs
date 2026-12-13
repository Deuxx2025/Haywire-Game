using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SteeringAgent : MonoBehaviour
{
    // New behaviours are added at the END so existing assets keep their values
    public enum Behavior { Seek, Arrive, Wander, Flee, Evade, Pursue, KeepDistance, WanderEvade, Idle, ArriveAtRange, Strafe, MoveDirection }

    [Header("Setup")]
    public Transform target;
    public Behavior behavior = Behavior.Seek;

    [Header("Detection")]
    public float detectionRadius = 600f;

    [Header("Movement")]
    public float maxSpeed = 5f; //Enemy's maximum speed
    public float maxForce = 20f; //how sharply the enemy can change direction
    public float slowingRadius = 3f; //Arrive and ArriveAtRange
    public float stopDistance = 0.1f; //Arrive only
    public float moveDirection = 1f;

    [Header("Keep Distance / Arrive At Range (Gunner, Flying Gunner)")]
    public float preferredDistance = 8f;
    public float distanceTolerance = 1f;        // dead zone around the goal where it just stands still

    [Header("Flying")]
    public bool flies;
    public float hoverHeight = 0f;              // height above the target to hover at
    public float verticalGain = 2f;             // how strongly it corrects its height

    [Header("Jumping")]
    public LayerMask groundLayer;
    public float jumpForce = 12f;
    public float jumpCooldown = 0.4f;
    public float obstacleCheckDistance = 0.6f;
    public float maxObstacleHeight = 2f; // Maximum Height
    public bool canJump = true;
    [Tooltip("Surfaces flatter than this (a ground normal's Y) are walked up, not jumped over. 0.6 is about 53 degrees.")]
    public float walkableNormalY = 0.6f;
    [Tooltip("Logs what each jump was for, to find out why an enemy jumps.")]
    public bool debugJumps;

    [Header("Platform jumping")]
    public float platformJumpTrigger = 1.5f;
    [Tooltip("Highest platform it will try to reach.")]
    public float maxJumpHeight = 5f;
    [Tooltip("Looks for platforms this far ahead, so it can jump while running.")]
    public float platformLookAhead = 1f;
    [Tooltip("Extra height so its feet clear the platform edge.")]
    public float jumpClearance = 0.4f;

    readonly RaycastHit2D[] rayHits = new RaycastHit2D[8];

    Collider2D col;
    float nextJumpTime;
    Collider2D lastObstacle;
    readonly RaycastHit2D[] castHits = new RaycastHit2D[8];

    [Header("Wander (waypoints)")]
    public Transform[] wanderNodes;             // optional. If empty, it wanders to random points on screen
    public float nodeReachDistance = 0.3f;
    public float wanderSpeedMultiplier = 0.5f;
    public float pauseAtNode = 1f;
    public float wanderGiveUpTime = 4f;
    [SerializeField] float maxTimePerNode = 4f;
    [SerializeField] float freeWanderDuration = 5f;
    float nodeDeadline;
    float freeWanderUntil;
    float wanderGiveUpAt;

    [Header("Evade/Pursue")]
    public float maxPredictionTime = 1f; // How far to predict

    int nodeIndex;
    float pauseUntil;
    float wanderTargetX;
    bool hasWanderTarget;

    float stunnedUntil;

    public bool IsStunned => Time.time < stunnedUntil;

    Rigidbody2D rb;
    Rigidbody2D targetRb;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
    }

    void Start()
    {
        if (target != null)
            targetRb = target.GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        if (IsStunned) return;

        bool playerDetected = target != null &&
            Vector2.Distance(transform.position, target.position) <= detectionRadius;

        float steering;

        switch (behavior)
        {
            case Behavior.Wander:
                steering = Wander();   // always patrols, regardless of the player
                break;

            case Behavior.Seek:
                steering = playerDetected ? Seek() : Brake();

                if (canJump && playerDetected)
                    TryPlatformJump();
                break;

            case Behavior.Arrive:
                steering = playerDetected ? Arrive() : Brake();

                if (canJump && playerDetected)
                    TryPlatformJump();
                break;

            case Behavior.Flee:
                steering = playerDetected ? Flee() : Brake();
                break;

            case Behavior.Evade:
                steering = playerDetected ? Evade() : Brake();

                if (canJump && Mathf.Abs(steering) > 0.1f)
                    TryJump(Mathf.Sign(steering));
                break;

            case Behavior.Pursue:
                steering = playerDetected ? Pursue() : Brake();

                if (canJump && Mathf.Abs(steering) > 0.1f)
                    TryJump(Mathf.Sign(steering));

                if (canJump && playerDetected)
                    TryPlatformJump();
                break;

            case Behavior.KeepDistance:
                steering = playerDetected ? KeepDistance() : Brake();

                if (canJump && Mathf.Abs(steering) > 0.1f)
                    TryJump(Mathf.Sign(steering));
                break;

            case Behavior.WanderEvade:
                // Wanders around until the player gets close, then runs away from them
                steering = playerDetected ? Evade() : Wander();

                if (canJump && Mathf.Abs(steering) > 0.1f)
                    TryJump(Mathf.Sign(steering));
                break;

            case Behavior.ArriveAtRange:
                // Walks to a point preferredDistance away from the player, slowing down as it arrives
                steering = playerDetected ? ArriveAtRange() : Brake();

                if (canJump && Mathf.Abs(steering) > 0.1f)
                    TryJump(Mathf.Sign(steering));
                break;

            case Behavior.MoveDirection:
                // Runs one way at full speed, no matter where the player is (Core Bot fleeing)
                steering = MoveInDirection();

                if (canJump)
                    TryJump(moveDirection);
                break;

            case Behavior.Idle:
                steering = Brake();     // stand still (used by the state machines)
                break;

            default:
                steering = Brake();
                break;
        }

        float steeringY = flies ? FlyY(playerDetected) : 0f;

        rb.AddForce(new Vector2(steering, steeringY));
    }

    ContactFilter2D GroundFilter()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(groundLayer);
        filter.useTriggers = false;
        return filter;
    }

    // Standing on something? Never counts the enemy's own collider.
    bool IsGrounded()
    {
        int count = Physics2D.BoxCast(
            col.bounds.center, col.bounds.size, 0f, Vector2.down,
            GroundFilter(), castHits, 0.1f);

        for (int i = 0; i < count; i++)
        {
            if (castHits[i].collider.attachedRigidbody != rb)
                return true;
        }

        return false;
    }

    // Finds something an enemy would have to JUMP over. Ignores:
    //  - its own colliders,
    //  - one-way platforms (it passes through their sides),
    //  - gentle slopes (it walks up them).
    bool HitsSolid(Vector2 origin, Vector2 size, Vector2 direction, out RaycastHit2D solid)
    {
        int count = Physics2D.BoxCast(
            origin, size, 0f, direction,
            GroundFilter(), castHits, obstacleCheckDistance);

        for (int i = 0; i < count; i++)
        {
            Collider2D other = castHits[i].collider;

            if (other.attachedRigidbody == rb) continue;                  // our own collider
            if (other.usedByEffector) continue;                           // one-way platform
            if (castHits[i].normal.y >= walkableNormalY) continue;        // walkable slope

            solid = castHits[i];
            return true;
        }

        solid = default;
        return false;
    }

    // If there's a jumpable obstacle directly ahead
    bool ObstacleAhead(float dir)
    {
        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x, b.size.y * 0.6f);
        Vector2 origin = new Vector2(b.center.x, b.min.y + 0.1f + size.y * 0.5f);
        Vector2 direction = new Vector2(dir, 0f);

        if (!HitsSolid(origin, size, direction, out RaycastHit2D hit))
            return false;

        // Too tall to jump over?
        Vector2 raised = origin + Vector2.up * maxObstacleHeight;
        if (HitsSolid(raised, size, direction, out _))
            return false;

        lastObstacle = hit.collider;
        return true;
    }

    void TryJump(float dir)
    {
        if (Time.time < nextJumpTime || !IsGrounded()) return;

        if (ObstacleAhead(dir))
        {
            if (debugJumps && lastObstacle != null)
            {
                Debug.Log(
                    $"{name} jumped because of '{lastObstacle.name}' (layer {LayerMask.LayerToName(lastObstacle.gameObject.layer)})",
                    lastObstacle);
            }

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            nextJumpTime = Time.time + jumpCooldown;
        }
    }

    float Seek()
    {
        float dir = Mathf.Sign(target.position.x - transform.position.x);
        float desiredVelX = dir * maxSpeed;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    float Arrive()
    {
        float offset = target.position.x - transform.position.x;
        float distance = Mathf.Abs(offset);

        if (distance < stopDistance)
        {
            return Mathf.Clamp(-rb.linearVelocity.x, -maxForce, maxForce);
        }

        float speed = distance < slowingRadius
            ? maxSpeed * (distance / slowingRadius)
            : maxSpeed;

        float desiredVelX = Mathf.Sign(offset) * speed;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    // Arrival, but the goal is a point preferredDistance away from the player (on the enemy's side)
    // instead of the player itself. It slows down smoothly as it gets there, and backs off if the
    // player comes too close.
    float ArriveAtRange()
    {
        float offset = target.position.x - transform.position.x;
        float side = Mathf.Sign(offset);                           // which side of the player we're on
        float goalX = target.position.x - side * preferredDistance;
        float toGoal = goalX - transform.position.x;
        float distance = Mathf.Abs(toGoal);

        if (distance < distanceTolerance)
            return Brake();

        float speed = distance < slowingRadius
            ? maxSpeed * (distance / slowingRadius)
            : maxSpeed;

        float desiredVelX = Mathf.Sign(toGoal) * speed;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    float Flee()
    {
        float dir = -Mathf.Sign(target.position.x - transform.position.x);
        float desiredVelX = dir * maxSpeed;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    // Approach until preferredDistance, back off if the player gets too close, otherwise stand still
    float KeepDistance()
    {
        float offset = target.position.x - transform.position.x;
        float distance = Mathf.Abs(offset);
        float dir = Mathf.Sign(offset);

        float desiredVelX;

        if (distance > preferredDistance + distanceTolerance)
            desiredVelX = dir * maxSpeed;           // too far: approach
        else if (distance < preferredDistance - distanceTolerance)
            desiredVelX = -dir * maxSpeed;          // too close: back away
        else
            return Brake();                         // in the sweet spot: hold position

        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    // Vertical steering for flying enemies
    float FlyY(bool playerDetected)
    {
        if (!playerDetected || target == null)
            return Mathf.Clamp(-rb.linearVelocity.y, -maxForce, maxForce);

        float offsetY = (target.position.y + hoverHeight) - transform.position.y;
        float desiredVelY = Mathf.Clamp(offsetY * verticalGain, -maxSpeed, maxSpeed);
        float steer = desiredVelY - rb.linearVelocity.y;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    float Wander()
    {
        // Spawned prefabs can't hold references to scene objects,
        // so with no waypoints assigned it wanders to random points on screen
        if (wanderNodes == null || wanderNodes.Length == 0)
            return WanderFree();

        if (Time.time < freeWanderUntil)
        {
            return WanderFree();
        }

        // Standing still at a node
        if (Time.time < pauseUntil)
            return Brake();

        float offset = wanderNodes[nodeIndex].position.x - transform.position.x;

        // Reached the node: go to the next one
        if (Mathf.Abs(offset) <= nodeReachDistance)
        {
            SetTargetNode((nodeIndex + 1) % wanderNodes.Length);
            pauseUntil = Time.time + pauseAtNode;
            return Brake();
        }

        if (Time.time > nodeDeadline)
        {
            freeWanderUntil = Time.time + freeWanderDuration;
            SetTargetNode(RandomNodeIndex());
            return WanderFree();
        }

        float desiredVelX = Mathf.Sign(offset) * maxSpeed * wanderSpeedMultiplier;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    public void SetNodes(Transform container)
    {
        if (container == null) return;

        wanderNodes = new Transform[container.childCount];
        for (int i = 0; i < wanderNodes.Length; i++)
        {
            wanderNodes[i] = container.GetChild(i);
        }

        nodeIndex = ClosestNodeIndex();
    }

    void SetTargetNode(int index)
    {
        nodeIndex = index;
        nodeDeadline = Time.time + maxTimePerNode;
    }

    int RandomNodeIndex()
    {
        if (wanderNodes.Length <= 1) return 0;

        int nextIndex = Random.Range(0, wanderNodes.Length - 1);
        if (nextIndex >= nodeIndex)
        {
            nextIndex++;
        }
        return nextIndex;
    }

    int ClosestNodeIndex()
    {
        int best = 0;
        float bestDistance = float.PositiveInfinity;

        for (int i = 0; i < wanderNodes.Length; i++)
        {
            float distance = Mathf.Abs(wanderNodes[i].position.x - transform.position.x);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }
        return best;
    }

    public void CheckPlayerSide()
    {
        float away = transform.position.x - target.position.x;
        moveDirection = away >= 0f ? 1f : -1f;
        behavior = Behavior.MoveDirection;
    }

    float WanderFree()
    {
        if (Time.time < pauseUntil)
            return Brake();

        if (!hasWanderTarget)
        {
            Camera cam = Camera.main;
            if (cam == null) return Brake();

            float halfW = cam.orthographicSize * cam.aspect;
            wanderTargetX = Random.Range(
                cam.transform.position.x - halfW,
                cam.transform.position.x + halfW);
            hasWanderTarget = true;
            wanderGiveUpAt = Time.time + wanderGiveUpTime;
        }

        float offset = wanderTargetX - transform.position.x;

        // Reached it, or it's out of reach (behind a wall, up on a platform): pause, then pick another
        if (Mathf.Abs(offset) <= nodeReachDistance || Time.time >= wanderGiveUpAt)
        {
            hasWanderTarget = false;
            pauseUntil = Time.time + pauseAtNode;
            return Brake();
        }

        float desiredVelX = Mathf.Sign(offset) * maxSpeed * wanderSpeedMultiplier;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    float Evade()
    {
        float distance = Mathf.Abs(target.position.x - transform.position.x);

        // Predict how long it would take the target to reach the player
        float targetSpeed = targetRb != null ? Mathf.Abs(targetRb.linearVelocity.x) : 0f;
        float predictionTime = targetSpeed > 0.01f
            ? Mathf.Min(distance / targetSpeed, maxPredictionTime)
            : 0f;

        // Where the target will be
        float futureX = target.position.x +
            (targetRb != null ? targetRb.linearVelocity.x : 0f) * predictionTime;

        // Flee from that predicted position
        float dir = -Mathf.Sign(futureX - transform.position.x);
        float desiredVelX = dir * maxSpeed;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    float Pursue()
    {
        float distance = Mathf.Abs(target.position.x - transform.position.x);
        float targetVelX = targetRb != null ? targetRb.linearVelocity.x : 0f;

        // To prevent division by 0 when enemy has no movement speed
        float predictionTime = maxSpeed > 0.01f
            ? Mathf.Min(distance / maxSpeed, maxPredictionTime)
            : 0f;

        float futureX = target.position.x + targetVelX * predictionTime;

        float dir = Mathf.Sign(futureX - transform.position.x);
        float desiredVelX = dir * maxSpeed;
        float steer = desiredVelX - rb.linearVelocity.x;

        return Mathf.Clamp(steer, -maxForce, maxForce);
    }


    float Brake()
    {
        return Mathf.Clamp(-rb.linearVelocity.x, -maxForce, maxForce);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, detectionRadius);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        targetRb = target != null
            ? target.GetComponent<Rigidbody2D>()
            : null;
    }

    void TryPlatformJump()
    {
        if (target == null || Time.time < nextJumpTime || !IsGrounded()) return;

        float feetY = col.bounds.min.y;

        // Only bother if the target is clearly above us
        if (target.position.y - feetY < platformJumpTrigger) return;

        float dir = Mathf.Sign(target.position.x - transform.position.x);

        // Look for a platform right above us, then a bit ahead in the direction we're heading
        if (FindPlatformAbove(transform.position.x, feetY, out float surfaceY) ||
            FindPlatformAbove(transform.position.x + dir * platformLookAhead, feetY, out surfaceY))
        {
            // Exactly enough upward speed to reach the platform: v = sqrt(2 * g * h)
            float height = surfaceY - feetY + jumpClearance;
            float gravity = Mathf.Abs(Physics2D.gravity.y) * rb.gravityScale;
            float jumpSpeed = Mathf.Sqrt(2f * gravity * height);

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpSpeed);
            nextJumpTime = Time.time + jumpCooldown;

            if (debugJumps)
                Debug.Log($"{name} jumped up to a platform at y={surfaceY:F1}", this);
        }
    }

    // Looks straight down from just above the target's height to just above our feet.
    // Returns the highest walkable surface in between (a platform we could land on).
    bool FindPlatformAbove(float x, float feetY, out float surfaceY)
    {
        surfaceY = 0f;

        float top = Mathf.Min(feetY + maxJumpHeight, target.position.y + 0.5f);
        float bottom = feetY + 0.5f;      // ignores the ground we're standing on
        if (top <= bottom) return false;

        int count = Physics2D.Raycast(
            new Vector2(x, top), Vector2.down, GroundFilter(), rayHits, top - bottom);

        float best = float.NegativeInfinity;

        for (int i = 0; i < count; i++)
        {
            RaycastHit2D hit = rayHits[i];

            if (hit.collider.attachedRigidbody == rb) continue;   // our own collider
            if (hit.fraction <= 0f) continue;                     // ray started inside it
            if (hit.normal.y < walkableNormalY) continue;         // a wall or steep side, not a floor

            if (hit.point.y > best)
                best = hit.point.y;
        }

        if (float.IsNegativeInfinity(best)) return false;

        surfaceY = best;
        return true;
    }

    float MoveInDirection()
    {
        float desiredVelX = Mathf.Sign(moveDirection) * maxSpeed;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
    }

    public void Stun(float seconds)
    {
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds);
    }
}