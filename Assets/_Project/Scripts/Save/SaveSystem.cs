using System;
using System.IO;
using UnityEngine;

namespace LastVisitor
{
    [Serializable]
    public class SaveData
    {
        public string caseId;
        public int phase;
        public string time;
        public string objective;
        public string[] flags = new string[0];
        public string[] items = new string[0];
        public float px, py, pz, yaw;
        public string savedAt;
    }

    /// <summary>Single-slot local JSON save in persistentDataPath.</summary>
    public static class SaveSystem
    {
        static string PathFor(string caseId) => System.IO.Path.Combine(Application.persistentDataPath, $"save_{caseId}.json");
        public static string CurrentCase = "ep01";

        public static bool HasSave => File.Exists(PathFor(CurrentCase));

        public static void Save(CaseManager cm, Transform player)
        {
            try
            {
                var d = new SaveData
                {
                    caseId = cm.Data.caseId,
                    phase = (int)cm.Phase,
                    time = cm.StoryTime,
                    objective = cm.Objective,
                    flags = new System.Collections.Generic.List<string>(cm.Flags).ToArray(),
                    items = new System.Collections.Generic.List<string>(cm.Collected).ToArray(),
                    px = player.position.x, py = player.position.y, pz = player.position.z,
                    yaw = player.eulerAngles.y,
                    savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
                };
                File.WriteAllText(PathFor(CurrentCase), JsonUtility.ToJson(d, true));
            }
            catch (Exception e) { Debug.LogWarning("[Save] failed: " + e.Message); }
        }

        public static SaveData Load()
        {
            try
            {
                var p = PathFor(CurrentCase);
                if (!File.Exists(p)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(p));
            }
            catch (Exception e) { Debug.LogWarning("[Save] load failed: " + e.Message); return null; }
        }

        public static void Delete()
        {
            var p = PathFor(CurrentCase);
            if (File.Exists(p)) File.Delete(p);
        }
    }
}
