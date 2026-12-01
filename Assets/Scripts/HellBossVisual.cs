using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Exact v7.4 drawEnemy(boss) normalized rectangle pattern.
    /// Boss is 90% of normal enemy height, NOT an oversized 3D character.
    /// The billboard mesh has no collision; triggers use the .207 boss radius.
    /// </summary>
    public sealed class HellBossVisual : MonoBehaviour
    {
        private HellEnemyScaleAnchor proportion;
        private const int W=45, H=100;
        private const float Height=.86f*.90f;
        private const float Width=Height*.45f;
        private HellEnemyHealth health;
        private HellBossBrain boss;
        private Transform player, pivot, image;
        private Camera cameraView;
        private Mesh mesh;
        private Material material;
        private Texture2D texture;
        private Color32[] pixels;
        private int lastTint=-1, lastAttack=-1;
        private bool lastRetreat;
        private bool heavyFxAcquired;
        private static Color32 C(int r,int g,int b) => new Color32((byte)r,(byte)g,(byte)b,255);

        public void Initialize(HellEnemyHealth hp,HellBossBrain ai,Transform target)
        {
            health=hp;boss=ai;player=target;
            HellHeavyMeleeArcFx.Acquire();
            heavyFxAcquired=true;
            HellPlayerMotor motor=target.GetComponent<HellPlayerMotor>();
            cameraView=motor != null ? motor.View : Camera.main;
            var root=new GameObject("HTML Boss purple billboard");
            root.transform.SetParent(transform,false);pivot=root.transform;
            var sprite=new GameObject("drawEnemy(boss) rectangles");
            sprite.transform.SetParent(pivot,false);image=sprite.transform;
            image.localPosition=new Vector3(0,.5f+Height*.02f,0);
            image.localScale=new Vector3(Width,Height,1);
            mesh=new Mesh {name="Boss 2D HTML quad"};
            mesh.vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),
                new Vector3(.5f,.5f,0),new Vector3(-.5f,.5f,0)};
            mesh.uv=new[]{new Vector2(0,0),new Vector2(1,0),
                new Vector2(1,1),new Vector2(0,1)};
            mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();
            sprite.AddComponent<MeshFilter>().sharedMesh=mesh;
            texture=new Texture2D(W,H,TextureFormat.RGBA32,false)
            {name="HTML Boss generated 45x100",filterMode=FilterMode.Point,
                wrapMode=TextureWrapMode.Clamp};
            pixels=new Color32[W*H];
            Shader shader = HellNightmareEnemyLook.FindShader() ?? Shader.Find("Universal Render Pipeline/Unlit");
            if(shader==null) shader=Shader.Find("Unlit/Transparent");
            if(shader==null) shader=Shader.Find("Sprites/Default");
            material=new Material(shader){name="HTML Boss pixel cutout"};
            HellNightmareEnemyLook.Configure(material, HellNightmareEnemyLook.Style.Boss);
            if(material.HasProperty("_BaseMap"))material.SetTexture("_BaseMap",texture);
            if(material.HasProperty("_MainTex"))material.SetTexture("_MainTex",texture);
            if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",Color.white);
            if(material.HasProperty("_Color"))material.SetColor("_Color",Color.white);
            if(material.HasProperty("_AlphaClip"))
            {
                material.SetFloat("_AlphaClip",1f);material.SetFloat("_Cutoff",.5f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue=(int)RenderQueue.AlphaTest;
            }
            sprite.AddComponent<MeshRenderer>().sharedMaterial=material;
            shadowSource = sprite.GetComponent<MeshRenderer>();
            shadowSource.shadowCastingMode = ShadowCastingMode.Off;
            HellSchoolActorLighting.Bind(shadowSource,transform,true);
            HitArea(new Vector3(0,.46f,0),new Vector3(.49f,.40f,.13f),false);
            HitArea(new Vector3(0,.78f,0),new Vector3(.28f,.22f,.15f),true);
            Redraw(0,false,0);
            proportion=HellEnemyScaleAnchor.For(gameObject);
            proportion.ConfigureFallback(pixels,W, H,Height,.5f+Height*.02f);
            proportion.ApplyVisual(image);
        }

        public bool TryGetAnomalyFrame(out Texture2D atlas, out Transform quad,
                                       out Vector4 rect, out Vector2 pixels)
        {
            atlas = texture; quad = image; rect = new Vector4(0, 0, 1, 1);
            pixels = new Vector2(W, H);
            return texture != null && image != null;
        }

        private void HitArea(Vector3 center,Vector3 size,bool head)
        {
            var o=new GameObject(head?"Boss head trigger":"Boss torso trigger");
            o.transform.SetParent(pivot,false);o.transform.localPosition=center;
            var box=o.AddComponent<BoxCollider>();box.isTrigger=true;box.size=size;
            o.AddComponent<HellHitbox>().Initialize(health,head);
        }
        private void R(float x,float y,float w,float h,Color32 c)
        {
            int x0=Mathf.FloorToInt(x*W),y0=Mathf.FloorToInt(y*H);
            int wi=Mathf.CeilToInt(w*W),he=Mathf.CeilToInt(h*H);
            for(int yy=Mathf.Max(0,y0);yy<Mathf.Min(H,y0+he);yy++)
                for(int xx=Mathf.Max(0,x0);xx<Mathf.Min(W,x0+wi);xx++)
                    pixels[(H-1-yy)*W+xx]=c;
        }
        private void Redraw(int tint,bool retreat,int flash)
        {
            lastTint=tint;lastRetreat=retreat;lastAttack=flash;
            Array.Clear(pixels,0,pixels.Length);
            Color32 body=tint==3?C(233,184,255):tint==1?C(239,229,217):
                C(84,40,109);
            Color32 accent=tint!=0?body:C(198,120,255);
            // HTML drawEnemy(e,p) exact boss branch.
            R(.30f,.035f,.40f,.18f,C(170,139,180));
            R(.18f,.01f,.64f,.075f,C(36,20,46));
            R(.12f,.20f,.76f,.46f,body);
            R(.02f,.25f,.19f,.40f,body);
            R(.79f,.25f,.19f,.40f,body);
            R(.23f,.64f,.24f,.35f,C(33,21,40));
            R(.55f,.64f,.24f,.35f,C(33,21,40));
            R(.38f,.24f,.24f,.29f,accent);
            R(.08f,.18f,.18f,.10f,C(138,66,176));
            R(.74f,.18f,.18f,.10f,C(138,66,176));
            if(retreat)R(.26f,.08f,.48f,.05f,C(224,164,255));
            R(.40f,.11f,.06f,.032f,C(17,17,17));
            R(.56f,.11f,.06f,.032f,C(17,17,17));
            HellNightmareEnemyLook.SetReaction(material, tint == 1, blink: tint == 3);
            texture.SetPixels32(pixels);texture.Apply(false,false);
        }
        private MeshRenderer shadowSource;

        private void LateUpdate()
        {
            if(pivot==null)return;
            if(player!=null)
            {
                Vector3 d=player.position-transform.position;d.y=0;
                if(d.sqrMagnitude>.001f)pivot.rotation=Quaternion.LookRotation(d);
            }
            int tint=boss!=null&&boss.BlinkFlash>0?3:
                health!=null&&health.HitFlash>0?1:0;
            bool retreat=boss!=null&&boss.Retreating;
            int flash=boss!=null&&boss.ShotFlash>0?1:0;
            if(tint!=lastTint||retreat!=lastRetreat||flash!=lastAttack)
                Redraw(tint,retreat,flash);
            if(cameraView==null||image==null)return;
            Vector3 flat=cameraView.transform.parent!=null?
                cameraView.transform.parent.forward:cameraView.transform.forward;
            flat.y=0;flat.Normalize();
            Vector3 delta=transform.position-cameraView.transform.position;delta.y=0;
            float perpendicular=Vector3.Dot(delta,flat);
            float factor=1f;
            if(perpendicular>.001f)
            {
                float projection=(cameraView.pixelWidth*.5f)/
                    Mathf.Tan(HellWorldScale.HorizontalFovDegrees*Mathf.Deg2Rad*.5f);
                float projected=projection*Height/perpendicular;
                if(projected>cameraView.pixelHeight*1.8f)
                    factor=cameraView.pixelHeight*1.8f/projected;
            }
            if (HellRuntimeProportions.AdjustActors) factor=1f;
            image.localScale=new Vector3(Width*factor,Height*factor,1f);
            image.localPosition=new Vector3(0,.5f+Height*.02f*factor,0);
            if (proportion!=null) proportion.ApplyVisual(image);
            HellSchoolActorShadowCaster.SubmitFallback(this, shadowSource, texture, health != null && health.Alive, Width, Height);
        }
        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint||cameraView==null||
               health==null||!health.Alive||image==null||boss==null)return;
            Vector3 top=image.position+Vector3.up*image.lossyScale.y*.5f;
            Vector3 p=cameraView.WorldToScreenPoint(top);
            if(p.z<=.01f)return;
            // Hide behind logical school walls, not trigger hitboxes.
            Vector3 d=transform.position-cameraView.transform.position;d.y=0;
            float distance=d.magnitude;
            if(distance>.05f&&boss.HasWallBetween(cameraView.transform.position,transform.position))
                return;
            float s=Mathf.Max(.1f,cameraView.pixelHeight/360f);
            float cx=p.x, y=Screen.height-p.y;
            float w=Mathf.Clamp(image.lossyScale.x*cameraView.pixelHeight/
                (2f*Mathf.Tan(cameraView.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(p.z,.1f)),
                13f*s,72f*s);
            Color old=GUI.color;
            if(boss.IsSwinging)
            {
                Vector3 bottom=image.position-Vector3.up*image.lossyScale.y*.5f;
                Vector3 bottomScreen=cameraView.WorldToScreenPoint(bottom);
                if(bottomScreen.z>0)
                {
                    float projectedHeight=Mathf.Max(0f,p.y-bottomScreen.y);
                    HellHeavyMeleeArcFx.Draw(
                        new Vector2(cx,y+projectedHeight*.38f),
                        w,boss.SwingOpacity,true,1.17f);
                }
            }
            if(health.Hp<health.MaxHp)
            {
                Draw(cx-w*.5f,y-6*s,w,3*s,C(12,8,9));
                Draw(cx-w*.5f,y-6*s,w*health.Hp/health.MaxHp,3*s,
                    health.RegenBarBlinkOn?C(132,220,146):C(198,120,255));
            }
            if(boss.IsChargingCannon)
            {
                // Long visible firing lane, clamped to the wall calculated
                // at lock start. The Boss cannot silently redirect it later.
                Vector3 startWorld=transform.position+Vector3.up*HellRuntimeProportions.BeamHeight(transform);
                Vector3 endWorld=startWorld+boss.CannonAimDirection*
                                  boss.CannonAimDistance;
                Vector3 startScreen=cameraView.WorldToScreenPoint(startWorld);
                Vector3 endScreen=cameraView.WorldToScreenPoint(endWorld);
                if(startScreen.z>0f&&endScreen.z>0f)
                    WarningLine(
                        new Vector2(startScreen.x,Screen.height-startScreen.y),
                        new Vector2(endScreen.x,Screen.height-endScreen.y),
                        2.2f*s,
                        new Color(1f,.45f,.99f,.52f+
                            .25f*Mathf.Abs(Mathf.Sin(Time.time*12f))));
            }
            if(boss.IsAiming||boss.IsMeleeWarning)
            {
                float bw=Mathf.Clamp(w,26*s,82*s);
                float progress=boss.IsAiming?boss.AimProgress:boss.MeleeProgress;
                Draw(cx-bw*.5f,y-16*s,bw,5*s,C(12,4,6));
                Draw(cx-bw*.5f+s,y-15*s,(bw-2*s)*progress,3*s,
                     boss.IsChargingCannon?C(255,183,250):C(190,82,255));
                var label=new GUIStyle(GUI.skin.label)
                {
                    alignment=TextAnchor.MiddleCenter,
                    fontSize=Mathf.Max(7,Mathf.RoundToInt(7*s))
                };
                label.normal.textColor=C(221,168,255);
                GUI.Label(new Rect(cx-bw*.5f-4*s,y-33*s,bw+8*s,15*s),
                    boss.IsChargingCannon?"MAGIC CANNON":
                    boss.IsAiming?"VOID LOCK":"CRUSH",label);
            }
            GUI.color=old;
        }
        private static void WarningLine(Vector2 a,Vector2 b,
                                        float thickness,Color color)
        {
            Vector2 delta=b-a;
            if(delta.sqrMagnitude<.01f)return;
            Matrix4x4 old=GUI.matrix;
            GUIUtility.RotateAroundPivot(
                Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,a);
            Draw(a.x,a.y,delta.magnitude,thickness,color);
            GUI.matrix=old;
        }
        private static void Draw(float x,float y,float w,float h,Color tint)
        {GUI.color=tint;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);}
        public void DisableHitboxes()
        {
            if(pivot==null)return;
            foreach(HellHitbox box in pivot.GetComponentsInChildren<HellHitbox>())
            {
                Collider c=box.GetComponent<Collider>();
                if(c!=null)c.enabled=false;
            }
        }
        private void OnDisable()
        {
            HellSchoolActorShadowCaster.Forget(shadowSource);
        }

        private void OnDestroy()
        {
            if(heavyFxAcquired)
            {
                HellHeavyMeleeArcFx.Release();
                heavyFxAcquired=false;
            }
            if(material!=null)Destroy(material);
            if(texture!=null)Destroy(texture);
            if(mesh!=null)Destroy(mesh);
        }
    }
}

