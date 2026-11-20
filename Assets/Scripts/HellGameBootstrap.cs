using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Zero-manual-setup Phase 1-12 prototype entry point. Runs on the existing SampleScene
    /// without changing its serialized YAML or the project's RenderPipeline assets.
    /// </summary>
    public sealed class HellGameBootstrap : MonoBehaviour
    {
        private const int DefaultMapSize = 50;
        private const int EasyHp = 220;

        private HellMapGenerator school;
        private HellSchoolGeometry geometry;
        private HellRuntimeNavigation navigation;
        private HellRusherTrial rushers;
        private HellRangedEnemyTrial rangedTrial;
        private HellEnemyProjectileField enemyProjectiles;
        private HellRunDirector run;
        private HellPlayerMotor player;
        private HellPlayerDash dash;
        private HellPlayerHealth health;
        private HellWeaponController weapon;
        private HellPracticeRange practice;
        private HellRevolverView revolverView;
        private HellKillBurstFx killFx;
        private HellCombatCameraShake cameraShake;
        private HellMiniMap miniMap;
        private HellTunePanel tunePanel;
        private HellRunDiagnostics diagnostics;
        private HellGameMenu menu;
        private HellTrainingArena training;

        public uint CurrentSeed => seed;
        public HellSchoolGeometry CurrentGeometry => geometry;
        public HellSchoolShadowMode RealtimeShadowMode { get; private set; } = HellSchoolShadowMode.Soft;
        public bool HasRealtimeShadowRun => run != null && run.IsRunning && school != null && !school.IsTraining &&
            (HellGameFlow.IsPlaying || HellGameFlow.IsPaused);

        public void SelectRealtimeShadows(HellSchoolShadowMode mode)
        {
            RealtimeShadowMode = mode;
            if (HasRealtimeShadowRun && player != null)
                geometry?.TickRealtimeShadows(player.transform.position, 0, mode, player.View != null ? player.View.transform.forward : player.transform.forward);
        }
        public HellMapGenerator CurrentMap => school;
        public int CurrentEnemies => run?.AliveCount ?? 0;
        public int CurrentBosses => run?.BossesAlive ?? 0;
        public int CurrentEnemyProjectiles => enemyProjectiles?.ActiveCount ?? 0;
        public int CurrentBossBeams => enemyProjectiles?.ActiveBossBeamCount ?? 0;
        public HellRunDifficulty TrainingDifficulty =>
            training != null && training.Active ?
            training.Difficulty : HellRunDifficulty.Normal;
        private uint seed;
        private bool dead;
        private int suppressHotkeysFrame = -1;
        private Vector3? proportionTestPosition;
        private float proportionTestYaw, proportionTestPitch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            // The repository currently contains one sample scene. Keep the bootstrap
            // scoped so other future Unity scenes are not unexpectedly modified.
            if (SceneManager.GetActiveScene().name != "SampleScene") return;
            if (FindFirstObjectByType<HellGameBootstrap>() != null) return;
            new GameObject("HELL - Prototype Bootstrap").AddComponent<HellGameBootstrap>();
        }

        private void Start()
        {
            // Replace only the template's running camera; leave it in the scene
            // for future hand-authoring. No original project assets are deleted.
            foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                if (camera.gameObject.name == "Main Camera" &&
                    camera.gameObject.scene == gameObject.scene)
                    camera.gameObject.SetActive(false);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(10, 11, 13, 255);
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 36f;

            // Phase 9: one cached procedural 2D sound bank for the entire run.
            // Awake() prepares its clips before any gameplay can emit sounds.
            gameObject.AddComponent<HellCombatAudio>();
            seed = NewSeed();
            school = HellMapGenerator.Build(HellTuning.Current.MapSize, seed);
            geometry = HellSchoolGeometry.Create(school);
            navigation = HellRuntimeNavigation.Build(school);

            GameObject playerObject = new GameObject("Player");
            dash = playerObject.AddComponent<HellPlayerDash>();
            player = playerObject.AddComponent<HellPlayerMotor>();
            health = playerObject.AddComponent<HellPlayerHealth>();
            health.Died += OnPlayerDied;
            player.Initialize(school.PlayerSpawn, school.PlayerYaw);
            health.ResetHealth(HellTuning.Current.EasyHp);
            weapon = playerObject.AddComponent<HellWeaponController>();
            weapon.Initialize(player, school);
            cameraShake = playerObject.AddComponent<HellCombatCameraShake>();
            cameraShake.Initialize(player, weapon, health);
            killFx = gameObject.AddComponent<HellKillBurstFx>();
            killFx.Initialize(player.View);
            practice = gameObject.AddComponent<HellPracticeRange>();
            practice.Initialize(school, player);
            rushers = gameObject.AddComponent<HellRusherTrial>();
            rushers.Initialize(school, navigation, player, health);
            enemyProjectiles = gameObject.AddComponent<HellEnemyProjectileField>();
            enemyProjectiles.Initialize(school, health);
            rangedTrial = gameObject.AddComponent<HellRangedEnemyTrial>();
            rangedTrial.Initialize(school, navigation, player, health, enemyProjectiles);
            run = gameObject.AddComponent<HellRunDirector>();
            run.Initialize(school, navigation, player, health, weapon, dash,
                           enemyProjectiles, practice, rushers, rangedTrial);
            run.Finished += OnRunFinished;
            training = gameObject.AddComponent<HellTrainingArena>();
            miniMap = gameObject.AddComponent<HellMiniMap>();
            miniMap.Initialize(school, player, health);
            revolverView = gameObject.AddComponent<HellRevolverView>();
            revolverView.Bind(weapon);
            gameObject.AddComponent<HellPrototypeHud>().Bind(
                health, () => seed, () => school != null ? school.Size : DefaultMapSize,
                () => dead, weapon, practice, rushers, rangedTrial,
                enemyProjectiles, dash, run, miniMap);
            tunePanel = gameObject.AddComponent<HellTunePanel>();
            tunePanel.Initialize(this);
            diagnostics = gameObject.AddComponent<HellRunDiagnostics>();
            diagnostics.Initialize(() => school, () => navigation,
                                   player, health, weapon, dash, run, miniMap);
            // Real entry flow: title appears first; there is no live gameplay
            // until a difficulty is selected and its formal run is initialized.
            menu = gameObject.AddComponent<HellGameMenu>();
            menu.Initialize(this, run, tunePanel);
            SilenceForTitle();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if(geometry?.Dynamic!=null && player!=null)
            {
                bool formal=run!=null && run.IsRunning && !school.IsTraining && HellGameFlow.IsPlaying && !HellTunePanel.IsOpen;
                bool calm=formal && run.BossesAlive==0 && run.AliveCount<=2 &&
                    (enemyProjectiles==null || enemyProjectiles.ActiveCount<4 && enemyProjectiles.ActiveBossBeamCount==0);
                if(Mouse.current!=null && Mouse.current.leftButton.isPressed)calm=false;
                geometry.Dynamic.Tick(formal?Time.deltaTime:0,calm,player.View.transform.position,player.View.transform.forward);
            }
            if (HasRealtimeShadowRun && player != null)
                geometry?.TickRealtimeShadows(player.transform.position, Time.deltaTime, RealtimeShadowMode, player.View != null ? player.View.transform.forward : player.transform.forward);
            Keyboard keyboard = Keyboard.current;
            if (!HellGameFlow.IsPlaying || Time.frameCount <= suppressHotkeysFrame ||
                HellTunePanel.IsOpen || keyboard == null || school == null) return;
            if (training != null && training.Active)
            {
                if(keyboard.rKey.wasPressedThisFrame)
                    StartTrainingMode(training.Difficulty);
                else if(keyboard.tKey.wasPressedThisFrame)
                    StartTrainingMode(training.Difficulty,true);
                // F7-F9 cannot accidentally start a formal run on the
                // deliberately hand-shaped training map.
                return;
            }
            if (keyboard.rKey.wasPressedThisFrame) Restart(false);
            else if (keyboard.tKey.wasPressedThisFrame) Restart(true);
            else if (keyboard.f7Key.wasPressedThisFrame) StartFullRun(HellRunDifficulty.Easy);
            else if (keyboard.f8Key.wasPressedThisFrame) StartFullRun(HellRunDifficulty.Normal);
            else if (keyboard.f9Key.wasPressedThisFrame) StartFullRun(HellRunDifficulty.Hard);
        }

        private void ActivateSchoolAnomalies()
        {
            if(school==null || school.IsTraining)return;
            geometry?.Decorations?.SetAnomalous(true);
            geometry?.Dynamic?.Reset();
        }

        private void StartFullRun(HellRunDifficulty mode)
        {
            if (run == null) return;
            if (killFx != null) killFx.Clear();
            if (cameraShake != null) cameraShake.ResetForRun();
            dead = false;
            run.StartRun(mode);
            ActivateSchoolAnomalies();
            // A formal run begins a new exploration record from spawn even
            // when the debug playground used this exact generated map.
            if (miniMap != null) miniMap.ResetForRun(school, true);
        }

        /// <summary>F3 APPLY / SAME or APPLY / NEW.
        /// Title and pause remain in their current screen state after Apply.</summary>
        public void ApplyTuning(bool sameSeed, uint? specifiedSeed)
        {
            if (training != null && training.Active)
            {
                StartTrainingMode(training.Difficulty,sameSeed,specifiedSeed);
                return;
            }
            Restart(sameSeed, specifiedSeed);
            if (HellGameFlow.IsTitle) SilenceForTitle();
        }

        /// <summary>Restart a comparable session; never mix old attacks with a new coordinate mapping.</summary>
        public void ApplyProportionTest(HellProportionMode mode)
        {
            if (school==null || player==null) return;
            var oldMode=HellRuntimeProportions.Mode;
            var position=player.transform.position;
            float yaw=player.transform.eulerAngles.y;
            float pitch=player.View!=null ? -Mathf.DeltaAngle(0,player.View.transform.localEulerAngles.x) : 0;
            proportionTestPosition=position;
            proportionTestYaw=yaw;
            proportionTestPitch=pitch;
            // Clear old damage triggers immediately, before deferred actor destruction.
            foreach (var hit in FindObjectsByType<HellHitbox>(FindObjectsSortMode.None))
            {
                var collider=hit.GetComponent<Collider>();
                if (collider!=null) collider.enabled=false;
            }
            HellRuntimeProportions.Select(mode);
            try { ApplyTuning(true,seed); }
            catch
            {
                HellRuntimeProportions.Select(oldMode);
                ApplyTuning(true,seed);
                throw;
            }
            finally { proportionTestPosition=null; }
            if (cameraShake!=null) cameraShake.ResetForRun();
            if (HellGameFlow.IsTitle) SilenceForTitle();
            suppressHotkeysFrame=Time.frameCount;
        }

        private void ResetPlayerForMap()
        {
            if (proportionTestPosition.HasValue)
                player.RestoreProportionTestPose(proportionTestPosition.Value,proportionTestYaw,proportionTestPitch);
            else
                player.ResetAt(school.PlayerSpawn,school.PlayerYaw);
        }

        private void OnGUI()
        {
            if (!Application.isPlaying) return;
            if(GUI.Button(new Rect(8,Screen.height-82,400,23),"DECOR "+HellSchoolDecorations.Mode+" ("+(geometry?.Decorations?.Count??0)+") | SAME SEED: RESET BATTLE")){
                HellSchoolDecorations.Mode=HellSchoolDecorations.Mode==HellSchoolDecorationMode.Off?HellSchoolDecorationMode.OrderedWallOnly:HellSchoolDecorations.Mode==HellSchoolDecorationMode.OrderedWallOnly?HellSchoolDecorationMode.LegacyWallOnly:HellSchoolDecorationMode.Off;
                ApplyProportionTest(HellRuntimeProportions.Mode);
            }
            var profile=HellRuntimeProportions.Profile;
            var box=new Rect(Mathf.Max(8,Screen.width-356),Screen.height-28,348,23);
            GUI.Box(box,"SCALE TEST "+HellRuntimeProportions.Mode+
                " | H "+profile.WallHeight.ToString("0.00")+
                " | V "+(profile.CharacterScale*100).ToString("0")+
                "% | E "+profile.EyeHeight.ToString("0.00")+" | F3");
        }

        /// <summary>Start a complete fresh battle from title, result or pause.
        /// Clear old formal state BEFORE map reset to avoid double-spawning.</summary>
        public void StartMenuRun(HellRunDifficulty difficulty, bool sameSeed = false)
        {
            if (run == null) return;
            // Results R/T is also a legacy in-game restart shortcut. Prevent
            // its key-down from starting a second new run in this same frame.
            suppressHotkeysFrame = Time.frameCount;
            run.Clear();
            Restart(sameSeed);
            StartFullRun(difficulty);
            if (run.IsRunning)
                menu.EnterGame(false);
            else
                ReturnToTitle();
        }

        /// <summary>Preserve F4/F5/F6 tooling as an explicit title option,
        /// not the default gameplay entry state.</summary>
        public void StartTrainingMode(HellRunDifficulty difficulty,
                                      bool sameSeed = false,
                                      uint? specifiedSeed = null)
        {
            if (run == null || training == null) return;
            suppressHotkeysFrame = Time.frameCount;
            run.Clear();
            Restart(sameSeed,specifiedSeed,true);
            if (navigation == null || !navigation.IsReady)
            {
                Debug.LogError("HELL Training: four-room NavMesh not ready.");
                ReturnToTitle();
                return;
            }
            HellRunProfile profile = HellTuning.TuneProfile(
                difficulty == HellRunDifficulty.Hard ? HellRunProfile.Hard :
                difficulty == HellRunDifficulty.Normal ? HellRunProfile.Normal :
                HellRunProfile.Easy);
            ResetPlayerForMap();
            health.ResetHealth(profile.PlayerHp);
            dash.Configure(profile);
            dash.ResetForRun();
            weapon.Configure(profile);
            player.SetAlive(true);
            weapon.SetActive(true);
            training.StartTraining(school,navigation,player,health,
                                   enemyProjectiles,profile);
            if (menu != null) menu.EnterGame(true,true);
        }

        public void StartTestRange(bool sameSeed = false)
        {
            if (run == null) return;
            suppressHotkeysFrame = Time.frameCount;
            run.Clear();
            Restart(sameSeed);
            // Restart deliberately silences the player while on Title.
            // Reactivate the debug player explicitly before entering Play.
            if (player != null) player.SetAlive(true);
            if (weapon != null) weapon.SetActive(true);
            if (menu != null) menu.EnterGame(true);
        }

        public void ReturnToTitle()
        {
            if (training != null) training.Clear();
            if (run != null) run.Clear();
            if (practice != null) practice.Clear();
            if (rushers != null) rushers.Clear();
            if (rangedTrial != null) rangedTrial.Clear();
            if (enemyProjectiles != null) enemyProjectiles.Clear();
            if (killFx != null) killFx.Clear();
            if (cameraShake != null) cameraShake.ResetForRun();
            if (player != null && school != null)
                ResetPlayerForMap();
            if (miniMap != null && school != null) miniMap.ResetForRun(school);
            SilenceForTitle();
            dead = false;
            if (menu != null) menu.EnterTitle();
        }

        private void SilenceForTitle()
        {
            geometry?.StopRealtimeShadows();
            geometry?.StopShadowPilot();
            geometry?.Decorations?.SetAnomalous(false);
            geometry?.Dynamic?.Reset();
            if (player != null) player.SetAlive(false);
            if (weapon != null) weapon.SetActive(false);
            if (dash != null) dash.Stop();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Restart(bool sameSeed, uint? specifiedSeed = null,
                             bool trainingMap = false)
        {
            uint nextSeed = sameSeed ? (specifiedSeed ?? seed) : NewSeed();
            bool wasFormalRun = run != null && run.HasStarted;
            HellRunDifficulty formalDifficulty = wasFormalRun
                ? run.Profile.Difficulty : HellRunDifficulty.Easy;
            // Deactivate before deferred destruction: old wall colliders must not
            // interfere with the new run or the CharacterController teleport.
            if (practice != null) practice.Clear();
            if (rushers != null) rushers.Clear();
            if (rangedTrial != null) rangedTrial.Clear();
            if (training != null) training.Clear();
            if (run != null) run.Clear();
            if (enemyProjectiles != null) enemyProjectiles.Clear();
            if (killFx != null) killFx.Clear();
            if (cameraShake != null) cameraShake.ResetForRun();
            if (navigation != null) navigation.Release();
            if (geometry != null) geometry.Release();

            seed = nextSeed;
            school = trainingMap ? HellMapGenerator.BuildTraining(seed) :
                HellMapGenerator.Build(HellTuning.Current.MapSize, seed);
            geometry = HellSchoolGeometry.Create(school);
            navigation = HellRuntimeNavigation.Build(school);
            ResetPlayerForMap();
            health.ResetHealth(HellTuning.Current.EasyHp);
            if (dash != null) dash.ResetForRun();
            if (weapon != null) weapon.ResetForRun(school);
            if (practice != null) practice.ResetForRun(school);
            if (rushers != null) rushers.ResetForRun(school, navigation);
            if (enemyProjectiles != null) enemyProjectiles.ResetForRun(school);
            if (rangedTrial != null) rangedTrial.ResetForRun(school, navigation);
            if (miniMap != null) miniMap.ResetForRun(school, wasFormalRun && !trainingMap);
            if (run != null)
            {
                // Critical: director's previous map/NavMesh was released above.
                // ResetForMap replaces those references before re-queuing.
                run.ResetForMap(school, navigation);
                if (wasFormalRun) {run.StartRun(formalDifficulty);ActivateSchoolAnomalies();}
            }
            if (revolverView != null) revolverView.ResetView();
            if (cameraShake != null) cameraShake.ResetForRun();
            dead = false;
            if (HellGameFlow.IsTitle) SilenceForTitle();
        }

        private void OnRunFinished(bool won)
        {
            geometry?.StopRealtimeShadows();
            geometry?.StopShadowPilot();
            geometry?.Dynamic?.Reset();
            // HTML finish() freezes player control for BOTH win and loss.
            if (won && player != null) player.SetAlive(false);
            if (won && cameraShake != null) cameraShake.ResetForRun();
            if (menu != null) menu.ShowResults();
        }

        private void OnPlayerDied()
        {
            if (dead) return;
            dead = true;
            player.SetAlive(false);
            if (weapon != null) weapon.SetActive(false);
            if (dash != null) dash.Stop();
            if (run != null && run.IsRunning) run.Finish(false);
            else if (menu != null) menu.ShowResults(); // F4/F5/F6 test-range death.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static uint NewSeed()
        {
            return BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
        }

        private void OnDestroy()
        {
            if (training != null) training.Clear();
            if (health != null) health.Died -= OnPlayerDied;
            if (run != null)
            {
                run.Finished -= OnRunFinished;
                run.Clear();
            }
            if (rangedTrial != null) rangedTrial.Clear();
            if (enemyProjectiles != null) enemyProjectiles.Clear();
            if (rushers != null) rushers.Clear();
            if (navigation != null) navigation.Release();
            if (geometry != null) geometry.Release();
        }
    }
}

