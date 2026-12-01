using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    public enum HellWeaponKind { Revolver, Shotgun }

    public struct HellShotResult
    {
        public HellWeaponKind Weapon;
        public bool Manual;
        public bool HitTarget;
        public bool Headshot;
        public float Damage;
        public float WallDistance;
        public float SpreadDegrees;
        public int PelletsHit;
        public Vector3 EndPoint;
    }

    /// <summary>
    /// Phase 6 port of HTML choose(), fire(), revolverShotAngle() and the
    /// Easy-only shotgun shell timer. All shots go through existing 3D
    /// hitboxes and IHellDamageReceiver; no new enemy special cases.
    /// </summary>
    public sealed class HellWeaponController : MonoBehaviour
    {
        private HellPlayerMotor motor;
        private HellPlayerHealth playerHealth;
        private float closeHealRadius = HellCloseRangeLifesteal.EasyRadius;
        private HellMapGenerator map;
        private HellShotRandom random;
        private readonly System.Collections.Generic.HashSet<int> deflections = new System.Collections.Generic.HashSet<int>();
        private readonly Vector3[] sparkPoints = new Vector3[16];
        private readonly float[] sparkEnds = new float[16];
        private int nextSpark;
        private int shotSequence;

        private void DeflectSpark(HellEnemyHealth enemy, Vector3 point)
        {
            if (!deflections.Add(enemy.GetInstanceID())) return;
            HellCombatAudio.Play(HellSfx.Deflect);
            sparkPoints[nextSpark] = point;
            sparkEnds[nextSpark] = Time.time + .11f;
            nextSpark = (nextSpark + 1) % sparkEnds.Length;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !active || motor == null ||
                motor.View == null || HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            Color previous = GUI.color;
            float pixel = Mathf.Max(1f, Screen.height / 360f);
            for (int i = 0; i < sparkEnds.Length; i++)
            {
                if (sparkEnds[i] <= Time.time) continue;
                Vector3 p = motor.View.WorldToScreenPoint(sparkPoints[i]);
                if (p.z <= 0f) continue;
                float y = Screen.height - p.y;
                GUI.color = new Color(1f,.86f,.46f,1f);
                GUI.DrawTexture(new Rect(p.x-3*pixel,y-pixel,6*pixel,pixel),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(p.x-pixel,y-3*pixel,pixel,6*pixel),Texture2D.whiteTexture);
            }
            GUI.color = previous;
        }
        private float lastRevolver = -1000f;
        private float lastSwitch = -1000f;
        public bool RecentRusherOpening => Time.time - lastSwitch < .45f ||
                                           Time.time - lastShotgun < .55f;
        private float lastShotgun = -1000f;
        private bool suppressedUntilRelease;
        private bool lockedLastFrame;
        private bool active;
        private int shells = HellShotgunBallistics.Capacity;
        private int capacity = HellShotgunBallistics.Capacity;
        private float shellRecharge;
        private float shellRechargeSeconds = HellShotgunBallistics.ShellRechargeSeconds;

        public void Configure(HellRunProfile profile)
        {
            shellRechargeSeconds = profile.ShellTime;
            closeHealRadius = profile.Difficulty == HellRunDifficulty.Easy
                ? HellCloseRangeLifesteal.EasyRadius
                : HellCloseRangeLifesteal.NormalHardRadius;
        }

        public HellWeaponKind SelectedWeapon { get; private set; }
        public int Shells => shells;
        public int ShellCapacity => capacity;
        public float ShellRechargeProgress => shells == ShellCapacity
            ? 1f : Mathf.Clamp01(shellRecharge / shellRechargeSeconds);
        public float ShellSecondsRemaining => shells == ShellCapacity
            ? 0f : Mathf.Max(0f, shellRechargeSeconds - shellRecharge);

        // Actual HP recovered from close-range damage, excluding overheal.
        public float CloseLifestealTotal { get; private set; }

        public int ShotCount { get; private set; }
        // As in HTML, each landed shotgun PELLET counts as a hit, but each
        // trigger pull counts as one shot.
        public int HitCount { get; private set; }
        public int ManualShots { get; private set; }
        public int HeldShots { get; private set; }
        public HellShotResult LastShot { get; private set; }

        public event Action<HellShotResult> ShotFired;
        public event Action<HellWeaponKind> WeaponChanged;

        public void Initialize(HellPlayerMotor playerMotor, HellMapGenerator world)
        {
            motor = playerMotor;
            playerHealth = playerMotor != null
                ? playerMotor.GetComponent<HellPlayerHealth>() : null;
            ResetForRun(world);
        }

        public void ResetForRun(HellMapGenerator world)
        {
            Array.Clear(sparkEnds, 0, sparkEnds.Length);
            map = world;
            random = new HellShotRandom(world.Seed);
            lastSwitch = lastRevolver = lastShotgun = -1000f;
            capacity = HellTuning.Current.ShotgunCapacity;
            shells = capacity;
            shellRecharge = 0f;
            SelectedWeapon = HellWeaponKind.Revolver;
            ShotCount = HitCount = ManualShots = HeldShots = 0;
            CloseLifestealTotal = 0f;
            LastShot = default;
            lockedLastFrame = false;
            suppressedUntilRelease = Mouse.current != null && Mouse.current.leftButton.isPressed;
            active = true;
            WeaponChanged?.Invoke(SelectedWeapon);
        }

        public void SetActive(bool value)
        {
            active = value;
            if (!value) suppressedUntilRelease = true;
        }

        public void Select(HellWeaponKind weapon)
        {
            if (!active || SelectedWeapon == weapon) return;
            SelectedWeapon = weapon;
            lastSwitch = Time.time;
            WeaponChanged?.Invoke(weapon);
        }

        public void Toggle()
        {
            Select(SelectedWeapon == HellWeaponKind.Revolver
                ? HellWeaponKind.Shotgun : HellWeaponKind.Revolver);
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen || !active || motor == null || !motor.IsAlive) return;

            // HTML reloads the shotgun even while the revolver is equipped.
            if (shells < capacity)
            {
                shellRecharge += Time.deltaTime;
                while (shellRecharge >= shellRechargeSeconds &&
                       shells < capacity)
                {
                    shellRecharge -= shellRechargeSeconds;
                    shells++;
                    HellCombatAudio.Play(HellSfx.ShellReady);
                }
                if (shells >= capacity) shellRecharge = 0f;
            }

            Keyboard keyboard = Keyboard.current;
            // Training reserves 1..5 for summoning enemies. RMB and the
            // mouse wheel remain the weapon-switch controls in that mode.
            if (keyboard != null && !HellTrainingArena.IsActive)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) Select(HellWeaponKind.Revolver);
                if (keyboard.digit2Key.wasPressedThisFrame) Select(HellWeaponKind.Shotgun);
            }

            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            // HTML also permits RMB switching before the pointer is locked;
            // HellPlayerMotor requests the lock on that same click.
            if (mouse.rightButton.wasPressedThisFrame) Toggle();

            // Browser wheel down (deltaY>0) selects shotgun; Unity scroll.y
            // is negative on wheel-down. Wheel up selects revolver.
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll < -.1f) Select(HellWeaponKind.Shotgun);
            else if (scroll > .1f) Select(HellWeaponKind.Revolver);
        }

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen || mouse == null || motor == null || !active || !motor.IsAlive) return;

            bool held = mouse.leftButton.isPressed;
            bool locked = Cursor.lockState == CursorLockMode.Locked;

            if (!locked)
            {
                if (held) suppressedUntilRelease = true;
                lockedLastFrame = false;
                return;
            }

            // First click must lock, not fire, even if Unity grants lock
            // before this same frame's weapon input.
            if (!lockedLastFrame && held) suppressedUntilRelease = true;
            lockedLastFrame = true;
            if (!held) suppressedUntilRelease = false;
            if (suppressedUntilRelease) return;

            if (mouse.leftButton.wasPressedThisFrame) TryFire(true);
            if (held) TryFire(false);
        }

        private void TryFire(bool manual)
        {
            float time = Time.time;
            if (SelectedWeapon == HellWeaponKind.Revolver)
            {
                float interval = 1f / HellRevolverBallistics.ShotsPerSecond(manual);
                if (time - lastRevolver < interval) return;
                lastRevolver = time;
                RecordTrigger(manual);
                FireRevolver(manual);
                return;
            }

            if (time - lastShotgun < HellShotgunBallistics.Cooldown) return;
            if (shells <= 0)
            {
                HellCombatAudio.Play(HellSfx.Dry);
                return;
            }
            lastShotgun = time;
            if (shells == capacity) shellRecharge = 0f;
            shells--;
            RecordTrigger(manual);
            FireShotgun(manual);
        }

        private void RecordTrigger(bool manual)
        {
            ShotCount++;
            if (manual) ManualShots++; else HeldShots++;
        }

        private void FireRevolver(bool manual)
        {
            deflections.Clear();
            shotSequence++;
            HellCombatAudio.Play(HellSfx.Revolver);
            motor.ApplyRevolverKick();
            Transform view = motor.View.transform;
            Vector3 horizontal = Vector3.ProjectOnPlane(
                motor.transform.forward, Vector3.up).normalized;
            float wallDistance = map.WallRayDistance(view.position, horizontal,
                                                      HellRevolverBallistics.Range);
            float offset = HellRevolverBallistics.SpreadOffsetDegrees(
                wallDistance, random.Next(), random.Next());
            Vector3 direction = Quaternion.AngleAxis(offset, Vector3.up) * view.forward;

            HellShotResult result = new HellShotResult
            {
                Weapon = HellWeaponKind.Revolver,
                Manual = manual,
                WallDistance = wallDistance,
                SpreadDegrees = offset,
                EndPoint = view.position + direction * HellRevolverBallistics.Range
            };
            TracePellet(view.position, direction, HellRevolverBallistics.Range,
                        HellTuning.Current.RevolverDamage, false, ref result);
            LastShot = result;
            ShotFired?.Invoke(result);
        }

        private void FireShotgun(bool manual)
        {
            deflections.Clear();
            shotSequence++;
            HellCombatAudio.Play(HellSfx.Shotgun);
            motor.ApplyShotgunKick(); // HTML +.045 rad BEFORE tracing.
            Transform view = motor.View.transform;
            HellShotResult result = new HellShotResult
            {
                Weapon = HellWeaponKind.Shotgun,
                Manual = manual,
                EndPoint = view.position + view.forward * HellShotgunBallistics.Range
            };

            for (int i = 0; i < HellShotgunBallistics.PelletCount; i++)
            {
                // HTML uses TWO independent uniform RNG draws per axis.
                float yaw = (random.Next() + random.Next() - 1f) *
                            HellShotgunBallistics.YawSpreadRadians;
                float vertical = (random.Next() + random.Next() - 1f) *
                                 HellShotgunBallistics.VerticalSpreadVirtualPixels;

                // The HTML's 640x360 software renderer measures vertical spread
                // in SCREEN pixels (target=H/2+vertical), not world angles.
                // Convert those pixels using the original horizontal projection.
                Vector3 yawDirection = Quaternion.AngleAxis(
                    yaw * Mathf.Rad2Deg, Vector3.up) * view.forward;
                Vector3 direction = (yawDirection -
                    view.up * (vertical / HellShotgunBallistics.VirtualProjection)).normalized;

                TracePellet(view.position, direction, HellShotgunBallistics.Range,
                            HellTuning.Current.ShotgunDamage, true, ref result);
            }

            LastShot = result;
            ShotFired?.Invoke(result); // Once per blast, not twelve times.
        }

        private void TracePellet(Vector3 origin, Vector3 direction, float maxDistance,
                                 float baseDamage, bool shotgun, ref HellShotResult result)
        {
            if (!Physics.Raycast(origin, direction, out RaycastHit hit,
                                 maxDistance, Physics.DefaultRaycastLayers,
                                 QueryTriggerInteraction.Collide))
                return;

            result.EndPoint = hit.point;
            HellHitbox hitbox = hit.collider.GetComponent<HellHitbox>();
            if (hitbox == null) return;

            // Snapshot HP before headshot/pellet damage is applied.
            // Real HP loss excludes overkill and previously dead targets.
            HellEnemyHealth enemy = hit.collider.GetComponentInParent<HellEnemyHealth>();
            float enemyHpBefore = enemy != null ? enemy.Hp : 0f;

            float applied = baseDamage;
            if (shotgun)
            {
                // HTML falloff: clamp(1-realDistance/24, .42, 1).
                // Use the enemy CENTER (planar), not a head/body contact point.
                Transform root = hit.collider.transform;
                HellPracticeTarget dummy =
                    enemy == null ? hit.collider.GetComponentInParent<HellPracticeTarget>() : null;
                if (enemy != null) root = enemy.transform;
                else if (dummy != null) root = dummy.transform;
                Vector3 displacement = root.position - motor.transform.position;
                displacement.y = 0f;
                applied *= HellShotgunBallistics.Falloff(displacement.magnitude);
            }

            // Sample before damage callbacks can push the target away.
            Vector3 separation = enemy != null ? enemy.transform.position - motor.transform.position : Vector3.zero;
            separation.y = 0f;
            float hitDistance = separation.magnitude;
            bool closeHit = hitDistance <= closeHealRadius;
            float multiplier = 1f;
            if (enemy != null && enemy.TryGetComponent<HellRusherCombat>(out var rusher))
                multiplier = rusher.IncomingShotMultiplier(shotgun, shotSequence, closeHit);
            else if (enemy != null && enemy.TryGetComponent<HellBossBrain>(out var boss))
                multiplier = boss.IncomingShotMultiplier(shotgun, shotSequence, closeHit);

            if (multiplier > 0f && multiplier < 1f && enemyHpBefore > 0f) DeflectSpark(enemy, hit.point);
            applied *= multiplier;
            if (!hitbox.ApplyShot(applied, hit.point, out float damage)) return;

            if (enemy != null && enemyHpBefore > enemy.Hp &&
                playerHealth != null && !playerHealth.IsDead)
            {
                float healing = HellCloseRangeLifesteal.Calculate(
                    enemyHpBefore - enemy.Hp, enemy.MaxHp,
                    hitDistance, closeHealRadius);
                if (healing > 0f)
                {
                    float playerHpBefore = playerHealth.CurrentHp;
                    playerHealth.Heal(healing);
                    CloseLifestealTotal += playerHealth.CurrentHp - playerHpBefore;
                }
            }
            HitCount++;
            result.PelletsHit++;
            result.HitTarget = true;
            result.Headshot |= hitbox.IsHead;
            result.Damage += damage;
        }
    }
}
