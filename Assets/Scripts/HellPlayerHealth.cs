using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>Player HP lifecycle, kept separate from movement and future combat.</summary>
    public sealed class HellPlayerHealth : MonoBehaviour
    {
        public float MaxHp { get; private set; } = 440f;
        public float CurrentHp { get; private set; } = 220f;
        public bool IsDead => CurrentHp <= 0;

        public event Action Died;
        public event Action<float, bool> Damaged;

        private HellPlayerDash dash;

        public void ResetHealth(float maxHp, float? startingHp = null)
        {
            MaxHp = Mathf.Max(1, maxHp);
            CurrentHp = Mathf.Clamp(startingHp ?? MaxHp * .5f, 1f, MaxHp);
            if (dash == null) dash = GetComponent<HellPlayerDash>();
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;
            if (dash == null) dash = GetComponent<HellPlayerDash>();
            bool guarded = dash != null && dash.Guarded;
            float actual = amount * (guarded ? .1f : 1f);
            CurrentHp = Mathf.Max(0, CurrentHp - actual);
            HellCombatAudio.Play(HellSfx.Hurt);
            Damaged?.Invoke(actual, guarded);
            if (IsDead) Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        }
    }
}
