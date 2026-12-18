using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Scene object registry by string id. The scene builder only tags objects with
    /// <see cref="WorldId"/>; runtime systems look them up here (no hard references needed).
    /// </summary>
    public static class World
    {
        static readonly Dictionary<string, WorldId> map = new Dictionary<string, WorldId>();

        public static void Register(WorldId w)
        {
            if (string.IsNullOrEmpty(w.id)) return;
            map[w.id] = w;
        }

        public static void Unregister(WorldId w)
        {
            if (map.TryGetValue(w.id, out var cur) && cur == w) map.Remove(w.id);
        }

        public static GameObject Get(string id)
        {
            if (map.TryGetValue(id, out var w) && w != null) return w.gameObject;
            return null;
        }

        public static Transform T(string id)
        {
            var g = Get(id);
            if (g == null) Debug.LogWarning("[World] missing id: " + id);
            return g != null ? g.transform : null;
        }

        public static T Comp<T>(string id) where T : Component
        {
            var g = Get(id);
            return g != null ? g.GetComponent<T>() : null;
        }

        public static void SetActive(string id, bool on)
        {
            var g = Get(id);
            if (g != null && g.activeSelf != on) g.SetActive(on);
        }
    }
}
