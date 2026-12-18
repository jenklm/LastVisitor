using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// Builds the whole Hotel Lumen scene from code: architecture (1F lobby/lounge/office, 2F corridor/rooms),
    /// furniture, interactables, NPCs, anchors, lights, post-processing, player and game managers.
    /// Menu: 마지막 방문자/2. 호텔 씬 생성   (or 0. 전체 자동 구성)
    /// Layout reference: Docs/02_아키텍처.md
    /// </summary>
    public static class HotelSceneBuilder
    {
        internal const string ScenePath = ModelLibrary.Root + "/Scenes/Hotel.unity";
        internal const string ArchMat = ModelLibrary.MatDir + "/Arch";
        internal const string TexDir = ModelLibrary.Root + "/Art/Textures";
        internal const float WallT = 0.2f;
        const float H1 = 3.4f;      // 1F ceiling
        internal const float Y2 = 10f;       // 2F floor height (separate level, reached by elevator)
        const float H2 = 3.0f;      // 2F ceiling
        internal const string INV = "phase>=Investigation";

        internal static Transform envRoot, lightRoot, anchorRoot, npcRoot;
        internal static Material mWall, mWainscot, mTrim, mTile, mCarpet, mWood, mCeiling, mPlaster, mRain, mBlack, mDark;

        internal struct Opening { public float c, w, h; public Opening(float c, float w, float h) { this.c = c; this.w = w; this.h = h; } }

        [MenuItem("마지막 방문자/0. 전체 자동 구성 (모델 + 씬)", priority = 0)]
        public static void BuildEverything()
        {
            ModelLibrary.BuildAll();
            Build();
        }

        [MenuItem("마지막 방문자/2. 호텔 씬 생성", priority = 2)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ModelLibrary.EnsureFolder(ModelLibrary.Root + "/Scenes");
            ModelLibrary.EnsureFolder(ArchMat);
            PrepareTextures();
            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            envRoot = new GameObject("Environment").transform;
            lightRoot = new GameObject("Lights").transform;
            anchorRoot = new GameObject("Anchors").transform;
            npcRoot = new GameObject("NPCs").transform;

            BuildLobby();
            BuildLounge();
            BuildOffice();
            Build2FShell();
            BuildRoom201();
            BuildRoom203();
            BuildLinenAndArchive();
            BuildAnchors();
            BuildElevatorCab();
            BuildLiveliness();
            BuildInspectStage();
            BuildNPCs();
            BuildRenderSettings();
            BuildPlayer();
            BuildManagers();

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[마지막 방문자] 호텔 씬 생성 완료 → " + ScenePath + "  (Play 버튼을 눌러 테스트)");
        }

        // ================================================================ materials & textures
        internal static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}.png");

        internal static void PrepareTextures()
        {
            foreach (var n in new[] { "T_StainDecal", "T_DustRing" })
            {
                var ti = AssetImporter.GetAtPath($"{TexDir}/{n}.png") as TextureImporter;
                if (ti != null && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
            }
            foreach (var n in new[] { "P_GroupPhoto_A", "P_GroupPhoto_B", "T_Notice", "T_HotelSign" })
            {
                var ti = AssetImporter.GetAtPath($"{TexDir}/{n}.png") as TextureImporter;
                if (ti != null && ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
            }
        }

        internal static Material Mat(string name, Color c, float smooth = 0.2f, string tex = null, float tileMeters = 1f, float metallic = 0f)
        {
            var m = ModelLibrary.GetOrCreateMat($"{ArchMat}/{name}.mat");
            ModelLibrary.SetupLit(m, c, metallic, smooth, tex != null ? Tex(tex) : null, Vector2.one / tileMeters);
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static Material TexQuadMat(string name, string tex, float emission = 0f, bool clip = false)
        {
            var m = ModelLibrary.GetOrCreateMat($"{ArchMat}/{name}.mat");
            ModelLibrary.SetupLit(m, Color.white, 0f, 0.15f, Tex(tex), Vector2.one);
            if (emission > 0) ModelLibrary.SetEmission(m, Color.white * emission, Tex(tex));
            if (clip) ModelLibrary.SetAlphaClip(m, 0.25f);
            EditorUtility.SetDirty(m);
            return m;
        }

        internal static void CreateMaterials()
        {
            mWall = Mat("M_Wallpaper", Color.white, 0.12f, "T_Wallpaper", 1.4f);
            mWainscot = Mat("M_Wainscot", Color.white, 0.35f, "T_Wainscot", 1.2f);
            mTrim = ModelLibrary.PaletteMat("Wood_Dark");
            mTile = Mat("M_LobbyTile", Color.white, 0.55f, "T_LobbyTile", 2.4f);
            mCarpet = Mat("M_Carpet", Color.white, 0.05f, "T_Carpet", 2.0f);
            mWood = Mat("M_WoodFloor", Color.white, 0.35f, "T_WoodFloor", 2.4f);
            mCeiling = Mat("M_Ceiling", new Color(0.75f, 0.72f, 0.66f), 0.05f, "T_Ceiling", 2f);
            mPlaster = Mat("M_Plaster", new Color(0.55f, 0.58f, 0.55f), 0.1f, "T_Ceiling", 2f);
            mBlack = Mat("M_Void", new Color(0.01f, 0.01f, 0.01f), 0f);
            mDark = Mat("M_StairDark", new Color(0.08f, 0.08f, 0.09f), 0.1f);
            mRain = TexQuadMat("M_WindowRain", "T_WindowRain", 0.6f);
            // sparkle (must live in Resources so builds include it)
            ModelLibrary.EnsureFolder(ModelLibrary.Root + "/Resources/Materials");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var sp = ModelLibrary.GetOrCreateMat(ModelLibrary.Root + "/Resources/Materials/M_Sparkle.mat", unlit);
            sp.SetColor("_BaseColor", new Color(1f, 0.85f, 0.55f));
            EditorUtility.SetDirty(sp);
            AssetDatabase.SaveAssets();
        }

        // ================================================================ geometry helpers
        /// <summary>Axis-aligned box with world-space UVs (textures tile continuously across pieces).</summary>
        internal static GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat, bool collider = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = BoxMesh(center, size);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = size; }
            go.isStatic = true;
            return go;
        }

        internal static Mesh BoxMesh(Vector3 c, Vector3 s)
        {
            var h = s * 0.5f;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var nn in normals)
            {
                Vector3 u = Mathf.Abs(nn.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 w = Vector3.Cross(nn, u);
                Vector3 fc = Vector3.Scale(nn, h);
                Vector3 hu = Vector3.Scale(u, h), hw = Vector3.Scale(w, h);
                Vector3[] q = { fc - hu - hw, fc + hu - hw, fc + hu + hw, fc - hu + hw };
                int b = v.Count;
                foreach (var p in q)
                {
                    v.Add(p); n.Add(nn);
                    Vector3 wp = p + c;
                    if (Mathf.Abs(nn.x) > 0.5f) uv.Add(new Vector2(wp.z, wp.y));
                    else if (Mathf.Abs(nn.y) > 0.5f) uv.Add(new Vector2(wp.x, wp.z));
                    else uv.Add(new Vector2(wp.x, wp.y));
                }
                // make sure cross(b-a, c-a) points along the outward normal (Unity front face)
                if (Vector3.Dot(Vector3.Cross(q[1] - q[0], q[2] - q[0]), nn) > 0)
                    tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
                else
                    tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
            }
            var m = new Mesh { name = "box" };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
            m.RecalculateBounds(); m.RecalculateTangents();
            return m;
        }

        /// <summary>Wall along X at fixed z (from x0 to x1) with door openings.</summary>
        static void WallX(Transform p, float z, float x0, float x1, float y0, float h, params Opening[] ops) => Wall(p, true, z, x0, x1, y0, h, mWall, true, ops);
        /// <summary>Wall along Z at fixed x (from z0 to z1) with door openings.</summary>
        static void WallZ(Transform p, float x, float z0, float z1, float y0, float h, params Opening[] ops) => Wall(p, false, x, z0, z1, y0, h, mWall, true, ops);

        internal static void Wall(Transform p, bool alongX, float fixedC, float a0, float a1, float y0, float h, Material mat, bool wainscot, Opening[] ops)
        {
            var list = new List<Opening>(ops);
            list.Sort((a, b) => a.c.CompareTo(b.c));
            float cur = a0;
            foreach (var o in list)
            {
                float l = o.c - o.w / 2, r = o.c + o.w / 2;
                if (l > cur + 0.01f) WallPiece(p, alongX, fixedC, cur, l, y0, y0 + h, mat, wainscot);
                WallPiece(p, alongX, fixedC, l, r, y0 + o.h, y0 + h, mat, false); // lintel
                cur = r;
            }
            if (a1 > cur + 0.01f) WallPiece(p, alongX, fixedC, cur, a1, y0, y0 + h, mat, wainscot);
        }

        internal static void WallPiece(Transform p, bool alongX, float fixedC, float a, float b, float yb, float yt, Material mat, bool wainscot)
        {
            float len = b - a, mid = (a + b) / 2, hh = yt - yb;
            Vector3 c = alongX ? new Vector3(mid, yb + hh / 2, fixedC) : new Vector3(fixedC, yb + hh / 2, mid);
            Vector3 s = alongX ? new Vector3(len, hh, WallT) : new Vector3(WallT, hh, len);
            Box(p, "Wall", c, s, mat);
            if (!wainscot) return;
            float wh = 1.0f;
            Vector3 wc = alongX ? new Vector3(mid, yb + wh / 2, fixedC) : new Vector3(fixedC, yb + wh / 2, mid);
            Vector3 ws = alongX ? new Vector3(len, wh, WallT + 0.05f) : new Vector3(WallT + 0.05f, wh, len);
            Box(p, "Wainscot", wc, ws, mWainscot, false);
            Vector3 rc = alongX ? new Vector3(mid, yb + wh + 0.02f, fixedC) : new Vector3(fixedC, yb + wh + 0.02f, mid);
            Vector3 rs = alongX ? new Vector3(len, 0.05f, WallT + 0.08f) : new Vector3(WallT + 0.08f, 0.05f, len);
            Box(p, "Rail", rc, rs, mTrim, false);
        }

        internal static void FloorCeil(Transform p, string name, float x0, float x1, float z0, float z1, float y, float h, Material floor)
        {
            Box(p, name + "_Floor", new Vector3((x0 + x1) / 2, y - 0.05f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.1f, z1 - z0), floor);
            Box(p, name + "_Ceiling", new Vector3((x0 + x1) / 2, y + h + 0.05f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.1f, z1 - z0), mCeiling);
        }

        internal static GameObject Place(string prefab, Transform parent, Vector3 pos, float yaw = 0, string name = null)
        {
            var pf = ModelLibrary.LoadPrefab(prefab);
            if (pf == null) return new GameObject("MISSING_" + prefab);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(pf);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            if (name != null) go.name = name;
            return go;
        }

        internal static Interactable Interact(GameObject go, string id, string sparkleItem = null, string sparkleCond = "", float sparkleY = -1)
        {
            var it = go.AddComponent<Interactable>();
            it.interactionId = id;
            it.sparkleItem = sparkleItem;
            it.sparkleCond = sparkleCond;
            var bc = go.GetComponent<BoxCollider>();
            if (bc == null) bc = go.AddComponent<BoxCollider>();
            // tiny props get a friendlier hit box
            var s = bc.size;
            bc.size = new Vector3(Mathf.Max(s.x, 0.18f), Mathf.Max(s.y, 0.12f), Mathf.Max(s.z, 0.18f));
            if (sparkleItem != null) it.sparkleOffset = new Vector3(0, sparkleY > 0 ? sparkleY : bc.center.y + bc.size.y / 2 + 0.08f, 0);
            return it;
        }

        internal static GameObject Id(GameObject go, string id)
        {
            var w = go.GetComponent<WorldId>();
            if (w == null) w = go.AddComponent<WorldId>();
            w.id = id;
            return go;
        }

        internal static GameObject Anchor(string id, Vector3 pos, float yaw)
        {
            var go = new GameObject(id);
            go.transform.SetParent(anchorRoot, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yaw, 0);
            return Id(go, id);
        }

        internal static GameObject Quad(Transform parent, string name, Vector3 pos, Vector3 euler, Vector2 size, Material mat, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<MeshCollider>());
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(euler);
            go.transform.localScale = new Vector3(size.x, size.y, 1);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = new Vector3(1, 1, 0.05f); }
            return go;
        }

        /// <summary>Quad facing a direction (its visible side looks along 'facing').</summary>
        internal static GameObject WallQuad(Transform parent, string name, Vector3 pos, Vector3 facing, Vector2 size, Material mat, bool collider = false)
        {
            // Unity's quad is visible from -Z (its normal is -Z), so look along -facing
            var rot = Quaternion.LookRotation(-facing, Vector3.up).eulerAngles;
            return Quad(parent, name, pos, rot, size, mat, collider);
        }

        internal static Light PointLight(string name, Vector3 pos, Color c, float intensity, float range, bool shadows = false, bool flicker = true, string id = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(lightRoot, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity * 2.3f; l.range = range * 1.15f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (shadows) { l.shadowStrength = 0.85f; l.shadowBias = 0.04f; }
            if (flicker) go.AddComponent<FlickerLight>();
            if (id != null) Id(go, id);
            return l;
        }

        static readonly Color Warm = new Color(1f, 0.74f, 0.45f);
        static readonly Color WarmDim = new Color(1f, 0.66f, 0.38f);

        /// <summary>
        /// Hinged door in an opening. hinge = hinge point on the floor; along = direction the leaf spans
        /// when closed; into = side the door swings to when opened.
        /// </summary>
        internal static Door MakeDoor(Transform parent, string id, Vector3 hinge, Vector3 along, Vector3 into, string lockCond, string lockedInteraction,
                             string leafModel = "door_leaf", string plateTex = null)
        {
            float yaw = Mathf.Atan2(-along.z, along.x) * Mathf.Rad2Deg;   // local +X → along
            var root = new GameObject("Door_" + id);
            root.transform.SetParent(parent, false);
            root.transform.position = hinge;
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var leaf = Place(leafModel, root.transform, hinge, yaw, "Leaf");
            leaf.isStatic = false;
            var door = root.AddComponent<Door>();
            door.hinge = root.transform;
            // choose the swing sign that opens toward 'into'
            Vector3 tipPlus = Quaternion.Euler(0, yaw + 100, 0) * Vector3.right;
            door.openAngle = Vector3.Dot(tipPlus, into) > 0 ? 100f : -100f;
            door.lockCond = lockCond;
            door.lockedInteractionId = lockedInteraction;
            Id(root, id);
            // frame (static, centered in the opening)
            Vector3 center = hinge + along.normalized * 0.45f;
            var frame = Place("door_frame", parent, center, yaw, "Frame_" + id);
            Object.DestroyImmediate(frame.GetComponent<BoxCollider>());
            if (plateTex != null)
            {
                var pm = TexQuadMat("M_" + plateTex, plateTex, 0.15f);
                Vector3 outward = -into.normalized;
                WallQuad(parent, "Plate_" + id, center + Vector3.up * 2.42f + outward * 0.12f, outward, new Vector2(0.34f, 0.17f), pm);
            }
            return door;
        }

        // ================================================================ 1F
        static void BuildLobby()
        {
            var p = new GameObject("1F_Lobby").transform; p.SetParent(envRoot, false);
            FloorCeil(p, "Lobby", -7, 7, 0, 12, 0, H1, mTile);
            WallX(p, 0, -7, 7, 0, H1, new Opening(0, 2.2f, 2.7f));
            WallZ(p, -7, 0, 12, 0, H1);
            WallX(p, 12, -7, 7, 0, H1, new Opening(-5, 1.0f, 2.2f));
            WallZ(p, 7, 0, 12, 0, H1, new Opening(6, 6f, 2.9f));
            // carpet runner + rug
            Box(p, "Runner", new Vector3(0, 0.005f, 4.4f), new Vector3(2.2f, 0.01f, 8.6f), mCarpet, false);

            // entrance (static double doors) + windows
            for (int i = -1; i <= 1; i += 2)
            {
                var d = Place("door_leaf", p, new Vector3(i * 1.05f, 0, 0.02f), i < 0 ? 0 : 180, "EntranceDoor");
                if (i > 0) d.transform.position = new Vector3(1.05f, 0, -0.02f);
                Interact(d, "i_entrance");
            }
            Box(p, "EntranceTransom", new Vector3(0, 2.62f, 0), new Vector3(2.2f, 0.16f, 0.24f), mTrim, false);
            foreach (var x in new[] { -4.5f, 4.5f })
            {
                Place("window", p, new Vector3(x, 1.55f, 0.11f), 0, "Window");
                var q = WallQuad(p, "Rain", new Vector3(x, 1.55f, 0.105f), Vector3.forward, new Vector2(1.2f, 1.5f), mRain, true);
                Interact(q, "i_window");
                Place("radiator", p, new Vector3(x, 0, 0.25f), 0);
            }

            // ---- front desk area
            Place("front_desk", p, new Vector3(0, 0, 9.2f), 180, "FrontDesk");
            Place("key_rack", p, new Vector3(0, 1.0f, 11.88f), 180, "KeyRack").AddComponent<Interactable>().interactionId = "i_keyrack";
            var sign = Place("hotel_sign", p, new Vector3(0, 2.75f, 11.88f), 180, "HotelSign");
            WallQuad(p, "SignText", new Vector3(0, 2.75f, 11.842f), Vector3.back, new Vector2(2.1f, 0.47f), TexQuadMat("M_Sign", "T_HotelSign", 0.35f));
            float top = 1.155f;
            Interact(Place("desk_bell", p, new Vector3(0.35f, top, 8.98f), 180, "Bell"), "i_bell");
            Interact(Place("cash_register", p, new Vector3(-0.85f, top, 9.02f), 180, "Terminal"), "i_terminal", "H01", INV);
            Interact(Place("telephone", p, new Vector3(1.15f, top, 9.0f), 160, "Phone"), "i_phone", null);
            Place("ledger_book", p, new Vector3(-0.05f, top, 9.02f), 172, "CheckinBook");
            Place("table_lamp", p, new Vector3(-1.45f, top, 9.05f), 0, "DeskLamp");
            Interact(Place("safe", p, new Vector3(2.35f, 0, 11.45f), 180, "Safe"), "i_safe", "H06", INV, 0.75f);
            var lf = Place("nightstand", p, new Vector3(-2.35f, 0, 11.5f), 180, "LostAndFound");
            Interact(lf, "i_lostfound", "H08", INV + "&has:H03", 0.7f);
            Id(Place("ornament_wrapped", p, new Vector3(-2.35f, 0.15f, 11.5f), 30, "Weapon_Hidden"), "evidence_weapon");
            var receipt = Place("document", p, new Vector3(0.2f, top + 0.003f, 8.95f), 165, "Receipt");
            Interact(receipt, "i_receipt", "_never", "phase=Ending");
            Id(receipt, "receipt");

            // ---- lobby seating
            Place("sofa", p, new Vector3(-4.6f, 0, 5.2f), 90, "Sofa");
            Place("armchair", p, new Vector3(-2.3f, 0, 4.0f), -90);
            Place("armchair", p, new Vector3(-2.3f, 0, 6.4f), -90);
            Place("coffee_table", p, new Vector3(-3.4f, 0, 5.2f));
            Place("coffee_cup", p, new Vector3(-3.3f, 0.46f, 5.0f));
            Place("floor_lamp", p, new Vector3(-5.9f, 0, 3.6f));
            Place("floor_lamp", p, new Vector3(-5.9f, 0, 6.9f));
            Place("potted_plant", p, new Vector3(-6.4f, 0, 0.7f));
            Place("potted_plant", p, new Vector3(6.4f, 0, 0.7f));
            Place("potted_plant", p, new Vector3(-6.4f, 0, 11.3f));
            Place("potted_plant", p, new Vector3(6.4f, 0, 11.3f));
            Place("umbrella_stand", p, new Vector3(1.7f, 0, 0.5f));
            Place("coat_rack", p, new Vector3(-1.8f, 0, 0.55f));
            Place("suitcase", p, new Vector3(2.4f, 0, 0.7f), 20);
            Place("ceiling_lamp", p, new Vector3(0, H1, 5.2f));

            // elevator (west wall) + notice
            var el = Place("elevator", p, new Vector3(-6.9f, 0, 6.0f), 90, "Elevator1F");
            Interact(el, "i_elevator_1F");
            var notice = WallQuad(p, "Notice", new Vector3(-6.88f, 1.55f, 9.4f), Vector3.right, new Vector2(0.6f, 0.84f), TexQuadMat("M_Notice", "T_Notice", 0.1f), true);
            Interact(notice, "i_notice");
            Place("wall_sconce", p, new Vector3(-6.9f, 2.1f, 3.0f), 90);
            Place("wall_sconce", p, new Vector3(-6.9f, 2.1f, 9.4f + 0.9f), 90);
            Place("wall_sconce", p, new Vector3(-3f, 2.1f, 11.9f), 180);
            Place("wall_sconce", p, new Vector3(3f, 2.1f, 11.9f), 180);
            var lounge = TexQuadMat("M_Plate_Lounge", "T_Plate_Lounge", 0.2f);
            WallQuad(p, "LoungeSign", new Vector3(6.88f, 3.1f, 6f), Vector3.left, new Vector2(0.5f, 0.25f), lounge);

            // lights
            PointLight("L_Chandelier", new Vector3(0, 2.6f, 5.2f), Warm, 2.4f, 12f, true);
            PointLight("L_FrontDesk", new Vector3(0, 2.2f, 10.6f), Warm, 1.4f, 5.5f);
            PointLight("L_SofaA", new Vector3(-5.9f, 1.5f, 3.6f), WarmDim, 0.9f, 4f);
            PointLight("L_SofaB", new Vector3(-5.9f, 1.5f, 6.9f), WarmDim, 0.9f, 4f);
            PointLight("L_Entrance", new Vector3(0, 2.6f, 1.2f), WarmDim, 0.7f, 5f);
            PointLight("L_ElevatorSide", new Vector3(-6.5f, 2.1f, 9.8f), WarmDim, 0.6f, 4f);
        }

        static void BuildLounge()
        {
            var p = new GameObject("1F_Lounge").transform; p.SetParent(envRoot, false);
            FloorCeil(p, "Lounge", 7, 14, 0, 12, 0, H1, mWood);
            WallX(p, 0, 7, 14, 0, H1);
            WallZ(p, 14, 0, 12, 0, H1);
            WallX(p, 12, 7, 14, 0, H1);
            Box(p, "Rug", new Vector3(11.2f, 0.005f, 6f), new Vector3(3.6f, 0.01f, 4.4f), mCarpet, false);
            Place("sofa", p, new Vector3(13.35f, 0, 6f), -90);
            Place("armchair", p, new Vector3(9.6f, 0, 4.9f), 90);
            Place("armchair", p, new Vector3(9.6f, 0, 7.1f), 90);
            Place("coffee_table", p, new Vector3(11.5f, 0, 6f));
            Interact(Place("newspaper", p, new Vector3(11.45f, 0.465f, 6.05f), 0, "Newspaper"), "i_newspaper", "N01");
            Place("coffee_cup", p, new Vector3(11.75f, 0.46f, 5.7f));
            var bs = Place("bookshelf", p, new Vector3(10.0f, 0, 11.75f), 180);
            Interact(bs, "i_lounge_book");
            Place("bookshelf", p, new Vector3(11.1f, 0, 11.75f), 180);
            Place("side_table", p, new Vector3(13.4f, 0, 4.4f));
            Place("table_lamp", p, new Vector3(13.4f, 0.63f, 4.4f));
            Place("floor_lamp", p, new Vector3(13.4f, 0, 8.0f));
            Place("potted_plant", p, new Vector3(13.4f, 0, 11.3f));
            Place("potted_plant", p, new Vector3(7.6f, 0, 0.7f));
            foreach (var z in new[] { 2.6f, 9.6f })
            {
                Place("window", p, new Vector3(13.89f, 1.55f, z), -90);
                var q = WallQuad(p, "Rain", new Vector3(13.895f, 1.55f, z), Vector3.left, new Vector2(1.2f, 1.5f), mRain, true);
                Interact(q, "i_window");
            }
            Place("ceiling_lamp", p, new Vector3(10.5f, H1, 6f));
            PointLight("L_Lounge", new Vector3(10.5f, 2.6f, 6f), Warm, 1.6f, 9f);
            PointLight("L_LoungeLamp", new Vector3(13.4f, 1.1f, 4.4f), WarmDim, 0.9f, 4f);
            PointLight("L_LoungeFloor", new Vector3(13.4f, 1.5f, 8.0f), WarmDim, 0.9f, 4f);
        }

        static void BuildOffice()
        {
            var p = new GameObject("1F_Office").transform; p.SetParent(envRoot, false);
            FloorCeil(p, "Office", -7, -3, 12, 16, 0, H1, mWood);
            WallZ(p, -7, 12, 16, 0, H1);
            WallX(p, 16, -7, -3, 0, H1);
            WallZ(p, -3, 12, 16, 0, H1);
            MakeDoor(p, "door_office", new Vector3(-5.45f, 0, 12f), Vector3.right, Vector3.forward, "phase<Investigation", "i_officedoor", plateTex: "T_Plate_Office");
            Place("desk", p, new Vector3(-5f, 0, 15.2f), 180);
            Place("chair", p, new Vector3(-5f, 0, 15.85f), 180);
            Interact(Place("folder_docs", p, new Vector3(-4.75f, 0.75f, 15.1f), 170, "ContractFolder"), "i_office_desk", "H04");
            Place("table_lamp", p, new Vector3(-5.45f, 0.75f, 15.3f));
            Place("paper_stack", p, new Vector3(-5.25f, 0.75f, 14.95f), 10);
            Interact(Place("file_cabinet", p, new Vector3(-6.6f, 0, 13.2f), 90), "i_office_cabinet");
            Place("file_cabinet", p, new Vector3(-6.6f, 0, 13.8f), 90);
            Place("bookshelf", p, new Vector3(-3.3f, 0, 14.4f), -90);
            Place("trash_bin", p, new Vector3(-4.1f, 0, 15.6f));
            PointLight("L_Office", new Vector3(-5.4f, 1.4f, 15.2f), WarmDim, 1.0f, 5f);
            PointLight("L_OfficeCeil", new Vector3(-5f, 3.0f, 14f), Warm, 0.5f, 5f);
        }

        // ================================================================ 2F
        static void Build2FShell()
        {
            var p = new GameObject("2F_Corridor").transform; p.SetParent(envRoot, false);
            float y = Y2, h = H2;
            // floors / ceilings
            FloorCeil(p, "Corridor", -1.5f, 1.5f, 0, 18, y, h, mCarpet);
            FloorCeil(p, "R201", -7.5f, -1.5f, 1, 7, y, h, mWood);
            FloorCeil(p, "R203", -7.5f, -1.5f, 7, 13, y, h, mWood);
            FloorCeil(p, "R202", 1.5f, 7.5f, 1, 7, y, h, mWood);
            FloorCeil(p, "R204", 1.5f, 7.5f, 7, 13, y, h, mWood);
            FloorCeil(p, "Linen", 1.5f, 5f, 13, 17, y, h, mWood);
            FloorCeil(p, "Archive", -4.5f, -1.5f, 13, 16, y, h, mWood);
            Box(p, "Stairs_Ceiling", new Vector3(0, y + h + 0.05f, 19f), new Vector3(2.4f, 0.1f, 2f), mCeiling);
            Box(p, "Stairs_Bottom", new Vector3(0, y - 1.05f, 19f), new Vector3(2.4f, 0.1f, 2f), mDark);

            // corridor walls
            WallZ(p, -1.5f, 0, 18, y, h, new Opening(4, 1.0f, 2.2f), new Opening(10, 1.0f, 2.2f), new Opening(14.5f, 1.0f, 2.2f));
            WallZ(p, 1.5f, 0, 18, y, h, new Opening(4, 1.0f, 2.2f), new Opening(10, 1.0f, 2.2f), new Opening(15, 1.0f, 2.2f));
            WallX(p, 0, -1.5f, 1.5f, y, h);
            WallX(p, 18, -1.5f, 1.5f, y, h, new Opening(0, 1.0f, 2.2f));
            // west rooms
            WallZ(p, -7.5f, 1, 13, y, h);
            WallX(p, 1, -7.5f, -1.5f, y, h);
            WallX(p, 7, -7.5f, -1.5f, y, h);
            WallX(p, 13, -7.5f, -1.5f, y, h);
            // east rooms
            WallZ(p, 7.5f, 1, 13, y, h);
            WallX(p, 1, 1.5f, 7.5f, y, h);
            WallX(p, 7, 1.5f, 7.5f, y, h);
            WallX(p, 13, 1.5f, 7.5f, y, h);
            // stairwell box (seen only when the service door opens)
            Wall(p, false, -1.2f, 18, 20, y - 1, h + 1, mPlaster, false, new Opening[0]);
            Wall(p, false, 1.2f, 18, 20, y - 1, h + 1, mPlaster, false, new Opening[0]);
            Wall(p, true, 20, -1.2f, 1.2f, y - 1, h + 1, mPlaster, false, new Opening[0]);
            for (int i = 0; i < 5; i++)
                Box(p, "Step", new Vector3(0, y - 0.1f - i * 0.18f, 18.7f + i * 0.28f), new Vector3(2.2f, 0.18f, 0.28f), mTrim);

            // doors
            MakeDoor(p, "door_201", new Vector3(-1.5f, y, 4.45f), Vector3.back, Vector3.left, "!flag:checked_in", "i_201_locked", plateTex: "T_Plate_201");
            MakeDoor(p, "door_203", new Vector3(-1.5f, y, 10.45f), Vector3.back, Vector3.left, "phase<Incident", "i_203door", plateTex: "T_Plate_203");
            MakeDoor(p, "door_202", new Vector3(1.5f, y, 3.55f), Vector3.forward, Vector3.right, "items>=0", "i_202door", plateTex: "T_Plate_202");
            MakeDoor(p, "door_204", new Vector3(1.5f, y, 9.55f), Vector3.forward, Vector3.right, "items>=0", "i_204door", plateTex: "T_Plate_204");
            MakeDoor(p, "door_linen", new Vector3(1.5f, y, 14.55f), Vector3.forward, Vector3.right, "phase<Investigation", "i_linendoor", plateTex: "T_Plate_Linen");
            MakeDoor(p, "door_stair2F", new Vector3(-0.45f, y, 18f), Vector3.right, Vector3.forward, "items>=0", "i_stairdoor", "stair_door", "T_Plate_Stairs");

            // the door that "was never there" (HE3) + the wall piece hiding it
            var nd = new GameObject("NewDoor"); nd.transform.SetParent(p, false);
            Id(nd, "newdoor_root");
            MakeDoor(nd.transform, "door_archive", new Vector3(-1.5f, y, 14.95f), Vector3.back, Vector3.left, "", "", plateTex: "T_Plate_Unknown");
            var cover = Box(p, "NewDoorCover", new Vector3(-1.5f, y + 1.1f, 14.5f), new Vector3(WallT, 2.2f, 1.0f), mWall);
            Box(cover.transform, "CoverWainscot", new Vector3(-1.5f, y + 0.5f, 14.5f), new Vector3(WallT + 0.05f, 1.0f, 1.0f), mWainscot, false);
            Box(cover.transform, "CoverRail", new Vector3(-1.5f, y + 1.02f, 14.5f), new Vector3(WallT + 0.08f, 0.05f, 1.0f), mTrim, false);
            Id(cover, "newdoor_wall");

            // elevator + decor
            Interact(Place("elevator", p, new Vector3(0, y, 0.1f), 0, "Elevator2F"), "i_elevator_2F");
            float[] sconceZ = { 2.2f, 6.8f, 8.4f, 13.7f, 16.6f };
            for (int i = 0; i < sconceZ.Length; i++)
            {
                float x = i % 2 == 0 ? -1.4f : 1.4f;
                Place("wall_sconce", p, new Vector3(x, y + 1.95f, sconceZ[i]), x < 0 ? 90 : -90);
                PointLight("L_Corridor" + i, new Vector3(x * 0.85f, y + 2.0f, sconceZ[i]), WarmDim, 0.85f, 4.8f, i == 2);
            }
            Place("potted_plant", p, new Vector3(1.05f, y, 0.6f));
            Place("radiator", p, new Vector3(-1.32f, y, 7.6f), 90);
            Place("trash_bin", p, new Vector3(1.25f, y, 17.6f));

            // group photo (HE2): frame + two photo quads (A = 4 people, B = 5 people)
            var frame = Place("picture_frame", p, new Vector3(1.39f, y + 1.6f, 12.1f), -90, "GroupPhoto");
            Interact(frame, "i_photo", "H09", "flag:photo_changed");
            var pa = WallQuad(p, "Photo_A", new Vector3(1.367f, y + 1.6f, 12.1f), Vector3.left, new Vector2(0.7f, 0.52f), TexQuadMat("M_Photo_A", "P_GroupPhoto_A", 0.12f));
            var pb = WallQuad(p, "Photo_B", new Vector3(1.367f, y + 1.6f, 12.1f), Vector3.left, new Vector2(0.7f, 0.52f), TexQuadMat("M_Photo_B", "P_GroupPhoto_B", 0.12f));
            Id(pa, "photo_a"); Id(pb, "photo_b"); pb.SetActive(false);
            PointLight("L_Photo", new Vector3(0.9f, y + 2.3f, 12.1f), WarmDim, 0.35f, 2.6f);

            Id(new GameObject("Pos203Door"), "pos_203_door").transform.SetPositionAndRotation(new Vector3(-1.2f, y, 10f), Quaternion.Euler(0, 90, 0));
            GameObject.Find("Pos203Door").transform.SetParent(anchorRoot, true);
        }

        static void BuildRoom201()
        {
            var p = new GameObject("2F_Room201").transform; p.SetParent(envRoot, false);
            float y = Y2;
            Interact(Place("bed", p, new Vector3(-6.35f, y, 4f), 90, "Bed"), "i_bed201");
            Place("nightstand", p, new Vector3(-7.1f, y, 2.65f), 90);
            Place("nightstand", p, new Vector3(-7.1f, y, 5.35f), 90);
            Place("table_lamp", p, new Vector3(-7.1f, y + 0.58f, 2.65f));
            Place("desk", p, new Vector3(-4f, y, 1.45f));
            Place("chair", p, new Vector3(-4f, y, 2.1f), 180);
            Interact(Place("notebook", p, new Vector3(-4.3f, y + 0.75f, 1.5f), 12, "GuideBooklet"), "i_guide201");
            Box(p, "WallShelf", new Vector3(-3.4f, y + 1.32f, 1.24f), new Vector3(0.7f, 0.04f, 0.26f), mTrim);
            Interact(Place("ornament", p, new Vector3(-3.4f, y + 1.34f, 1.24f), 0, "Ornament201"), "i_ornament201", "W4");
            Interact(Place("wardrobe", p, new Vector3(-3.0f, y, 6.6f), 180), "i_wardrobe");
            Place("window", p, new Vector3(-6.2f, y + 1.6f, 1.11f), 0);
            Interact(WallQuad(p, "Rain", new Vector3(-6.2f, y + 1.6f, 1.105f), Vector3.forward, new Vector2(1.2f, 1.5f), mRain, true), "i_window");
            Place("radiator", p, new Vector3(-6.2f, y, 1.28f));
            Place("suitcase", p, new Vector3(-2.3f, y, 1.5f), -15);
            Place("ceiling_lamp", p, new Vector3(-4.5f, y + H2, 4f));
            Box(p, "Rug", new Vector3(-4.5f, y + 0.005f, 4f), new Vector3(2.0f, 0.01f, 2.6f), mCarpet, false);
            PointLight("L_201", new Vector3(-4.5f, y + 2.3f, 4f), Warm, 1.2f, 6f);
            PointLight("L_201Lamp", new Vector3(-7.1f, y + 0.95f, 2.65f), WarmDim, 0.6f, 3f);
        }

        static void BuildRoom203()
        {
            var p = new GameObject("2F_Room203").transform; p.SetParent(envRoot, false);
            float y = Y2;
            Place("bed", p, new Vector3(-6.35f, y, 10f), 90, "Bed");
            Place("nightstand", p, new Vector3(-7.1f, y, 8.65f), 90);
            Place("nightstand", p, new Vector3(-7.1f, y, 11.35f), 90);
            Place("table_lamp", p, new Vector3(-7.1f, y + 0.58f, 11.35f));
            Place("desk", p, new Vector3(-4f, y, 12.55f), 180);
            Interact(Place("notebook", p, new Vector3(-4.25f, y + 0.75f, 12.5f), 200, "VictimMemo"), "i_memo", "H02", INV);
            Place("paper_stack", p, new Vector3(-3.7f, y + 0.75f, 12.55f), 175);
            var shelf = Box(p, "WallShelf", new Vector3(-3.4f, y + 1.32f, 12.76f), new Vector3(0.7f, 0.04f, 0.26f), mTrim);
            Interact(shelf, "i_shelf203", "H03", INV, 0.16f);
            var dust = Quad(p, "DustRing", new Vector3(-3.4f, y + 1.341f, 12.76f), new Vector3(90, 0, 0), new Vector2(0.24f, 0.24f), TexQuadMat("M_DustRing", "T_DustRing", 0f, true));
            Id(Place("ornament", p, new Vector3(-3.4f, y + 1.34f, 12.76f), 0, "Ornament203"), "ornament_203");
            Interact(Place("briefcase", p, new Vector3(-5.9f, y + 0.55f, 10.7f), 70, "Briefcase"), "i_briefcase");
            Place("wardrobe", p, new Vector3(-3.0f, y, 7.4f), 0);
            Place("suitcase", p, new Vector3(-2.3f, y, 12.4f), 200);
            Place("window", p, new Vector3(-6.2f, y + 1.6f, 12.89f), 180);
            Interact(WallQuad(p, "Rain", new Vector3(-6.2f, y + 1.6f, 12.895f), Vector3.back, new Vector2(1.2f, 1.5f), mRain, true), "i_window");
            Place("ceiling_lamp", p, new Vector3(-4.5f, y + H2, 10f));
            Box(p, "Rug", new Vector3(-4.5f, y + 0.005f, 10f), new Vector3(2.0f, 0.01f, 2.6f), mCarpet, false);
            PointLight("L_203", new Vector3(-4.5f, y + 2.3f, 10f), Warm, 1.0f, 6f, true, true, "light_203");
            PointLight("L_203Lamp", new Vector3(-7.1f, y + 0.95f, 11.35f), WarmDim, 0.55f, 3f);

            // after the incident
            var crime = new GameObject("CrimeProps"); crime.transform.SetParent(p, false);
            Id(crime, "crime_props");
            var chair = Place("chair", crime.transform, new Vector3(-3.3f, y + 0.23f, 11.6f), 35, "FallenChair");
            chair.transform.rotation = Quaternion.Euler(0, 35, 90);
            Interact(chair, "i_chair");
            Quad(crime.transform, "Stain", new Vector3(-4.35f, y + 0.012f, 12.05f), new Vector3(90, 20, 0), new Vector2(0.9f, 0.9f), TexQuadMat("M_Stain", "T_StainDecal", 0f, true));
            // the chair that normally sits at the desk only exists before the incident
            var chairBefore = Place("chair", p, new Vector3(-4f, y, 11.9f), 0, "DeskChair");
            Id(chairBefore, "chair_203_before");
        }

        static void BuildLinenAndArchive()
        {
            float y = Y2;
            var p = new GameObject("2F_Linen").transform; p.SetParent(envRoot, false);
            Wall(p, false, 5f, 13, 17, y, H2, mPlaster, false, new Opening[0]);
            Wall(p, true, 17f, 1.5f, 5f, y, H2, mPlaster, false, new Opening[0]);
            Place("metal_shelf", p, new Vector3(4.6f, y, 15f), -90);
            Place("metal_shelf", p, new Vector3(3.2f, y, 16.65f), 180);
            Interact(Place("linen_cart", p, new Vector3(2.9f, y, 14.0f), 10, "LinenCart"), "i_cart");
            Place("side_table", p, new Vector3(2.2f, y, 16.35f), 0, "LogTable");
            Interact(Place("notebook", p, new Vector3(2.2f, y + 0.63f, 16.35f), 25, "WorkLog"), "i_worklog", "H07", INV, 0.12f);
            PointLight("L_Linen", new Vector3(3.2f, y + 2.6f, 15f), new Color(0.85f, 0.9f, 1f), 0.9f, 4.5f);

            var a = new GameObject("2F_Archive").transform; a.SetParent(envRoot, false);
            Wall(a, false, -4.5f, 13, 16, y, H2, mPlaster, false, new Opening[0]);
            Wall(a, true, 16f, -4.5f, -1.5f, y, H2, mPlaster, false, new Opening[0]);
            Interact(Place("metal_shelf", a, new Vector3(-4.1f, y, 14.5f), 90), "i_archive_shelf");
            Place("side_table", a, new Vector3(-2.8f, y, 15.3f));
            Interact(Place("ledger_book", a, new Vector3(-2.8f, y + 0.63f, 15.3f), 20, "Registry"), "i_archive", "H10");
            PointLight("L_Archive", new Vector3(-3f, y + 2.4f, 14.5f), new Color(1f, 0.45f, 0.35f), 0.8f, 3.5f, false, true);
        }

        // ================================================================ anchors
        static void BuildAnchors()
        {
            float y = Y2;
            Anchor("spawn_title", new Vector3(4.6f, 0, 1.6f), -28);
            Anchor("spawn_start", new Vector3(0, 0, 1.3f), 0);
            Anchor("spawn_1F_elev", new Vector3(-5.8f, 0, 6f), 90);
            Anchor("spawn_2F_elev", new Vector3(0, y, 1.3f), 0);
            Anchor("spawn_201_wake", new Vector3(-4.8f, y, 4f), 90);
            Anchor("bed_201_head", new Vector3(-6.95f, y + 0.8f, 4.0f), 90);

            Anchor("a_m_desk", new Vector3(0, 0, 10.0f), 180);
            Anchor("a_g_desk", new Vector3(1.4f, 0, 8.1f), -20);
            Anchor("a_c_lounge", new Vector3(10.5f, 0, 10.9f), 0);
            Anchor("a_g_lounge", new Vector3(12.9f, 0, 2.5f), 90);
            Anchor("a_c_linen", new Vector3(3.6f, y, 14.4f), -100);

            Anchor("a_v_arg", new Vector3(-0.55f, y, 8.9f), 60);
            Anchor("a_g_arg", new Vector3(0.45f, y, 8.3f), -120);
            Anchor("a_v_203door", new Vector3(-1.0f, y, 10.0f), -90);
            Anchor("a_g_202", new Vector3(1.0f, y, 4.0f), 90);

            Anchor("a_m_stair2F", new Vector3(0, y, 17.4f), 180);
            Anchor("a_m_corrA", new Vector3(0.1f, y, 12.6f), 180);
            Anchor("a_m_corr203", new Vector3(-0.9f, y, 10.0f), -90);
            Anchor("a_m_in203", new Vector3(-2.6f, y, 10.0f), -90);

            Anchor("a_c_scene", new Vector3(-0.95f, y, 9.9f), -90);
            Anchor("a_m_scene", new Vector3(0.55f, y, 11.1f), -110);
            Anchor("a_g_scene", new Vector3(0.65f, y, 8.7f), -70);

            Anchor("st_glimpse_1", new Vector3(0, y, 17.1f), 180);
            Anchor("st_glimpse_2", new Vector3(0.9f, y, 13.4f), -120);
            Anchor("st_glimpse_3", new Vector3(-0.9f, y, 0.9f), 20);
            Anchor("st_glimpse_4", new Vector3(5.9f, 0, 11.1f), 220);
            Anchor("st_glimpse_5", new Vector3(13.0f, 0, 11.0f), 220);
            Anchor("st_glimpse_6", new Vector3(-6.1f, 0, 1.1f), 45);
            Anchor("st_glimpse_7", new Vector3(8.0f, 0, 1.0f), 30);
        }

        // ================================================================ elevator cab (hidden set, replaces the black fade)
        static readonly Vector3 CabPos = new Vector3(60f, 0f, -30f);

        static void BuildElevatorCab()
        {
            var p = new GameObject("ElevatorCab").transform; p.SetParent(envRoot, false);
            var C = CabPos;
            var brass = Mat("M_CabWall", Color.white, 0.55f, "T_CabWall", 1.0f, 0.55f);
            var chrome = ModelLibrary.PaletteMat("Metal_Chrome");
            var brassTrim = ModelLibrary.PaletteMat("Metal_Brass");
            var ceilLight = Mat("M_CabLight", new Color(1f, 0.92f, 0.78f), 0.1f);
            ModelLibrary.SetEmission(ceilLight, new Color(1f, 0.85f, 0.62f) * 1.3f);

            Box(p, "CabFloor", C + new Vector3(0, -0.05f, 0), new Vector3(2.0f, 0.1f, 2.0f), mCarpet);
            Box(p, "CabCeiling", C + new Vector3(0, 2.45f, 0), new Vector3(2.0f, 0.1f, 2.0f), mTrim);
            Box(p, "CabLightPanel", C + new Vector3(0, 2.39f, 0), new Vector3(1.1f, 0.02f, 1.1f), ceilLight, false);
            Box(p, "CabBack", C + new Vector3(0, 1.2f, -0.95f), new Vector3(2.0f, 2.4f, 0.1f), brass);
            Box(p, "CabLeft", C + new Vector3(-0.95f, 1.2f, 0), new Vector3(0.1f, 2.4f, 2.0f), brass);
            Box(p, "CabRight", C + new Vector3(0.95f, 1.2f, 0), new Vector3(0.1f, 2.4f, 2.0f), brass);
            // lower wood panelling + handrails
            Box(p, "PanelBack", C + new Vector3(0, 0.45f, -0.89f), new Vector3(1.8f, 0.9f, 0.02f), mTrim, false);
            Box(p, "PanelL", C + new Vector3(-0.89f, 0.45f, 0), new Vector3(0.02f, 0.9f, 1.8f), mTrim, false);
            Box(p, "PanelR", C + new Vector3(0.89f, 0.45f, 0), new Vector3(0.02f, 0.9f, 1.8f), mTrim, false);
            Box(p, "RailBack", C + new Vector3(0, 0.95f, -0.84f), new Vector3(1.5f, 0.04f, 0.04f), brassTrim, false);
            Box(p, "RailL", C + new Vector3(-0.84f, 0.95f, -0.1f), new Vector3(0.04f, 0.04f, 1.3f), brassTrim, false);
            // front wall with the closed doors
            Box(p, "FrontL", C + new Vector3(-0.75f, 1.2f, 0.95f), new Vector3(0.5f, 2.4f, 0.1f), brass);
            Box(p, "FrontR", C + new Vector3(0.75f, 1.2f, 0.95f), new Vector3(0.5f, 2.4f, 0.1f), brass);
            Box(p, "FrontTop", C + new Vector3(0, 2.25f, 0.95f), new Vector3(1.0f, 0.3f, 0.1f), brass);
            Box(p, "DoorL", C + new Vector3(-0.252f, 1.05f, 0.92f), new Vector3(0.5f, 2.1f, 0.04f), chrome);
            Box(p, "DoorR", C + new Vector3(0.252f, 1.05f, 0.92f), new Vector3(0.5f, 2.1f, 0.04f), chrome);
            Place("mirror", p, C + new Vector3(0, 1.55f, -0.9f), 0, "CabMirror");
            Place("cab_panel", p, C + new Vector3(0.89f, 1.2f, 0.55f), -90, "CabPanel");
            // floor indicators (director toggles them during the ride)
            var i1 = WallQuad(p, "Ind1F", C + new Vector3(0, 2.25f, 0.895f), Vector3.back, new Vector2(0.34f, 0.17f), TexQuadMat("M_Ind_1F", "T_Ind_1F", 1.6f));
            var i2 = WallQuad(p, "Ind2F", C + new Vector3(0, 2.25f, 0.895f), Vector3.back, new Vector2(0.34f, 0.17f), TexQuadMat("M_Ind_2F", "T_Ind_2F", 1.6f));
            Id(i1, "cab_ind_1F"); Id(i2, "cab_ind_2F"); i2.SetActive(false);
            PointLight("L_Cab", C + new Vector3(0, 2.2f, 0), Warm, 0.85f, 3.6f, true, false);
            PointLight("L_CabFill", C + new Vector3(0, 1.0f, 0.5f), WarmDim, 0.25f, 2.5f, false, false);
            Anchor("elevator_cab_spawn", C + new Vector3(0, 0, -0.25f), 0);
        }

        // ================================================================ liveliness: props, clocks, weather, particles
        internal static Material TransparentMat(string path, Shader shader, Texture2D tex, Color c, bool additive)
        {
            var m = ModelLibrary.GetOrCreateMat(path, shader);
            if (tex != null) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
            return m;
        }

        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>($"{ModelLibrary.Root}/Resources/Audio/{name}.wav");

        internal static AudioSource LoopSource(GameObject go, string clip, float vol, float maxDist)
        {
            var a = go.AddComponent<AudioSource>();
            a.clip = Clip(clip); a.loop = true; a.playOnAwake = true; a.volume = vol;
            a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 0.5f; a.maxDistance = maxDist; a.dopplerLevel = 0;
            return a;
        }

        internal static ParticleSystem Particles(Transform parent, string name, Vector3 pos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            return ps;
        }

        internal static void Dust(Transform parent, string name, Vector3 center, Vector3 size, float rate, Material mat)
        {
            var ps = Particles(parent, name, center, mat);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 15f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.03f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.022f);
            main.startColor = new Color(1f, 0.88f, 0.7f, 0.5f);
            main.maxParticles = 220;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.0015f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.05f; nz.frequency = 0.25f; nz.scrollSpeed = 0.05f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.3f), new GradientAlphaKey(1, 0.7f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        static void Steam(Transform parent, Vector3 pos, Material mat)
        {
            var ps = Particles(parent, "Steam", pos, mat);
            ps.transform.rotation = Quaternion.Euler(-90, 0, 0);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.05f);
            main.startColor = new Color(1f, 0.97f, 0.92f, 0.22f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 7f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 8f; sh.radius = 0.02f;
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.04f; nz.frequency = 1.2f;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 3.5f));
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
            col.color = g;
        }

        static void Painting(Transform p, string tex, Vector3 wallPos, float yaw)
        {
            Place("picture_frame", p, wallPos, yaw, "Painting_" + tex);
            Vector3 facing = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            WallQuad(p, "Canvas_" + tex, wallPos + facing * 0.022f, facing, new Vector2(0.7f, 0.5f), TexQuadMat("M_" + tex, tex, 0.08f));
        }

        internal static void Clock(Transform p, string name, Vector3 wallPos, float yaw, bool stopsAtIncident,
                          List<Transform> hours, List<Transform> mins, List<bool> stops, List<AudioSource> ticks)
        {
            var c = Place("wall_clock", p, wallPos, yaw, name);
            foreach (var hand in new[] { "clock_hand_hour", "clock_hand_min" })
            {
                var pf = ModelLibrary.LoadPrefab(hand);
                if (pf == null) continue;
                var h = (GameObject)PrefabUtility.InstantiatePrefab(pf);
                h.transform.SetParent(c.transform, false);
                h.transform.localPosition = new Vector3(0, 0, hand.EndsWith("min") ? 0.078f : 0.074f);
                h.transform.localRotation = Quaternion.identity;
                foreach (var col in h.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                h.isStatic = false;
                (hand.EndsWith("min") ? mins : hours).Add(h.transform);
            }
            stops.Add(stopsAtIncident);
            ticks.Add(LoopSource(c, "sfx_clock_tick", 0.35f, 4.5f));
        }

        static void BuildLiveliness()
        {
            float y = Y2;
            var p = new GameObject("Detail").transform; p.SetParent(envRoot, false);

            // ---- props
            Place("luggage_cart", p, new Vector3(4.4f, 0, 11.2f), 0, "LuggageCart");
            Place("side_table", p, new Vector3(-6.55f, 0, 8.0f), 90);
            Place("vase_flowers", p, new Vector3(-6.55f, 0.63f, 8.0f), 20, "Vase");
            Place("fire_extinguisher", p, new Vector3(-3.3f, 0, 11.75f), 180);
            Place("fire_extinguisher", p, new Vector3(-1.25f, y, 16.9f), 90);
            Place("service_tray", p, new Vector3(1.15f, y, 11.0f), -20, "RoomServiceTray");
            Place("mirror", p, new Vector3(-4.3f, y + 1.55f, 1.11f), 0, "Mirror201");
            Painting(p, "T_Painting_Lighthouse", new Vector3(-4.8f, 1.75f, 11.89f), 180);
            Painting(p, "T_Painting_Hotel", new Vector3(10.5f, 1.7f, 0.11f), 0);
            Painting(p, "T_Painting_Lighthouse", new Vector3(-1.39f, y + 1.6f, 7.0f), 90);

            // ---- ambience component
            var amb = new GameObject("Ambience").AddComponent<Ambience>();
            var hours = new List<Transform>(); var mins = new List<Transform>(); var stops = new List<bool>(); var ticks = new List<AudioSource>();
            Clock(p, "Clock_Lobby", new Vector3(-1.75f, 2.45f, 11.9f), 180, false, hours, mins, stops, ticks);
            Clock(p, "Clock_2F", new Vector3(-1.4f, y + 1.95f, 6.0f), 90, true, hours, mins, stops, ticks);
            amb.hourHands = hours.ToArray(); amb.minuteHands = mins.ToArray(); amb.stopsAtIncident = stops.ToArray(); amb.clockTicks = ticks.ToArray();

            // ---- rain on glass + lightning per window
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var streakMat = TransparentMat($"{ArchMat}/M_RainStreaks.mat", unlit, Tex("T_RainStreaks"), new Color(1, 1, 1, 0.4f), true);
            var wins = new List<Renderer>(); var streaks = new List<Renderer>(); var bolts = new List<Light>();
            foreach (var r in envRoot.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.gameObject.name != "Rain") continue;
                wins.Add(r);
                Vector3 facing = -r.transform.forward;
                var q = WallQuad(r.transform.parent, "RainStreaks", r.transform.position + facing * 0.006f, facing,
                                 new Vector2(r.transform.localScale.x, r.transform.localScale.y), streakMat);
                streaks.Add(q.GetComponent<MeshRenderer>());
                var lgo = new GameObject("L_Lightning");
                lgo.transform.SetParent(lightRoot, false);
                lgo.transform.position = r.transform.position + facing * 1.3f + Vector3.up * 0.3f;
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(0.62f, 0.74f, 1f); l.range = 8f; l.intensity = 0; l.shadows = LightShadows.None;
                l.enabled = false;
                bolts.Add(l);
            }
            amb.windows = wins.ToArray(); amb.rainStreaks = streaks.ToArray(); amb.lightning = bolts.ToArray();

            // ---- TV behind 202: blue light spilling under the door + muffled sound
            var spillMat = TransparentMat($"{ArchMat}/M_LightSpill.mat", unlit, Tex("T_LightSpill"), new Color(1, 1, 1, 0.7f), true);
            var spill = Quad(p, "TVSpill_202", new Vector3(1.26f, y + 0.006f, 4.0f), new Vector3(90, 90, 0), new Vector2(0.9f, 0.3f), spillMat);
            LoopSource(spill, "sfx_tv_loop", 0.3f, 5f);
            var tv = new GameObject("L_TV202"); tv.transform.SetParent(lightRoot, false);
            tv.transform.position = new Vector3(1.28f, y + 0.08f, 4.0f);
            var tvl = tv.AddComponent<Light>(); tvl.type = LightType.Point; tvl.range = 1.7f; tvl.intensity = 0.6f; tvl.color = new Color(0.6f, 0.7f, 1f);
            amb.tvLight = tvl; amb.tvSpill = spill.GetComponent<MeshRenderer>();

            // ---- dust motes and steam
            var partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var moteMat = TransparentMat($"{ArchMat}/M_Mote.mat", partShader, Tex("T_Mote"), new Color(1f, 0.9f, 0.75f, 0.6f), true);
            var steamMat = TransparentMat($"{ArchMat}/M_Steam.mat", partShader, Tex("T_Mote"), new Color(1f, 1f, 1f, 0.5f), false);
            Dust(p, "Dust_Lobby", new Vector3(0, 1.7f, 6f), new Vector3(13f, 3f, 11.5f), 14f, moteMat);
            Dust(p, "Dust_Lounge", new Vector3(10.5f, 1.7f, 6f), new Vector3(6.5f, 3f, 11.5f), 7f, moteMat);
            Dust(p, "Dust_Corridor", new Vector3(0, y + 1.5f, 9f), new Vector3(2.6f, 2.6f, 17.5f), 6f, moteMat);
            Dust(p, "Dust_203", new Vector3(-4.5f, y + 1.5f, 10f), new Vector3(5.5f, 2.6f, 5.5f), 5f, moteMat);
            Dust(p, "Dust_Archive", new Vector3(-3f, y + 1.5f, 14.5f), new Vector3(2.8f, 2.6f, 2.8f), 3f, moteMat);
            Steam(p, new Vector3(-3.3f, 0.54f, 5.0f), steamMat);
            Steam(p, new Vector3(11.75f, 0.54f, 5.7f), steamMat);

            // ---- fill lights so no corner reads as pure black
            Color fill = new Color(1f, 0.78f, 0.58f);
            PointLight("F_LobbyNW", new Vector3(-5.2f, 2.9f, 10.6f), fill, 0.32f, 5.5f, false, true);
            PointLight("F_LobbyNE", new Vector3(5.0f, 2.9f, 10.6f), fill, 0.32f, 5.5f, false, true);
            PointLight("F_LobbySE", new Vector3(5.0f, 2.9f, 1.5f), fill, 0.28f, 5f, false, true);
            PointLight("F_LobbySW", new Vector3(-5.0f, 2.9f, 1.5f), fill, 0.28f, 5f, false, true);
            PointLight("F_LoungeN", new Vector3(8.2f, 2.8f, 10.6f), fill, 0.3f, 5f, false, true);
            PointLight("F_LoungeS", new Vector3(8.2f, 2.8f, 1.3f), fill, 0.3f, 5f, false, true);
            PointLight("F_Office", new Vector3(-3.7f, 2.8f, 12.7f), fill, 0.25f, 4f, false, true);
            PointLight("F_CorrS", new Vector3(0, y + 2.5f, 0.8f), fill, 0.25f, 4f, false, true);
            PointLight("F_CorrN", new Vector3(0, y + 2.5f, 17.2f), fill, 0.22f, 4f, false, true);
            PointLight("F_201", new Vector3(-2.2f, y + 2.4f, 6.2f), fill, 0.25f, 4.5f, false, true);
            PointLight("F_203", new Vector3(-2.2f, y + 2.4f, 8.0f), fill, 0.22f, 4.5f, false, true);
            PointLight("F_Stairwell", new Vector3(0, y - 0.2f, 19.4f), new Color(0.6f, 1f, 0.72f), 0.45f, 3.6f, false, true);
        }

        // ================================================================ inspect stage (3D evidence viewer, far from the hotel)
        internal static void BuildInspectStage()
        {
            var S = new Vector3(200f, -40f, 200f);
            var root = new GameObject("InspectStage");
            root.transform.position = S;
            var stage = root.AddComponent<InspectStage>();
            var pivot = new GameObject("Pivot").transform; pivot.SetParent(root.transform, false);
            var camGo = new GameObject("InspectCam"); camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0, 0.12f, -0.95f);
            camGo.transform.LookAt(S);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 32f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 4f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.09f, 0.098f, 0.106f, 0f);
            cam.depth = -5; cam.enabled = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            foreach (var (pos, col, inten, rng) in new[] {
                (new Vector3(-0.7f, 0.8f, -0.6f), new Color(1f, 0.86f, 0.7f), 2.6f, 3f),
                (new Vector3(0.8f, 0.3f, 0.7f), new Color(0.55f, 0.75f, 0.8f), 1.8f, 3f),
                (new Vector3(0.4f, -0.5f, -0.8f), new Color(0.9f, 0.8f, 0.7f), 0.6f, 2.5f) })
            {
                var lg = new GameObject("InspectLight"); lg.transform.SetParent(root.transform, false);
                lg.transform.localPosition = pos;
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.color = col; l.intensity = inten; l.range = rng;
            }
            var map = new (string item, string prefab, float scale)[] {
                ("H06", "lighter", 0.42f), ("H08", "ornament_wrapped", 0.55f), ("W4", "ornament", 0.55f),
                ("H02", "notebook", 0.55f), ("H07", "notebook", 0.55f), ("H04", "folder_docs", 0.55f),
                ("H10", "ledger_book", 0.55f), ("H01", "document", 0.5f), ("N01", "newspaper", 0.6f) };
            var ids = new List<string>(); var pfs = new List<GameObject>(); var scs = new List<float>();
            foreach (var e in map)
            {
                var pf = ModelLibrary.LoadPrefab(e.prefab);
                if (pf == null) continue;
                ids.Add(e.item); pfs.Add(pf); scs.Add(e.scale);
            }
            stage.cam = cam; stage.pivot = pivot;
            stage.itemIds = ids.ToArray(); stage.prefabs = pfs.ToArray(); stage.scales = scs.ToArray();
        }

        // ================================================================ NPCs
        static void BuildNPCs()
        {
            var rigs = ModelLibrary.LoadRigs();
            var built = new Dictionary<string, NPCController>();
            foreach (var id in new[] { "manager", "guest", "cleaner", "stranger", "victim" })
            {
                var r = rigs[id];
                var root = new GameObject("NPC_" + id);
                root.transform.SetParent(npcRoot, false);
                var npc = root.AddComponent<NPCController>();
                npc.npcId = id;
                npc.talkable = id != "victim";
                npc.walkSpeed = id == "manager" ? 1.2f : id == "guest" ? 1.45f : id == "cleaner" ? 1.05f : 1.0f;
                if (CharacterRig.HasModel(id))
                {
                    CharacterRig.Setup(npc, root.transform, id, r.height);
                }
                else
                {
                    var body = BuildBody(root.transform, id, r);
                    npc.body = body;
                    npc.torso = body.Find("Torso"); npc.head = body.Find("Head"); npc.eyes = body.Find("Head/Eyes");
                    npc.upperArmL = body.Find("UpperArmL"); npc.foreArmL = body.Find("UpperArmL/ForeArmL");
                    npc.upperArmR = body.Find("UpperArmR"); npc.foreArmR = body.Find("UpperArmR/ForeArmR");
                    npc.thighL = body.Find("ThighL"); npc.shinL = body.Find("ThighL/ShinL");
                    npc.thighR = body.Find("ThighR"); npc.shinR = body.Find("ThighR/ShinR");
                }
                var cap = root.AddComponent<CapsuleCollider>();
                cap.height = r.height; cap.radius = 0.28f; cap.center = new Vector3(0, r.height / 2, 0);
                Id(root, "npc_" + id);
                CharacterPortraits.Render(npc, id);
                built[id] = npc;
            }
            // the 1998 staff photograph (needs the lobby lit and the real characters)
            try { CharacterPortraits.GroupPhoto(built, npcRoot); }
            catch (System.Exception e) { Debug.LogWarning("[Build] group photo: " + e.Message); }
            foreach (var kv in built) kv.Value.transform.position = new Vector3(0, -50, 0);   // parked until the director places it

            // the victim's body (static pose) in 203
            var vr = rigs["victim"];
            var bodyRoot = new GameObject("VictimBody");
            bodyRoot.transform.SetParent(npcRoot, false);
            if (CharacterRig.HasModel("victim"))
            {
                var tmp = bodyRoot.AddComponent<NPCController>();
                tmp.npcId = "corpse";
                CharacterRig.Setup(tmp, bodyRoot.transform, "victim", vr.height);
                tmp.ApplyLying();
                var fc = tmp.face;
                Object.DestroyImmediate(tmp);
                if (fc != null) { fc.eyesShut = true; fc.expression = new[] { "AK_25_JawOpen=18", "AU_43_L_EyeClosed=100", "AU_43_R_EyeClosed=100", "AU_45_Blink=100" }; }
            }
            else
            {
                var b = BuildBody(bodyRoot.transform, "victim", vr);
                b.localRotation = Quaternion.Euler(-90, 0, 0);
                b.localPosition = new Vector3(0, 0.14f, 0);
                b.Find("UpperArmL").localRotation = Quaternion.Euler(-160, 0, -25);
                b.Find("UpperArmL/ForeArmL").localRotation = Quaternion.Euler(-25, 0, 0);
                b.Find("UpperArmR").localRotation = Quaternion.Euler(-25, 0, 40);
                b.Find("UpperArmR/ForeArmR").localRotation = Quaternion.Euler(-40, 0, 0);
                b.Find("ThighL").localRotation = Quaternion.Euler(0, 0, -8);
                b.Find("ThighL/ShinL").localRotation = Quaternion.Euler(12, 0, 0);
                b.Find("ThighR").localRotation = Quaternion.Euler(-14, 0, 10);
                b.Find("ThighR/ShinR").localRotation = Quaternion.Euler(30, 0, 0);
                b.Find("Head").localRotation = Quaternion.Euler(10, 70, 0);
                var corpseSkin = bodyRoot.GetComponentInChildren<SkinnedMeshRenderer>();
                int blinkIdx = corpseSkin != null && corpseSkin.sharedMesh != null ? corpseSkin.sharedMesh.GetBlendShapeIndex("blink") : -1;
                if (blinkIdx >= 0) corpseSkin.SetBlendShapeWeight(blinkIdx, 100f);
                else b.Find("Head/Eyes").localScale = new Vector3(1, 0.12f, 1);   // eyes closed
            }
            bodyRoot.transform.position = new Vector3(-4.35f, Y2, 10.35f);
            bodyRoot.transform.rotation = Quaternion.Euler(0, 180, 0);   // head toward the desk (+Z)
            var bc = bodyRoot.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, 0.15f, -0.9f); bc.size = new Vector3(0.8f, 0.3f, 1.9f);
            var it = bodyRoot.AddComponent<Interactable>();
            it.interactionId = "i_body"; it.sparkleItem = "H00"; it.sparkleOffset = new Vector3(0, 0.45f, -1.2f);
            Id(bodyRoot, "victim_body");
        }

        static Transform BuildBody(Transform root, string id, ModelLibrary.RigEntry r)
        {
            if (r.skinned && ModelLibrary.HasMesh($"npc_{id}_skin")) return BuildSkinnedBody(root, id, r);
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            Part(body, "Torso", $"npc_{id}_torso", Vector3.zero);
            var head = Part(body, "Head", $"npc_{id}_head", ModelLibrary.V(r.neck));
            Part(head, "Eyes", $"npc_{id}_eyes", ModelLibrary.V(r.eyes));
            foreach (var s in new[] { "L", "R" })
            {
                var ua = Part(body, "UpperArm" + s, $"npc_{id}_upperArm{s}", ModelLibrary.V(s == "L" ? r.shoulderL : r.shoulderR));
                Part(ua, "ForeArm" + s, $"npc_{id}_foreArm{s}", ModelLibrary.V(r.elbow));
                var th = Part(body, "Thigh" + s, $"npc_{id}_thigh{s}", ModelLibrary.V(s == "L" ? r.hipL : r.hipR));
                Part(th, "Shin" + s, $"npc_{id}_shin{s}", ModelLibrary.V(r.knee));
            }
            return body;
        }

        /// <summary>
        /// Realistic character (MakeHuman-based, Tools/mh): one SkinnedMeshRenderer driven by the same joint hierarchy
        /// the NPCController animates (Body/Torso/Head/Eyes/UpperArm/ForeArm/Thigh/Shin).
        /// </summary>
        static float[] Arr(float[] a, float[] fallback) => a != null && a.Length == 3 ? a : fallback;

        static Transform BuildSkinnedBody(Transform root, string id, ModelLibrary.RigEntry r)
        {
            var body = new GameObject("Body").transform;
            body.SetParent(root, false);
            Transform J(string name, Transform parent, Vector3 lp)
            {
                var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = lp; return t;
            }
            var torso = J("Torso", body, Vector3.zero);
            var head = J("Head", body, ModelLibrary.V(r.neck));
            var eyes = J("Eyes", head, ModelLibrary.V(r.eyes));
            var map = new Dictionary<string, Transform> { { "Body", body }, { "Torso", torso }, { "Head", head }, { "Eyes", eyes } };
            foreach (var s in new[] { "L", "R" })
            {
                var ua = J("UpperArm" + s, body, ModelLibrary.V(s == "L" ? r.shoulderL : r.shoulderR));
                var fa = J("ForeArm" + s, ua, ModelLibrary.V(Arr(s == "L" ? r.elbowL : r.elbowR, r.elbow)));
                var th = J("Thigh" + s, body, ModelLibrary.V(s == "L" ? r.hipL : r.hipR));
                var sh = J("Shin" + s, th, ModelLibrary.V(Arr(s == "L" ? r.kneeL : r.kneeR, r.knee)));
                map["UpperArm" + s] = ua; map["ForeArm" + s] = fa; map["Thigh" + s] = th; map["Shin" + s] = sh;
            }
            string meshName = $"npc_{id}_skin";
            var mesh = ModelLibrary.LoadMesh(meshName);
            var names = ModelLibrary.BonesFor(meshName);
            var skinGo = new GameObject("Skin");
            skinGo.transform.SetParent(root, false);
            var bones = new Transform[names.Length];
            var bind = new Matrix4x4[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                bones[i] = map[names[i]];
                bind[i] = bones[i].worldToLocalMatrix * skinGo.transform.localToWorldMatrix;
            }
            mesh.bindposes = bind;
            EditorUtility.SetDirty(mesh);
            var smr = skinGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            smr.rootBone = body;
            smr.sharedMaterials = ModelLibrary.MaterialsFor(meshName);
            smr.updateWhenOffscreen = true;
            smr.quality = SkinQuality.Bone4;
            return body;
        }

        static Transform Part(Transform parent, string name, string mesh, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = ModelLibrary.LoadMesh(mesh);
            go.AddComponent<MeshRenderer>().sharedMaterials = ModelLibrary.MaterialsFor(mesh);
            return go.transform;
        }

        // ================================================================ render settings / post
        internal static void BuildRenderSettings()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.108f, 0.105f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.028f;
            RenderSettings.fogColor = new Color(0.02f, 0.018f, 0.02f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            string path = ModelLibrary.Root + "/Settings/HotelVolume.asset";
            ModelLibrary.EnsureFolder(ModelLibrary.Root + "/Settings");
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>(true); bloom.intensity.Override(0.55f); bloom.threshold.Override(0.95f); bloom.scatter.Override(0.65f);
            var vig = profile.Add<Vignette>(true); vig.intensity.Override(0.34f); vig.smoothness.Override(0.5f);
            var grain = profile.Add<FilmGrain>(true); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0.16f);
            var col = profile.Add<ColorAdjustments>(true); col.postExposure.Override(0.8f); col.contrast.Override(14f); col.saturation.Override(-20f);
            var tm = profile.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var ca = profile.Add<ChromaticAberration>(true); ca.intensity.Override(0.12f);
            foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var vgo = new GameObject("PostProcess");
            var vol = vgo.AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 1; vol.sharedProfile = profile;
        }

        // ================================================================ player
        internal static void BuildPlayer()
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0, 0, 1.3f);
            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.9f, 0); cc.stepOffset = 0.3f; cc.slopeLimit = 50;
            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0, 1.62f, 0);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.04f; cam.farClipPlane = 80f; cam.fieldOfView = 66f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<Interactor>();
            var fl = new GameObject("Flashlight");
            fl.transform.SetParent(camGo.transform, false);
            fl.transform.localPosition = new Vector3(0.1f, -0.12f, 0.46f);   // ahead of the hands so they are not blown out
            var spot = fl.AddComponent<Light>();
            spot.type = LightType.Spot; spot.range = 16f; spot.spotAngle = 52f; spot.innerSpotAngle = 28f;
            spot.intensity = 3.2f; spot.color = new Color(1f, 0.95f, 0.85f); spot.shadows = LightShadows.Soft;
            spot.enabled = false;
            var fpc = player.AddComponent<FirstPersonController>();
            fpc.cameraRoot = camGo.transform;
            fpc.flashlight = spot;
            BuildArms(camGo.transform, spot);
        }

        /// <summary>First-person arms: the player's body (arms-only texture) under the camera + a hand torch.</summary>
        internal static void BuildArms(Transform camT, Light spot)
        {
            if (!CharacterRig.HasModel("player")) return;
            var armsRoot = new GameObject("Arms");
            armsRoot.transform.SetParent(camT, false);
            armsRoot.transform.localPosition = new Vector3(0, -1.70f, -0.12f);
            var npc = armsRoot.AddComponent<NPCController>();
            npc.npcId = "player_arms"; npc.talkable = false;
            CharacterRig.Setup(npc, armsRoot.transform, "player", 1.80f);
            foreach (var r in armsRoot.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var arms = armsRoot.AddComponent<PlayerArms>();
            arms.rig = npc; arms.cam = camT; arms.spot = spot;
            // torch: metal body + head + warm lens
            var torch = new GameObject("Torch"); torch.transform.SetParent(armsRoot.transform, false);
            var mDark = ModelLibrary.MatFor("Metal_Dark"); var mBrass = ModelLibrary.MatFor("Metal_Brass");
            GameObject Cyl(string n, float r, float len, float z, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); g.name = n;
                Object.DestroyImmediate(g.GetComponent<Collider>());
                g.transform.SetParent(torch.transform, false);
                g.transform.localRotation = Quaternion.Euler(90, 0, 0);
                g.transform.localPosition = new Vector3(0, 0, z);
                g.transform.localScale = new Vector3(r * 2, len / 2, r * 2);
                g.GetComponent<Renderer>().sharedMaterial = m; g.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return g;
            }
            Cyl("Body", 0.016f, 0.17f, 0.02f, mDark);
            Cyl("Grip", 0.0175f, 0.05f, -0.03f, mBrass);
            Cyl("Head", 0.023f, 0.035f, 0.115f, mDark);
            var lens = Cyl("Lens", 0.019f, 0.006f, 0.134f, null);
            var lm = ModelLibrary.GetOrCreateMat(ModelLibrary.MatDir + "/Characters/torch_lens.mat");
            ModelLibrary.SetupLit(lm, new Color(1f, 0.93f, 0.8f), 0f, 0.9f, null, Vector2.one);
            lm.EnableKeyword("_EMISSION"); lm.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.7f) * 2.2f);
            lm.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            lens.GetComponent<Renderer>().sharedMaterial = lm;
            arms.torch = torch.transform;
        }

        internal static void BuildManagers(int episode = 1)
        {
            var g = new GameObject("Game");
            g.AddComponent<WorldIndex>();
            var cmgr = g.AddComponent<CaseManager>();
            cmgr.dataPath = episode == 3 ? "Data/case_ep03" : episode == 2 ? "Data/case_ep02" : "Data/case_ep01";
            g.AddComponent<AudioManager>();
            g.AddComponent<GameUI>();
            g.AddComponent<DialogueRunner>();
            if (episode == 1) { g.AddComponent<HorrorDirector>(); g.AddComponent<EP01Director>(); }
            else if (episode == 2) g.AddComponent<EP02Director>();
            else g.AddComponent<EP03Director>();
            g.AddComponent<FlashbackDirector>();
            // ghost material for the reconstructions (Resources so builds keep the shader)
            var gm = ModelLibrary.GetOrCreateMat(ModelLibrary.Root + "/Resources/Materials/M_Ghost.mat");
            ModelLibrary.SetupLit(gm, new Color(0.72f, 0.84f, 1f, 0.38f), 0f, 0.6f, null, Vector2.one);
            gm.SetFloat("_Surface", 1f); gm.SetFloat("_Blend", 0f);
            gm.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); gm.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            gm.SetFloat("_ZWrite", 0f); gm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); gm.SetOverrideTag("RenderType", "Transparent"); gm.renderQueue = 3000;
            ModelLibrary.SetEmission(gm, new Color(0.16f, 0.24f, 0.34f));
            EditorUtility.SetDirty(gm);
        }
    }
}
