using UnityEngine;

// Runner and Bomber share this brain:
//   Runner: Walk <-> Run
//   Bomber: Walk -> Run -> Explode (needs "Explodes" ticked in its EnemyData and EnemyExploder on the prefab)
public class RunnerBrain : EnemyBrain
{
    public EnemyExploder Exploder { get; private set; }

    protected override void OnSetup()
    {
        if (Data.explodes)
        {
            Exploder = GetComponent<EnemyExploder>();

            if (Exploder == null)
                Debug.LogError($"{Data.enemyName} has Explodes enabled but its prefab has no EnemyExploder component.");
        }

        ChangeState(new Walk(this));
    }

    // Normal pace until the player gets close
    class Walk : EnemyState
    {
        public Walk(EnemyBrain b) : base(b) { }

        public override void Enter()
        {
            brain.Agent.maxSpeed = brain.Data.speed;
        }

        public override void Tick()
        {
            if (brain.DistanceToPlayer() <= brain.Data.runRange)
                brain.ChangeState(new Run(brain));
        }
    }

    // Sprint at the player. A Bomber blows up once it's close enough.
    class Run : EnemyState
    {
        private readonly RunnerBrain owner;

        public Run(EnemyBrain b) : base(b)
        {
            owner = (RunnerBrain)b;
        }

        public override void Enter()
        {
            brain.Agent.maxSpeed = brain.Data.speed * brain.Data.runSpeedMultiplier;
        }

        public override void Tick()
        {
            float distance = brain.DistanceToPlayer();

            if (brain.Data.explodes && distance <= brain.Data.explodeTriggerDistance)
            {
                brain.ChangeState(new Explode(owner));
            }
            else if (distance > brain.Data.runRange * 1.25f)
            {
                // The player got away: slow back down (the margin stops it flickering between states)
                brain.ChangeState(new Walk(brain));
            }
        }
    }

    // Bomber only: detonate. The blast itself is handled by EnemyExploder.
    class Explode : EnemyState
    {
        private readonly RunnerBrain owner;

        public Explode(RunnerBrain b) : base(b)
        {
            owner = b;
        }

        public override void Enter()
        {
            if (owner.Exploder != null)
                owner.Exploder.Detonate();
            else
                owner.Enemy.Die(false);
        }
    }
}