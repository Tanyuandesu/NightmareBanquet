using System;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>Player HP lifecycle, kept separate from movement and future combat.</summary>
    public sealed class HellPlayerHealth : MonoBehaviour
    {
        public float MaxHp { get; private set; } = 220f;
        public float CurrentHp { get; private set; } = 220f;
        public bool IsDead => CurrentHp <= 0;

        public event Action Died;

        public void ResetHealth(float maxHp)
        {
            MaxHp = Mathf.Max(1, maxHp);
            CurrentHp = MaxHp;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            if (IsDead) Died?.Invoke();
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        }
    }
}
