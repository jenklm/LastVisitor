using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Data-driven interactable. Looks up <see cref="InteractionDef"/> by id in the case data and runs the
    /// first case whose condition passes: shows text or a document, plays a sound, applies effects.
    /// Optional sparkle marks objects that still hold an uncollected item.
    /// </summary>
    public class Interactable : MonoBehaviour, IInteractable
    {
        public string interactionId;
        [Tooltip("Item id: while not collected (and interaction available) a soft glow marker is shown.")]
        public string sparkleItem;
        [Tooltip("Extra condition for the sparkle (e.g. phase>=Investigation).")]
        public string sparkleCond = "";
        public Vector3 sparkleOffset = new Vector3(0, 0.15f, 0);

        GameObject sparkle;
        InteractionDef def;

        InteractionDef Def
        {
            get
            {
                if (def == null && CaseManager.I != null) def = CaseManager.I.Interaction(interactionId);
                return def;
            }
        }

        public string Prompt => Def != null ? Def.prompt : "조사하기";

        public bool CanInteract => FirstCase() != null && (PlayerArms.I == null || !PlayerArms.I.Busy);

        CaseDef FirstCase()
        {
            var d = Def;
            if (d == null || CaseManager.I == null) return null;
            foreach (var c in d.cases) if (CaseManager.I.Check(c.cond)) return c;
            return null;
        }

        public void Interact()
        {
            var c = FirstCase();
            if (c == null) return;
            var arms = PlayerArms.I;
            if (arms != null && !noReach)
            {
                var col = GetComponentInChildren<Collider>();
                Vector3 eye = FirstPersonController.I != null ? FirstPersonController.I.Cam.transform.position : transform.position;
                Vector3 p = col != null ? col.ClosestPoint(eye) : transform.position;
                if (col != null && (p - col.bounds.center).magnitude < 0.01f) p = col.bounds.center;
                arms.Reach(p, () => Run(c));
            }
            else Run(c);
        }

        [Tooltip("Interactions that are not touched (looking at something far away, listening at a door).")]
        public bool noReach;

        public static void Run(CaseDef c)
        {
            if (!string.IsNullOrEmpty(c.sound)) AudioManager.Play2D(c.sound);
            var cm = CaseManager.I;
            if (!string.IsNullOrEmpty(c.doc))
            {
                var item = cm.Item(c.doc);
                GameUI.I.ShowDocument(item, () => cm.Apply(c.effects), !string.IsNullOrEmpty(c.text) ? c.text : null);
            }
            else if (!string.IsNullOrEmpty(c.text))
            {
                GameUI.I.ShowExamine(c.text);
                cm.Apply(c.effects);
            }
            else cm.Apply(c.effects);
        }

        void Start()
        {
            if (!string.IsNullOrEmpty(sparkleItem)) sparkle = MakeSparkle(transform, sparkleOffset);
        }

        void Update()
        {
            if (sparkle == null || CaseManager.I == null) return;
            bool show = !CaseManager.I.Has(sparkleItem) && CanInteract && CaseManager.I.Check(sparkleCond);
            if (sparkle.activeSelf != show) sparkle.SetActive(show);
            if (show)
            {
                float s = 0.025f + Mathf.Sin(Time.time * 3f) * 0.008f;
                sparkle.transform.localScale = Vector3.one * s;
            }
        }

        static Material sparkleMat;

        public static GameObject MakeSparkle(Transform parent, Vector3 offset)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Sparkle";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            go.transform.localScale = Vector3.one * 0.03f;
            if (sparkleMat == null) sparkleMat = Resources.Load<Material>("Materials/M_Sparkle");
            if (sparkleMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Unlit/Color");
                sparkleMat = new Material(sh);
                var col = new Color(1f, 0.85f, 0.55f, 1f);
                if (sparkleMat.HasProperty("_BaseColor")) sparkleMat.SetColor("_BaseColor", col);
                if (sparkleMat.HasProperty("_Color")) sparkleMat.SetColor("_Color", col);
            }
            go.GetComponent<Renderer>().sharedMaterial = sparkleMat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
