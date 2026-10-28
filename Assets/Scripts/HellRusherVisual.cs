using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Disposable, unlit temporary rusher graphics, head/body hitbox triggers,
    /// damage flash, regeneration tint and windup warning. Later replace with
    /// 8-direction pixel sprites without changing EnemyHealth or EnemyBrain.
    /// </summary>
    public sealed class HellRusherVisual : MonoBehaviour
    {
        private HellEnemyHealth health;
        private HellRusherCombat combat;
        private Transform lookTarget;
        private Transform rotatingBody;
        private GameObject warning;
        private Material shirt;
        private Material skin;
        private Material warningMaterial;
        private Material dark;
        private Material accent;

        public void Initialize(HellEnemyHealth hp, HellRusherCombat melee, Transform target)
        {
            health = hp;
            combat = melee;
            lookTarget = target;

            var pivot = new GameObject("Temporary pixel enemy sprite pivot");
            pivot.transform.SetParent(transform, false);
            rotatingBody = pivot.transform;
            shirt = MaterialFor("Rusher uniform", new Color32(159, 48, 56, 255));
            skin = MaterialFor("Rusher face", new Color32(186, 160, 141, 255));
            dark = MaterialFor("Rusher trousers", new Color32(26, 24, 28, 255));
            accent = MaterialFor("Rusher trim", new Color32(216, 89, 95, 255));
            warningMaterial = MaterialFor("Melee warning", new Color32(255, 196, 70, 255));

            Part("Torso", new Vector3(0, .46f, 0), new Vector3(.47f, .40f, .13f), shirt, false);
            Part("Head", new Vector3(0, .78f, 0), new Vector3(.30f, .22f, .15f), skin, true);
            Part("Hat", new Vector3(0, .92f, 0), new Vector3(.40f, .07f, .16f), dark, false, false);
            Part("Left leg", new Vector3(-.12f, .17f, 0), new Vector3(.15f, .32f, .13f), dark, false, false);
            Part("Right leg", new Vector3(.12f, .17f, 0), new Vector3(.15f, .32f, .13f), dark, false, false);
            Part("Uniform stripe", new Vector3(0, .45f, -.073f), new Vector3(.10f, .27f, .02f), accent, false, false);

            warning = GameObject.CreatePrimitive(PrimitiveType.Cube);
            warning.name = "Strike warning (visual only)";
            warning.transform.SetParent(rotatingBody, false);
            warning.transform.localPosition = new Vector3(0, 1.12f, 0);
            warning.transform.localScale = new Vector3(.44f, .10f, .10f);
            warning.GetComponent<MeshRenderer>().sharedMaterial = warningMaterial;
            Destroy(warning.GetComponent<Collider>());
            warning.SetActive(false);
        }

        private void Part(string name, Vector3 pos, Vector3 size, Material mat,
                          bool head, bool canHit = true)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(rotatingBody, false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var collider = obj.GetComponent<BoxCollider>();
            if (!canHit)
            {
                collider.enabled = false;
                Destroy(collider);
                return;
            }
            collider.isTrigger = true;
            obj.AddComponent<HellHitbox>().Initialize(health, head);
        }

        private static Material MaterialFor(string name, Color tint)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            return material;
        }

        private static void Tint(Material material, Color color)
        {
            if (material == null) return;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        private void LateUpdate()
        {
            if (lookTarget != null && rotatingBody != null)
            {
                Vector3 direction = lookTarget.position - transform.position;
                direction.y = 0;
                if (direction.sqrMagnitude > .01f)
                    rotatingBody.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
            if (health == null) return;
            if (health.HitFlash > 0) Tint(shirt, new Color32(239, 229, 217, 255));
            else if (health.RegenFlash > 0) Tint(shirt, new Color32(130, 155, 120, 255));
            else Tint(shirt, new Color32(159, 48, 56, 255));
            if (warning != null)
            {
                warning.SetActive(combat != null && combat.WindingUp);
                if (warning.activeSelf)
                    warning.transform.localScale = new Vector3(
                        .2f + combat.WarningProgress * .4f, .10f, .10f);
            }
        }

        public void DisableHitboxes()
        {
            if (rotatingBody == null) return;
            foreach (Collider collider in rotatingBody.GetComponentsInChildren<Collider>())
                collider.enabled = false;
        }

        private void OnDestroy()
        {
            if (shirt != null) Destroy(shirt);
            if (skin != null) Destroy(skin);
            if (dark != null) Destroy(dark);
            if (accent != null) Destroy(accent);
            if (warningMaterial != null) Destroy(warningMaterial);
        }
    }
}
