using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SteeringAgent : MonoBehaviour
{
    // New behaviours are added at the END so existing assets keep their values
    public enum Behavior { Seek, Arrive, Wander, Flee, Evade, Pursue, KeepDistance, WanderEvade, Idle, ArriveAtRange }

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

    Collider2D col;
    float nextJumpTime;

    [Header("Wander (waypoints)")]
    public Transform[] wanderNodes;             // optional. If empty, it wanders to random points on screen
    public float nodeReachDistance = 0.3f;
    public float wanderSpeedMultiplier = 0.5f;
    public float pauseAtNode = 1f;

    [Header("Evade/Pursue")]
    public float maxPredictionTime = 1f; // How far to predict

    int nodeIndex;
    float pauseUntil;
    float wanderTargetX;
    bool hasWanderTarget;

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
                break;

            case Behavior.Arrive:
                steering = playerDetected ? Arrive() : Brake();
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

    bool IsGrounded()
    {
        RaycastHit2D hit = Physics2D.BoxCast(
            col.bounds.center, col.bounds.size, 0f, Vector2.down, 0.1f, groundLayer);
        return hit.collider != null;
    }

    // If there's a jumpable obstacle directly ahead
    bool ObstacleAhead(float dir)
    {
        Bounds b = col.bounds;
        Vector2 size = new Vector2(b.size.x, b.size.y * 0.6f);
        Vector2 origin = new Vector2(b.center.x, b.min.y + 0.1f + size.y * 0.5f);
        Vector2 direction = new Vector2(dir, 0f);

        bool blocked = Physics2D.BoxCast(origin, size, 0f, direction,
            obstacleCheckDistance, groundLayer).collider != null;
        if (!blocked) return false;

        Vector2 raised = origin + Vector2.up * maxObstacleHeight;
        bool tooTall = Physics2D.BoxCast(raised, size, 0f, direction,
            obstacleCheckDistance, groundLayer).collider != null;

        return !tooTall;
    }

    void TryJump(float dir)
    {
        if (Time.time < nextJumpTime || !IsGrounded()) return;

        if (ObstacleAhead(dir))
        {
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

        // Standing still at a node
        if (Time.time < pauseUntil)
            return Brake();

        float offset = wanderNodes[nodeIndex].position.x - transform.position.x;

        // Reached the node: go to the next one
        if (Mathf.Abs(offset) <= nodeReachDistance)
        {
            nodeIndex = (nodeIndex + 1) % wanderNodes.Length;
            pauseUntil = Time.time + pauseAtNode;
            return Brake();
        }

        float desiredVelX = Mathf.Sign(offset) * maxSpeed * wanderSpeedMultiplier;
        float steer = desiredVelX - rb.linearVelocity.x;
        return Mathf.Clamp(steer, -maxForce, maxForce);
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
        }

        float offset = wanderTargetX - transform.position.x;

        if (Mathf.Abs(offset) <= nodeReachDistance)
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
}