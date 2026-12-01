using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Real menu lifecycle independent from the temporary F4/F5/F6 range.
    /// Explicit screen state prevents paused/title GUI from still driving AI.
    /// </summary>
    public enum HellScreen { Title, Playing, Paused, Results }

    public static class HellGameFlow
    {
        public static HellScreen Screen { get; private set; } = HellScreen.Title;
        public static bool IsPlaying => Screen == HellScreen.Playing;
        public static bool IsTitle => Screen == HellScreen.Title;
        public static bool IsPaused => Screen == HellScreen.Paused;
        public static bool IsResults => Screen == HellScreen.Results;
        public static bool BlocksGameplay => Screen != HellScreen.Playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Screen = HellScreen.Title; }

        public static void Set(HellScreen screen) { Screen = screen; }
    }

    /// <summary>
    /// Dark, red-accented school menu drawn at a virtual 640x360 resolution.
    /// No additional scene, font asset, imported image, prefab or Canvas setup.
    /// The title uses a cached procedural hallway backdrop for this first pass.
    /// </summary>
    [DefaultExecutionOrder(-1500)]
    public sealed class HellGameMenu : MonoBehaviour
    {
        private HellGameBootstrap bootstrap;
        private HellRunDirector run;
        private HellTunePanel tune;
        private Texture2D backdrop;
        private GUIStyle heading, brandTitle, japaneseTagline, subtitle, caption, body, action, footer, result;
        private Font japaneseFont;
        private HellRunDifficulty selected = HellRunDifficulty.Normal;
        private bool debugSession;
        private bool trainingSession;
        private float previousScale = 1f;

        public void Initialize(HellGameBootstrap owner, HellRunDirector director,
                               HellTunePanel settings)
        {
            bootstrap = owner;
            run = director;
            tune = settings;
            if (backdrop == null) backdrop = CreateBackdrop();
            EnterTitle();
        }

        public void EnterTitle()
        {
            HellGameFlow.Set(HellScreen.Title);
            Time.timeScale = 0f;
            debugSession = false;
            trainingSession = false;
            UnlockCursor();
        }

        public void EnterGame(bool testRange, bool isTraining = false)
        {
            debugSession = testRange;
            trainingSession = isTraining;
            Time.timeScale = 1f;
            HellGameFlow.Set(HellScreen.Playing);
            // Never capture on the same click used for the START button.
            UnlockCursor();
        }

        public void ShowResults()
        {
            if (!HellGameFlow.IsPlaying && !HellGameFlow.IsPaused) return;
            HellGameFlow.Set(HellScreen.Results);
            Time.timeScale = 0f;
            UnlockCursor();
        }

        public void Pause()
        {
            if (!HellGameFlow.IsPlaying || HellTunePanel.IsOpen) return;
            previousScale = Time.timeScale;
            HellGameFlow.Set(HellScreen.Paused);
            Time.timeScale = 0f;
            UnlockCursor();
        }

        public void Resume()
        {
            if (!HellGameFlow.IsPaused || HellTunePanel.IsOpen) return;
            Time.timeScale = previousScale > 0f ? previousScale : 1f;
            HellGameFlow.Set(HellScreen.Playing);
            UnlockCursor();
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (bootstrap == null || HellTunePanel.IsOpen) return;
            Keyboard k = Keyboard.current;
            if (k == null) return;

            if (HellGameFlow.IsTitle)
            {
                if (k.digit1Key.wasPressedThisFrame) selected = HellRunDifficulty.Easy;
                if (k.digit2Key.wasPressedThisFrame) selected = HellRunDifficulty.Normal;
                if (k.digit3Key.wasPressedThisFrame) selected = HellRunDifficulty.Hard;
                if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)
                    bootstrap.StartMenuRun(selected);
                return;
            }

            if (HellGameFlow.IsPlaying && k.escapeKey.wasPressedThisFrame)
                Pause();
            else if (HellGameFlow.IsPaused && k.escapeKey.wasPressedThisFrame)
                Resume();
            else if (HellGameFlow.IsResults)
            {
                if (k.rKey.wasPressedThisFrame)
                {
                    if (trainingSession) bootstrap.StartTrainingMode(bootstrap.TrainingDifficulty);
                    else if (debugSession) bootstrap.StartTestRange();
                    else bootstrap.StartMenuRun(run.Profile.Difficulty);
                }
                if (k.tKey.wasPressedThisFrame)
                {
                    if (trainingSession) bootstrap.StartTrainingMode(bootstrap.TrainingDifficulty,true);
                    else if (debugSession) bootstrap.StartTestRange(true);
                    else bootstrap.StartMenuRun(run.Profile.Difficulty, true);
                }
            }
        }

        private void OnGUI()
        {
            if (HellGameFlow.IsPlaying || HellTunePanel.IsOpen) return;
            if (backdrop == null) backdrop = CreateBackdrop();
            PrepareStyles();

            float scale = Mathf.Max(.1f, Mathf.Min(Screen.width / 640f,
                                                   Screen.height / 360f));
            float ox = (Screen.width - 640f * scale) * .5f;
            float oy = (Screen.height - 360f * scale) * .5f;
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            int previousDepth = GUI.depth;
            GUI.depth = -100;
            GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0f),
                                       Quaternion.identity, Vector3.one * scale);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(-ox/scale,-oy/scale,Screen.width/scale,
                              Screen.height/scale),
                     new Color(.012f,.013f,.018f,1f));
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0,0,640,360),backdrop);
                Fill(new Rect(0,0,640,360),new Color(.018f,.012f,.02f,.44f));
                Fill(new Rect(0,0,640,360),new Color(.0f,.0f,.0f,.18f));
                Fill(new Rect(0,0,640,3),new Color(.65f,.12f,.19f,.88f));
                Fill(new Rect(0,357,640,3),new Color(.40f,.09f,.13f,.80f));
            }

            switch (HellGameFlow.Screen)
            {
                case HellScreen.Title: DrawTitle(); break;
                case HellScreen.Paused: DrawPause(); break;
                case HellScreen.Results: DrawResults(); break;
            }

            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
            GUI.depth = previousDepth;
        }

        private void DrawTitle()
        {
            Fill(new Rect(0,0,285,360),new Color(.016f,.015f,.021f,.78f));
            Fill(new Rect(296,49,1,255),new Color(.52f,.17f,.20f,.83f));
            GUI.color = Color.white;
            GUI.Label(new Rect(26,34,256,20),"FAR EAST MADHOUSE // 03",caption);
            GUI.Label(new Rect(26,85,270,52),japaneseFont != null ? "退魔の饗宴" : "NIGHTMARE BANQUET",brandTitle);
            GUI.Label(new Rect(26,141,267,40),"NIGHTMARE BANQUET",subtitle);
            Fill(new Rect(26,191,45,2),new Color(.80f,.19f,.24f));
            GUI.Label(new Rect(26,206,252,28),japaneseFont != null ? "心の闇を撃ち抜け。" : "FACE YOUR INNER DARKNESS.",japaneseTagline);
            GUI.Label(new Rect(26,243,252,70),
                "NO SAFE CORRIDORS.\nNO CERTAIN ENEMIES.\nONLY SHADOWS TO FACE.",body);
            GUI.Label(new Rect(26,329,260,18),"PROCEDURAL NIGHTMARE · RETRO FPS",footer);

            GUI.Label(new Rect(324,36,278,24),"CHOOSE YOUR CONDITION",subtitle);
            GUI.Label(new Rect(328,66,280,18),"DIFFICULTY / PATIENT FILE",caption);

            DifficultyButton(new Rect(322,92,289,44),
                HellRunDifficulty.Easy, "01  EASY",
                HellTuning.Current.EnemyCountEasy+" HOSTILES   ·   "+HellTuning.Current.EasyHp.ToString("F0")+" HP");
            DifficultyButton(new Rect(322,141,289,44),
                HellRunDifficulty.Normal, "02  NORMAL",
                HellTuning.Current.EnemyCountNormal+" HOSTILES   ·   FINAL BOSS");
            DifficultyButton(new Rect(322,190,289,44),
                HellRunDifficulty.Hard, "03  HARD",
                "36 HOSTILES   ·   2 BOSSES");

            if (MenuButton(new Rect(322,246,289,37),"BEGIN / "+selected.ToString().ToUpperInvariant(),true))
                bootstrap.StartMenuRun(selected);

            if (MenuButton(new Rect(322,291,108,27),"F3 SETTINGS",false))
                tune.OpenFromMenu();
            if (MenuButton(new Rect(436,291,107,27),"TRAINING",false))
                bootstrap.StartTrainingMode(selected);
            if (MenuButton(new Rect(549,291,62,27),"TEST",false))
                bootstrap.StartTestRange();
            GUI.Label(new Rect(322,330,300,17),"1/2/3 SELECT   ·   ENTER BEGIN   ·   F3 TUNE",footer);
        }

        private void DifficultyButton(Rect rect,HellRunDifficulty choice,
                                      string title,string details)
        {
            bool chosen=selected==choice;
            Fill(rect,chosen?new Color(.35f,.085f,.115f,.91f):
                             new Color(.055f,.052f,.065f,.88f));
            Fill(new Rect(rect.x,rect.y,chosen?4f:2f,rect.height),
                 chosen?new Color(.93f,.31f,.34f):
                        new Color(.37f,.18f,.21f));
            GUI.color=Color.white;
            GUI.Label(new Rect(rect.x+13,rect.y+2,267,22),title,body);
            GUI.Label(new Rect(rect.x+13,rect.y+22,266,18),details,caption);
            if(GUI.Button(rect,GUIContent.none,GUIStyle.none))selected=choice;
        }

        private void DrawPause()
        {
            Fill(new Rect(172,35,296,289),new Color(.018f,.019f,.025f,.94f));
            Fill(new Rect(172,35,296,3),new Color(.72f,.15f,.22f));
            GUI.color=Color.white;
            GUI.Label(new Rect(190,52,260,49),"PAUSED",heading);
            GUI.Label(new Rect(190,105,264,28),
                trainingSession?"TRAINING / "+bootstrap.TrainingDifficulty :
                debugSession?"TEST RANGE":"RUN / "+(run!=null?run.Profile.Name:""),subtitle);
            if (MenuButton(new Rect(191,150,256,35),"RESUME",true))Resume();
            if (MenuButton(new Rect(191,194,256,31),"F3  SETTINGS",false))
                tune.OpenFromMenu();
            if (MenuButton(new Rect(191,233,256,31),"RESTART / NEW SEED",false))
            {
                if(trainingSession)bootstrap.StartTrainingMode(bootstrap.TrainingDifficulty);
                else if(debugSession)bootstrap.StartTestRange();
                else bootstrap.StartMenuRun(run.Profile.Difficulty);
            }
            if (MenuButton(new Rect(191,273,256,31),"RETURN TO TITLE",false))
                bootstrap.ReturnToTitle();
            GUI.Label(new Rect(190,313,260,17),"ESC RESUME  ·  WORLD CLOCK STOPPED",footer);
        }

        private void DrawResults()
        {
            // Separate the session label from the outcome at the 640x360
            // reference size; TRAINING CONSUMED cannot fit a single heading.
            Fill(new Rect(130,22,380,316),new Color(.018f,.019f,.025f,.94f));
            Fill(new Rect(130,22,380,3),new Color(.72f,.15f,.22f));
            GUI.color=Color.white;
            bool win=run!=null && run.Won;
            GUI.Label(new Rect(152,38,336,18),
                      trainingSession?"TRAINING":debugSession?"TEST RANGE":"RUN RESULTS",caption);
            GUI.Label(new Rect(152,60,336,44),
                      !trainingSession && !debugSession && win?"ALL QUIET":"CONSUMED",result);
            GUI.Label(new Rect(152,110,336,24),
                trainingSession ? "FOUR-ROOM SURVIVAL" :
                debugSession ? "DIAGNOSTIC RANGE" :
                run!=null ? (run.Profile.Name+"  ·  GRADE "+run.Grade) : "",subtitle);
            GUI.Label(new Rect(152,146,336,64),
                trainingSession ? "1-5 SUMMON REAL ENEMIES\nNO WAVE LIMIT OR FORMAL SCORE." :
                debugSession ? "F4 / F5 / F6 TEST SESSION\nNO FORMAL SCORE IS RECORDED." :
                run!=null
                    ? "KILLS   "+run.Kills+" / "+run.Total+
                      "\nSCORE   "+run.Score+
                      "\nHEADSHOTS   "+run.Headshots
                    : "",body);
            if (MenuButton(new Rect(152,222,336,35),
                           trainingSession?"RETRY TRAINING":"RETRY / NEW SEED",true))
            {
                if(trainingSession) bootstrap.StartTrainingMode(bootstrap.TrainingDifficulty);
                else if(debugSession) bootstrap.StartTestRange();
                else bootstrap.StartMenuRun(run.Profile.Difficulty);
            }
            if (MenuButton(new Rect(152,266,336,34),"RETURN TO TITLE",false))
                bootstrap.ReturnToTitle();
            GUI.Label(new Rect(152,310,336,18),
                      trainingSession?"R / T RETRY  ·  FIXED FOUR-ROOM MAP":
                                      "R NEW SEED  ·  T SAME SEED",footer);
        }

        private bool MenuButton(Rect r,string text,bool primary)
        {
            Fill(r,primary?new Color(.56f,.13f,.18f,.96f):
                           new Color(.12f,.105f,.117f,.94f));
            Fill(new Rect(r.x,r.y,3f,r.height),
                 primary?new Color(1f,.43f,.44f):new Color(.43f,.23f,.27f));
            GUI.color=Color.white;
            return GUI.Button(r,text,action);
        }

        private void PrepareStyles()
        {
            if(heading!=null)return;
            heading=new GUIStyle(GUI.skin.label)
            {
                fontSize=33,fontStyle=FontStyle.Bold,
                alignment=TextAnchor.MiddleLeft
            };
            heading.normal.textColor=new Color32(240,230,223,255);
            japaneseFont=LoadJapaneseFont();
            // Native Windows fonts avoid square placeholders for Japanese kanji.
            brandTitle=new GUIStyle(heading)
            {
                font=japaneseFont,
                fontSize=japaneseFont != null ? 32 : 17,
                clipping=TextClipping.Clip
            };
            japaneseTagline=new GUIStyle(subtitle)
            {
                font=japaneseFont,
                fontSize=japaneseFont != null ? 15 : 13
            };
            subtitle=new GUIStyle(GUI.skin.label)
            {
                fontSize=16,fontStyle=FontStyle.Bold,
                alignment=TextAnchor.MiddleLeft
            };
            subtitle.normal.textColor=new Color32(208,153,153,255);
            caption=new GUIStyle(GUI.skin.label)
            {
                fontSize=10,alignment=TextAnchor.MiddleLeft
            };
            caption.normal.textColor=new Color32(175,156,151,255);
            body=new GUIStyle(GUI.skin.label)
            {
                fontSize=13,fontStyle=FontStyle.Normal,
                alignment=TextAnchor.MiddleLeft,
                wordWrap=true
            };
            body.normal.textColor=new Color32(224,212,203,255);
            action=new GUIStyle(GUI.skin.button)
            {
                fontSize=14,fontStyle=FontStyle.Bold,
                alignment=TextAnchor.MiddleCenter
            };
            action.normal.background=null;
            action.hover.background=null;
            action.active.background=null;
            action.focused.background=null;
            action.normal.textColor=Color.white;
            action.hover.textColor=Color.white;
            action.active.textColor=Color.white;
            action.focused.textColor=Color.white;
            footer=new GUIStyle(caption){fontSize=9};
            result=new GUIStyle(heading)
            {
                fontSize=30,wordWrap=false,clipping=TextClipping.Clip,
                padding=new RectOffset(0,0,0,0)
            };
        }

        private static Font LoadJapaneseFont()
        {
            const string required="退魔の饗宴心の闇を撃ち抜け。";
            string[] preferred=
            {
                "Yu Gothic UI", "Yu Gothic", "Meiryo", "MS Gothic",
                "Noto Sans CJK JP", "Noto Sans JP", "Hiragino Sans",
                "Hiragino Kaku Gothic ProN", "IPAexGothic"
            };
            string[] installed=Font.GetOSInstalledFontNames();
            foreach (string family in preferred)
            {
                if (System.Array.FindIndex(installed,
                    name=>string.Equals(name,family,System.StringComparison.OrdinalIgnoreCase))<0)
                    continue;
                Font candidate=null;
                try
                {
                    candidate=Font.CreateDynamicFontFromOSFont(family,32);
                    if (candidate==null) continue;
                    candidate.RequestCharactersInTexture(required,32,FontStyle.Normal);
                    bool complete=true;
                    foreach (char glyph in required)
                        if (!candidate.HasCharacter(glyph)) { complete=false; break; }
                    if (complete) return candidate;
                }
                catch (System.Exception error)
                {
                    Debug.LogWarning("Japanese menu font "+family+" unavailable: "+error.Message);
                }
                if (candidate!=null) Destroy(candidate);
            }
            Debug.LogWarning("No Japanese menu font with the required kanji was found. Using an English title instead of square glyphs.");
            return null;
        }

        private static void Fill(Rect bounds,Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(bounds,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        private static Texture2D CreateBackdrop()
        {
            const int w=320,h=180;
            var tex=new Texture2D(w,h,TextureFormat.RGB24,false)
            {
                name="School passage / procedural title image",
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,
                hideFlags=HideFlags.HideAndDontSave
            };
            var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)
                for(int x=0;x<w;x++)
                {
                    float u=x/(float)w,v=y/(float)h;
                    // Unity texture samples are bottom-up; corridor horizon
                    // stays at y~.52 when shown on-screen.
                    float perspective=Mathf.Abs(v-.52f);
                    float corridorHalfWidth=.075f+perspective*.88f;
                    float distance=Mathf.Abs(u-.51f);
                    bool center=distance<corridorHalfWidth;
                    Color baseColor;
                    if(!center)baseColor=new Color(.065f,.06f,.066f);
                    else if(v<.52f)baseColor=new Color(.095f,.092f,.095f);
                    else baseColor=new Color(.095f,.085f,.084f);

                    float seam=Mathf.Abs(distance-corridorHalfWidth);
                    if(seam<.006f)baseColor*=1.6f;
                    float depth=1f-Mathf.Clamp01(perspective/.53f);
                    float light=Mathf.Pow(Mathf.Clamp01(1f-distance/.53f),2f);
                    Color red=new Color(.27f,.05f,.074f);
                    baseColor=Color.Lerp(baseColor,red,light*(.17f+depth*.38f));
                    if(center && v>.52f)
                    {
                        float tile=Mathf.Abs(Mathf.Sin((v-.52f)*88f));
                        if(tile<.045f)baseColor*=1.35f;
                    }
                    // Sparse straight walls and shadow rectangles resemble
                    // doors in a dim school without revealing an actual level.
                    if(!center && (x%43<3) && v>.2f && v<.83f)
                        baseColor*=.55f;
                    uint hash=unchecked((uint)(x*73856093)^(uint)(y*19349663)^0x9E3779B9u);
                    float grain=((hash>>7)&255)/255f;
                    float brightness=Mathf.Lerp(.89f,1.14f,grain);
                    baseColor*=brightness;
                    pixels[y*w+x]=baseColor;
                }
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }

        private void OnDestroy()
        {
            if(backdrop!=null)Destroy(backdrop);
            if(japaneseFont!=null)Destroy(japaneseFont);
            // Never leave a frozen editor scene after exiting Play mode.
            Time.timeScale=1f;
            HellGameFlow.Set(HellScreen.Title);
            UnlockCursor();
        }
    }
}
