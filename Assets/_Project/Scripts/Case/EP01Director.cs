using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastVisitor
{
    /// <summary>
    /// EP.01 「마지막 체크인」 scripted flow (beats B00–B09). Generic systems (case state, dialogue, UI,
    /// horror) stay episode-agnostic; everything specific to the hotel night lives here.
    /// The real timeline is fixed (see Docs/01_EP01_사건설계_확정본.md); beats only decide when the
    /// player experiences each part of it.
    /// </summary>
    public class EP01Director : MonoBehaviour
    {
        public static EP01Director I { get; private set; }

        CaseManager cm => CaseManager.I;
        FirstPersonController P => FirstPersonController.I;
        GameUI ui => GameUI.I;

        bool cutscene;
        float b02EndTime = -1;
        float voicesTimer;
        float saveDebounce = -1;

        void Awake() { I = this; }

        void Start()
        {
            cm.CustomEffect += OnEffect;
            cm.ItemAdded += it => { saveDebounce = 1.0f; };
            ui.Menu.NewGame += NewGame;
            ui.Menu.Continue += ContinueGame;
            ui.Menu.BackToTitle += () => { Save(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); };

            // title screen: the player stands in the lobby looking in
            cm.ResetState();
            ApplyWorld();
            var s = World.T("spawn_title");
            if (s != null) P.Teleport(s.position, s.eulerAngles.y);
            P.Frozen = true;
            ui.SetFade(0.0f);
            ui.Menu.ShowMain();
            if (PlayerPrefs.GetInt(MenuUI.PendingKey, 0) == 1) { PlayerPrefs.SetInt(MenuUI.PendingKey, 0); PlayerPrefs.Save(); ui.Menu.TestNewGame(); }
        }

        // ================================================================ flow: start / continue
        void NewGame()
        {
            SaveSystem.Delete();
            cm.ResetState();
            ApplyWorld();
            StartCoroutine(Intro());
        }

        IEnumerator Intro()
        {
            cutscene = true;
            GameInput.PushLock();
            var s = World.T("spawn_start");
            P.Teleport(s.position, 180f);          // facing the rain-streaked entrance
            P.Frozen = false;
            ui.SetFade(1f);
            ui.Letterbox(true, 0.01f);
            AudioManager.SetRain(0.6f);
            StartCoroutine(ui.FadeTo(0f, 2.2f));
            AudioManager.Play2D("sfx_door_close", 0.7f);
            yield return ui.Invitation(6f);
            // slow turn from the entrance to the front desk
            float t = 0, dur = 3.2f / GameUI.Speed;
            Vector3 eye = s.position + Vector3.up * 1.62f;
            Vector3 a = eye + Vector3.back * 3f + Vector3.up * 0.2f, b = World.T("a_m_desk").position + Vector3.up * 1.5f;
            StartCoroutine(ui.Card("마지막 체크인", 2.6f, 0.8f, 0.8f, "ARCHIVE NO. 01  ·  HOTEL LUMEN  ·  20:30"));
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0, 1, t / dur);
                P.LookAtPoint(Vector3.Lerp(a, b, k));
                yield return null;
            }
            P.Teleport(s.position, s.eulerAngles.y);
            P.LookAtPoint(b);
            yield return new WaitForSecondsRealtime(0.8f / GameUI.Speed);
            cm.SetTime("20:30");
            cm.SetObjective("프런트의 지배인에게 체크인하자");
            ui.Letterbox(false, 0.8f);
            AudioManager.SetRain(0.35f);
            GameInput.PopLock();
            cutscene = false;
            Save();
        }

        void ContinueGame()
        {
            var d = SaveSystem.Load();
            if (d == null) { NewGame(); return; }
            cm.RestoreState((Phase)d.phase, d.time, d.objective, d.flags, d.items);
            // a save can't land in the middle of a scripted beat: resolve half-finished beats
            if (cm.HasFlag("beat_B03") && !cm.HasFlag("beat_B04")) FinishB03Instant();
            if (cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03")) b02EndTime = Time.time;
            ApplyWorld();
            P.Frozen = false;
            P.Teleport(new Vector3(d.px, d.py + 0.05f, d.pz), d.yaw);
            ui.SetFade(1f);
            StartCoroutine(ui.FadeTo(0f, 1.2f));
            ui.Toast("저장된 기록을 불러왔다  ·  " + d.savedAt);
        }

        void Save()
        {
            if (P == null || cutscene) return;
            if (!ui.Menu.InGame) return;
            SaveSystem.Save(cm, P.transform);
        }

        // ================================================================ world state per phase
        public void ApplyWorld()
        {
            var ph = cm.Phase;
            var man = NPCController.Get("manager");
            var gst = NPCController.Get("guest");
            var cln = NPCController.Get("cleaner");
            var vic = NPCController.Get("victim");
            var str = NPCController.Get("stranger");
            if (str != null) str.Hide();
            if (vic != null) vic.Hide();

            if (ph <= Phase.PreIncident)
            {
                bool b03 = cm.HasFlag("beat_B03");
                if (man != null) { if (b03) man.Hide(); else { man.Place(World.T("a_m_desk")); man.pose = NpcPose.HandsClasped; } }
                if (gst != null) { if (cm.HasFlag("beat_B04")) { gst.Place(World.T("a_g_desk")); gst.pose = NpcPose.ArmsCrossed; } else gst.Hide(); }
                if (cln != null) { cln.Place(World.T("a_c_lounge")); cln.pose = NpcPose.Wipe; }
            }
            else if (ph == Phase.Incident)
            {
                if (man != null) { man.Place(World.T("a_m_scene")); man.pose = NpcPose.Idle; }
                if (gst != null) { gst.Place(World.T("a_g_scene")); gst.pose = NpcPose.HandsInPockets; }
                if (cln != null) { cln.Place(World.T("a_c_scene")); cln.pose = NpcPose.CoverMouth; }
            }
            else if (ph == Phase.Investigation || ph == Phase.Deduction)
            {
                if (man != null) { man.Place(World.T("a_m_desk")); man.pose = NpcPose.HandsClasped; }
                if (gst != null) { gst.Place(World.T("a_g_lounge")); gst.pose = NpcPose.ArmsCrossed; }
                if (cln != null) { cln.Place(World.T("a_c_linen")); cln.pose = NpcPose.Nervous; }
            }
            else // Ending: everyone is gone
            {
                if (man != null) man.Hide();
                if (gst != null) gst.Hide();
                if (cln != null) cln.Hide();
            }

            bool after = ph >= Phase.Incident;
            World.SetActive("victim_body", after && ph < Phase.Ending);
            World.SetActive("crime_props", after);
            World.SetActive("ornament_203", !after);
            World.SetActive("chair_203_before", !after);
            World.SetActive("evidence_weapon", ph >= Phase.Investigation && ph < Phase.Ending);
            World.SetActive("receipt", ph == Phase.Ending);
            var d203 = World.Comp<Door>("door_203");
            if (d203 != null) d203.SetOpen(after && ph < Phase.Ending, true);
            if (HorrorDirector.I != null) HorrorDirector.I.ApplyWorldState();
            if (ph == Phase.Ending) foreach (var l in HorrorDirector.I.Lights) l.SetDim(0.45f);
        }

        // ================================================================ effects from data
        void OnEffect(string key, string arg)
        {
            switch (key)
            {
                case "beat": OnBeat(arg); break;
                case "elevator": if (!cutscene) StartCoroutine(Elevator(arg)); break;
                case "rest": if (!cutscene) StartCoroutine(Incident()); break;
                case "deduction": OpenDeduction(); break;
                case "end": if (!cutscene) StartCoroutine(FinalCheckout()); break;
                case "save": Save(); break;
                default: Debug.LogWarning("[EP01] unknown effect " + key + ":" + arg); break;
            }
        }

        void OnBeat(string b)
        {
            cm.SetFlag("beat_" + b);
            switch (b)
            {
                case "B01":
                    cm.SetFlag("checked_in");
                    cm.SetPhase(Phase.PreIncident);
                    cm.SetTime("20:31");
                    cm.SetObjective("엘리베이터를 타고 2층 201호로 올라가자");
                    Save();
                    break;
            }
        }

        // ================================================================ per-frame beat triggers
        void Update()
        {
            if (P == null || !ui.Menu.InGame) return;
            if (saveDebounce > 0) { saveDebounce -= Time.deltaTime; if (saveDebounce <= 0) Save(); }
            if (cutscene) return;

            if (cm.Phase == Phase.PreIncident)
            {
                if (!cm.HasFlag("beat_B02") && P.OnSecondFloor) { PlaceArgument(); StartCoroutine(B02()); return; }
                if (cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03") && P.OnSecondFloor && b02EndTime > 0)
                {
                    bool explored = cm.HasFlag("visited_201") || Time.time - b02EndTime > 40f;
                    if (explored) StartCoroutine(B03());
                }
                // muffled voices from 203 during 21:06–21:12
                if (cm.HasFlag("beat_B04"))
                {
                    var p = World.T("pos_203_door");
                    voicesTimer -= Time.deltaTime;
                    if (p != null && voicesTimer <= 0 && Vector3.Distance(P.transform.position, p.position) < 6f)
                    {
                        voicesTimer = 6.5f;
                        AudioManager.PlayAt("sfx_voices_muffled", p.position + p.forward * -1.5f, 0.35f, 7f);
                    }
                }
                // the guest takes his place at the empty front desk only while the player is upstairs
                if (cm.HasFlag("beat_B04") && P.OnSecondFloor)
                {
                    var g = NPCController.Get("guest");
                    if (g != null && !g.gameObject.activeSelf) { g.Place(World.T("a_g_desk")); g.pose = NpcPose.ArmsCrossed; }
                }
            }

            if (cm.Phase == Phase.Incident && !cm.HasFlag("beat_B06"))
            {
                var c = World.T("a_c_scene");
                if (c != null && Vector3.Distance(P.transform.position, c.position) < 3.2f) StartCoroutine(B06());
            }
        }

        // ================================================================ elevator
        IEnumerator Elevator(string target)
        {
            cutscene = true;
            GameInput.PushLock();
            bool up = target == "2F";
            AudioManager.Play2D("sfx_elevator_ding", 0.6f);
            yield return ui.FadeTo(1f, 0.25f);
            var cab = World.T("elevator_cab_spawn");
            var ind1 = World.Get("cab_ind_1F"); var ind2 = World.Get("cab_ind_2F");
            if (cab != null)
            {
                P.Teleport(cab.position, cab.eulerAngles.y);
                if (ind1 != null) ind1.SetActive(up);     // show the floor we are leaving
                if (ind2 != null) ind2.SetActive(!up);
                yield return ui.FadeTo(0f, 0.25f);
                AudioManager.Play2D("sfx_elevator_move", 0.8f);
                float t = 0;
                while (t < 2.2f / GameUI.Speed)
                {
                    t += Time.deltaTime;
                    P.Shake(0.35f);
                    if (t > 1.2f / GameUI.Speed)
                    {
                        if (ind1 != null) ind1.SetActive(!up);
                        if (ind2 != null) ind2.SetActive(up);
                    }
                    yield return null;
                }
                AudioManager.Play2D("sfx_elevator_ding", 0.6f);
                yield return new WaitForSeconds(0.35f / GameUI.Speed);
                yield return ui.FadeTo(1f, 0.25f);
            }
            var s = World.T(up ? "spawn_2F_elev" : "spawn_1F_elev");
            P.Teleport(s.position, s.eulerAngles.y);
            if (up) cm.SetFlag("arrived_2F_recent"); else cm.ClearFlag("arrived_2F_recent");
            bool startB02 = up && cm.Phase == Phase.PreIncident && !cm.HasFlag("beat_B02");
            if (startB02) PlaceArgument();
            AudioManager.PlayAt("sfx_door_open", s.position + s.forward * -1f, 0.4f);
            yield return ui.FadeTo(0f, 0.35f);
            GameInput.PopLock();
            cutscene = false;
            if (startB02) StartCoroutine(B02());
        }

        // ================================================================ B02: the argument (20:35)
        void PlaceArgument()
        {
            var v = NPCController.Get("victim");
            var g = NPCController.Get("guest");
            v.Place(World.T("a_v_arg")); v.pose = NpcPose.Idle;
            g.Place(World.T("a_g_arg")); g.pose = NpcPose.Idle;
            v.FaceTowards(g.transform.position); g.FaceTowards(v.transform.position);
            v.lookTarget = g.head; g.lookTarget = v.head;
        }

        IEnumerator B02()
        {
            cm.SetFlag("beat_B02");
            cm.SetTime("20:35");
            var v = NPCController.Get("victim");
            var g = NPCController.Get("guest");
            var lines = new (string who, string text, float dur)[]
            {
                ("victim", "기한은 이번 주까지라고 분명히 말씀드렸을 텐데요, 윤태오 씨.", 3.6f),
                ("guest", "호텔 문 닫는 날까지 돈 얘기야? 조금만, 딱 한 달만 더…", 3.6f),
                ("victim", "내일이면 전부 정리됩니다. 당신 일도, 이 호텔 일도.", 3.4f),
                ("guest", "…두고 봐. 당신 뜻대로 다 될 것 같아?", 3.0f),
            };
            foreach (var l in lines)
            {
                var who = NPCController.Get(l.who);
                who.Talking = true;
                who.PlayGesture(l.who == "victim" ? "Point" : "Shrug", l.dur - 0.6f);
                ui.Subtitle(cm.SpeakerName(l.who), l.text, l.dur - 0.3f);
                yield return new WaitForSeconds(l.dur);
                who.Talking = false;
            }
            cm.Give("W5");
            v.lookTarget = null; g.lookTarget = null;

            // victim goes into 203
            var d203 = World.Comp<Door>("door_203");
            bool vDone = false;
            v.WalkPath(new[] { World.T("a_v_203door") }, () => vDone = true);
            yield return new WaitForSeconds(0.6f);
            g.FaceTowards(P.transform.position);
            ui.Subtitle(cm.SpeakerName("guest"), "…뭘 봐요.", 2f);
            yield return new WaitForSeconds(1.2f);
            bool gDone = false;
            g.WalkPath(new[] { World.T("a_g_202") }, () => gDone = true);
            while (!vDone) yield return null;
            d203.SetOpen(true, false); yield return new WaitForSeconds(0.6f);
            v.Hide(); d203.SetOpen(false, false);
            while (!gDone) yield return null;
            AudioManager.PlayAt("sfx_door_close", g.transform.position, 0.8f);
            g.Hide();
            b02EndTime = Time.time;
            cm.SetObjective("201호에서 짐을 풀자. 호텔을 둘러봐도 좋다");
            Save();
        }

        // ================================================================ B03: the manager walks into 203 (21:05)
        IEnumerator B03()
        {
            cutscene = false;
            cm.SetFlag("beat_B03");
            cm.SetTime("21:05");
            var m = NPCController.Get("manager");
            m.Hide();
            var stair = World.Comp<Door>("door_stair2F");
            if (stair != null) stair.SetOpen(true, false);
            yield return new WaitForSeconds(0.5f);
            m.Place(World.T("a_m_stair2F"));
            m.pose = NpcPose.Idle;
            m.walkSpeed = 1.15f;
            bool done = false;
            float seen = 0;
            m.WalkPath(new[] { World.T("a_m_corrA"), World.T("a_m_corr203") }, () => done = true);
            yield return new WaitForSeconds(0.8f);
            if (stair != null) stair.SetOpen(false, false);
            while (!done)
            {
                if (SeesPoint(m.transform.position + Vector3.up * 1.5f, 16f)) seen += Time.deltaTime;
                yield return null;
            }
            var d203 = World.Comp<Door>("door_203");
            AudioManager.PlayAt("sfx_knock", d203.transform.position, 0.6f, 14f);
            yield return new WaitForSeconds(1.4f);
            if (SeesPoint(m.transform.position + Vector3.up * 1.5f, 16f)) seen += 1f;
            d203.SetOpen(true, false);
            yield return new WaitForSeconds(0.5f);
            done = false;
            m.WalkPath(new[] { World.T("a_m_in203") }, () => done = true);
            while (!done) { if (SeesPoint(m.transform.position + Vector3.up * 1.5f, 16f)) seen += Time.deltaTime; yield return null; }
            m.Hide();
            d203.SetOpen(false, false);
            if (seen > 0.5f) cm.Give("W1");
            FinishB03Instant();
            Save();
        }

        void FinishB03Instant()
        {
            cm.SetFlag("beat_B03");
            cm.SetFlag("beat_B04");
            cm.SetTime("21:06");
            cm.SetObjective("피곤하다. 201호 침대에서 잠시 쉬자");
        }

        bool SeesPoint(Vector3 p, float maxDist)
        {
            var cam = P.Cam;
            var v = cam.WorldToViewportPoint(p);
            if (v.z <= 0 || v.z > maxDist || v.x < 0.1f || v.x > 0.9f || v.y < 0.05f || v.y > 0.95f) return false;
            var dir = p - cam.transform.position;
            if (Physics.Raycast(cam.transform.position, dir.normalized, out var hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<NPCController>() != null;
            return true;
        }

        // ================================================================ B05: incident (21:12 → 21:20)
        IEnumerator Incident()
        {
            cutscene = true;
            GameInput.PushLock();
            // lie down on the bed and look at the ceiling
            var bed = World.T("bed_201_head");
            Vector3 eye = bed != null ? bed.position : P.Cam.transform.position;
            Quaternion lookUp = Quaternion.LookRotation(Vector3.up + Vector3.right * 0.25f, Vector3.left);
            yield return ui.FadeTo(1f, 0.4f);
            P.SetCameraOverride(eye, lookUp);
            ui.Letterbox(true, 0.01f);
            yield return ui.FadeTo(0f, 0.6f);
            ui.Subtitle("", "(빗소리… 잠깐 눈을 붙였다)", 3f);
            Ambience.Flash(0.7f);
            yield return ui.Eyelids(0.12f, 2.6f);
            cm.SetTime("21:12");
            yield return new WaitForSeconds(0.8f / GameUI.Speed);
            // 21:12 — a heavy thud from next door
            AudioManager.Play2D("sfx_thud", 1f);
            P.Shake(1f);
            ui.Glitch(0.4f);
            if (HorrorDirector.I != null) foreach (var l in HorrorDirector.I.Lights) if (l != null && l.transform.position.y > 5f) l.Burst(0.8f);
            yield return ui.Eyelids(0.45f, 0.18f);
            StartCoroutine(ui.Card("…쿵.", 1.6f, 0.2f, 0.6f, "21:12"));
            yield return new WaitForSeconds(1.4f / GameUI.Speed);
            yield return ui.Eyelids(0.06f, 1.4f);
            yield return new WaitForSeconds(1.0f / GameUI.Speed);
            // 21:20 — a scream wakes you
            cm.SetTime("21:20");
            AudioManager.Play2D("sfx_scream", 1f);
            P.Shake(0.6f);
            yield return ui.Eyelids(1f, 0.35f);
            StartCoroutine(ui.Card("비명 소리가 들렸다.", 1.6f, 0.15f, 0.6f, "21:20"));
            cm.SetPhase(Phase.Incident);
            ApplyWorld();
            yield return new WaitForSeconds(1.0f / GameUI.Speed);
            // sit up
            var s = World.T("spawn_201_wake");
            Vector3 from = eye, to = s.position + Vector3.up * 1.62f;
            Quaternion r0 = lookUp, r1 = Quaternion.Euler(0, s.eulerAngles.y, 0);
            float t = 0, dur = 1.1f / GameUI.Speed;
            while (t < dur) { t += Time.deltaTime; float k = Mathf.SmoothStep(0, 1, t / dur); P.SetCameraOverride(Vector3.Lerp(from, to, k), Quaternion.Slerp(r0, r1, k)); yield return null; }
            P.ClearCameraOverride();
            P.Teleport(s.position, s.eulerAngles.y);
            cm.SetObjective("비명 소리가 난 곳으로 — 203호");
            AudioManager.SetRain(0.5f);
            ui.Letterbox(false, 0.6f);
            GameInput.PopLock();
            cutscene = false;
            Save();
        }

        // ================================================================ B06: everyone at 203 (21:25)
        IEnumerator B06()
        {
            cutscene = true;
            cm.SetFlag("beat_B06");
            var c = NPCController.Get("cleaner");
            var m = NPCController.Get("manager");
            var g = NPCController.Get("guest");
            P.LookAtPoint(c.transform.position + Vector3.up * 1.5f);
            var lines = new[]
            {
                new LineDef { s = "cleaner", t = "가, 강 선생님이… 수건을 갖다드리려고 왔는데, 문이 살짝 열려 있어서…" },
                new LineDef { s = "narr", t = "203호 안, 책상 옆에 강도윤이 쓰러져 있다. 움직이지 않는다." },
                new LineDef { s = "manager", t = "모두 진정하십시오. 아무것도 만지지 마시고요." },
                new LineDef { s = "manager", t = "경찰에 연락했습니다만, 폭우로 다리가 통제돼 새벽에야 도착한답니다." },
                new LineDef { s = "guest", t = "…난 아무것도 몰라요. 아까 그 말다툼은, 그건 그냥…" },
                new LineDef { s = "manager", t = "그때까지 누구도 호텔을 떠날 수 없습니다. …물론, 떠날 방법도 없지만요." },
                new LineDef { s = "narr", t = "모두가 무언가를 숨기고 있다. 경찰이 오기 전에, 이 밤에 일어난 일을 밝혀야 한다." },
            };
            yield return DialogueRunner.I.PlayLines(lines, m);

            GameInput.PushLock();
            yield return ui.Eyelids(0f, 0.25f);
            cm.SetTime("21:25");
            cm.SetPhase(Phase.Investigation);
            ApplyWorld();
            yield return new WaitForSeconds(0.15f);
            yield return ui.Eyelids(1f, 0.3f);
            ui.Stamp("stamp_open", 1.6f);
            yield return ui.Card("수사 시작 — 경찰이 오기 전에, 이 밤의 진실을.", 1.8f, 0.4f, 0.6f, "21:25  ·  INVESTIGATION OPENED");
            cm.SetObjective("203호를 조사하고 사람들의 이야기를 들어 보자  ·  TAB 사건 파일");
            GameInput.PopLock();
            cutscene = false;
            ui.ShowHint("단서를 모으면 수사 노트(Tab)에 기록된다. 대화 중 '증거 제시'로 진술을 흔들 수 있다.");
            Save();
        }

        // ================================================================ B08: final deduction
        void OpenDeduction()
        {
            if (cm.Phase != Phase.Investigation) return;
            bool thin = cm.CountType("evidence") < 4 && !cm.Has("D1");
            if (thin) ui.ShowExamine("수화기를 들었지만… 아직 확신이 들지 않는다. 그래도 지금 추리를 말할까?");
            cm.SetTime("22:00");
            ui.Deduction.Open(Submit, () => { });
        }

        void Submit(string culprit, string motive, string method, string key)
        {
            var v = cm.Evaluate(culprit, motive, method, key);
            var ending = cm.Ending(v.endingId);
            cm.SetFlag("verdict_" + v.endingId);
            var buttons = new List<DeductionUI.ResultButton>();
            if (v.endingId == "correct")
            {
                cm.SetFlag("solved");
                buttons.Add(new DeductionUI.ResultButton { label = "로비로 돌아간다", action = () => StartCoroutine(EnterEnding()) });
            }
            else
            {
                // 기록 붕괴: the third wrong verdict ends the night
                if (RecordCollapse.Counts(v) && RecordCollapse.Register(cm) >= RecordCollapse.Max)
                {
                    Save();
                    RecordCollapse.Begin(this);
                    return;
                }
                buttons.Add(new DeductionUI.ResultButton { label = "다시 추리하기", action = OpenDeduction });
                buttons.Add(new DeductionUI.ResultButton { label = "수사 계속하기", action = () => ui.ShowHint(cm.CurrentHint()) });
            }
            ui.Deduction.ShowResult(v, ending, buttons);
            AudioManager.Play2D(v.endingId == "correct" ? "sfx_stinger" : "sfx_heartbeat", 0.6f);
            Save();
        }

        // ---- automated playtest hooks
        public CaseManager.Verdict TestSubmit(string c, string mo, string me, string k) { Submit(c, mo, me, k); return cm.Evaluate(c, mo, me, k); }
        public void TestEnterEnding() { StartCoroutine(EnterEnding()); }
        public bool Busy => cutscene;

        // ================================================================ HE4: the last checkout
        IEnumerator EnterEnding()
        {
            cutscene = true;
            GameInput.PushLock();
            yield return ui.Eyelids(0f, 0.5f);
            cm.SetPhase(Phase.Ending);
            ApplyWorld();
            var s = World.T("spawn_1F_elev");
            P.Teleport(s.position, s.eulerAngles.y);
            AudioManager.SetRain(0.15f);
            AudioManager.SetFear(1);
            yield return new WaitForSeconds(0.3f);
            yield return ui.Eyelids(1f, 0.8f);
            ui.Glitch(0.5f);
            yield return ui.Card("…모두 어디로 갔지?", 1.8f, 0.6f, 0.8f, "22:00  ·  HOTEL LUMEN");
            cm.SetObjective("프런트로 가자");
            GameInput.PopLock();
            cutscene = false;
        }

        IEnumerator FinalCheckout()
        {
            cutscene = true;
            GameInput.PushLock();
            yield return new WaitForSeconds(0.4f);
            yield return ui.Receipt(new[]
            {
                "CHECK-OUT  ·  체크아웃 영수증", "",
                "ROOM 201 ············ 1박", "GUEST ·············· (무기명)",
                "CHECK-IN ······ 11/05 20:31", "CHECK-OUT ····· 11/06 --:--", "",
                "방문 기록이 수정되었습니다.", "", "다음 방문을 기다립니다.",
            }, 2.6f);
            var lights = new List<FlickerLight>(HorrorDirector.I.Lights);
            lights.RemoveAll(l => l == null || !l.gameObject.activeInHierarchy);
            lights.Sort((a, b) => Vector3.Distance(b.transform.position, P.transform.position).CompareTo(Vector3.Distance(a.transform.position, P.transform.position)));
            foreach (var l in lights) { StartCoroutine(l.FadeOut(0.4f)); yield return new WaitForSeconds(0.18f); }
            yield return new WaitForSeconds(1.2f);
            AudioManager.SetFear(0);
            yield return ui.ArchiveEnding(new[]
            {
                "호텔 루멘의 문이 닫혔다.",
                "가져온 것은 오래된 사진 한 장.\n사진 속 사람은 다섯 명이었다.",
                "EP.01 마지막 체크인 — 기록 보관 완료.",
                "다음 방문지  ·  EP.02 마지막 주문",
            });
            PlayerPrefs.SetInt("lv_ep01_cleared", 1);
            SaveSystem.Delete();
            GameInput.ResetAll();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
