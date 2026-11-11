using UnityEngine;
using UnityEngine.Rendering;

namespace TaninSokuJigoku
{
    /// <summary>Training-only cosmetic observer. Owns no gameplay objects or timers.</summary>
    [DefaultExecutionOrder(200)]
    public sealed class HellBossAnomalyFx : MonoBehaviour
    {
        private struct Frame
        {
            public Texture2D Atlas;
            public Vector3 Position, Scale;
            public Quaternion Rotation;
            public Vector4 Rect;
            public Vector2 Pixels;
            public float Flip;
        }
        private sealed class Echo
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Block;
            public Frame Frame;
            public float Remaining, Duration;
        }
        private sealed class Pulse
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Block;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Remaining, Duration, StartRadius, EndRadius;
        }
        private sealed class Shard
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Block;
            public Vector3 Start, End;
            public float Remaining, Duration, Size;
            public bool Inward;
        }
        private readonly Shard[] shards = new Shard[24];
        private Transform leftPalm, rightPalm, finger, starH, starV;
        private MeshRenderer leftRenderer, rightRenderer, fingerRenderer, starHRenderer, starVRenderer;
        private MaterialPropertyBlock coreBlock;
        private System.Random visualRandom;
        private float lastPurple, cannonGlow, starRemaining, hitRemaining, gatherTimer;
        private bool wasFiring;

        private HellBossBrain boss;
        private HellEnemyHealth health;
        private HellStudentSpriteVisual student;
        private HellBossVisual legacy;
        private Transform root, outline, ground;
        private MeshRenderer outlineRenderer, groundRenderer;
        private Material material;
        private Mesh quadMesh, ringMesh;
        private MaterialPropertyBlock outlineBlock;
        private MaterialPropertyBlock groundBlock;
        private readonly Echo[] echoes = new Echo[2];
        private readonly Pulse[] pulses = new Pulse[3];
        private Frame current;
        private bool ready, subscribed, dead;
        private float clock, phaseCooldown, leakCooldown;
        private int stage;
        private Vector3 previousPosition;
        private bool sampledPosition;
        public int VisualStage => stage;
        public int ActiveEchoCount
        {
            get { int count = 0; if (echoes == null) return 0; foreach (Echo echo in echoes)
                if (echo != null && echo.Remaining > 0f) count++; return count; }
        }

        public void Initialize(HellBossBrain ai, HellEnemyHealth hp)
        {
            // Only TRAINING and actors explicitly tagged by the formal
            // visual pool get FX. Never alter Boss combat, also when art
            // falls back to its existing HTML-style renderer.
            if (ready || (!HellTrainingArena.IsActive &&
                          GetComponent<HellStudentSkinTag>() == null)) return;
            if (ai == null || hp == null) { enabled = false; return; }
            // Unity native handles must be created on the main thread here,
            // never in MonoBehaviour constructors or field initializers.
            coreBlock = new MaterialPropertyBlock();
            outlineBlock = new MaterialPropertyBlock();
            groundBlock = new MaterialPropertyBlock();
            boss = ai; health = hp;
            student = GetComponent<HellStudentSpriteVisual>();
            legacy = GetComponent<HellBossVisual>();
            Shader shader = Resources.Load<Shader>("HellBossAnomaly");
            if (shader == null)
            {
                Debug.LogWarning("HELL Boss anomaly shader missing; gameplay/legacy art retained.");
                enabled = false; return;
            }
            material = new Material(shader) { name = "Boss anomaly - shared per Boss" };
            quadMesh = BuildQuad(); ringMesh = BuildRing();
            root = new GameObject("Boss anomaly FX - no collision").transform;
            root.SetParent(transform, false);
            outline = Layer("Pixel outline", quadMesh, out outlineRenderer);
            ground = Layer("Broken ground ring", ringMesh, out groundRenderer);
            for (int i = 0; i < echoes.Length; i++)
            {
                var e = new Echo { Block = new MaterialPropertyBlock() }; e.Transform = Layer("Pooled phase echo", quadMesh, out e.Renderer);
                e.Renderer.enabled = false; echoes[i] = e;
            }
            for (int i = 0; i < pulses.Length; i++)
            {
                var p = new Pulse { Block = new MaterialPropertyBlock() }; p.Transform = Layer("Pooled pulse", ringMesh, out p.Renderer);
                p.Renderer.enabled = false; pulses[i] = p;
            }
            leftPalm = Layer("Left palm pixel core", quadMesh, out leftRenderer);
            rightPalm = Layer("Right palm pixel core", quadMesh, out rightRenderer);
            finger = Layer("Compressed fingertip core", quadMesh, out fingerRenderer);
            starH = Layer("Firing star horizontal", quadMesh, out starHRenderer);
            starV = Layer("Firing star vertical", quadMesh, out starVRenderer);
            leftRenderer.enabled = rightRenderer.enabled = fingerRenderer.enabled = false;
            starHRenderer.enabled = starVRenderer.enabled = false;
            for (int i = 0; i < shards.Length; i++)
            {
                var shard = new Shard { Block = new MaterialPropertyBlock() };
                shard.Transform = Layer("Pooled purple pixel", quadMesh, out shard.Renderer);
                shard.Renderer.enabled = false; shards[i] = shard;
            }
            visualRandom = new System.Random(GetInstanceID()); // never consumes combat RNG
            health.Damaged += OnDamaged;
            boss.Blinked += OnBlink;
            health.Died += OnDied;
            subscribed = true; ready = true;
        }

        private Transform Layer(string name, Mesh mesh, out MeshRenderer renderer)
        {
            var obj = new GameObject(name); obj.transform.SetParent(root, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = obj.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return obj.transform;
        }
        private bool ReadFrame(out Frame frame)
        {
            frame = default;
            Texture2D atlas = null; Transform body = null;
            Vector4 rect = Vector4.zero; Vector2 pixels = Vector2.zero;
            bool modern = student != null && student.Ready;
            bool found = modern
                ? student.TryGetAnomalyFrame(out atlas, out body, out rect, out pixels)
                : legacy != null && legacy.TryGetAnomalyFrame(out atlas, out body, out rect, out pixels);
            if (!found) return false;
            frame.Atlas = atlas; frame.Rect = rect; frame.Pixels = pixels;
            frame.Position = body.position; frame.Rotation = body.rotation;
            frame.Scale = body.lossyScale; frame.Flip = modern ? 1f : 0f;
            return true;
        }
        private void BodyBlock(MaterialPropertyBlock block, Frame frame, Color tint, float mode)
        {
            block.Clear(); block.SetTexture("_MainTex", frame.Atlas);
            block.SetVector("_FrameRect", frame.Rect);
            block.SetVector("_CellPixels", new Vector4(frame.Pixels.x, frame.Pixels.y, 0, 0));
            block.SetFloat("_FlipX", frame.Flip); block.SetFloat("_Mode", mode);
            block.SetFloat("_OutlinePx", 1.5f); block.SetColor("_Tint", tint);
        }
        private static void Place(Transform target, Frame frame)
        {
            target.SetPositionAndRotation(frame.Position, frame.Rotation);
            target.localScale = frame.Scale;
        }
        private void EchoAt(Vector3 position, float seconds)
        {
            if (!ReadFrame(out Frame frame)) return;
            frame.Position += position - transform.position;
            Echo chosen = echoes[0];
            foreach (Echo e in echoes)
                if (e.Remaining <= 0f) { chosen = e; break; }
                else if (e.Remaining < chosen.Remaining) chosen = e;
            chosen.Frame = frame; chosen.Duration = chosen.Remaining = seconds;
            chosen.Renderer.enabled = true;
            Place(chosen.Transform, frame);
        }
        private void PulseAt(Vector3 position, float start, float end, float seconds, Quaternion rotation)
        {
            Pulse chosen = pulses[0];
            foreach (Pulse p in pulses)
                if (p.Remaining <= 0f) { chosen = p; break; }
                else if (p.Remaining < chosen.Remaining) chosen = p;
            chosen.Position = position; chosen.Rotation = rotation;
            chosen.StartRadius = start; chosen.EndRadius = end;
            chosen.Duration = chosen.Remaining = seconds; chosen.Renderer.enabled = true;
        }
        private void OnBlink(Vector3 from, Vector3 to)
        {
            if (!ready || dead) return;
            EchoAt(from, .2f);
            PulseAt(to + Vector3.up * .025f, .52f, .08f, .2f, Quaternion.identity);
        }
        private void LateUpdate()
        {
            if (!ready || dead || boss == null || health == null) return;
            if (!health.Alive) { OnDied(); return; }
            if (HellGameFlow.BlocksGameplay || HellTunePanel.IsOpen) return;
            float dt = Time.deltaTime; clock += dt;
            TickStageAndPhase(dt);
            hitRemaining = Mathf.Max(0f, hitRemaining - dt);
            if (ReadFrame(out current))
            {
                outlineRenderer.enabled = true; Place(outline, current);
                BodyBlock(outlineBlock, current,
                    new Color(.31f + stage * .045f + hitRemaining * 2f,
                        .13f + stage * .025f + hitRemaining,
                        .45f + stage * .055f + hitRemaining * 2f,
                        .62f + stage * .045f + Mathf.Sin(clock * Mathf.PI) * .035f), 0f);
                outlineRenderer.SetPropertyBlock(outlineBlock);
            }
            else outlineRenderer.enabled = false;
            ground.position = transform.position + Vector3.up * .018f;
            ground.rotation = Quaternion.Euler(0f, clock * 11f, 0f);
            // Existing Boss diameter .414; broken ring diameter .476 = 1.15x.
            ground.localScale = Vector3.one * .238f;
            groundBlock.Clear(); groundBlock.SetFloat("_Mode", 2f);
            groundBlock.SetFloat("_Gap", Mathf.Repeat(clock, stage >= 2 ? 1.15f : 3.7f)
                < (stage >= 2 ? .20f : .10f) ? Mathf.Repeat(clock * .37f, 1f) : -1f);
            groundBlock.SetColor("_Tint", new Color(.28f + stage * .035f, .10f,
                .40f + stage * .035f, .44f + (stage >= 2 ? .07f * Mathf.Sin(clock * 17f) : 0f)));
            groundRenderer.SetPropertyBlock(groundBlock);
            TickAttacks(dt);
            TickPools(dt);
            TickShards(dt);
        }
        private void TickStageAndPhase(float dt)
        {
            float ratio = health.MaxHp > 0f ? health.Hp / health.MaxHp : 1f;
            int observed = ratio <= .10f ? 3 : ratio <= .34f ? 2 : ratio <= .67f ? 1 : 0;
            stage = Mathf.Max(stage, observed); // regeneration never reduces stage
            Vector3 delta = transform.position - previousPosition; delta.y = 0f;
            previousPosition = transform.position;
            phaseCooldown = Mathf.Max(0f, phaseCooldown - dt);
            bool moving = sampledPosition && delta.sqrMagnitude > .000004f &&
                          delta.sqrMagnitude < .16f; // ignore Warp / teleport movement
            sampledPosition = true;
            if (!moving || phaseCooldown > 0f) return;
            float rate = stage == 0 ? .04f : stage == 1 ? .22f : .55f;
            if (visualRandom.NextDouble() >= 1f - Mathf.Exp(-rate * dt)) return;
            foreach (Echo echo in echoes)
                if (echo.Remaining <= 0f)
                {
                    EchoAt(transform.position, .15f);
                    phaseCooldown = .38f;
                    return;
                }
        }

        private Vector3 Anchor(float x, float y)
        {
            // Source-canvas coordinates, kept separate from gameplay origins.
            float horizontal = (x - .5f) * (current.Flip > .5f ? -1f : 1f);
            return current.Position + current.Rotation * new Vector3(
                horizontal * current.Scale.x, (.5f - y) * current.Scale.y, .018f);
        }
        private void Core(Transform target, MeshRenderer renderer, Vector3 position,
                          float width, float height, Color color)
        {
            renderer.enabled = color.a > .01f;
            if (!renderer.enabled) return;
            target.SetPositionAndRotation(position, current.Rotation);
            target.localScale = new Vector3(width, height, 1f);
            coreBlock.Clear(); coreBlock.SetFloat("_Mode", 2f); coreBlock.SetFloat("_Gap", -1f);
            coreBlock.SetColor("_Tint", color); renderer.SetPropertyBlock(coreBlock);
        }
        private void TickAttacks(float dt)
        {
            bool hasFrame = current.Atlas != null;
            float purple = boss.PurpleVisualRemaining;
            if (!hasFrame)
            {
                leftRenderer.enabled = rightRenderer.enabled = fingerRenderer.enabled = false;
                starHRenderer.enabled = starVRenderer.enabled = false;
                lastPurple = purple; wasFiring = boss.IsFiringCannon;
                return;
            }
            Vector3 a = hasFrame ? Anchor(.33f, .61f) : transform.position + Vector3.up * HellRuntimeProportions.BeamHeight(transform);
            Vector3 b = hasFrame ? Anchor(.67f, .61f) : a;
            Vector3 tip = hasFrame ? Anchor(.645f, .40f) : a;
            if (purple > lastPurple + .02f)
            {
                Burst(a, 3, .10f); Burst(b, 3, .10f);
                PulseAt((a + b) * .5f, .06f, .40f, .18f,
                    Quaternion.FromToRotation(Vector3.up, current.Rotation * Vector3.forward));
            }
            lastPurple = purple;
            float palmAlpha = hasFrame && purple > 0f ? .32f * Mathf.Clamp01(purple / .15f) : 0f;
            Core(leftPalm, leftRenderer, a, .040f, .040f, new Color(.57f,.28f,.72f,palmAlpha));
            Core(rightPalm, rightRenderer, b, .040f, .040f, new Color(.57f,.28f,.72f,palmAlpha));
            bool charging = boss.IsChargingCannon, firing = boss.IsFiringCannon;
            if (firing && !wasFiring) { starRemaining = .10f; Burst(tip, 5, .12f); }
            wasFiring = firing;
            starRemaining = Mathf.Max(0f, starRemaining - dt);
            cannonGlow = Mathf.MoveTowards(cannonGlow, charging || firing ? 1f : 0f, dt / .15f);
            float size = charging ? Mathf.Lerp(.075f, .026f, boss.AimProgress) : .037f;
            Core(finger, fingerRenderer, tip, size, size,
                new Color(.85f,.74f,.96f,Mathf.Max(cannonGlow * (stage >= 3 ? .88f : .78f), stage >= 3 ? .20f : 0f)));
            float flash = starRemaining / .10f;
            Core(starH, starHRenderer, tip, .15f, .018f, new Color(.96f,.88f,1f,flash));
            Core(starV, starVRenderer, tip, .018f, .13f, new Color(.96f,.88f,1f,flash));
            leakCooldown -= dt;
            if (stage >= 3 && leakCooldown <= 0f)
            {
                leakCooldown = .42f;
                Burst(tip, 1, .07f);
            }
            gatherTimer -= dt;
            if (charging && gatherTimer <= 0f && hasFrame)
            {
                gatherTimer = .085f;
                Vector3 offset = current.Rotation * new Vector3(
                    ((float)visualRandom.NextDouble() - .5f) * .22f,
                    ((float)visualRandom.NextDouble() - .5f) * .22f, .01f);
                SpawnShard(tip + offset, tip, .13f, .013f, true);
            }
        }
        private void SpawnShard(Vector3 from, Vector3 to, float seconds, float size, bool inward)
        {
            foreach (Shard shard in shards)
            {
                if (shard.Remaining > 0f) continue; // full pool: skip, never allocate
                shard.Start = from; shard.End = to;
                shard.Remaining = shard.Duration = seconds; shard.Size = size; shard.Inward = inward;
                return;
            }
        }
        private void Burst(Vector3 from, int count, float spread)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (float)visualRandom.NextDouble() * Mathf.PI * 2f;
                Vector3 offset = current.Rotation * new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                SpawnShard(from, from + offset * spread, .15f, .014f, false);
            }
        }
        private void OnDamaged(float amount, bool headshot)
        {
            if (!ready || dead || !health.Alive) return;
            float ratio = health.MaxHp > 0f ? health.Hp / health.MaxHp : 1f;
            stage = Mathf.Max(stage, ratio <= .10f ? 3 : ratio <= .34f ? 2 : ratio <= .67f ? 1 : 0);
            hitRemaining = .14f;
            ReadFrame(out current);
            Burst(current.Atlas != null ? current.Position : transform.position + Vector3.up * HellRuntimeProportions.BeamHeight(transform), 5, .15f);
        }
        private void TickShards(float dt)
        {
            foreach (Shard shard in shards)
            {
                shard.Remaining = Mathf.Max(0f, shard.Remaining - dt);
                shard.Renderer.enabled = shard.Remaining > 0f;
                if (shard.Remaining <= 0f) continue;
                float t = 1f - shard.Remaining / shard.Duration;
                Vector3 position = Vector3.Lerp(shard.Start, shard.End, t);
                Core(shard.Transform, shard.Renderer, position, shard.Size, shard.Size,
                    new Color(.60f,.32f,.76f,.64f * (1f-t)));
            }
        }

        private void TickPools(float dt)
        {
            foreach (Echo e in echoes)
            {
                e.Remaining = Mathf.Max(0f, e.Remaining - dt);
                e.Renderer.enabled = e.Remaining > 0f;
                if (e.Remaining <= 0f) continue;
                Place(e.Transform, e.Frame);
                BodyBlock(e.Block, e.Frame, new Color(.46f, .22f, .62f,
                    .26f * e.Remaining / e.Duration), 1f);
                e.Renderer.SetPropertyBlock(e.Block);
            }
            foreach (Pulse p in pulses)
            {
                p.Remaining = Mathf.Max(0f, p.Remaining - dt);
                p.Renderer.enabled = p.Remaining > 0f;
                if (p.Remaining <= 0f) continue;
                float t = 1f - p.Remaining / p.Duration;
                p.Transform.SetPositionAndRotation(p.Position, p.Rotation);
                p.Transform.localScale = Vector3.one * Mathf.Lerp(p.StartRadius, p.EndRadius, t);
                p.Block.Clear(); p.Block.SetFloat("_Mode", 2f); p.Block.SetFloat("_Gap", -1f);
                p.Block.SetColor("_Tint", new Color(.58f, .30f, .72f, .48f * (1f - t)));
                p.Renderer.SetPropertyBlock(p.Block);
            }
        }
        private void OnDied()
        {
            dead = true; if (root != null) root.gameObject.SetActive(false);
            Unsubscribe();
        }
        private void Unsubscribe()
        {
            if (!subscribed) return;
            if (boss != null) boss.Blinked -= OnBlink;
            if (health != null)
            {
                health.Died -= OnDied; health.Damaged -= OnDamaged;
            }
            subscribed = false;
        }
        private void OnEnable()
        {
            if (!ready || dead || subscribed || boss == null || root == null ||
                health == null || !health.Alive) return;
            boss.Blinked += OnBlink; health.Damaged += OnDamaged; health.Died += OnDied;
            subscribed = true; root.gameObject.SetActive(true);
            sampledPosition = false;
        }
        private void OnDisable()
        {
            Unsubscribe(); if (root != null) root.gameObject.SetActive(false);
            if (echoes != null) foreach (Echo echo in echoes) if (echo != null)
            { echo.Remaining = 0f; if (echo.Renderer != null) echo.Renderer.enabled = false; }
            if (pulses != null) foreach (Pulse pulse in pulses) if (pulse != null)
            { pulse.Remaining = 0f; if (pulse.Renderer != null) pulse.Renderer.enabled = false; }
            if (shards != null) foreach (Shard shard in shards) if (shard != null)
            { shard.Remaining = 0f; if (shard.Renderer != null) shard.Renderer.enabled = false; }
            if (leftRenderer != null) leftRenderer.enabled = false;
            if (rightRenderer != null) rightRenderer.enabled = false;
            if (fingerRenderer != null) fingerRenderer.enabled = false;
            if (starHRenderer != null) starHRenderer.enabled = false;
            if (starVRenderer != null) starVRenderer.enabled = false;
            cannonGlow = starRemaining = hitRemaining = 0f;
        }
        private void OnDestroy()
        {
            Unsubscribe();
            if (material != null) Destroy(material);
            if (quadMesh != null) Destroy(quadMesh);
            if (ringMesh != null) Destroy(ringMesh);
            if (root != null) Destroy(root.gameObject);
        }
        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "Anomaly shared pixel quad" };
            mesh.vertices = new[] { new Vector3(-.5f,-.5f,0), new Vector3(.5f,-.5f,0),
                new Vector3(.5f,.5f,0), new Vector3(-.5f,.5f,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0,1,2,0,2,3 }; mesh.RecalculateBounds(); return mesh;
        }
        private static Mesh BuildRing()
        {
            const int segments = 40;
            var vertices = new Vector3[segments * 4]; var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                float b = (i + .72f) * Mathf.PI * 2f / segments;
                Vector3 p = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 q = new Vector3(Mathf.Cos(b),0,Mathf.Sin(b));
                int v = i*4, t = i*6;
                vertices[v]=p*.88f; vertices[v+1]=p; vertices[v+2]=q; vertices[v+3]=q*.88f;
                for(int j=0;j<4;j++) uv[v+j]=new Vector2(i/(float)segments,j%2);
                // Four intentional wide breaks, no text or runes.
                if(i%10==0) continue;
                triangles[t]=v; triangles[t+1]=v+1; triangles[t+2]=v+2;
                triangles[t+3]=v; triangles[t+4]=v+2; triangles[t+5]=v+3;
            }
            var mesh = new Mesh { name = "Anomaly broken ring" };
            mesh.vertices=vertices; mesh.uv=uv; mesh.triangles=triangles;
            mesh.RecalculateBounds(); return mesh;
        }
    }
}
