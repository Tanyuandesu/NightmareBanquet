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
        private sealed class Shot
        {
            public Vector3 Position, Velocity;
            public float Radius, Damage, Life;
            public GameObject View;
            public HellShotKind Kind;
        }
        public enum HellShotKind { Orb, Rail, Warden }
        private readonly List<Shot> shots = new List<Shot>();
        private HellMapGenerator map;
        private HellPlayerHealth player;
        private Transform playerTransform;
        private readonly Material[] materials = new Material[3];
        public int ActiveCount => shots.Count;

        public void Initialize(HellMapGenerator world, HellPlayerHealth hp)
        {
            map = world;
            player = hp;
            playerTransform = hp.transform;
            if (materials[0] == null)
            {
                materials[0] = MakeMaterial("HTML Orb", new Color32(101, 182, 198, 255));
                materials[1] = MakeMaterial("HTML Rail", new Color32(239, 61, 75, 255));
                materials[2] = MakeMaterial("HTML Warden Volley", new Color32(208, 155, 85, 255));
            }
        }

        private static Material MakeMaterial(string label, Color tint)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader) { name = label };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            return mat;
        }

        public void Fire(Vector3 from, Vector3 flatDirection, float speed, float damage,
                         HellShotKind kind)
        {
            if (map == null || player == null || player.IsDead) return;
            flatDirection.y = 0;
            if (flatDirection.sqrMagnitude < .00001f) return;
            Vector3 direction = flatDirection.normalized;
            bool rail = kind == HellShotKind.Rail;
            float radius = rail ? .075f : kind == HellShotKind.Warden ? .14f : .11f;
            Vector3 position = from + direction * .38f;
            position.y = 0;

            var shot = new Shot
            {
                Position = position, Velocity = direction * speed,
                Damage = damage, Radius = radius, Life = rail ? 1.65f : 6f,
                Kind = kind
            };
            shot.View = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shot.View.name = "HTML " + kind + " (visual only)";
            shot.View.transform.SetParent(transform, false);
            shot.View.GetComponent<Renderer>().sharedMaterial = materials[(int)kind];
            Collider collider = shot.View.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            shot.View.transform.localScale = rail
                ? new Vector3(.10f, .10f, 1.20f)
                : Vector3.one * (radius * 1.8f);
            shot.View.transform.rotation = Quaternion.LookRotation(direction);
            shot.View.transform.position = new Vector3(position.x, .50f, position.z) -
                (rail ? direction * .55f : Vector3.zero);
            shots.Add(shot);
        }

        private void Update()
        {
            if (map == null || player == null || playerTransform == null) return;
            if (player.IsDead) { Clear(); return; }
            float dt = Time.deltaTime;
            // Never mutate this collection from an enemy/game-death callback.
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                Shot shot = shots[i];
                shot.Life -= dt;
                bool remove = shot.Life <= 0;
                if (!remove)
                {
                    float distance = shot.Velocity.magnitude * dt;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(distance / .07f));
                    Vector3 step = shot.Velocity * (dt / steps);
                    for (int j = 0; j < steps; j++)
                    {
                        Vector3 candidate = shot.Position + step;
                        if (map.IsWall(Mathf.FloorToInt(candidate.x),
                                       Mathf.FloorToInt(-candidate.z)))
                        { remove = true; break; }

                        shot.Position = candidate;
                        Vector3 playerOffset = playerTransform.position - candidate;
                        playerOffset.y = 0;
                        if (playerOffset.magnitude < HellWorldScale.PlayerColliderRadius + shot.Radius)
                        {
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
                    Vector3 direction = shot.Velocity.normalized;
                    shot.View.transform.position = new Vector3(shot.Position.x, .50f, shot.Position.z) -
                        (shot.Kind == HellShotKind.Rail ? direction * .55f : Vector3.zero);
                }
            }
        }

        private static void DestroyVisual(Shot shot)
        {
            if (shot.View != null)
            {
                shot.View.SetActive(false);
                Object.Destroy(shot.View);
                shot.View = null;
            }
        }

        public void Clear()
        {
            foreach (Shot shot in shots) DestroyVisual(shot);
            shots.Clear();
        }

        public void ResetForRun(HellMapGenerator world)
        {
            Clear();
            map = world;
        }

        private void OnDestroy()
        {
            Clear();
            foreach (Material mat in materials)
                if (mat != null) Destroy(mat);
        }
    }
}
