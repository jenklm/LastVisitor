using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// Instantiates an imported humanoid FBX (Art/Characters/&lt;id&gt;/npc_&lt;id&gt;.fbx — Microsoft Rocketbox, MIT)
    /// under an NPC root, scales it to the character's height, builds URP materials from its textures,
    /// maps the Biped bones onto NPCController's joints, adds a FaceController and captures the bind pose.
    /// </summary>
    public static class CharacterRig
    {
        public const string Dir = ModelLibrary.Root + "/Art/Characters";
        const string MatDir = ModelLibrary.MatDir + "/Characters";

        public static bool HasModel(string id) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{id}/npc_{id}.fbx") != null;

        // resting expression per person (blend shape = weight)
        static readonly Dictionary<string, string[]> Expressions = new Dictionary<string, string[]>
        {
            { "manager",  new[] { "AK_36_MouthPressLeft=22", "AK_37_MouthPressRight=22", "AK_01_BrowDownLeft=10", "AK_02_BrowDownRight=10" } },
            { "guest",    new[] { "AK_30_MouthFrownLeft=28", "AK_31_MouthFrownRight=28", "AK_01_BrowDownLeft=35", "AK_02_BrowDownRight=35", "AK_19_EyeSquintLeft=18", "AK_20_EyeSquintRight=18" } },
            { "cleaner",  new[] { "AK_03_BrowInnerUp=55", "AK_30_MouthFrownLeft=18", "AK_31_MouthFrownRight=18", "AK_36_MouthPressLeft=15", "AK_37_MouthPressRight=15" } },
            { "stranger", new[] { "AU_41_LidDroop=30", "AK_36_MouthPressLeft=10", "AK_37_MouthPressRight=10" } },
            { "victim",   new[] { "AK_01_BrowDownLeft=25", "AK_02_BrowDownRight=25", "AK_36_MouthPressLeft=12", "AK_37_MouthPressRight=12" } },
            // EP.02
            { "owner",    new[] { "AK_36_MouthPressLeft=30", "AK_37_MouthPressRight=30", "AK_03_BrowInnerUp=12", "AU_41_LidDroop=12" } },
            { "parttime", new[] { "AK_03_BrowInnerUp=35", "AK_19_EyeSquintLeft=10", "AK_20_EyeSquintRight=10", "AK_30_MouthFrownLeft=10", "AK_31_MouthFrownRight=10" } },
            { "trucker",  new[] { "AK_01_BrowDownLeft=40", "AK_02_BrowDownRight=40", "AK_30_MouthFrownLeft=22", "AK_31_MouthFrownRight=22" } },
            { "victim2",  new[] { "AU_41_LidDroop=28", "AK_01_BrowDownLeft=18", "AK_02_BrowDownRight=18", "AK_36_MouthPressLeft=10", "AK_37_MouthPressRight=10" } },
            // EP.03
            { "owner3",   new[] { "AK_36_MouthPressLeft=26", "AK_37_MouthPressRight=26", "AK_03_BrowInnerUp=22", "AU_41_LidDroop=10" } },
            { "cleaner3", new[] { "AK_03_BrowInnerUp=40", "AK_30_MouthFrownLeft=12", "AK_31_MouthFrownRight=12" } },
            { "critic",   new[] { "AK_01_BrowDownLeft=22", "AK_02_BrowDownRight=22", "AK_30_MouthFrownLeft=14", "AK_37_MouthPressRight=20", "AU_41_LidDroop=16" } },
            { "victim3",  new[] { "AU_41_LidDroop=30", "AK_03_BrowInnerUp=20", "AK_36_MouthPressLeft=12", "AK_37_MouthPressRight=12" } },
        };

        // per-person material tint (base colour multiplier): skin, clothes
        static readonly Dictionary<string, (Color head, Color body)> Tints = new Dictionary<string, (Color, Color)>
        {
            { "stranger", (new Color(0.86f, 0.90f, 0.98f), new Color(0.42f, 0.42f, 0.46f)) },
            { "guest",    (new Color(0.96f, 0.93f, 0.90f), new Color(0.92f, 0.90f, 0.86f)) },
            { "cleaner",  (new Color(1f, 0.97f, 0.95f), new Color(0.95f, 0.93f, 0.90f)) },
            { "owner",    (new Color(0.97f, 0.94f, 0.90f), new Color(0.88f, 0.86f, 0.82f)) },
            { "trucker",  (new Color(0.95f, 0.90f, 0.86f), new Color(0.90f, 0.88f, 0.86f)) },
            { "victim2",  (new Color(0.92f, 0.90f, 0.88f), new Color(0.80f, 0.80f, 0.82f)) },
            { "owner3",   (new Color(0.98f, 0.95f, 0.93f), new Color(0.82f, 0.80f, 0.80f)) },
            { "cleaner3", (new Color(1f, 0.97f, 0.94f), new Color(0.92f, 0.90f, 0.86f)) },
            { "critic",   (new Color(0.96f, 0.93f, 0.90f), new Color(0.86f, 0.84f, 0.82f)) },
            { "victim3",  (new Color(0.93f, 0.90f, 0.88f), new Color(0.84f, 0.82f, 0.80f)) },
        };

        public static Transform Setup(NPCController npc, Transform root, string id, float height)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{id}/npc_{id}.fbx");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "Model";
            inst.transform.SetParent(body, false);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;

            // ---- scale to height (bind pose bounds)
            var rends = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var smr = rends.Length > 0 ? rends[0] : null;
            if (smr != null)
            {
                var b = smr.bounds;
                float h = b.size.y;
                if (h > 0.1f) inst.transform.localScale = Vector3.one * (height / h);
                // face +Z of the root: toes point forward
                var foot = Find(inst.transform, "Bip01 L Foot"); var toe = Find(inst.transform, "Bip01 L Toe0");
                if (foot != null && toe != null)
                {
                    var fwd = toe.position - foot.position; fwd.y = 0;
                    if (fwd.sqrMagnitude > 1e-6f) inst.transform.rotation = Quaternion.FromToRotation(fwd.normalized, root.forward) * inst.transform.rotation;
                }
                // feet on the floor
                b = smr.bounds;
                inst.transform.position += new Vector3(0, body.position.y - b.min.y, 0);
                smr.updateWhenOffscreen = true;
                smr.quality = SkinQuality.Bone4;
            }

            // ---- materials
            ModelLibrary.EnsureFolder(MatDir);
            foreach (var r in rends)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = (mats[i] != null ? mats[i].name : "").ToLower();
                    string kind = n.Contains("glasses") ? "glasses" : n.Contains("opacity") ? "opacity" : n.Contains("head") ? "head" : "body";
                    mats[i] = Material(id, kind);
                }
                r.sharedMaterials = mats;
            }

            // ---- bones
            Transform F(string n) => Find(inst.transform, n);
            npc.body = body;
            npc.torso = F("Bip01 Spine1") ?? F("Bip01 Spine");
            npc.head = F("Bip01 Head");
            npc.eyes = null;
            npc.upperArmL = F("Bip01 L UpperArm"); npc.foreArmL = F("Bip01 L Forearm"); npc.handL = F("Bip01 L Hand");
            npc.upperArmR = F("Bip01 R UpperArm"); npc.foreArmR = F("Bip01 R Forearm"); npc.handR = F("Bip01 R Hand");
            npc.thighL = F("Bip01 L Thigh"); npc.shinL = F("Bip01 L Calf"); npc.footL = F("Bip01 L Foot");
            npc.thighR = F("Bip01 R Thigh"); npc.shinR = F("Bip01 R Calf"); npc.footR = F("Bip01 R Foot");
            npc.CaptureBind();

            // ---- face
            var face = root.gameObject.AddComponent<FaceController>();
            face.smr = smr;
            face.expression = Expressions.TryGetValue(id, out var ex) ? ex : new string[0];
            npc.face = face;
            face.Init();
            return body;
        }

        static Transform Find(Transform root, string n)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name.EndsWith(n)) return t;
            return null;
        }

        static Material Material(string id, string kind)
        {
            var m = ModelLibrary.GetOrCreateMat($"{MatDir}/{id}_{kind}.mat");
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/{id}/{id}_{n}.png");
            Color tint = Color.white;
            if (Tints.TryGetValue(id, out var tt)) tint = kind == "head" ? tt.head : kind == "body" ? tt.body : Color.white;
            if (id == "player")
            {
                // first-person arms: the body texture's alpha keeps only the arms; the head is clipped away entirely
                if (kind == "body")
                {
                    ModelLibrary.SetupLit(m, Color.white, 0f, 0.22f, T("body_color"), Vector2.one);
                    var nm = T("body_normal");
                    if (nm != null) { m.SetTexture("_BumpMap", nm); m.EnableKeyword("_NORMALMAP"); }
                    ModelLibrary.SetAlphaClip(m, 0.5f);
                }
                else
                {
                    ModelLibrary.SetupLit(m, new Color(1, 1, 1, 0), 0f, 0.2f, null, Vector2.one);
                    ModelLibrary.SetAlphaClip(m, 0.5f);
                    m.SetColor("_BaseColor", new Color(1, 1, 1, 0));
                }
                EditorUtility.SetDirty(m);
                return m;
            }
            if (kind == "glasses")
            {
                // spectacles (owner3): thin frames from the glasses opacity map, lenses clipped away
                ModelLibrary.SetupLit(m, new Color(0.12f, 0.11f, 0.10f), 0.6f, 0.7f, T("glasses"), Vector2.one);
                ModelLibrary.SetAlphaClip(m, 0.5f);
                m.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(m);
                return m;
            }
            if (kind == "opacity")
            {
                ModelLibrary.SetupLit(m, Color.white, 0f, 0.35f, T("opacity"), Vector2.one);
                ModelLibrary.SetAlphaClip(m, 0.45f);
                m.SetFloat("_Cull", 0f);                      // hair cards are single-sided in the file
                m.SetFloat("_ReceiveShadows", 1f);
                if (id == "stranger") m.SetColor("_BaseColor", new Color(0.7f, 0.7f, 0.75f));
            }
            else
            {
                ModelLibrary.SetupLit(m, tint, 0f, kind == "head" ? 0.42f : 0.22f, T(kind + "_color"), Vector2.one);
                var nm = T(kind + "_normal");
                if (nm != null) { m.SetTexture("_BumpMap", nm); m.SetFloat("_BumpScale", kind == "head" ? 0.8f : 1f); m.EnableKeyword("_NORMALMAP"); }
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
