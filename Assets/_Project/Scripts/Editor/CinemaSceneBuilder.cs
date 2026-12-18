using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using H = LastVisitor.EditorTools.HotelSceneBuilder;

namespace LastVisitor.EditorTools
{
    /// <summary>
    /// EP.03 「마지막 상영」 — Lumen Cinema (menu: 마지막 방문자/4. 극장 씬 생성). Two floors:
    ///   1F  lobby (x -8..8, z 0..12, h 4.4): box office (west), schedule board, concession, benches, opening photo
    ///       auditorium (x -7..7, z 12..32, h 8): 8 rows × 10 seats, stage + screen (ScreenPlayer)
    ///       east stairwell (x 8..10.4): 18 steps from z 10.2 (y 0) up to z 3.8 (y 4.5)
    ///   2F  (y 4.5, h 2.8) corridor z 1.2..3.8; restroom | hidden room (HE3) | projection booth | storage
    /// The booth window (z 12, x 0.25..0.95, y 5.45..6.05) looks down the hall to the screen.
    /// </summary>
    public static class CinemaSceneBuilder
    {
        public const string ScenePath = ModelLibrary.Root + "/Scenes/Cinema.unity";
        const float LH = 4.4f;     // lobby height (2F slab underside)
        const float F2 = 4.5f;     // 2F floor
        const float H2 = 2.8f;     // 2F room height
        const float AH = 8f;       // auditorium height
        static Material mLobbyWall, mHallWall, mBoothWall, mScreen, mBoard;
        static Transform env, lights, anchors, npcs;

        [MenuItem("마지막 방문자/4. 극장 씬 생성 (EP.03)", priority = 4)]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ModelLibrary.EnsureFolder(ModelLibrary.Root + "/Scenes");
            ModelLibrary.EnsureFolder(H.ArchMat);
            H.PrepareTextures();
            H.CreateMaterials();
            CreateCinemaMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            env = new GameObject("Environment").transform;
            lights = new GameObject("Lights").transform;
            anchors = new GameObject("Anchors").transform;
            npcs = new GameObject("NPCs").transform;
            H.envRoot = env; H.lightRoot = lights; H.anchorRoot = anchors; H.npcRoot = npcs;

