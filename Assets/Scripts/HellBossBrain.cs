using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TaninSokuJigoku
{
    /// <summary>
    /// v7.4 aiBoss(), bossRetreatRoute(), bossBlinkPoint() and bossFan().
    /// Boss is its own AI archetype (not a powered-up Rusher or Warden).
    /// Two thresholds at 2/3 and 1/3 HP trigger 12s path-based withdrawal.
    /// Trapped Boss blinks after .42s and leaves a live regular enemy decoy.
    /// </summary>
    [RequireComponent(typeof(HellEnemyHealth))]
    [RequireComponent(typeof(HellEnemyPerception))]
    [RequireComponent(typeof(HellEnemyMovement))]
    public sealed class HellBossBrain : MonoBehaviour
    {
        private const float BossBaseHp=430f;
        private const float BossBaseSpeed=1.05f;
        private const float BossBaseDamage=34f;
        private const float BossRadius=.207f;
        private HellEnemyHealth health;
        private HellEnemyPerception perception;
        private HellEnemyMovement movement;
        private HellEnemyProjectileField projectiles;
        private HellPlayerHealth playerHealth;
        private HellPlayerDash playerDash;
        private HellBossVisual visual;
        private HellMapGenerator map;
        private HellRuntimeNavigation navigation;
        private Transform player;
        private System.Random rng;
        private Action<Vector3> createDecoy;
        private HellRunProfile profile=HellRunProfile.Hard;
        private Func<float> getPressure;
        private readonly List<Vector3> retreatPath=new List<Vector3>();
        private int waypoint;
        private int retreatCount;
        private int side;
        private float retreatTime, retreatRepath, retreatStuck;
        private const float RetreatHitWindow = 1.5f;
        private int lastDamageFrame = -1;
        private float oldestHit, middleHit, newestHit;
        private bool retreatFirePending;

        private void ResetRetreatHits()
        {
            oldestHit = middleHit = newestHit = float.NegativeInfinity;
            retreatFirePending = false;
            lastDamageFrame = Time.frameCount;
        }

        private float retreatPressureTime, retreatPressureDistance;
        public string LastBlinkTrigger { get; private set; } = "None";
        private float blinkCooldown, blinkFlash, burstCooldown;
        private float cannonCooldown, cannonAimDistance;
        private bool cannonUnlocked, chargingCannon;
        private Vector3 cannonDirection;
        private float cooldown, aimRemaining, aimMaximum, meleeRemaining, meleeMaximum;
        private float swingTime, shotFlash, strafeTime;
        private Vector3 aimDirection, lockedTarget, previousPosition;
        private Vector3 previousPlayerPosition, playerVelocity;
        private bool firstHit;
        // Adaptive-but-readable combat: range, player strafe speed and
        // recent attack history drive selection, not consecutive RNG rolls.
        private enum Tactic { None, PurpleWings, AmberDelay, BlueLead, RailLock, MagicCannon, Melee }
        private Tactic lastTactic = Tactic.None;
        private Tactic priorTactic = Tactic.None;
        private int decisions;
        private readonly HellEnemyProjectileField.AttackSample[] samples =
            new HellEnemyProjectileField.AttackSample[(int)Tactic.Melee + 1];
        private HellEnemyProjectileField.AttackSample recentRelease;
        private float releaseTime;
        private void Released(Tactic tactic)
        {
            recentRelease = samples[(int)tactic];
            recentRelease.Releases++;
            recentRelease.DistanceSum += perception.DistanceToPlayer;
            releaseTime = Time.time;
        }

        public string AttackReport()
        {
            var result = new System.Text.StringBuilder(" casts/avgDist/hits/dash1s");
            for (int i = 1; i < samples.Length; i++)
            {
                var s = samples[i];
                if (s == null || s.Releases == 0) continue;
                result.Append(' ').Append((Tactic)i).Append('=').Append(s.Releases)
                    .Append('/').Append((s.DistanceSum/s.Releases).ToString("F1"))
                    .Append('/').Append(s.Hits).Append('/').Append(s.NearbyDashes);
            }
            return result.ToString();
        }

        private readonly int[] lastUse = new int[(int)Tactic.Melee + 1];
        private bool playerWasDashing;
        // Normal's final encounter must seek the player until first visual
        // contact, otherwise a distant procedurally placed Boss just wanders.
        private bool seekingFirstContact;
        private float recentDashWindow;
        // Short-term observations and navigation choices, not combat stats.
        private float circleHabit, stationaryHabit, reversalMemory;
        private Vector3 observedPlayerPosition, observedVelocity;
        private bool hasVisibleMotion;
        private float nextTacticalMove;
        private bool tacticalSideBlocked;
        private Vector3 tacticalRetreatTarget;
        private float nextTacticalRetreat;
        public string MovementIntent { get; private set; } = "Patrol";
        public string CurrentTactic => lastTactic.ToString();
        public int TacticalDecisions => decisions;
        // Odd fan sizes alternate which wing carries the extra projectile.
        // This keeps repeated purple barrages symmetrical over time.
        private bool extraFanBulletOnRight;

        public event Action<Vector3, Vector3> Blinked;

        public bool Alive => health!=null&&health.Alive;
        public bool Retreating => retreatTime>0;
        public int RetreatCount => retreatCount;
        // Read-only blink diagnostics. These never participate in decisions.
        public int BlinkAttempts { get; private set; }
        public int BlinkSuccesses { get; private set; }
        public int BlinkCooldownBlocks { get; private set; }
        public int BlinkNavigationBlocks { get; private set; }
        public int BlinkWarpFailures { get; private set; }
        public float LastBlinkDistance { get; private set; }
        public string LastBlinkResult { get; private set; } = "Not requested";
        public float RetreatStuckSeconds => retreatStuck;
        public float PeakRetreatStuckSeconds { get; private set; }
        public float RetreatRemainingSeconds => retreatTime;
        public float BlinkCooldownSeconds => blinkCooldown;
        public string RetreatDiagnostic => !Retreating ? "Not retreating" :
            IsFiringCannon ? "Firing cannon; retreat tick paused" :
            IsAiming ? "Aiming; retreat tick paused" :
            IsMeleeWarning ? "Melee windup; retreat tick paused" :
            !movement.Ready ? "Navigation unavailable" :
            retreatStuck >= .42f ? "Stuck threshold reached" : "Moving / below stuck threshold";
        public float BlinkFlash => blinkFlash;
        public float ShotFlash => shotFlash;
        // Animation-only windows. Never consulted by attack/AI decisions.
        public const float VisualRecoverySeconds = .28f;
        public float PurpleVisualRemaining { get; private set; }
        public float FingerVisualRemaining { get; private set; }
        public bool IsAiming => aimRemaining>0f;
        public bool IsChargingCannon => chargingCannon && aimRemaining>0f;
        public bool IsFiringCannon => projectiles != null && projectiles.HasActiveBeam(transform);
        public bool CannonUnlocked => cannonUnlocked;
        public Vector3 CannonAimDirection => cannonDirection;
        public float CannonAimDistance => cannonAimDistance;
        public bool IsMeleeWarning => meleeRemaining>0f;
        private HellShotGuard guard;
        private float parrySwing;
        public float IncomingShotMultiplier(bool shotgun, int shot, bool closeHit) =>
            IsFiringCannon ? 0f : guard.Resolve(shotgun, shot, closeHit, ref parrySwing);
        public bool IsSwinging => swingTime > 0f || parrySwing > 0f;
        public float SwingOpacity => Mathf.Clamp01(Mathf.Max(swingTime / .23f, parrySwing / .18f));
        public float AimProgress => aimMaximum>0f&&IsAiming?
            Mathf.Clamp01(1f-aimRemaining/aimMaximum):0;
        public float MeleeProgress => meleeMaximum>0f&&IsMeleeWarning?
            Mathf.Clamp01(1f-meleeRemaining/meleeMaximum):0;
        public bool AwakeToPlayer => perception!=null&&perception.AwakeToPlayer;
        public float Hp => health==null?0:health.Hp;
        public float MaxHp => health==null?1:health.MaxHp;

        private float Pressure => getPressure!=null?getPressure():0f;
        private float Cadence => profile.PressureCadence(Pressure);
        private float ProjectileFactor => profile.ProjectileFactor(Pressure);
        private float CurrentSpeed => BossBaseSpeed*profile.MovementFactor(Pressure);
        private float Damage(float multiplier) => BossBaseDamage*multiplier*profile.Damage;
        private float Next() => (float)rng.NextDouble();

        public void Initialize(HellMapGenerator school,HellRuntimeNavigation nav,
                               HellPlayerMotor motor,HellPlayerHealth hp,
                               HellEnemyProjectileField shots,Action<Vector3> decoy,
                               int seed)
        {
            map=school;navigation=nav;player=motor.transform;playerHealth=hp;
            playerDash=motor.GetComponent<HellPlayerDash>();
            projectiles=shots;createDecoy=decoy;rng=new System.Random(seed);
            guard=new HellShotGuard(seed);
            firstHit=false;side=rng.Next(2)==0?-1:1;
            BlinkAttempts=BlinkSuccesses=BlinkCooldownBlocks=BlinkNavigationBlocks=BlinkWarpFailures=0;
            LastBlinkDistance=PeakRetreatStuckSeconds=0f;
            LastBlinkResult="Not requested";
            cannonCooldown=0f;
            PurpleVisualRemaining=FingerVisualRemaining=0f;
            cannonAimDistance=0f;
            cannonUnlocked=chargingCannon=false;
            cannonDirection=Vector3.zero;
            extraFanBulletOnRight=false;
            lastTactic=priorTactic=Tactic.None;
            decisions=0;
            for (int i=1;i<samples.Length;i++) samples[i]=new HellEnemyProjectileField.AttackSample();
            recentRelease=null;
            Array.Clear(lastUse, 0, lastUse.Length);
            recentDashWindow=0f;
            playerWasDashing=false;
            seekingFirstContact=false;
            circleHabit=stationaryHabit=reversalMemory=0f;
            hasVisibleMotion=false; observedVelocity=Vector3.zero;
            nextTacticalMove=nextTacticalRetreat=0f;
            tacticalSideBlocked=false;
            MovementIntent="Patrol";
            previousPosition=transform.position;
            previousPlayerPosition=player.position;
            health=GetComponent<HellEnemyHealth>();
            health.Initialize(Mathf.RoundToInt(BossBaseHp*HellRunProfile.Hard.EnemyHp));
            health.DamageBlocked = () => IsFiringCannon;
            perception=GetComponent<HellEnemyPerception>();
            perception.Initialize(map,player,23f);
            movement=GetComponent<HellEnemyMovement>();
            movement.Initialize(map,nav,seed^0x312AF,BossRadius);
            cooldown=(.4f+Next()*1.2f)*profile.AttackCadence;
            visual=gameObject.AddComponent<HellBossVisual>();
            visual.Initialize(health,this,player);
            // Same art-preview scope as the other enemies. Keep the legacy
            // component for hitboxes, health bars, warnings and melee FX.
            if (HellTrainingArena.IsActive ||
                GetComponent<HellStudentSkinTag>() != null)
            {
                var art = gameObject.AddComponent<HellStudentSpriteVisual>();
                if (art.Initialize(health, player,
                    HellStudentSpriteVisual.HeldWeapon.Boss, bossCombat: this))
                {
                    foreach (MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>(true))
                        if (renderer != null && renderer.gameObject.name ==
                            "drawEnemy(boss) rectangles") renderer.enabled = false;
                }
                else Destroy(art);
                gameObject.AddComponent<HellBossAnomalyFx>().Initialize(this, health);
            }
            health.Damaged+=OnDamaged;
            health.Died+=OnDied;
        }

        public void Configure(HellRunProfile run,Func<float> pressureGetter)
        {
            profile=run;getPressure=pressureGetter;
            health.Configure(run,BossBaseHp);
            perception.Configure(run,pressureGetter);
        }

        public void Alert(Vector3 lastKnown)
        {
            if(Alive)perception.Alert(lastKnown);
        }

        // Only used for the Normal last-slot encounter. Hard Bosses keep
        // their existing ambient wake-up behavior.
        public void PursueUntilFirstSight()
        {
            if(!Alive || perception==null || player==null)return;
            seekingFirstContact=true;
            perception.Alert(player.position);
        }
        public bool HasWallBetween(Vector3 from,Vector3 to)
        {
            return !perception.HasLineOfSight(from,to);
        }
        private void OnDamaged(float damage,bool headshot)
        {
            if(!firstHit)firstHit=true;
            perception.Alert(player.position);
            // HTML hit knockback / short strafe, suppressed during withdrawal.
            if(!Retreating)
            {
                // A hit requests a fresh escape-side evaluation, rather than
                // making every bullet reverse the Boss into a visible zigzag.
                nextTacticalMove=0f;strafeTime=.8f+Next()*.4f;
            }
            float d=Vector3.Distance(transform.position,player.position);
            float kick=.13f*(1f-d/24f);
            // The owner stays anchored while its 1.8-second column fires.
            // Knockback would detach the beam's fixed pivot from the Boss.
            if(kick>0 && !IsFiringCannon)
                movement.Lunge(transform.position+
                    (transform.position-player.position),kick);

            // Trigger only when still alive, just like HTML hurtEnemy().
            if(!Alive)return;
            // Weapon traces resolve all pellets from one discharge in one frame.
            if (Retreating && damage > 0f && lastDamageFrame != Time.frameCount)
            {
                lastDamageFrame = Time.frameCount;
                oldestHit = middleHit;
                middleHit = newestHit;
                newestHit = Time.time;
                retreatFirePending = newestHit - oldestHit <= RetreatHitWindow;
            }
            // The instant 10% HP is crossed, begin the last-stand phase.
            // Cancel any weaker pending rail lock and let the next update
            // start the telegraphed cannon without waiting for old cooldown.
            // Already charging cannons are not interrupted by more hits.
            if(!cannonUnlocked && Hp <= MaxHp*.10f)
            {
                cannonUnlocked=true;
                aimRemaining=0f;
                chargingCannon=false;
                cooldown=0f;
            }
            if(retreatCount==0&&Hp<=MaxHp*(2f/3f))BeginRetreat();
            else if(retreatCount==1&&Hp<=MaxHp/3f)BeginRetreat();
        }

        private void OnDied()
        {
            Debug.Log("HELL Boss at death:" + AttackReport(), this);
            Cancel();movement.Disable();
            if(visual!=null)visual.DisableHitboxes();
            Destroy(gameObject,.62f);
        }
        public void Cancel()
        {
            movement?.CancelBurst();
            parrySwing=0f;
            aimRemaining=meleeRemaining=swingTime=shotFlash=0f;
            PurpleVisualRemaining=FingerVisualRemaining=0f;
            chargingCannon=false;
            retreatTime=0f;
            // The beam belongs to this Boss. Mark it for cleanup without
            // mutating the beam list during a damage/death callback.
            if(projectiles!=null)projectiles.StopBossBeam(transform);
        }

        private void Update()
        {
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            if(!Alive||player==null||playerHealth==null)return;
            if(playerHealth.IsDead){Cancel();movement.Stop();return;}
            float dt=Time.deltaTime;
            previousPosition.y=0;
            Vector3 now=transform.position;
            now.y=0;
            float travel=(now-previousPosition).magnitude;
            if(travel>1f)
            {
                // Re-evaluate cached local routes after a successful blink.
                nextTacticalMove=nextTacticalRetreat=0f;
                tacticalSideBlocked=false;
            }
            if(travel>1f)
            {
                // Re-evaluate cached local routes after a successful blink.
                nextTacticalMove=nextTacticalRetreat=0f;
                tacticalSideBlocked=false;
            }
            previousPosition=now;
            if(dt>.0001f)
            {
                Vector3 raw=(player.position-previousPlayerPosition)/dt;raw.y=0;
                playerVelocity=playerVelocity*.55f+raw*.45f;
            }
            previousPlayerPosition=player.position;
            // Respond to a dash that was visibly used, not future input.
            // Do not cancel a player's active guard or cheat a hit.
            bool dashing=playerDash!=null&&playerDash.IsDashing;
            if(dashing&&!playerWasDashing)
            {
                recentDashWindow=1.7f;
                if (recentRelease != null && Time.time-releaseTime <= 1f && perception.PlayerVisible)
                    recentRelease.NearbyDashes++;
            }
            playerWasDashing=dashing;
            recentDashWindow=Mathf.Max(0f,recentDashWindow-dt);
            cooldown-=dt;
            shotFlash=Mathf.Max(0f,shotFlash-dt);
            PurpleVisualRemaining=Mathf.Max(0f,PurpleVisualRemaining-dt);
            FingerVisualRemaining=Mathf.Max(0f,FingerVisualRemaining-dt);
            blinkFlash=Mathf.Max(0f,blinkFlash-dt);
            blinkCooldown=Mathf.Max(0f,blinkCooldown-dt);
            burstCooldown=Mathf.Max(0f,burstCooldown-dt);
            cannonCooldown=Mathf.Max(0f,cannonCooldown-dt);
            parrySwing=Mathf.Max(0f,parrySwing-dt);
            swingTime=Mathf.Max(0f,swingTime-dt);
            strafeTime=Mathf.Max(0f,strafeTime-dt);

            perception.Observe();
            ObservePlayerHabits(dt);
            // Keep the cannon attached to a stationary Boss through its
            // full 1.8-second firing window. The rotating beam, not the
            // Boss's feet or an instant teleport, chases the player.
            if(IsFiringCannon)
            {
                movement.Stop();
                return;
            }
            if(seekingFirstContact)
            {
                if(perception.PlayerVisible) seekingFirstContact=false;
                else perception.Alert(player.position);
            }
            float distance=perception.DistanceToPlayer;
            // Finish a visible rail/cannon lock even if the player moves
            // behind a wall or the Boss is currently on a retreat route.
            // The cannon itself is still stopped by the first map wall.
            if(aimRemaining>0f)
            {
                aimRemaining=Mathf.Max(0f,aimRemaining-dt);
                movement.Stop();
                if(aimRemaining<=0f)
                {
                    if(chargingCannon) FireCannon();
                    else Rail();
                }
                return;
            }
            if(!perception.Pursuing&&!Retreating)
            {
                movement.CancelBurst();
                movement.Wander(CurrentSpeed*.28f);
                return;
            }

            if(meleeRemaining>0f)
            {
                meleeRemaining=Mathf.Max(0f,meleeRemaining-dt);
                movement.Stop();
                if(meleeRemaining<=0f)ResolveMelee();
                return;
            }

            if(Retreating)
            {
                TickRetreat(dt,distance,travel);
                if (movement.BurstActive) return;
                if(perception.PlayerVisible&&cooldown<=0)
                    ChooseAttack(distance, true);
                return;
            }

            if (cannonUnlocked && cannonCooldown <= 0f && perception.PlayerVisible && distance < 26f)
                movement.CancelBurst();
            else
            {
                if (movement.TickBurst(dt, player)) return;
                // Approach during attack downtime, leaving ready attacks first choice.
                if (perception.PlayerVisible && (cooldown > 0f || distance >= 20f) && swingTime <= 0f &&
                    PurpleVisualRemaining <= 0f && FingerVisualRemaining <= 0f &&
                    TryCombatBurst(distance)) return;
            }

            // Previously this branch RETURNED and suppressed every attack
            // for up to 1.2s after taking damage. Keep evasive movement,
            // but continue selecting and firing attacks in the same frame.
            bool evasive=strafeTime>0f&&distance>1.1f;
            if(evasive && perception.PlayerVisible)
                TacticalStrafe(CurrentSpeed*1.2f);
            if(!perception.PlayerVisible)
            {
                movement.Pursue(perception.LastKnownPosition,CurrentSpeed);
                return;
            }

            if (distance >= 20f && distance < 26f && cannonUnlocked && cannonCooldown <= 0f && cooldown <= 0f)
            {
                ChooseAttack(distance, false);
                return;
            }
            if(distance<1.25f)
            {
                movement.Stop();
                if(cooldown<=0f)ChooseAttack(distance, false);
                return;
            }
            if(distance<4.8f)
            {
                if(cooldown<=0f)ChooseAttack(distance,false);
                if(!evasive && !CommittedAttack)RetreatFromPlayer(CurrentSpeed*.62f);
                return;
            }
            if(distance<9.5f)
            {
                if(cooldown<=0f)ChooseAttack(distance,false);
                if(!evasive && !CommittedAttack)TacticalStrafe(CurrentSpeed*.72f);
                return;
            }
            if(distance<20f)
            {
                if(cooldown<=0f)ChooseAttack(distance,false);
                if(!evasive && !CommittedAttack)
                {
                    if(distance<12f)RetreatFromPlayer(CurrentSpeed*.55f);
                    else if(distance>16f)movement.Pursue(player.position,CurrentSpeed*.7f);
                    else if(!CommittedAttack)TacticalStrafe(CurrentSpeed*.55f);
                }
                return;
            }
            movement.Pursue(player.position,CurrentSpeed);
        }

        /// <summary>
        /// Readable tactical pressure rather than simply boosting damage:
        ///  - Purple curved wings deny predictable lateral escape routes.
        ///  - Staggered amber bullets punish repeated direction changes.
        ///  - Blue lead shots pressure continuous motion.
        ///  - Telegraphed Rail targets stationary/distant players.
        /// Recent-attack penalties prevent identical spam loops. All attacks
        /// still obey existing cooldowns, line of sight and Boss windups.
        /// </summary>
        private void ChooseAttack(float distance,bool retreat)
        {
            if(player==null||projectiles==null||playerHealth==null||
               playerHealth.IsDead||!perception.PlayerVisible)return;
            // At <=10% HP, Magic Cannon becomes the highest-priority move,
            // including while withdrawing. It has its own long cooldown.
            if(cannonUnlocked && cannonCooldown<=0f && distance<26f)
            {
                Remember(Tactic.MagicCannon);
                AimCannon();
                return;
            }
            if(!retreat&&distance<1.25f && lastTactic!=Tactic.Melee)
            {
                StartMelee();
                Remember(Tactic.Melee);
                return;
            }

            Vector3 forward=TowardPlayer();
            Vector3 velocity=playerVelocity;velocity.y=0f;
            float speed=velocity.magnitude;
            float lateral=Mathf.Abs(Vector3.Cross(forward,velocity).y);
            float approaching=-Vector3.Dot(forward,velocity);
            float standStill=Mathf.Clamp01((1.5f-speed)/1.5f);
            float evade=Mathf.Clamp01(lateral/3f);
            float closing=Mathf.Clamp01(approaching/3f);

            float purple=(burstCooldown<=0f?2.25f:-1000f)
                +evade*1.2f+(distance<9.5f?.55f:0f);
            float amber=1.35f+closing*.95f+evade*.75f+
                        (distance<8.5f?.65f:0f)+
                        (recentDashWindow>0f?1.05f:0f);
            float blue=1.20f+Mathf.Clamp01(speed/3f)*.85f+
                       (distance>=9f?.55f:0f);
            float rail=distance>=6.5f&&!retreat?
                       1.15f+standStill*1.55f+(distance>11f?.65f:0f)-
                       ((playerDash!=null&&playerDash.IsDashing?1.5f:0f))
                       :-1000f;

            // A hard Boss constructs combinations instead of repeating the
            // highest-scoring choice forever. Purple -> amber/blue catches
            // dodges; amber -> rail punishes standing still to wait it out.
            if(lastTactic==Tactic.PurpleWings){purple-=2f;amber+=1.05f;}
            if(lastTactic==Tactic.AmberDelay){amber-=1.45f;rail+=.65f;blue+=.5f;}
            if(lastTactic==Tactic.BlueLead){blue-=1.2f;purple+=.75f;}
            if(lastTactic==Tactic.RailLock){rail-=2.25f;purple+=.6f;amber+=.65f;}
            if(priorTactic==Tactic.PurpleWings)purple-=.3f;
            if(priorTactic==Tactic.AmberDelay)amber-=.3f;

            // React to OBSERVED habits. Scores change only which existing
            // attack is selected; its shot parameters/timing remain untouched.
            float reversal=Mathf.Clamp01(reversalMemory/1.2f);
            float laneRoom=PurpleLaneRoom();
            purple+=circleHabit*1.1f-(1f-laneRoom)*1.8f;
            blue+=circleHabit*.8f+(1f-laneRoom)*.7f;
            amber+=reversal*1.2f;
            rail+=stationaryHabit*1.15f-reversal*.8f;
            if(playerDash!=null&&playerDash.IsDashing)rail-=2f;
            // Follow a denial attack with the shot that fits the actual
            // escape, rather than always preferring the same fixed combo.
            if(lastTactic==Tactic.PurpleWings)
            {
                blue+=circleHabit*1.2f;
                amber+=reversal*.7f;
                rail+=stationaryHabit*.7f;
            }
            if(lastTactic==Tactic.AmberDelay)
            {
                rail+=stationaryHabit*.7f;
                blue+=circleHabit*.6f;
            }

            // Low, seeded tie-break variation, no new hit probability or
            // omniscient aim through school walls.
            if (HellRusherBrain.Pressuring(player, transform.position))
            {
                purple += laneRoom * 1.3f;
                amber += closing;
                rail += standStill;
            }
            purple += VarietyBonus(Tactic.PurpleWings);
            amber += VarietyBonus(Tactic.AmberDelay);
            blue += VarietyBonus(Tactic.BlueLead);
            rail += VarietyBonus(Tactic.RailLock);
            purple+=Next()*.18f;
            amber+=Next()*.18f;
            blue+=Next()*.18f;
            rail+=Next()*.18f;

            Tactic selection=Tactic.PurpleWings;
            float highest=purple;
            if(amber>highest){selection=Tactic.AmberDelay;highest=amber;}
            if(blue>highest){selection=Tactic.BlueLead;highest=blue;}
            if(rail>highest)selection=Tactic.RailLock;
            Remember(selection);
            switch(selection)
            {
                case Tactic.PurpleWings:
                    Released(Tactic.PurpleWings);
                    if(retreat)
                    {
                        Fan(7,.82f,2.3f,Damage(.28f));
                        burstCooldown=(1.15f/.12625f)*Cadence;
                        cooldown=.72f*Cadence;
                    }
                    else if(distance<4.8f)
                    {
                        Fan(9,1.05f,2.55f,Damage(.24f));
                        burstCooldown=(1.05f/.12625f)*Cadence;
                        cooldown=.72f*Cadence;
                    }
                    else if(distance<9.5f)
                    {
                        Fan(7,.72f,2.75f,Damage(.24f));
                        Fan(5,1.35f,1.9f,Damage(.18f));
                        burstCooldown=(1.35f/.12625f)*Cadence;
                        cooldown=.78f*Cadence;
                    }
                    else
                    {
                        Fan(5,.58f,2.45f,Damage(.21f));
                        burstCooldown=(1.5f/.12625f)*Cadence;
                        cooldown=.8f*Cadence;
                    }
                    break;
                case Tactic.AmberDelay: OrdinaryShot(true);break;
                case Tactic.BlueLead: OrdinaryShot(false);break;
                case Tactic.RailLock: AimRail();break;
            }
        }

        private float VarietyBonus(Tactic tactic)
        {
            return Mathf.Min(2.8f, (decisions - lastUse[(int)tactic]) * .35f);
        }

        private bool TryCombatBurst(float distance)
        {
            // Already in melee reach: let the short melee warning resolve.
            if (distance < 1.25f) return false;
            float closingSpeed = -Vector3.Dot(TowardPlayer(), playerVelocity);
            if (distance < 4.8f)
            {
                // Use the firing interval to reopen range, never dash into a shotgun.
                if (cooldown < .38f) return false;
                if (movement.BeginBurst(player.position, true, true)) return true;
                return closingSpeed > .5f && cooldown >= .60f &&
                       movement.BeginBurst(player.position, false, true);
            }

            // Hold the middle band for wings, delayed shots, lead and rail.
            // Spend a forward dash only to recover a distant firing position.
            if (distance < 16f || (distance < 20f &&
                (cooldown < .60f || closingSpeed > .5f))) return false;
            return movement.BeginBurst(player.position, false, longApproach: true);
        }

        private void Remember(Tactic tactic)
        {
            priorTactic=lastTactic;
            lastTactic=tactic;
            decisions++;
            lastUse[(int)tactic] = decisions;
        }

        private Vector3 TowardPlayer()
        {
            Vector3 d=player.position-transform.position;d.y=0;
            return d.sqrMagnitude>.0001f?d.normalized:transform.forward;
        }
        private bool CommittedAttack => aimRemaining>0f || meleeRemaining>0f || IsFiringCannon;

        private void ObservePlayerHabits(float dt)
        {
            reversalMemory=Mathf.Max(0f,reversalMemory-dt);
            if(!perception.PlayerVisible || dt<=.0001f)
            {
                // No tracking of motion through walls or reacquisition jump.
                hasVisibleMotion=false;
                circleHabit=Mathf.MoveTowards(circleHabit,0f,dt);
                stationaryHabit=Mathf.MoveTowards(stationaryHabit,0f,dt);
                return;
            }
            Vector3 position=player.position;position.y=0f;
            if(!hasVisibleMotion)
            {
                observedPlayerPosition=position;observedVelocity=Vector3.zero;
                hasVisibleMotion=true;return;
            }
            Vector3 velocity=(position-observedPlayerPosition)/dt;
            observedPlayerPosition=position;
            // Ignore teleport-sized samples, including player test resets.
            if(velocity.sqrMagnitude>144f)
            {
                observedVelocity=Vector3.zero;return;
            }
            float speed=velocity.magnitude;
            if(speed>1.2f && observedVelocity.sqrMagnitude>1.44f &&
               Vector3.Dot(velocity.normalized,observedVelocity.normalized)<-.25f)
                reversalMemory=1.2f;
            observedVelocity=velocity;
            float lateral=Mathf.Abs(Vector3.Cross(TowardPlayer(),velocity).y);
            float circling=speed>1.2f && lateral>speed*.65f?1f:0f;
            circleHabit=Mathf.MoveTowards(circleHabit,circling,dt*.8f);
            stationaryHabit=Mathf.MoveTowards(stationaryHabit,speed<.5f?1f:0f,dt);
        }

        private float PurpleLaneRoom()
        {
            if(map==null)return 1f;
            Vector3 forward=TowardPlayer();
            Vector3 left=Quaternion.AngleAxis(-24f,Vector3.up)*forward;
            Vector3 right=Quaternion.AngleAxis(24f,Vector3.up)*forward;
            float room=Mathf.Min(map.WallRayDistance(transform.position,left,3f),
                                 map.WallRayDistance(transform.position,right,3f));
            return Mathf.Clamp01((room-.72f)/2.28f);
        }

        // Direct NavMesh segment validation avoids choosing a "side step"
        // which projection snapped through a wall or back onto our own feet.
        private bool TryTacticalPoint(Vector3 desired,out Vector3 point)
        {
            point=transform.position;
            if(navigation==null || !movement.Ready ||
               !navigation.TryProject(desired,out point))return false;
            Vector3 correction=point-desired;correction.y=0f;
            if(correction.sqrMagnitude>.09f)return false;
            var agent=GetComponent<NavMeshAgent>();
            if(agent==null || !agent.enabled || !agent.isOnNavMesh)return false;
            return !NavMesh.Raycast(transform.position,point,out NavMeshHit hit,agent.areaMask);
        }

        private float TacticalRoom(Vector3 position)
        {
            if(map==null)return 0f;
            return map.WallRayDistance(position,Vector3.right,1.05f)+
                   map.WallRayDistance(position,Vector3.left,1.05f)+
                   map.WallRayDistance(position,Vector3.forward,1.05f)+
                   map.WallRayDistance(position,Vector3.back,1.05f);
        }

        private void TacticalStrafe(float speed)
        {
            if(CommittedAttack){movement.Stop();return;}
            Vector3 tangent=Vector3.Cross(Vector3.up,TowardPlayer());
            if(Time.time>=nextTacticalMove)
            {
                nextTacticalMove=Time.time+.22f;
                float best=float.NegativeInfinity;int chosen=0;
                for(int candidate=-1;candidate<=1;candidate+=2)
                {
                    Vector3 desired=transform.position+tangent*(candidate*.7f);
                    if(!TryTacticalPoint(desired,out Vector3 point))continue;
                    // Prefer open floor, retain a side to avoid jitter, and
                    // cut across a sustained circle from its approaching side.
                    float intercept=hasVisibleMotion?
                        -Vector3.Dot(observedVelocity,tangent*candidate)*circleHabit:0f;
                    float score=TacticalRoom(point)+intercept*.25f+(candidate==side?.25f:0f);
                    if(score>best){best=score;chosen=candidate;}
                }
                tacticalSideBlocked=chosen==0;
                if(chosen!=0)side=chosen;
            }
            if(tacticalSideBlocked)
            {
                MovementIntent="Find firing lane";
                Vector3 forward=TowardPlayer();
                Vector3 desired=transform.position+forward*
                    (perception.DistanceToPlayer>9.5f?.7f:-.7f);
                if(TryTacticalPoint(desired,out Vector3 point))movement.Pursue(point,speed);
                else movement.Stop();
                return;
            }
            MovementIntent=side<0?"Left flank":"Right flank";
            movement.Strafe(player.position,speed,side);
        }

        private void RetreatFromPlayer(float speed)
        {
            if(CommittedAttack){movement.Stop();return;}
            Vector3 away=-TowardPlayer();
            Vector3 desired=transform.position+away*3f;
            // Preserve the original direct back-off when the route is open.
            if(TryTacticalPoint(desired,out Vector3 direct))
            {
                MovementIntent="Keep distance";
                movement.Pursue(direct,speed);return;
            }
            // Against a wall, step toward a reachable side pocket instead of
            // repeatedly requesting an impossible straight retreat.
            if(Time.time>=nextTacticalRetreat)
            {
                nextTacticalRetreat=Time.time+.22f;
                float best=float.NegativeInfinity;
                tacticalRetreatTarget=transform.position;
                for(int candidate=-1;candidate<=1;candidate+=2)
                {
                    Vector3 direction=Quaternion.AngleAxis(candidate*65f,Vector3.up)*away;
                    if(!TryTacticalPoint(transform.position+direction*.9f,out Vector3 point))continue;
                    float score=TacticalRoom(point)+(point-player.position).magnitude;
                    if(score>best){best=score;tacticalRetreatTarget=point;}
                }
            }
            MovementIntent="Escape wall pressure";
            if((tacticalRetreatTarget-transform.position).sqrMagnitude>.04f)
                movement.Pursue(tacticalRetreatTarget,speed);
            else TacticalStrafe(speed);
        }
        private void Fire(Vector3 dir,float speed,float damage,
                          HellEnemyProjectileField.HellShotKind kind)
        {
            projectiles.Fire(transform.position,dir,speed*ProjectileFactor,damage,kind);
            shotFlash=.12f;
        }
        private void Fan(int count,float angularSpread,float speed,float damage)
        {
            // Existing immediate volley enters the open-palms hold pose now;
            // do not invent a windup or move the actual projectile release.
            PurpleVisualRemaining=HellEnemyProjectileField.BossInnerArcHoldSeconds+
                                  VisualRecoverySeconds;
            // Purple ultimate: two actual C-shaped outward wings, not straight
            // fan rays. Each projectile keeps its original speed and damage.
            // The first ~1.3–1.55 seconds curve away from the centerline;
            // afterward it continues along the arc's tangent, never homing.
            Vector3 forward=TowardPlayer();
            int leftCount=count/2+(count%2==1&&!extraFanBulletOnRight?1:0);
            int rightCount=count-leftCount;
            extraFanBulletOnRight=!extraFanBulletOnRight;

            for(int i=0;i<count;i++)
            {
                bool isLeft=i<leftCount;
                int lane=isLeft?i:i-leftCount;
                int wingCount=isLeft?leftCount:rightCount;
                float laneT=(lane+.5f)/Mathf.Max(1,wingCount);
                float sideSign=isLeft?-1f:1f;

                // Begin near the forward axis; open to a symmetric mirrored
                // spread with sustained angular steering, making TWO arcs
                // around the player rather than an instantly wide straight
                // fan. Original angularSpread still affects the initial fan.
                float initialAngle=sideSign*Mathf.Lerp(
                    .035f,Mathf.Min(.42f,angularSpread*.45f),laneT);
                Vector3 dir=Quaternion.AngleAxis(
                    initialAngle*Mathf.Rad2Deg,Vector3.up)*forward;
                float curveAngle=sideSign*Mathf.Lerp(.68f,.98f,laneT);
                float curveDuration=Mathf.Lerp(1.32f,1.55f,laneT);
                float randomSpeed=.94f+Next()*.12f; // original ±6% variance
                // The left and right wing's innermost shot (lane zero)
                // suspends for 0.65s, then samples the player's CURRENT
                // bearing ONCE. Its original outward curvature resumes
                // after release. Other 3/5/7/9-shot fan lanes are unchanged.
                bool aimedInner = lane == 0;
                Vector3? holdAt = null;
                if(aimedInner)
                {
                    Vector3 lateral = Vector3.Cross(Vector3.up,forward);
                    holdAt = transform.position + forward*.72f +
                             lateral*(sideSign*.28f);
                }
                projectiles.FireBossArc(transform.position,dir,
                    speed*randomSpeed*ProjectileFactor,damage,
                    curveAngle,curveDuration,aimedInner,
                    HellEnemyProjectileField.BossInnerArcHoldSeconds,holdAt, samples[(int)Tactic.PurpleWings]);
            }
            shotFlash=.12f;
        }

        private void OrdinaryShot(bool warden)
        {
            Released(warden ? Tactic.AmberDelay : Tactic.BlueLead);
            Vector3 forward=TowardPlayer();
            if(warden)
            {
                // Three spaced amber bullets, independently held for
                // .45–.85s. The center snapshots player direction once at
                // release; the outer two keep their original trajectories.
                float lead=Mathf.Min(.35f,perception.DistanceToPlayer/3f)*.30f;
                Vector3 predicted=player.position+playerVelocity*lead;
                Vector3 aimed=predicted-transform.position;aimed.y=0f;
                if(aimed.sqrMagnitude>.0001f)forward=aimed.normalized;
                for(int i=0;i<3;i++)
                {
                    float a=(i-1)*.12f;
                    Vector3 direction=Quaternion.AngleAxis(
                        a*Mathf.Rad2Deg,Vector3.up)*forward;
                    // Alternating pause ordering changes the gap the player
                    // must read, but each projectile is entirely deterministic
                    // after its initial launch.
                    float delay=HellEnemyArchetypes.AmberMinDelay+
                        (HellEnemyArchetypes.AmberMaxDelay-
                         HellEnemyArchetypes.AmberMinDelay)*
                         ((i+(decisions%2==0?0:2))%3)/2f;
                    projectiles.FireDelayedAmber(transform.position,direction,
                         (i==1?2.20f:2.05f)*ProjectileFactor,
                         Damage(i==1?.28f:.24f),delay,forward,i,3, recentRelease);
                }
                shotFlash=.12f;
                cooldown=(1.35f+Next()*.25f)*Cadence*
                         HellEnemyArchetypes.AmberCooldownMultiplier;
            }
            else
            {
                float distance=perception.DistanceToPlayer;
                float speed=2.8f*ProjectileFactor;
                float lead=Mathf.Min(.75f,distance/speed)*.42f;
                Vector3 target=player.position+playerVelocity*lead;
                Vector3 direction=target-transform.position;direction.y=0;
                if(direction.sqrMagnitude<.0001f)direction=forward;
                else direction.Normalize();
                float spread=(Next()-.5f)*.035f;
                direction=Quaternion.AngleAxis(spread*Mathf.Rad2Deg,Vector3.up)*direction;
                // This mode already calculates scaled projectile speed.
                projectiles.Fire(transform.position,direction,speed,Damage(.34f),
                                 HellEnemyProjectileField.HellShotKind.Orb, sample: recentRelease);
                shotFlash=.12f;
                cooldown=(1.05f+Next()*.28f)*Cadence*
                         HellEnemyArchetypes.BlueOrbCooldownMultiplier;
            }
        }

        /// <summary>
        /// Low-health Marisa-style magic cannon. Warning is longer than a
        /// rail, its direction locks at START of charge, and the attack is
        /// a persistent wall-blocked damage cylinder, not a purple bullet.
        /// </summary>
        private void AimCannon()
        {
            chargingCannon=true;
            cannonDirection=TowardPlayer();
            Vector3 origin=transform.position+cannonDirection*.34f;
            cannonAimDistance=map!=null?
                map.WallRayDistance(origin,cannonDirection,28f):28f;
            aimMaximum=.65f;
            aimRemaining=aimMaximum;
            cannonCooldown=8.0f;
            cooldown=Mathf.Max(cooldown,1.05f*Cadence);
            movement.Stop();
            HellCombatAudio.Play(HellSfx.Warn);
            Debug.Log("HELL Boss: MAGIC CANNON CHARGING (final 10% HP)");
        }

        private void FireCannon()
        {
            chargingCannon=false;
            if(projectiles==null||!Alive||playerHealth==null||
               playerHealth.IsDead)return;
            // 1.8s sustained beam sweeps toward the current player position
            // at most 10.8 degrees/s, damage every .26s while overlapping.
            // Both difficulty and Dash guard affect survival.
            if (!projectiles.FireBossBeam(transform,cannonDirection,Damage(.18f),samples[(int)Tactic.MagicCannon])) return;
            Released(Tactic.MagicCannon);
            FingerVisualRemaining=HellEnemyProjectileField.BossBeamDuration+VisualRecoverySeconds;
            movement.Stop();
            shotFlash=.28f;
        }

        private void AimRail()
        {
            chargingCannon=false;
            aimMaximum=Mathf.Max(.34f,profile.PrefectWindup*.9f);
            aimRemaining=aimMaximum;
            HellCombatAudio.Play(HellSfx.Warn);
            aimDirection=TowardPlayer(); // target direction frozen at LOCK start
            cooldown=(1.75f+Next()*.35f)*Cadence;
            movement.Stop();
        }
        private void Rail()
        {
            Released(Tactic.RailLock);
            FingerVisualRemaining=VisualRecoverySeconds;
            // HTML bossRail uses 1.08x Prefect rail speed and .78 base damage.
            // Unlike fan/orb velocity, the v7.4 rail uses the absolute
            // profile rail speed and must NOT be multiplied by projectileScale.
            projectiles.Fire(transform.position,aimDirection,
                profile.RailSpeed*1.08f,Damage(.78f),
                HellEnemyProjectileField.HellShotKind.BossRail, sample: recentRelease);
            shotFlash=.16f;
        }

        private void StartMelee()
        {
            meleeMaximum=profile.WardenWindup*.82f;
            meleeRemaining=meleeMaximum;
            HellCombatAudio.Play(HellSfx.Melee);
            lockedTarget=player.position;
            cooldown=.8f*Cadence;
            movement.Stop();
        }
        private void ResolveMelee()
        {
            if(playerHealth.IsDead)return;
            movement.Lunge(lockedTarget,.28f);
            Released(Tactic.Melee);
            swingTime=.23f;
            HellCombatAudio.Play(HellSfx.Slash);
            Vector3 delta=player.position-transform.position;delta.y=0;
            if(delta.magnitude<=1.35f&&
               perception.HasLineOfSight(transform.position,player.position))
            {
                recentRelease.Hits++;
                playerHealth.TakeDamage(Damage(1.15f));
            }
        }

        private void BeginRetreat()
        {
            movement.CancelBurst();
            ResetRetreatHits();
            retreatCount++;
            HellCombatAudio.Play(HellSfx.Warn);
            retreatTime=12f;
            retreatPressureTime=0f;
            retreatPressureDistance=Vector3.Distance(transform.position,player.position);
            PeakRetreatStuckSeconds=0f;
            retreatStuck=0f;
            strafeTime=0f;
            aimRemaining=meleeRemaining=swingTime=0f;
            chargingCannon=false;
            retreatRepath=.9f;
            RebuildRetreatRoute();
            perception.Alert(player.position);
            cooldown=Mathf.Min(cooldown,.35f);
            Debug.Log("HELL Boss: withdrawing (HP threshold "+retreatCount+"/2)");
        }

        /// <summary>
        /// BFS over the actual seeded walkable school grid. Scores each
        /// reachable cell by player distance, route depth and concealment,
        /// then reconstructs ordered waypoints rather than teleporting away.
        /// Exactly the objective from HTML bossRetreatRoute().
        /// </summary>
        private int[] prev, depths, queue;
        private bool[] visited;
        private static readonly int[] dx = {1,-1,0,0}, dy = {0,0,1,-1};

        private void RebuildRetreatRoute()
        {
            retreatPath.Clear();waypoint=0;
            int size=map.Size,total=size*size;
            int x=Mathf.Clamp(Mathf.FloorToInt(transform.position.x),1,size-2);
            int y=Mathf.Clamp(Mathf.FloorToInt(-transform.position.z),1,size-2);
            int start=y*size+x;
            if (prev == null || prev.Length != total)
            {
                prev = new int[total];
                depths = new int[total];
                visited = new bool[total];
                queue = new int[total];
            }
            else Array.Clear(visited, 0, total);
            depths[start] = 0;
            for(int i=0;i<total;i++)prev[i]=-1;
            int front=0,back=0;
            queue[back++]=start;visited[start]=true;
            int best=start;float bestScore=-1e9f;
            while(front<back)
            {
                int index=queue[front++];
                int gx=index%size,gy=index/size;
                int depth=depths[index];
                if(depth>0)
                {
                    Vector3 p=HellMapGenerator.CellCenter(gx,gy);
                    float pd=Vector3.Distance(p,player.position);
                    bool hidden=!perception.HasLineOfSight(player.position,p);
                    float score=pd*2.3f+depth*.20f+(hidden?5.5f:0f);
                    if(pd>8f&&score>bestScore){bestScore=score;best=index;}
                }
                for(int k=0;k<4;k++)
                {
                    int nx=gx+dx[k],ny=gy+dy[k];
                    if(nx<=0||ny<=0||nx>=size-1||ny>=size-1||
                       map.IsWall(nx,ny))continue;
                    int next=ny*size+nx;
                    if(visited[next])continue;
                    visited[next]=true;prev[next]=index;depths[next]=depth+1;
                    queue[back++]=next;
                }
            }
            int current=best,guard=0;
            while(current!=start&&current>=0&&guard++<total)
            {
                retreatPath.Add(HellMapGenerator.CellCenter(current%size,current/size));
                current=prev[current];
            }
            retreatPath.Reverse();
            if(retreatPath.Count==0)
                retreatPath.Add(ChooseBlinkPoint(false));
        }

        private void TickRetreat(float dt,float distance,float moved)
        {
            retreatTime=Mathf.Max(0f,retreatTime-dt);
            if(retreatTime<=0f)
            {
                movement.CancelBurst();
                retreatPath.Clear();
                Debug.Log("HELL Boss retreat ended: peakStuck=" +
                    PeakRetreatStuckSeconds.ToString("F3") +
                    "s / 0.420s, blinkAttempts=" + BlinkAttempts +
                    ", blinkSuccesses=" + BlinkSuccesses +
                    ", lastBlink=" + LastBlinkResult, this);
                return;
            }
            if (retreatFirePending && blinkCooldown <= 0f)
            {
                retreatFirePending = false;
                if (Time.time - oldestHit <= RetreatHitWindow)
                {
                    LastBlinkTrigger = "Sustained fire during retreat";
                    if (BlinkEscape()) return;
                }
            }
            if(!movement.BurstActive && moved<CurrentSpeed*dt*.22f)
                retreatStuck+=dt;
            else retreatStuck=Mathf.Max(0f,retreatStuck-dt*3f);
            PeakRetreatStuckSeconds=Mathf.Max(PeakRetreatStuckSeconds,retreatStuck);
            if(retreatStuck>=.42f && blinkCooldown<=0f)
            {
                LastBlinkTrigger="Stuck";
                if(BlinkEscape())return;
                retreatRepath=0f;
            }
            // Moving but unable to shake a close visible pursuer: substitution.
            // Only active retreat ticks count; committed attacks remain intact.
            if(perception.PlayerVisible && distance<4.2f)
            {
                if(retreatPressureTime<=0f)retreatPressureDistance=distance;
                if(distance>=retreatPressureDistance+.75f)
                { retreatPressureTime=0f;retreatPressureDistance=distance; }
                else retreatPressureTime+=dt;
                if(retreatPressureTime>=1.5f && blinkCooldown<=0f)
                {
                    LastBlinkTrigger="Close pursuit without separation";
                    if(BlinkEscape())return;
                }
            }
            else retreatPressureTime=0f;
            if (movement.TickBurst(dt, player)) return;
            if (!(cannonUnlocked && cannonCooldown <= 0f) &&
                (movement.BeginBurst(player.position, false, true) ||
                 movement.BeginBurst(player.position, true, true))) return;
            retreatRepath-=dt;
            if(retreatRepath<=0f)
            {
                RebuildRetreatRoute();
                retreatRepath=distance<4.2f?.55f:1.15f;
            }
            if(waypoint<retreatPath.Count)
            {
                if(Vector3.Distance(transform.position,retreatPath[waypoint])<.34f)
                    waypoint++;
                if(waypoint<retreatPath.Count)
                    movement.Pursue(retreatPath[waypoint],CurrentSpeed*1.85f,.11f);
            }
        }

        private Vector3 ChooseBlinkPoint(bool requireFar)
        {
            Vector3 best=transform.position;
            float scoreMax=-1e9f;
            foreach(Vector2Int cell in map.WalkableCells)
            {
                Vector3 p=HellMapGenerator.CellCenter(cell.x,cell.y);
                float pd=Vector3.Distance(p,player.position);
                float bd=Vector3.Distance(p,transform.position);
                if(requireFar&&(pd<7f||bd<5f))continue;
                if(!navigation.TryProject(p,out Vector3 navPoint))continue;
                bool hidden=!perception.HasLineOfSight(player.position,p);
                float score=pd*2.2f+Mathf.Min(bd,14f)*.35f+(hidden?7f:0f);
                if(score>scoreMax){scoreMax=score;best=navPoint;}
            }
            return best;
        }

        private bool BlinkEscape()
        {
            BlinkAttempts++;
            if(blinkCooldown>0f)
            {
                BlinkCooldownBlocks++;
                LastBlinkResult="Cooldown";
                return false;
            }
            if(!movement.Ready)
            {
                BlinkNavigationBlocks++;
                LastBlinkResult="Movement not NavMesh-ready";
                return false;
            }
            Vector3 from=transform.position;
            Vector3 destination=ChooseBlinkPoint(true);
            if(Vector3.Distance(destination,from)<4.95f)
                destination=ChooseBlinkPoint(false);
            NavMeshAgent agent=GetComponent<NavMeshAgent>();
            if(agent==null||!agent.enabled||!agent.isOnNavMesh)
            {
                BlinkNavigationBlocks++;
                LastBlinkResult="Agent unavailable";
                return false;
            }
            if(!agent.Warp(destination))
            {
                BlinkWarpFailures++;
                LastBlinkResult="Warp returned false";
                return false;
            }
            movement.CancelBurst();
            ResetRetreatHits();
            BlinkSuccesses++;
            LastBlinkDistance=Vector3.Distance(from,transform.position);
            LastBlinkResult=LastBlinkDistance<.01f ? "Warp succeeded without displacement" : "Warp succeeded";

            // Substitute uses one existing attack, then expires without a kill reward.
            createDecoy?.Invoke(from);
            HellCombatAudio.Play(HellSfx.Warn);
            blinkCooldown=10.4f;
            retreatPressureTime=0f;
            blinkFlash=.45f;
            retreatStuck=0f;
            RebuildRetreatRoute();
            retreatRepath=.75f;
            perception.Alert(player.position);
            cooldown=Mathf.Max(cooldown,.38f);
            previousPosition=destination; // no false stuck impulse next frame
            Debug.Log("HELL Boss: PHASE SHIFT - live decoy left behind; distance=" +
                LastBlinkDistance.ToString("F2") + ", from=" + from +
                ", to=" + transform.position + ", trigger=" + LastBlinkTrigger + ", count=" + BlinkSuccesses, this);
            Blinked?.Invoke(from, destination); // success only, after all original gameplay work
            return true;
        }

        private void OnDestroy()
        {
            if(health==null)return;
            health.Damaged-=OnDamaged;
            health.Died-=OnDied;
        }
    }
}




