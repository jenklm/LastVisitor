using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// Converts the procedural model JSONs (Tools/models.py) into Unity Mesh assets, URP materials and prefabs.
    /// Menu: 마지막 방문자/1. 모델, 머티리얼 생성
    /// </summary>
    public static class ModelLibrary
    {
        public const string Root = "Assets/_Project";
        public const string DataDir = Root + "/Art/ModelData";
        public const string MeshDir = Root + "/Art/Meshes";
        public const string MatDir = Root + "/Art/Materials";
        public const string PrefabDir = Root + "/Prefabs/Models";

        [Serializable] public class SubJson { public string mat; public int[] tri; }
        [Serializable] public class ShapeJson { public string name; public int[] i; public float[] d; }
        [Serializable] public class MeshJson
        {
            public string name; public float[] v; public float[] n; public float[] uv; public SubJson[] sub;
            // skinned characters (Tools/mh/mh_chars.py)
            public bool skinned; public string[] bones; public int[] bi; public float[] bw; public ShapeJson[] shapes;
        }
        [Serializable] public class PalEntry { public string name; public float r, g, b, metallic, smooth, emission; }
        [Serializable] public class PalJson { public PalEntry[] mats; }
        [Serializable] public class RigEntry
        {
            public string id; public float[] neck, eyes, shoulderL, shoulderR, elbow, hipL, hipR, knee; public float height;
            public bool skinned; public float[] elbowL, elbowR, kneeL, kneeR;
        }
        [Serializable] public class RigJson { public RigEntry[] rigs; }

        static Shader lit;
        public static Shader Lit
        {
            get
            {
                if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
                if (lit == null) { Debug.LogError("URP Lit shader not found. Is the project using URP?"); lit = Shader.Find("Standard"); }
                return lit;
            }
        }

        [MenuItem("마지막 방문자/1. 모델 · 머티리얼 생성", priority = 1)]
        public static void BuildAll()
        {
            EnsureFolder(MeshDir); EnsureFolder(MatDir + "/Palette"); EnsureFolder(PrefabDir);
            BuildPalette();
            int n = 0;
            foreach (var path in Directory.GetFiles(DataDir, "*.json"))
            {
                var file = Path.GetFileNameWithoutExtension(path);
                if (file.StartsWith("_")) continue;
                if (file.StartsWith("npc_") && CharacterRig.HasModel(file.Split('_')[1])) continue;   // imported FBX character instead
                var mj = JsonUtility.FromJson<MeshJson>(File.ReadAllText(path));
                var mesh = BuildMesh(mj);
                var mats = new Material[mj.sub.Length];
                for (int i = 0; i < mj.sub.Length; i++) mats[i] = MatFor(mj.sub[i].mat);
                if (!file.StartsWith("npc_")) MakePrefab(file, mesh, mats);
                n++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[마지막 방문자] 모델 {n}개 생성 완료");
        }

        // ------------------------------------------------------------ meshes
        static Mesh BuildMesh(MeshJson mj)
        {
            string path = $"{MeshDir}/{mj.name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = mj.name;
            int vc = mj.v.Length / 3;
            var verts = new Vector3[vc]; var norms = new Vector3[vc]; var uvs = new Vector2[vc];
            for (int i = 0; i < vc; i++)
            {
                verts[i] = new Vector3(mj.v[i * 3], mj.v[i * 3 + 1], mj.v[i * 3 + 2]);
                norms[i] = new Vector3(mj.n[i * 3], mj.n[i * 3 + 1], mj.n[i * 3 + 2]);
                uvs[i] = new Vector2(mj.uv[i * 2], mj.uv[i * 2 + 1]);
            }
            if (vc > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = verts; mesh.normals = norms; mesh.uv = uvs;
            mesh.subMeshCount = mj.sub.Length;
            for (int s = 0; s < mj.sub.Length; s++) mesh.SetTriangles(mj.sub[s].tri, s);
            if (mj.skinned && mj.bi != null && mj.bi.Length == vc * 4)
            {
                var bw = new BoneWeight[vc];
                for (int i = 0; i < vc; i++)
                {
                    bw[i] = new BoneWeight
                    {
                        boneIndex0 = mj.bi[i * 4], boneIndex1 = mj.bi[i * 4 + 1], boneIndex2 = mj.bi[i * 4 + 2], boneIndex3 = mj.bi[i * 4 + 3],
                        weight0 = mj.bw[i * 4], weight1 = mj.bw[i * 4 + 1], weight2 = mj.bw[i * 4 + 2], weight3 = mj.bw[i * 4 + 3]
                    };
                }
                mesh.boneWeights = bw;
                var bp = new Matrix4x4[mj.bones.Length];
                for (int i = 0; i < bp.Length; i++) bp[i] = Matrix4x4.identity;   // real bind poses are set by the scene builder
                mesh.bindposes = bp;
                mesh.ClearBlendShapes();
                if (mj.shapes != null)
                    foreach (var sh in mj.shapes)
                    {
                        var dv = new Vector3[vc];
                        for (int k = 0; k < sh.i.Length; k++) dv[sh.i[k]] = new Vector3(sh.d[k * 3], sh.d[k * 3 + 1], sh.d[k * 3 + 2]);
                        mesh.AddBlendShapeFrame(sh.name, 100f, dv, null, null);
                    }
            }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        public static Mesh LoadMesh(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshDir}/{name}.asset");
            if (m == null) Debug.LogError("Mesh not found: " + name + " (run menu 1 first)");
            return m;
        }

        public static Material[] MaterialsFor(string meshName)
        {
            var path = $"{DataDir}/{meshName}.json";
            var mj = JsonUtility.FromJson<MeshJson>(File.ReadAllText(path));
            var mats = new Material[mj.sub.Length];
            for (int i = 0; i < mj.sub.Length; i++) mats[i] = MatFor(mj.sub[i].mat);
            return mats;
        }

        public static string[] BonesFor(string meshName)
        {
            var mj = JsonUtility.FromJson<MeshJson>(File.ReadAllText($"{DataDir}/{meshName}.json"));
            return mj.bones;
        }

        public static bool HasMesh(string name) => File.Exists($"{DataDir}/{name}.json");

        /// <summary>"T:Name" = textured character material (Art/Textures/Characters/Name.png), otherwise a palette colour.</summary>
        public static Material MatFor(string name)
        {
            if (!name.StartsWith("T:")) return PaletteMat(name);
            string tex = name.Substring(2);
            EnsureFolder(MatDir + "/Characters");
            var m = GetOrCreateMat($"{MatDir}/Characters/{tex}.mat");
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Textures/Characters/{tex}.png");
            float smooth = tex.EndsWith("_Eye") ? 0.78f : tex.EndsWith("_Hair") || tex.EndsWith("_Curtain") || tex.EndsWith("_Locks") ? 0.42f : tex.EndsWith("_Skirt") ? 0.18f : 0.3f;
            SetupLit(m, Color.white, 0f, smooth, t, Vector2.one);
            EditorUtility.SetDirty(m);
            return m;
        }

        static void MakePrefab(string name, Mesh mesh, Material[] mats)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = mesh.bounds.center; bc.size = mesh.bounds.size;
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        public static GameObject LoadPrefab(string name)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
            if (p == null) Debug.LogError("Prefab not found: " + name);
            return p;
        }

        // ------------------------------------------------------------ materials
        static Dictionary<string, PalEntry> palette;

        static void BuildPalette()
        {
            palette = new Dictionary<string, PalEntry>();
            var pj = JsonUtility.FromJson<PalJson>(File.ReadAllText($"{DataDir}/_palette.json"));
            foreach (var e in pj.mats)
            {
                palette[e.name] = e;
                var m = GetOrCreateMat($"{MatDir}/Palette/{e.name}.mat");
                SetupLit(m, new Color(e.r, e.g, e.b), e.metallic, e.smooth, null, Vector2.one);
                if (e.emission > 0) SetEmission(m, new Color(e.r, e.g, e.b) * e.emission);
                EditorUtility.SetDirty(m);
            }
        }

        public static Material PaletteMat(string name)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Palette/{name}.mat");
            if (m == null)
            {
                if (palette == null) BuildPalette();
                m = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/Palette/{name}.mat");
            }
            return m;
        }

        public static Material GetOrCreateMat(string path, Shader shader = null)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
                m = new Material(shader != null ? shader : Lit);
                AssetDatabase.CreateAsset(m, path);
            }
            else if (shader != null && m.shader != shader) m.shader = shader;
            return m;
        }

        public static void SetupLit(Material m, Color c, float metallic, float smooth, Texture2D tex, Vector2 tiling)
        {
            if (m.shader != Lit) m.shader = Lit;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", tex); m.SetTextureScale("_BaseMap", tiling); }
                if (m.HasProperty("_MainTex")) { m.SetTexture("_MainTex", tex); m.SetTextureScale("_MainTex", tiling); }
            }
        }

        public static void SetEmission(Material m, Color c, Texture2D map = null)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c);
            if (map != null && m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", map);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        public static void SetAlphaClip(Material m, float cutoff)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }

        // ------------------------------------------------------------ rig
        public static Dictionary<string, RigEntry> LoadRigs()
        {
            var rj = JsonUtility.FromJson<RigJson>(File.ReadAllText($"{DataDir}/_rig.json"));
            var d = new Dictionary<string, RigEntry>();
            foreach (var r in rj.rigs) d[r.id] = r;
            return d;
        }

        public static Vector3 V(float[] a) => new Vector3(a[0], a[1], a[2]);

        // ------------------------------------------------------------ util
        public static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
