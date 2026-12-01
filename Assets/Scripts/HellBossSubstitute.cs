using System.Collections.Generic;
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
        private bool initialized, resolved, despawning;
        private sealed class Layer
        {
            public Renderer Renderer;
            public Material Source, Ghost;
            public MaterialPropertyBlock Block;
            public int Index;
        }
        private readonly List<Layer> layers = new List<Layer>();
        public void Initialize()
        {
            melee=GetComponent<HellRusherCombat>();
            ranged=GetComponent<HellRangedEnemyCombat>();
            health=GetComponent<HellEnemyHealth>();
            if(melee!=null)melee.SingleAttackOnly=true;
            if(ranged!=null)ranged.SingleAttackOnly=true;
            if(health!=null)health.Damaged+=OnDamaged;
            Shader shader=Resources.Load<Shader>("HellBossSubstitute");
            if(shader!=null)
            {
                foreach(Renderer renderer in GetComponentsInChildren<Renderer>(true))
                {
                    Material[] materials=renderer.sharedMaterials;
                    for(int i=0;i<materials.Length;i++)
                    {
                        if(materials[i]==null)continue;
                        var layer=new Layer { Renderer=renderer, Source=materials[i], Index=i,
                            Ghost=HellNightmareEnemyLook.CreateSubstitute(materials[i],shader), Block=new MaterialPropertyBlock() };
                        materials[i]=layer.Ghost;layers.Add(layer);
                    }
                    renderer.sharedMaterials=materials;
                }
            }
            else Debug.LogWarning("HELL substitute transparency shader missing.",this);
            initialized=true;
            ApplyOpacity();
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
                Despawn();
        }
        private void OnDamaged(float amount,bool headshot)
        {
            if(amount>0f)Despawn();
        }
        private void Despawn()
        {
            if(despawning)return;
            despawning=true;
            if(health!=null)health.Damaged-=OnDamaged;
            if(melee!=null)melee.Cancel();
            if(ranged!=null)ranged.Cancel();
            var movement=GetComponent<HellEnemyMovement>();
            if(movement!=null)movement.Disable();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
        private void LateUpdate() { if(initialized && !despawning)ApplyOpacity(); }
        private void ApplyOpacity()
        {
            foreach(Layer layer in layers)
            {
                if(layer.Renderer==null || layer.Source==null)continue;
                Texture texture=layer.Source.HasProperty("_BaseMap")
                    ? layer.Source.GetTexture("_BaseMap") : layer.Source.mainTexture;
                Color color=layer.Source.HasProperty("_BaseColor")
                    ? layer.Source.GetColor("_BaseColor") :
                    layer.Source.HasProperty("_Color") ? layer.Source.GetColor("_Color") : Color.white;
                color.a=.5f;
                layer.Block.Clear();
                if (HellNightmareEnemyLook.UsesNightmare(layer.Ghost))
                    HellNightmareEnemyLook.CopySubstituteFrame(layer.Source, layer.Block, texture);
                else layer.Block.SetTexture("_MainTex",texture);
                layer.Block.SetColor("_BaseColor",color);
                layer.Renderer.SetPropertyBlock(layer.Block,layer.Index);
            }
        }
        private void OnDisable() { if(health!=null)health.Damaged-=OnDamaged; }
        private void OnDestroy()
        {
            if(health!=null)health.Damaged-=OnDamaged;
            foreach(Layer layer in layers)if(layer.Ghost!=null)Destroy(layer.Ghost);
        }
    }
}
