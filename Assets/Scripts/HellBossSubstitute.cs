using UnityEngine;

namespace TaninSokuJigoku
{
    // One existing enemy attack, not a new attack type or a scored suicide.
    [DefaultExecutionOrder(100)]
    public sealed class HellBossSubstitute : MonoBehaviour
    {
        private HellRusherCombat melee;
        private HellRangedEnemyCombat ranged;
        private HellEnemyHealth health;
        private float age, recovery;
        private bool initialized, resolved;
        public void Initialize()
        {
            melee=GetComponent<HellRusherCombat>();
            ranged=GetComponent<HellRangedEnemyCombat>();
            health=GetComponent<HellEnemyHealth>();
            if(melee!=null)melee.SingleAttackOnly=true;
            if(ranged!=null)ranged.SingleAttackOnly=true;
            initialized=true;
        }
        private void Update()
        {
            if(!initialized || HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen)return;
            if(health==null || !health.Alive)return; // ordinary player kill path remains authoritative
            float dt=Time.deltaTime; age+=dt;
            bool attacked=(melee!=null && melee.ResolvedAttacks>0) ||
                          (ranged!=null && ranged.ResolvedAttacks>0);
            if(attacked && !resolved)
            {
                resolved=true;
                recovery=ranged!=null?Mathf.Max(.32f,HellRangedEnemyCombat.WardenCastDuration):.34f;
                return;
            }
            if(resolved)recovery-=dt;
            // If no target can be reached, never leave a permanent extra enemy.
            if((resolved && recovery<=0f) || (!resolved && age>=12f))
            {
                if(melee!=null)melee.Cancel();
                if(ranged!=null)ranged.Cancel();
                var movement=GetComponent<HellEnemyMovement>();
                if(movement!=null)movement.Disable();
                gameObject.SetActive(false);
                Destroy(gameObject); // no damage/Died event, kill score or pressure relief
            }
        }
    }
}
