using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Debug-only stationary damage receiver. NOT an EnemyBrain, does not count
    /// toward ENEMIES, does not spawn automatically and carries no combat AI.
    /// This lets us test both hitscan and the future enemy-health hitbox contract.
    /// </summary>
    public sealed class HellPracticeTarget : MonoBehaviour, IHellDamageReceiver
    {
        public const float StartingHp = 134f; // 105 Rusher base * Easy 1.28 (rounded)
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Renderer> renderers = new List<Renderer>();
        private float hitFlash;
        public float Hp { get; private set; }
        public bool Alive => Hp > 0;

        public void Initialize()
        {
            Hp = StartingHp;
            MakePart("Rusher dummy body", new Vector3(0, .36f, 0),
                     new Vector3(.46f, .72f, .24f),
                     new Color32(145, 42, 53, 255), false);
            MakePart("Rusher dummy head", new Vector3(0, .86f, 0),
                     new Vector3(.34f, .27f, .25f),
                     new Color32(198, 177, 157, 255), true);
        }

        private void MakePart(string partName, Vector3 position, Vector3 scale,
                              Color color, bool head)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = partName;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            Material mat = new Material(shader);
            mat.name = "DebugPractice_" + (head ? "Head" : "Body");
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            materials.Add(mat);

            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderers.Add(renderer);
            var collider = part.GetComponent<BoxCollider>();
            collider.isTrigger = true; // Never block player movement.
            part.AddComponent<HellHitbox>().Initialize(this, head);
        }

        public void ReceiveDamage(float amount, bool headshot, Vector3 point)
        {
            if (!Alive) return;
            Hp = Mathf.Max(0, Hp - amount);
            HellCombatAudio.Play(HellSfx.Hit);
            hitFlash = .12f;
            if (!Alive)
            {
                HellCombatAudio.Play(HellSfx.Kill);
                // Immediate deactivation ensures the next hitscan cannot hit a
                // dead target within Unity's deferred Destroy lifecycle.
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (hitFlash <= 0) return;
            hitFlash -= Time.deltaTime;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null) continue;
                Material material = renderer.sharedMaterial;
                Color color = hitFlash > 0
                    ? new Color(.95f, .91f, .79f)
                    : (renderer.gameObject.name.Contains("head")
                        ? new Color32(198, 177, 157, 255)
                        : new Color32(145, 42, 53, 255));
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in materials)
                if (material != null) Destroy(material);
        }
    }
}
