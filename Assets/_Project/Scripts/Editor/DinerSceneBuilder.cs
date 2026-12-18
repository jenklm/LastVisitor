using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using H = LastVisitor.EditorTools.HotelSceneBuilder;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// EP.02 「마지막 주문」 — Lumen Diner (menu: 마지막 방문자/3. 식당 씬 생성). Single floor:
    /// hall (booths, counter, POS, payphone), kitchen, office, restroom, snowy back yard with the walk-in freezer,
    /// front yard with the two trucks. Reuses the hotel builder's helpers and the shared runtime.
    /// </summary>
    public static class DinerSceneBuilder
    {
        public const string ScenePath = ModelLibrary.Root + "/Scenes/Diner.unity";
        const float WH = 3.0f;      // wall height
        static Material mDWall, mKTile, mSnow, mAsphalt, mBrick, mWindowSnow, mFloor;
        static Transform env, lights, anchors, npcs;

        [MenuItem("마지막 방문자/3. 식당 씬 생성 (EP.02)", priority = 3)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ModelLibrary.EnsureFolder(ModelLibrary.Root + "/Scenes");
            ModelLibrary.EnsureFolder(H.ArchMat);
            H.PrepareTextures();
            H.CreateMaterials();
            CreateDinerMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            env = new GameObject("Environment").transform;
            lights = new GameObject("Lights").transform;
            anchors = new GameObject("Anchors").transform;
            npcs = new GameObject("NPCs").transform;
            H.envRoot = env; H.lightRoot = lights; H.anchorRoot = anchors; H.npcRoot = npcs;

            BuildHall();
            BuildKitchenAndRooms();
            BuildBackYard();
            BuildFrontYard();
            BuildWeather();
            BuildAmbience();
            BuildAnchors();
            BuildNPCs();
            // the opening photograph was rendered during BuildNPCs: bind it now (first build falls back to the hotel photo)
            foreach (var ab in new[] { "A", "B" })
            {
                var tex = H.Tex("P_DinerPhoto_" + ab);
                if (tex == null) continue;
                var ti = AssetImporter.GetAtPath($"{H.TexDir}/P_DinerPhoto_{ab}.png") as TextureImporter;
                if (ti != null && ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
                H.TexQuadMat("M_DinerPhoto_" + ab, "P_DinerPhoto_" + ab, 0.1f);
            }
            H.BuildInspectStage();
            H.BuildRenderSettings();
            RenderSettings.fogDensity = 0.022f; RenderSettings.fogColor = new Color(0.02f, 0.025f, 0.035f);
            RenderSettings.ambientLight = new Color(0.07f, 0.08f, 0.10f);
            H.BuildPlayer();
            H.BuildManagers(2);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == H.ScenePath)) list.Insert(0, new EditorBuildSettingsScene(H.ScenePath, true));
            if (!list.Exists(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[마지막 방문자] 식당 씬 생성 완료 → " + ScenePath);
        }

        static void CreateDinerMaterials()
        {
            mDWall = H.Mat("M_DinerWall", new Color(0.82f, 0.76f, 0.62f), 0.15f, "T_Ceiling", 1.6f);
            mKTile = H.Mat("M_KitchenTile", new Color(0.86f, 0.88f, 0.86f), 0.55f, "T_LobbyTile", 0.9f);
            mSnow = H.Mat("M_Snow", new Color(0.86f, 0.88f, 0.93f), 0.25f, "T_Ceiling", 3f);
            mAsphalt = H.Mat("M_Asphalt", new Color(0.12f, 0.12f, 0.13f), 0.1f, "T_Carpet", 4f);
            mBrick = H.Mat("M_Brick", new Color(0.38f, 0.2f, 0.16f), 0.1f, "T_Wainscot", 1.0f);
            mFloor = H.mTile;
            var win = H.Tex("T_WindowSnow") != null ? "T_WindowSnow" : "T_WindowRain";
            mWindowSnow = H.TexQuadMat("M_WindowSnow", win, 0.5f);
            AssetDatabase.SaveAssets();
        }

        // helpers (short names)
        static GameObject P(string prefab, Transform parent, Vector3 pos, float yaw = 0, string name = null) => H.Place(prefab, parent, pos, yaw, name);
        static Interactable I(GameObject go, string id, string spark = null, string cond = "", float sy = -1) => H.Interact(go, id, spark, cond, sy);
        static Transform Grp(string n) { var g = new GameObject(n).transform; g.SetParent(env, false); return g; }
        static void WallX(Transform p, float z, float x0, float x1, Material m, params H.Opening[] ops) => H.Wall(p, true, z, x0, x1, 0, WH, m, false, ops);
        static void WallZ(Transform p, float x, float z0, float z1, Material m, params H.Opening[] ops) => H.Wall(p, false, x, z0, z1, 0, WH, m, false, ops);

        // ================================================================ hall  (x -8..8, z 0..10)
        static void BuildHall()
        {
            var p = Grp("Hall");
            H.Box(p, "Floor", new Vector3(0, -0.05f, 5), new Vector3(16, 0.1f, 10), mFloor);
            H.Box(p, "Ceiling", new Vector3(0, WH + 0.05f, 5), new Vector3(16, 0.1f, 10), H.mCeiling);
            // south wall: entrance + two big windows (quads)
            WallX(p, 0, -8, 8, mDWall, new H.Opening(0, 1.0f, 2.1f));
            foreach (float wx in new[] { -4.6f, 4.6f })
            {
                H.WallQuad(p, "Window", new Vector3(wx, 1.65f, 0.11f), Vector3.forward, new Vector2(3.0f, 1.5f), mWindowSnow);
                H.Box(p, "Sill", new Vector3(wx, 0.88f, 0.16f), new Vector3(3.2f, 0.06f, 0.14f), H.mTrim);
                H.Box(p, "Frame", new Vector3(wx, 2.42f, 0.14f), new Vector3(3.2f, 0.05f, 0.08f), H.mTrim);
            }
            // east wall windows (the player's booth looks out here)
            WallZ(p, 8, 0, 10, mDWall);
            foreach (float wz in new[] { 2.2f, 5.0f, 7.8f })
                H.WallQuad(p, "Window", new Vector3(7.89f, 1.65f, wz), Vector3.left, new Vector2(1.9f, 1.4f), mWindowSnow);
            WallZ(p, -8, 0, 10, mDWall);
            // north wall: service hatch (counter) + kitchen door + office door + restroom door
            H.WallPiece(p, true, 10, -8, -6.0f, 0, WH, mDWall, false);
            H.WallPiece(p, true, 10, -6.0f, -5.0f, 2.1f, WH, mDWall, false);          // restroom door lintel
            H.WallPiece(p, true, 10, -5.0f, -0.8f, 0, WH, mDWall, false);
            H.WallPiece(p, true, 10, -0.8f, 0.8f, 0, 1.0f, mDWall, false);            // hatch sill
            H.WallPiece(p, true, 10, -0.8f, 0.8f, 1.83f, WH, mDWall, false);          // hatch head
            H.WallPiece(p, true, 10, 0.8f, 1.9f, 0, WH, mDWall, false);
            H.WallPiece(p, true, 10, 1.9f, 2.9f, 2.1f, WH, mDWall, false);            // kitchen door lintel
            H.WallPiece(p, true, 10, 2.9f, 4.7f, 0, WH, mDWall, false);
            H.WallPiece(p, true, 10, 4.7f, 5.7f, 2.1f, WH, mDWall, false);            // office door lintel
            H.WallPiece(p, true, 10, 5.7f, 8, 0, WH, mDWall, false);
            P("service_hatch", p, new Vector3(0, 0, 10), 0, "Hatch");
            H.MakeDoor(p, "door_kitchen", new Vector3(1.95f, 0, 10), Vector3.right, Vector3.forward, "", "");
            H.MakeDoor(p, "door_office", new Vector3(4.75f, 0, 10), Vector3.right, Vector3.forward, "", "");
            H.MakeDoor(p, "door_restroom", new Vector3(-5.95f, 0, 10), Vector3.right, Vector3.forward, "", "");
            H.MakeDoor(p, "door_front", new Vector3(-0.5f, 0, 0), Vector3.right, Vector3.back, "", "");
            I(H.WallQuad(p, "EntranceLook", new Vector3(-1.05f, 1.45f, 0.11f), Vector3.forward, new Vector2(0.6f, 1.5f), mWindowSnow, true), "i_entrance").noReach = true;   // glass panel beside the door

            // ---- booths: west (tables 1-3) and east (5-7)
            foreach (float bx in new[] { -6.9f, 6.9f })
            {
                int bi = 0;
                foreach (float bz in new[] { 2.2f, 5.0f, 7.8f })
                {
                    int num = (bx < 0 ? 1 : 5) + bi; bi++;
                    var seatA = P("booth_seat", p, new Vector3(bx, 0, bz - 0.95f), 0, $"Booth{num}_A");
                    var seatB = P("booth_seat", p, new Vector3(bx, 0, bz + 0.95f), 180, $"Booth{num}_B");
                    BoothColliders(seatA); BoothColliders(seatB);
                    var table = P("diner_table", p, new Vector3(bx, 0, bz), 90, $"Table{num}");
                    H.Id(table, $"table_{num}");
                    P("napkin_holder", p, new Vector3(bx + (bx < 0 ? 0.35f : -0.35f), 0.76f, bz + 0.15f), bx < 0 ? -90 : 90);
                    P("menu_card", p, new Vector3(bx + (bx < 0 ? 0.3f : -0.3f), 0.76f, bz - 0.2f), bx < 0 ? 100 : -100);
                    if (num == 3)
                    {
                        I(table, "i_table3");
                        var bowl = P("soup_bowl", p, new Vector3(bx + 0.25f, 0.76f, bz + 0.05f), 0, "Bowl3"); H.Id(bowl, "bowl3");
                    }
                    if (num == 7)
                    {
                        I(seatB, "i_seat7");
                        var menu = P("menu_card", p, new Vector3(bx - 0.1f, 0.76f, bz + 0.1f), -80, "Menu7"); I(menu, "i_menu");
                        var rec = P("document", p, new Vector3(bx - 0.35f, 0.765f, bz - 0.18f), 12, "Receipt7"); I(rec, "i_my_receipt", "H01", "flag:beat_B04", 0.12f); H.Id(rec, "receipt7");
                        I(H.WallQuad(p, "Window7Look", new Vector3(7.8f, 1.65f, bz), Vector3.left, new Vector2(1.9f, 1.4f), H.mBlack, true), "i_window7").noReach = true;
                        H.Anchor("a2_player_seat", new Vector3(bx - 0.1f, 0, bz + 0.85f), 180);
                    }
                }
            }

            // ---- counter
            var counter = P("diner_counter", p, new Vector3(-0.5f, 0, 8.6f), 180, "Counter");
            for (int i = 0; i < 4; i++) P("bar_stool", p, new Vector3(-2.0f + i * 1.0f, 0, 7.7f), 0, $"Stool{i + 1}");
            var pos = P("pos_terminal", p, new Vector3(1.1f, 1.06f, 8.55f), 180, "POS"); I(pos, "i_pos", "H04", H.INV, 0.45f);
            var prn = P("receipt_printer", p, new Vector3(1.65f, 1.06f, 8.45f), 180, "Printer"); I(prn, "i_printer"); H.Id(prn, "printer");
            var news = P("newspaper", p, new Vector3(-1.9f, 1.07f, 8.5f), 160, "Newspaper"); I(news, "i_newspaper", "N01");
            var last = P("document", p, new Vector3(0.2f, 1.07f, 8.4f), -8, "LastReceipt"); I(last, "i_last_receipt"); H.Id(last, "receipt"); last.SetActive(false);
            P("coffee_cup", p, new Vector3(-1.0f, 1.07f, 8.3f), 0);
            P("coffee_cup", p, new Vector3(6.4f, 0.76f, 7.5f), 30, "Cup7");
            // pay phone, jukebox, tv, coat hooks, opening photo
            var phone = P("pay_phone", p, new Vector3(-7.84f, 1.0f, 9.0f), 90, "PayPhone"); I(phone, "i_payphone");
            var juke = P("jukebox", p, new Vector3(7.2f, 0, 9.45f), -150, "Jukebox"); I(juke, "i_jukebox");
            H.Box(p, "TvShelf", new Vector3(3.6f, 2.1f, 9.75f), new Vector3(0.8f, 0.05f, 0.5f), H.mTrim, false);
            var tv = P("tv_set", p, new Vector3(3.6f, 2.125f, 9.78f), 180, "TV"); I(tv, "i_tv");
            P("coat_hooks", p, new Vector3(-1.5f, 1.7f, 0.12f), 0);
            var frame = P("wall_photo_frame", p, new Vector3(-4.5f, 1.75f, 9.86f), 180, "OpeningPhoto");
            var pa = H.WallQuad(p, "Photo_A", new Vector3(-4.5f, 1.75f, 9.835f), Vector3.back, new Vector2(0.7f, 0.5f), H.TexQuadMat("M_DinerPhoto_A", TexOr("P_DinerPhoto_A", "P_GroupPhoto_A"), 0.1f));
            var pb = H.WallQuad(p, "Photo_B", new Vector3(-4.5f, 1.75f, 9.835f), Vector3.back, new Vector2(0.7f, 0.5f), H.TexQuadMat("M_DinerPhoto_B", TexOr("P_DinerPhoto_B", "P_GroupPhoto_B"), 0.1f));
            H.Id(pa, "photo_a"); H.Id(pb, "photo_b"); pb.SetActive(false);
            I(frame, "i_photo");
            // neon in the south window, emergency lights
            P("neon_sign", p, new Vector3(-4.6f, 2.0f, 0.2f), 0, "Neon");
            foreach (var ex in new[] { new Vector3(-7.7f, 2.7f, 9.0f), new Vector3(7.7f, 2.7f, 1.0f), new Vector3(0, 2.7f, 9.85f) })
            {
                var em = P("emergency_light", p, ex, ex.z > 9 ? 180 : (ex.x < 0 ? 90 : -90), "Emergency");
                var l = em.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(0.35f, 1f, 0.5f); l.intensity = 0f; l.range = 7f;
                H.Id(em, "emergency_" + (ex.x < 0 ? "w" : ex.x > 0 ? "e" : "n"));
            }
            // lights: warm pendants over the booths, counter spots
            foreach (float bz in new[] { 2.2f, 5.0f, 7.8f })
                foreach (float bx in new[] { -6.5f, 6.5f })
                {
                    P("ceiling_lamp", p, new Vector3(bx, WH, bz), 0);
                    H.PointLight("L_Booth", new Vector3(bx, 2.35f, bz), new Color(1f, 0.74f, 0.46f), 0.55f, 4.2f, false, true);
                }
            foreach (float cx in new[] { -1.8f, 0.6f })
                H.PointLight("L_Counter", new Vector3(cx, 2.5f, 8.2f), new Color(1f, 0.82f, 0.56f), 0.8f, 5f, true, true);
            H.PointLight("L_Door", new Vector3(0, 2.4f, 1.2f), new Color(0.8f, 0.85f, 1f), 0.6f, 4f, false, false);
        }

        static string TexOr(string a, string b) => H.Tex(a) != null ? a : b;

        /// <summary>The prefab's single bounds box (1.3 × 1.2 × 0.66) swallowed anyone sitting in the booth, so the crosshair
        /// hit the bench instead of the person. Split it into the seat block and a thin backrest behind the sitter.</summary>
        static void BoothColliders(GameObject seat)
        {
            foreach (var c in seat.GetComponents<BoxCollider>()) Object.DestroyImmediate(c);
            var s = seat.AddComponent<BoxCollider>(); s.center = new Vector3(0, 0.255f, -0.02f); s.size = new Vector3(1.3f, 0.51f, 0.64f);
            var b = seat.AddComponent<BoxCollider>(); b.center = new Vector3(0, 0.525f, -0.27f); b.size = new Vector3(1.3f, 1.05f, 0.12f);   // back face stays inside the old box (0.33) and low enough that aiming past it (jukebox behind Booth7_B) clears the edge
        }
        static Door FindDoor(string id)
        {
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None)) if (d.name == "Door_" + id) return d;
            return null;
        }

        // ================================================================ kitchen (x -3..3, z 10..15), office (3..8), restroom (-8..-3)
        static void BuildKitchenAndRooms()
        {
            var p = Grp("Back");
            // floors / ceilings
            H.Box(p, "KFloor", new Vector3(0, -0.05f, 12.5f), new Vector3(6, 0.1f, 5), mKTile);
            H.Box(p, "KCeiling", new Vector3(0, WH + 0.05f, 12.5f), new Vector3(6, 0.1f, 5), H.mCeiling);
            H.Box(p, "OFloor", new Vector3(5.5f, -0.05f, 11.5f), new Vector3(5, 0.1f, 3), H.mWood);
            H.Box(p, "OCeiling", new Vector3(5.5f, WH + 0.05f, 11.5f), new Vector3(5, 0.1f, 3), H.mCeiling);
            H.Box(p, "RFloor", new Vector3(-5.5f, -0.05f, 11.25f), new Vector3(5, 0.1f, 2.5f), mKTile);
            H.Box(p, "RCeiling", new Vector3(-5.5f, WH + 0.05f, 11.25f), new Vector3(5, 0.1f, 2.5f), H.mCeiling);
            H.Box(p, "HFloor", new Vector3(-5.5f, -0.05f, 13.75f), new Vector3(5, 0.1f, 2.5f), H.mWood);     // hidden room (HE3)
            H.Box(p, "HCeiling", new Vector3(-5.5f, WH + 0.05f, 13.75f), new Vector3(5, 0.1f, 2.5f), H.mCeiling);
            // walls
            WallZ(p, 3, 10, 15, mKTile);                                   // kitchen | office
            WallX(p, 13, 3, 8, mDWall);                                    // office north
            WallZ(p, 8, 10, 13, mDWall);                                   // office east
            WallX(p, 12.5f, -8, -3, mKTile);                               // restroom north (hidden room behind)
            WallZ(p, -8, 10, 15, mDWall);                                  // west exterior
            WallX(p, 15, -8, 3, mKTile, new H.Opening(1.8f, 1.0f, 2.1f)); // kitchen north with back door
            WallX(p, 15, 3, 8, mBrick);                                    // building rear (behind office = outside wall)
            // kitchen west wall: normal piece + the piece that becomes the new door
            H.WallPiece(p, false, -3, 10, 13.2f, 0, WH, mKTile, false);
            var nw = H.Box(p, "Wall_NewDoor", new Vector3(-3, WH / 2, 13.7f), new Vector3(H.WallT, WH, 1.0f), mKTile); H.Id(nw, "newdoor_wall");
            H.WallPiece(p, false, -3, 14.2f, 15, 0, WH, mKTile, false);
            var nd = new GameObject("NewDoorRoot"); nd.transform.SetParent(p, false); H.Id(nd, "newdoor_root");
            H.MakeDoor(nd.transform, "door_newroom", new Vector3(-3, 0, 13.25f), Vector3.forward, Vector3.left, "", "");
            var slips = P("paper_stack", nd.transform, new Vector3(-5.5f, 0.905f, 13.8f), 10, "OrderSlips"); I(slips, "i_kitchen_newdoor", "H10", "flag:newdoor_open");
            P("prep_table", nd.transform, new Vector3(-5.5f, 0, 13.8f), 0);
            H.PointLight("L_NewRoom", new Vector3(-5.5f, 2.4f, 13.8f), new Color(0.6f, 0.75f, 0.9f), 0.5f, 4f, false, true);
            nd.SetActive(false);
            H.MakeDoor(p, "door_back", new Vector3(1.3f, 0, 15), Vector3.right, Vector3.forward, "", "");
            // kitchen contents
            P("kitchen_range", p, new Vector3(0.2f, 0, 14.6f), 180, "Range");
            var sink = P("kitchen_sink", p, new Vector3(-2.6f, 0, 12.0f), 90, "Sink"); I(sink, "i_sink", "H05", H.INV, 1.0f);
            var shelf = P("kitchen_shelf", p, new Vector3(-2.8f, 0, 10.8f), 90, "Shelf"); I(shelf, "i_shelf_med");
            P("prep_table", p, new Vector3(0.6f, 0, 12.0f), 0, "Prep");
            P("trash_bin", p, new Vector3(2.5f, 0, 14.3f), 0);
            P("soup_bowl", p, new Vector3(0.4f, 0.9f, 12.1f), 0);
            H.PointLight("L_Kitchen1", new Vector3(-1.2f, 2.7f, 11.6f), new Color(0.85f, 0.95f, 1f), 1.1f, 5f, false, true);
            H.PointLight("L_Kitchen2", new Vector3(1.4f, 2.7f, 13.6f), new Color(0.85f, 0.95f, 1f), 1.1f, 5f, false, true);
            // office
            P("desk", p, new Vector3(6.3f, 0, 12.3f), 180, "OfficeDesk");
            P("chair", p, new Vector3(6.3f, 0, 11.5f), 0);
            var safe = P("safe", p, new Vector3(4.0f, 0, 12.4f), 150, "Safe"); I(safe, "i_safe", "H08", H.INV, 0.8f);
            var ledger = P("ledger_book", p, new Vector3(6.0f, 0.76f, 12.2f), 15, "Ledger"); I(ledger, "i_ledger");
            P("file_cabinet", p, new Vector3(7.5f, 0, 12.4f), -90);
            H.PointLight("L_Office", new Vector3(5.8f, 2.5f, 11.6f), new Color(1f, 0.8f, 0.55f), 0.8f, 4f, false, true);
            // restroom
            P("mirror", p, new Vector3(-6.5f, 1.55f, 12.38f), 180);
            var rwin = H.WallQuad(p, "RestroomWindow", new Vector3(-4.0f, 1.9f, 12.39f), Vector3.back, new Vector2(0.7f, 0.5f), mWindowSnow);
            I(H.WallQuad(p, "RestroomLook", new Vector3(-5.5f, 1.3f, 11.0f), Vector3.back, new Vector2(1.2f, 2.0f), H.mBlack, true), "i_restroom").noReach = true;
            H.PointLight("L_Restroom", new Vector3(-5.5f, 2.6f, 11.2f), new Color(0.8f, 0.9f, 1f), 0.5f, 3.5f, false, true);
        }

        // ================================================================ back yard (z 15..22)
        static void BuildBackYard()
        {
            var p = Grp("BackYard");
            H.Box(p, "Snow", new Vector3(0, -0.05f, 18.5f), new Vector3(16, 0.1f, 7), mSnow);
            H.Box(p, "Fence_N", new Vector3(0, 1.1f, 22), new Vector3(16, 2.2f, 0.2f), H.mDark);
            H.Box(p, "Fence_W", new Vector3(-8, 1.1f, 18.5f), new Vector3(0.2f, 2.2f, 7), H.mDark);
            H.Box(p, "Fence_E", new Vector3(8, 1.1f, 18.5f), new Vector3(0.2f, 2.2f, 7), H.mDark);
            H.Box(p, "Sky", new Vector3(0, 9, 11), new Vector3(60, 0.2f, 60), H.mBlack, false);
            // walk-in freezer (hollow; door toward the kitchen at z = 17.2, opening x -3.45..-2.55)
            var steel = H.Mat("M_FreezerSteel", new Color(0.66f, 0.68f, 0.70f), 0.35f, null, 1f, 0.25f); var steelD = H.Mat("M_FreezerSteelDark", new Color(0.30f, 0.31f, 0.33f), 0.3f, null, 1f, 0.2f);
            var fz = new GameObject("Freezer"); fz.transform.SetParent(p, false);
            var ft = fz.transform; float fh = 2.2f;
            H.Box(ft, "F_Back", new Vector3(-3, fh / 2, 19.55f), new Vector3(2.4f, fh, 0.1f), steel);
            H.Box(ft, "F_L", new Vector3(-4.15f, fh / 2, 18.4f), new Vector3(0.1f, fh, 2.4f), steel);
            H.Box(ft, "F_R", new Vector3(-1.85f, fh / 2, 18.4f), new Vector3(0.1f, fh, 2.4f), steel);
            H.Box(ft, "F_FrontL", new Vector3(-3.8f, fh / 2, 17.2f), new Vector3(0.7f, fh, 0.1f), steel);
            H.Box(ft, "F_FrontR", new Vector3(-2.2f, fh / 2, 17.2f), new Vector3(0.7f, fh, 0.1f), steel);
            H.Box(ft, "F_Head", new Vector3(-3, 2.1f, 17.2f), new Vector3(1.0f, 0.2f, 0.1f), steel);
            H.Box(ft, "F_Roof", new Vector3(-3, fh + 0.08f, 18.4f), new Vector3(2.5f, 0.16f, 2.5f), steelD);
            H.Box(ft, "F_Floor", new Vector3(-3, 0.02f, 18.4f), new Vector3(2.3f, 0.04f, 2.3f), steelD, false);
            H.Box(ft, "F_Frame", new Vector3(-3, 1.05f, 17.14f), new Vector3(1.1f, 2.1f, 0.04f), steelD, false);
            H.Box(ft, "F_Compressor", new Vector3(-3.9f, fh + 0.3f, 19.4f), new Vector3(0.5f, 0.4f, 0.5f), steelD, false);
            P("snow_pile", p, new Vector3(-4.6f, 0, 17.0f), 15);
            H.MakeDoor(p, "door_freezer", new Vector3(-3.45f, 0, 17.2f), Vector3.right, Vector3.back, "phase<Investigation", "i_freezer_door", "freezer_door");
            var log = H.WallQuad(p, "TempLog", new Vector3(-2.25f, 1.5f, 17.17f), Vector3.back, new Vector2(0.22f, 0.3f), H.TexQuadMat("M_TempLog", "T_Notice", 0f), true);
            I(log, "i_freezer_door", "H03", H.INV, 0.2f);
            var inner = new GameObject("FreezerInterior"); inner.transform.SetParent(p, false);
            H.PointLight("L_Freezer", new Vector3(-3, 2.0f, 18.4f), new Color(0.7f, 0.85f, 1f), 0.9f, 3.5f, false, true, "freezer_light");
            for (int i = 0; i < 6; i++) H.Box(inner.transform, "Crate", new Vector3(-3.9f + (i % 3) * 0.9f, 0.3f + (i / 3) * 0.6f, 19.2f), new Vector3(0.7f, 0.55f, 0.6f), H.mWood);
            // footprints in the snow (interaction) + piles + dumpster
            var fp = H.Box(p, "Footprints", new Vector3(1.0f, 0.01f, 16.3f), new Vector3(1.6f, 0.03f, 2.2f), mSnow); I(fp, "i_backdoor", "H06", H.INV, 0.2f).noReach = true;
            P("snow_pile", p, new Vector3(6.5f, 0, 20.5f), 20); P("snow_pile", p, new Vector3(-6.5f, 0, 21.0f), -40); P("snow_pile", p, new Vector3(2.5f, 0, 21.2f), 70);
            P("trash_dumpster", p, new Vector3(5.5f, 0, 17.6f), 160, "Dumpster");
            H.PointLight("L_Yard", new Vector3(1.8f, 3.0f, 15.6f), new Color(1f, 0.7f, 0.35f), 1.2f, 7f, true, true, "yard_lamp");
            H.Box(p, "YardLampArm", new Vector3(1.8f, 3.1f, 15.3f), new Vector3(0.1f, 0.1f, 0.6f), H.mDark, false);
        }

        // ================================================================ front yard (z -9..0): parking, the two trucks
        static void BuildFrontYard()
        {
            var p = Grp("FrontYard");
            H.Box(p, "Lot", new Vector3(0, -0.05f, -4.5f), new Vector3(24, 0.1f, 9), mSnow);
            H.Box(p, "Road", new Vector3(0, -0.04f, -8.6f), new Vector3(60, 0.08f, 1.5f), mAsphalt);
            // outside skin (brick), leaving the doorway open
            H.Box(p, "Facade_L", new Vector3(-4.4f, WH / 2 + 0.3f, -0.12f), new Vector3(7.7f, WH + 0.6f, 0.05f), mBrick, false);
            H.Box(p, "Facade_R", new Vector3(4.4f, WH / 2 + 0.3f, -0.12f), new Vector3(7.7f, WH + 0.6f, 0.05f), mBrick, false);
            H.Box(p, "Facade_T", new Vector3(0, 2.85f, -0.12f), new Vector3(1.1f, 1.5f, 0.05f), mBrick, false);
            H.Box(p, "Roof", new Vector3(0, WH + 0.35f, 7.5f), new Vector3(16.6f, 0.5f, 15.6f), H.mDark, false);
            H.Box(p, "Awning", new Vector3(0, 2.55f, -0.7f), new Vector3(16.4f, 0.08f, 1.4f), (ModelLibrary.PaletteMat("Vinyl_Red") ?? H.mDark), false);
            var tv = P("box_truck", p, new Vector3(5.5f, 0, -5.5f), 165, "VictimTruck"); I(tv, "i_truck_victim", "H02", H.INV, 1.6f); H.Id(tv, "truck_victim");
            var tj = P("box_truck", p, new Vector3(-5.5f, 0, -5.8f), 200, "TruckerTruck"); I(tj, "i_truck_trucker");
            P("snow_pile", p, new Vector3(-10f, 0, -3f), 0); P("snow_pile", p, new Vector3(10f, 0, -2f), 90);
            H.PointLight("L_Lot", new Vector3(0, 4.2f, -3.5f), new Color(1f, 0.72f, 0.4f), 1.6f, 11f, true, true, "lot_lamp");
            H.Box(p, "LotPole", new Vector3(0.8f, 2.2f, -3.5f), new Vector3(0.12f, 4.4f, 0.12f), H.mDark);
            H.Box(p, "Fence_S", new Vector3(0, 0.5f, -9.6f), new Vector3(60, 1f, 0.1f), H.mDark);
            H.Box(p, "SkyS", new Vector3(0, 9, -4), new Vector3(60, 0.2f, 20), H.mBlack, false);
        }

        // ================================================================ weather: snowfall outside, dust inside
        static void BuildWeather()
        {
            var p = Grp("Weather");
            var partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var flake = H.TransparentMat($"{H.ArchMat}/M_SnowFlake.mat", partShader, H.Tex("T_Mote"), new Color(0.92f, 0.95f, 1f, 0.9f), false);
            var mote = H.TransparentMat($"{H.ArchMat}/M_Mote.mat", partShader, H.Tex("T_Mote"), new Color(1f, 0.9f, 0.75f, 0.6f), true);
            Snow(p, "Snow_Back", new Vector3(0, 4.5f, 18.5f), new Vector3(16f, 1f, 7f), 260f, flake);
            Snow(p, "Snow_Front", new Vector3(0, 5f, -4.5f), new Vector3(24f, 1f, 9f), 360f, flake);
            H.Dust(p, "Dust_Hall", new Vector3(0, 1.7f, 5f), new Vector3(15f, 2.8f, 9.5f), 12f, mote);
            H.Dust(p, "Dust_Kitchen", new Vector3(0, 1.6f, 12.5f), new Vector3(5.5f, 2.6f, 4.5f), 5f, mote);
        }

        static void Snow(Transform parent, string name, Vector3 center, Vector3 size, float rate, Material mat)
        {
            var ps = H.Particles(parent, name, center, mat);
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.playOnAwake = true; main.duration = 10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 9f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.07f);
            main.startColor = new Color(0.92f, 0.95f, 1f, 0.85f);
            main.maxParticles = 3600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.02f;
            var em = ps.emission; em.rateOverTime = rate;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = size;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(0.25f, 0.8f); vel.y = new ParticleSystem.MinMaxCurve(-0.9f, -0.45f); vel.z = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            var nz = ps.noise; nz.enabled = true; nz.strength = 0.35f; nz.frequency = 0.35f; nz.scrollSpeed = 0.2f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.1f), new GradientAlphaKey(1, 0.85f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var coll = ps.collision; coll.enabled = true; coll.type = ParticleSystemCollisionType.World; coll.mode = ParticleSystemCollisionMode.Collision3D;
            coll.lifetimeLoss = 1f; coll.quality = ParticleSystemCollisionQuality.Medium; coll.collidesWith = ~0;
        }

        // ================================================================ ambience: the clock over the counter (stops at 01:40), TV flicker, hum
        static void BuildAmbience()
        {
            var p = Grp("Ambience");
            var hours = new List<Transform>(); var mins = new List<Transform>(); var stops = new List<bool>(); var ticks = new List<AudioSource>();
            H.Clock(p, "Clock_Counter", new Vector3(-3.4f, 2.4f, 9.87f), 180, true, hours, mins, stops, ticks);
            var amb = p.gameObject.AddComponent<Ambience>();
            amb.lightningEnabled = false;
            amb.stoppedAtMinutes = 1 * 60 + 40;
            amb.hourHands = hours.ToArray(); amb.minuteHands = mins.ToArray(); amb.stopsAtIncident = stops.ToArray(); amb.clockTicks = ticks.ToArray();
            // TV glow (news: the blizzard warning)
            var tvl = H.PointLight("L_TV", new Vector3(3.6f, 2.0f, 9.3f), new Color(0.6f, 0.75f, 1f), 0.35f, 3.5f, false, false);
            amb.tvLight = tvl;
            var tvGo = GameObject.Find("TV");
            if (tvGo != null) H.LoopSource(tvGo, "sfx_tv_loop", 0.18f, 5f);
            // freezer compressor hum in the yard
            var fz = GameObject.Find("Freezer");
            if (fz != null) H.LoopSource(fz, "amb_roomtone_loop", 0.3f, 6f);
        }

        // ================================================================ anchors
        static void BuildAnchors()
        {
            H.Anchor("spawn_title", new Vector3(3.5f, 0, 1.4f), -30);
            H.Anchor("spawn_start", new Vector3(0, 0, 1.2f), 0);
            H.Anchor("spawn_wake", new Vector3(6.0f, 0, 6.3f), -90);
            H.Anchor("a2_o_counter", new Vector3(-0.4f, 0, 9.4f), 180);
            H.Anchor("a2_o_back", new Vector3(1.6f, 0, 11.2f), 200);
            H.Anchor("a2_o_gap", new Vector3(2.6f, 0, 9.3f), 0);              // east end of the counter (way in/out)
            H.Anchor("a2_door_k", new Vector3(2.4f, 0, 10.0f), 0);            // kitchen doorway
            H.Anchor("a2_hall_mid", new Vector3(2.6f, 0, 6.6f), 0);           // south of the stools
            H.Anchor("a2_o_serve", new Vector3(-6.0f, 0, 7.0f), -90);
            H.Anchor("a2_o_table3", new Vector3(-5.6f, 0, 7.8f), -100);
            H.Anchor("a2_o_table7", new Vector3(5.5f, 0, 7.3f), 90);
            H.Anchor("a2_v_mid", new Vector3(1.2f, 0, 5.0f), 0);
            H.Anchor("a2_o_kitchen", new Vector3(-0.5f, 0, 12.6f), 0);
            H.Anchor("a2_v_enter", new Vector3(0, 0, 1.0f), 0);
            H.Anchor("a2_v_back", new Vector3(0.0f, 0, 10.9f), 20);
            H.Anchor("a2_v_table3", new Vector3(-6.9f, 0, 6.95f), 0);          // seated on bench A, facing the table
            H.Anchor("a2_v_stand3", new Vector3(-5.4f, 0, 7.4f), 90);
            H.Anchor("a2_h_kitchen", new Vector3(-1.4f, 0, 12.2f), 180);
            H.Anchor("a2_h_hall", new Vector3(2.9f, 0, 8.6f), 200);
            H.Anchor("a2_j_stool", new Vector3(-1.0f, 0, 7.75f), 0);            // seated at the counter
            H.Anchor("a2_j_stand", new Vector3(-1.0f, 0, 7.0f), 0);
            H.Anchor("a2_s_corner", new Vector3(6.9f, 0, 3.05f), 180);          // seated, east booth 5, facing the door
            H.Anchor("a2_backdoor_in", new Vector3(1.8f, 0, 14.0f), 0);
            H.Anchor("a2_backdoor_out", new Vector3(1.8f, 0, 15.9f), 0);
            H.Anchor("a2_freezer_front", new Vector3(-3, 0, 16.4f), 0);
            H.Anchor("a2_freezer_in", new Vector3(-3, 0, 18.2f), 0);
            H.Anchor("a2_gather_o", new Vector3(-1.9f, 0, 16.2f), -40);
            H.Anchor("a2_gather_h", new Vector3(-4.1f, 0, 16.0f), 40);
            H.Anchor("a2_gather_j", new Vector3(-2.0f, 0, 15.6f), -20);
            H.Anchor("pos_freezer_door", new Vector3(-3, 0, 17.2f), 0);
            H.Anchor("pos_printer", new Vector3(1.65f, 1.06f, 8.45f), 0);
        }

        // ================================================================ NPCs
        static void BuildNPCs()
        {
            var rigs = ModelLibrary.LoadRigs();
            var map = new Dictionary<string, (string avatar, float height, float speed)>
            {
                { "owner", ("owner", 1.74f, 1.15f) }, { "parttime", ("parttime", 1.62f, 1.3f) }, { "trucker", ("trucker", 1.78f, 1.2f) },
                { "stranger", ("stranger", 1.72f, 1.0f) }, { "victim", ("victim2", 1.70f, 1.0f) },
            };
            var built = new Dictionary<string, NPCController>();
            foreach (var kv in map)
            {
                string id = kv.Key; var (avatar, height, speed) = kv.Value;
                var root = new GameObject("NPC_" + id); root.transform.SetParent(npcs, false);
                var npc = root.AddComponent<NPCController>();
                npc.npcId = id; npc.talkable = id != "victim"; npc.walkSpeed = speed;
                string model = CharacterRig.HasModel(avatar) ? avatar : CharacterRig.HasModel(id) ? id : null;
                if (model == null)
                {
                    // fallback: borrow an EP.01 avatar so the scene still works
                    model = id == "parttime" ? "cleaner" : id == "trucker" ? "guest" : id == "victim" ? "victim" : "manager";
                }
                CharacterRig.Setup(npc, root.transform, model, height);
                var cap = root.AddComponent<CapsuleCollider>(); cap.height = height; cap.radius = 0.28f; cap.center = new Vector3(0, height / 2, 0);
                H.Id(root, "npc_" + id);
                CharacterPortraits.Render(npc, id == "victim" || id == "stranger" ? "ep02_" + id : id);   // keep the EP.01 renders intact
                built[id] = npc;
            }
            // opening photograph (1999): owner's father = staff_a if present, young owner, victim
            try
            {
                CharacterPortraits.GroupPhoto(built, npcs, new CharacterPortraits.PhotoSpec
                {
                    row = new[] { ("staff_a", NpcPose.HandsClasped, -1.2f, 6.9f, 176f), ("owner", NpcPose.Idle, -0.2f, 6.8f, 180f), ("victim", NpcPose.HandsInPockets, 0.9f, 6.9f, 184f) },
                    temps = new[] { (1.76f, "staff_a") },
                    strangerPos = new Vector3(2.3f, 0, 7.6f), strangerYaw = 186f,
                    camPos = new Vector3(-0.1f, 1.45f, 2.9f), camLook = new Vector3(-0.1f, 1.4f, 7.5f), flashPos = new Vector3(0, 1.8f, 3.3f), fov = 38f,
                    outA = ModelLibrary.Root + "/Art/Textures/P_DinerPhoto_A.png", outB = ModelLibrary.Root + "/Art/Textures/P_DinerPhoto_B.png",
                    thumb = ModelLibrary.Root + "/Resources/UI/thumb2_H09.png",
                });
            }
            catch (System.Exception e) { Debug.LogWarning("[Diner] photo: " + e.Message); }
            // H07: the part-timer's 01:17 selfie in the back alley, the owner with the tray seen through the open back door
            try
            {
                CharacterPortraits.PhoneSelfie(built, new Vector3(0.35f, 0, 16.55f), 150f, new Vector3(1.75f, 0, 13.3f), 160f,
                    new Vector3(0.95f, 1.52f, 16.95f), new Vector3(1.75f, 1.25f, 13.6f), FindDoor("door_back"),
                    ModelLibrary.Root + "/Resources/UI/thumb2_H07.png");
            }
            catch (System.Exception e) { Debug.LogWarning("[Diner] selfie: " + e.Message); }
            foreach (var kv in built) kv.Value.transform.position = new Vector3(0, -50, 0);

            // the body in the freezer
            var bodyRoot = new GameObject("VictimBody"); bodyRoot.transform.SetParent(npcs, false);
            string vm = CharacterRig.HasModel("victim2") ? "victim2" : "victim";
            if (CharacterRig.HasModel(vm))
            {
                var tmp = bodyRoot.AddComponent<NPCController>(); tmp.npcId = "corpse";
                CharacterRig.Setup(tmp, bodyRoot.transform, vm, 1.70f);
                tmp.ApplyLying();
                var fc = tmp.face; Object.DestroyImmediate(tmp);
                if (fc != null) { fc.eyesShut = true; fc.expression = new[] { "AU_43_L_EyeClosed=100", "AU_43_R_EyeClosed=100", "AU_45_Blink=100" }; }
            }
            bodyRoot.transform.position = new Vector3(-3.9f, 0, 17.9f);
            bodyRoot.transform.rotation = Quaternion.Euler(0, 250, 0);
            var bc = bodyRoot.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.15f, -0.9f); bc.size = new Vector3(0.8f, 0.3f, 1.9f);
            var it = bodyRoot.AddComponent<Interactable>(); it.interactionId = "i_body"; it.sparkleItem = "H00"; it.sparkleOffset = new Vector3(0, 0.45f, -1.2f);
            H.Id(bodyRoot, "victim_body");
            bodyRoot.SetActive(false);
        }
    }
}
