using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TaninSokuJigoku
{
    /// <summary>
    /// F4-only diagnostic targets. Suppressed from gameplay counts and safe to
    /// discard on restart. No changes to the seeded school or enemy spawn queue.
    /// </summary>
    public sealed class HellPracticeRange : MonoBehaviour
    {
        private HellMapGenerator map;
        private HellPlayerMotor motor;
        private readonly List<HellPracticeTarget> targets = new List<HellPracticeTarget>();

        public int LiveTargetCount
        {
            get
            {
                int count = 0;
                foreach (var target in targets)
                    if (target != null && target.Alive) count++;
                return count;
            }
        }

        public void Initialize(HellMapGenerator world, HellPlayerMotor player)
        {
            map = world;
            motor = player;
        }

        public void ResetForRun(HellMapGenerator world)
        {
            Clear();
            map = world;
        }

        private void Update()
        {
            if (HellGameFlow.IsPlaying && !HellTunePanel.IsOpen && Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame)
            {
                // Debug targets cannot be introduced during a formal run.
                HellRunDirector run = GetComponent<HellRunDirector>();
                if ((run != null && run.HasStarted) || HellTrainingArena.IsActive) return;
                if (LiveTargetCount > 0) Clear();
                else SpawnTestTargets();
            }
        }

        public void Clear()
        {
            foreach (HellPracticeTarget target in targets)
            {
                if (target == null) continue;
                target.gameObject.SetActive(false);
                Destroy(target.gameObject);
            }
            targets.Clear();
        }

        private void SpawnTestTargets()
        {
            if (motor == null || map == null) return;
            Clear();

            Vector3 origin = motor.transform.position;
            Vector3 forward = Vector3.ProjectOnPlane(motor.transform.forward, Vector3.up).normalized;
            Vector3 near = Vector3.zero, far = Vector3.zero;
            float nearScore = float.NegativeInfinity, farScore = float.NegativeInfinity;

            foreach (Vector2Int cell in map.WalkableCells)
            {
                Vector3 candidate = HellMapGenerator.CellCenter(cell.x, cell.y);
                Vector3 to = candidate - origin;
                float distance = to.magnitude;
                if (distance < 1.7f || distance > 20f) continue;

                Vector3 direction = to / distance;
                float dot = Vector3.Dot(forward, direction);
                if (dot < -.15f) continue;
                if (map.WallRayDistance(origin, direction, distance + .15f) < distance - .10f)
                    continue;

                float score = dot * 14f - Mathf.Abs(distance - 3.5f) * .9f;
                if (distance < 7f && score > nearScore)
                {
                    near = candidate;
                    nearScore = score;
                }

                float longScore = dot * 14f - Mathf.Abs(distance - 12f) * .25f;
                if (distance >= 8f && longScore > farScore)
                {
                    far = candidate;
                    farScore = longScore;
                }
            }

            if (nearScore > float.NegativeInfinity) SpawnAt(near);
            if (farScore > float.NegativeInfinity && Vector3.Distance(near, far) > 1.5f)
                SpawnAt(far);

            // In a cramped room there may be no candidate in the front half.
            // The diagnostic should report this, not silently alter maze cells.
            if (targets.Count == 0)
                Debug.Log("HELL F4: no unobstructed target cell ahead. Move to an open room and press F4 again.");
        }

        private void SpawnAt(Vector3 position)
        {
            GameObject root = new GameObject("F4 DEBUG TARGET (not enemy)");
            root.transform.position = position;
            var target = root.AddComponent<HellPracticeTarget>();
            target.Initialize();
            targets.Add(target);
        }

        private void OnDestroy()
        {
            Clear();
        }
    }
}
