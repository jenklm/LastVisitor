using System.Collections;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>Light that idles with subtle noise and can flicker; frequency rises with fear level.</summary>
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        public static int Fear;               // 0..3, set by HorrorDirector
        public float baseIntensity = -1f;
        public bool ambientFlicker = true;
        [Range(0, 1)] public float sensitivity = 1f;

        Light l;
        float nextRandom;
        bool bursting;
        float dim = 1f;                     // multiplied (used by ending "lights out")

        void Awake()
        {
            l = GetComponent<Light>();
            if (baseIntensity < 0) baseIntensity = l.intensity;
            nextRandom = Time.time + Random.Range(8f, 30f);
        }

        void Update()
        {
            if (bursting) return;
            float n = Mathf.PerlinNoise(Time.time * 0.7f, transform.position.x) * 0.06f;
            l.intensity = baseIntensity * dim * (0.97f + n);
            if (!ambientFlicker || Fear <= 0) return;
            if (Time.time > nextRandom)
            {
                float k = MenuUI.HorrorIntensity * sensitivity;
                nextRandom = Time.time + Random.Range(40f, 90f) / Mathf.Max(1, Fear);
                if (Random.value < 0.6f * k) Burst(Random.Range(0.3f, 1.2f));
            }
        }

        public void SetDim(float d) { dim = d; }

        public void Burst(float duration)
        {
            if (!gameObject.activeInHierarchy) return;
            StopAllCoroutines();
            StartCoroutine(BurstRoutine(duration));
        }

        IEnumerator BurstRoutine(float duration)
        {
            bursting = true;
            float t = 0;
            while (t < duration)
            {
                l.intensity = Random.value < 0.45f ? baseIntensity * dim * Random.Range(0f, 0.25f) : baseIntensity * dim;
                float w = Random.Range(0.03f, 0.12f);
                t += w;
                yield return new WaitForSeconds(w);
            }
            l.intensity = baseIntensity * dim;
            bursting = false;
        }

        public IEnumerator FadeOut(float dur)
        {
            bursting = true;
            float from = l.intensity, t = 0;
            AudioManager.PlayAt("sfx_lights_off", transform.position, 0.6f, 20f);
            while (t < dur) { t += Time.deltaTime; l.intensity = Mathf.Lerp(from, 0, t / dur); yield return null; }
            l.intensity = 0;
        }
    }
}
