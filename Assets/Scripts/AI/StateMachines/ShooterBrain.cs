using UnityEngine;

// Gunner and Flying Gunner share this brain, and EnemyData makes them different:
//   Gunner:        Shots Per Burst 1, a longer Windup Time (the charge)
//   Flying Gunner: Shots Per Burst 3, Flies ticked, short Windup Time
//
// Approach -> Charge -> Fire -> Cooldown -> Approach ...
// Needs EnemyShooter on the prefab and "Shoots" ticked in the EnemyData.
public class ShooterBrain : EnemyBrain
{
    public EnemyShooter Shooter { get; private set; }

    protected override void OnSetup()
    {
        Shooter = GetComponent<EnemyShooter>();

        if (Shooter == null)
        {
            Debug.LogError($"{Data.enemyName} uses ShooterBrain but its prefab has no EnemyShooter component.");
            enabled = false;
            return;
        }

        ChangeState(new Approach(this));
    }

    // Walk or fly toward the player, slowing down smoothly as it reaches its firing distance (Arrival)
    class Approach : EnemyState
    {
        public Approach(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.ArriveAtRange;
        }

        public override void Tick()
        {
            if (brain.DistanceToPlayer() <= brain.Data.attackRange)
                brain.ChangeState(new Charge(brain));
        }
    }

    // Flash yellow while the shot charges
    class Charge : EnemyState
    {
        public Charge(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            brain.SetBool("isCharging", true);
        }

        public override void Tick()
        {
            if (brain.TimeInState >= brain.Data.windupTime)
                brain.ChangeState(new Fire(brain));
        }

        public override void Exit()
        {
            brain.SetBool("isCharging", false);
        }
    }

    // Fire Shots Per Burst projectiles, one every Shot Interval seconds
    class Fire : EnemyState
    {
        private int fired;

        public Fire(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            fired = 0;
        }

        public override void Tick()
        {
            if (fired >= brain.Data.shotsPerBurst)
            {
                brain.ChangeState(new Cooldown(brain));
                return;
            }

            if (brain.TimeInState >= fired * brain.Data.shotInterval)
            {
                brain.Trigger("Attack");
                ((ShooterBrain)brain).Shooter.Fire();
                fired++;
            }
        }
    }

    // Recharge before the next burst
    class Cooldown : EnemyState
    {
        public Cooldown(EnemyBrain b) : base(b) { }

        public override void Tick()
        {
            if (brain.TimeInState >= brain.Data.attackCooldown)
                brain.ChangeState(new Approach(brain));
        }
    }
}