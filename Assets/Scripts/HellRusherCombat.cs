using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Exact easy Rusher melee parameters: d < 1 starts .38s windup,
    /// snapshots target position, lunges .28 and resolves at range 1.08 LOS.
    /// The state machine never owns enemy health, navigation or PlayerMotor.
    /// </summary>
    public sealed class HellRusherCombat : MonoBehaviour
    {
        public bool SingleAttackOnly { get; set; }
        public int ResolvedAttacks { get; private set; }
        private HellEnemyPerception perception;
        private HellEnemyMovement movement;
        private HellPlayerHealth playerHp;
        private Transform player;
        private System.Random random;
        private HellShotGuard guard;
        private float parrySwing;
        public bool VisualSwing => Swinging || parrySwing > 0f;
        public float IncomingShotMultiplier(bool shotgun, int shot, bool closeHit)
        {
            return guard.Resolve(shotgun, shot, closeHit, ref parrySwing);
        }

        private float cooldown;
        private float remaining;
        private Vector3 lockedPlayerPosition;
        private float swing;
        private HellRunProfile profile = HellRunProfile.Easy;
        private System.Func<float> pressure;
        private float Windup => profile.RusherWindup;
        private float Cadence => profile.PressureCadence(pressure == null ? 0f : pressure());

        public void Configure(HellRunProfile run, System.Func<float> pressureGetter)
        {
            cooldown *= run.AttackCadence / profile.AttackCadence;
            profile = run;
            pressure = pressureGetter;
        }

        public bool WindingUp => remaining > 0;
        public float WarningProgress =>
            WindingUp ? 1f - remaining / Windup : 0f;
        public bool Swinging => swing > 0f;
        // Visual read-only access to HTML e.swing / e.swingMax (.18s).
        public float SwingOpacity => Mathf.Clamp01(Mathf.Max(swing, parrySwing) / .18f);

        public void Initialize(HellEnemyPerception senses, HellEnemyMovement mover,
                               HellPlayerHealth targetHp, Transform target, int seed)
        {
            perception = senses;
            movement = mover;
            playerHp = targetHp;
            player = target;
            random = new System.Random(seed);
            guard = new HellShotGuard(seed);
            cooldown = (.4f + (float)random.NextDouble() * 1.2f) *
                HellEnemyTuning.EasyAttackCadence;
            remaining = swing = 0;
            ResolvedAttacks = 0;
        }

        public void Tick(float dt, float distance)
        {
            cooldown -= dt;
            parrySwing = Mathf.Max(0f, parrySwing - dt);
            swing = Mathf.Max(0, swing - dt);
            if (remaining > 0)
            {
                remaining -= dt;
                if (remaining <= 0) ResolveMelee();
                return;
            }

            if (SingleAttackOnly && ResolvedAttacks > 0) return;
            if (playerHp == null || playerHp.IsDead || player == null) return;
            if (perception.PlayerVisible && distance < HellEnemyTuning.MeleeTriggerDistance &&
                cooldown <= 0)
                StartMelee();
        }

        public void SetDecoyCooldown(float seconds)
        {
            cooldown = Mathf.Max(0f, seconds);
        }

        public void Cancel()
        {
            parrySwing = 0f;
            remaining = swing = 0;
        }

        private void StartMelee()
        {
            remaining = Windup;
            HellCombatAudio.Play(HellSfx.Melee);
            lockedPlayerPosition = player.position;
            cooldown = (.7f + (float)random.NextDouble() * .25f) *
                Cadence;
            movement.Stop();
        }

        private void ResolveMelee()
        {
            if (playerHp == null || playerHp.IsDead) return;
            movement.Lunge(lockedPlayerPosition, HellEnemyTuning.MeleeLungeDistance);
            swing = .18f;
            ResolvedAttacks++;
            HellCombatAudio.Play(HellSfx.Slash);
            Vector3 displacement = player.position - transform.position;
            displacement.y = 0;
            if (displacement.magnitude <= HellEnemyTuning.MeleeRange &&
                perception.HasLineOfSight(transform.position, player.position))
                playerHp.TakeDamage(HellEnemyTuning.RusherBaseDamage * profile.Damage);
        }
    }
    internal sealed class HellShotGuard
    {
        private readonly System.Random roll;
        private int lastShot = -1;
        private bool blocked;

        public HellShotGuard(int seed) => roll = new System.Random(seed ^ 0x461A3);

        public float Resolve(bool shotgun, int shot, bool closeHit, ref float visualTime)
        {
            if (lastShot != shot)
            {
                lastShot = shot;
                blocked = roll.NextDouble() < (closeHit ? .60 : .40);
                if (blocked) visualTime = .18f;
            }
            return blocked ? (shotgun ? .40f : .70f) : 1f;
        }
    }
}
