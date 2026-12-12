using UnityEngine;

// Gunner and Flying Gunner share this brain, and EnemyData makes them different:
//   Gunner:        Shots Per Burst 1, a longer Windup Time (the charge)
//   Flying Gunner: Shots Per Burst 3, Flies ticked, short Windup Time
//
// Approach -> (in range) Charge -> Fire -> Cooldown -> Charge again while in range, else Approach
// It stands still while attacking. Attack Range in EnemyData is the shooting radius.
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

    // margin > 1 gives some leeway, so it doesn't flicker between standing and walking at the edge
    public bool InRange(float margin = 1f)
    {
        return DistanceToPlayer() <= Data.attackRange * margin;
    }

    // Walk or fly toward the player until inside the shooting radius
    class Approach : EnemyState
    {
        private readonly ShooterBrain owner;

        public Approach(ShooterBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Seek;
        }

        public override void Tick()
        {
            if (owner.InRange())
                brain.ChangeState(new Charge(owner));
        }
    }

    // Stand still and flash while the shot charges
    class Charge : EnemyState
    {
        private readonly ShooterBrain owner;

        public Charge(ShooterBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Idle;
            brain.SetBool("isCharging", true);
        }

        public override void Tick()
        {
            if (brain.TimeInState >= brain.Data.windupTime)
                brain.ChangeState(new Fire(owner));
        }

        public override void Exit()
        {
            brain.SetBool("isCharging", false);
        }
    }

    // Fire Shots Per Burst projectiles, one every Shot Interval seconds
    class Fire : EnemyState
    {
        private readonly ShooterBrain owner;
        private int fired;

        public Fire(ShooterBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Idle;
            fired = 0;
        }

        public override void Tick()
        {
            if (fired >= brain.Data.shotsPerBurst)
            {
                brain.ChangeState(new Cooldown(owner));
                return;
            }

            if (brain.TimeInState >= fired * brain.Data.shotInterval)
            {
                brain.Trigger("Attack");
                owner.Shooter.Fire();
                fired++;
            }
        }
    }

    // Recharge, then shoot again if the player is still in range, otherwise go after them
    class Cooldown : EnemyState
    {
        private readonly ShooterBrain owner;

        public Cooldown(ShooterBrain b) : base(b) { owner = b; }

        public override void Enter()
        {
            brain.Agent.behavior = SteeringAgent.Behavior.Idle;
        }

        public override void Tick()
        {
            if (brain.TimeInState < brain.Data.attackCooldown) return;

            if (owner.InRange(1.15f))
                brain.ChangeState(new Charge(owner));
            else
                brain.ChangeState(new Approach(owner));
        }
    }
}