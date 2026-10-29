using System.Collections.Generic;
using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Phase 4 temporary humanoid Rusher. Slim, school-uniform silhouette made
    /// from unlit primitives; no imported meshes or textures needed.
    ///
    /// IMPORTANT: visible anatomy is NOT the gameplay hitbox. The original
    /// v7.4 Phase-4 head/body trigger sizes and positions are preserved below.
    /// Replace this presentation with 8-direction sprites later without touching
    /// EnemyHealth, EnemyBrain, attack reach, or navigation radius.
    /// </summary>
    public sealed class HellRusherVisual : MonoBehaviour
    {
        private readonly List<Material> ownedMaterials = new List<Material>();

        private HellEnemyHealth health;
        private HellRusherCombat combat;
        private Transform lookTarget;
        private Transform rotatingBody;

        private Transform leftArm;
        private Transform rightArm;
        private Transform leftLeg;
        private Transform rightLeg;
        private GameObject warning;

        private Material jacket;
        private Material skin;
        private Material warningMaterial;
        private Vector3 lastPosition;
        private float stridePhase;

        public void Initialize(HellEnemyHealth hp, HellRusherCombat melee, Transform target)
        {
            health = hp;
            combat = melee;
            lookTarget = target;
            lastPosition = transform.position;

            var pivot = new GameObject("Rusher - temporary humanoid visuals");
            pivot.transform.SetParent(transform, false);
            rotatingBody = pivot.transform;

            // Slightly worn school uniform. All materials are Unlit so they
            // remain identifiable in the dark school regardless of lighting.
            jacket = MaterialFor("Worn red uniform", new Color32(148, 43, 54, 255));
            Material lapel = MaterialFor("Uniform collar", new Color32(93, 32, 41, 255));
            Material trim = MaterialFor("Uniform accents", new Color32(197, 82, 86, 255));
            Material trousers = MaterialFor("Dark trousers", new Color32(34, 32, 37, 255));
            Material boots = MaterialFor("Old boots", new Color32(22, 23, 27, 255));
            Material hair = MaterialFor("Dark hair and cap", new Color32(28, 25, 30, 255));
            Material eye = MaterialFor("Shadowed eyes", new Color32(47, 28, 31, 255));
            skin = MaterialFor("Pale skin", new Color32(188, 165, 149, 255));
            warningMaterial = MaterialFor("Strike warning", new Color32(255, 196, 70, 255));

            // Human proportions within one grid cell of height:
            // shoulders ~0.34 wide, jacket 0.30, waist 0.23, two separate
            // long legs, small head and thin articulated arms.
            // +Z is the front face because the pivot looks toward the player.
            VisualPart("Neck", rotatingBody, new Vector3(0f, .685f, 0f),
                       new Vector3(.075f, .065f, .065f), skin);
            VisualPart("Torso - tapered jacket", rotatingBody, new Vector3(0f, .503f, 0f),
                       new Vector3(.30f, .29f, .082f), jacket);
            VisualPart("Shoulders", rotatingBody, new Vector3(0f, .633f, 0f),
                       new Vector3(.34f, .077f, .089f), jacket);
            VisualPart("Waist", rotatingBody, new Vector3(0f, .360f, 0f),
                       new Vector3(.225f, .075f, .076f), jacket);
            VisualPart("Hips", rotatingBody, new Vector3(0f, .311f, 0f),
                       new Vector3(.238f, .082f, .081f), trousers);

            // Visible details on the FRONT of the narrow uniform jacket.
            VisualPart("Left lapel", rotatingBody, new Vector3(-.070f, .575f, .048f),
                       new Vector3(.062f, .125f, .015f), lapel);
            VisualPart("Right lapel", rotatingBody, new Vector3(.070f, .575f, .048f),
                       new Vector3(.062f, .125f, .015f), lapel);
            VisualPart("Tie", rotatingBody, new Vector3(0f, .521f, .053f),
                       new Vector3(.032f, .156f, .015f), trim);
            VisualPart("Belt", rotatingBody, new Vector3(0f, .351f, .046f),
                       new Vector3(.234f, .023f, .016f), lapel);

            // Slightly elongated head, exposed face, dark hair/hat.
            VisualPart("Face", rotatingBody, new Vector3(0f, .790f, 0f),
                       new Vector3(.174f, .187f, .082f), skin);
            VisualPart("Hair", rotatingBody, new Vector3(0f, .891f, .000f),
                       new Vector3(.196f, .067f, .089f), hair);
            VisualPart("Cap crown", rotatingBody, new Vector3(0f, .927f, 0f),
                       new Vector3(.213f, .034f, .097f), hair);
            VisualPart("Cap brim", rotatingBody, new Vector3(0f, .899f, .061f),
                       new Vector3(.237f, .018f, .080f), hair);
            VisualPart("Left eye", rotatingBody, new Vector3(-.042f, .802f, .046f),
                       new Vector3(.028f, .015f, .007f), eye);
            VisualPart("Right eye", rotatingBody, new Vector3(.042f, .802f, .046f),
                       new Vector3(.028f, .015f, .007f), eye);

            // Separate articulated limbs give a human silhouette instead of a
            // wide rectangular block. Animated joints are purely visual.
            leftArm = Joint("Left shoulder", new Vector3(-.198f, .622f, 0f));
            rightArm = Joint("Right shoulder", new Vector3(.198f, .622f, 0f));
            Arm(leftArm, jacket, trim, skin);
            Arm(rightArm, jacket, trim, skin);

            leftLeg = Joint("Left hip", new Vector3(-.080f, .295f, 0f));
            rightLeg = Joint("Right hip", new Vector3(.080f, .295f, 0f));
            Leg(leftLeg, trousers, boots);
            Leg(rightLeg, trousers, boots);

            // Preserve the original Phase-4 gameplay hitboxes EXACTLY.
            // They are deliberately invisible and do not follow limb sway.
            HitArea("Body hitbox (original .47 x .40 x .13)",
                    new Vector3(0f, .46f, 0f), new Vector3(.47f, .40f, .13f), false);
            HitArea("Head hitbox (original .30 x .22 x .15)",
                    new Vector3(0f, .78f, 0f), new Vector3(.30f, .22f, .15f), true);

            warning = VisualPart("Strike warning (visual only)", rotatingBody,
                new Vector3(0f, .974f, 0f), new Vector3(.34f, .030f, .06f),
                warningMaterial);
            warning.SetActive(false);
        }

        private Transform Joint(string name, Vector3 position)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(rotatingBody, false);
            obj.transform.localPosition = position;
            return obj.transform;
        }

        private void Arm(Transform joint, Material sleeve, Material cuff, Material hand)
        {
            VisualPart("Upper arm", joint, new Vector3(0f, -.088f, 0f),
                       new Vector3(.085f, .191f, .070f), sleeve);
            VisualPart("Lower arm", joint, new Vector3(0f, -.241f, 0f),
                       new Vector3(.072f, .147f, .068f), sleeve);
            VisualPart("Cuff", joint, new Vector3(0f, -.309f, 0f),
                       new Vector3(.074f, .031f, .071f), cuff);
            VisualPart("Hand", joint, new Vector3(0f, -.349f, 0f),
                       new Vector3(.062f, .073f, .060f), hand);
        }

        private void Leg(Transform joint, Material trouser, Material shoe)
        {
            VisualPart("Thigh", joint, new Vector3(0f, -.078f, 0f),
                       new Vector3(.090f, .173f, .075f), trouser);
            VisualPart("Shin", joint, new Vector3(0f, -.219f, 0f),
                       new Vector3(.075f, .144f, .067f), trouser);
            VisualPart("Shoe", joint, new Vector3(0f, -.285f, .030f),
                       new Vector3(.093f, .048f, .127f), shoe);
        }

        private GameObject VisualPart(string name, Transform parent,
                                      Vector3 localPosition, Vector3 localScale,
                                      Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localScale = localScale;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;

            // Visual meshes must never block shots or player movement. Their
            // default primitive colliders would otherwise intercept hitscans.
            Collider collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            return obj;
        }

        private void HitArea(string name, Vector3 center, Vector3 size, bool head)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(rotatingBody, false);
            obj.transform.localPosition = center;
            var collider = obj.AddComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = true;
            obj.AddComponent<HellHitbox>().Initialize(health, head);
        }

        private Material MaterialFor(string name, Color tint)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_Color")) material.SetColor("_Color", tint);
            ownedMaterials.Add(material);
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
            if (rotatingBody == null) return;
            if (lookTarget != null)
            {
                Vector3 direction = lookTarget.position - transform.position;
                direction.y = 0;
                if (direction.sqrMagnitude > .01f)
                    rotatingBody.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }

            // Walking animation is display-only: it never moves NavMeshAgent,
            // attack lunge, hitboxes, or the root enemy transform.
            float speed = (transform.position - lastPosition).magnitude /
                          Mathf.Max(Time.deltaTime, .001f);
            lastPosition = transform.position;
            float gait = Mathf.Clamp01(speed / 1.7f);
            stridePhase += Time.deltaTime * (6.5f + Mathf.Min(speed, 4f) * 1.4f) * gait;
            float step = Mathf.Sin(stridePhase) * gait;
            float attack = combat != null && combat.WindingUp
                ? combat.WarningProgress : 0f;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(step * 16f, 0, 0);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-step * 16f, 0, 0);
            if (leftArm != null) leftArm.localRotation =
                Quaternion.Euler(-step * 15f - attack * 22f, 0, -7f);
            if (rightArm != null) rightArm.localRotation =
                Quaternion.Euler(step * 15f - attack * 22f, 0, 7f);

            if (health != null)
            {
                if (health.HitFlash > 0)
                    Tint(jacket, new Color32(239, 229, 217, 255));
                else if (health.RegenFlash > 0)
                    Tint(jacket, new Color32(130, 155, 120, 255));
                else
                    Tint(jacket, new Color32(148, 43, 54, 255));
            }
            if (warning != null)
            {
                bool active = combat != null && combat.WindingUp;
                warning.SetActive(active);
                if (active)
                    warning.transform.localScale = new Vector3(
                        .2f + combat.WarningProgress * .32f, .030f, .06f);
            }
        }

        public void DisableHitboxes()
        {
            if (rotatingBody == null) return;
            foreach (HellHitbox hitbox in rotatingBody.GetComponentsInChildren<HellHitbox>())
                hitbox.GetComponent<Collider>().enabled = false;
        }

        private void OnDestroy()
        {
            foreach (Material material in ownedMaterials)
                if (material != null) Destroy(material);
            ownedMaterials.Clear();
        }
    }
}
