using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 11 in-Editor Play smoke report, on demand via F10.
    /// Read-only: never resets seeds, spawns enemies or modifies damage.
    /// A full 36-enemy playthrough must still be tested by a human.
    /// </summary>
    public sealed class HellRunDiagnostics : MonoBehaviour
    {
        private Func<HellMapGenerator> currentMap;
        private Func<HellRuntimeNavigation> currentNavigation;
        private HellPlayerMotor motor;
        private HellPlayerHealth hp;
        private HellWeaponController weapon;
        private HellPlayerDash dash;
        private HellRunDirector run;
        private HellMiniMap minimap;
        private HellEnemyProjectileField projectiles;

        public void Initialize(Func<HellMapGenerator> mapGetter,
                               Func<HellRuntimeNavigation> navigationGetter,
                               HellPlayerMotor playerMotor, HellPlayerHealth playerHp,
                               HellWeaponController firearm, HellPlayerDash playerDash,
                               HellRunDirector director, HellMiniMap mapOverlay)
        {
            currentMap=mapGetter;
            currentNavigation=navigationGetter;
            motor=playerMotor;
            hp=playerHp;
            weapon=firearm;
            dash=playerDash;
            run=director;
            minimap=mapOverlay;
            projectiles=GetComponent<HellEnemyProjectileField>();
        }

        private void Update()
        {
            Keyboard keyboard=Keyboard.current;
            if (HellGameFlow.IsTitle || HellTunePanel.IsOpen || keyboard==null ||
                !keyboard.f10Key.wasPressedThisFrame) return;
            Report();
        }

        public void Report()
        {
            HellMapGenerator map=currentMap!=null?currentMap():null;
            HellRuntimeNavigation nav=currentNavigation!=null?currentNavigation():null;
            var failures=new List<string>();
            int checks=0;

            Check("Map exists",map!=null,failures,ref checks);
            if(map==null)
            {
                Debug.LogError("HELL F10 SMOKE: no map available.");
                return;
            }
            Check("Map dimensions 36..72",map.Size>=36 && map.Size<=72,
                  failures,ref checks);
            Check("NavMesh registered",nav!=null && nav.IsReady,failures,ref checks);
            Check("Player exists",motor!=null && motor.View!=null,
                  failures,ref checks);
            Check("Player HP valid",hp!=null && hp.MaxHp>=1f &&
                  hp.CurrentHp>=0f && hp.CurrentHp<=hp.MaxHp,
                  failures,ref checks);
            Check("Weapon ammo valid",weapon!=null &&
                  weapon.ShellCapacity>=1 && weapon.ShellCapacity<=8 &&
                  weapon.Shells>=0 && weapon.Shells<=weapon.ShellCapacity,
                  failures,ref checks);
            Check("Dash charges valid",dash!=null &&
                  dash.Charges>=0 && dash.Charges<=HellPlayerDash.MaxCharges,
                  failures,ref checks);
            Check("Minimap size matches generated map",minimap!=null &&
                  minimap.MapSize==map.Size,failures,ref checks);

            if(motor!=null)
            {
                Vector3 position=motor.transform.position;
                int x=Mathf.FloorToInt(position.x/HellWorldScale.Cell);
                int y=Mathf.FloorToInt(-position.z/HellWorldScale.Cell);
                Check("Player is in an open grid cell",!map.IsWall(x,y),
                      failures,ref checks);
                if(nav!=null && nav.IsReady)
                    Check("Spawn/player position projects to NavMesh",
                          nav.TryProject(position,out Vector3 _),failures,ref checks);
            }

            if(run!=null)
            {
                if(run.HasStarted)
                {
                    Check("Planned spawns remain accounted for",
                          run.Spawned+run.Pending==run.Total,failures,ref checks);
                    Check("Most recent spawn respects 9-cell player radius",
                          run.Spawned==0 ||
                          run.LastSpawnDistance + .01f >= HellRunDirector.SafeSpawnDistance,
                          failures,ref checks);
                    Check("Peak population respects configured cap",run.PeakAlive<=HellRunDirector.EnemyLimit,
                          failures,ref checks);
                    Check("Existing enemy count is plausible",
                          run.AliveCount<=run.Spawned+run.DecoysCreated,
                          failures,ref checks);
                    Check("Boss count bounded",run.BossesRemaining>=0 &&
                          run.BossesRemaining<=run.Profile.BossQuota,
                          failures,ref checks);
                    Check("Normal final Boss quota",run.Profile.Difficulty!=
                          HellRunDifficulty.Normal || run.Profile.BossQuota==1,
                          failures,ref checks);
                    Check("Normal Boss is the last spawned enemy",
                          run.Profile.Difficulty!=HellRunDifficulty.Normal ||
                          run.BossesAlive==0 || run.Spawned==run.Total,
                          failures,ref checks);
                    Check("Hard remains exactly 36",
                          !run.Profile.HasBosses || run.Total==36,
                          failures,ref checks);
                    if(run.Won)
                        Check("Victory means no living or pending enemies",
                              run.Remaining==0,failures,ref checks);
                    else if(run.IsRunning)
                        Check("Living player during active combat",
                              hp!=null && !hp.IsDead && motor.IsAlive,
                              failures,ref checks);
                }
            }

            // Deterministic source map check, without replacing the live
            // geometry, moving player, consuming the run's RNG, or editing fog.
            HellMapGenerator regenerated=map.IsTraining ?
                HellMapGenerator.BuildTraining(map.Seed) :
                HellMapGenerator.Build(map.Size,map.Seed);
            bool same=true;
            int open=0;
            for(int y=0;y<map.Size;y++)
                for(int x=0;x<map.Size;x++)
                {
                    bool wall=map.IsWall(x,y);
                    if(!wall)open++;
                    if(wall!=regenerated.IsWall(x,y))same=false;
                }
            Check("Same seed regenerates identical grid",same,failures,ref checks);

            // BFS on logical cells identifies any isolated rooms.
            int connected=CountReachable(map);
            Check("Every walkable cell connected to player spawn",
                  connected==open,failures,ref checks);

            var log=new StringBuilder();
            log.Append("HELL F10 SMOKE ")
               .Append(failures.Count==0?"PASS":"WARN")
               .Append(" checks=").Append(checks-failures.Count)
               .Append('/').Append(checks)
               .Append(" | seed=").Append(map.Seed)
               .Append(" map=").Append(map.Size).Append('x').Append(map.Size)
               .Append(" reachable=").Append(connected).Append('/').Append(open);

            if(hp!=null)log.Append(" HP=").Append(hp.CurrentHp.ToString("F0"))
                .Append('/').Append(hp.MaxHp.ToString("F0"));
            if(weapon!=null)log.Append(" shells=").Append(weapon.Shells)
                .Append('/').Append(weapon.ShellCapacity)
                .Append(" lifestealFullBar=").Append(HellCloseRangeLifesteal.HealPerFullBar.ToString("F0"))
                .Append(" lifestealActual=").Append(weapon.CloseLifestealTotal.ToString("F1"));
            if(dash!=null)log.Append(" dash=").Append(dash.Charges);
            if(projectiles!=null)
            {
                log.Append(" purpleArcs=").Append(projectiles.ActiveBossArcCount)
                   .Append(" purpleAimedHolding=").Append(projectiles.HeldBossInnerCount)
                   .Append(" amberHolding=").Append(projectiles.DelayedAmberCount)
                   .Append(" activeEnemyBullets=").Append(projectiles.ActiveCount)
                   .Append(" activeCannon=").Append(projectiles.ActiveBossBeamCount)
                   .Append(" cannonTrackingDegPerSec=")
                   .Append(HellEnemyProjectileField.BossBeamTrackingDegreesPerSecond)
                   .Append(" projectileHits=").Append(projectiles.PlayerHitCount);
                var hit = projectiles.LastPlayerHit;
                if(hit.Sequence > 0)
                    log.Append(" | HIT_PROOF #").Append(hit.Sequence)
                       .Append(" attack=").Append(hit.Attack)
                       .Append(" dist=").Append(hit.Distance.ToString("F3"))
                       .Append(" limit=").Append(hit.AllowedRadius.ToString("F3"))
                       .Append(" margin=").Append(
                           (hit.AllowedRadius-hit.Distance).ToString("F3"))
                       .Append(" side=").Append(hit.SideOffset.ToString("+0.000;-0.000;0.000"))
                       .Append(" (positive=player-right)")
                       .Append(" age=").Append(
                           (Time.unscaledTime-hit.Time).ToString("F1")).Append("s")
                       .Append(" rawDamage=").Append(hit.RawDamage.ToString("F1"));
            }
            if((run!=null && run.HasStarted && run.Profile.BossQuota>0) ||
               HellTrainingArena.IsActive)
            {
                foreach(HellBossBrain boss in FindObjectsByType<HellBossBrain>(
                            FindObjectsSortMode.None))
                {
                    if(boss == null || !boss.Alive)continue;
                    log.Append(" | bossTactic=").Append(boss.CurrentTactic)
                       .Append(" choices=").Append(boss.TacticalDecisions)
                       .Append(" retreat=").Append(boss.RetreatCount)
                       .Append(" retreatState=").Append(boss.RetreatDiagnostic)
                       .Append(" retreatLeft=").Append(boss.RetreatRemainingSeconds.ToString("F2"))
                       .Append(" stuck=").Append(boss.RetreatStuckSeconds.ToString("F3"))
                       .Append("/0.420 peak=").Append(boss.PeakRetreatStuckSeconds.ToString("F3"))
                       .Append(" blinkAttempts=").Append(boss.BlinkAttempts)
                       .Append(" blinkSuccesses=").Append(boss.BlinkSuccesses)
                       .Append(" blinkCooldownBlocks=").Append(boss.BlinkCooldownBlocks)
                       .Append(" blinkNavBlocks=").Append(boss.BlinkNavigationBlocks)
                       .Append(" blinkWarpFailures=").Append(boss.BlinkWarpFailures)
                       .Append(" blinkCooldown=").Append(boss.BlinkCooldownSeconds.ToString("F2"))
                       .Append(" lastBlink=").Append(boss.LastBlinkResult)
                       .Append(" blinkDistance=").Append(boss.LastBlinkDistance.ToString("F2"))
                       .Append(" cannonUnlocked=").Append(boss.CannonUnlocked)
                       .Append(" cannonCharging=").Append(boss.IsChargingCannon)
                       .Append(" cannonFiring=").Append(boss.IsFiringCannon).Append(boss.AttackReport());
                }
            }
            HellTrainingArena arena = GetComponent<HellTrainingArena>();
            if(arena != null && arena.Active)
                log.Append(" | TRAINING ").Append(arena.Difficulty)
                   .Append(" summoned=").Append(arena.Summons)
                   .Append(" alive=").Append(arena.AliveCount)
                   .Append(" kills=").Append(arena.Kills)
                   .Append(" fourRooms=").Append(map.IsTraining);
            if(run!=null && run.HasStarted)
                log.Append(" | ").Append(run.Profile.Name)
                   .Append(" spawned=").Append(run.Spawned)
                   .Append(" pending=").Append(run.Pending)
                   .Append(" alive=").Append(run.AliveCount)
                   .Append(" cowardEnabled=").Append(HellCowardice.Enabled)
                   .Append(" cowardSpeedX=").Append(HellCowardice.RetreatSpeedMultiplier.ToString("F2"))
                   .Append(" cowardFleeing=").Append(run.FleeingCount)
                   .Append(" planned=").Append(run.Total)
                   .Append(" boss=").Append(run.BossesRemaining)
                   .Append(" bossAlive=").Append(run.BossesAlive)
                   .Append(" bossQueued=")
                   .Append(run.BossesRemaining-run.BossesAlive)
                   .Append(" finalBossAnnouncement=")
                   .Append(run.NormalBossArrivalRemaining.ToString("F1"))
                   .Append(" decoys=").Append(run.DecoysCreated)
                   .Append(" spawnRetries=").Append(run.SpawnRetries)
                   .Append(" spawnRelocated=").Append(run.SpawnRelocations)
                   .Append(" peak/cap=").Append(run.PeakAlive).Append('/').Append(HellRunDirector.EnemyLimit)
                   .Append(" lastSubDist=").Append(run.LastSubstituteDistance.ToString("F1"))
                   .Append(" lastSpawnDist=").Append(run.LastSpawnDistance.ToString("F1"))
                   .Append(" finished=").Append(run.IsFinished);
            log.Append(" | combatRangeRandom=").Append(HellRangedEnemyBrain.EnableRandomCombatRange);
            int combatRangeSamples = 0;
            int rangedAlive = 0;
            int rangedHoldingWarden = 0;
            foreach (HellRangedEnemyBrain ranged in FindObjectsByType<HellRangedEnemyBrain>(
                         FindObjectsSortMode.None))
            {
                if (ranged == null || !ranged.Alive) continue;
                rangedAlive++;
                if (ranged.WardenStandoff) rangedHoldingWarden++;
                if (combatRangeSamples >= 3) continue;
                log.Append(" range").Append(combatRangeSamples).Append('=')
                   .Append(ranged.Kind)
                   .Append('(').Append(ranged.PreferredNear.ToString("F1"))
                   .Append("..").Append(ranged.PreferredFar.ToString("F1"));
                if (ranged.WardenStandoff)
                    log.Append(";hold=").Append(ranged.WardenHoldRange.ToString("F1"));
                log.Append(')');
                combatRangeSamples++;
            }
            log.Append(" rangedAlive=").Append(rangedAlive)
               .Append(" wardenStandoff=").Append(rangedHoldingWarden);
            log.Append(" | crowdEnabled=").Append(HellEnemyMovement.EnableLocalCrowdResponse)
               .Append(" crowdActive=").Append(HellEnemyMovement.ActiveCrowdResponses)
               .Append(" crowdSide=").Append(HellEnemyMovement.LiveCrowdSidesteps)
               .Append(" crowdHold=").Append(HellEnemyMovement.LiveCrowdHolds)
               .Append(" crowdBack=").Append(HellEnemyMovement.LiveCrowdBackOffs)
               .Append(" crowdIgnore=").Append(HellEnemyMovement.LiveCrowdIgnores);
            log.Append(" | trafficEnabled=").Append(HellEnemyMovement.EnableCorridorYielding)
               .Append(" trafficSideSteps=").Append(HellEnemyMovement.LiveSideStepEvents)
               .Append(" trafficRetreatAborts=").Append(HellEnemyMovement.LiveRetreatAborts)
               .Append(" trafficYieldingNow=").Append(HellEnemyMovement.ActiveSideSteps);
            if(failures.Count>0)
                log.Append(" | FAIL: ").Append(string.Join("; ",failures));
            if(failures.Count>0)Debug.LogWarning(log.ToString());
            else Debug.Log(log.ToString());
        }

        private static void Check(string name,bool good,List<string> failures,
                                  ref int checks)
        {
            checks++;
            if(!good)failures.Add(name);
        }

        private static int CountReachable(HellMapGenerator school)
        {
            int size=school.Size;
            int sx=Mathf.FloorToInt(school.PlayerSpawn.x/HellWorldScale.Cell);
            int sy=Mathf.FloorToInt(-school.PlayerSpawn.z/HellWorldScale.Cell);
            if(school.IsWall(sx,sy))return 0;
            var visited=new bool[size*size];
            var queue=new Queue<Vector2Int>();
            queue.Enqueue(new Vector2Int(sx,sy));
            visited[sy*size+sx]=true;
            int reachable=0;
            int[] dx={1,-1,0,0},dy={0,0,1,-1};
            while(queue.Count>0)
            {
                Vector2Int p=queue.Dequeue();
                reachable++;
                for(int k=0;k<4;k++)
                {
                    int x=p.x+dx[k],y=p.y+dy[k];
                    if(x<0||y<0||x>=size||y>=size||school.IsWall(x,y)||
                       visited[y*size+x])continue;
                    visited[y*size+x]=true;
                    queue.Enqueue(new Vector2Int(x,y));
                }
            }
            return reachable;
        }
    }
}
