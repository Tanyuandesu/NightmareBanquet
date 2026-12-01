using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Future EnemyHealth can implement this without coupling to player input,
    /// UI, physics scene management, or this temporary test range.
    /// </summary>
    public interface IHellDamageReceiver
    {
        void ReceiveDamage(float amount, bool headshot, Vector3 point);
    }

    /// <summary>
    /// Put on an enemy's separate head/body Collider. Headshot scaling lives
    /// in the weapon's ballistics (HTML trace), not inside EnemyHealth.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HellHitbox : MonoBehaviour
    {
        private IHellDamageReceiver receiver;
        private bool isHead;

        public void Initialize(IHellDamageReceiver damageReceiver, bool head)
        {
            receiver = damageReceiver;
            isHead = head;
            var owner=damageReceiver as HellEnemyHealth;
            var box=GetComponent<BoxCollider>();
            if (owner!=null && box!=null) HellEnemyScaleAnchor.For(owner.gameObject).Register(box);
        }

        public bool ApplyShot(float baseDamage, Vector3 point, out float appliedDamage)
        {
            appliedDamage = 0f;
            if (receiver == null) return false;

            appliedDamage = baseDamage * (isHead ? HellRevolverBallistics.HeadMultiplier : 1f);
            receiver.ReceiveDamage(appliedDamage, isHead, point);
            return true;
        }

        public bool IsHead => isHead;
    }
}
