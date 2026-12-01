using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// HTML v7.4 F3 / NEXT RUN settings, in-game and prefab-free.
    /// Suspends gameplay without affecting combat clocks on resume.
    /// Sensitivity preview takes effect immediately; all other fields take
    /// effect only via APPLY / SAME or APPLY / NEW (both restart).
    /// </summary>
    [DefaultExecutionOrder(-1200)]
    public sealed class HellTunePanel : MonoBehaviour
    {
        private static readonly string[] Names =
        {
            "Easy max HP", "Normal max HP", "Hard max HP", "Move speed",
            "Mouse sensitivity", "Revolver damage",
            "Revolver spread start", "Revolver spread / unit",
            "Revolver maximum spread", "Shotgun pellet damage",
            "Shotgun capacity", "Easy enemies", "Normal enemies",
            "Hard enemies (fixed)", "Enemy speed multiplier",
            "Enemy damage multiplier", "Regeneration delay",
            "Regeneration / HP / sec", "Map size", "Max active enemies (6-20)"
        };

        private static readonly float[] Steps =
        {
            1f,1f,1f,.1f,.05f,1f,.5f,.01f,.1f,1f,1f,1f,1f,1f,
            .05f,.05f,1f,.005f,1f,1f
        };

        private HellGameBootstrap bootstrap;
        private HellTuneSettings draft;
        private readonly string[] numbers=new string[Names.Length];
        private string seedInput="";
        private Vector2 scroll;
        private bool open;
        private float previousTimeScale = 1f;
        private GUIStyle heading, label, field, button, hint;
        public static bool IsOpen { get; private set; }
        public bool Visible => open;
#if UNITY_EDITOR
        public static bool SuppressForGameViewCapture { get; set; }
#endif

        public void Initialize(HellGameBootstrap owner)
        {
            bootstrap=owner;
            IsOpen=false;
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (SuppressForGameViewCapture) return;
#endif
            Keyboard k=Keyboard.current;
            if(k==null || HellGameFlow.IsResults)return;
            if(k.f3Key.wasPressedThisFrame)
            {
                if(open) Close();
                else Open();
            }
            else if(open && k.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        // Explicit title/pause Settings button entry, using the same F3 panel.
        public void OpenFromMenu() { Open(); }

        private void Open()
        {
            if(open) return;
            open=true;
            IsOpen=true;
            previousTimeScale=Time.timeScale;
            Time.timeScale=0f;
            draft=HellTuning.Current.Copy();
            SyncFields();
            seedInput=bootstrap!=null ? bootstrap.CurrentSeed.ToString(CultureInfo.InvariantCulture) : "0";
            scroll=Vector2.zero;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        private void Close()
        {
            if(!open)return;
            open=false;
            IsOpen=false;
            Time.timeScale=previousTimeScale;
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        private void SyncFields()
        {
            float[] value=Values();
            for(int i=0;i<numbers.Length;i++)
                numbers[i]=value[i].ToString("0.###",CultureInfo.InvariantCulture);
        }

        private float[] Values()
        {
            return new[]
            {
                draft.EasyHp,draft.NormalHp,draft.HardHp,draft.MoveSpeed,
                draft.MouseSensitivity,draft.RevolverDamage,
                draft.RevolverSpreadStart,draft.RevolverSpreadPerUnit,
                draft.RevolverMaxSpreadDeg,draft.ShotgunDamage,
                draft.ShotgunCapacity,draft.EnemyCountEasy,
                draft.EnemyCountNormal,draft.EnemyCountHard,
                draft.EnemySpeedMul,draft.EnemyDamageMul,
                draft.RegenDelay,draft.RegenRate,draft.MapSize,draft.MaxActiveEnemies
            };
        }

        private void SetField(int i,float v)
        {
            switch(i)
            {
                case 0: draft.EasyHp=v;break;
                case 1: draft.NormalHp=v;break;
                case 2: draft.HardHp=v;break;
                case 3: draft.MoveSpeed=v;break;
                case 4:
                    draft.MouseSensitivity=Mathf.Clamp(v,.2f,3f);
                    // Unlike HTML's NEXT RUN, mouse sensitivity is deliberately
                    // previewed immediately as requested; CLOSE keeps it.
                    HellTuning.Current.MouseSensitivity=draft.MouseSensitivity;
                    break;
                case 5: draft.RevolverDamage=v;break;
                case 6: draft.RevolverSpreadStart=v;break;
                case 7: draft.RevolverSpreadPerUnit=v;break;
                case 8: draft.RevolverMaxSpreadDeg=v;break;
                case 9: draft.ShotgunDamage=v;break;
                case 10: draft.ShotgunCapacity=Mathf.RoundToInt(v);break;
                case 11: draft.EnemyCountEasy=Mathf.RoundToInt(v);break;
                case 12: draft.EnemyCountNormal=Mathf.RoundToInt(v);break;
                case 14: draft.EnemySpeedMul=v;break;
                case 15: draft.EnemyDamageMul=v;break;
                case 16: draft.RegenDelay=v;break;
                case 17: draft.RegenRate=v;break;
                case 19: draft.MaxActiveEnemies=Mathf.RoundToInt(Mathf.Clamp(v,6f,20f));break;
                case 18: draft.MapSize=Mathf.RoundToInt(v);break;
            }
        }

        private void ReadFields()
        {
            for(int i=0;i<numbers.Length;i++)
            {
                if(i==13)continue;
                if(float.TryParse(numbers[i],NumberStyles.Float,
                                  CultureInfo.InvariantCulture,out float v) &&
                   !float.IsNaN(v) && !float.IsInfinity(v))
                    SetField(i,v);
            }
            draft.Clamp();
            SyncFields();
        }

        private void Apply(bool same)
        {
            ReadFields();
            HellTuning.Apply(draft);
            uint? seed=null;
            if(same && uint.TryParse(seedInput,NumberStyles.Integer,
                                     CultureInfo.InvariantCulture,out uint parsed))
                seed=parsed;
            Close();
            if(bootstrap!=null)bootstrap.ApplyTuning(same,seed);
        }

        private void EnsureStyles()
        {
            if(heading!=null)return;
            heading=new GUIStyle(GUI.skin.label)
            {
                fontSize=19,fontStyle=FontStyle.Bold,
                alignment=TextAnchor.MiddleLeft
            };
            heading.normal.textColor=new Color32(225,208,190,255);
            label=new GUIStyle(GUI.skin.label){fontSize=12,
                alignment=TextAnchor.MiddleLeft};
            label.normal.textColor=new Color32(210,190,173,255);
            field=new GUIStyle(GUI.skin.textField)
            {
                fontSize=13,alignment=TextAnchor.MiddleRight
            };
            field.normal.textColor=Color.white;
            button=new GUIStyle(GUI.skin.button){fontSize=13,fontStyle=FontStyle.Bold};
            hint=new GUIStyle(GUI.skin.label){fontSize=11,wordWrap=true};
            hint.normal.textColor=new Color32(180,155,143,255);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private string shadowPilotStatus;

        private void DrawShadowPilot(float y, float width)
        {
            var geometry = bootstrap?.CurrentGeometry;
            if (geometry?.Lighting == null || bootstrap.CurrentMap == null ||
                bootstrap.CurrentMap.IsTraining || HellGameFlow.IsTitle) return;

            var pilot = geometry.ShadowPilot;
            if (pilot == null)
            {
                if (GUI.Button(new Rect(0, y, width, 25), "START WALL SHADOW PILOT (one lamp)", button))
                {
                    try
                    {
                        geometry.StartShadowPilot();
                        shadowPilotStatus = null;
                    }
                    catch (System.Exception exception)
                    {
                        geometry.StopShadowPilot();
                        shadowPilotStatus = exception.Message;
                        Debug.LogWarning(shadowPilotStatus);
                    }
                }
                if (!string.IsNullOrEmpty(shadowPilotStatus))
                    GUI.Label(new Rect(0, y+28, width, 38), shadowPilotStatus, hint);
                return;
            }

            GUI.Label(new Rect(0, y, width, 22),
                "REALTIME WALL SHADOWS / " + pilot.Mode + " / lamp " + pilot.Plan.Lamp.Cell, label);
            float w = width / 4;
            for (int index = 0; index < 3; index++)
            {
                var mode = (HellSchoolShadowMode)index;
                if (GUI.Button(new Rect(index*w, y+24, w-3, 25), mode.ToString().ToUpperInvariant(), button))
                    pilot.Select(mode);
            }
            if (GUI.Button(new Rect(3*w, y+24, w-3, 25), "END PILOT", button)) geometry.StopShadowPilot();
            if (GUI.Button(new Rect(0, y+52, width, 25), "MOVE TO WALL SHADOW TEST VIEW", button))
            {
                var actor = UnityEngine.Object.FindFirstObjectByType<HellPlayerMotor>();
                if (actor == null) return;
                var pose = pilot.Plan;
                var aim = Quaternion.LookRotation(pose.Target-pose.Eye).eulerAngles;
                actor.RestoreProportionTestPose(pose.Eye-Vector3.up*HellRuntimeProportions.Profile.EyeHeight,
                    aim.y, -Mathf.DeltaAngle(0, aim.x));
            }
        }
#endif

        private void OnGUI()
        {
#if UNITY_EDITOR
            if (SuppressForGameViewCapture) return;
#endif
            if(!open)return;
            EnsureStyles();
            int oldDepth=GUI.depth;
            Color oldColor=GUI.color;
            GUI.depth=-60;
            GUI.color=new Color(0f,0f,0f,.88f);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),
                            Texture2D.whiteTexture);
            GUI.color=Color.white;

            float width=Mathf.Min(680f,Screen.width-24f);
            float height=Mathf.Min(540f,Screen.height-20f);
            var panel=new Rect((Screen.width-width)*.5f,
                               (Screen.height-height)*.5f,width,height);
            GUI.color=new Color(.085f,.07f,.074f,.97f);
            GUI.DrawTexture(panel,Texture2D.whiteTexture);
            GUI.color=new Color(.55f,.20f,.23f);
            GUI.DrawTexture(new Rect(panel.x,panel.y,panel.width,3f),
                            Texture2D.whiteTexture);
            GUI.color=Color.white;

            GUI.Label(new Rect(panel.x+16,panel.y+10,width-32,30),
                      "F3 / NEXT RUN",heading);
            GUI.Label(new Rect(panel.x+16,panel.y+42,width-32,38),
                      "Gameplay is paused. Mouse sensitivity 0.2x-3.0x updates immediately.\n" +
                      "Other values apply on restart; difficulty multipliers still stack.",hint);
            float innerWidth=width-32f;
            float rowH=34f;
            float scrollTop=panel.y+84f;
            float footerHeight=102f;
            float viewportH=Mathf.Max(70f,height-84f-footerHeight);
            var viewport=new Rect(panel.x+16,scrollTop,innerWidth,viewportH);
            float contentHeight=Mathf.Ceil(Names.Length/2f)*rowH+260f;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            contentHeight += 85f;
#endif
            scroll=GUI.BeginScrollView(viewport,scroll,
                 new Rect(0,0,innerWidth-12f,contentHeight),false,true);

            float colWidth=(innerWidth-26f)/2f;
            float fieldWidth=Mathf.Clamp(colWidth*.27f,66f,92f);
            for(int i=0;i<Names.Length;i++)
            {
                int column=i%2,row=i/2;
                float x=column*(colWidth+12f);
                float y=row*rowH;
                float labelWidth=colWidth-fieldWidth-8f;
                GUI.Label(new Rect(x,y+3f,labelWidth,25f),Names[i],label);
                if(i==13)
                {
                    GUI.enabled=false;
                    GUI.TextField(new Rect(x+labelWidth+4,y+2f,fieldWidth,25f),"36",field);
                    GUI.enabled=true;
                    continue;
                }
                string next=GUI.TextField(new Rect(x+labelWidth+4,y+2f,fieldWidth,25f),
                                          numbers[i],field);
                if(next!=numbers[i])
                {
                    numbers[i]=next;
                    if(i==4 && float.TryParse(next,NumberStyles.Float,
                         CultureInfo.InvariantCulture,out float newSens))
                        SetField(i,newSens);
                }
            }
            float profileY=Mathf.Ceil(Names.Length/2f)*rowH+6f;
            GUI.Label(new Rect(0,profileY,innerWidth-20,22),
                "SCALE TEST "+HellRuntimeProportions.Mode+" / restart same Seed, reset battle",label);
            int requested=-1;
            string[] profileNames={"ORIGINAL","A / BUILDING","C / COMBINED"};
            for (int i=0; i<3; i++)
                if (GUI.Button(new Rect(i*(innerWidth-20)/3f,profileY+26,(innerWidth-28)/3f,27),
                    profileNames[i],button)) requested=i;
            var decor=bootstrap?.CurrentGeometry?.Decorations;
            if (decor?.Institution!=null && GUI.Button(new Rect(0,profileY+58,innerWidth-24,26),
                "SCHOOL INFO / "+(decor.IsAnomalous?"ANOMALOUS":"NORMAL")+" / toggle in place",button))
                decor.SetAnomalous(!decor.IsAnomalous);
            var dynamicLayer=bootstrap?.CurrentGeometry?.Dynamic;
            if(dynamicLayer!=null && GUI.Button(new Rect(0,profileY+88,innerWidth-24,26),
                "DYNAMIC / "+(dynamicLayer.Enabled?"LOW":"OFF")+" / toggle in place",button))
                dynamicLayer.SetEnabled(!dynamicLayer.Enabled);
            var lighting=bootstrap?.CurrentGeometry?.Lighting;
            if(lighting!=null){
                GUI.Label(new Rect(0,profileY+118,innerWidth-24,22),"LIGHTING / "+lighting.Profile+" / no battle reset",label);
                string[] lightingNames={"BASELINE","A Gentle","B Spatial","C Dramatic"};
                for(int i=0;i<4;i++)
                    if(GUI.Button(new Rect(i*(innerWidth-24)/4f,profileY+142,(innerWidth-28)/4f,25),lightingNames[i],button))
                        lighting.Select((HellSchoolLightingProfile)i);
            }
            if (bootstrap != null && bootstrap.HasRealtimeShadowRun)
            {
                var realtime = bootstrap.CurrentGeometry?.RealtimeShadows;
                bool pilot = bootstrap.CurrentGeometry?.ShadowPilot != null;
                string status = pilot ? " / PILOT ACTIVE" :
                    " / ACTIVE LIGHTS " + (realtime?.ActiveCount ?? 0) + "/" + HellSchoolRealtimeShadowController.Budget;
                GUI.Label(new Rect(0,profileY+174,innerWidth-24,22),
                    "RT SHADOWS: " + bootstrap.RealtimeShadowMode.ToString().ToUpperInvariant() + status,label);
                GUI.Label(new Rect(0,profileY+222,innerWidth-24,22),
                    $"SHADOW PROXIES {realtime?.ActorProxyCount ?? 0} / FPS {1f / Mathf.Max(.001f, Time.unscaledDeltaTime):F0}", label);
                float w = (innerWidth-24)/3;
                for (int i=0;i<3;i++)
                {
                    var mode = (HellSchoolShadowMode)i;
                    if (GUI.Button(new Rect(i*w,profileY+199,w-3,25),mode.ToString().ToUpperInvariant(),button))
                        bootstrap.SelectRealtimeShadows(mode);
                }
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DrawShadowPilot(profileY+247,innerWidth-24);
#endif
            GUI.EndScrollView();
            if (requested>=0)
            {
                Close();
                if (bootstrap!=null) bootstrap.ApplyProportionTest((HellProportionMode)requested);
                GUI.color=oldColor;
                GUI.depth=oldDepth;
                return;
            }

            float footer=panel.y+height-94f;
            // A large slider complements precise numerical sensitivity entry.
            GUI.Label(new Rect(panel.x+16,footer-3f,172f,22f),
                      "MOUSE SENSITIVITY",label);
            float sliderX=panel.x+195f,sliderW=width-290f;
            float currentSens=draft.MouseSensitivity;
            float changed=GUI.HorizontalSlider(
                new Rect(sliderX,footer+3f,Mathf.Max(60f,sliderW),19f),
                currentSens,.2f,3f);
            if(Mathf.Abs(changed-currentSens)>.0001f)
            {
                changed=Mathf.Round(changed*20f)/20f;
                SetField(4,changed);
                numbers[4]=draft.MouseSensitivity.ToString("0.00",
                                              CultureInfo.InvariantCulture);
            }
            GUI.Label(new Rect(panel.x+width-92f,footer-4f,80f,24f),
                draft.MouseSensitivity.ToString("0.00",CultureInfo.InvariantCulture)+"x",label);

            GUI.Label(new Rect(panel.x+16,footer+29f,42f,23f),"Seed",label);
            seedInput=GUI.TextField(
                new Rect(panel.x+62f,footer+29f,155f,24f),seedInput,field);

            float buttonsX=panel.x+width-365f;
            if(GUI.Button(new Rect(buttonsX,footer+29f,126f,27f),"APPLY / SAME",button))
                Apply(true);
            if(GUI.Button(new Rect(buttonsX+131f,footer+29f,126f,27f),"APPLY / NEW",button))
                Apply(false);
            if(GUI.Button(new Rect(buttonsX+262f,footer+29f,98f,27f),"CLOSE",button))
                Close();
            GUI.Label(new Rect(panel.x+16,panel.y+height-18f,width-32f,17f),
                      "F3 / Esc closes · SAME uses entered Seed · NEW rolls a new Seed",hint);
            GUI.color=oldColor;
            GUI.depth=oldDepth;
        }

        private void OnDestroy()
        {
            if(open) Close();
            IsOpen=false;
        }

        private void OnDisable()
        {
            if(open) Close();
        }
    }
}
