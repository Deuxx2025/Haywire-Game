using UnityEngine;

// AttackDrone: Approach -> Windup -> Lunge -> Recover -> Approach ...
// Needs the Enemy "Flies" and "Die On Player Hit" boxes ticked in its EnemyData.
public class DroneBrain : EnemyBrain
{
    protected override void OnSetup()
    {
        ChangeState(new Approach(this));
    }

    // Fly toward the player until close enough to attack
    class Approach : EnemyState
    {
        public Approach(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            brain.Agent.enabled = true;
            brain.Agent.behavior = SteeringAgent.Behavior.Pursue;
        }

        public override void Tick()
        {
            if (brain.DistanceToPlayer() <= brain.Data.attackRange)
                brain.ChangeState(new Windup(brain));
        }
    }

    // Stop and flash red, giving the player a moment to react
    class Windup : EnemyState
    {
        public Windup(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Idle;
            brain.Tint(Color.red);
        }

        public override void Tick()
        {
            if (brain.TimeInState >= brain.Data.windupTime)
                brain.ChangeState(new Lunge(brain));
        }

        public override void Exit()
        {
            brain.ResetTint();
        }
    }

    // Dash in a straight line at where the player WAS, so it can be dodged
    class Lunge : EnemyState
    {
        private Vector2 direction;

        public Lunge(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            SoundManager.Play(brain.Data.attackSound);
            brain.Agent.enabled = false;   // steering off, the lunge drives the movement
            direction = ((Vector2)brain.Player.position - (Vector2)brain.transform.position).normalized;
        }

        public override void Tick()
        {
            brain.Rb.linearVelocity = direction * brain.Data.lungeSpeed;

            if (brain.TimeInState >= brain.Data.lungeDuration)
                brain.ChangeState(new Recover(brain));
        }
    }

    // Missed: slow down and catch its breath before trying again
    class Recover : EnemyState
    {
        public Recover(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            brain.Agent.enabled = true;
            brain.Agent.behavior = SteeringAgent.Behavior.Idle;
        }

        public override void Tick()
        {
            if (brain.TimeInState >= brain.Data.attackCooldown)
                brain.ChangeState(new Approach(brain));
        }
    }
}