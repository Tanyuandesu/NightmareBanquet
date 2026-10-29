using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// Awareness and 6.25 second last-seen memory. Never accesses NavMesh,
    /// melee state or health. Uses the authoritative 2D HTML map for LOS.
    /// </summary>
    public sealed class HellEnemyPerception : MonoBehaviour
    {
        private HellMapGenerator map;
        private Transform player;
        private float visionRadius = HellEnemyTuning.RusherVision;
        private float memorySeconds = HellEnemyTuning.EasyMemorySeconds;
        private System.Func<float> pressureGetter;
        private HellRunProfile profile = HellRunProfile.Easy;

        public void Configure(HellRunProfile run, System.Func<float> pressure)
        {
            profile = run;
            memorySeconds = run.Memory;
            pressureGetter = pressure;
        }
        public bool AwakeToPlayer { get; private set; }
        public float LastSeenTime { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public bool PlayerVisible { get; private set; }
        public bool Pursuing => AwakeToPlayer &&
            Time.time - LastSeenTime < memorySeconds;
        public float DistanceToPlayer => player == null ? float.PositiveInfinity :
            Vector3.Distance(
                new Vector3(transform.position.x, 0, transform.position.z),
                new Vector3(player.position.x, 0, player.position.z));

        public void Initialize(HellMapGenerator world, Transform target, float vision = HellEnemyTuning.RusherVision)
        {
            map = world;
            player = target;
            visionRadius = vision;
            AwakeToPlayer = false;
            LastSeenTime = float.NegativeInfinity;
            LastKnownPosition = transform.position;
        }

        public void Observe()
        {
            if (player == null || map == null) return;
            PlayerVisible = DistanceToPlayer < visionRadius + profile.VisionBonus(pressureGetter != null ? pressureGetter() : 0f) &&
                HasLineOfSight(transform.position, player.position);
            if (!PlayerVisible) return;
            Alert(player.position);
        }

        public void Alert(Vector3 location)
        {
            AwakeToPlayer = true;
            LastSeenTime = Time.time;
            LastKnownPosition = location;
        }

        public bool HasLineOfSight(Vector3 from, Vector3 to)
        {
            if (map == null) return false;
            Vector3 delta = to - from;
            float length = new Vector2(delta.x, delta.z).magnitude;
            int n = Mathf.Max(1, Mathf.CeilToInt(length / .12f));
            for (int i = 1; i < n; i++)
            {
                float t = i / (float)n;
                Vector3 point = from + delta * t;
                int x = Mathf.FloorToInt(point.x / HellWorldScale.Cell);
                int y = Mathf.FloorToInt(-point.z / HellWorldScale.Cell);
                if (map.IsWall(x, y)) return false;
            }
            return true;
        }
    }
}
