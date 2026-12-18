using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// 과거 장면 재구성: from the timeline tab the player replays a moment of the night as a ghostly
    /// re-enactment (translucent copies of the characters walking the real paths, doors moving, a few lines).
    /// Scenes unlock with the evidence that proves them; nothing here changes the case state.
    /// </summary>
    public class FlashbackDirector : MonoBehaviour
    {
        public static FlashbackDirector I { get; private set; }
        public bool Playing { get; private set; }

        public struct Def { public string id, time, title, cond, caseId; }
        public static readonly Def[] Defs =
        {
            new Def { id = "F1", time = "20:35", title = "복도의 언쟁", cond = "has:W5", caseId = "ep01" },
            new Def { id = "F2", time = "21:05", title = "서비스 계단에서 203호로", cond = "has:W1|has:T_C2|has:D1", caseId = "ep01" },
            new Def { id = "F3", time = "21:06", title = "비어 있는 프런트", cond = "has:T_Y2", caseId = "ep01" },
            new Def { id = "F4", time = "21:15", title = "비상계단의 지배인", cond = "has:T_C2", caseId = "ep01" },
            new Def { id = "F5", time = "21:17", title = "기록을 고치는 손", cond = "has:D2", caseId = "ep01" },
            // EP.02 — Lumen Diner
            new Def { id = "G1", time = "00:48", title = "주방 뒤의 언쟁", cond = "has:W1|has:W5", caseId = "ep02" },
            new Def { id = "G2", time = "01:18", title = "주인이 직접 나른 그릇", cond = "has:W2|has:H07|has:T_H2", caseId = "ep02" },
            new Def { id = "G3", time = "01:25", title = "뒷문으로", cond = "has:W3|has:H06|has:D1", caseId = "ep02" },
            new Def { id = "G4", time = "01:52", title = "테이블을 바꾸는 손", cond = "has:H04|has:D2", caseId = "ep02" },
            // EP.03 — Lumen Cinema
            new Def { id = "C1", time = "22:20", title = "로비의 언쟁", cond = "has:W1|has:W5", caseId = "ep03" },
            new Def { id = "C2", time = "22:35", title = "릴 캔을 든 영사기사", cond = "has:T_C1|has:D4", caseId = "ep03" },
            new Def { id = "C3", time = "23:00", title = "계단을 오르는 구두", cond = "has:T_G2|has:D1|has:H03", caseId = "ep03" },
            new Def { id = "C4", time = "23:20", title = "지워진 제목", cond = "has:W3|has:H05|has:T_C2", caseId = "ep03" },
        };

        CaseManager cm => CaseManager.I;
        FirstPersonController P => FirstPersonController.I;
        readonly List<GameObject> ghosts = new List<GameObject>();
        readonly List<Transform> temps = new List<Transform>();
        readonly Dictionary<Door, bool> doorState = new Dictionary<Door, bool>();
        Material ghostMat;
        bool skip;

        void Awake() { I = this; }

        public static List<Def> Available(CaseManager cm)
        {
            var l = new List<Def>();
            foreach (var d in Defs) if (cm != null && cm.Data != null && d.caseId == cm.Data.caseId && cm.Check(d.cond)) l.Add(d);
            return l;
        }

        public void Play(string id)
        {
            if (Playing) return;
            foreach (var d in Defs) if (d.id == id) { StartCoroutine(Run(d)); return; }
        }

        void Update() { if (Playing && GameInput.Advance) skip = true; }
        public void Skip() { skip = true; }

        // ------------------------------------------------------------ helpers
        Transform At(Vector3 p, float yaw = 0)
        {
            var t = new GameObject("FB_pt").transform; t.position = p; t.rotation = Quaternion.Euler(0, yaw, 0);
            temps.Add(t); return t;
        }
        Transform A(string id) => World.T(id);

        Material GhostMaterial()
        {
            if (ghostMat != null) return ghostMat;
            ghostMat = Resources.Load<Material>("Materials/M_Ghost");
            if (ghostMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                ghostMat = new Material(sh);
                ghostMat.SetFloat("_Surface", 1f); ghostMat.SetFloat("_Blend", 0f);
                ghostMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                ghostMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                ghostMat.SetFloat("_ZWrite", 0f); ghostMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                ghostMat.SetOverrideTag("RenderType", "Transparent"); ghostMat.renderQueue = 3000;
                ghostMat.SetColor("_BaseColor", new Color(0.72f, 0.84f, 1f, 0.38f));
                ghostMat.EnableKeyword("_EMISSION"); ghostMat.SetColor("_EmissionColor", new Color(0.18f, 0.26f, 0.36f));
            }
            return ghostMat;
        }

        NPCController Ghost(string npcId, Transform at, NpcPose pose = NpcPose.Idle)
        {
            var src = NPCController.Get(npcId);
            if (src == null || at == null) return null;
            bool wasActive = src.gameObject.activeSelf;
            src.gameObject.SetActive(false);                       // instantiate inactive so Awake sees the new id
            var go = Instantiate(src.gameObject, src.transform.parent);
            src.gameObject.SetActive(wasActive);
            go.name = "Ghost_" + npcId;
            var n = go.GetComponent<NPCController>();
            n.npcId = "ghost_" + npcId; n.talkable = false; n.pose = pose; n.lookTarget = null; n.noLook = true;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var it in go.GetComponentsInChildren<Interactable>(true)) Destroy(it);
            var gm = GhostMaterial();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = gm; r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            go.transform.SetPositionAndRotation(at.position, Quaternion.Euler(0, at.eulerAngles.y, 0));
            go.SetActive(true);
            ghosts.Add(go);
            return n;
        }

        IEnumerator Walk(NPCController n, params Transform[] pts)
        {
            if (n == null) yield break;
            bool done = false;
            n.WalkPath(pts, () => done = true);
            float t = 0;
            while (!done && !skip && t < 40f) { t += Time.deltaTime; yield return null; }
            if (skip) n.StopWalk();
        }

        IEnumerator Hold(float s) { float t = 0; while (t < s && !skip) { t += Time.deltaTime; yield return null; } }

        void DoorSet(string id, bool open)
        {
            var d = World.Comp<Door>(id);
            if (d == null) return;
            if (!doorState.ContainsKey(d)) doorState[d] = d.IsOpen;
            d.SetOpen(open, false, 0.9f);
        }

        void Say(string who, string text, float dur = 3.2f) { GameUI.I.Subtitle(who, text, dur); }

        // ------------------------------------------------------------ run
        IEnumerator Run(Def d)
        {
            Playing = true; skip = false;
            GameInput.PushLock();
            var ui = GameUI.I;
            Vector3 pPos = P.transform.position; float pYaw = P.Yaw;
            yield return ui.FadeTo(1f, 0.5f);
            ui.BeginReconstruction(d.time, d.title);
            AudioManager.Play2D("sfx_page", 0.5f);
            P.Frozen = true;

            switch (d.id)
            {
                case "F1": yield return F1(); break;
                case "F2": yield return F2(); break;
                case "F3": yield return F3(); break;
                case "F4": yield return F4(); break;
                case "F5": yield return F5(); break;
                case "G1": yield return G1(); break;
                case "G2": yield return G2(); break;
                case "G3": yield return G3(); break;
                case "G4": yield return G4(); break;
                case "C1": yield return C1(); break;
                case "C2": yield return C2(); break;
                case "C3": yield return C3(); break;
                case "C4": yield return C4(); break;
            }

            yield return Hold(1.2f);
            yield return ui.FadeTo(1f, 0.6f);
            // restore
            foreach (var g in ghosts) if (g != null) Destroy(g);
            ghosts.Clear();
            foreach (var t in temps) if (t != null) Destroy(t.gameObject);
            temps.Clear();
            foreach (var kv in doorState) if (kv.Key != null) kv.Key.SetOpen(kv.Value, true);
            doorState.Clear();
            ui.EndReconstruction();
            P.Teleport(pPos, pYaw);
            P.Frozen = false;
            GameInput.PopLock();
            yield return ui.FadeTo(0f, 0.6f);
            Playing = false;
        }

        void View(Vector3 pos, Vector3 lookAt)
        {
            P.Teleport(pos, 0); P.LookAtPoint(lookAt);
            StartCoroutine(GameUI.I.FadeTo(0f, 0.8f));
        }

        IEnumerator F1()
        {
            float y = 10f;
            View(new Vector3(0.2f, y + 0.05f, 5.2f), new Vector3(0, y + 1.5f, 8.8f));
            var g = Ghost("guest", A("a_g_arg"), NpcPose.ArmsCrossed);
            var v = Ghost("victim", A("a_v_arg"), NpcPose.HandsClasped);
            yield return Hold(1.2f);
            Say("강도윤", "약속한 날짜는 지났습니다, 윤 선생. 내일 아침까지입니다.");
            v?.PlayGesture("Explain", 2.2f);
            yield return Hold(3.4f);
            Say("윤태오", "며칠만 더 주면 된다니까! 지금 여기서 이럴 일이야?");
            g?.PlayGesture("Point", 2.0f);
            yield return Hold(3.4f);
            Say("강도윤", "…내일 다 끝내죠. 서류도, 이 호텔도.");
            v?.PlayGesture("Nod", 1.4f);
            yield return Hold(3.0f);
            DoorSet("door_203", true);
            yield return Walk(v, A("a_v_203door"), A("a_m_in203"));
            DoorSet("door_203", false);
            yield return Walk(g, A("a_g_202"));
        }

        IEnumerator F2()
        {
            float y = 10f;
            View(new Vector3(0.3f, y + 0.05f, 5.5f), new Vector3(0, y + 1.3f, 17f));
            Say("", "21:05 — 서비스 계단 문이 열린다. 마스터키를 쥔 손.", 4f);
            var m = Ghost("manager", A("a_m_stair2F"), NpcPose.Idle);
            yield return Hold(1.5f);
            yield return Walk(m, A("a_m_corrA"), A("a_m_corr203"));
            yield return Hold(0.6f);
            DoorSet("door_203", true);
            yield return Hold(0.9f);
            yield return Walk(m, A("a_m_in203"));
            DoorSet("door_203", false);
            Say("", "키 로그에 남아야 할 21:05의 줄. 그 줄은 지워졌다.", 3.6f);
            yield return Hold(2.5f);
        }

        IEnumerator F3()
        {
            View(new Vector3(0f, 0.05f, 4.2f), new Vector3(0, 1.1f, 9.5f));
            Say("", "21:06 — 프런트에는 아무도 없다.", 3.5f);
            var g = Ghost("guest", A("a_g_lounge"), NpcPose.HandsInPockets);
            yield return Hold(1.2f);
            Transform safe = null;
            foreach (var it in FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (it.interactionId == "i_safe") { safe = it.transform; break; }
            Vector3 behind = safe != null ? safe.position + new Vector3(0.6f, 0, 0.5f) : new Vector3(0.6f, 0, 10.4f); behind.y = 0;
            yield return Walk(g, A("a_g_desk"), At(behind, 180));
            if (g != null) g.pose = NpcPose.Nervous;
            Say("윤태오", "(차용증… 이 안에 있을 텐데.)", 3f);
            yield return Hold(3.2f);
            AudioManager.PlayAt("sfx_evidence", behind, 0.5f);
            Say("", "무언가 바닥에 떨어진다. 은색 라이터.", 3f);
            if (g != null) g.PlayGesture("LookBack", 1.6f);
            yield return Hold(2.4f);
            if (g != null) g.pose = NpcPose.HandsInPockets;
            yield return Walk(g, A("a_g_desk"), A("spawn_1F_elev"));
        }

        IEnumerator F4()
        {
            float y = 10f;
            View(new Vector3(0.3f, y + 0.05f, 6.2f), new Vector3(0, y + 1.3f, 16f));
            Say("", "21:15 — 203호 문이 다시 열린다.", 3.5f);
            var c = Ghost("cleaner", A("a_c_linen"), NpcPose.Nervous);
            var m = Ghost("manager", A("a_m_in203"), NpcPose.CoverMouth);
            yield return Hold(1.0f);
            DoorSet("door_203", true);
            yield return Walk(m, A("a_m_corr203"));
            DoorSet("door_203", false);
            Say("박미정", "(지배인님…? 마스터키를… 왜…)", 3.2f);
            c?.PlayGesture("LookAround", 2.2f);
            yield return Walk(m, A("a_m_corrA"), A("a_m_stair2F"));
            Say("", "수건에 싼 무언가를 안고, 서비스 계단으로.", 3.4f);
            yield return Hold(2.6f);
        }

        IEnumerator F5()
        {
            View(new Vector3(0f, 0.05f, 5.4f), new Vector3(0, 1.1f, 9.6f));
            Say("", "21:17 — 관리자 계정 로그인.", 3.2f);
            var m = Ghost("manager", A("a_m_desk"), NpcPose.HandsClasped);
            yield return Hold(1.2f);
            if (m != null) m.PlayGesture("Explain", 3.0f);
            Say("", "키 로그 — 203호 21:05 마스터키 출입. 삭제.", 3.6f);
            yield return Hold(3.6f);
            Transform lf = null;
            foreach (var it in FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (it.interactionId == "i_lostfound") { lf = it.transform; break; }
            Vector3 drawer = lf != null ? lf.position + new Vector3(0, 0, 0.6f) : new Vector3(1.6f, 0, 10.6f); drawer.y = 0;
            yield return Walk(m, At(drawer, 180));
            if (m != null) m.pose = NpcPose.Wipe;
            Say("", "분실물 서랍. 수건에 싼 청동 장식품이 안으로.", 3.4f);
            yield return Hold(3.2f);
            if (m != null) m.pose = NpcPose.HandsClasped;
            yield return Walk(m, A("a_m_desk"));
            Say("한서진", "\"21시부터 줄곧 로비에 있었습니다.\"", 3.4f);
            yield return Hold(3.0f);
        }
    
        // ============================================================ EP.02 scenes (Lumen Diner)
        IEnumerator G1()
        {
            View(new Vector3(-0.6f, 0.05f, 6.6f), new Vector3(1.3f, 1.5f, 10.8f));
            var o = Ghost("owner", A("a2_o_counter"), NpcPose.Wipe);
            var v = Ghost("victim", A("a2_v_enter"), NpcPose.HandsInPockets);
            DoorSet("door_front", true);
            yield return Hold(0.6f);
            DoorSet("door_front", false);
            DoorSet("door_kitchen", true);
            yield return Walk(v, A("a2_v_mid"), A("a2_o_gap"), A("a2_door_k"), A("a2_v_back"));
            yield return Walk(o, A("a2_o_gap"), A("a2_door_k"), A("a2_o_back"));
            v.FaceTowards(o.transform.position); o.FaceTowards(v.transform.position);
            Say("노민기", "15일이 지났어. 봉투는?", 2.8f); yield return Hold(2.8f);
            Say("서지완", "호텔이 문을 닫았잖아요. 더는 나올 데가 없어요.", 3.2f); yield return Hold(3.2f);
            Say("노민기", "그럼 네 아버지 얘기를 해야겠지. 98년 증인이 누군지도.", 3.4f); yield return Hold(3.4f);
            yield return Walk(v, A("a2_door_k"), A("a2_o_gap"), A("a2_hall_mid"), A("a2_v_stand3"));
            v.Place(A("a2_v_table3")); v.pose = NpcPose.Seated;
            yield return Hold(1.0f);
        }

        IEnumerator G2()
        {
            View(new Vector3(-2.6f, 0.05f, 4.2f), new Vector3(-5.6f, 1.3f, 7.8f));
            var v = Ghost("victim", A("a2_v_table3"), NpcPose.Seated);
            var h = Ghost("parttime", A("a2_backdoor_out"), NpcPose.Nervous);
            var o = Ghost("owner", A("a2_o_back"), NpcPose.Idle);
            DoorSet("door_kitchen", true);
            Say("", "(01:17 — 하유진은 뒷골목에서 담배를 피우고 있었다)", 3f);
            yield return Walk(o, A("a2_door_k"), A("a2_o_gap"), A("a2_hall_mid"), A("a2_o_serve"), A("a2_o_table3"));
            DoorSet("door_kitchen", false);
            o.FaceTowards(v.transform.position);
            o.PlayGesture("Point", 1.4f);
            Say("서지완", "해장국 나왔습니다. 뜨거우니까 천천히 드세요.", 3f);
            yield return Hold(3.2f);
            Say("", "(그릇 바닥에는 녹다 만 흰 가루가 있었다)", 3f);
            yield return Walk(o, A("a2_hall_mid"), A("a2_o_gap"), A("a2_o_counter"));
            yield return Hold(0.8f);
        }

        IEnumerator G3()
        {
            View(new Vector3(3.2f, 0.05f, 6.2f), new Vector3(-1.0f, 1.3f, 9.6f));
            var v = Ghost("victim", A("a2_v_stand3"), NpcPose.Nervous);
            var o = Ghost("owner", A("a2_o_table3"), NpcPose.Idle);
            v.walkSpeed = 0.75f; o.walkSpeed = 0.8f;
            Say("서지완", "노 기사님, 일어나세요. 트럭까지 모셔다드릴게요.", 3f);
            yield return Hold(1.6f);
            DoorSet("door_kitchen", true);
            StartCoroutine(Walk(o, A("a2_o_serve"), A("a2_hall_mid"), A("a2_o_gap"), A("a2_door_k"), A("a2_o_back")));
            yield return Walk(v, A("a2_o_serve"), A("a2_hall_mid"), A("a2_o_gap"), A("a2_door_k"), A("a2_v_back"));
            yield return Walk(v, A("a2_backdoor_in"));
            yield return Walk(o, A("a2_backdoor_in"));
            DoorSet("door_back", true);
            Say("", "(01:25 — 눈 위의 발자국은 둘. 돌아온 것은 하나)", 3.2f);
            yield return Walk(v, A("a2_backdoor_out"), A("a2_freezer_front"));
            yield return Walk(o, A("a2_backdoor_out"), A("a2_gather_o"));
            yield return Hold(1.6f);
        }

        IEnumerator G4()
        {
            View(new Vector3(-1.4f, 0.05f, 6.3f), new Vector3(1.4f, 1.1f, 8.5f));
            var o = Ghost("owner", A("a2_o_counter"), NpcPose.Idle);
            o.FaceTowards(A("pos_printer").position);
            Say("", "(01:52 — POS 관리자 메뉴: #0417, 테이블 3 → 7)", 3.2f);
            AudioManager.PlayAt("sfx_pos_beep", A("pos_printer").position, 0.5f, 10f);
            yield return Hold(1.4f);
            AudioManager.PlayAt("sfx_pos_beep", A("pos_printer").position, 0.5f, 10f);
            yield return Hold(1.2f);
            AudioManager.PlayAt("sfx_printer", A("pos_printer").position, 0.8f, 12f);
            Say("", "영수증 재발행. 노민기의 마지막 주문은 다른 손님의 것이 되었다.", 3.4f);
            yield return Hold(3.4f);
            yield return Walk(o, A("a2_o_gap"), A("a2_o_table7"));
            yield return Hold(1.0f);
        }
            // ============================================================ EP.03 scenes (Lumen Cinema)

        IEnumerator C1()
        {
            View(new Vector3(0.5f, 0.05f, 3.2f), new Vector3(-4.0f, 1.4f, 8.0f));
            var o = Ghost("owner", A("a3_o_arg"), NpcPose.Idle);
            var v = Ghost("victim", A("a3_lobby_n"), NpcPose.Idle);
            yield return Walk(v, A("a3_v_arg"));
            v.FaceTowards(o.transform.position); o.FaceTowards(v.transform.position);
            v.PlayGesture("Point", 2.4f);
            Say("백도현", "오늘 밤 건다. 30년을 기다렸어.", 2.8f); yield return Hold(2.8f);
            Say("윤세라", "기사님, 그건 우리 집을 부수는 거예요.", 3f); yield return Hold(3f);
            Say("백도현", "98년 일을 이제는 보여 줘야지.", 2.8f); yield return Hold(2.8f);
            yield return Walk(v, A("a3_lobby_n"), A("a3_stair_in"));
            yield return Hold(0.6f);
        }

        IEnumerator C2()
        {
            View(new Vector3(6.6f, 4.55f, 2.2f), new Vector3(9.3f, 3.0f, 6.5f));
            var v = Ghost("victim", A("a3_stair_1"), NpcPose.HandsClasped);
            var c = Ghost("cleaner", A("a3_g_hide"), NpcPose.Wipe);
            Say("", "(22:35 — 백도현이 릴 캔을 끌어안고 계단을 오른다. 임정옥이 복도에서 본다)", 3.4f);
            yield return Walk(v, A("a3_stair_2"), A("a3_stair_3"), A("a3_stair_top"), A("a3_corr_e"), A("a3_booth_front"));
            DoorSet("door_booth", true);
            yield return Walk(v, A("a3_booth_in"));
            DoorSet("door_booth", false);
            Say("임정옥", "(…자기 필름이라고. 오늘 밤이 마지막이라고.)", 3f);
            yield return Hold(3f);
        }

        IEnumerator C3()
        {
            View(new Vector3(4.6f, 4.55f, 2.4f), new Vector3(0.8f, 5.6f, 3.8f));
            var o = Ghost("owner", A("a3_stair_top"), NpcPose.Idle);
            var g = Ghost("critic", A("a3_g_hide"), NpcPose.ArmsCrossed);
            Say("", "(23:00 — 매표소의 윤세라가 2층으로 올라왔다. 영사 일지의 교대는 없었다)", 3.4f);
            yield return Walk(o, A("a3_corr_e"), A("a3_booth_front"));
            DoorSet("door_booth", true);
            yield return Walk(o, A("a3_booth_in"));
            DoorSet("door_booth", false);
            yield return Hold(1.2f);
            AudioManager.PlayAt("sfx_thud", A("pos_projector").position, 0.7f, 20f);
            Say("", "(23:12 — 쿵. 창고 앞에 숨은 고태성의 녹음기가 돌고 있다)", 3.2f);
            yield return Hold(2.4f);
            DoorSet("door_booth", true);
            AudioManager.PlayAt("sfx_projector_loop", A("pos_projector").position, 0.5f, 20f);
            Say("", "또각, 또각 — 여자 구두가 계단을 내려간다. 영사기가 다시 돌기 시작한다.", 3.4f);
            yield return Hold(3.4f);
        }

        IEnumerator C4()
        {
            View(new Vector3(-3.6f, 0.05f, 6.4f), new Vector3(-7.8f, 1.5f, 9.5f));
            var o = Ghost("owner", A("a3_lobby_n"), NpcPose.Nervous);
            yield return Walk(o, A("a3_board"));
            o.FaceTowards(A("pos_board").position);
            o.pose = NpcPose.Wipe;
            Say("", "(23:20 — 보드의 마지막 줄: 〈증언 — 1998〉. 지우개를 든 손이 떨린다)", 3.4f);
            yield return Hold(3.6f);
            Say("", "지운 사람은 마지막 상영이 무엇인지 알고 있었다.", 3f);
            yield return Hold(2.4f);
        }
    }
}
