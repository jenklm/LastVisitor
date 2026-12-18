using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// EP.03 cinema screen. Shows still frames from Resources/Screen (scr_*) on the screen quad with a projector
    /// flicker, lights the hall with a spill light that follows the picture's brightness, and plays short sequences.
    /// </summary>
    public class ScreenPlayer : MonoBehaviour
    {
        public static ScreenPlayer I { get; private set; }

        public Renderer screen;
        public Light spill;          // in front of the screen, toward the seats
        public Light beam;           // projector beam from the booth window
        public AudioSource hum;      // projector clatter heard in the hall
        public float spillMax = 4.5f, beamMax = 9f, emission = 2.4f;

        Material mat;
        readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        float level, target, flickerAmt = 0.06f, lum = 0.7f;
        Coroutine seq;
        public string Current { get; private set; } = "";
        public bool On => target > 0.01f;

        void Awake()
        {
            I = this;
            if (screen != null) mat = screen.material;      // instance: the shared material stays untouched in the scene
            Apply(0f);
        }

        Texture2D Frame(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (cache.TryGetValue(name, out var t)) return t;
            t = Resources.Load<Texture2D>("Screen/" + name);
            cache[name] = t;
            if (t == null) Debug.LogWarning("[ScreenPlayer] missing Screen/" + name);
            return t;
        }

        static float Luminance(Texture2D t)
        {
            if (t == null || !t.isReadable) return 0.5f;
            try
            {
                // tiny mip-ish sample from the middle of the frame
                var px = t.GetPixels(t.width / 4, t.height / 4, 4, 4);
                float s = 0; foreach (var c in px) s += c.grayscale; return Mathf.Clamp01(s / px.Length);
            }
            catch { return 0.5f; }   // not readable: assume a mid-grey picture
        }

        /// <summary>Show one frame (fades the projector up if it was off).</summary>
        public void Show(string frame, float brightness = 1f)
        {
            var t = Frame(frame);
            Current = frame;
            if (mat != null && t != null)
            {
                mat.SetTexture("_BaseMap", t); mat.SetTexture("_EmissionMap", t);
                mat.EnableKeyword("_EMISSION");
            }
            lum = Luminance(t);
            target = brightness;
        }

        public void Off() { target = 0f; Current = ""; }
        public void Flicker(float amount) { flickerAmt = amount; }

        /// <summary>Play frames in order: (frame, seconds). Seconds are scaled by GameUI.Speed.</summary>
        public Coroutine Play(params (string frame, float seconds)[] frames)
        {
            if (seq != null) StopCoroutine(seq);
            seq = StartCoroutine(Run(frames));
            return seq;
        }
        public bool Playing => seq != null;

        IEnumerator Run((string frame, float seconds)[] frames)
        {
            foreach (var (f, s) in frames)
            {
                Show(f);
                float t = 0, dur = s / Mathf.Max(0.01f, GameUI.Speed);
                while (t < dur) { t += Time.deltaTime; yield return null; }
            }
            seq = null;
        }

        void Update()
        {
            level = Mathf.MoveTowards(level, target, Time.deltaTime * 1.8f);
            float f = level > 0 ? 1f + (Mathf.PerlinNoise(Time.time * 24f, 0.3f) - 0.5f) * 2f * flickerAmt : 0f;
            Apply(level * f);
        }

        void Apply(float k)
        {
            if (mat != null)
            {
                mat.SetColor("_BaseColor", Color.Lerp(new Color(0.08f, 0.08f, 0.08f), Color.white, Mathf.Clamp01(k)));
                mat.SetColor("_EmissionColor", Color.white * emission * k);
            }
            if (spill != null) spill.intensity = spillMax * k * (0.35f + 0.65f * lum);
            if (beam != null) beam.intensity = beamMax * k;
            if (hum != null)
            {
                hum.volume = 0.32f * Mathf.Clamp01(level * 1.5f) * AudioManager.MasterVolume;
                if (hum.volume > 0.001f && !hum.isPlaying) hum.Play();
                else if (hum.volume <= 0.001f && hum.isPlaying) hum.Stop();
            }
        }
    }
}
