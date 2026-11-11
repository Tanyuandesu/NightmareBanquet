using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// One actor-local vertical mapping shared by the sprite, held layers and damage boxes.
    /// Never scales the actor root, NavMeshAgent, movement radius or damage-box XZ dimensions.
    /// </summary>
    public sealed class HellEnemyScaleAnchor : MonoBehaviour
    {
        private struct DamageBox
        {
            public BoxCollider Collider;
            public Vector3 Position, Size;
        }

        private readonly List<DamageBox> boxes=new List<DamageBox>();
        private float foot=HellRuntimeProportions.DefaultStudentFoot;
        private static readonly Dictionary<Texture2D,float> studentFeet=new Dictionary<Texture2D,float>();
        public float Scale => HellRuntimeProportions.AdjustActors ? HellRuntimeProportions.Profile.CharacterScale : 1f;
        public float Height(float y) => HellRuntimeProportions.ActorHeight(y,foot);
        public float Foot => foot;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { studentFeet.Clear(); }

        public static HellEnemyScaleAnchor For(GameObject actor)
        {
            var anchor=actor.GetComponent<HellEnemyScaleAnchor>();
            return anchor!=null ? anchor : actor.AddComponent<HellEnemyScaleAnchor>();
        }

        public void Register(BoxCollider box)
        {
            foreach (var item in boxes) if (item.Collider==box) return;
            boxes.Add(new DamageBox {Collider=box,Position=box.transform.localPosition,Size=box.size});
            ApplyBoxes();
        }

        public void ConfigureFallback(Color32[] pixels,int width,int height,float canvasHeight,float centerY)
        {
            int bottom=height;
            for (int y=0; y<height; y++)
                for (int x=0; x<width; x++)
                    if (pixels[y*width+x].a>=128) bottom=Mathf.Min(bottom,y);
            SetFoot(bottom<height ? centerY+(bottom/(float)height-.5f)*canvasHeight : 0f);
        }

        public void ConfigureStudent(Texture2D atlas,bool boss)
        {
            if (!HellRuntimeProportions.AdjustActors) return;
            if (!studentFeet.TryGetValue(atlas,out float bottom))
            {
                bottom=ReadStudentBottom(atlas);
                studentFeet[atlas]=bottom;
            }
            float canvas=1.21f*(boss ? .90f : 1f);
            SetFoot(.5f+(bottom-.5f)*canvas);
        }

        private void SetFoot(float sourceFoot)
        {
            foot=sourceFoot;
            ApplyBoxes();
        }

        private void ApplyBoxes()
        {
            foreach (var item in boxes)
            {
                if (item.Collider==null) continue;
                var position=item.Position;
                var size=item.Size;
                position.y=Height(position.y);
                size.y*=Scale;
                item.Collider.transform.localPosition=position;
                item.Collider.size=size;
            }
        }

        public Vector3 Point(Vector3 point)
        {
            return new Vector3(point.x*Scale,Height(point.y),point.z);
        }

        // Call only after the existing visual has written its original pose for this frame.
        public void ApplyVisual(Transform quad)
        {
            quad.localPosition=Point(quad.localPosition);
            var size=quad.localScale;
            quad.localScale=new Vector3(size.x*Scale,size.y*Scale,size.z);
        }

        public void ApplyStudent(Transform billboard)
        {
            billboard.localPosition=new Vector3(0,Height(0),0);
            billboard.localScale=new Vector3(Scale,Scale,1);
        }

        public bool DamageBoxesMatch()
        {
            foreach (var item in boxes)
            {
                if (item.Collider==null) continue;
                var p=item.Collider.transform.localPosition;
                var s=item.Collider.size;
                if (Mathf.Abs(p.x-item.Position.x)>.00001f || Mathf.Abs(p.z-item.Position.z)>.00001f ||
                    Mathf.Abs(p.y-Height(item.Position.y))>.00001f ||
                    Mathf.Abs(s.x-item.Size.x)>.00001f || Mathf.Abs(s.z-item.Size.z)>.00001f ||
                    Mathf.Abs(s.y-item.Size.y*Scale)>.00001f) return false;
            }
            return true;
        }

        private static float ReadStudentBottom(Texture2D atlas)
        {
            if (!atlas.isReadable && SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Debug.LogWarning("No graphics device for student foot sampling; using calibrated reference row 18.");
                return 18f/124f;
            }
            Texture2D sample=null;
            RenderTexture target=null;
            var previous=RenderTexture.active;
            try
            {
                Color[] pixels;
                if (atlas.isReadable)
                    pixels=atlas.GetPixels(0,atlas.height-124,124,124);
                else
                {
                    // One small GPU readback per imported skin, cached for the Play session.
                    target=RenderTexture.GetTemporary(124,124,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                    Graphics.Blit(atlas,target,new Vector2(124f/atlas.width,124f/atlas.height),
                        new Vector2(0,1f-124f/atlas.height));
                    RenderTexture.active=target;
                    sample=new Texture2D(124,124,TextureFormat.RGBA32,false,true);
                    sample.ReadPixels(new Rect(0,0,124,124),0,0);
                    sample.Apply();
                    pixels=sample.GetPixels();
                }
                for (int y=0; y<124; y++)
                    for (int x=0; x<124; x++)
                        if (pixels[y*124+x].a>=.5f) return y/124f;
                Debug.LogWarning("Empty student reference frame; using original calibrated foot row.");
                return 18f/124f;
            }
            catch (UnityException error)
            {
                Debug.LogWarning("Student foot sampling failed; using reference row 18. "+error.Message);
                return 18f/124f;
            }
            finally
            {
                RenderTexture.active=previous;
                if (target!=null) RenderTexture.ReleaseTemporary(target);
                if (sample!=null) Destroy(sample);
            }
        }
    }
}
