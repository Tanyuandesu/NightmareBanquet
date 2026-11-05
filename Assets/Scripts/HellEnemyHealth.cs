using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Shared enemy damage and regeneration. Implements Phase 3's hitbox
    /// interface without any dependency on the revolver or prototype HUD.
    /// </summary>
    public sealed class HellEnemyHealth : MonoBehaviour, IHellDamageReceiver
    {
        public event Action<float, bool> Damaged;
        public event Action Died;
        internal Func<bool> DamageBlocked { private get; set; }
        // Visual-only notification; no score or damage logic subscribes here.
        public static event Action<Vector3, bool> KilledVisual;
        public float MaxHp { get; private set; }
        public float Hp { get; private set; }
        public bool Alive => Hp > 0;
        public float LastHitTime { get; private set; }
        public float RegenFlash { get; private set; }
        // Healing feedback belongs to the HP bar, never the body sprite.
        // A 3 Hz alternating pulse stays readable while regeneration is
        // continuously active (RegenFlash is refreshed every healing frame).
        public bool RegenBarBlinkOn => RegenFlash > 0f &&
            Mathf.Repeat(Time.time * 3f, 1f) < .5f;
        public float HitFlash { get; private set; }
        private float regenDelay = HellEnemyTuning.EasyRegenDelay;
        private float regenRate = HellEnemyTuning.EasyRegenPerSecond;

        public void Configure(HellRunProfile profile, float htmlBaseHp)
        {
            // Initialize() has already set Easy HP in the F5/F6 path.
            float ratio = MaxHp > 0f ? Hp / MaxHp : 1f;
            MaxHp = Mathf.RoundToInt(htmlBaseHp * profile.EnemyHp);
            Hp = MaxHp * ratio;
            regenDelay = profile.RegenDelay;
            regenRate = profile.RegenRate;
        }

        public void Initialize(float maximum)
        {
            MaxHp = Mathf.Max(1, maximum);
            Hp = MaxHp;
            LastHitTime = float.NegativeInfinity;
            RegenFlash = HitFlash = 0;
        }

        public void ReceiveDamage(float amount, bool headshot, Vector3 point)
        {
            if (!Alive || amount <= 0 || DamageBlocked?.Invoke() == true) return;
            Hp = Mathf.Max(0, Hp - amount);
            LastHitTime = Time.time;
            HitFlash = .15f;
            RegenFlash = 0;
            HellCombatAudio.Play(HellSfx.Hit);
            Damaged?.Invoke(amount, headshot);
            if (!Alive)
            {
                HellCombatAudio.Play(HellSfx.Kill);
                KilledVisual?.Invoke(transform.position + Vector3.up * .57f, headshot);
                Died?.Invoke();
            }
        }

        private void Update()
        {
            HitFlash = Mathf.Max(0, HitFlash - Time.deltaTime);
            RegenFlash = Mathf.Max(0, RegenFlash - Time.deltaTime);
            if (!Alive || Hp >= MaxHp) return;
            if (Time.time - LastHitTime < regenDelay) return;
            Hp = Mathf.Min(MaxHp, Hp + MaxHp * regenRate * Time.deltaTime);
            RegenFlash = .2f;
        }
    }
}
