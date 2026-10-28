using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Zero-manual-setup Phase 1-2 entry point. Runs on the existing SampleScene
    /// without changing its serialized YAML or the project's RenderPipeline assets.
    /// </summary>
    public sealed class HellGameBootstrap : MonoBehaviour
    {
        private const int DefaultMapSize = 50;
        private const int EasyHp = 220;

        private HellMapGenerator school;
        private HellSchoolGeometry geometry;
        private HellPlayerMotor player;
        private HellPlayerHealth health;
        private uint seed;
        private bool dead;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            // The repository currently contains one sample scene. Keep the bootstrap
            // scoped so other future Unity scenes are not unexpectedly modified.
            if (SceneManager.GetActiveScene().name != "SampleScene") return;
            if (FindFirstObjectByType<HellGameBootstrap>() != null) return;
            new GameObject("HELL - Phase 1+2 Bootstrap").AddComponent<HellGameBootstrap>();
        }

        private void Start()
        {
            // Replace only the template's running camera; leave it in the scene
            // for future hand-authoring. No original project assets are deleted.
            foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                camera.gameObject.SetActive(false);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(10, 11, 13, 255);
            RenderSettings.fogStartDistance = 9f;
            RenderSettings.fogEndDistance = 36f;

            seed = NewSeed();
            school = HellMapGenerator.Build(DefaultMapSize, seed);
            geometry = HellSchoolGeometry.Create(school);

            GameObject playerObject = new GameObject("Player");
            player = playerObject.AddComponent<HellPlayerMotor>();
            health = playerObject.AddComponent<HellPlayerHealth>();
            health.Died += OnPlayerDied;
            player.Initialize(school.PlayerSpawn, school.PlayerYaw);
            health.ResetHealth(EasyHp);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || school == null) return;
            if (keyboard.rKey.wasPressedThisFrame) Restart(false);
            if (keyboard.tKey.wasPressedThisFrame) Restart(true);
        }

        private void Restart(bool sameSeed)
        {
            uint nextSeed = sameSeed ? seed : NewSeed();
            // Deactivate before deferred destruction: old wall colliders must not
            // interfere with the new run or the CharacterController teleport.
            if (geometry != null) geometry.Release();

            seed = nextSeed;
            school = HellMapGenerator.Build(DefaultMapSize, seed);
            geometry = HellSchoolGeometry.Create(school);
            player.ResetAt(school.PlayerSpawn, school.PlayerYaw);
            health.ResetHealth(EasyHp);
            dead = false;
        }

        private void OnPlayerDied()
        {
            if (dead) return;
            dead = true;
            player.SetAlive(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static uint NewSeed()
        {
            return BitConverter.ToUInt32(Guid.NewGuid().ToByteArray(), 0);
        }

        private void OnGUI()
        {
            if (school == null || health == null) return;

            GUIStyle text = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color32(225, 221, 211, 255) }
            };
            GUIStyle small = new GUIStyle(text) { fontSize = 11 };
            small.normal.textColor = new Color32(173, 155, 143, 255);

            Color before = GUI.color;
            GUI.color = new Color(0.025f, .027f, .03f, .9f);
            GUI.Box(new Rect(11, 11, 330, 92), GUIContent.none);
            GUI.color = before;
            GUI.Label(new Rect(20, 17, 310, 22), "EASY    HP " +
                      Mathf.CeilToInt(health.CurrentHp) + " / " + Mathf.CeilToInt(health.MaxHp), text);

            float ratio = Mathf.Clamp01(health.CurrentHp / health.MaxHp);
            GUI.color = new Color(.18f, .10f, .11f);
            GUI.DrawTexture(new Rect(20, 44, 300, 11), Texture2D.whiteTexture);
            GUI.color = new Color(.73f, .17f, .21f);
            GUI.DrawTexture(new Rect(20, 44, 300 * ratio, 11), Texture2D.whiteTexture);
            GUI.color = before;

            GUI.Label(new Rect(20, 61, 313, 18), "SEED " + seed +
                      "    MAP " + school.Size + " x " + school.Size, small);
            GUI.Label(new Rect(20, 80, 310, 18), "PHASE 1+2  /  NO ENEMIES OR WEAPONS YET", small);

            const string help = "CLICK  Lock Mouse    ESC  Unlock    WASD  Move    R  New Layout    T  Same Seed";
            GUI.Label(new Rect(16, Screen.height - 30, Screen.width - 32, 24), help, small);

            if (!dead)
            {
                GUIStyle crosshair = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 19 };
                crosshair.normal.textColor = Color.white;
                GUI.Label(new Rect(Screen.width / 2f - 16, Screen.height / 2f - 16, 32, 32), "+", crosshair);
            }
            else
            {
                GUI.color = new Color(.05f, .01f, .02f, .93f);
                GUI.Box(new Rect(Screen.width / 2f - 200, Screen.height / 2f - 60, 400, 120),
                        GUIContent.none);
                GUI.color = before;
                GUIStyle center = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontSize = 22 };
                center.normal.textColor = new Color32(181, 53, 62, 255);
                GUI.Label(new Rect(Screen.width / 2f - 180, Screen.height / 2f - 45, 360, 35),
                          "CONSUMED", center);
                center.fontSize = 13;
                GUI.Label(new Rect(Screen.width / 2f - 180, Screen.height / 2f + 9, 360, 25),
                          "R = NEW SCHOOL    T = SAME SEED", center);
            }
        }

        private void OnDestroy()
        {
            if (health != null) health.Died -= OnPlayerDied;
            if (geometry != null) geometry.Release();
        }
    }
}