            BuildLobby();
            BuildBoxOffice();
            BuildStairs();
            BuildAuditorium();
            BuildSecondFloor();
            BuildAmbience();
            BuildAnchors();
            BuildNPCs();
            foreach (var ab in new[] { "A", "B" })
            {
                var tex = H.Tex("P_CinemaPhoto_" + ab);
                if (tex == null) continue;
                var ti = AssetImporter.GetAtPath($"{H.TexDir}/P_CinemaPhoto_{ab}.png") as TextureImporter;
                if (ti != null && ti.wrapMode != TextureWrapMode.Clamp) { ti.wrapMode = TextureWrapMode.Clamp; ti.SaveAndReimport(); }
                H.TexQuadMat("M_CinemaPhoto_" + ab, "P_CinemaPhoto_" + ab, 0.1f);
            }
            H.BuildInspectStage();
            H.BuildRenderSettings();
            RenderSettings.fogDensity = 0.012f; RenderSettings.fogColor = new Color(0.03f, 0.02f, 0.02f);
            RenderSettings.ambientLight = new Color(0.08f, 0.065f, 0.06f);
            RenderScreenFrames();
            H.BuildPlayer();
            H.BuildManagers(3);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == H.ScenePath)) list.Insert(0, new EditorBuildSettingsScene(H.ScenePath, true));
            if (!list.Exists(s => s.path == DinerSceneBuilder.ScenePath) && File.Exists(DinerSceneBuilder.ScenePath)) list.Add(new EditorBuildSettingsScene(DinerSceneBuilder.ScenePath, true));
            if (!list.Exists(s => s.path == ScenePath)) list.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[마지막 방문자] 극장 씬 생성 완료 → " + ScenePath);
        }

        static void CreateCinemaMaterials()
        {
            mLobbyWall = H.Mat("M_CinemaLobbyWall", new Color(0.42f, 0.16f, 0.15f), 0.18f, "T_Wallpaper", 1.4f);
            mHallWall = H.Mat("M_CinemaHallWall", new Color(0.20f, 0.09f, 0.10f), 0.1f, "T_Wallpaper", 2.2f);
            mBoothWall = H.Mat("M_BoothWall", new Color(0.46f, 0.47f, 0.45f), 0.08f, "T_Ceiling", 2f);
            mScreen = ModelLibrary.GetOrCreateMat($"{H.ArchMat}/M_CinemaScreen.mat");
            var first = AssetDatabase.LoadAssetAtPath<Texture2D>(ModelLibrary.Root + "/Resources/Screen/scr_idle.png");
            ModelLibrary.SetupLit(mScreen, new Color(0.08f, 0.08f, 0.08f), 0f, 0.05f, first, Vector2.one);
            ModelLibrary.SetEmission(mScreen, Color.black, first);   // keeps the _EMISSION variant in builds
            EditorUtility.SetDirty(mScreen);
            mBoard = H.TexQuadMat("M_Schedule_A", H.Tex("T_Schedule_A") != null ? "T_Schedule_A" : "T_Notice", 0.05f);
            if (H.Tex("T_Schedule_B") != null) H.TexQuadMat("M_Schedule_B", "T_Schedule_B", 0.05f);
            for (int i = 1; i <= 3; i++) if (H.Tex("T_Poster_" + i) != null) H.TexQuadMat("M_Poster_" + i, "T_Poster_" + i, 0.35f);
            AssetDatabase.SaveAssets();
        }

        // helpers
        static GameObject P(string prefab, Transform parent, Vector3 pos, float yaw = 0, string name = null) => H.Place(prefab, parent, pos, yaw, name);
        static Interactable I(GameObject go, string id, string spark = null, string cond = "", float sy = -1) => H.Interact(go, id, spark, cond, sy);
        static Transform Grp(string n, Transform parent = null) { var g = new GameObject(n).transform; g.SetParent(parent != null ? parent : env, false); return g; }
        static Material MatOr(string name, string fallbackTex)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{H.ArchMat}/{name}.mat");
            return m != null ? m : H.TexQuadMat(name + "_fb", fallbackTex, 0.1f);
        }
        static GameObject Hit(Transform p, string name, Vector3 c, Vector3 size)
        {
            var go = new GameObject(name); go.transform.SetParent(p, false); go.transform.position = c;
            var bc = go.AddComponent<BoxCollider>(); bc.size = size; return go;
        }

        // ================================================================ lobby
        static void BuildLobby()
        {
            var p = Grp("Lobby");
            H.Box(p, "Floor", new Vector3(0, -0.05f, 6), new Vector3(16, 0.1f, 12), H.mTile);
            H.Box(p, "Runner", new Vector3(0, 0.005f, 5.5f), new Vector3(2.4f, 0.01f, 10.5f), H.mCarpet, false);
            H.Box(p, "Slab2F", new Vector3(0, LH + 0.05f, 6), new Vector3(16, 0.1f, 12), H.mCeiling);   // lobby ceiling = 2F floor
            // walls
            H.Wall(p, true, 0, -8, 8, 0, LH, mLobbyWall, true, new[] { new H.Opening(0, 1.0f, 2.2f) });
            H.Wall(p, false, -8, 0, 12, 0, LH, mLobbyWall, true, new H.Opening[0]);
            H.Wall(p, false, 8, 0, 12, 0, LH, mLobbyWall, true, new[] { new H.Opening(11.1f, 1.4f, 2.5f) });
            H.Wall(p, true, 12, -8, 8, 0, LH, mLobbyWall, true, new[] { new H.Opening(-4.5f, 1.6f, 2.5f), new H.Opening(4.5f, 1.6f, 2.5f) });
            H.MakeDoor(p, "door_front", new Vector3(-0.45f, 0, 0), Vector3.right, Vector3.back, "", "");
            var glass = H.WallQuad(p, "EntranceLook", new Vector3(-1.3f, 1.45f, 0.11f), Vector3.forward, new Vector2(0.6f, 1.6f), H.mBlack, true);
            I(glass, "i_entrance").noReach = true;
            P("marquee_sign", p, new Vector3(0, 3.0f, 0.16f), 0, "Marquee");
            foreach (float x in new[] { -4.5f, 4.5f })
            {
                P("exit_sign", p, new Vector3(x, 2.75f, 11.88f), 180);
                P("velvet_rope", p, new Vector3(x + (x < 0 ? 1.4f : -1.4f), 0, 10.9f), 90);
            }
            // posters
            var pfA = P("poster_frame", p, new Vector3(-4.6f, 1.7f, 0.14f), 0, "Poster1");
            H.WallQuad(p, "PosterPic1", new Vector3(-4.6f, 1.7f, 0.17f), Vector3.forward, new Vector2(0.66f, 0.96f), MatOr("M_Poster_1", "T_Painting_Hotel"));
            I(pfA, "i_poster");
            P("poster_frame", p, new Vector3(4.2f, 1.7f, 0.14f), 0, "Poster2");
            H.WallQuad(p, "PosterPic2", new Vector3(4.2f, 1.7f, 0.17f), Vector3.forward, new Vector2(0.66f, 0.96f), MatOr("M_Poster_2", "T_Painting_Lighthouse"));
            P("poster_frame", p, new Vector3(-2.2f, 1.7f, 11.86f), 180, "Poster3");
            H.WallQuad(p, "PosterPic3", new Vector3(-2.2f, 1.7f, 11.83f), Vector3.back, new Vector2(0.66f, 0.96f), MatOr("M_Poster_3", "T_Notice"));
            // concession (closed), benches, newspapers, plant
            var con = P("concession_counter", p, new Vector3(6.9f, 0, 3.4f), -90, "Concession"); I(con, "i_concession");
            P("lobby_bench", p, new Vector3(3.0f, 0, 7.0f), 180, "Bench1");
            P("lobby_bench", p, new Vector3(-2.6f, 0, 7.0f), 180, "Bench2");
            var rack = P("newspaper_rack", p, new Vector3(-2.4f, 0, 0.35f), 0, "NewsRack"); I(rack, "i_newspaper", "N01");
            P("potted_plant", p, new Vector3(7.4f, 0, 0.6f), 0);
            P("potted_plant", p, new Vector3(-7.4f, 0, 11.4f), 0);
            P("fire_extinguisher", p, new Vector3(7.75f, 0, 9.8f), -90);
            // schedule board on the west wall, north of the box office
            var board = P("schedule_board", p, new Vector3(-7.86f, 1.7f, 9.5f), 90, "ScheduleBoard"); I(board, "i_schedule");
            var sa = H.WallQuad(p, "Schedule_A", new Vector3(-7.83f, 1.7f, 9.5f), Vector3.right, new Vector2(1.56f, 0.96f), mBoard); H.Id(sa, "sched_a");
            var sb = H.WallQuad(p, "Schedule_B", new Vector3(-7.83f, 1.7f, 9.5f), Vector3.right, new Vector2(1.56f, 0.96f), MatOr("M_Schedule_B", "T_Notice")); H.Id(sb, "sched_b"); sb.SetActive(false);
            var close = Hit(p, "ScheduleLine", new Vector3(-7.78f, 1.42f, 9.75f), new Vector3(0.06f, 0.26f, 1.0f));
            I(close, "i_schedule_close", "H05", "flag:beat_B04", 0.2f);
            H.Anchor("pos_board", new Vector3(-7.8f, 1.4f, 9.5f), 90);
            // opening photo (east wall)
            var frame = P("wall_photo_frame", p, new Vector3(7.86f, 1.75f, 7.6f), -90, "OpeningPhoto");
            var pa = H.WallQuad(p, "Photo_A", new Vector3(7.835f, 1.75f, 7.6f), Vector3.left, new Vector2(0.7f, 0.5f), H.TexQuadMat("M_CinemaPhoto_A", TexOr("P_CinemaPhoto_A", "P_GroupPhoto_A"), 0.1f));
            var pb = H.WallQuad(p, "Photo_B", new Vector3(7.835f, 1.75f, 7.6f), Vector3.left, new Vector2(0.7f, 0.5f), H.TexQuadMat("M_CinemaPhoto_B", TexOr("P_CinemaPhoto_B", "P_GroupPhoto_B"), 0.1f));
            H.Id(pa, "photo_a"); H.Id(pb, "photo_b"); pb.SetActive(false);
            I(frame, "i_photo");
            // lights: chandeliers + sconces
            foreach (var c in new[] { new Vector3(-3.5f, 0, 4f), new Vector3(3.5f, 0, 4f), new Vector3(0, 0, 9f) })
            {
                P("ceiling_lamp", p, new Vector3(c.x, LH, c.z), 0);
                H.PointLight("L_Lobby", new Vector3(c.x, 3.6f, c.z), new Color(1f, 0.76f, 0.5f), 1.35f, 8f, c.z > 8, true);
            }
            foreach (var s in new[] { new Vector3(-7.85f, 2.4f, 2.2f), new Vector3(7.85f, 2.4f, 5.6f), new Vector3(7.85f, 2.4f, 9.4f), new Vector3(-7.85f, 2.4f, 7.6f) })
            {
                P("wall_sconce_cinema", p, s, s.x < 0 ? 90 : -90);
                H.PointLight("L_Sconce", s + new Vector3(s.x < 0 ? 0.25f : -0.25f, 0.3f, 0), new Color(1f, 0.7f, 0.45f), 0.35f, 3.2f, false, true);
            }
            H.PointLight("L_Marquee", new Vector3(0, 3.1f, 0.8f), new Color(1f, 0.82f, 0.5f), 0.5f, 4f, false, true);
            // outside skin + street
            H.Box(p, "Street", new Vector3(0, -0.06f, -5), new Vector3(30, 0.1f, 10), H.mDark);
            H.Box(p, "Facade", new Vector3(0, 4.0f, -0.13f), new Vector3(20f, 8f, 0.04f), H.mDark, false);
            H.Box(p, "SkyS", new Vector3(0, 10, -5), new Vector3(40, 0.2f, 12), H.mBlack, false);
        }

        static string TexOr(string a, string b) => H.Tex(a) != null ? a : b;

        // ================================================================ box office (x -8..-5.6, z 3..7)
        static void BuildBoxOffice()
        {
            var p = Grp("BoxOffice");
            const float BH = 2.8f;
            H.Wall(p, true, 3.0f, -8, -5.6f, 0, BH, mLobbyWall, true, new H.Opening[0]);
            H.Wall(p, true, 7.0f, -8, -5.6f, 0, BH, mLobbyWall, true, new[] { new H.Opening(-6.8f, 1.0f, 2.1f) });
            H.WallPiece(p, false, -5.6f, 3.0f, 4.0f, 0, BH, mLobbyWall, true);
            H.WallPiece(p, false, -5.6f, 6.0f, 7.0f, 0, BH, mLobbyWall, true);
            H.WallPiece(p, false, -5.6f, 4.0f, 6.0f, 2.45f, BH, mLobbyWall, false);
            H.Box(p, "BoothCeiling", new Vector3(-6.8f, BH + 0.05f, 5.0f), new Vector3(2.4f, 0.1f, 4.0f), H.mCeiling);
            H.Box(p, "BoothFloor", new Vector3(-6.8f, 0.003f, 5.0f), new Vector3(2.4f, 0.006f, 4.0f), H.mWood, false);
            var bo = P("box_office", p, new Vector3(-5.85f, 0, 5.0f), 90, "BoxOfficeCounter");
            // only the counter blocks: the clerk behind the glass must stay reachable for talking
            foreach (var c in bo.GetComponents<Collider>()) Object.DestroyImmediate(c);
            var bbc = bo.AddComponent<BoxCollider>(); bbc.center = new Vector3(0, 0.53f, 0); bbc.size = new Vector3(2.1f, 1.06f, 0.7f);
            H.MakeDoor(p, "door_boxoffice", new Vector3(-7.25f, 0, 7.0f), Vector3.right, Vector3.back, "", "");
            var tm = P("ticket_machine", p, new Vector3(-5.8f, 1.06f, 5.6f), 90, "TicketMachine"); I(tm, "i_my_ticket");
            var ic = P("intercom", p, new Vector3(-5.8f, 1.06f, 4.3f), 90, "Intercom"); I(ic, "i_intercom");
            var last = P("ticket_stub", p, new Vector3(-5.6f, 1.08f, 5.0f), 20, "LastTicket"); I(last, "i_last_ticket"); H.Id(last, "last_ticket"); last.SetActive(false);
            var bin = P("trash_bin", p, new Vector3(-7.5f, 0, 4.6f), 0, "TicketBin"); I(bin, "i_trash_box", "H02", "phase>=Investigation");
            { var bb = bin.GetComponent<BoxCollider>(); bb.center = new Vector3(0, 0.45f, 0); bb.size = new Vector3(0.55f, 0.9f, 0.55f); }
            var safe = P("safe", p, new Vector3(-7.45f, 0, 3.6f), 90, "Safe"); I(safe, "i_safe", "H08", "phase>=Investigation", 0.8f);
            P("chair", p, new Vector3(-6.9f, 0, 5.0f), 90);
            H.PointLight("L_Booth", new Vector3(-6.8f, 2.5f, 5.0f), new Color(1f, 0.85f, 0.6f), 0.6f, 3.5f, false, true);
        }

        // ================================================================ stairs (x 8..10.4)
        static void BuildStairs()
        {
            var p = Grp("Stairwell");
            const int N = 18; const float z0 = 10.2f, z1 = 3.8f; float run = (z0 - z1) / N, rise = F2 / N;
            H.Box(p, "Floor", new Vector3(9.2f, -0.05f, 6.8f), new Vector3(2.4f, 0.1f, 11.2f), H.mWood);
            for (int i = 0; i < N; i++)
            {
                float top = (i + 1) * rise, zc = z0 - (i + 0.5f) * run;
                H.Box(p, "Step" + i, new Vector3(9.3f, top / 2, zc), new Vector3(2.2f, top, run), H.mCarpet);
                H.Box(p, "Nose" + i, new Vector3(9.3f, top - 0.01f, zc - run / 2 + 0.02f), new Vector3(2.2f, 0.03f, 0.05f), H.mTrim, false);
            }
            H.Box(p, "Landing", new Vector3(9.2f, F2 - 0.05f, 2.5f), new Vector3(2.4f, 0.1f, 2.6f), H.mCarpet);
            H.Box(p, "Ceiling", new Vector3(9.2f, 7.45f, 6.8f), new Vector3(2.4f, 0.1f, 11.2f), H.mCeiling);
            H.WallPiece(p, false, 10.4f, 1.2f, 12.4f, 0, 7.4f, mLobbyWall, false);
            H.WallPiece(p, true, 12.4f, 8f, 10.4f, 0, 7.4f, mLobbyWall, false);
            H.WallPiece(p, true, 1.2f, 8f, 10.4f, 0, 7.4f, mLobbyWall, false);
            H.WallPiece(p, false, 8f, 12f, 12.4f, 0, 7.4f, mLobbyWall, false);
            // handrail (visual)
            float ang = Mathf.Atan2(F2, z0 - z1) * Mathf.Rad2Deg;
            var rail = H.Box(p, "Rail", new Vector3(10.25f, F2 / 2 + 0.9f, (z0 + z1) / 2), new Vector3(0.05f, 0.05f, Mathf.Sqrt(F2 * F2 + (z0 - z1) * (z0 - z1))), H.mTrim, false);
            rail.transform.rotation = Quaternion.Euler(ang, 0, 0);
            var look = Hit(p, "StairsLook", new Vector3(10.27f, 1.3f, 10.9f), new Vector3(0.05f, 1.0f, 1.2f)); I(look, "i_stairs").noReach = true;
            H.PointLight("L_StairLow", new Vector3(9.2f, 2.6f, 11.2f), new Color(1f, 0.72f, 0.48f), 0.5f, 5f, false, true);
            H.PointLight("L_StairHigh", new Vector3(9.2f, 6.6f, 3.0f), new Color(1f, 0.72f, 0.48f), 0.5f, 5f, false, true);
            P("exit_sign", p, new Vector3(9.2f, 7.0f, 1.32f), 0);
        }

        // ================================================================ auditorium (x -7..7, z 12..32)
        static void BuildAuditorium()
        {
            var p = Grp("Auditorium");
            H.Box(p, "Floor", new Vector3(0, -0.05f, 22), new Vector3(14, 0.1f, 20), H.mCarpet);
            H.Box(p, "Ceiling", new Vector3(0, AH + 0.05f, 22), new Vector3(14, 0.1f, 20), H.mDark);
            H.WallPiece(p, false, -7, 12, 32, 0, AH, mHallWall, true);
            H.WallPiece(p, false, 7, 12, 32, 0, AH, mHallWall, true);
            H.WallPiece(p, true, 32, -7, 7, 0, AH, mHallWall, false);
            // the shared wall above the lobby: booth window
            H.WallPiece(p, true, 12, -8, 0.25f, LH, AH, mHallWall, false);
            H.WallPiece(p, true, 12, 0.95f, 8, LH, AH, mHallWall, false);
            H.WallPiece(p, true, 12, 0.25f, 0.95f, LH, 5.45f, mHallWall, false);
            H.WallPiece(p, true, 12, 0.25f, 0.95f, 6.05f, AH, mHallWall, false);
            var win = H.WallQuad(p, "BoothWindowLook", new Vector3(0.6f, 5.75f, 12.12f), Vector3.forward, new Vector2(0.7f, 0.6f), H.mBlack, true);
            win.GetComponent<MeshRenderer>().enabled = false;
            I(win, "i_proj_window").noReach = true;
            // stage + screen
            P("stage_step", p, new Vector3(0, 0, 30.7f), 0, "Stage");
            var sf = P("screen_frame", p, new Vector3(0, 0.3f, 31.6f), 180, "ScreenFrame");
            foreach (var c in sf.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);   // the screen quad itself takes the ray
            var scr = H.WallQuad(p, "Screen", new Vector3(0, 0.3f + 2.45f, 31.55f), Vector3.back, new Vector2(8f, 4.5f), mScreen, true);
            H.Id(scr, "screen");
            I(scr, "i_screen").noReach = true;
            // seats: rows 1..8, row 7 and 8 as single seats (7-7 is interactable, the stranger sits in 8-5)
            for (int r = 1; r <= 8; r++)
            {
                float z = RowZ(r);
                if (r < 7) { P("seat_row", p, new Vector3(0, 0, z), 0, "Row" + r); continue; }
                for (int s = 1; s <= 10; s++)
                {
                    var seat = P("cinema_seat", p, new Vector3(SeatX(s), 0, z), 0, $"Seat{r}_{s}");
                    { var nc = seat.GetComponent<BoxCollider>(); if (nc != null) { var sz = nc.size; sz.x = Mathf.Min(sz.x, 0.44f); nc.size = sz; } }   // neighbours must not overlap 7-7
                    if (r == 7 && s == 7)
                    {
                        I(seat, "i_seat77"); H.Id(seat, "seat77");
                        var sc = seat.GetComponent<BoxCollider>(); sc.center = new Vector3(0, 0.62f, -0.08f); sc.size = new Vector3(0.52f, 1.1f, 0.6f);
                    }
                }
            }
            // side aisles: sconces, exit signs, steps lights
            foreach (float x in new[] { -6.85f, 6.85f })
                foreach (float z in new[] { 15.5f, 21f, 26.5f })
                {
                    P("wall_sconce_cinema", p, new Vector3(x, 2.6f, z), x < 0 ? 90 : -90);
                    H.PointLight("L_HallSconce", new Vector3(x + (x < 0 ? 0.3f : -0.3f), 2.9f, z), new Color(1f, 0.62f, 0.42f), 0.75f, 5.5f, false, true);
                }
            foreach (float x in new[] { -4.5f, 4.5f }) P("exit_sign", p, new Vector3(x, 2.75f, 12.12f), 0);
            // house lights (dimmed for the show by the director)
            foreach (float z in new[] { 15.5f, 22f, 28f })
                H.PointLight("L_House", new Vector3(0, AH - 0.6f, z), new Color(1f, 0.74f, 0.5f), 0.9f, 9f, false, true);
            P("exit_sign", p, new Vector3(-6.85f, 2.4f, 29.5f), 90);
            // screen spill, projector beam, hum
            var spill = H.PointLight("L_ScreenSpill", new Vector3(0, 2.8f, 28.6f), new Color(0.85f, 0.88f, 1f), 0f, 22f, false, false, "screen_light");
            var beamGo = new GameObject("ProjectorBeam"); beamGo.transform.SetParent(lights, false);
            beamGo.transform.position = new Vector3(0.6f, 5.75f, 12.3f);
            beamGo.transform.LookAt(new Vector3(0, 2.75f, 31.5f));
            var beam = beamGo.AddComponent<Light>(); beam.type = LightType.Spot; beam.spotAngle = 22f; beam.innerSpotAngle = 12f; beam.range = 26f;
            beam.color = new Color(1f, 0.96f, 0.88f); beam.intensity = 0f; beam.shadows = LightShadows.None;
            H.Id(beamGo, "proj_beam");
            var sp = scr.AddComponent<ScreenPlayer>();
            sp.screen = scr.GetComponent<MeshRenderer>(); sp.spill = spill; sp.beam = beam;
            sp.hum = H.LoopSource(scr, "sfx_projector_loop", 0f, 30f);
            sp.hum.playOnAwake = false;
            // dust in the beam
            var partShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var mote = H.TransparentMat($"{H.ArchMat}/M_Mote.mat", partShader, H.Tex("T_Mote"), new Color(1f, 0.9f, 0.75f, 0.6f), true);
            H.Dust(p, "Dust_Hall", new Vector3(0, 3.5f, 22f), new Vector3(12f, 6f, 18f), 22f, mote);
            H.Dust(p, "Dust_Lobby", new Vector3(0, 2f, 6f), new Vector3(14f, 3.5f, 11f), 10f, mote);
        }

        internal static float RowZ(int r) => 24.0f - (r - 1) * 1.2f;   // 1.2 m pitch: the player fits between rows
        internal static float SeatX(int s) => -2.475f + (s - 1) * 0.55f;

        // ================================================================ 2F: corridor, restroom, hidden room, booth, storage
        static void BuildSecondFloor()
        {
            var p = Grp("Floor2");
            H.Box(p, "Ceiling2F", new Vector3(0, F2 + H2 + 0.05f, 6.6f), new Vector3(16, 0.1f, 10.8f), H.mCeiling);
            H.Box(p, "CorridorRunner", new Vector3(0, F2 + 0.005f, 2.5f), new Vector3(15.6f, 0.01f, 1.6f), H.mCarpet, false);
            H.WallPiece(p, true, 1.2f, -8, 8, F2, F2 + H2, mLobbyWall, true);
            H.Wall(p, true, 3.8f, -8, 8, F2, H2, mLobbyWall, true, new[] { new H.Opening(-6.6f, 1.0f, 2.1f), new H.Opening(0.8f, 1.0f, 2.1f), new H.Opening(6.2f, 1.0f, 2.1f) });
            H.WallPiece(p, false, -8, 1.2f, 12, F2, F2 + H2, mLobbyWall, false);
            H.WallPiece(p, false, -5, 3.8f, 12, F2, F2 + H2, mBoothWall, false);
            H.WallPiece(p, false, 4.5f, 3.8f, 12, F2, F2 + H2, mBoothWall, false);
            H.WallPiece(p, false, 8, 3.8f, 12.4f, LH, F2 + H2 + 0.1f, mLobbyWall, false);
            H.WallPiece(p, false, 8, 0f, 1.2f, LH, F2 + H2 + 0.1f, mLobbyWall, false);
            H.WallPiece(p, true, 0f, -8, 8, LH, F2 + H2 + 0.1f, mLobbyWall, false);     // outside skin above the lobby
            // booth west wall with the hidden door (HE3)
            H.WallPiece(p, false, -2, 3.8f, 8.5f, F2, F2 + H2, mBoothWall, false);
            H.WallPiece(p, false, -2, 9.5f, 12f, F2, F2 + H2, mBoothWall, false);
            H.WallPiece(p, false, -2, 8.5f, 9.5f, F2 + 2.1f, F2 + H2, mBoothWall, false);
            var nw = H.Box(p, "Wall_NewDoor", new Vector3(-2, F2 + 1.05f, 9.0f), new Vector3(H.WallT, 2.1f, 1.0f), mBoothWall); H.Id(nw, "newdoor_wall");
            var nd = new GameObject("NewDoorRoot"); nd.transform.SetParent(p, false); H.Id(nd, "newdoor_root");
            H.MakeDoor(nd.transform, "door_newroom", new Vector3(-2, F2, 8.55f), Vector3.forward, Vector3.left, "", "");
            P("reel_shelf", nd.transform, new Vector3(-3.5f, F2, 11.6f), 0, "EndlessReels");
            P("reel_shelf", nd.transform, new Vector3(-4.6f, F2, 7.0f), 90);
            P("rewind_bench", nd.transform, new Vector3(-3.5f, F2, 8.4f), 0);
            var can = P("reel_can", nd.transform, new Vector3(-3.5f, F2 + 0.81f, 8.4f), 15, "VisitorReel"); I(can, "i_newdoor_reels", "H10", "flag:newdoor_open");
            H.PointLight("L_NewRoom", new Vector3(-3.5f, F2 + 2.3f, 8.8f), new Color(0.6f, 0.75f, 0.9f), 0.5f, 4f, false, true);
            nd.SetActive(false);
            // doors
            H.MakeDoor(p, "door_restroom2", new Vector3(-7.05f, F2, 3.8f), Vector3.right, Vector3.forward, "", "");
            H.MakeDoor(p, "door_booth", new Vector3(0.35f, F2, 3.8f), Vector3.right, Vector3.forward, "phase<Investigation", "i_proj_door");
            H.MakeDoor(p, "door_storage", new Vector3(5.75f, F2, 3.8f), Vector3.right, Vector3.forward, "", "");
            // booth
            H.Box(p, "BoothFloor", new Vector3(1.25f, F2 + 0.003f, 7.9f), new Vector3(6.5f, 0.006f, 8.2f), H.mWood, false);
            var proj = P("projector", p, new Vector3(0.6f, F2, 11.15f), 0, "Projector"); I(proj, "i_projector"); H.Id(proj, "projector");
            P("acetate_cabinet", p, new Vector3(-1.5f, F2, 10.9f), 90, "AcetateCabinet");
            var shelf = P("reel_shelf", p, new Vector3(-1.75f, F2, 6.4f), 90, "ReelShelf"); I(shelf, "i_reel_shelf", "H06", "phase>=Investigation", 1.9f);
            var film = P("film_strip", p, new Vector3(0.0f, F2, 9.6f), 25, "FilmEnd"); I(film, "i_film_end", "H01", "phase>=Investigation", 0.15f);
            P("desk", p, new Vector3(3.5f, F2, 5.0f), 180, "BoothDesk");
            P("chair", p, new Vector3(3.5f, F2, 5.8f), 180);
            var log = P("ledger_book", p, new Vector3(3.4f, F2 + 0.76f, 4.95f), -10, "Logbook"); I(log, "i_logbook", "H03", "phase>=Investigation");
            P("rewind_bench", p, new Vector3(3.8f, F2, 8.6f), -90);
            P("film_bin", p, new Vector3(2.4f, F2, 11.3f), 0);
            for (int i = 0; i < 3; i++) P("reel_can", p, new Vector3(3.6f + i * 0.02f, F2 + 0.81f + i * 0.1f, 8.4f + i * 0.25f), i * 30);
            P("intercom", p, new Vector3(4.38f, F2 + 1.3f, 6.2f), -90);
            H.PointLight("L_Booth2F", new Vector3(1.4f, F2 + 2.4f, 7.5f), new Color(1f, 0.8f, 0.55f), 0.55f, 5.5f, true, true, "booth_light");
            H.PointLight("L_ProjLamp", new Vector3(0.6f, F2 + 1.4f, 11.6f), new Color(0.9f, 0.95f, 1f), 0.35f, 2.2f, false, true);
            // restroom
            P("mirror", p, new Vector3(-6.5f, F2 + 1.55f, 11.88f), 180);
            var rl = H.WallQuad(p, "RestroomLook", new Vector3(-6.5f, F2 + 1.3f, 11.0f), Vector3.back, new Vector2(1.2f, 2.0f), H.mBlack, true);
            rl.GetComponent<MeshRenderer>().enabled = false; I(rl, "i_restroom").noReach = true;
            H.PointLight("L_Restroom2F", new Vector3(-6.5f, F2 + 2.4f, 8f), new Color(0.8f, 0.9f, 1f), 0.45f, 4f, false, true);
            // storage
            var st = P("metal_shelf", p, new Vector3(6.2f, F2, 11.5f), 180, "StorageShelf"); I(st, "i_storage");
            P("linen_cart", p, new Vector3(7.2f, F2, 6.0f), -90);
            H.PointLight("L_Storage", new Vector3(6.2f, F2 + 2.4f, 8f), new Color(1f, 0.85f, 0.6f), 0.35f, 4f, false, true);
            // corridor
            foreach (float x in new[] { -5f, 0f, 5f })
                H.PointLight("L_Corridor", new Vector3(x, F2 + 2.4f, 2.5f), new Color(1f, 0.74f, 0.48f), 0.45f, 4.5f, false, true);
            var plate = H.TexQuadMat("M_T_Plate_Unknown", "T_Plate_Unknown", 0.15f);
            H.WallQuad(p, "BoothPlate", new Vector3(0.8f, F2 + 2.42f, 3.68f), Vector3.back, new Vector2(0.34f, 0.17f), plate);
        }

        // ================================================================ ambience: lobby clock (stops 23:05), quiet street
        static void BuildAmbience()
        {
            var p = Grp("Ambience");
            var hours = new List<Transform>(); var mins = new List<Transform>(); var stops = new List<bool>(); var ticks = new List<AudioSource>();
            H.Clock(p, "Clock_Lobby", new Vector3(0, 3.2f, 11.88f), 180, true, hours, mins, stops, ticks);
            var amb = p.gameObject.AddComponent<Ambience>();
            amb.lightningEnabled = false;
            amb.stoppedAtMinutes = 23 * 60 + 5;
            amb.hourHands = hours.ToArray(); amb.minuteHands = mins.ToArray(); amb.stopsAtIncident = stops.ToArray(); amb.clockTicks = ticks.ToArray();
            var con = GameObject.Find("Concession");
            if (con != null) H.LoopSource(con, "amb_roomtone_loop", 0.18f, 8f);
        }

        // ================================================================ anchors
        static void BuildAnchors()
        {
            H.Anchor("spawn_title", new Vector3(4.2f, 0, 1.6f), -50);
            H.Anchor("spawn_start", new Vector3(0, 0, 1.0f), 0);
            H.Anchor("spawn_wake", new Vector3(3.9f, 0, RowZ(7)), 180);
            H.Anchor("a3_end_view", new Vector3(0, 0, 13.6f), 0);
            H.Anchor("a3_counter_front", new Vector3(-4.8f, 0, 5.0f), -90);
            H.Anchor("a3_o_booth", new Vector3(-6.9f, 0, 5.0f), 90);
            H.Anchor("a3_o_inner", new Vector3(-6.8f, 0, 6.3f), 0);
            H.Anchor("a3_o_door", new Vector3(-6.8f, 0, 7.8f), 0);
            H.Anchor("a3_o_arg", new Vector3(-4.6f, 0, 8.3f), 120);
            H.Anchor("a3_v_arg", new Vector3(-3.4f, 0, 7.5f), -60);
            H.Anchor("a3_board", new Vector3(-6.9f, 0, 9.5f), -90);
            H.Anchor("a3_lobby_mid", new Vector3(0.5f, 0, 6.0f), 0);
            H.Anchor("a3_lobby_n", new Vector3(0.5f, 0, 10.2f), 0);
            H.Anchor("a3_lobby_e", new Vector3(6.0f, 0, 10.6f), 90);
            H.Anchor("a3_stair_in", new Vector3(7.3f, 0, 11.1f), 90);
            H.Anchor("a3_stair_bottom", new Vector3(9.3f, 0, 11.2f), 180);
            H.Anchor("a3_stair_1", new Vector3(9.3f, 1.13f, 8.6f), 180);
            H.Anchor("a3_stair_2", new Vector3(9.3f, 2.25f, 7.0f), 180);
            H.Anchor("a3_stair_3", new Vector3(9.3f, 3.38f, 5.4f), 180);
            H.Anchor("a3_stair_top", new Vector3(9.2f, F2, 2.8f), -90);
            H.Anchor("a3_corr_e", new Vector3(6.4f, F2, 2.5f), -90);
            H.Anchor("a3_booth_front", new Vector3(0.8f, F2, 2.6f), 0);
            H.Anchor("a3_booth_in", new Vector3(0.8f, F2, 5.0f), 0);
            H.Anchor("a3_booth_proj", new Vector3(-0.2f, F2, 10.3f), 30);
            H.Anchor("a3_c_lobby", new Vector3(5.0f, 0, 6.2f), 200);
            H.Anchor("a3_g_bench", new Vector3(3.0f, 0, 6.95f), 180);
            H.Anchor("a3_g_hide", new Vector3(5.4f, F2, 3.0f), -90);
            H.Anchor("a3_s_seat", new Vector3(SeatX(5), 0, RowZ(8) + 0.05f), 0);
            H.Anchor("a3_player_seat", new Vector3(SeatX(7), 0, RowZ(7)), 0);
            H.Anchor("a3_gather_o", new Vector3(1.9f, F2, 2.9f), -110);
            H.Anchor("a3_gather_c", new Vector3(-0.5f, F2, 3.1f), 120);
            H.Anchor("a3_gather_g", new Vector3(2.9f, F2, 2.0f), -70);
            H.Anchor("a3_aud_e", new Vector3(4.5f, 0, 13.0f), 0);
            H.Anchor("pos_projector", new Vector3(0.6f, F2 + 1.25f, 11.2f), 0);
            H.Anchor("pos_screen", new Vector3(0, 2.75f, 31.5f), 180);
        }

        // ================================================================ NPCs, the opening photograph, the body
        static void BuildNPCs()
        {
            var map = new Dictionary<string, (string avatar, string fallback, float height, float speed)>
            {
                { "owner", ("owner3", "staff_b", 1.65f, 1.15f) }, { "cleaner", ("cleaner3", "cleaner", 1.56f, 1.0f) },
                { "critic", ("critic", "staff_a", 1.76f, 1.2f) }, { "stranger", ("stranger", "stranger", 1.72f, 1.0f) },
                { "victim", ("victim3", "victim2", 1.70f, 0.95f) },
            };
            var built = new Dictionary<string, NPCController>();
            foreach (var kv in map)
            {
                string id = kv.Key; var (avatar, fallback, height, speed) = kv.Value;
                var root = new GameObject("NPC_" + id); root.transform.SetParent(npcs, false);
                var npc = root.AddComponent<NPCController>();
                npc.npcId = id; npc.talkable = id != "victim"; npc.walkSpeed = speed;
                string model = CharacterRig.HasModel(avatar) ? avatar : CharacterRig.HasModel(fallback) ? fallback : "manager";
                if (model != avatar) Debug.LogWarning($"[Cinema] avatar '{avatar}' missing → using '{model}' for {id}");
                CharacterRig.Setup(npc, root.transform, model, height);
                var cap = root.AddComponent<CapsuleCollider>(); cap.height = height; cap.radius = 0.28f; cap.center = new Vector3(0, height / 2, 0);
                H.Id(root, "npc_" + id);
                CharacterPortraits.Render(npc, "ep03_" + id);
                built[id] = npc;
            }
            // opening photograph (1999): the owner's father, young Se-ra, the projectionist, the hotel manager (+ the pale fifth)
            try
            {
                CharacterPortraits.GroupPhoto(built, npcs, new CharacterPortraits.PhotoSpec
                {
                    row = new[] { ("staff_a", NpcPose.HandsClasped, -1.35f, 8.1f, 176f), ("owner", NpcPose.Idle, -0.45f, 8.0f, 179f),
                                  ("victim", NpcPose.HandsClasped, 0.45f, 8.0f, 181f), ("manager", NpcPose.HandsClasped, 1.3f, 8.1f, 184f) },
                    temps = new[] { (1.76f, "staff_a"), (1.78f, "manager") },
                    strangerPos = new Vector3(2.15f, 0, 8.9f), strangerYaw = 186f,
                    camPos = new Vector3(0.0f, 1.45f, 3.6f), camLook = new Vector3(0.0f, 1.45f, 8.4f), flashPos = new Vector3(0.2f, 1.8f, 3.9f), fov = 38f,
                    outA = ModelLibrary.Root + "/Art/Textures/P_CinemaPhoto_A.png", outB = ModelLibrary.Root + "/Art/Textures/P_CinemaPhoto_B.png",
                    thumb = ModelLibrary.Root + "/Resources/UI/thumb3_H09.png",
                });
            }
            catch (System.Exception e) { Debug.LogWarning("[Cinema] photo: " + e.Message); }
            foreach (var kv in built) kv.Value.transform.position = new Vector3(0, -50, 0);

            // the body behind the projector
            var bodyRoot = new GameObject("VictimBody"); bodyRoot.transform.SetParent(npcs, false);
            string vm = CharacterRig.HasModel("victim3") ? "victim3" : CharacterRig.HasModel("victim2") ? "victim2" : "victim";
            if (CharacterRig.HasModel(vm))
            {
                var tmp = bodyRoot.AddComponent<NPCController>(); tmp.npcId = "corpse";
                CharacterRig.Setup(tmp, bodyRoot.transform, vm, 1.70f);
                tmp.ApplyLying();
                var fc = tmp.face; Object.DestroyImmediate(tmp);
                if (fc != null) { fc.eyesShut = true; fc.expression = new[] { "AU_43_L_EyeClosed=100", "AU_43_R_EyeClosed=100", "AU_45_Blink=100" }; }
            }
            bodyRoot.transform.position = new Vector3(-0.85f, F2, 10.6f);
            bodyRoot.transform.rotation = Quaternion.Euler(0, 200, 0);
            var bc = bodyRoot.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.15f, -0.9f); bc.size = new Vector3(0.8f, 0.3f, 1.9f);
            var it = bodyRoot.AddComponent<Interactable>(); it.interactionId = "i_body"; it.sparkleItem = "H00"; it.sparkleOffset = new Vector3(0, 0.45f, -1.2f);
            H.Id(bodyRoot, "victim_body");
            bodyRoot.SetActive(false);
        }

        // ================================================================ screen frames rendered from the real hall
        /// <summary>scr_hall (the hall seen from the screen) and scr_hall77 (the empty seat 7-7) — projected during the last show.</summary>
        static void RenderScreenFrames()
        {
            string dir = ModelLibrary.Root + "/Resources/Screen";
            ModelLibrary.EnsureFolder(dir);
            var shots = new[]
            {
                ("scr_hall", new Vector3(0, 3.0f, 29.4f), new Vector3(0, 0.7f, 15.5f), 52f),
                ("scr_hall77", new Vector3(SeatX(7) + 0.4f, 1.55f, RowZ(7) + 2.3f), new Vector3(SeatX(7), 0.55f, RowZ(7)), 42f),
            };
            var camGo = new GameObject("__ScreenCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            var data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false;
            var fillGo = new GameObject("__ScreenFill"); var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Point; fill.range = 30f; fill.intensity = 14f; fill.color = new Color(0.95f, 0.9f, 0.82f);
            var fill2Go = new GameObject("__ScreenFill2"); var fill2 = fill2Go.AddComponent<Light>();
            fill2.type = LightType.Point; fill2.range = 26f; fill2.intensity = 10f; fill2.color = new Color(1f, 0.85f, 0.7f);
            fill2Go.transform.position = new Vector3(0, 5f, 18f);
            bool fog = RenderSettings.fog; RenderSettings.fog = false;
            var amb = RenderSettings.ambientLight; RenderSettings.ambientLight = new Color(0.32f, 0.29f, 0.27f);
            foreach (var (name, pos, look, fov) in shots)
            {
                cam.transform.position = pos; cam.transform.LookAt(look); cam.fieldOfView = fov;
                fillGo.transform.position = pos + Vector3.up * 1.5f;
                var rt = RenderTexture.GetTemporary(1024, 576, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt; cam.Render();
                var old = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1024, 576, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1024, 576), 0, 0); tex.Apply();
                RenderTexture.active = old; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
                FilmGrade(tex, name.GetHashCode());
                File.WriteAllBytes($"{dir}/{name}.png", tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset($"{dir}/{name}.png", ImportAssetOptions.ForceUpdate);
            }
            RenderSettings.fog = fog; RenderSettings.ambientLight = amb;
            Object.DestroyImmediate(camGo); Object.DestroyImmediate(fillGo); Object.DestroyImmediate(fill2Go);
        }

        /// <summary>Old print: warm monochrome, lifted blacks, grain, vignette, a few scratches.</summary>
        static void FilmGrade(Texture2D t, int seed)
        {
            var rnd = new System.Random(seed);
            var px = t.GetPixels();
            int w = t.width, h = t.height;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var c = px[y * w + x];
                    float g = c.grayscale;
                    g = 0.06f + g * 1.15f;
                    float dx = (x - w * 0.5f) / (w * 0.5f), dy = (y - h * 0.5f) / (h * 0.5f);
                    g *= Mathf.Clamp(1f - 0.55f * (dx * dx + dy * dy), 0.25f, 1f);
                    g += ((float)rnd.NextDouble() - 0.5f) * 0.07f;
                    px[y * w + x] = new Color(g * 1.06f, g * 0.97f, g * 0.84f);
                }
            for (int k = 0; k < 9; k++)
            {
                int sx = rnd.Next(w); float v = rnd.NextDouble() < 0.6 ? 0.85f : 0.05f;
                for (int y = 0; y < h; y++) { int xx = Mathf.Clamp(sx + (int)(Mathf.Sin(y * 0.01f + k) * 2), 0, w - 1); px[y * w + xx] = new Color(v, v * 0.97f, v * 0.9f); }
            }
            t.SetPixels(px); t.Apply();
        }
    }
}
