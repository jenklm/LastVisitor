using System.Collections;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Keeps the hotel alive: rain streaks running down the windows, lightning + thunder,
    /// wall clocks following story time (the 2F clock stops at 21:12), a TV flickering behind 202.
    /// All references are wired by HotelSceneBuilder.
    /// </summary>
    public class Ambience : MonoBehaviour
    {
        public static Ambience I { get; private set; }

        [Header("Rain on glass")]
        public Renderer[] rainStreaks = new Renderer[0];
        public Renderer[] windows = new Renderer[0];
        [Header("Lightning")]
        public Light[] lightning = new Light[0];
        public Vector2 interval = new Vector2(16f, 38f);
        public bool lightningEnabled = true;          // EP.02 (snow) turns the storm off
        public float stoppedAtMinutes = 21 * 60 + 12; // where the stopping clocks freeze after the incident
        [Header("Clocks")]
        public Transform[] hourHands = new Transform[0];
        public Transform[] minuteHands = new Transform[0];
        public bool[] stopsAtIncident = new bool[0];
        public AudioSource[] clockTicks = new AudioSource[0];
        [Header("TV behind 202")]
        public Light tvLight;
        public Renderer tvSpill;

        MaterialPropertyBlock mpb;
        float nextFlash, flash, sinceTimeChange;
        string lastTime = "";
        static readonly int BaseST = Shader.PropertyToID("_BaseMap_ST");
        static readonly int Emis = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseCol = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            I = this;
            mpb = new MaterialPropertyBlock();
            nextFlash = Time.time + Random.Range(7f, 12f);
            foreach (var l in lightning) if (l != null) { l.intensity = 0; l.enabled = false; }
        }

        /// <summary>Trigger a lightning flash now (thunder follows after a short delay).</summary>
        public static void Flash(float strength = 1f, bool thunder = true)
        {
            if (I != null) I.StartCoroutine(I.FlashRoutine(strength, thunder));
        }

        IEnumerator FlashRoutine(float strength, bool thunder)
        {
            float[] pulses = { 1f, 0.25f, 0.8f, 0f };
            float[] gaps = { 0.06f, 0.05f, 0.09f, 0f };
            for (int i = 0; i < pulses.Length; i++)
            {
                flash = pulses[i] * strength;
                yield return new WaitForSeconds(gaps[i]);
            }
            if (thunder)
            {
                yield return new WaitForSeconds(Random.Range(0.4f, 1.6f));
                AudioManager.Play2D("sfx_thunder_" + Random.Range(1, 3), Random.Range(0.45f, 0.8f) * strength);
            }
        }

        void Update()
        {
            // ---- lightning
            if (lightningEnabled && Time.time > nextFlash)
            {
                nextFlash = Time.time + Random.Range(interval.x, interval.y);
                Flash(Random.Range(0.6f, 1f));
            }
            flash = Mathf.MoveTowards(flash, 0, Time.deltaTime * 6f);
            foreach (var l in lightning)
            {
                if (l == null) continue;
                l.enabled = flash > 0.01f;
                l.intensity = flash * 9f;
            }

            // ---- windows: emission spike on flash
            foreach (var r in windows)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor(Emis, Color.white * (0.6f + flash * 3f));
                r.SetPropertyBlock(mpb);
            }
            // ---- rain streaks: scroll down, a little wobble per window
            for (int i = 0; i < rainStreaks.Length; i++)
            {
                var r = rainStreaks[i];
                if (r == null) continue;
                r.GetPropertyBlock(mpb);
                float off = Time.time * (0.11f + (i % 3) * 0.02f);
                mpb.SetVector(BaseST, new Vector4(1f, 1f, Mathf.Sin(Time.time * 0.3f + i) * 0.01f + i * 0.37f, off));
                mpb.SetColor(BaseCol, new Color(1, 1, 1, 0.35f + flash * 0.8f));
                r.SetPropertyBlock(mpb);
            }

            // ---- clocks
            var cm = CaseManager.I;
            if (cm != null)
            {
                if (cm.StoryTime != lastTime) { lastTime = cm.StoryTime; sinceTimeChange = 0; }
                sinceTimeChange += Time.deltaTime;
                float storyMin = Minutes(cm.StoryTime) + Mathf.Min(sinceTimeChange / 60f, 4f);
                bool afterIncident = cm.Phase >= Phase.Incident;
                for (int i = 0; i < minuteHands.Length; i++)
                {
                    bool stopped = afterIncident && i < stopsAtIncident.Length && stopsAtIncident[i];
                    float m = stopped ? stoppedAtMinutes : storyMin;
                    float mm = m % 60f, hh = (m / 60f) % 12f;
                    if (minuteHands[i] != null) minuteHands[i].localRotation = Quaternion.Euler(0, 0, mm * 6f);
                    if (i < hourHands.Length && hourHands[i] != null) hourHands[i].localRotation = Quaternion.Euler(0, 0, hh * 30f);
                    if (i < clockTicks.Length && clockTicks[i] != null && clockTicks[i].enabled == stopped) clockTicks[i].enabled = !stopped;
                }
            }

            // ---- TV
            if (tvLight != null)
            {
                float n = Mathf.PerlinNoise(Time.time * 3.1f, 0.3f);
                float cut = Mathf.PerlinNoise(Time.time * 0.6f, 7.1f) > 0.72f ? 0.25f : 1f;
                tvLight.intensity = (0.25f + n * 0.75f) * cut * 0.9f;
                tvLight.color = Color.Lerp(new Color(0.5f, 0.65f, 1f), new Color(0.85f, 0.9f, 1f), Mathf.PerlinNoise(Time.time * 1.7f, 2f));
                if (tvSpill != null)
                {
                    tvSpill.GetPropertyBlock(mpb);
                    mpb.SetColor(BaseCol, new Color(1, 1, 1, (0.3f + n * 0.7f) * cut));
                    tvSpill.SetPropertyBlock(mpb);
                }
            }
        }

        static float Minutes(string hhmm)
        {
            if (string.IsNullOrEmpty(hhmm)) return 20 * 60 + 30;
            var p = hhmm.Split(':');
            int.TryParse(p[0], out int h);
            int m = 0; if (p.Length > 1) int.TryParse(p[1], out m);
            return h * 60 + m;
        }
    }
}
