using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Loads every clip in Resources/Audio by file name and plays them. Static helpers so any
    /// system can play a sound without holding references.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager I { get; private set; }
        public static float MasterVolume = 1f;
        /// <summary>Editor-only silent switch: while &lt;project&gt;/Playtest/silent.flag exists, nothing is audible (quiet testing).</summary>
        public static readonly bool Silent = Application.isEditor &&
            System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", "Playtest", "silent.flag"));
        static float Effective => Silent ? 0f : MasterVolume;

        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sfx2D, rain, room, drone, music, wind;
        float droneTarget, rainTarget = 0.35f, musicTarget, windTarget;

        void Awake()
        {
            I = this;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
            sfx2D = gameObject.AddComponent<AudioSource>();
            rain = MakeLoop("amb_rain_loop", 0.35f);
            room = MakeLoop("amb_roomtone_loop", 0.25f);
            drone = MakeLoop("amb_drone_loop", 0f);
            music = MakeLoop("music_title_loop", 0f);
            wind = MakeLoop("amb_wind_loop", 0f);
            AudioListener.volume = Effective;
            if (Silent) { AudioListener.pause = true; Debug.Log("[Audio] silent.flag → muted"); }
        }

        AudioSource MakeLoop(string clip, float vol)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.clip = Clip(clip); s.loop = true; s.volume = vol; s.playOnAwake = false;
            if (s.clip != null) s.Play();
            return s;
        }

        void Update()
        {
            AudioListener.volume = Effective;
            drone.volume = Mathf.MoveTowards(drone.volume, droneTarget, Time.unscaledDeltaTime * 0.15f);
            rain.volume = Mathf.MoveTowards(rain.volume, rainTarget, Time.unscaledDeltaTime * 0.2f);
            music.volume = Mathf.MoveTowards(music.volume, musicTarget, Time.unscaledDeltaTime * 0.25f);
            wind.volume = Mathf.MoveTowards(wind.volume, windTarget, Time.unscaledDeltaTime * 0.2f);
        }

        public AudioClip Clip(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            clips.TryGetValue(name, out var c);
            if (c == null) Debug.LogWarning("[Audio] missing clip " + name);
            return c;
        }

        // ------------------------------------------------------------ static API
        public static void Play2D(string name, float vol = 1f)
        {
            if (I == null) return;
            var c = I.Clip(name);
            if (c != null) I.sfx2D.PlayOneShot(c, vol);
        }

        public static void PlayAt(string name, Vector3 pos, float vol = 1f, float maxDist = 15f)
        {
            if (I == null) return;
            var c = I.Clip(name);
            if (c == null) return;
            var go = new GameObject("sfx_" + name);
            go.transform.position = pos;
            var s = go.AddComponent<AudioSource>();
            s.clip = c; s.volume = vol; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 1f; s.maxDistance = maxDist; s.dopplerLevel = 0;
            s.Play();
            Destroy(go, c.length + 0.1f);
        }

        /// <summary>Fear level 0..3 drives the horror drone.</summary>
        public static void SetFear(int level)
        {
            if (I == null) return;
            I.droneTarget = level <= 0 ? 0f : 0.12f + 0.12f * level;
        }

        public static void SetRain(float v) { if (I != null) I.rainTarget = v; }
        /// <summary>EP.02: blizzard outside (0 = none). Fades in/out like the rain.</summary>
        public static void SetWind(float v) { if (I != null) I.windTarget = v; }
        public static void SetMusic(bool on) { if (I != null) I.musicTarget = on ? 0.6f : 0f; }
    }
}
