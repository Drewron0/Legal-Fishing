using UnityEngine;

namespace DermagaLestari.World
{
    public enum SfxId { WavesLoop, Splash, Reel, Coin, Siren, Alarm, Blast, Click, Thunder, RainLoop }

    /// <summary>
    /// Procedural sound effects: every clip is synthesised once in Awake (no audio files needed).
    /// Hooks: <c>SfxLibrary.Play(SfxId)</c>, <c>PlayAt(SfxId, pos)</c>, <c>StartLoop / StopLoop(SfxId)</c>.
    /// WavesLoop starts automatically when <see cref="ambientWaves"/> is on. Play() does not allocate.
    /// Replace any clip by assigning <see cref="overrides"/> (index = SfxId) if real recordings arrive later.
    /// </summary>
    public class SfxLibrary : MonoBehaviour
    {
        public static SfxLibrary Active { get; private set; }

        [Range(0f, 1f)] public float masterVolume = 0.8f;
        public bool ambientWaves = true;
        [Range(0f, 1f)] public float ambientVolume = 0.35f;
        [Tooltip("Optional real clips, indexed by SfxId. Null entries use the procedural clip.")]
        public AudioClip[] overrides = new AudioClip[0];
        [Range(2, 16)] public int voices = 8;

        const int Rate = 22050;
        AudioClip[] _clips;
        AudioSource[] _oneShots;
        AudioSource[] _loops;
        int _nextVoice;
        System.Random _rng;

        static readonly float[] Volumes = { 1f, 0.9f, 0.6f, 0.7f, 0.55f, 0.5f, 1f, 0.5f, 1f, 0.6f };

        void Awake()
        {
            Active = this;
            _rng = new System.Random(1234);
            int n = System.Enum.GetValues(typeof(SfxId)).Length;
            _clips = new AudioClip[n];
            for (int i = 0; i < n; i++)
                _clips[i] = (i < overrides.Length && overrides[i] != null) ? overrides[i] : Synth((SfxId)i);

            _oneShots = new AudioSource[voices];
            for (int i = 0; i < voices; i++) _oneShots[i] = NewSource("SFX_Voice" + i, false);
            _loops = new AudioSource[n];
        }

        void Start() { if (ambientWaves) StartLoop(SfxId.WavesLoop, ambientVolume); }

        void OnDestroy() { if (Active == this) Active = null; }

        AudioSource NewSource(string n, bool loop)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 3f; s.maxDistance = 60f;
            return s;
        }

        // ---------------------------------------------------------------- API

        public static void Play(SfxId id) { if (Active != null) Active.PlayInternal(id, null, 1f); }
        public static void Play(SfxId id, float volume) { if (Active != null) Active.PlayInternal(id, null, volume); }
        public static void PlayAt(SfxId id, Vector3 pos) { if (Active != null) Active.PlayInternal(id, pos, 1f); }
        public static void StartLoop(SfxId id, float volume = 1f) { if (Active != null) Active.LoopInternal(id, true, volume); }
        public static void StopLoop(SfxId id) { if (Active != null) Active.LoopInternal(id, false, 0f); }

        public AudioClip GetClip(SfxId id) => _clips[(int)id];

