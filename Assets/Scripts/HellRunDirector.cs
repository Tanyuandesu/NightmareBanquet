using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 8 production run director. The 30/36-enemy deck, deferred spawn,
    /// wake soft cap, Normal Pressure and win condition come from v7.4 HTML.
    /// F5/F6 debug trial waves remain separate. Does not own attack mechanics,
    /// visual meshes, player movement, or individual projectile lifetimes.
    ///
    /// Hard now includes two Bosses and live blink decoys.
    /// </summary>
    public sealed class HellRunDirector : MonoBehaviour
    {
        private enum EnemyType { Rusher, Shooter, Prefect, Warden, Boss }

        // World-space units correspond to the HTML grid's one-cell scale.
        // Recheck the player's CURRENT position each time a queued enemy
        // actually spawns; a preselected cell can become unsafe during play.
        public const float SafeSpawnDistance = 9f;
        private const float SpawnSpacing = 1.6f;
        private const int RandomSpawnAttempts = 48;

        private struct SpawnRequest
        {
            public Vector3 Position;
            public EnemyType Kind;
        }

        private sealed class Combatant
        {
            public GameObject Root;
            public HellEnemyHealth Health;
            public HellEnemyPerception Perception;
            public HellRusherBrain Rusher;
            public HellRangedEnemyBrain Ranged;
            public HellBossBrain Boss;
            public EnemyType Kind;
            public bool FirstHit;
            public bool LastHeadshot;
            public Action<float, bool> OnDamage;
            public Action OnDeath;
            public bool Alive => Root != null && Health != null && Health.Alive;
        }

        private readonly List<Combatant> enemies = new List<Combatant>();
        private readonly Queue<SpawnRequest> pending = new Queue<SpawnRequest>();
        // Only floors reachable from the player's spawn can hold formal
        // enemies. This guards against rare disconnected generated rooms.
        private readonly List<Vector3> reachableSpawnFloors = new List<Vector3>();
        private HellMapGenerator school;
        private HellRuntimeNavigation navigation;
        private HellPlayerMotor player;
        private HellPlayerHealth health;
        private HellWeaponController weapon;
        private HellPlayerDash dash;
        private HellEnemyProjectileField projectileField;
        private HellRusherTrial rusherTrial;
        private HellRangedEnemyTrial rangedTrial;
        private HellPracticeRange practice;
        private System.Random random;
        // Completely separate random stream: cosmetic draws must NEVER
        // consume combat/spawn RNG or change enemy class probabilities.
        private System.Random visualRandom;
        private string[] formalSkinIds = new string[0];
        [SerializeField] private bool enableFormalStudentArt = true;
        [SerializeField] private bool logFormalSkinAssignments = false;
        private bool active;
        private bool clear;
        private float elapsed;
        private float spawnTimer;
        private float pressure;
        private int pressureTier;
        private Vector3 campPoint;
        private float campSeconds;
        private bool spawnStarted;
        private int spawned;
        private int total;
        private int kills;
        private int headshots;
        private int closeKills;
        private int score;
        private int combo;
        private int maxCombo;
        private float comboEnds;
        private float lastKill;
        private float damageTaken;
        private int spawnRetries;
        private float normalBossArrivalUntil;
        public float NormalBossArrivalRemaining => Profile.Difficulty ==
            HellRunDifficulty.Normal && BossesAlive>0 ?
            Mathf.Max(0f,normalBossArrivalUntil-Time.time) : 0f;
        public int SpawnRetries => spawnRetries;
        public float LastSpawnDistance { get; private set; }
        public int SpawnRelocations { get; private set; }

        public event Action<bool> Finished;
        public bool HasStarted { get; private set; }
        public bool IsRunning => active;
        public bool IsFinished => HasStarted && !active;
        public bool Won => IsFinished && clear;
        public HellRunProfile Profile { get; private set; } = HellRunProfile.Easy;
        public int Spawned => spawned;
        public int Pending => pending.Count;
        public int Total => total;
        public int Kills => kills;
        public int Headshots => headshots;
        public int CloseKills => closeKills;
        public int Score => score;
        public int Combo => combo;
        public int MaxCombo => maxCombo;
        public float ComboRemaining => Mathf.Max(0f, comboEnds - elapsed);
        public float TimeElapsed => elapsed;
        public float Pressure => pressure;
        public float DamageTaken => damageTaken;
        public int AliveCount
        {
            get
            {
                int count = 0;
                foreach (Combatant combatant in enemies)
                    if (combatant.Alive) count++;
                return count;
            }
        }
        public int Remaining => AliveCount + pending.Count;
        // Read-only counter for testing the opt-in cowardice experiment.
        public int FleeingCount
        {
            get
            {
                int count = 0;
                foreach (Combatant actor in enemies)
                    if (actor.Alive &&
                        ((actor.Rusher != null && actor.Rusher.Fleeing) ||
                         (actor.Ranged != null && actor.Ranged.Fleeing)))
                        count++;
                return count;
            }
        }
        public int DecoysCreated { get; private set; }
        public int BossesRemaining
        {
            get
            {
                int count=BossesAlive;
                foreach(SpawnRequest request in pending)
                    if(request.Kind==EnemyType.Boss)count++;
                return count;
            }
        }
        public int BossesAlive
        {
            get
            {
                int n=0;
                foreach(Combatant e in enemies)
                    if(e.Kind==EnemyType.Boss&&e.Alive)n++;
                return n;
            }
        }
        public int ActiveHunters
        {
            get
            {
                int count = 0;
                foreach (Combatant combatant in enemies)
                    if (combatant.Alive &&
                        combatant.Perception != null &&
                        combatant.Perception.Pursuing) count++;
                return count;
            }
        }
        public string PressureState =>
            pressure >= 85f ? "REDLINE" :
            pressure >= 65f ? "LOCKDOWN" :
            pressure >= 35f ? "HUNT" : "STALK";
        public string Grade
        {
            get
            {
                if (!Won) return "D";
                float value = score + headshots * 80f + closeKills * 100f -
                              damageTaken * 4f - Mathf.Max(1f, elapsed) * 2f;
                if (Profile.Difficulty == HellRunDifficulty.Normal) value *= 1.35f;
                if (Profile.Difficulty == HellRunDifficulty.Hard) value *= 1.55f;
                if (value >= 5200f && maxCombo >= 6) return "S";
                if (value >= 3600f) return "A";
                if (value >= 2200f) return "B";
                return "C";
            }
        }

        public void Initialize(HellMapGenerator map, HellRuntimeNavigation nav,
                               HellPlayerMotor motor, HellPlayerHealth playerHealth,
                               HellWeaponController firearm, HellPlayerDash playerDash,
                               HellEnemyProjectileField projectiles,
                               HellPracticeRange range, HellRusherTrial rusherDebug,
                               HellRangedEnemyTrial rangedDebug)
        {
            school = map;
            navigation = nav;
            player = motor;
            health = playerHealth;
            weapon = firearm;
            dash = playerDash;
            projectileField = projectiles;
            practice = range;
            rusherTrial = rusherDebug;
            rangedTrial = rangedDebug;
            weapon.ShotFired += OnPlayerShot;
            health.Damaged += OnPlayerDamaged;
        }

        public void StartRun(HellRunDifficulty difficulty)
        {
            // Starting a formal run discards all opt-in test objects, but keeps
            // the current layout/seed. The map has already been created.
            Clear();
            if (school == null || navigation == null || !navigation.IsReady)
            {
                Debug.LogError("HELL Run: navigation unavailable. Cannot start production wave.");
                return;
            }
            if (practice != null) practice.Clear();
            if (rusherTrial != null) rusherTrial.Clear();
            if (rangedTrial != null) rangedTrial.Clear();
            if (projectileField != null) projectileField.Clear();

            Profile = HellTuning.TuneProfile(difficulty == HellRunDifficulty.Hard
                ? HellRunProfile.Hard : difficulty == HellRunDifficulty.Normal
                    ? HellRunProfile.Normal : HellRunProfile.Easy);
            if (player != null)
                player.ResetAt(school.PlayerSpawn, school.PlayerYaw);
            if (health != null) health.ResetHealth(Profile.PlayerHp);
            if (dash != null)
            {
                dash.Configure(Profile);
                dash.ResetForRun();
            }
            if (weapon != null)
            {
                weapon.ResetForRun(school);
                weapon.Configure(Profile);
            }

            elapsed = 0f;
            pressure = 0f;
            pressureTier = 0;
            campPoint = player.transform.position;
            campSeconds = 0f;
            score = combo = maxCombo = kills = headshots = closeKills = 0;
            lastKill = -99f;
            comboEnds = 0f;
            damageTaken = 0f;
            DecoysCreated = 0;
            spawnTimer = 1.5f;
            spawnStarted = false;
            spawned = 0;
            spawnRetries = 0;
            LastSpawnDistance = 0f;
            SpawnRelocations = 0;
            normalBossArrivalUntil=0f;
            clear = false;

            random = new System.Random(unchecked((int)(school.Seed ^ 0x749C13B1u)));
            // Independent of the production deck RNG above. Gameplay
            // outcomes/seed stream are unchanged by skin selection.
            var availableArt = enableFormalStudentArt
                ? HellStudentSkinCatalog.AvailableFormalSkinIds()
                : new List<string>();
            formalSkinIds = availableArt.ToArray();
            visualRandom = formalSkinIds.Length > 0
                ? new System.Random(unchecked((int)(school.Seed ^ 0x5B17A4C3u)))
                : null;
            if (enableFormalStudentArt)
                Debug.Log("HELL FORMAL ART: " +
                    (formalSkinIds.Length > 0
                        ? "random visual pool [" + string.Join(", ", formalSkinIds) +
                          "] (all combat classes independent)"
                        : "no complete A/B/C skins; using legacy character art"));
            PopulateQueue();
            total = pending.Count;
            HasStarted = true;
            active = total > 0;
            if (!active) Debug.LogError("HELL Run: spawn queue is empty.");
            Debug.Log("HELL Phase7 " + Profile.Name + ": queued " + total +
                      " enemies, 1.5s initial and early cadence, 0.75s after enemy 10");
        }

        /// <summary>
        /// Called AFTER HellGameBootstrap has rebuilt the layout/navigation
        /// and reset player/weapon. Preserves selected mode on R/T.
        /// </summary>
        public void ResetForMap(HellMapGenerator map, HellRuntimeNavigation nav)
        {
            bool resume = HasStarted;
            HellRunDifficulty mode = Profile.Difficulty;
            Clear();
            school = map;
            navigation = nav;
            if (resume) StartRun(mode);
        }

        private void PopulateQueue()
        {
            pending.Clear();
            int count = Profile.Count;
            int normalFinalBoss = Profile.Difficulty == HellRunDifficulty.Normal ? 1 : 0;
            int bosses = Profile.BossQuota;
            int regular = count - bosses;
            int regularDeckCount = count - normalFinalBoss;
            int wardens = Profile.HasBosses ? 4 :
                Profile.Difficulty == HellRunDifficulty.Normal
                ? Mathf.Max(3, Mathf.RoundToInt(count * .0833f))
                : Mathf.Max(2, Mathf.RoundToInt(count * .075f));
            int prefects = Profile.HasBosses ? 7 :
                Profile.Difficulty == HellRunDifficulty.Normal
                ? Mathf.Max(4, Mathf.RoundToInt(count * .1944f))
                : Mathf.Max(3, Mathf.RoundToInt(count * .20f));
            int shooters = Profile.HasBosses ? 10 :
                Profile.Difficulty == HellRunDifficulty.Normal
                ? Mathf.Max(5, Mathf.RoundToInt(count * .2778f))
                : Mathf.Max(4, Mathf.RoundToInt(count * .27f));
            int rushers = Mathf.Max(1, regular - wardens - prefects - shooters);
            var deck = new List<EnemyType>(count);
            for (int i = 0; i < rushers; i++) deck.Add(EnemyType.Rusher);
            for (int i = 0; i < shooters; i++) deck.Add(EnemyType.Shooter);
            for (int i = 0; i < prefects; i++) deck.Add(EnemyType.Prefect);
            for (int i = 0; i < wardens; i++) deck.Add(EnemyType.Warden);
            // Hard's two Bosses retain their original mixed-in spawn policy.
            // Normal's one Boss is deliberately reserved for the FINAL queue
            // slot, after the 35 regular enemies (for default Count=36).
            if (Profile.HasBosses)
                for (int i = 0; i < bosses; i++) deck.Add(EnemyType.Boss);
            // Small F3 counts can make fixed minimum type quotas overflow.
            while (deck.Count > regularDeckCount)
                deck.RemoveAt(random.Next(deck.Count));
            while (deck.Count < regularDeckCount) deck.Add(EnemyType.Rusher);
            Shuffle(deck);

            BuildReachableSpawnFloors();
            var floor = new List<Vector3>(reachableSpawnFloors);
            Shuffle(floor);
            var used = new List<Vector3>();
            int index = 0;
            foreach (Vector3 pos in floor)
            {
                if (pending.Count >= regularDeckCount) break;
                bool close = false;
                foreach (Vector3 other in used)
                    if (Vector3.Distance(pos, other) < 1.6f)
                    { close = true; break; }
                if (close) continue;
                pending.Enqueue(new SpawnRequest { Position = pos, Kind = deck[index++] });
                used.Add(pos);
            }
            // Exact HTML fallback for highly cramped layouts: permit overlap
            // rather than silently reducing the requested enemy total.
            while (pending.Count < regularDeckCount && floor.Count > 0)
                pending.Enqueue(new SpawnRequest
                {
                    Position = floor[random.Next(floor.Count)],
                    Kind = deck[index++]
                });
            if (normalFinalBoss > 0 && floor.Count > 0)
            {
                // Last in queue AND deferred until all regulars are dead;
                // position is still revalidated by TrySafeSpawn at runtime.
                pending.Enqueue(new SpawnRequest
                {
                    Position = floor[random.Next(floor.Count)],
                    Kind = EnemyType.Boss
                });
            }
        }

        /// <summary>
        /// Select only cells connected to player spawn in the authoritative
        /// grid. Isolated floor cells would otherwise receive enemies that a
        /// player can never reach, preventing ALL QUIET indefinitely.
        /// This does not modify the generated map or its Seed.
        /// </summary>
        private void BuildReachableSpawnFloors()
        {
            reachableSpawnFloors.Clear();
            int size=school.Size;
            int x=Mathf.FloorToInt(school.PlayerSpawn.x/HellWorldScale.Cell);
            int y=Mathf.FloorToInt(-school.PlayerSpawn.z/HellWorldScale.Cell);
            if(school.IsWall(x,y))
            {
                Debug.LogError("HELL Run: spawn cell is not walkable.");
                return;
            }
            var visited=new bool[size*size];
            var queue=new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(x,y));
            visited[y*size+x]=true;
            int[] dx={1,-1,0,0},dy={0,0,1,-1};
            while(queue.Count>0)
            {
                Vector2Int cell=queue.Dequeue();
                reachableSpawnFloors.Add(
                    HellMapGenerator.CellCenter(cell.x,cell.y));
                for(int k=0;k<4;k++)
                {
                    int nx=cell.x+dx[k],ny=cell.y+dy[k];
                    if(nx<0||ny<0||nx>=size||ny>=size||
                       school.IsWall(nx,ny)||visited[ny*size+nx])continue;
                    visited[ny*size+nx]=true;
                    queue.Enqueue(new Vector2Int(nx,ny));
                }
            }
        }

        private void Shuffle<T>(List<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                T temp = items[i]; items[i] = items[j]; items[j] = temp;
            }
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if (!HasStarted || !active) return;
            if (health == null || health.IsDead)
            {
                Finish(false);
                return;
            }
            elapsed += Time.deltaTime;
            SpawnDue(Time.deltaTime);
            UpdatePressure(Time.deltaTime);
            if (pending.Count == 0 && AliveCount == 0)
                Finish(true);
        }

        private void SpawnDue(float dt)
        {
            if (pending.Count == 0) return;
            spawnTimer -= dt;
            while (spawnTimer <= 0f && pending.Count > 0)
            {
                // A failed NavMesh placement must NOT consume the request:
                // otherwise Remaining could reach zero and falsely win.
                SpawnRequest request = pending.Peek();
                // Normal's Boss is the LAST SPAWN (36/36 by default), not
                // postponed until all 35 earlier enemies are dead.
                // That latter rule left him permanently hidden in games
                // where even one dormant regular enemy was overlooked.
                if (!Spawn(request))
                {
                    spawnRetries++;
                    spawnTimer = .5f; // Try again next frame(s), never spin.
                    if (spawnRetries == 1 || spawnRetries % 5 == 0)
                        Debug.LogWarning("HELL Run: spawn retry " + spawnRetries +
                            " (" + request.Kind + "), queue preserved. " +
                            "R or T rebuilds the map if navigation remains blocked.");
                    break;
                }
                pending.Dequeue();
                spawned++;
                // HTML first 10 spawns are spaced 1.5 sec, then .75 sec.
                spawnTimer += spawned < 10 ? 1.5f : .75f;
            }
        }

        // For Normal's final-slot Boss, prefer an accessible spawn between
        // 9 and 17 cells away. Respect the existing wall/FOV policies and
        // NEVER relax the nine-cell safety radius. If no suitable location
        // exists on a seeded procedural map, fall back to ordinary spawning.
        private bool TryNormalBossSpawn(Vector3 requested, out Vector3 projected)
        {
            projected=requested;
            if (player!=null && reachableSpawnFloors.Count>0)
            {
                Vector3 hero=player.transform.position;
                int count=reachableSpawnFloors.Count;
                int first=random.Next(count);
                for(int pass=0;pass<3;pass++)
                    for(int i=0;i<count;i++)
                    {
                        Vector3 cell=reachableSpawnFloors[(first+i)%count];
                        Vector3 distance=cell-hero;
                        distance.y=0f;
                        if(distance.sqrMagnitude>17f*17f)continue;
                        if(TrySpawnCell(cell,pass,out projected))return true;
                    }
            }
            return TrySafeSpawn(requested,out projected);
        }

        private bool TrySafeSpawn(Vector3 requested, out Vector3 projected)
        {
            projected = requested;
            if (player == null || navigation == null || !navigation.IsReady ||
                school == null || reachableSpawnFloors.Count == 0)
                return false;

            // Three-pass selection: behind walls first, then outside the
            // camera's frontal view, and only as a LAST RESORT a location
            // visible from at least nine cells away. Never break the radius.
            for (int pass = 0; pass < 3; pass++)
            {
                if (TrySpawnCell(requested, pass, out projected)) return true;

                int count = reachableSpawnFloors.Count;
                for (int i = 0; i < Mathf.Min(RandomSpawnAttempts, count); i++)
                {
                    Vector3 trial = reachableSpawnFloors[random.Next(count)];
                    if (TrySpawnCell(trial, pass, out projected)) return true;
                }

                // Exhaustive search prevents unlucky random sampling from
                // stalling the last spawn on cramped or narrow layouts.
                int offset = random.Next(count);
                for (int i = 0; i < count; i++)
                {
                    Vector3 trial = reachableSpawnFloors[(offset + i) % count];
                    if (TrySpawnCell(trial, pass, out projected)) return true;
                }
            }
            // No spawn inside the safe radius, even in the fallback. The
            // pending enemy remains queued and retries, never falsely dies.
            return false;
        }

        private bool TrySpawnCell(Vector3 cell, int visibilityPolicy,
                                  out Vector3 projected)
        {
            projected = cell;
            Vector3 hero = player.transform.position;
            Vector3 flat = cell - hero;
            flat.y = 0f;
            if (flat.sqrMagnitude < SafeSpawnDistance * SafeSpawnDistance)
                return false;

            foreach (Combatant other in enemies)
            {
                if (!other.Alive) continue;
                Vector3 delta = other.Root.transform.position - cell;
                delta.y = 0f;
                if (delta.sqrMagnitude < SpawnSpacing * SpawnSpacing)
                    return false;
            }

            if (!navigation.TryProject(cell, out projected)) return false;
            Vector3 toPlayer = projected - hero;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance < SafeSpawnDistance) return false;

            if (visibilityPolicy < 2)
            {
                float wall = school.WallRayDistance(hero,
                                    toPlayer / distance, distance);
                if (wall >= distance - .15f)
                {
                    if (visibilityPolicy == 0) return false;
                    // No wall: still avoid creating a figure directly in
                    // the player's horizontal camera FOV (~72 degrees).
                    Vector3 forward = player.transform.forward;
                    forward.y = 0f;
                    if (forward.sqrMagnitude > .001f &&
                        Vector3.Dot(forward.normalized, toPlayer / distance) > .82f)
                        return false;
                }
            }

            foreach (Combatant other in enemies)
            {
                if (!other.Alive) continue;
                Vector3 delta = other.Root.transform.position - projected;
                delta.y = 0f;
                if (delta.sqrMagnitude < SpawnSpacing * SpawnSpacing)
                    return false;
            }
            return true;
        }

        private bool Spawn(SpawnRequest q, bool substitute = false)
        {
            // Do not spawn at a queued location if the player has since moved
            // near it. Prefer a distant cell BEHIND a wall, then fall back
            // to a distant but visible cell only if no hidden cell exists.
            // Boss blink decoys use this guard too, preventing materialization
            // next to the player without changing their combat abilities.
            bool normalBoss=Profile.Difficulty==HellRunDifficulty.Normal &&
                            q.Kind==EnemyType.Boss;
            Vector3 projected;
            if(substitute)
            {
                if(navigation==null || !navigation.TryProject(q.Position,out projected) ||
                   (projected-q.Position).sqrMagnitude>.55f*.55f)return false;
            }
            else if (!(normalBoss ?
                  TryNormalBossSpawn(q.Position,out projected) :
                  TrySafeSpawn(q.Position,out projected))) return false;

            var root = new GameObject("RUN " + q.Kind);
            root.transform.position = projected;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = q.Kind == EnemyType.Boss ? .207f :
                           q.Kind == EnemyType.Warden ? .31f : .23f;
            agent.height = .72f;
            if (!agent.isOnNavMesh && !agent.Warp(projected))
            {
                root.SetActive(false);
                Destroy(root);
                return false;
            }

            // Assign the purely visual identity BEFORE enemy brain Initialize.
            // No role-specific draws, no changes to NavMesh or attack tuning.
            // Includes Boss decoys; their enemy kind is still selected by
            // the original combat RNG, not this separate cosmetic RNG.
            if (visualRandom != null && formalSkinIds.Length > 0)
            {
                string selectedArtSkinId =
                    formalSkinIds[visualRandom.Next(formalSkinIds.Length)];
                root.AddComponent<HellStudentSkinTag>().Assign(selectedArtSkinId);
                if (logFormalSkinAssignments)
                    Debug.Log("HELL FORMAL ART: " + selectedArtSkinId +
                              " + " + q.Kind +
                              (substitute ? " (Boss substitute)" : ""));
            }

            root.AddComponent<HellEnemyHealth>();
            root.AddComponent<HellEnemyPerception>();
            root.AddComponent<HellEnemyMovement>();
            var actor = new Combatant
            {
                Root = root, Kind = q.Kind,
                Health = root.GetComponent<HellEnemyHealth>(),
                Perception = root.GetComponent<HellEnemyPerception>()
            };
            if (q.Kind == EnemyType.Boss)
            {
                actor.Boss = root.AddComponent<HellBossBrain>();
                actor.Boss.Initialize(school, navigation, player, health,
                                      projectileField, SpawnDecoy,
                                      random.Next(1, int.MaxValue));
                actor.Boss.Configure(Profile, () => pressure);
                if(normalBoss)
                {
                    actor.Boss.PursueUntilFirstSight();
                    normalBossArrivalUntil=Time.time+5f;
                    Debug.Log("HELL NORMAL: FINAL BOSS has entered (last of "+
                              Profile.Count+" planned spawns), seeking player.");
                }
            }
            else if (q.Kind == EnemyType.Rusher)
            {
                root.AddComponent<HellRusherCombat>();
                actor.Rusher = root.AddComponent<HellRusherBrain>();
                actor.Rusher.Initialize(school, navigation, player, health,
                                        random.Next(1, int.MaxValue));
                actor.Rusher.Configure(Profile, () => pressure);
            }
            else
            {
                root.AddComponent<HellRangedEnemyCombat>();
                actor.Ranged = root.AddComponent<HellRangedEnemyBrain>();
                HellEnemyKind kind = q.Kind == EnemyType.Shooter ? HellEnemyKind.Shooter :
                                     q.Kind == EnemyType.Prefect ? HellEnemyKind.Prefect :
                                     HellEnemyKind.Warden;
                actor.Ranged.Initialize(kind, school, navigation, player, health,
                                         projectileField, random.Next(1, int.MaxValue));
                actor.Ranged.Configure(Profile, () => pressure);
            }

            actor.OnDamage = (amount, head) => OnEnemyDamaged(actor, amount, head);
            actor.OnDeath = () => OnEnemyKilled(actor);
            actor.Health.Damaged += actor.OnDamage;
            actor.Health.Died += actor.OnDeath;
            enemies.Add(actor);
            // Statistics must update only after NavMesh placement and enemy
            // initialization BOTH succeed; failed attempts are not spawns.
            LastSpawnDistance = Vector3.Distance(
                new Vector3(projected.x, 0f, projected.z),
                new Vector3(player.transform.position.x, 0f, player.transform.position.z));
            if ((projected - q.Position).sqrMagnitude > .25f)
                SpawnRelocations++;
            return true;
        }


        /// <summary>
        /// HTML spawnBossDecoy(): Blink adds a REAL enemy to the alive list.
        /// The replacement is not part of the original 36-person spawn queue,
        /// but must be killed before ALL QUIET. Do not alter Spawned/Total.
        /// </summary>
        private void SpawnDecoy(Vector3 origin)
        {
            if(!active||Profile.BossQuota==0)return;
            EnemyType[] pool={EnemyType.Rusher,EnemyType.Shooter,
                              EnemyType.Prefect,EnemyType.Warden};
            EnemyType kind=pool[random.Next(pool.Length)];
            if(Spawn(new SpawnRequest {Position=origin,Kind=kind},true))
            {
                Combatant decoy=enemies[enemies.Count-1];
                decoy.Root.AddComponent<HellBossSubstitute>().Initialize();
                decoy.FirstHit=true;
                DecoysCreated++;
                float decoyDelay=.25f+(float)random.NextDouble()*.35f;
                HellRusherCombat melee=decoy.Root.GetComponent<HellRusherCombat>();
                HellRangedEnemyCombat ranged=decoy.Root.GetComponent<HellRangedEnemyCombat>();
                if(melee!=null)melee.SetDecoyCooldown(decoyDelay);
                if(ranged!=null)ranged.SetDecoyCooldown(decoyDelay);
                Vector3 lastKnown=player.transform.position+
                    new Vector3(((float)random.NextDouble()-.5f)*1.2f,0,
                                ((float)random.NextDouble()-.5f)*1.2f);
                if(decoy.Rusher!=null)decoy.Rusher.Alert(lastKnown);
                else if(decoy.Ranged!=null)decoy.Ranged.Alert(lastKnown);
                Debug.Log("HELL Boss: live "+kind+" decoy spawned at blink origin.");
            }
        }

        private void OnEnemyDamaged(Combatant actor, float amount, bool headshot)
        {
            if (!active || actor == null) return;
            actor.LastHeadshot = headshot;
            if (!actor.FirstHit)
            {
                actor.FirstHit = true;
                WakeNear(actor);
            }
        }

        private void OnEnemyKilled(Combatant actor)
        {
            if (!active || actor == null) return;
            kills++;
            // Close-kill score and Pressure use the existing 2.7 threshold.
            // Healing is granted per effective close weapon hit, not on death.
            float killDistance = Vector3.Distance(actor.Root.transform.position,
                                                   player.transform.position);
            bool close = killDistance <= 2.7f;
            if (actor.LastHeadshot) headshots++;
            if (close) closeKills++;
            if (Profile.PressureEnabled)
                pressure = Mathf.Clamp(pressure - (close ? 8f : 4f), 0f, 100f);

            combo = elapsed - lastKill <= (Profile.PressureEnabled ? 3f : 4f)
                ? combo + 1 : 1;
            lastKill = elapsed;
            comboEnds = elapsed + (Profile.PressureEnabled ? 3f : 4f);
            maxCombo = Mathf.Max(maxCombo, combo);
            int baseScore = actor.Kind == EnemyType.Rusher ? 100 :
                            actor.Kind == EnemyType.Shooter ? 140 :
                            actor.Kind == EnemyType.Prefect ? 190 :
                            actor.Kind == EnemyType.Boss ? 900 : 320;
            score += Mathf.RoundToInt(baseScore *
                         (1f + Mathf.Min(combo - 1, 7) * .22f) +
                         (actor.LastHeadshot ? 45 : 0) + (close ? 55 : 0));
        }

        private void OnPlayerShot(HellShotResult shot)
        {
            if (!active || !Profile.PressureEnabled) return;
            pressure = Mathf.Clamp(pressure + (Profile.HasBosses ? 2.5f : 2f), 0f, 100f);
        }

        private void OnPlayerDamaged(float amount, bool guarded)
        {
            if (active) damageTaken += amount;
        }

        private int HunterSlots => Mathf.Max(0, Profile.HunterCap - ActiveHunters);

        private void WakeNear(Combatant actor)
        {
            var sleepers = new List<Combatant>();
            foreach (Combatant candidate in enemies)
                if (candidate != actor && candidate.Alive &&
                    !candidate.Perception.AwakeToPlayer &&
                    Vector3.Distance(candidate.Root.transform.position,
                                     actor.Root.transform.position) <= Profile.WakeRadius)
                    sleepers.Add(candidate);
            sleepers.Sort((a, b) =>
                Vector3.Distance(a.Root.transform.position, actor.Root.transform.position)
                .CompareTo(Vector3.Distance(b.Root.transform.position, actor.Root.transform.position)));
            int wanted = Profile.PressureEnabled
                ? Profile.WakeMax : Profile.WakeMin + (random.NextDouble() < .58 ? 1 : 0);
            int take = Mathf.Min(sleepers.Count,
                Mathf.Min(Mathf.Clamp(wanted, Profile.WakeMin, Profile.WakeMax), HunterSlots));
            for (int i = 0; i < take; i++)
                Wake(sleepers[i], 1.5f);
        }

        private void Wake(Combatant actor, float scatter)
        {
            Vector3 position = player.transform.position +
                new Vector3(((float)random.NextDouble() - .5f) * scatter,
                            0f, ((float)random.NextDouble() - .5f) * scatter);
            if (actor.Rusher != null) actor.Rusher.Alert(position);
            else if (actor.Ranged != null) actor.Ranged.Alert(position);
            else if (actor.Boss != null) actor.Boss.Alert(position);
        }

        private int WakeHunters(int count)
        {
            var sleepers = new List<Combatant>();
            foreach (Combatant actor in enemies)
                if (actor.Alive && !actor.Perception.AwakeToPlayer)
                    sleepers.Add(actor);
            sleepers.Sort((a, b) =>
                Vector3.Distance(a.Root.transform.position, player.transform.position)
                .CompareTo(Vector3.Distance(b.Root.transform.position, player.transform.position)));
            int countToWake = Mathf.Min(count, Mathf.Min(sleepers.Count, HunterSlots));
            for (int i = 0; i < countToWake; i++) Wake(sleepers[i], 1.8f);
            return countToWake;
        }

        private void UpdatePressure(float dt)
        {
            if (!Profile.PressureEnabled)
            {
                pressure = 0f;
                pressureTier = 0;
                campPoint = player.transform.position;
                campSeconds = 0f;
                return;
            }
            int hunters = ActiveHunters;
            if (hunters > 0)
                pressure = Mathf.Clamp(pressure +
                     dt * ((Profile.HasBosses ? 2f : 1.5f) +
                     Mathf.Min(8, hunters) * (Profile.HasBosses ? .28f : .22f)), 0f, 100f);
            else
                pressure = Mathf.Clamp(pressure - dt * 7f, 0f, 100f);

            if (hunters > 0 && pressure > 25f)
            {
                if (Vector3.Distance(player.transform.position, campPoint) > 1.35f)
                {
                    campPoint = player.transform.position;
                    campSeconds = 0f;
                }
                else
                {
                    campSeconds += dt;
                    if (campSeconds >= 4.5f)
                    {
                        int awakened = WakeHunters(2);
                        pressure = Mathf.Clamp(pressure + 15f, 0f, 100f);
                        campPoint = player.transform.position;
                        campSeconds = 0f;
                        Debug.Log("HELL Pressure: PINNED - MOVE; +" + awakened + " hunters");
                    }
                }
            }
            else
            {
                campPoint = player.transform.position;
                campSeconds = 0f;
            }

            int tier = pressure >= 85f ? 3 : pressure >= 65f ? 2 :
                       pressure >= 35f ? 1 : 0;
            if (tier > pressureTier)
            {
                for (int k = pressureTier + 1; k <= tier; k++)
                    WakeHunters(k);
            }
            pressureTier = tier;
        }

        public void Finish(bool success)
        {
            if (!active) return;
            active = false;
            clear = success;
            if (success) HellCombatAudio.Play(HellSfx.Victory);
            // Safe to stop enemy attacks now; never mutate the projectile
            // collection here. If a projectile damaged the player this frame,
            // its Update() loop must complete before any deferred shot cleanup.
            foreach (Combatant actor in enemies)
                if (actor.Alive)
                {
                    HellRusherCombat rusher = actor.Root.GetComponent<HellRusherCombat>();
                    HellRangedEnemyCombat ranged = actor.Root.GetComponent<HellRangedEnemyCombat>();
                    HellBossBrain boss = actor.Root.GetComponent<HellBossBrain>();
                    if (rusher != null) rusher.Cancel();
                    if (ranged != null) ranged.Cancel();
                    if (boss != null) boss.Cancel();
                    HellEnemyMovement mover = actor.Root.GetComponent<HellEnemyMovement>();
                    if (mover != null) mover.Stop();
                    actor.Root.SetActive(false);
                }
            if (weapon != null) weapon.SetActive(false);
            if (dash != null) dash.Stop();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Debug.Log("HELL Run: " + (success ? "ALL QUIET" : "CONSUMED") +
                      " / " + Profile.Name + " / KILLS " + kills +
                      " / " + total + " / SCORE " + score + " / GRADE " + Grade);
            Finished?.Invoke(success);
        }

        public void Clear()
        {
            active = false;
            foreach (Combatant actor in enemies)
            {
                if (actor.Root == null) continue;
                if (actor.Health != null)
                {
                    actor.Health.Damaged -= actor.OnDamage;
                    actor.Health.Died -= actor.OnDeath;
                }
                actor.Root.SetActive(false);
                Destroy(actor.Root);
            }
            enemies.Clear();
            pending.Clear();
            reachableSpawnFloors.Clear();
            spawned = total = 0;
            spawnRetries = 0;
            LastSpawnDistance = 0f;
            SpawnRelocations = 0;
            HasStarted = false;
            normalBossArrivalUntil=0f;
            visualRandom = null;
            formalSkinIds = new string[0];
            clear = false;
        }

        private void OnDestroy()
        {
            Clear();
            if (weapon != null) weapon.ShotFired -= OnPlayerShot;
            if (health != null) health.Damaged -= OnPlayerDamaged;
        }
    }
}

