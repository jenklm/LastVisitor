using UnityEngine;

namespace LastVisitor
{
    /// <summary>Registers this object under an id. Works for inactive objects too (registered by WorldIndex at load).</summary>
    public class WorldId : MonoBehaviour
    {
        public string id;
        void Awake() { World.Register(this); }
        void OnDestroy() { World.Unregister(this); }
    }

}
