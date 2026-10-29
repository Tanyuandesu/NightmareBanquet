using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Original HTML v7.4 seenMap[], reveal() and miniMap() implementation.
    /// Player coordinates use HTML (x,y) = Unity (x,-z), with one unit per cell.
    /// The generated map stays authoritative; this layer never creates walls.
    /// M toggles display, not exploration. Both R and T clear all fog.
    /// </summary>
    public sealed class HellMiniMap : MonoBehaviour
    {
        private const float VisibleRadius = 3.9f;
        private const float LOSStep = .12f;
        private static readonly Color32 WallTint = new Color32(69, 37, 39, 245);
        private static readonly Color32 FloorTint = new Color32(139, 133, 121, 196);
        private static readonly Color32 UnknownTint = new Color32(0, 0, 0, 0);
        private static readonly Color FrameColor = new Color(126f/255f, 43f/255f, 49f/255f, .82f);
        private static readonly Color PlayerColor = new Color32(240, 230, 214, 255);
        private static readonly Color ThreatColor = new Color(196f/255f, 35f/255f, 44f/255f, .55f);

        private HellMapGenerator map;
        private HellPlayerMotor motor;
        private HellPlayerHealth health;
        private bool[] explored;
        private Color32[] pixels;
        private Texture2D texture;
        private Texture2D threatGlow;
        private HellEnemyHealth[] sampledEnemies = Array.Empty<HellEnemyHealth>();
        private float nextEnemySample;
        private int visitedCount;
        private bool visible;

        public bool IsVisible => visible;
        public int VisitedCount => visitedCount;
        public int MapSize => map != null ? map.Size : 0;

        // Match HTML miniMap() pixel geometry for a 640 x 360 reference view.
        // Use uniform letterbox scaling to avoid clipping small editor windows.
        private float GuiScale => Mathf.Max(.1f,
            Mathf.Min(Screen.width/640f, Screen.height/360f));

        private float CellPixels => map == null ? 0f :
            Mathf.Min(2.05f, Mathf.Max(1.18f, 106f/map.Size));

        public float PanelBottom
        {
            get
            {
                if (map == null) return 0f;
                float s=GuiScale;
                float height = map.Size*CellPixels*s;
                // Same map origin as HTML: y=12, plus its bottom label.
                return 12f*s + height + 21f*s;
            }
        }

        public void Initialize(HellMapGenerator school, HellPlayerMotor playerMotor,
                               HellPlayerHealth playerHp)
        {
            motor = playerMotor;
            health = playerHp;
            ResetForRun(school);
        }

        public void ResetForRun(HellMapGenerator school)
        {
            map = school;
            visible = false; // HTML restart(): showMap=false, even same seed.
            visitedCount = 0;
            sampledEnemies = Array.Empty<HellEnemyHealth>();
            nextEnemySample = 0f;

            if (texture != null)
            {
                Destroy(texture);
                texture = null;
            }
            if (map == null) { pixels = null; explored = null; return; }

            int size = map.Size;
            explored = new bool[size*size];
            pixels = new Color32[size*size];
            // Texture coordinates use bottom-left origin, grid y is downward.
            // The initial pixels are entirely transparent, so no map structure
            // leaks when the whole school is unexplored.
            for (int i = 0; i < pixels.Length; i++) pixels[i] = UnknownTint;
            texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "v7.4 explored-only minimap",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            if (threatGlow == null) threatGlow = BuildThreatGlow();
            Reveal(); // HTML generate() immediately reveals the spawn area.
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen || map == null || motor == null) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame &&
                motor.IsAlive && (health == null || !health.IsDead))
                visible = !visible;

            // HTML always calls reveal() after player movement, even when M
            // is hidden. Never tie exploration to the display toggle.
            if (motor.IsAlive && (health == null || !health.IsDead))
                Reveal();

            if (visible && Time.unscaledTime >= nextEnemySample)
            {
                // At most ~8 scans/sec, and only while M is visible. In the
                // formal run, disabled dead enemy roots are not returned.
                sampledEnemies = FindObjectsByType<HellEnemyHealth>(
                    FindObjectsSortMode.None);
                nextEnemySample = Time.unscaledTime + .125f;
            }
        }

        private void Reveal()
        {
            if (map == null || motor == null || explored == null) return;
            float px = motor.transform.position.x / HellWorldScale.Cell;
            float py = -motor.transform.position.z / HellWorldScale.Cell;
            int sx = Mathf.FloorToInt(px), sy = Mathf.FloorToInt(py);
            int size = map.Size;
            bool changed = false;

            // Pass 1: HTML radius 3.9, with wall LOS sampled every .12 cell.
            for (int y = Mathf.Max(0, sy-4); y <= Mathf.Min(size-1, sy+4); y++)
                for (int x = Mathf.Max(0, sx-4); x <= Mathf.Min(size-1, sx+4); x++)
                {
                    if (explored[y*size+x]) continue;
                    float dx = x + .5f - px;
                    float dy = y + .5f - py;
                    if (dx*dx+dy*dy >= VisibleRadius*VisibleRadius) continue;
                    if (HasLineOfSight(px,py,x+.5f,y+.5f))
                        changed |= Mark(x,y);
                }

            // Pass 2: reveal the four immediate neighbors of explored floors,
            // including the bounding wall. In-place scan order intentionally
            // matches the JS loops (seenMap[] changes within this scan).
            for (int y = Mathf.Max(1,sy-5); y <= Mathf.Min(size-2,sy+5); y++)
                for (int x = Mathf.Max(1,sx-5); x <= Mathf.Min(size-2,sx+5); x++)
                {
                    if (!explored[y*size+x] || map.IsWall(x,y)) continue;
                    changed |= Mark(x+1,y);
                    changed |= Mark(x-1,y);
                    changed |= Mark(x,y+1);
                    changed |= Mark(x,y-1);
                }

            if (changed && texture != null)
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, false);
            }
        }

        private bool HasLineOfSight(float px, float py, float tx, float ty)
        {
            float dx = tx-px, dy = ty-py;
            float distance = Mathf.Sqrt(dx*dx+dy*dy);
            int steps = Mathf.CeilToInt(distance / LOSStep);
            for (int i=1; i<steps; i++)
            {
                float fraction = (float)i/steps;
                if (map.IsWall(Mathf.FloorToInt(px+dx*fraction),
                               Mathf.FloorToInt(py+dy*fraction)))
                    return false;
            }
            return true;
        }

        private bool Mark(int x, int y)
        {
            int size = map.Size;
            if (x<0 || y<0 || x>=size || y>=size) return false;
            int index=y*size+x;
            if (explored[index]) return false;
            explored[index]=true;
            pixels[(size-1-y)*size+x] = map.IsWall(x,y) ? WallTint : FloorTint;
            visitedCount++;
            return true;
        }

        private static uint Hash(int x,int y,uint seed)
        {
            unchecked
            {
                uint h=((uint)x*73856093u)^((uint)y*19349663u)^seed;
                h ^= h>>13;
                return h;
            }
        }

        private static Texture2D BuildThreatGlow()
        {
            const int n=40;
            var result=new Texture2D(n,n,TextureFormat.RGBA32,false)
            {
                name="v7.4 threat-signals blur",
                filterMode=FilterMode.Bilinear,
                wrapMode=TextureWrapMode.Clamp
            };
            var data=new Color32[n*n];
            for(int y=0;y<n;y++)
                for(int x=0;x<n;x++)
                {
                    float dx=(x+.5f-n*.5f)/(n*.5f);
                    float dy=(y+.5f-n*.5f)/(n*.5f);
                    float d=Mathf.Sqrt(dx*dx+dy*dy);
                    float alpha=Mathf.Pow(Mathf.Clamp01(1f-d),1.6f);
                    data[y*n+x]=new Color(196f/255f,35f/255f,44f/255f,alpha*.55f);
                }
            result.SetPixels32(data);result.Apply(false,true);
            return result;
        }

        private void OnGUI()
        {
            if (!HellGameFlow.IsPlaying || !visible || map == null || texture == null ||
                motor == null || Event.current.type != EventType.Repaint) return;
            float s=GuiScale;
            float cell=CellPixels*s;
            float mapSize=map.Size*cell;
            float ox=Screen.width-mapSize-13f*s;
            float oy=12f*s;
            int previousDepth=GUI.depth;
            Color previousColor=GUI.color;
            GUI.depth=-15; // Foreground relative to temporary combat HUD.

            DrawSolid(new Rect(ox-6*s,oy-6*s,mapSize+12*s,mapSize+12*s),
                      new Color(2f/255f,3f/255f,4f/255f,.9f));

            // Thin red frame, matching HTML strokeRect with 1px width.
            float bx=ox-5.5f*s, by=oy-5.5f*s;
            float fw=mapSize+11f*s, fh=mapSize+11f*s;
            DrawSolid(new Rect(bx,by,fw,s),FrameColor);
            DrawSolid(new Rect(bx,by+fh-s,fw,s),FrameColor);
            DrawSolid(new Rect(bx,by,s,fh),FrameColor);
            DrawSolid(new Rect(bx+fw-s,by,s,fh),FrameColor);

            GUI.color=Color.white;
            GUI.DrawTexture(new Rect(ox,oy,mapSize,mapSize),texture,ScaleMode.StretchToFill);

            DrawThreatSignals(ox,oy,cell,mapSize,s);

            // HTML player coords are continuous, not floored to a cell.
            float px=motor.transform.position.x/HellWorldScale.Cell;
            float py=-motor.transform.position.z/HellWorldScale.Cell;
            float x=ox+px*cell, y=oy+py*cell;
            DrawSolid(new Rect(x-2f*s,y-2f*s,4f*s,4f*s),PlayerColor);

            // Unity yaw is converted to HTML (cos(a),sin(a)) by forward.x,
            // -forward.z. This must turn with the mouse, not with camera pitch.
            Vector3 forward=motor.transform.forward;
            Vector2 tip=new Vector2(x+forward.x*7f*s,y-forward.z*7f*s);
            DrawLine(new Vector2(x,y),tip,Mathf.Max(1f,s),PlayerColor);
            GUI.color=previousColor;
            GUI.depth=previousDepth;
        }

        private void DrawThreatSignals(float ox,float oy,float cell,
                                       float mapSize,float s)
        {
            if (sampledEnemies == null) return;
            int alive=0;
            for(int i=0;i<sampledEnemies.Length;i++)
                if(sampledEnemies[i] != null && sampledEnemies[i].Alive &&
                   sampledEnemies[i].gameObject.activeInHierarchy) alive++;
            if (alive==0 || alive>3) return;

            int ordinal=0;
            for(int i=0;i<sampledEnemies.Length;i++)
            {
                HellEnemyHealth enemy=sampledEnemies[i];
                if(enemy == null || !enemy.Alive || !enemy.gameObject.activeInHierarchy)
                    continue;
                uint a=Hash(ordinal+17,31,map.Seed);
                uint b=Hash(ordinal+9,19,map.Seed);
                float angle=(a%628u)/100f;
                float jitter=.7f+(b%130u)/100f;
                float x=enemy.transform.position.x/HellWorldScale.Cell+
                        Mathf.Cos(angle)*jitter;
                float y=-enemy.transform.position.z/HellWorldScale.Cell+
                        Mathf.Sin(angle)*jitter;
                float radius=(7f+Mathf.Sin(Time.unscaledTime*4f+ordinal)*2f)*s;
                GUI.color=Color.white; // tint already encoded in radial texture.
                GUI.DrawTexture(new Rect(ox+x*cell-radius,oy+y*cell-radius,
                                         radius*2f,radius*2f),threatGlow);
                ordinal++;
            }

            GUIStyle style=new GUIStyle(GUI.skin.label)
            {
                fontSize=Mathf.Max(7,Mathf.RoundToInt(8f*s)),
                fontStyle=FontStyle.Normal,
                alignment=TextAnchor.UpperLeft,
                padding=new RectOffset(0,0,0,0)
            };
            style.normal.textColor=new Color32(185,64,71,255);
            GUI.color=Color.white;
            GUI.Label(new Rect(ox,oy+mapSize+3f*s,mapSize+22f*s,12f*s),
                      "THREAT SIGNALS ×"+alive,style);
        }

        private static void DrawSolid(Rect rect, Color color)
        {
            GUI.color=color;
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
        }

        private static void DrawLine(Vector2 a,Vector2 b,float thickness,Color color)
        {
            Vector2 delta=b-a;
            if(delta.sqrMagnitude<.0001f)return;
            Matrix4x4 oldMatrix=GUI.matrix;
            Color oldColor=GUI.color;
            GUI.color=color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*
                                         Mathf.Rad2Deg,a);
            GUI.DrawTexture(new Rect(a.x,a.y,delta.magnitude,thickness),
                            Texture2D.whiteTexture);
            GUI.matrix=oldMatrix;
            GUI.color=oldColor;
        }

        private void OnDestroy()
        {
            if(texture!=null)Destroy(texture);
            if(threatGlow!=null)Destroy(threatGlow);
        }
    }
}
