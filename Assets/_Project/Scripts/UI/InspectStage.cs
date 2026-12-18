using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Off-screen "evidence table": a camera + light far below the hotel that renders one evidence model
    /// into a RenderTexture for the document viewer. The object slowly turns; the mouse spins it.
    /// </summary>
    public class InspectStage : MonoBehaviour
    {
        public static InspectStage I { get; private set; }
        public Camera cam;
        public Transform pivot;
        public string[] itemIds = new string[0];
        public GameObject[] prefabs = new GameObject[0];
        public float[] scales = new float[0];

        RenderTexture rt;
        GameObject current;
        float spin;

        void Awake()
        {
            I = this;
            rt = new RenderTexture(768, 768, 24, RenderTextureFormat.ARGB32) { name = "InspectRT", antiAliasing = 4 };
            if (cam != null) { cam.targetTexture = rt; cam.enabled = false; }
        }

        public RenderTexture Show(string itemId)
        {
            Hide();
            int idx = System.Array.IndexOf(itemIds, itemId);
            if (idx < 0 || prefabs[idx] == null || cam == null) return null;
            current = Instantiate(prefabs[idx], pivot);
            current.transform.localPosition = Vector3.zero;
            current.transform.localRotation = Quaternion.identity;
            foreach (var c in current.GetComponentsInChildren<Collider>()) Destroy(c);
            foreach (var c in current.GetComponentsInChildren<MonoBehaviour>()) Destroy(c);
            // fit into ~0.5 m and center
            var rends = current.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                var b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                float s = (idx < scales.Length && scales[idx] > 0 ? scales[idx] : 0.5f) / Mathf.Max(0.01f, b.size.magnitude);
                current.transform.localScale = Vector3.one * s;
                b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
                current.transform.position += pivot.position - b.center;
            }
            spin = 20f;
            cam.enabled = true;
            return rt;
        }

        public void Spin(float dx) { spin += dx * 2f; }

        public void Hide()
        {
            if (current != null) Destroy(current);
            current = null;
            if (cam != null) cam.enabled = false;
        }

        void Update()
        {
            if (current == null) return;
            spin += Time.unscaledDeltaTime * 18f;
            pivot.localRotation = Quaternion.Euler(18f, spin, 0);
        }
    }
}
