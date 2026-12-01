using UnityEngine;

namespace TaninSokuJigoku
{
    // Bind only the body/held-weapon renderers. Attack arcs, beam and anomaly FX remain emissive.
    [DefaultExecutionOrder(1000)]
    public sealed class HellSchoolActorLighting : MonoBehaviour
    {
        Renderer target;
        Transform actor;
        bool boss;
        MaterialPropertyBlock block;
        // Unity native objects must be created after MonoBehaviour construction.
        void Awake()
        {
            block=new MaterialPropertyBlock();
        }
        static readonly int BaseColor=Shader.PropertyToID("_BaseColor"),ColorId=Shader.PropertyToID("_Color");
        public static void Bind(Renderer target,Transform actor,bool boss=false)
        {
            var receiver=target.gameObject.AddComponent<HellSchoolActorLighting>();
            receiver.target=target;receiver.actor=actor;receiver.boss=boss;
        }
        void LateUpdate()
        {
            if(target==null || actor==null || target.sharedMaterial==null)return;
            float brightness=HellSchoolLighting.Current?.Sample(actor.position,true,boss)??1;
            target.GetPropertyBlock(block);
            var material=target.sharedMaterial;
            if(material.HasProperty(BaseColor)){
                var color=material.GetColor(BaseColor);color.r*=brightness;color.g*=brightness;color.b*=brightness;
                block.SetColor(BaseColor,color);
            }
            if(material.HasProperty(ColorId)){
                var color=material.GetColor(ColorId);color.r*=brightness;color.g*=brightness;color.b*=brightness;
                block.SetColor(ColorId,color);
            }
            target.SetPropertyBlock(block);
        }
        void OnDisable()
        {
            if(target==null)return;
            target.GetPropertyBlock(block);
            var material=target.sharedMaterial;
            if(material!=null && material.HasProperty(BaseColor))block.SetColor(BaseColor,material.GetColor(BaseColor));
            if(material!=null && material.HasProperty(ColorId))block.SetColor(ColorId,material.GetColor(ColorId));
            target.SetPropertyBlock(block);
        }
    }
}
