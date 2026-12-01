using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Opt-in four-room combat sandbox. Uses the PRODUCTION enemy brains,
    /// projectiles, player and NavMesh, never the dummy-target variants.
    /// Number keys 1..5 spawn one real enemy each. No victory quota or timer.
    /// </summary>
    public sealed class HellTrainingArena : MonoBehaviour
    {
        private enum Kind { Rusher, Shooter, Prefect, Warden, Boss }
        private sealed class Actor
        {
            public GameObject Root;
            public HellEnemyHealth Health;
            public Action OnDeath;
        }
        private readonly List<Actor> actors = new List<Actor>();
        private HellMapGenerator map;
        private HellRuntimeNavigation nav;
        private HellPlayerMotor player;
        private HellPlayerHealth playerHealth;
        private HellEnemyProjectileField projectiles;
        private HellRunProfile profile;
        private System.Random random;
        private int kills;
        private int summons;
        private string selectedSkinId = HellStudentSkinCatalog.DefaultSkinId;
        private string notice;
        private float noticeUntil;
        public const int MaxAlive = 24;
        public bool Active { get; private set; }
        public static bool IsActive { get; private set; }
        public HellRunDifficulty Difficulty => profile.Difficulty;
        public int Kills => kills;
        public int Summons => summons;
        public string SelectedSkinId => selectedSkinId;
        public int AliveCount
        {
            get
            {
                int count = 0;
                foreach (Actor a in actors)
                    if (a.Root != null && a.Health != null && a.Health.Alive) count++;
                return count;
            }
        }

        public void StartTraining(HellMapGenerator school,
                                  HellRuntimeNavigation navigation,
                                  HellPlayerMotor motor, HellPlayerHealth health,
                                  HellEnemyProjectileField bullets,
                                  HellRunProfile difficultyProfile)
        {
            Clear();
            map = school;
            nav = navigation;
            player = motor;
            playerHealth = health;
            projectiles = bullets;
            profile = difficultyProfile;
            random = new System.Random(unchecked((int)(map.Seed ^ 0x62EF7A31u)));
            kills = summons = 0;
            List<string> skins = HellStudentSkinCatalog.AvailableSkinIds();
            selectedSkinId = skins.Contains(HellStudentSkinCatalog.DefaultSkinId)
                ? HellStudentSkinCatalog.DefaultSkinId
                : (skins.Count > 0 ? skins[0] : HellStudentSkinCatalog.DefaultSkinId);
            Active = IsActive = true;
            Announce("PRESS 1-5 TO SUMMON ENEMIES");
        }

        private void Update()
        {
            if (!Active || HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen ||
                playerHealth == null || playerHealth.IsDead) return;
            // Destroyed enemies are removed from the bookkeeping list so
            // indefinite training does not retain hundreds of dead wrappers.
            actors.RemoveAll(a => a.Root == null);
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.f6Key.wasPressedThisFrame)
            {
                CycleSkin();
                return;
            }
            if (k.digit1Key.wasPressedThisFrame || k.numpad1Key.wasPressedThisFrame)
                Summon(Kind.Rusher);
            else if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame)
                Summon(Kind.Shooter);
            else if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame)
                Summon(Kind.Prefect);
            else if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame)
                Summon(Kind.Warden);
            else if (k.digit5Key.wasPressedThisFrame || k.numpad5Key.wasPressedThisFrame)
                Summon(Kind.Boss);
        }

        private void CycleSkin()
        {
            List<string> available = HellStudentSkinCatalog.AvailableSkinIds();
            if (available.Count == 0)
            {
                selectedSkinId = HellStudentSkinCatalog.DefaultSkinId;
                Announce("NO PIXELLAB BODY; LEGACY VISUAL ONLY");
                return;
            }
            int next = (available.IndexOf(selectedSkinId) + 1) % available.Count;
            selectedSkinId = available[next];
            Announce("LOOK " + DisplayLook(selectedSkinId) + " (NEXT SUMMON)");
        }

        private void Summon(Kind kind)
        {
            if (AliveCount >= MaxAlive)
            {
                Announce("MAXIMUM 24 LIVING ENEMIES");
                return;
            }
            if (Spawn(kind))
            {
                summons++;
                Announce("SUMMONED: " + DisplayKind(kind) + " / " + DisplayLook(selectedSkinId));
            }
            else Announce("NO SAFE REACHABLE SPAWN POINT");
        }

        private void Announce(string message)
        {
            notice = message;
            noticeUntil = Time.time + 2.3f;
        }

        private bool TryPosition(out Vector3 projected, Vector3? preferred = null)
        {
            projected = Vector3.zero;
            if (map == null || nav == null || !nav.IsReady || player == null)
                return false;
            Vector3 hero = player.transform.position;
            if (preferred.HasValue && IsCandidate(preferred.Value, hero, out projected))
                return true;

            var candidates = new List<Vector3>();
            foreach (Vector2Int c in map.WalkableCells)
            {
                Vector3 pos = HellMapGenerator.CellCenter(c.x, c.y);
                Vector3 delta = pos - hero;
                delta.y = 0f;
                if (delta.sqrMagnitude < 4.5f*4.5f ||
                    delta.sqrMagnitude > 15f*15f) continue;
                bool occupied = false;
                foreach (Actor actor in actors)
                    if (actor.Root != null && actor.Health != null && actor.Health.Alive &&
                        (actor.Root.transform.position-pos).sqrMagnitude < 1.8f*1.8f)
                    { occupied = true; break; }
                if (!occupied) candidates.Add(pos);
            }
            // A visible, frontal enemy is useful for testing, but players
            // can also summon from behind if their chosen room is too narrow.
            Vector3 face = player.transform.forward;
            face.y = 0f;
            face.Normalize();
            candidates.Sort((a,b) => Score(a,hero,face).CompareTo(
                                      Score(b,hero,face)));
            for (int i = 0; i < Mathf.Min(90,candidates.Count); i++)
                if (IsCandidate(candidates[i],hero,out projected)) return true;
            return false;
        }

        private float Score(Vector3 position, Vector3 origin, Vector3 facing)
        {
            Vector3 delta = position-origin;
            delta.y = 0f;
            float distance = delta.magnitude;
            float facingBonus = distance > .01f ?
                Vector3.Dot(delta/distance,facing) : 0f;
            return Mathf.Abs(distance-7f)*1.2f - facingBonus*3f +
                // Vary identical summons' positions without re-seeding map.
                ((position.x*7f+position.z*11f+summons*3f)%7f)*.03f;
        }

        private bool IsCandidate(Vector3 pos, Vector3 hero, out Vector3 projected)
        {
            projected = pos;
            Vector3 delta = pos-hero; delta.y = 0f;
            if(delta.sqrMagnitude<4.5f*4.5f)return false;
            foreach(Actor actor in actors)
                if(actor.Root != null && actor.Health != null && actor.Health.Alive &&
                   (actor.Root.transform.position-pos).sqrMagnitude < 1.8f*1.8f)
                    return false;
            if (!nav.TryProject(pos, out projected))return false;
            return nav.HasCompletePath(hero,projected);
        }

        private bool Spawn(Kind kind, Vector3? preferred = null, bool substitute = false)
        {
            if (!Active || AliveCount >= MaxAlive || random == null) return false;
            Vector3 position;
            if(substitute)
            {
                if(!preferred.HasValue || !nav.TryProject(preferred.Value,out position) ||
                   (position-preferred.Value).sqrMagnitude>.55f*.55f)return false;
            }
            else if (!TryPosition(out position, preferred)) return false;
            var root = new GameObject("TRAINING - " + kind);
            root.transform.position = position;
            // Assign independent art identity BEFORE the enemy brain creates
            // the PixelLab adapter; no effect on combat or navigation.
            root.AddComponent<HellStudentSkinTag>().Assign(selectedSkinId);
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = kind == Kind.Boss ? .207f :
                           kind == Kind.Warden ? .31f : .23f;
            agent.height = .72f;
            if (!agent.isOnNavMesh && !agent.Warp(position))
            {
                root.SetActive(false);
                Destroy(root);
                return false;
            }
            var health = root.AddComponent<HellEnemyHealth>();
            var perception = root.AddComponent<HellEnemyPerception>();
            root.AddComponent<HellEnemyMovement>();
            int seed = random.Next(1,int.MaxValue);
            if (kind == Kind.Boss)
            {
                var boss = root.AddComponent<HellBossBrain>();
                boss.Initialize(map,nav,player,playerHealth,projectiles,
                                SpawnBossDecoy,seed);
                boss.Configure(profile,() => 0f);
                boss.Alert(player.transform.position);
            }
            else if(kind == Kind.Rusher)
            {
                root.AddComponent<HellRusherCombat>();
                var brain = root.AddComponent<HellRusherBrain>();
                brain.Initialize(map,nav,player,playerHealth,seed);
                brain.Configure(profile,() => 0f);
                brain.Alert(player.transform.position);
            }
            else
            {
                var rangedKind = kind == Kind.Shooter ? HellEnemyKind.Shooter :
                                 kind == Kind.Prefect ? HellEnemyKind.Prefect :
                                 HellEnemyKind.Warden;
                root.AddComponent<HellRangedEnemyCombat>();
                var brain = root.AddComponent<HellRangedEnemyBrain>();
                brain.Initialize(rangedKind,map,nav,player,playerHealth,
                                 projectiles,seed);
                brain.Configure(profile,() => 0f);
                brain.Alert(player.transform.position);
            }
            var actor = new Actor { Root = root, Health = health };
            actor.OnDeath = () => OnEnemyDied(actor);
            health.Died += actor.OnDeath;
            actors.Add(actor);
            if(substitute)root.AddComponent<HellBossSubstitute>().Initialize();
            return true;
        }

        private void SpawnBossDecoy(Vector3 origin)
        {
            if(!Active || playerHealth == null || playerHealth.IsDead)return;
            Kind[] pool = {Kind.Rusher,Kind.Shooter,Kind.Prefect,Kind.Warden};
            Spawn(pool[random.Next(pool.Length)],origin,true);
        }

        private void OnEnemyDied(Actor actor)
        {
            if(!Active || actor == null)return;
            kills++;
            // No kill-based healing: TRAINING and formal runs both
            // use HellWeaponController's close-range damage lifesteal.
        }

        // These are player-facing aliases only. Keep internal enum and resource
        // skin IDs unchanged so every existing atlas, animation and prefab works.
        private static string DisplayKind(Kind kind)
        {
            switch (kind)
            {
                case Kind.Prefect: return "SNIPER";
                case Kind.Warden: return "BARRAGE";
                default: return kind.ToString().ToUpperInvariant();
            }
        }

        private static string DisplayLook(string skinId)
        {
            if (!string.IsNullOrEmpty(skinId) &&
                skinId.Length == 8 &&
                skinId.StartsWith("Student", System.StringComparison.Ordinal) &&
                skinId[7] >= 'A' && skinId[7] <= 'Z')
                return "SHADOW " + skinId[7];
            return "SHADOW";
        }

        private void OnGUI()
        {
            if(!Active || !HellGameFlow.IsPlaying || HellTunePanel.IsOpen)return;
            Color old = GUI.color;
            // Keep the practice panel below the upper-left HP HUD.
            // The minimap occupies the upper right and must stay visible.
            float width=330f, x=12f;
            float y=Mathf.Min(Mathf.Max(216f,Screen.height*.24f),
                              Screen.height-146f);
            GUI.color=new Color(.025f,.024f,.036f,.90f);
            GUI.DrawTexture(new Rect(x,y,width,124f),Texture2D.whiteTexture);
            GUI.color=new Color(.69f,.26f,.75f,.95f);
            GUI.DrawTexture(new Rect(x,y,width,3f),Texture2D.whiteTexture);
            GUIStyle head = new GUIStyle(GUI.skin.label)
            {
                fontSize=15,fontStyle=FontStyle.Bold,
                alignment=TextAnchor.MiddleLeft
            };
            head.normal.textColor=new Color32(238,205,249,255);
            GUIStyle small = new GUIStyle(GUI.skin.label) {fontSize=12};
            small.normal.textColor=new Color32(222,215,223,255);
            GUI.color=Color.white;
            GUI.Label(new Rect(x+12f,y+8f,300f,23f),
                      "FOUR-ROOM TRAINING  /  "+profile.Name,head);
            GUI.Label(new Rect(x+12f,y+31f,310f,20f),
                      "1 RUSHER   2 SHOOTER   3 SNIPER",small);
            GUI.Label(new Rect(x+12f,y+51f,310f,20f),
                      "4 BARRAGE   5 BOSS",small);
            GUI.Label(new Rect(x+12f,y+74f,310f,20f),
                      "ALIVE "+AliveCount+"/"+MaxAlive+"    KILLS "+kills+
                      "    SUMMONED "+summons,small);
            GUI.Label(new Rect(x+12f,y+95f,310f,19f),
                      "F6 LOOK: "+DisplayLook(selectedSkinId)+"  R RESET  ESC PAUSE",small);
            if(Time.time<noticeUntil && !string.IsNullOrEmpty(notice))
            {
                // On a 360p prototype window, display spawn notices inside
                // the controls row rather than below the visible game area.
                bool compact = Screen.height < 480f;
                float noticeY = y + (compact ? 94f : 129f);
                GUI.color=new Color(.11f,.035f,.13f,.88f);
                GUI.DrawTexture(new Rect(x,noticeY,width,compact?26f:29f),
                                Texture2D.whiteTexture);
                GUI.color=Color.white;
                GUI.Label(new Rect(x+12f,noticeY+3f,310f,22f),notice,small);
            }
            GUI.color=old;
        }

        public void Clear()
        {
            Active = IsActive = false;
            foreach(Actor actor in actors)
            {
                if(actor.Health != null && actor.OnDeath != null)
                    actor.Health.Died -= actor.OnDeath;
                if(actor.Root == null)continue;
                actor.Root.SetActive(false);
                Destroy(actor.Root);
            }
            actors.Clear();
            kills=summons=0;
            notice=null;
            noticeUntil=0f;
        }
        private void OnDestroy() { Clear(); }
    }
}

