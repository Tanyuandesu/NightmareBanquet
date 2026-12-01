using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Port of HTML projectile()/updateShots(): planar bullets in the same
    /// logical X/-Z school grid; each substep <= .07 units prevents tunneling.
    /// No physics Rigidbody, no bullet collection mutation during enemy death.
    /// One service shared by Shooter, Prefect, Warden and future Boss.
    /// </summary>
    public sealed class HellEnemyProjectileField : MonoBehaviour
    {
        public sealed class AttackSample
        {
            public int Releases, Hits, NearbyDashes;
            public float DistanceSum;
        }

        private sealed class Shot
        {
            public AttackSample Sample;
            public Vector3 Position, Velocity;
            public Vector3 VisualOffset;
            public float VisualOffsetDistance;
            public float Radius, Damage, Life;
            // Amber/Warden bullets only: visually exist at their launch
            // positions, but do not advance or damage until HoldRemaining=0.
            public float HoldRemaining, HoldDuration, ReleaseFlash;
            public bool AimOnRelease, IsCenterAmber, IsAimedPurple;
            // Boss purple fan only. Degrees rotate around Unity world-up
            // every physics substep while RemainingTurnDegrees > 0.
            public float TurnDegreesPerSecond, RemainingTurnDegrees;
            public HellProjectileVisualFactory.Visual View;
            public HellShotKind Kind;
        }
        // True sustained hitscan volume, separate from travelling BossRail.
        // Active beams rotate slowly toward the player; rendering and repeat
        // damage must share the same wall-clipped direction and length.
        private sealed class BossBeam
        {
            public AttackSample Sample;
            public Transform Owner;
            public GameObject Root;
            public LineRenderer Halo, Core;
            public Vector3 Origin, Direction;
            public float Length, Remaining, Tick, TickDamage;
        }
        public const float BossBeamDuration = 1.8f;
        public const float BossBeamRadius = .52f;
        public const float BossBeamTickSeconds = .26f;
        // Sweep is deliberately slow: maximum 19.44 degrees over 1.8s.
        public const float BossBeamTrackingDegreesPerSecond = 10.8f;
        public const float BossInnerArcHoldSeconds = .65f;
        private readonly List<BossBeam> beams = new List<BossBeam>();
        private Material beamMaterial;
        public int ActiveBossBeamCount => beams.Count;
        public enum HellShotKind { Orb, Rail, Warden, Boss, BossRail }
        // Immutable snapshot of a REAL hit test, not a second collider.
        // All distances are in horizontal world units, directly matching
        // the predicates that called RecordPlayerHit.
        public struct PlayerHitEvidence
        {
            public int Sequence;
            public string Attack;
            public float Distance;
            public float AllowedRadius;
            public float SideOffset;
            public float Time;
            public float RawDamage;
        }
        public PlayerHitEvidence LastPlayerHit { get; private set; }
        public int PlayerHitCount { get; private set; }
        private readonly List<Shot> shots = new List<Shot>();
        private HellMapGenerator map;
        private HellPlayerHealth player;
        private Transform playerTransform;
        private HellProjectileVisualFactory visuals;
        private HellProjectileVisualFactory Visuals =>
            visuals ?? (visuals = new HellProjectileVisualFactory());
        private Camera playerCamera;
        public int ActiveCount => shots.Count;
        public int DelayedAmberCount
        {
            get
            {
                int count = 0;
                foreach (Shot shot in shots)
                    if (shot.Kind == HellShotKind.Warden &&
                        shot.HoldRemaining > 0f) count++;
                return count;
            }
        }
        public int ActiveBossArcCount
        {
            get
            {
                int count = 0;
                foreach (Shot shot in shots)
                    if (shot.Kind == HellShotKind.Boss &&
                        shot.TurnDegreesPerSecond != 0f) count++;
                return count;
            }
        }
        // Should read exactly 2 immediately after a purple-wing volley.
        public int HeldBossInnerCount
        {
            get
            {
                int count = 0;
                foreach (Shot shot in shots)
                    if (shot.IsAimedPurple && shot.HoldRemaining > 0f)
                        count++;
                return count;
            }
        }

        public void Initialize(HellMapGenerator world, HellPlayerHealth hp)
        {
            LastPlayerHit = default;
            PlayerHitCount = 0;
            map = world;
            player = hp;
            playerTransform = hp.transform;
            var motor = hp.GetComponent<HellPlayerMotor>();
            playerCamera = motor != null ? motor.View : Camera.main;
        }

        // Call ONLY after the real projectile/cannon geometric predicate
        // succeeded; this changes neither the hit area nor actual damage.
        private void RecordPlayerHit(string attack, Vector3 contactPosition,
                                     float distance, float allowedRadius,
                                     float rawDamage)
        {
            Vector3 sideways = contactPosition - playerTransform.position;
            sideways.y = 0f;
            LastPlayerHit = new PlayerHitEvidence
            {
                Sequence = ++PlayerHitCount,
                Attack = attack,
                Distance = distance,
                AllowedRadius = allowedRadius,
                SideOffset = Vector3.Dot(sideways, playerTransform.right),
                Time = Time.unscaledTime,
                RawDamage = rawDamage
            };
        }

        /// <summary>
        /// Stationary, thick world-space magic cannon rather than a fast
        /// projectile. The line is clamped to the first wall; the actual
        /// damage cylinder uses the same segment and never passes walls.
        /// Direction freezes through warning; only active beam turns slowly.
        /// </summary>
        public bool FireBossBeam(Transform owner, Vector3 flatDirection,
                                 float damagePerTick, AttackSample sample = null)
        {
            if (owner == null || map == null || player == null || player.IsDead)
                return false;
            flatDirection.y = 0f;
            if (flatDirection.sqrMagnitude < .00001f) return false;
            Vector3 direction = flatDirection.normalized;
            Vector3 origin = owner.position + direction * .34f;
            origin.y = 0f;
            float length = map.WallRayDistance(origin, direction, 28f);
            if (length < .15f) return false;

            if (beamMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Unlit/Transparent");
                if (shader == null)
                {
                    Debug.LogError("HELL magic cannon: no transparent shader.");
                    return false;
                }
                beamMaterial = new Material(shader) { name = "Boss sustained magic cannon" };
            }
            var root = new GameObject("FX - BOSS MAGIC CANNON (1.8 sec)");
            root.transform.SetParent(transform, false);
            var halo = AddBeamLine(root, "Violet massive halo", 1.55f,
                new Color(.72f,.22f,.99f,.36f));
            var core = AddBeamLine(root, "White hot cannon spine", .78f,
                new Color(.99f,.88f,1f,.95f));
            Vector3 a = origin + Vector3.up * HellRuntimeProportions.BeamHeight(owner);
            Vector3 b = a + direction * length;
            halo.SetPosition(0, a); halo.SetPosition(1, b);
            core.SetPosition(0, a); core.SetPosition(1, b);
            beams.Add(new BossBeam
            {
                Sample=sample, Owner=owner, Root=root, Halo=halo, Core=core,
                Origin=origin, Direction=direction, Length=length,
                Remaining=BossBeamDuration, Tick=.12f,
                TickDamage=Mathf.Max(0f, damagePerTick)
            });
            HellCombatAudio.Play(HellSfx.Rail);
            return true;
        }

        public bool HasActiveBeam(Transform owner)
        {
            foreach (var beam in beams)
                if (beam.Owner == owner && beam.Remaining > 0f) return true;
            return false;
        }

        private LineRenderer AddBeamLine(GameObject root, string title,
                                         float width, Color color)
        {
            var part = new GameObject(title);
            part.transform.SetParent(root.transform, false);
            var line = part.AddComponent<LineRenderer>();
            line.sharedMaterial = beamMaterial;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.alignment = LineAlignment.View;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        // Mark only. Never remove from the collection during a damage/death
        // callback which may occur inside this same component's Update().
        public void StopBossBeam(Transform owner)
        {
            foreach (BossBeam beam in beams)
                if (beam.Owner == owner) beam.Remaining = 0f;
        }

        private void TickBossBeams(float dt)
        {
            for (int i = beams.Count - 1; i >= 0; i--)
            {
                BossBeam beam = beams[i];
                if (beam.Owner == null || !beam.Owner.gameObject.activeInHierarchy ||
                    beam.Remaining <= 0f || player.IsDead)
                {
                    DestroyBeam(beam);
                    beams.RemoveAt(i);
                    continue;
                }
                beam.Remaining -= dt;
                if (beam.Remaining <= 0f)
                {
                    DestroyBeam(beam);
                    beams.RemoveAt(i);
                    continue;
                }
                // Change heading only after the warning, at <=10.8 degrees/s.
                Vector3 target = playerTransform.position - beam.Origin;
                target.y = 0f;
                if (target.sqrMagnitude > .00001f)
                    beam.Direction = Vector3.RotateTowards(
                        beam.Direction, target.normalized,
                        BossBeamTrackingDegreesPerSecond*Mathf.Deg2Rad*dt,
                        0f).normalized;

                // Re-clip EVERY frame to the first wall along the new angle.
                // Never let the rendered column diverge from its hit segment.
                beam.Length = map.WallRayDistance(beam.Origin, beam.Direction, 28f);
                Vector3 tip = beam.Origin + Vector3.up*HellRuntimeProportions.BeamHeight(beam.Owner);
                Vector3 end = tip + beam.Direction*beam.Length;
                beam.Halo.SetPosition(0, tip);
                beam.Halo.SetPosition(1, end);
                beam.Core.SetPosition(0, tip);
                beam.Core.SetPosition(1, end);
                float glow = .94f + Mathf.Sin(Time.time*25f)*.075f;
                beam.Halo.widthMultiplier = glow;
                beam.Core.widthMultiplier = .94f + Mathf.Sin(Time.time*33f)*.04f;
                beam.Tick -= dt;
                if (beam.Tick > 0f) continue;
                beam.Tick += BossBeamTickSeconds;
                if (beam.Length < .15f) continue;
                Vector3 offset = playerTransform.position - beam.Origin;
                offset.y = 0f;
                float along = Vector3.Dot(offset, beam.Direction);
                if (along < -.10f || along > beam.Length + .10f) continue;
                Vector3 lateral = offset - beam.Direction *
                                  Mathf.Clamp(along,0f,beam.Length);
                float hitRadius = BossBeamRadius + HellWorldScale.PlayerColliderRadius;
                if (lateral.sqrMagnitude > hitRadius*hitRadius) continue;
                // Also verify the player's actual position is not behind
                // a nearby wall corner. A thick cylinder may reach sideways
                // beyond the clipped centerline, but cannot deal damage
                // through opaque geometry.
                float directDistance = offset.magnitude;
                if (directDistance > .01f &&
                    map.WallRayDistance(beam.Origin,
                        offset/directDistance,directDistance+.2f) <
                        directDistance-.06f)
                    continue;
                Vector3 nearestOnBeam = beam.Origin + beam.Direction *
                    Mathf.Clamp(along,0f,beam.Length);
                RecordPlayerHit("BOSS_MAGIC_CANNON",nearestOnBeam,
                                lateral.magnitude,hitRadius,beam.TickDamage);
                if (beam.Sample != null) beam.Sample.Hits++;
                player.TakeDamage(beam.TickDamage);
            }
        }

        private static void DestroyBeam(BossBeam beam)
        {
            if (beam.Root == null) return;
            beam.Root.SetActive(false);
            Destroy(beam.Root);
        }

        public void Fire(Vector3 from, Vector3 flatDirection, float speed, float damage,
                         HellShotKind kind, Vector3? visualOrigin = null, AttackSample sample = null)
        {
            FireInternal(from, flatDirection, speed, damage, kind, 0f, 0f, 0f,
                         visualOrigin: visualOrigin, sample: sample);
        }

        /// <summary>
        /// A visible, separated amber volley formation. Only the exact middle
        /// bullet in a 3/5-shot volley takes a new bearing on the player's
        /// CURRENT position when its hold ends. The other bullets preserve
        /// their launch bearings; none follow the player in flight.
        /// </summary>
        public void FireDelayedAmber(Vector3 from, Vector3 flatDirection,
                                     float speed, float damage, float delaySeconds,
                                     Vector3 volleyForward, int lane, int volleyCount, AttackSample sample = null, float? visualHeight = null)
        {
            Vector3 forward = volleyForward;
            forward.y = 0f;
            if (forward.sqrMagnitude < .00001f) return;
            forward.Normalize();

            // All 3/5 bullets share one forward anchor and evenly spaced
            // lanes, rather than overlapping within 0.1–0.14 world cells.
            float laneOffset = (lane - (volleyCount - 1) * .5f) *
                               HellEnemyArchetypes.AmberFormationSpacing;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 start = from + forward * HellEnemyArchetypes.AmberFormationForward
                                 + right * laneOffset;
            start.y = 0f;

            // In narrow school corridors prefer a smaller lateral offset
            // over spawning embedded inside a wall. The standard .46-cell
            // spacing remains untouched wherever the floor permits it.
            for (int attempt = 0; attempt < 5 && IsWallAt(start); attempt++)
            {
                float squeeze = 1f - (attempt + 1) * .18f;
                start = from + forward * (.76f + attempt * .035f)
                             + right * (laneOffset * squeeze);
                start.y = 0f;
            }
            if (IsWallAt(start))
            {
                start = from + forward * .38f;
                start.y = 0f;
            }

            bool center = volleyCount >= 3 && volleyCount % 2 == 1 &&
                          lane == volleyCount / 2;
            FireInternal(from, flatDirection, speed, damage, HellShotKind.Warden,
                         0f, 0f,
                         Mathf.Clamp(delaySeconds,
                           HellEnemyArchetypes.AmberMinDelay,
                           HellEnemyArchetypes.AmberMaxDelay),
                         start, center, visualOrigin: visualHeight.HasValue ? (Vector3?)(start+Vector3.up*visualHeight.Value) : null, sample: sample);
        }

        private bool IsWallAt(Vector3 p)
        {
            return map == null || map.IsWall(
                Mathf.FloorToInt(p.x / HellWorldScale.Cell),
                Mathf.FloorToInt(-p.z / HellWorldScale.Cell));
        }

        /// <summary>
        /// Physically curved Boss purple fan. Side is encoded by the sign of
        /// totalTurnRadians (+right / -left using world Y rotation).
        /// The turn is completed over curveSeconds and then velocity remains
        /// tangent to the arc. Only two special inner bullets can re-aim once
        /// at release after a short stationary charge; no midflight homing.
        /// Other projectile types cannot accidentally inherit curvature.
        /// </summary>
        public void FireBossArc(Vector3 from, Vector3 flatDirection, float speed,
                                float damage, float totalTurnRadians,
                                float curveSeconds, bool aimAtRelease = false,
                                float holdSeconds = 0f,
                                Vector3? holdPosition = null, AttackSample sample = null)
        {
            if (Mathf.Abs(totalTurnRadians) < .0001f && !aimAtRelease)
            {
                Fire(from, flatDirection, speed, damage, HellShotKind.Boss, sample: sample);
                return;
            }
            float degrees = Mathf.Abs(totalTurnRadians) * Mathf.Rad2Deg;
            float degreesPerSecond = Mathf.Sign(totalTurnRadians) *
                                      degrees / Mathf.Max(.1f, curveSeconds);
            // Prefer a separated forward launch position for held inner arcs,
            // but fall back to the original muzzle if it lies inside a wall.
            if (aimAtRelease && holdPosition.HasValue && IsWallAt(holdPosition.Value))
                holdPosition = null;
            FireInternal(from, flatDirection, speed, damage,
                         HellShotKind.Boss, degreesPerSecond, degrees,
                         aimAtRelease ? Mathf.Clamp(holdSeconds,
                             HellEnemyArchetypes.AmberMinDelay,
                             HellEnemyArchetypes.AmberMaxDelay) : 0f,
                         holdPosition, aimAtRelease, sample: sample);
        }

        private void FireInternal(Vector3 from, Vector3 flatDirection, float speed,
                                  float damage, HellShotKind kind,
                                  float degreesPerSecond, float degreesToTurn,
                                  float holdSeconds,
                                  Vector3? launchPosition = null,
                                  bool aimOnRelease = false,
                                  Vector3? visualOrigin = null, AttackSample sample = null)
        {
            if (map == null || player == null || player.IsDead) return;
            flatDirection.y = 0;
            if (flatDirection.sqrMagnitude < .00001f) return;
            Vector3 direction = flatDirection.normalized;
            bool rail = kind == HellShotKind.Rail || kind == HellShotKind.BossRail;
            float radius = rail ? .075f : kind == HellShotKind.Warden ? .14f :
                           kind == HellShotKind.Boss ? .12f : .11f;
            Vector3 position = launchPosition ?? (from + direction * .38f);
            position.y = 0;

            var shot = new Shot
            {
                Sample = sample, Position = position, Velocity = direction * speed,
                VisualOffset = visualOrigin.HasValue
                    ? visualOrigin.Value - (position + Vector3.up * HellRuntimeProportions.ProjectileHeight) : Vector3.zero,
                Damage = damage, Radius = radius, Life = rail ? 1.65f : 6f,
                Kind = kind,
                HoldRemaining = holdSeconds,
                HoldDuration = holdSeconds,
                AimOnRelease = (kind == HellShotKind.Warden ||
                                kind == HellShotKind.Boss) && aimOnRelease,
                IsCenterAmber = kind == HellShotKind.Warden && aimOnRelease,
                IsAimedPurple = kind == HellShotKind.Boss && aimOnRelease,
                TurnDegreesPerSecond = kind == HellShotKind.Boss ? degreesPerSecond : 0f,
                RemainingTurnDegrees = kind == HellShotKind.Boss ? degreesToTurn : 0f
            };
            // No collider/mesh/light is used for projectile gameplay.
            // Visual size/shape changes cannot modify collision radius.
            shot.View = Visuals.Create(kind, transform,
                                       shot.IsCenterAmber || shot.IsAimedPurple);
            Visuals.Place(shot.View, shot.Position + shot.VisualOffset, shot.Velocity, playerCamera,
                          shot.HoldDuration > 0f ? 0f : -1f,
                          shot.IsCenterAmber);
            shots.Add(shot);
            // One audio pulse per volley (rate-limited in the sound bank).
            HellCombatAudio.Play(rail ? HellSfx.Rail : HellSfx.Orb);
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if (map == null || player == null || playerTransform == null) return;
            if (player.IsDead) { Clear(); return; }
            float dt = Time.deltaTime;
            TickBossBeams(dt);
            if (player.IsDead) return;
            // Never mutate this collection from an enemy/game-death callback.
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.ReleaseFlash = Mathf.Max(0f, shot.ReleaseFlash - dt);
                float activeDt = dt;
                if (shot.HoldRemaining > 0f)
                {
                    // Paused bullets remain rendered but inert. The last
                    // frame of the delay uses only its remaining time for
                    // flight, making behaviour frame-rate independent.
                    float waiting = Mathf.Min(shot.HoldRemaining, activeDt);
                    shot.HoldRemaining -= waiting;
                    activeDt -= waiting;
                    if (shot.HoldRemaining <= .00001f)
                    {
                        shot.HoldRemaining = 0f;
                        if (shot.AimOnRelease)
                        {
                            // One exact retarget at RELEASE, not at spawn and
                            // never after movement begins. Preserve velocity
                            // magnitude, radius and damage. Center shot only.
                            Vector3 aim = playerTransform.position - shot.Position;
                            aim.y = 0f;
                            if (aim.sqrMagnitude > .00001f)
                                shot.Velocity = aim.normalized * shot.Velocity.magnitude;
                            shot.AimOnRelease = false;
                        }
                        shot.ReleaseFlash =
                            HellEnemyArchetypes.AmberReleaseFlashSeconds;
                    }
                }
                shot.Life -= activeDt;
                bool remove = shot.Life <= 0;
                if (!remove && activeDt > 0f)
                {
                    float distance = shot.Velocity.magnitude * activeDt;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .07f));
                    float substepTime = activeDt / steps;
                    for (int j = 0; j < steps; j++)
                    {
                        // Rotate the ACTUAL velocity, not only the sprite,
                        // before every <=.07-unit move. Wall/player checks
                        // therefore follow the same curved path shown on
                        // screen; no collision tunneling through corners.
                        if (shot.RemainingTurnDegrees > 0f)
                        {
                            float turn = Mathf.Min(shot.RemainingTurnDegrees,
                                Mathf.Abs(shot.TurnDegreesPerSecond) * substepTime);
                            shot.Velocity = Quaternion.AngleAxis(
                                Mathf.Sign(shot.TurnDegreesPerSecond) * turn,
                                Vector3.up) * shot.Velocity;
                            shot.RemainingTurnDegrees -= turn;
                        }
                        Vector3 candidate = shot.Position +
                                            shot.Velocity * substepTime;
                        if (map.IsWall(Mathf.FloorToInt(candidate.x),
                                       Mathf.FloorToInt(-candidate.z)))
                        { remove = true; break; }

                        shot.Position = candidate;
                        shot.VisualOffsetDistance += shot.Velocity.magnitude * substepTime;
                        Vector3 playerOffset = playerTransform.position - candidate;
                        playerOffset.y = 0;
                        float combinedRadius = HellWorldScale.PlayerColliderRadius +
                                               shot.Radius;
                        float centerDistance = playerOffset.magnitude;
                        if (centerDistance < combinedRadius)
                        {
                            RecordPlayerHit(shot.Kind.ToString().ToUpperInvariant(),
                                            candidate,centerDistance,
                                            combinedRadius,shot.Damage);
                            if (shot.Sample != null) shot.Sample.Hits++;
                            player.TakeDamage(shot.Damage);
                            remove = true;
                            break;
                        }
                    }
                }
                if (remove)
                {
                    DestroyVisual(shot);
                    shots.RemoveAt(i);
                }
                else if (shot.View != null)
                {
                    float charge = shot.HoldRemaining > 0f && shot.HoldDuration > 0f
                        ? Mathf.Clamp01(1f - shot.HoldRemaining / shot.HoldDuration)
                        : -1f;
                    Visuals.Place(shot.View, shot.Position + shot.VisualOffset *
                                  Mathf.Clamp01(1f - shot.VisualOffsetDistance / 1.2f),
                                  shot.Velocity, playerCamera,
                                  charge, shot.IsCenterAmber || shot.IsAimedPurple,
                                  shot.ReleaseFlash /
                                  HellEnemyArchetypes.AmberReleaseFlashSeconds);
                }
            }
        }

        private static void DestroyVisual(Shot shot)
        {
            if (shot.View != null)
            {
                shot.View.Release();
                shot.View = null;
            }
        }

        public void Clear()
        {
            foreach (Shot shot in shots) DestroyVisual(shot);
            shots.Clear();
            foreach (BossBeam beam in beams) DestroyBeam(beam);
            beams.Clear();
        }

        public void ResetForRun(HellMapGenerator world)
        {
            Clear();
            LastPlayerHit = default;
            PlayerHitCount = 0;
            map = world;
        }

        private void OnDestroy()
        {
            Clear();
            if (visuals != null)
            {
                visuals.Dispose();
                visuals = null;
            }
            if (beamMaterial != null)
            {
                Destroy(beamMaterial);
                beamMaterial = null;
            }
        }
    }
}

