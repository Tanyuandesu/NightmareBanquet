using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// HTML v7.4 sfx()/tone()/noise() port: tiny cached procedural PCM clips,
    /// using a single 2D AudioSource. No imported .wav, third-party packages,
    /// per-shot AudioSource allocations or modifications to hit detection.
    /// </summary>
    public enum HellSfx
    {
        Revolver, Shotgun, Hit, Kill, Hurt, Dash, Orb, Warn, Rail,
        Melee, Slash, Step, Dry, ShellReady, DashReady, Victory, Deflect, Count
    }

    [RequireComponent(typeof(AudioSource))]
    public sealed class HellCombatAudio : MonoBehaviour
    {
        private const int SampleRate = 22050;
        private static HellCombatAudio instance;
        private readonly AudioClip[] clips = new AudioClip[(int)HellSfx.Count];
        private readonly float[] lastPlayed = new float[(int)HellSfx.Count];
        private AudioSource source;

        [Range(0f, 1f)] public float MasterVolume = .65f;

        private struct Spec
        {
            public float Seconds, Pitch, Slide, ToneGain;
            public float NoiseGain, NoiseCutoff;
            public int Wave;
            public Spec(float seconds, float pitch, float slide, float toneGain,
                        int wave = 0, float noiseGain = 0f, float cutoff = 900f)
            {
                Seconds = seconds;
                Pitch = pitch;
                Slide = slide;
                ToneGain = toneGain;
                Wave = wave; // 0=sine, 1=square, 2=sawtooth, 3=triangle
                NoiseGain = noiseGain;
                NoiseCutoff = cutoff;
            }
        }

        private void Awake()
        {
            instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.loop = false;
            source.priority = 100;
            source.volume = MasterVolume;
            for (int i = 0; i < lastPlayed.Length; i++)
                lastPlayed[i] = -1000f;
            for (int i = 0; i < clips.Length; i++)
                clips[i] = Build((HellSfx)i);
        }

        public static void Play(HellSfx sound)
        {
            if (instance == null || !instance.enabled ||
                !instance.gameObject.activeInHierarchy)
                return;
            instance.PlayLocal(sound);
        }

        private void PlayLocal(HellSfx sound)
        {
            int id = (int)sound;
            if (id < 0 || id >= clips.Length || clips[id] == null) return;
            float now = Time.unscaledTime;
            float gap = MinimumGap(sound);
            if (now - lastPlayed[id] < gap) return;
            lastPlayed[id] = now;
            source.volume = MasterVolume;
            source.PlayOneShot(clips[id]);
        }

        private static float MinimumGap(HellSfx sound)
        {
            switch (sound)
            {
                case HellSfx.Step: return .28f;
                case HellSfx.Orb: return .085f; // One audible burst, not 9 clips.
                case HellSfx.Rail: return .12f;
                case HellSfx.Hit: return .035f; // 8 shotgun pellets share one ping.
                case HellSfx.Kill: return .04f;
                case HellSfx.Warn: return .12f;
                case HellSfx.Melee: return .10f;
                case HellSfx.Slash: return .08f;
                case HellSfx.Dry: return .28f;
                case HellSfx.ShellReady: return .025f;
                case HellSfx.DashReady: return .025f;
                default: return .018f;
            }
        }

        private static Spec SoundProfile(HellSfx sound)
        {
            // Tone/noise frequency, duration, gain and pitch slide taken from
            // the original HTML's compact WebAudio sound synthesis table.
            switch (sound)
            {
                case HellSfx.Revolver: return new Spec(.11f, 88, -46, .055f, 2, .12f, 1200);
                case HellSfx.Shotgun: return new Spec(.20f, 61, -31, .075f, 2, .18f, 850);
                case HellSfx.Deflect: return new Spec(.075f, 1120, -520, .045f, 1, .025f, 2400);
                case HellSfx.Hit: return new Spec(.045f, 270, -120, .035f, 1);
                case HellSfx.Kill: return new Spec(.18f, 148, -105, .045f, 2);
                case HellSfx.Hurt: return new Spec(.13f, 68, -24, .05f, 3, .06f, 520);
                case HellSfx.Dash: return new Spec(.09f, 180, 180, .025f, 2, .04f, 1800);
                case HellSfx.Orb: return new Spec(.16f, 130, 90, .025f);
                case HellSfx.Warn: return new Spec(.06f, 620, -90, .026f, 1);
                case HellSfx.Rail: return new Spec(.13f, 420, -270, .04f, 2, .08f, 2000);
                case HellSfx.Melee: return new Spec(.12f, 185, 95, .028f, 1);
                case HellSfx.Slash: return new Spec(.085f, 115, -55, .025f, 2, .055f, 1550);
                case HellSfx.Step: return new Spec(.025f, 44, -7, .012f, 3);
                case HellSfx.Dry: return new Spec(.02f, 95, -20, .02f, 1);
                case HellSfx.ShellReady: return new Spec(.045f, 310, 60, .016f);
                case HellSfx.DashReady: return new Spec(.035f, 400, 80, .012f);
                case HellSfx.Victory: return new Spec(.7f, 220, -85, .035f);
                default: return new Spec(.02f, 200, 0, .01f);
            }
        }

        private static AudioClip Build(HellSfx sound)
        {
            Spec spec = SoundProfile(sound);
            int count = Mathf.Max(16, Mathf.CeilToInt(spec.Seconds * SampleRate));
            float[] data = new float[count];
            float phase = 0f;
            float filteredNoise = 0f;
            float noiseAmount = Mathf.Clamp01(
                1f - Mathf.Exp(-2f * Mathf.PI * spec.NoiseCutoff / SampleRate));
            uint noiseState = 0xA341316Cu ^ ((uint)sound * 0x9E3779B9u);
            for (int i = 0; i < count; i++)
            {
                float t = (i + .5f) / count;
                float pitch = Mathf.Max(20f, spec.Pitch + spec.Slide * t);
                phase += pitch / SampleRate;
                phase -= Mathf.Floor(phase);
                float oscillator = WaveSample(phase, spec.Wave);
                float tone = oscillator * spec.ToneGain *
                             Mathf.Exp(-7.5f * t);
                float noise = 0f;
                if (spec.NoiseGain > 0f)
                {
                    noiseState = noiseState * 1664525u + 1013904223u;
                    float raw = (noiseState / 4294967295f) * 2f - 1f;
                    filteredNoise += noiseAmount * (raw - filteredNoise);
                    noise = filteredNoise * spec.NoiseGain * (1f - t);
                }
                // The HTML uses the browser's gain staging; this boosts the
                // similarly-shaped quiet signals for Unity while soft-limiting
                // overlapping shotgun bursts.
                float sample = (tone + noise) * 2.8f;
                data[i] = sample / (1f + Mathf.Abs(sample));
            }
            AudioClip clip = AudioClip.Create(
                "HTML SFX - " + sound, count, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float WaveSample(float phase, int shape)
        {
            switch (shape)
            {
                case 1: return phase < .5f ? 1f : -1f;
                case 2: return phase * 2f - 1f;
                case 3: return 1f - 4f * Mathf.Abs(phase - .5f);
                default: return Mathf.Sin(phase * Mathf.PI * 2f);
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            if (source != null) source.Stop();
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null) Destroy(clips[i]);
                clips[i] = null;
            }
        }
    }
}