        void PlayInternal(SfxId id, Vector3? pos, float volume)
        {
            var s = _oneShots[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _oneShots.Length;
            s.Stop();
            s.clip = _clips[(int)id];
            s.volume = masterVolume * volume * Volumes[(int)id];
            s.pitch = 0.95f + (float)_rng.NextDouble() * 0.1f;
            if (pos.HasValue) { s.spatialBlend = 1f; s.transform.position = pos.Value; }
            else { s.spatialBlend = 0f; s.transform.localPosition = Vector3.zero; }
            s.Play();
        }

        void LoopInternal(SfxId id, bool on, float volume)
        {
            int k = (int)id;
            if (on)
            {
                if (_loops[k] == null) { _loops[k] = NewSource("SFX_Loop_" + id, true); _loops[k].clip = _clips[k]; }
                _loops[k].volume = masterVolume * volume * Volumes[k];
                if (!_loops[k].isPlaying) _loops[k].Play();
            }
            else if (_loops[k] != null) _loops[k].Stop();
        }

        // ---------------------------------------------------------------- synthesis

        float Noise() => (float)(_rng.NextDouble() * 2.0 - 1.0);

        AudioClip Synth(SfxId id)
        {
            float[] d;
            bool loop = false;
            switch (id)
            {
                case SfxId.WavesLoop: d = Waves(8f); loop = true; break;
                case SfxId.Splash: d = Splash(0.9f); break;
                case SfxId.Reel: d = Reel(0.9f); break;
                case SfxId.Coin: d = Coin(); break;
                case SfxId.Siren: d = Siren(2f); loop = true; break;
                case SfxId.Alarm: d = Alarm(1f); loop = true; break;
                case SfxId.Blast: d = Blast(2.8f); break;
                case SfxId.Thunder: d = Thunder(4f); break;
                case SfxId.RainLoop: d = Rain(6f); loop = true; break;
                default: d = Click(); break;
            }
            Normalize(d, 0.9f);
            var clip = AudioClip.Create("SFX_" + id + (loop ? "_loop" : ""), d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        static void Normalize(float[] d, float peak)
        {
            float m = 0f;
            for (int i = 0; i < d.Length; i++) m = Mathf.Max(m, Mathf.Abs(d[i]));
            if (m < 1e-5f) return;
            float k = peak / m;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }

        float[] Waves(float seconds)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n; // 0..1 over loop -> periodic envelope keeps it seamless
                float swell = 0.35f + 0.65f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * 2f - 1.2f), 2f)
                                    + 0.25f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f * 3f + 0.7f), 3f);
                float cutoff = 0.02f + 0.06f * swell;
                lp += (Noise() - lp) * cutoff;
                lp2 += (lp - lp2) * 0.3f;
                d[i] = lp2 * swell;
            }
            // crossfade the seam
            int fade = Rate / 4;
            for (int i = 0; i < fade; i++)
            {
                float a = i / (float)fade;
                d[i] = d[i] * a + d[n - fade + i] * (1f - a);
            }
            System.Array.Resize(ref d, n - fade);
            return d;
        }

        float[] Splash(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 6f) * Mathf.Clamp01(t * 200f);
                float x = Noise();
                lp += (x - lp) * Mathf.Lerp(0.5f, 0.08f, t / seconds);
                hp = lp - prev; prev = lp;
                d[i] = (lp * 0.7f + hp * 0.6f) * env + Mathf.Sin(t * 2f * Mathf.PI * (180f - t * 120f)) * Mathf.Exp(-t * 18f) * 0.3f;
            }
            return d;
        }

        float[] Reel(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            float clickHz = 28f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float local = (t * clickHz) % 1f;
                float click = Mathf.Exp(-local * 60f) * Mathf.Sin(local * 2f * Mathf.PI * 9f);
                float hum = Mathf.Sin(t * 2f * Mathf.PI * 140f) * 0.08f;
                float env = Mathf.Clamp01(t * 20f) * Mathf.Clamp01((seconds - t) * 10f);
                d[i] = (click + hum + Noise() * 0.03f) * env;
            }
            return d;
        }

        float[] Coin()
        {
            int n = (int)(0.6f * Rate); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = t < 0.08f ? 987.8f : 1318.5f;
                float tt = t < 0.08f ? t : t - 0.08f;
                float env = Mathf.Exp(-tt * (t < 0.08f ? 20f : 7f));
                d[i] = (Mathf.Sin(t * 2f * Mathf.PI * f) + 0.3f * Mathf.Sin(t * 2f * Mathf.PI * f * 2f)) * env;
            }
            return d;
        }

        float[] Siren(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(620f, 1150f, 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f));
                phase += f / Rate;
                float p = (float)(phase % 1.0);
                float tri = 1f - 4f * Mathf.Abs(p - 0.5f);
                d[i] = tri * 0.8f + Mathf.Sin(p * Mathf.PI * 2f) * 0.2f;
            }
            return d;
        }

        float[] Alarm(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                bool on = (t % 0.5f) < 0.25f;
                float sq = Mathf.Sin(t * 2f * Mathf.PI * 880f) > 0f ? 1f : -1f;
                float g = on ? Mathf.Clamp01(((t % 0.5f)) * 200f) * Mathf.Clamp01((0.25f - (t % 0.5f)) * 200f) : 0f;
                d[i] = sq * 0.5f * g;
            }
            return d;
        }

        float[] Blast(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 2.2f) * Mathf.Clamp01(t * 400f);
                lp += (Noise() - lp) * 0.09f;
                lp2 += (lp - lp2) * 0.2f;
                float thump = Mathf.Sin(t * 2f * Mathf.PI * (55f - t * 15f)) * Mathf.Exp(-t * 5f);
                float crack = Noise() * Mathf.Exp(-t * 40f) * 0.6f;
                float rain = Noise() * 0.15f * Mathf.Exp(-Mathf.Pow((t - 1.1f) * 1.8f, 2f)); // water falling back
                d[i] = lp2 * 2.2f * env + thump * 0.9f + crack + rain;
            }
            return d;
        }

        float[] Thunder(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 30f) * Mathf.Exp(-t * 1.1f) * (0.6f + 0.4f * Mathf.PerlinNoise(t * 3f, 0.5f));
                lp += (Noise() - lp) * 0.04f;
                lp2 += (lp - lp2) * 0.15f;
                float crack = Noise() * Mathf.Exp(-t * 25f) * 0.5f;
                d[i] = lp2 * 3f * env + crack;
            }
            return d;
        }

        float[] Rain(float seconds)
        {
            int n = (int)(seconds * Rate); var d = new float[n];
            float hp = 0f, prev = 0f, lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = Noise();
                hp = x - prev; prev = x;                       // hiss
                lp += (x - lp) * 0.25f;                        // body
                float drop = _rng.NextDouble() < 0.0006 ? 1f : 0f; // occasional heavier drop
                d[i] = hp * 0.25f + lp * 0.5f + drop * 0.6f;
            }
            int fade = Rate / 4;                                  // seamless loop
            for (int i = 0; i < fade; i++) { float a = i / (float)fade; d[i] = d[i] * a + d[n - fade + i] * (1f - a); }
            System.Array.Resize(ref d, n - fade);
            return d;
        }

        float[] Click()
        {
            int n = (int)(0.05f * Rate); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[i] = Mathf.Sin(t * 2f * Mathf.PI * 2200f) * Mathf.Exp(-t * 180f) + Noise() * Mathf.Exp(-t * 400f) * 0.3f;
            }
            return d;
        }
    }
}
