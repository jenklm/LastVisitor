using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastVisitor
{
    /// <summary>
    /// EP.02 「마지막 주문」 scripted flow (Lumen Diner, blizzard night). Beats B00–B09 and the hidden
    /// events HE1–HE3; see Docs/09_EP02_사건설계_초안.md. The generic systems (case data, dialogue,
    /// notebook, deduction, flashbacks) are shared with EP.01 — only the night itself lives here.
    ///
    /// Real timeline: 00:40 arrival, 00:45 coffee (#0411), 00:48 argument, 01:12 soup order, 01:18 owner serves
    ///     01:25 owner walks the victim out the back door, 01:40 death, 01:52 receipt reissued (#0417), 01:55 rest
    ///     02:05 blackout + scream, 02:10 gathering at the freezer → investigation.
    /// </summary>
    public class EP02Director : MonoBehaviour
    {
        public static EP02Director I { get; private set; }

        CaseManager cm => CaseManager.I;
        FirstPersonController P => FirstPersonController.I;
        GameUI ui => GameUI.I;

        bool cutscene;
        float sinceB02 = -1, sinceB03b = -1, saveDebounce = -1, he1Timer = 6f;
        float voicesTimer;
        readonly List<FlickerLight> lights = new List<FlickerLight>();
        readonly List<Light> emergency = new List<Light>();

        void Awake()
        {
            I = this;
            SaveSystem.CurrentCase = "ep02";
        }

        void Start()
        {
            cm.CustomEffect += OnEffect;
            cm.ItemAdded += OnItem;
            ui.Menu.NewGame += NewGame;
            ui.Menu.Continue += ContinueGame;
            ui.Menu.BackToTitle += () => { Save(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); };

            lights.AddRange(FindObjectsByType<FlickerLight>(FindObjectsSortMode.None));
            var officeDoor = World.Comp<Door>("door_office");      // '관계자 외 출입 금지' sign, read the first time it is opened
            if (officeDoor != null) officeDoor.firstOpenInteractionId = "i_office_door";
            foreach (var id in new[] { "emergency_w", "emergency_e", "emergency_n" }) { var g = World.Get(id); if (g != null) { var l = g.GetComponent<Light>(); if (l != null) emergency.Add(l); } }

            cm.ResetState();
            ApplyWorld();
            var s = World.T("spawn_title");
            if (s != null) P.Teleport(s.position, s.eulerAngles.y);
            P.Frozen = true;
            ui.SetFade(0f);
            AudioManager.SetRain(0f);
            AudioManager.SetWind(0.35f);
            ui.Menu.ShowMain();
            if (PlayerPrefs.GetInt(MenuUI.PendingKey, 0) == 2) { PlayerPrefs.SetInt(MenuUI.PendingKey, 0); PlayerPrefs.Save(); ui.Menu.TestNewGame(); }
        }

        // ================================================================ start / continue / save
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
            P.Teleport(s.position, 180f);                   // looking back at the snow through the door
            P.Frozen = false;
            ui.SetFade(1f);
            ui.Letterbox(true, 0.01f);
            AudioManager.SetWind(0.9f);
            AudioManager.Play2D("sfx_door_close", 0.6f);
            StartCoroutine(ui.FadeTo(0f, 2.4f));
            StartCoroutine(ui.Card("마지막 주문", 2.8f, 0.8f, 0.8f, "ARCHIVE NO. 02  ·  LUMEN DINER  ·  00:40"));
            // slow turn from the door toward the counter and the window booth
            float t = 0, dur = 3.4f / GameUI.Speed;
            Vector3 eye = s.position + Vector3.up * 1.62f;
            Vector3 a = eye + Vector3.back * 3f + Vector3.up * 0.1f, b = World.T("a2_o_counter").position + Vector3.up * 1.5f;
            while (t < dur) { t += Time.unscaledDeltaTime; P.LookAtPoint(Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / dur))); yield return null; }
            P.Teleport(s.position, s.eulerAngles.y);
            P.LookAtPoint(b);
            yield return new WaitForSecondsRealtime(0.6f / GameUI.Speed);
            cm.SetTime("00:40");
            cm.SetObjective("창가 7번 테이블에 앉자");
            ui.Letterbox(false, 0.8f);
            AudioManager.SetWind(0.45f);
            GameInput.PopLock();
            cutscene = false;
            Save();
        }

        void ContinueGame()
        {
            var d = SaveSystem.Load();
            if (d == null) { NewGame(); return; }
            cm.RestoreState((Phase)d.phase, d.time, d.objective, d.flags, d.items);
            if (cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03")) sinceB02 = 0;
            if (cm.HasFlag("beat_B03") && !cm.HasFlag("beat_B03b")) FinishB03Instant();
            if (cm.HasFlag("beat_B03b") && !cm.HasFlag("beat_B04")) sinceB03b = 0;
            ApplyWorld();
            P.Frozen = false;
            P.Teleport(new Vector3(d.px, d.py + 0.05f, d.pz), d.yaw);
            ui.SetFade(1f);
            StartCoroutine(ui.FadeTo(0f, 1.2f));
            AudioManager.SetWind(0.45f);
            ui.Toast("저장된 기록을 불러왔다  ·  " + d.savedAt);
        }

        void Save()
        {
            if (P == null || cutscene || !ui.Menu.InGame) return;
            SaveSystem.Save(cm, P.transform);
        }

        // ================================================================ world state per phase
        public void ApplyWorld()
        {
            var ph = cm.Phase;
            var o = NPCController.Get("owner");
            var h = NPCController.Get("parttime");
            var j = NPCController.Get("trucker");
            var s = NPCController.Get("stranger");
            var v = NPCController.Get("victim");
            if (v != null) v.Hide();

            if (ph <= Phase.PreIncident)
            {
                bool b03 = cm.HasFlag("beat_B03") && !cm.HasFlag("beat_B03b");
                if (o != null) { if (b03) o.Hide(); else { o.Place(World.T("a2_o_counter")); o.pose = NpcPose.Wipe; } }
                if (h != null) { h.Place(World.T("a2_h_kitchen")); h.pose = NpcPose.Wipe; }
                if (j != null) { j.Place(World.T("a2_j_stool")); j.pose = NpcPose.Seated; }
                if (s != null) { if (ph == Phase.PreIncident) { s.Place(World.T("a2_s_corner")); s.pose = NpcPose.Seated; } else s.Hide(); }
                // the victim sits at table 3 between the argument and 01:25
                if (v != null && cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03b")) { v.Place(World.T("a2_v_table3")); v.pose = NpcPose.Seated; v.talkable = false; }
            }
            else if (ph == Phase.Incident)
            {
                if (o != null) { o.Place(World.T("a2_gather_o")); o.pose = NpcPose.Idle; }
                if (h != null) { h.Place(World.T("a2_gather_h")); h.pose = NpcPose.CoverMouth; }
                if (j != null) { j.Place(World.T("a2_gather_j")); j.pose = NpcPose.HandsInPockets; }
                if (s != null) s.Hide();
            }
            else if (ph == Phase.Investigation || ph == Phase.Deduction)
            {
                if (o != null) { o.Place(World.T("a2_o_counter")); o.pose = NpcPose.HandsClasped; }
                if (h != null) { h.Place(World.T("a2_h_hall")); h.pose = NpcPose.Nervous; }
                if (j != null) { j.Place(World.T("a2_j_stool")); j.pose = NpcPose.Seated; }
                if (s != null) { s.Place(World.T("a2_s_corner")); s.pose = NpcPose.Seated; }
            }
            else
            {
                if (o != null) o.Hide(); if (h != null) h.Hide(); if (j != null) j.Hide(); if (s != null) s.Hide();
            }

            bool after = ph >= Phase.Incident;
            World.SetActive("victim_body", after && ph < Phase.Ending);
            World.SetActive("receipt7", cm.HasFlag("beat_B04") && ph < Phase.Ending);
            World.SetActive("receipt", ph == Phase.Ending);
            World.SetActive("photo_a", !cm.HasFlag("photo_changed"));
            World.SetActive("photo_b", cm.HasFlag("photo_changed"));
            World.SetActive("newdoor_root", cm.HasFlag("newdoor_open"));
            World.SetActive("newdoor_wall", !cm.HasFlag("newdoor_open"));
            var fz = World.Comp<Door>("door_freezer");
            if (fz != null) fz.SetOpen(ph == Phase.Incident || ph == Phase.Investigation || ph == Phase.Deduction, true);
            var bk = World.Comp<Door>("door_back");
            if (bk != null) bk.SetOpen(ph == Phase.Incident, true);
            SetLights(ph == Phase.Incident ? 0f : ph == Phase.Ending ? 0.45f : 1f, ph == Phase.Incident);
            AudioManager.SetFear(ph == Phase.Incident ? 2 : ph == Phase.Ending ? 1 : 0);
        }

        void SetLights(float dim, bool emergencyOn)
        {
            foreach (var l in lights) if (l != null) l.SetDim(dim);
            foreach (var e in emergency) if (e != null) e.intensity = emergencyOn ? 1.6f : 0f;
        }

        // ================================================================ data effects
        void OnEffect(string key, string arg)
        {
            switch (key)
            {
                case "beat": OnBeat(arg); break;
                case "order": if (!cutscene) StartCoroutine(Order()); break;
                case "rest": if (!cutscene) StartCoroutine(Incident()); break;
                case "deduction": OpenDeduction(); break;
                case "end": if (!cutscene) StartCoroutine(FinalOrder()); break;
                case "save": Save(); break;
                default: Debug.LogWarning("[EP02] unknown effect " + key + ":" + arg); break;
            }
        }

        void OnBeat(string b)
        {
            cm.SetFlag("beat_" + b);
            if (b == "B01") { cm.SetObjective("메뉴를 보고 주인에게 커피를 주문하자"); Save(); }
        }

        void OnItem(ItemDef it)
        {
            saveDebounce = 1.0f;
            if (it.id == "H07" && !cm.HasFlag("photo_changed")) StartCoroutine(HE2());
            if (cm.Phase == Phase.Investigation && !cm.HasFlag("newdoor_open") && cm.CountType("evidence") >= 5) StartCoroutine(HE3());
        }

        // ================================================================ per-frame triggers
        void Update()
        {
            if (P == null || !ui.Menu.InGame) return;
            if (saveDebounce > 0) { saveDebounce -= Time.deltaTime; if (saveDebounce <= 0) Save(); }
            if (cutscene || DialogueRunner.I.Active) return;
            Vector3 pp = P.transform.position;

            if (cm.Phase == Phase.Arrival && !cm.HasFlag("beat_B01"))
            {
                var seat = World.T("a2_player_seat");
                if (seat != null && Vector3.Distance(pp, seat.position) < 2.4f) StartCoroutine(Welcome());
            }
            if (cm.Phase == Phase.PreIncident)
            {
                if (sinceB02 >= 0) sinceB02 += Time.deltaTime * GameUI.Speed;
                if (sinceB03b >= 0) sinceB03b += Time.deltaTime * GameUI.Speed;
                // B03: the soup (after the player has had time to look around)
                if (cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03") && sinceB02 > 0)
                {
                    bool explored = cm.HasFlag("saw_menu") || cm.HasFlag("met_stranger") || sinceB02 > 45f;
                    if (explored && sinceB02 > 18f) StartCoroutine(B03());
                }
                // B04: the printer, once the hall is quiet again
                if (cm.HasFlag("beat_B03b") && !cm.HasFlag("beat_B04") && sinceB03b > 22f) StartCoroutine(B04());
                // muffled voices from the kitchen between the argument and the serving
                if (cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03"))
                {
                    var k = World.T("a2_o_back");
                    voicesTimer -= Time.deltaTime;
                    if (k != null && voicesTimer <= 0 && Vector3.Distance(pp, k.position) < 6f)
                    { voicesTimer = 7f; AudioManager.PlayAt("sfx_voices_muffled", k.position + Vector3.up * 1.4f, 0.3f, 7f); }
                }
            }
            if (cm.Phase == Phase.Incident && !cm.HasFlag("beat_B06"))
            {
                var f = World.T("a2_freezer_front");
                if (f != null && Vector3.Distance(pp, f.position) < 3.4f) StartCoroutine(B06());
            }
            if (cm.Phase == Phase.Investigation && !cm.HasFlag("he1_done") && cm.CountType("evidence") >= 2)
            {
                var pr = World.T("pos_printer");
                he1Timer -= Time.deltaTime * GameUI.Speed;
                if (pr != null && he1Timer <= 0 && Vector3.Distance(pp, pr.position) < 4.5f) StartCoroutine(HE1());
            }
        }

        // ================================================================ B01: welcome (00:40)
        IEnumerator Welcome()
        {
            cutscene = true;
            var o = NPCController.Get("owner");
            o.Place(World.T("a2_o_counter")); o.pose = NpcPose.Idle;
            bool done = false;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_o_table7") }, () => done = true);
            float t = 0; while (!done && t < 16f) { t += Time.deltaTime; yield return null; }
            o.FaceTowards(P.transform.position);
            cutscene = false;
            DialogueRunner.I.StartConversation(o);        // o_welcome (auto) → beat:B01
            while (DialogueRunner.I.Active) yield return null;
            if (!cm.HasFlag("beat_B01")) cm.SetFlag("beat_B01");
            o.pose = NpcPose.HandsClasped;
        }

        // ================================================================ B01b: the coffee order (00:45) → B02: the argument (00:48)
        IEnumerator Order()
        {
            cutscene = true;
            cm.SetFlag("ordered");
            cm.SetTime("00:45");
            var o = NPCController.Get("owner");
            var pr = World.T("pos_printer");
            o.pose = NpcPose.Idle;
            bool done = false;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_o_counter") }, () => done = true);
            float t = 0; while (!done && t < 16f) { t += Time.deltaTime; yield return null; }
            AudioManager.PlayAt("sfx_pos_beep", pr != null ? pr.position : o.transform.position, 0.7f, 12f);
            yield return new WaitForSeconds(0.5f);
            AudioManager.PlayAt("sfx_printer", pr != null ? pr.position : o.transform.position, 0.8f, 14f);
            cm.Give("W4");
            cm.SetPhase(Phase.PreIncident);
            o.pose = NpcPose.Wipe;
            ApplyWorld();
            cm.SetObjective("눈이 그칠 때까지 식당에서 시간을 보내자");
            Save();
            // 00:48 — the victim comes in from the snow
            yield return new WaitForSeconds(6f / GameUI.Speed);
            yield return B02();
        }

        IEnumerator B02()
        {
            cm.SetFlag("beat_B02");
            cm.SetTime("00:48");
            var o = NPCController.Get("owner");
            var v = NPCController.Get("victim");
            var front = World.Comp<Door>("door_front");
            AudioManager.PlayAt("sfx_door_open", World.T("a2_v_enter").position, 0.7f, 16f);
            if (front != null) front.SetOpen(true, false);
            v.Place(World.T("a2_v_enter")); v.pose = NpcPose.HandsInPockets; v.talkable = false;
            yield return new WaitForSeconds(0.9f);
            if (front != null) front.SetOpen(false, false);
            // straight past the counter toward the kitchen door; the owner follows
            bool vDone = false, oDone = false;
            var kd = World.Comp<Door>("door_kitchen");
            v.WalkPath(new[] { World.T("a2_v_mid"), World.T("a2_o_gap"), World.T("a2_door_k"), World.T("a2_v_back") }, () => vDone = true);
            yield return new WaitForSeconds(2.0f);
            o.pose = NpcPose.Idle;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_door_k"), World.T("a2_o_back") }, () => oDone = true);
            yield return new WaitForSeconds(2.5f);
            if (kd != null) kd.SetOpen(true, false);
            float t = 0; while ((!vDone || !oDone) && t < 24f) { t += Time.deltaTime; yield return null; }
            if (kd != null) kd.SetOpen(false, false);
            v.FaceTowards(o.transform.position); o.FaceTowards(v.transform.position);
            v.lookTarget = o.head; o.lookTarget = v.head;
            // the argument — heard clearly only if the player is near the counter
            var lines = new (string who, string text, float dur, string gesture)[]
            {
                ("victim", "15일이 지났어. 봉투는?", 3.0f, "Point"),
                ("owner", "…호텔이 문을 닫았잖아요. 더는 나올 데가 없어요.", 3.6f, "Shrug"),
                ("victim", "그럼 네 아버지 얘기를 해야겠지. 98년 증인이 누군지도.", 3.8f, "Point"),
                ("owner", "앉으세요. 해장국이라도 드시고… 얘기는 그다음에.", 3.4f, "Shrug"),
            };
            bool near = false;
            foreach (var l in lines)
            {
                var who = NPCController.Get(l.who);
                who.Talking = true; who.PlayGesture(l.gesture, l.dur - 0.6f);
                float d = Vector3.Distance(P.transform.position, who.transform.position);
                if (d < 7.5f) { near = true; ui.Subtitle(cm.SpeakerName(l.who), l.text, l.dur - 0.3f); }
                else AudioManager.PlayAt("sfx_voices_muffled", who.transform.position + Vector3.up * 1.4f, 0.35f, 9f);
                yield return new WaitForSeconds(l.dur);
                who.Talking = false;
            }
            if (near) { cm.Give("W1"); cm.Give("W5"); }
            v.lookTarget = null; o.lookTarget = null;
            // the victim takes table 3; the owner goes back behind the counter
            vDone = false; oDone = false;
            if (kd != null) kd.SetOpen(true, false);
            v.WalkPath(new[] { World.T("a2_door_k"), World.T("a2_o_gap"), World.T("a2_hall_mid"), World.T("a2_v_stand3") }, () => vDone = true);
            yield return new WaitForSeconds(1.6f);
            o.WalkPath(new[] { World.T("a2_door_k"), World.T("a2_o_gap"), World.T("a2_o_counter") }, () => oDone = true);
            yield return new WaitForSeconds(3.5f);
            if (kd != null) kd.SetOpen(false, false);
            t = 0; while ((!vDone || !oDone) && t < 30f) { t += Time.deltaTime; yield return null; }
            v.Place(World.T("a2_v_table3")); v.pose = NpcPose.Seated;
            o.pose = NpcPose.Wipe;
            sinceB02 = 0;
            cutscene = false;
            cm.SetObjective("식당을 둘러보자. 창가 자리에서 뒷마당이 보인다");
            Save();
        }

        // ================================================================ B03: the owner serves table 3 himself (01:12 → 01:18), then walks him out (01:25)
        IEnumerator B03()
        {
            cm.SetFlag("beat_B03");
            cm.SetTime("01:12");
            var o = NPCController.Get("owner");
            var v = NPCController.Get("victim");
            var pr = World.T("pos_printer");
            AudioManager.PlayAt("sfx_pos_beep", pr != null ? pr.position : o.transform.position, 0.6f, 12f);
            o.pose = NpcPose.Idle;
            bool done = false; float t;
            var kd = World.Comp<Door>("door_kitchen");
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_door_k") }, () => done = true);
            t = 0; while (!done && t < 15f) { t += Time.deltaTime; yield return null; }
            if (kd != null) kd.SetOpen(true, false);
            yield return new WaitForSeconds(0.6f);
            o.Hide(); if (kd != null) kd.SetOpen(false, false);
            cm.SetTime("01:15");
            yield return new WaitForSeconds(7f / GameUI.Speed);
            // 01:18 — out with the tray
            cm.SetTime("01:18");
            if (kd != null) kd.SetOpen(true, false);
            o.Place(World.T("a2_door_k")); o.pose = NpcPose.Idle;
            yield return new WaitForSeconds(0.5f);
            float seen = 0; done = false;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_hall_mid"), World.T("a2_o_serve"), World.T("a2_o_table3") }, () => done = true);
            yield return new WaitForSeconds(1.5f);
            if (kd != null) kd.SetOpen(false, false);
            while (!done) { if (SeesPoint(o.transform.position + Vector3.up * 1.4f, 18f)) seen += Time.deltaTime; yield return null; }
            o.FaceTowards(v.transform.position);
            o.PlayGesture("Point", 1.2f);
            yield return new WaitForSeconds(1.6f);
            if (seen > 0.6f) cm.Give("W2");
            done = false;
            o.WalkPath(new[] { World.T("a2_hall_mid"), World.T("a2_o_gap"), World.T("a2_o_counter") }, () => done = true);
            t = 0; while (!done && t < 20f) { t += Time.deltaTime; yield return null; }
            o.pose = NpcPose.Wipe;
            // 01:25 — he helps the sleepy regular out the back door
            yield return new WaitForSeconds(10f / GameUI.Speed);
            yield return B03b();
        }

        IEnumerator B03b()
        {
            cm.SetTime("01:25");
            var o = NPCController.Get("owner");
            var v = NPCController.Get("victim");
            var bk = World.Comp<Door>("door_back");
            var kd = World.Comp<Door>("door_kitchen");
            o.pose = NpcPose.Idle;
            bool done = false; float t = 0, seen = 0;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_hall_mid"), World.T("a2_o_serve"), World.T("a2_o_table3") }, () => done = true);
            while (!done && t < 24f) { t += Time.deltaTime; yield return null; }
            // the victim stands, swaying
            v.Place(World.T("a2_v_stand3")); v.pose = NpcPose.Nervous;
            o.FaceTowards(v.transform.position);
            yield return new WaitForSeconds(1.2f);
            if (SeesPoint(v.transform.position + Vector3.up * 1.4f, 18f)) seen += 1f;
            bool vDone = false, oDone = false;
            v.walkSpeed = 0.75f;
            v.WalkPath(new[] { World.T("a2_o_serve"), World.T("a2_hall_mid"), World.T("a2_o_gap"), World.T("a2_door_k"), World.T("a2_v_back") }, () => vDone = true);
            yield return new WaitForSeconds(0.4f);
            o.walkSpeed = 0.8f;
            o.WalkPath(new[] { World.T("a2_o_serve"), World.T("a2_hall_mid"), World.T("a2_o_gap"), World.T("a2_door_k"), World.T("a2_o_back") }, () => oDone = true);
            t = 0; bool opened = false;
            while ((!vDone || !oDone) && t < 50f)
            {
                t += Time.deltaTime;
                if (SeesPoint(v.transform.position + Vector3.up * 1.4f, 18f)) seen += Time.deltaTime;
                if (!opened && kd != null && Vector3.Distance(v.transform.position, World.T("a2_door_k").position) < 2.2f) { opened = true; kd.SetOpen(true, false); }
                yield return null;
            }
            yield return new WaitForSeconds(0.7f);
            v.Hide(); o.Hide();
            if (kd != null) kd.SetOpen(false, false);
            if (seen > 0.8f) cm.Give("W3");
            // seen from the window booth: the back door and the yard lamp
            yield return new WaitForSeconds(2.5f / GameUI.Speed);
            if (bk != null) bk.SetOpen(true, false);
            AudioManager.PlayAt("sfx_door_open", World.T("a2_backdoor_in").position, 0.5f, 18f);
            var yard = World.Get("yard_lamp"); var yl = yard != null ? yard.GetComponent<FlickerLight>() : null;
            if (yl != null) yl.Burst(1.2f);
            yield return new WaitForSeconds(3f / GameUI.Speed);
            if (bk != null) bk.SetOpen(false, false);
            o.walkSpeed = 1.15f; v.walkSpeed = 1.0f;
            FinishB03Instant();
            cutscene = false;
            // 01:33 — the owner is back behind the counter, alone
            yield return new WaitForSeconds(8f / GameUI.Speed);
            if (kd != null) kd.SetOpen(true, false);
            o.Place(World.T("a2_door_k")); o.pose = NpcPose.Idle;
            yield return new WaitForSeconds(0.5f);
            bool back = false;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_o_counter") }, () => back = true);
            yield return new WaitForSeconds(1.2f);
            if (kd != null) kd.SetOpen(false, false);
            t = 0; while (!back && t < 20f) { t += Time.deltaTime; yield return null; }
            o.pose = NpcPose.Wipe;
            cm.SetTime("01:33");
            sinceB03b = 0;
            Save();
        }

        void FinishB03Instant()
        {
            cm.SetFlag("beat_B03");
            cm.SetFlag("beat_B03b");
            cm.SetTime("01:33");
            cm.SetObjective("홀이 조용해졌다. 내 자리로 돌아가자");
        }

        // ================================================================ B04: the printer prints by itself (01:52)
        IEnumerator B04()
        {
            cutscene = true;
            cm.SetFlag("beat_B04");
            cm.SetTime("01:52");
            var o = NPCController.Get("owner");
            var pr = World.T("pos_printer");
            Vector3 pp = pr != null ? pr.position : o.transform.position;
            o.pose = NpcPose.Idle;
            o.FaceTowards(pp);
            AudioManager.PlayAt("sfx_pos_beep", pp, 0.6f, 14f);
            yield return new WaitForSeconds(0.7f);
            AudioManager.PlayAt("sfx_pos_beep", pp, 0.6f, 14f);
            yield return new WaitForSeconds(0.9f);
            AudioManager.PlayAt("sfx_printer", pp, 0.9f, 16f);
            bool seen = Vector3.Distance(P.transform.position, pp) < 9f && SeesPoint(pp + Vector3.up * 0.2f, 12f);
            yield return new WaitForSeconds(2.2f);
            if (seen) cm.Give("W6");
            // he brings the reissued slip to table 7
            bool done = false;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_o_table7") }, () => done = true);
            float t = 0; while (!done && t < 18f) { t += Time.deltaTime; yield return null; }
            World.SetActive("receipt7", true);
            AudioManager.PlayAt("sfx_page", World.T("a2_player_seat").position + Vector3.up * 0.8f, 0.6f, 10f);
            if (Vector3.Distance(P.transform.position, o.transform.position) < 6f) ui.Subtitle(cm.SpeakerName("owner"), "영수증 다시 뽑아 드렸어요. 눈 좀 붙이셔도 됩니다.", 3.2f);
            yield return new WaitForSeconds(2.2f);
            done = false;
            o.WalkPath(new[] { World.T("a2_o_gap"), World.T("a2_o_counter") }, () => done = true);
            t = 0; while (!done && t < 18f) { t += Time.deltaTime; yield return null; }
            o.pose = NpcPose.Wipe;
            cm.SetObjective("내 테이블의 영수증을 확인하자. 그리고 자리에서 눈을 붙일 수 있다");
            cutscene = false;
            Save();
        }

        bool SeesPoint(Vector3 p, float maxDist)
        {
            var cam = P.Cam;
            var v = cam.WorldToViewportPoint(p);
            if (v.z <= 0 || v.z > maxDist || v.x < 0.08f || v.x > 0.92f || v.y < 0.05f || v.y > 0.95f) return false;
            var dir = p - cam.transform.position;
            if (Physics.Raycast(cam.transform.position, dir.normalized, out var hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponentInParent<NPCController>() != null || hit.distance > dir.magnitude - 0.6f;
            return true;
        }

        // ================================================================ B05: rest → blackout → scream (01:55 → 02:05)
        IEnumerator Incident()
        {
            cutscene = true;
            GameInput.PushLock();
            var seat = World.T("a2_player_seat");
            Vector3 eye = seat.position + Vector3.up * 1.15f;
            Quaternion look = Quaternion.LookRotation(Vector3.down * 0.9f + seat.forward * 0.5f, seat.forward);
            yield return ui.FadeTo(1f, 0.4f);
            P.SetCameraOverride(eye, look);
            ui.Letterbox(true, 0.01f);
            yield return ui.FadeTo(0f, 0.6f);
            ui.Subtitle("", "(테이블에 엎드렸다. 유리창 너머로 눈 쌓이는 소리…)", 3f);
            cm.SetTime("01:55");
            yield return ui.Eyelids(0.1f, 2.6f);
            yield return new WaitForSeconds(1.0f / GameUI.Speed);
            // 02:05 — the lights die one by one
            cm.SetTime("02:05");
            AudioManager.SetWind(0.2f);
            var ordered = new List<FlickerLight>(lights); ordered.RemoveAll(l => l == null || !l.gameObject.activeInHierarchy);
            ordered.Sort((a, b) => Vector3.Distance(a.transform.position, eye).CompareTo(Vector3.Distance(b.transform.position, eye)));
            ordered.Reverse();
            yield return ui.Eyelids(0.35f, 0.3f);
            foreach (var l in ordered) { StartCoroutine(l.FadeOut(0.3f)); yield return new WaitForSeconds(0.12f); }
            yield return new WaitForSeconds(0.8f / GameUI.Speed);
            foreach (var e in emergency) if (e != null) e.intensity = 1.6f;
            AudioManager.Play2D("sfx_flicker", 0.8f);
            ui.Glitch(0.35f);
            StartCoroutine(ui.Card("…불이 꺼졌다.", 1.6f, 0.2f, 0.6f, "02:05"));
            yield return new WaitForSeconds(1.6f / GameUI.Speed);
            // the scream from the back yard
            AudioManager.PlayAt("sfx_scream", World.T("a2_freezer_front").position + Vector3.up * 1.5f, 1f, 40f);
            P.Shake(0.7f);
            yield return ui.Eyelids(1f, 0.35f);
            StartCoroutine(ui.Card("뒷마당에서 비명이 들렸다.", 1.6f, 0.15f, 0.6f, "02:05"));
            cm.SetPhase(Phase.Incident);
            ApplyWorld();
            yield return new WaitForSeconds(1.0f / GameUI.Speed);
            var s = World.T("spawn_wake");
            Vector3 to = s.position + Vector3.up * 1.62f;
            Quaternion r1 = Quaternion.Euler(0, s.eulerAngles.y, 0);
            float t = 0, dur = 1.1f / GameUI.Speed;
            while (t < dur) { t += Time.deltaTime; float k = Mathf.SmoothStep(0, 1, t / dur); P.SetCameraOverride(Vector3.Lerp(eye, to, k), Quaternion.Slerp(look, r1, k)); yield return null; }
            P.ClearCameraOverride();
            P.Teleport(s.position, s.eulerAngles.y);
            cm.SetObjective("비명이 들린 곳으로 — 주방 뒷문, 뒷마당의 냉동창고");
            AudioManager.SetWind(0.7f);
            ui.Letterbox(false, 0.6f);
            GameInput.PopLock();
            cutscene = false;
            Save();
        }

        // ================================================================ B06: everyone at the freezer (02:10)
        IEnumerator B06()
        {
            cutscene = true;
            cm.SetFlag("beat_B06");
            var o = NPCController.Get("owner");
            var h = NPCController.Get("parttime");
            P.LookAtPoint(h.transform.position + Vector3.up * 1.5f);
            var lines = new[]
            {
                new LineDef { s = "parttime", t = "문이… 안에서 잠겨 있었어요. 아니, 밖에서. 온도 경보가 울려서 열어 봤는데…" },
                new LineDef { s = "narr", t = "냉동창고 안쪽, 상자 사이에 노민기가 웅크린 채 쓰러져 있다. 움직이지 않는다." },
                new LineDef { s = "owner", t = "아무것도 만지지 마세요. 경찰에 전화했는데… 국도가 막혀서 아침에나 온답니다." },
                new LineDef { s = "trucker", t = "…1시 20분에 나갔다고 했잖아요. 트럭은 아직 저기 있는데." },
                new LineDef { s = "owner", t = "눈이 그치기 전까지는 누구도 여기서 못 나갑니다. 전부요." },
                new LineDef { s = "narr", t = "정전은 짧았다. 그러나 누군가의 마지막 주문은 지워지는 중이다. 아침이 오기 전에, 이 밤을 복원해야 한다." },
            };
            yield return DialogueRunner.I.PlayLines(lines, o);

            GameInput.PushLock();
            yield return ui.Eyelids(0f, 0.25f);
            cm.SetTime("02:10");
            cm.SetPhase(Phase.Investigation);
            ApplyWorld();
            AudioManager.Play2D("sfx_flicker", 0.6f);
            yield return new WaitForSeconds(0.15f);
            yield return ui.Eyelids(1f, 0.3f);
            ui.Stamp("stamp_open2", 1.6f);
            yield return ui.Card("수사 시작 — 마지막 주문이 누구의 것이었는지.", 1.8f, 0.4f, 0.6f, "02:10  ·  INVESTIGATION OPENED");
            cm.SetObjective("냉동창고를 조사하고 사람들의 이야기를 들어 보자  ·  TAB 사건 파일");
            GameInput.PopLock();
            cutscene = false;
            ui.ShowHint("단서를 모으면 수사 노트(Tab)에 기록된다. 대화 중 '증거 제시'로 진술을 흔들 수 있다.");
            Save();
        }

        // ================================================================ hidden events
        IEnumerator HE1()
        {
            cm.SetFlag("he1_done");
            var pr = World.T("pos_printer");
            Vector3 pp = pr.position;
            AudioManager.PlayAt("sfx_pos_beep", pp, 0.5f, 10f);
            yield return new WaitForSeconds(0.8f);
            AudioManager.PlayAt("sfx_printer", pp, 0.9f, 14f);
            var o = NPCController.Get("owner");
            if (o != null && o.gameObject.activeInHierarchy) { o.FaceTowards(pp); o.PlayGesture("Shrug", 1.2f); }
            yield return new WaitForSeconds(2.2f);
            ui.Glitch(0.25f);
            AudioManager.Play2D("sfx_whisper", 0.5f);
            ui.ShowExamine("프린터가 혼자 울었다. 영수증 한 장 — 7번 테이블, 주문: (공란).\n잉크가 보는 앞에서 흐려진다.");
            Save();
        }

        IEnumerator HE2()
        {
            cm.SetFlag("photo_changed");
            var pa = World.T("photo_a");
            // wait until the player is NOT looking at the photograph, then swap it
            float t = 0;
            while (t < 30f && pa != null && SeesPoint(pa.position, 12f)) { t += Time.deltaTime; yield return null; }
            World.SetActive("photo_a", false);
            World.SetActive("photo_b", true);
            AudioManager.Play2D("sfx_whisper", 0.45f);
            yield return new WaitForSeconds(0.5f);
            ui.Toast("…벽의 사진이 달라진 것 같다.");
            Save();
        }

        IEnumerator HE3()
        {
            cm.SetFlag("newdoor_open");
            var w = World.T("newdoor_wall");
            Vector3 p = w != null ? w.position : Vector3.zero;
            yield return new WaitForSeconds(2.5f);
            AudioManager.PlayAt("sfx_thud", p, 0.9f, 25f);
            P.Shake(0.5f);
            foreach (var l in lights) if (l != null) l.Burst(0.8f);
            World.SetActive("newdoor_wall", false);
            World.SetActive("newdoor_root", true);
            yield return new WaitForSeconds(1.2f);
            ui.Toast("주방 서쪽 벽에… 문이 하나 더 있다.");
            Save();
        }

        // ================================================================ B08: the payphone → deduction
        void OpenDeduction()
        {
            if (cm.Phase != Phase.Investigation) return;
            bool thin = cm.CountType("evidence") < 4 && !cm.Has("D1");
            if (thin) ui.ShowExamine("수화기 너머는 잡음뿐이다. 아직 확신이 없다… 그래도 지금 말할까?");
            cm.SetTime("03:00");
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
                buttons.Add(new DeductionUI.ResultButton { label = "홀로 돌아간다", action = () => StartCoroutine(EnterEnding()) });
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
        public void TestSkipTo(string beat) { StartCoroutine(SkipTo(beat)); }
        public bool Busy => cutscene;

        /// <summary>Playtest: jump the night forward to a beat ("B02","B04","incident","investigation").</summary>
        IEnumerator SkipTo(string beat)
        {
            while (cutscene) yield return null;
            switch (beat)
            {
                case "B02": if (!cm.HasFlag("ordered")) { cm.SetFlag("beat_B01"); cm.SetFlag("ordered"); cm.Give("W4"); cm.SetPhase(Phase.PreIncident); ApplyWorld(); yield return B02(); } break;
                case "B04": if (!cm.HasFlag("beat_B04")) { cutscene = true; FinishB03Instant(); cm.Give("W2"); cm.Give("W3"); ApplyWorld(); cutscene = false; yield return B04(); } break;
                case "incident": yield return Incident(); break;
                case "investigation": yield return B06(); break;
            }
        }

        // ================================================================ HE4: the last order
        IEnumerator EnterEnding()
        {
            cutscene = true;
            GameInput.PushLock();
            yield return ui.Eyelids(0f, 0.5f);
            cm.SetPhase(Phase.Ending);
            ApplyWorld();
            var s = World.T("spawn_start");
            P.Teleport(s.position, s.eulerAngles.y);
            AudioManager.SetWind(0.15f);
            yield return new WaitForSeconds(0.3f);
            yield return ui.Eyelids(1f, 0.8f);
            ui.Glitch(0.5f);
            yield return ui.Card("…눈이 그쳤다. 아무도 없다.", 1.8f, 0.6f, 0.8f, "03:00  ·  LUMEN DINER");
            var pr = World.T("pos_printer");
            if (pr != null) { AudioManager.PlayAt("sfx_pos_beep", pr.position, 0.6f, 20f); yield return new WaitForSeconds(0.7f); AudioManager.PlayAt("sfx_printer", pr.position, 0.9f, 20f); }
            cm.SetObjective("카운터의 프린터로 가자");
            GameInput.PopLock();
            cutscene = false;
        }

        IEnumerator FinalOrder()
        {
            cutscene = true;
            GameInput.PushLock();
            yield return new WaitForSeconds(0.4f);
            yield return ui.Receipt(new[]
            {
                "LUMEN DINER  ·  영수증 #0417", "",
                "TABLE 3 ··············· 1", "01:12  해장국 ··········· 1",
                "GUEST ·············· 노민기", "REISSUE ········ 01:52 (취소)", "",
                "주문 기록이 복원되었습니다.", "", "다음 주문을 기다립니다.",
            }, 2.6f);
            var ordered = new List<FlickerLight>(lights); ordered.RemoveAll(l => l == null || !l.gameObject.activeInHierarchy);
            ordered.Sort((a, b) => Vector3.Distance(b.transform.position, P.transform.position).CompareTo(Vector3.Distance(a.transform.position, P.transform.position)));
            foreach (var l in ordered) { StartCoroutine(l.FadeOut(0.4f)); yield return new WaitForSeconds(0.16f); }
            foreach (var e in emergency) if (e != null) e.intensity = 0.6f;
            yield return new WaitForSeconds(1.2f);
            AudioManager.SetFear(0);
            yield return ui.ArchiveEnding(new[]
            {
                "루멘 다이너의 네온이 꺼졌다.",
                "가져온 것은 주문표 한 장.\n7번 테이블, 커피 한 잔 — 그리고 날짜가 비어 있는 한 줄.",
                "EP.02 마지막 주문 — 기록 보관 완료.",
                "다음 방문지  ·  EP.03 마지막 상영",
            });
            PlayerPrefs.SetInt("lv_ep02_cleared", 1);
            PlayerPrefs.Save();
            SaveSystem.Delete();
            GameInput.ResetAll();
            SceneManager.LoadScene(MenuUI.EpisodeScenes[0]);     // back to the archive (title) in the hotel scene
        }
    }
}
