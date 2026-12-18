using UnityEngine;

namespace LastVisitor
{
    /// <summary>Registers every WorldId in the scene, including inactive ones, before anything else runs.</summary>
    [DefaultExecutionOrder(-200)]
    public class WorldIndex : MonoBehaviour
    {
        void Awake()
        {
            foreach (var w in FindObjectsByType<WorldId>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                World.Register(w);
        }
    }
}
