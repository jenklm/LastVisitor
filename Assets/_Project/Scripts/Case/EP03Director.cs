using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastVisitor
{
    /// <summary>
    /// EP.03 「마지막 상영」 scripted flow (Lumen Cinema, closing night). Beats B00–B09 and the hidden events HE1–HE4;
    /// see Docs/12_EP03_사건설계_초안.md. Shared systems (case data, dialogue, notebook, deduction, flashbacks) as in EP.01/02.
    ///
    /// Real timeline: 22:10 arrival, 22:20 lobby argument, 22:35 the projectionist takes his reel up, 22:50 show 2 ends
    ///     23:00 the daughter goes up (forged hand-over), 23:05 the push, 23:12 thud (the critic is in the corridor)
    ///     23:20 the title is wiped from the board, 23:30 the last show (7-7), 23:48 film snaps → freeze frame → scream
    ///     23:55 gathering at the booth door → 00:10 investigation.
    /// </summary>
    public class EP03Director : MonoBehaviour
    {
        public static EP03Director I { get; private set; }

        CaseManager cm => CaseManager.I;
        FirstPersonController P => FirstPersonController.I;
        GameUI ui => GameUI.I;
        ScreenPlayer Scr => ScreenPlayer.I;

        bool cutscene;
        float sinceB02 = -1, saveDebounce = -1, he1Timer = 5f;
        readonly List<FlickerLight> lights = new List<FlickerLight>();

        static readonly string[] Stair = { "a3_stair_in", "a3_stair_bottom", "a3_stair_1", "a3_stair_2", "a3_stair_3", "a3_stair_top", "a3_corr_e", "a3_booth_front" };

        void Awake()
        {
            I = this;
            SaveSystem.CurrentCase = "ep03";
        }

        void Start()
        {
            cm.CustomEffect += OnEffect;
            cm.ItemAdded += OnItem;
            ui.Menu.NewGame += NewGame;
            ui.Menu.Continue += ContinueGame;
            ui.Menu.BackToTitle += () => { Save(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); };

            lights.AddRange(FindObjectsByType<FlickerLight>(FindObjectsSortMode.None));

            cm.ResetState();
            ApplyWorld();
            var s = World.T("spawn_title");
            if (s != null) P.Teleport(s.position, s.eulerAngles.y);
            P.Frozen = true;
            ui.SetFade(0f);
            AudioManager.SetRain(0f);
            AudioManager.SetWind(0.12f);
            ui.Menu.ShowMain();
            if (PlayerPrefs.GetInt(MenuUI.PendingKey, 0) == 3) { PlayerPrefs.SetInt(MenuUI.PendingKey, 0); PlayerPrefs.Save(); ui.Menu.TestNewGame(); }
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
            P.Teleport(s.position, 180f);
            P.Frozen = false;
            ui.SetFade(1f);
            ui.Letterbox(true, 0.01f);
            AudioManager.Play2D("sfx_door_close", 0.6f);
            StartCoroutine(ui.FadeTo(0f, 2.4f));
            StartCoroutine(ui.Card("마지막 상영", 2.8f, 0.8f, 0.8f, "ARCHIVE NO. 03  ·  LUMEN CINEMA  ·  22:10"));
            float t = 0, dur = 3.6f / GameUI.Speed;
            Vector3 eye = s.position + Vector3.up * 1.62f;
            Vector3 a = eye + Vector3.back * 3f + Vector3.up * 0.4f, b = World.T("a3_counter_front").position + new Vector3(-1.2f, 1.6f, 0);
            while (t < dur) { t += Time.unscaledDeltaTime; P.LookAtPoint(Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t / dur))); yield return null; }
            P.Teleport(s.position, s.eulerAngles.y);
            P.LookAtPoint(b);
            yield return new WaitForSecondsRealtime(0.6f / GameUI.Speed);
            cm.SetTime("22:10");
            cm.SetObjective("매표소에서 티켓을 확인하자");
            ui.Letterbox(false, 0.8f);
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
            if (cm.HasFlag("beat_B03") && !cm.HasFlag("beat_B04")) FinishB04Instant();
            ApplyWorld();
            P.Frozen = false;
            P.Teleport(new Vector3(d.px, d.py + 0.05f, d.pz), d.yaw);
            ui.SetFade(1f);
            StartCoroutine(ui.FadeTo(0f, 1.2f));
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
            var c = NPCController.Get("cleaner");
            var g = NPCController.Get("critic");
            var s = NPCController.Get("stranger");
            var v = NPCController.Get("victim");
            if (v != null) v.Hide();

            if (ph <= Phase.PreIncident)
            {
                bool away = cm.HasFlag("owner_up") && !cm.HasFlag("beat_B04");     // 23:00–23:20 she is upstairs
                if (o != null) { if (away) o.Hide(); else { o.Place(World.T("a3_o_booth")); o.pose = NpcPose.HandsClasped; } }
                if (c != null) { c.Place(World.T("a3_c_lobby")); c.pose = NpcPose.Wipe; }
                if (g != null)
                {
                    if (ph == Phase.Arrival) g.Hide();
                    else if (away) { g.Place(World.T("a3_g_hide")); g.pose = NpcPose.ArmsCrossed; }
                    else { g.Place(World.T("a3_g_bench")); g.pose = NpcPose.Seated; }
                }
                if (s != null) { if (ph == Phase.PreIncident) { s.Place(World.T("a3_s_seat")); s.pose = NpcPose.Seated; } else s.Hide(); }
            }
            else if (ph == Phase.Incident)
            {
                if (o != null) { o.Place(World.T("a3_gather_o")); o.pose = NpcPose.HandsClasped; }
                if (c != null) { c.Place(World.T("a3_gather_c")); c.pose = NpcPose.CoverMouth; }
                if (g != null) { g.Place(World.T("a3_gather_g")); g.pose = NpcPose.HandsInPockets; }
                if (s != null) s.Hide();
            }
            else if (ph == Phase.Investigation || ph == Phase.Deduction)
            {
                if (o != null) { o.Place(World.T("a3_o_booth")); o.pose = NpcPose.HandsClasped; }
                if (c != null) { c.Place(World.T("a3_c_lobby")); c.pose = NpcPose.Nervous; }
                if (g != null) { g.Place(World.T("a3_g_bench")); g.pose = NpcPose.Seated; }
                if (s != null) { s.Place(World.T("a3_s_seat")); s.pose = NpcPose.Seated; }
            }
            else
            {
                if (o != null) o.Hide(); if (c != null) c.Hide(); if (g != null) g.Hide(); if (s != null) s.Hide();
            }

            bool after = ph >= Phase.Incident;
            World.SetActive("victim_body", after && ph < Phase.Ending);
            World.SetActive("last_ticket", ph == Phase.Ending);
            World.SetActive("sched_a", !cm.HasFlag("beat_B04"));
            World.SetActive("sched_b", cm.HasFlag("beat_B04"));
            World.SetActive("photo_a", !cm.HasFlag("photo_changed"));
            World.SetActive("photo_b", cm.HasFlag("photo_changed"));
            World.SetActive("newdoor_root", cm.HasFlag("newdoor_open"));
            World.SetActive("newdoor_wall", !cm.HasFlag("newdoor_open"));
            var booth = World.Comp<Door>("door_booth");
            if (booth != null) booth.SetOpen(ph == Phase.Investigation || ph == Phase.Deduction, true);
            // the screen: idle light before the last show, the freeze frame after it, the end card in the ending
            if (Scr != null)
            {
                if (ph == Phase.Incident || ph == Phase.Investigation || ph == Phase.Deduction) { Scr.Flicker(0.03f); Scr.Show("scr_freeze", 0.75f); }
                else if (ph == Phase.Ending) { Scr.Flicker(0.08f); Scr.Show("scr_end", 1f); }
                else if (ph == Phase.PreIncident && !cm.HasFlag("beat_B03")) { Scr.Flicker(0.05f); Scr.Show("scr_idle", 0.6f); }   // show 2 still running
                else Scr.Off();
            }
            SetLights(ph == Phase.Ending ? 0.45f : ph == Phase.Incident ? 0.7f : 1f);
            AudioManager.SetFear(ph == Phase.Incident ? 2 : ph == Phase.Ending ? 1 : ph >= Phase.Investigation && cm.CountType("evidence") >= 4 ? 1 : 0);
        }

        void SetLights(float dim) { foreach (var l in lights) if (l != null) l.SetDim(dim); }

        // ================================================================ data effects
        void OnEffect(string key, string arg)
        {
            switch (key)
            {
                case "beat": OnBeat(arg); break;
                case "screening": if (!cutscene) StartCoroutine(Screening()); break;
                case "deduction": OpenDeduction(); break;
                case "end": if (!cutscene) StartCoroutine(FinalTicket()); break;
                case "save": Save(); break;
                default: Debug.LogWarning("[EP03] unknown effect " + key + ":" + arg); break;
            }
        }

        void OnBeat(string b)
        {
            cm.SetFlag("beat_" + b);
            if (b == "B01") { cm.SetObjective("2회차가 끝날 때까지 로비에서 기다리자"); Save(); }
        }

        void OnItem(ItemDef it)
        {
            saveDebounce = 1.0f;
            if (it.id == "H07" && !cm.HasFlag("photo_changed")) StartCoroutine(HE2());
            if (cm.Phase == Phase.Investigation && !cm.HasFlag("newdoor_open") && cm.CountType("evidence") >= 5) StartCoroutine(HE3());
            if (cm.Phase == Phase.Investigation && cm.CountType("evidence") >= 4) AudioManager.SetFear(1);
        }

        // ================================================================ per-frame triggers
        void Update()
        {
            if (P == null || !ui.Menu.InGame) return;
            // the board's pressed strokes only show under the torch (i_schedule_close)
            bool torch = P.flashlight != null && P.flashlight.enabled;
            if (torch && !cm.HasFlag("torch_on")) cm.SetFlag("torch_on"); else if (!torch && cm.HasFlag("torch_on")) cm.ClearFlag("torch_on");
            if (saveDebounce > 0) { saveDebounce -= Time.deltaTime; if (saveDebounce <= 0) Save(); }
            if (cutscene || DialogueRunner.I.Active) return;
            Vector3 pp = P.transform.position;

            if (cm.Phase == Phase.Arrival && !cm.HasFlag("beat_B01"))
            {
                var f = World.T("a3_counter_front");
                if (f != null && Vector3.Distance(pp, f.position) < 2.4f) StartCoroutine(Welcome());
            }
            if (cm.Phase == Phase.PreIncident && cm.HasFlag("beat_B02") && !cm.HasFlag("beat_B03") && sinceB02 >= 0)
            {
                sinceB02 += Time.deltaTime * GameUI.Speed;
                int seen = (cm.HasFlag("saw_schedule") ? 1 : 0) + (cm.HasFlag("saw_photo") ? 1 : 0) + (cm.HasFlag("met_stranger") ? 1 : 0) +
                           (cm.HasFlag("topic:g_pre") ? 1 : 0) + (cm.HasFlag("topic:c_pre") ? 1 : 0) + (cm.Has("N01") ? 1 : 0);
                if (sinceB02 > 14f && (seen >= 2 || sinceB02 > 45f)) StartCoroutine(B03());
            }
            if (cm.Phase == Phase.Incident && !cm.HasFlag("beat_B06"))
            {
                var f = World.T("a3_booth_front");
                if (f != null && pp.y > 3.5f && Vector3.Distance(pp, f.position) < 3.4f) StartCoroutine(B06());
            }
            if (cm.Phase == Phase.Investigation && !cm.HasFlag("he1_done") && cm.CountType("evidence") >= 2 && pp.y < 2f && pp.z > 12.6f)
            {
                he1Timer -= Time.deltaTime * GameUI.Speed;
                if (he1Timer <= 0) StartCoroutine(HE1());
            }
        }

        IEnumerator WalkWait(NPCController n, IList<Transform> pts, float cap)
        {
            bool done = false; n.WalkPath(pts, () => done = true);
            float t = 0; while (!done && t < cap) { t += Time.deltaTime; yield return null; }
        }

        Transform[] Path(params string[] ids) { var l = new List<Transform>(); foreach (var id in ids) { var t = World.T(id); if (t != null) l.Add(t); } return l.ToArray(); }
        static string[] Rev(string[] a) { var r = (string[])a.Clone(); System.Array.Reverse(r); return r; }

        // ================================================================ B01: the ticket (22:10)
        IEnumerator Welcome()
        {
            cutscene = true;
            var o = NPCController.Get("owner");
            o.Place(World.T("a3_o_booth")); o.pose = NpcPose.Idle;
            o.FaceTowards(P.transform.position);
            yield return null;
            cutscene = false;
            DialogueRunner.I.StartConversation(o);           // o_welcome (auto) → beat:B01
            while (DialogueRunner.I.Active) yield return null;
            if (!cm.HasFlag("beat_B01")) OnBeat("B01");
            o.pose = NpcPose.HandsClasped;
            cm.SetPhase(Phase.PreIncident);
            ApplyWorld();
            Save();
            yield return new WaitForSeconds(5f / GameUI.Speed);
            yield return B02();
        }

        // ================================================================ B02: the argument in the lobby (22:20)
        IEnumerator B02()
        {
            while (cutscene || DialogueRunner.I.Active) yield return null;
            cutscene = true;
            cm.SetFlag("beat_B02");
            cm.SetTime("22:20");
            var o = NPCController.Get("owner");
            var v = NPCController.Get("victim");
            var bo = World.Comp<Door>("door_boxoffice");
            // he comes down the stairs, she comes out of the box office
            v.Place(World.T("a3_stair_top")); v.pose = NpcPose.Idle; v.talkable = false;
            AudioManager.PlayAt("sfx_door_close", World.T("a3_booth_front").position, 0.5f, 18f);
            StartCoroutine(WalkWait(v, Path("a3_stair_3", "a3_stair_2", "a3_stair_1", "a3_stair_bottom", "a3_stair_in", "a3_lobby_n", "a3_v_arg"), 40f));
            yield return new WaitForSeconds(4.5f);
            o.pose = NpcPose.Idle;
            if (bo != null) bo.SetOpen(true, false);
            yield return WalkWait(o, Path("a3_o_inner", "a3_o_door", "a3_o_arg"), 14f);
            if (bo != null) bo.SetOpen(false, false);
            float t = 0; while (v.Walking && t < 30f) { t += Time.deltaTime; yield return null; }
            v.FaceTowards(o.transform.position); o.FaceTowards(v.transform.position);
            v.lookTarget = o.head; o.lookTarget = v.head;
            var lines = new (string who, string text, float dur, string gesture)[]
            {
                ("victim", "오늘 밤 건다. 30년을 기다렸어.", 3.0f, "Point"),
                ("owner", "기사님, 그건 우리 집을 부수는 거예요. 폐관일이에요. 조용히 끝내요.", 3.8f, "Shrug"),
                ("victim", "98년 일을 이제는 보여 줘야지. 네 아버지도 알아.", 3.6f, "Point"),
                ("owner", "…3회차는 제가 걸게요. 올라가 계세요.", 3.0f, "Shrug"),
            };
            bool near = false;
            foreach (var l in lines)
            {
                var who = NPCController.Get(l.who);
                who.Talking = true; who.PlayGesture(l.gesture, l.dur - 0.6f);
                float d = Vector3.Distance(P.transform.position, who.transform.position);
                if (d < 8f) { near = true; ui.Subtitle(cm.SpeakerName(l.who), l.text, l.dur - 0.3f); }
                else AudioManager.PlayAt("sfx_voices_muffled", who.transform.position + Vector3.up * 1.4f, 0.35f, 10f);
                yield return new WaitForSeconds(l.dur);
                who.Talking = false;
            }
            if (near) { cm.Give("W1"); cm.Give("W5"); }
            v.lookTarget = null; o.lookTarget = null;
            // he goes back up (22:35 — the reel can under his arm), she returns to the window
            cm.SetTime("22:35");
            StartCoroutine(WalkWait(v, Path("a3_lobby_n", "a3_stair_in", "a3_stair_bottom", "a3_stair_1", "a3_stair_2", "a3_stair_3", "a3_stair_top", "a3_corr_e", "a3_booth_front"), 60f));
            if (bo != null) bo.SetOpen(true, false);
            yield return WalkWait(o, Path("a3_o_door", "a3_o_inner", "a3_o_booth"), 16f);
            if (bo != null) bo.SetOpen(false, false);
            o.pose = NpcPose.HandsClasped;
            cutscene = false;
            sinceB02 = 0;
            cm.SetObjective("로비를 둘러보자. 2회차가 곧 끝난다");
            Save();
            t = 0; while (v.Walking && t < 60f) { t += Time.deltaTime; yield return null; }
            AudioManager.PlayAt("sfx_door_close", World.T("a3_booth_front").position, 0.4f, 16f);
            v.Hide();
        }

        // ================================================================ B03: show 2 ends (22:50) → she goes up (23:00) → thud (23:12)
        IEnumerator B03()
        {
            cm.SetFlag("beat_B03");
            cm.SetTime("22:50");
            if (Scr != null) Scr.Off();
            AudioManager.PlayAt("amb_audience_loop", World.T("a3_aud_e").position + Vector3.up * 1.5f, 0.8f, 26f);
            ui.Toast("상영관 문이 열린다 — 2회차가 끝났다.");
            cm.SetObjective("3회차(23:30)까지 기다리자. 매표소 근처에서 사람들을 지켜볼 수 있다");
            Save();
            yield return new WaitForSeconds(12f / GameUI.Speed);
            // 23:00 — the daughter leaves the box office and goes upstairs; the critic slips up after her
            cm.SetTime("23:00");
            var o = NPCController.Get("owner");
            var g = NPCController.Get("critic");
            var bo = World.Comp<Door>("door_boxoffice");
            o.pose = NpcPose.Idle;
            if (bo != null) bo.SetOpen(true, false);
            var up = new List<string> { "a3_o_inner", "a3_o_door", "a3_lobby_n", "a3_lobby_e" }; up.AddRange(Stair);
            bool oDone = false; o.WalkPath(Path(up.ToArray()), () => oDone = true);
            yield return new WaitForSeconds(2.0f);
            if (bo != null) bo.SetOpen(false, false);
            cm.SetFlag("owner_up");
            float t = 0; while (!oDone && t < 70f) { t += Time.deltaTime; yield return null; }
            AudioManager.PlayAt("sfx_door_open", World.T("a3_booth_front").position, 0.5f, 18f);
            o.Hide();
            if (g != null && g.gameObject.activeInHierarchy && !SeesPoint(g.transform.position + Vector3.up * 1.2f, 20f))
            { g.Place(World.T("a3_g_hide")); g.pose = NpcPose.ArmsCrossed; }
            cm.SetTime("23:05");
            yield return new WaitForSeconds(9f / GameUI.Speed);
            // 23:12 — a dull thud from the booth; the projector starts again
            cm.SetTime("23:12");
            var pj = World.T("pos_projector");
            AudioManager.PlayAt("sfx_thud", pj.position, 0.9f, 26f);
            if (P.transform.position.y > 3.5f || Vector3.Distance(P.transform.position, pj.position) < 14f) P.Shake(0.2f);
            yield return new WaitForSeconds(1.6f);
            AudioManager.PlayAt("sfx_projector_loop", pj.position, 0.5f, 16f);
            yield return new WaitForSeconds(7f / GameUI.Speed);
            yield return B04();
        }

        // ================================================================ B04: the title is wiped (23:20)
        IEnumerator B04()
        {
            while (cutscene || DialogueRunner.I.Active) yield return null;
            cutscene = true;
            cm.SetTime("23:20");
            var o = NPCController.Get("owner");
            var g = NPCController.Get("critic");
            AudioManager.PlayAt("sfx_door_close", World.T("a3_booth_front").position, 0.5f, 18f);
            o.Place(World.T("a3_booth_front")); o.pose = NpcPose.Nervous;
            var down = new List<string>(Rev(Stair)); down.AddRange(new[] { "a3_lobby_n", "a3_board" });
            down.Remove("a3_booth_front");
            cutscene = false;                     // the player can move while she comes down
            yield return WalkWait(o, Path(down.ToArray()), 80f);
            o.FaceTowards(World.T("pos_board").position);
            o.pose = NpcPose.Wipe;
            float seen = 0, t = 0;
            AudioManager.PlayAt("sfx_cloth", World.T("pos_board").position, 0.6f, 10f);
            float wipe = Mathf.Max(2.2f, 3.4f / GameUI.Speed);
            while (t < wipe) { t += Time.deltaTime; if (SeesPoint(o.transform.position + Vector3.up * 1.3f, 16f)) seen += Time.deltaTime; yield return null; }
            cm.SetFlag("beat_B04");
            World.SetActive("sched_a", false);     // board A → B
            World.SetActive("sched_b", true);
            if (seen > 0.5f) cm.Give("W3");
            if (g != null) { g.Place(World.T("a3_g_bench")); g.pose = NpcPose.Seated; }
            o.pose = NpcPose.Idle;
            var bo = World.Comp<Door>("door_boxoffice");
            if (bo != null) bo.SetOpen(true, false);
            yield return WalkWait(o, Path("a3_o_door", "a3_o_inner", "a3_o_booth"), 20f);
            if (bo != null) bo.SetOpen(false, false);
            o.pose = NpcPose.HandsClasped;
            cm.SetObjective("마지막 상영이 곧 시작된다 — 상영관 7열 7번에 앉자");
            Save();
        }

        void FinishB04Instant()
        {
            cm.SetFlag("beat_B03"); cm.SetFlag("owner_up"); cm.SetFlag("beat_B04");
            cm.SetTime("23:20");
            cm.SetObjective("마지막 상영이 곧 시작된다 — 상영관 7열 7번에 앉자");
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

        // ================================================================ B05: the last show (23:30 → 23:48)
        IEnumerator Screening()
        {
            cutscene = true;
            GameInput.PushLock();
            var seat = World.T("a3_player_seat");
            Vector3 eye = seat.position + Vector3.up * 1.12f + Vector3.back * 0.05f;
            var scrT = World.T("pos_screen");
            Quaternion look = Quaternion.LookRotation((scrT.position - eye).normalized, Vector3.up);
            yield return ui.FadeTo(1f, 0.4f);
            if (P.flashlight != null) P.flashlight.enabled = false;
            P.SetCameraOverride(eye, look);
            ui.Letterbox(true, 0.01f);
            AudioManager.Play2D("sfx_cloth", 0.5f);
            yield return ui.FadeTo(0f, 0.8f);
            cm.SetTime("23:30");
            ui.Subtitle("", "(7열 7번. 객석에는 나와 뒷줄의 그 사람뿐이다)", 3f);
            yield return new WaitForSeconds(1.2f / GameUI.Speed);
            // house lights down
            float t = 0, dur = 2.2f / GameUI.Speed;
            while (t < dur) { t += Time.deltaTime; SetLights(Mathf.Lerp(1f, 0.12f, t / dur)); yield return null; }
            if (Scr != null)
            {
                Scr.Flicker(0.07f);
                yield return Scr.Play(("scr_lead_3", 0.9f), ("scr_lead_2", 0.9f), ("scr_lead_1", 0.9f), ("scr_untitled", 3.2f));
                ui.Subtitle("", "(제목이 없다. 빈 자막 틀만 떠 있다)", 2.8f);
                yield return Scr.Play(("scr_hall", 3.4f));
                ui.Subtitle("", "(…이 극장이다. 스크린 속 객석은 이 객석이다)", 3f);
                yield return Scr.Play(("scr_hall77", 3.6f));
                ui.Subtitle("", "(화면 속 7열 7번 — 내 자리만 비어 있다)", 3.2f);
            }
            else yield return new WaitForSeconds(8f / GameUI.Speed);
            cm.Give("W2");
            yield return new WaitForSeconds(1.4f / GameUI.Speed);
            // 23:48 — the film snaps
            cm.SetTime("23:48");
            AudioManager.Play2D("sfx_film_snap", 0.9f);
            ui.Glitch(0.4f);
            if (Scr != null) { Scr.Flicker(0.35f); Scr.Show("scr_freeze", 1f); }
            P.Shake(0.3f);
            ui.Subtitle("", "(필름이 끊겼다. 정지 프레임 — 영사실 창 안에, 쓰러진 사람의 실루엣)", 3.4f);
            yield return new WaitForSeconds(3.6f / GameUI.Speed);
            if (Scr != null) Scr.Flicker(0.04f);
            // the scream from the booth
            var pj = World.T("pos_projector");
            AudioManager.PlayAt("sfx_scream", pj.position, 1f, 45f);
            P.Shake(0.7f);
            look = Quaternion.LookRotation((pj.position - eye).normalized, Vector3.up);
            Quaternion from = Quaternion.LookRotation((scrT.position - eye).normalized, Vector3.up);
            t = 0; dur = 0.7f / GameUI.Speed;
            while (t < dur) { t += Time.deltaTime; P.SetCameraOverride(eye, Quaternion.Slerp(from, look, Mathf.SmoothStep(0, 1, t / dur))); yield return null; }
            StartCoroutine(ui.Card("영사실에서 비명이 들렸다.", 1.6f, 0.15f, 0.6f, "23:48"));
            yield return new WaitForSeconds(1.4f / GameUI.Speed);
            cm.SetPhase(Phase.Incident);
            ApplyWorld();
            yield return ui.FadeTo(1f, 0.4f);
            P.ClearCameraOverride();
            var s = World.T("spawn_wake");
            P.Teleport(s.position, s.eulerAngles.y);
            cm.SetObjective("비명이 들린 2층 영사실로 — 로비 동쪽 계단");
            ui.Letterbox(false, 0.6f);
            yield return ui.FadeTo(0f, 0.6f);
            GameInput.PopLock();
            cutscene = false;
            Save();
        }

        // ================================================================ B06: the booth door (23:55 → 00:10)
        IEnumerator B06()
        {
            cutscene = true;
            cm.SetFlag("beat_B06");
            var o = NPCController.Get("owner");
            var c = NPCController.Get("cleaner");
            P.LookAtPoint(c.transform.position + Vector3.up * 1.5f);
            var lines = new[]
            {
                new LineDef { s = "cleaner", t = "기, 기사 양반이… 창으로 봤어. 영사기 뒤에… 쓰러져서…" },
                new LineDef { s = "narr", t = "영사실 문은 잠겨 있다. 문틈으로 영사기 소리만 새어 나온다." },
                new LineDef { s = "owner", t = "…제가 열게요. 열쇠는 매표소 거랑 같이 갖고 다녀요." },
            };
            yield return DialogueRunner.I.PlayLines(lines, o);
            var door = World.Comp<Door>("door_booth");
            AudioManager.PlayAt("sfx_door_handle", World.T("a3_booth_front").position + Vector3.forward, 0.7f, 10f);
            if (door != null) door.SetOpen(true, false, 1.2f);
            World.SetActive("victim_body", true);
            yield return new WaitForSeconds(1.0f);
            var lines2 = new[]
            {
                new LineDef { s = "narr", t = "백도현이 영사기 뒤, 아세테이트 보관함 옆에 쓰러져 있다. 영사기는 혼자 돌아가고 있다." },
                new LineDef { s = "critic", t = "…영사기가 아직 돌아가는군요. 누가 걸어 둔 겁니까?" },
                new LineDef { s = "owner", t = "경찰은 한 시간 뒤에 온대요. 읍내 길이 공사 중이라… 아무도 나가지 마세요." },
                new LineDef { s = "narr", t = "마지막 상영은 끝나지 않았다. 필름이 다 감기기 전에, 이 밤을 복원해야 한다." },
            };
            yield return DialogueRunner.I.PlayLines(lines2, o);

            GameInput.PushLock();
            yield return ui.Eyelids(0f, 0.25f);
            cm.SetTime("00:10");
            cm.SetPhase(Phase.Investigation);
            ApplyWorld();
            AudioManager.Play2D("sfx_flicker", 0.6f);
            yield return new WaitForSeconds(0.15f);
            yield return ui.Eyelids(1f, 0.3f);
            ui.Stamp(UIKit.Spr("stamp_open3") != null ? "stamp_open3" : "stamp_open", 1.6f);
            yield return ui.Card("수사 시작 — 마지막 회차의 제목을 되찾을 것.", 1.8f, 0.4f, 0.6f, "00:10  ·  INVESTIGATION OPENED");
            cm.SetObjective("영사실을 조사하고 사람들의 이야기를 들어 보자  ·  TAB 사건 파일");
            GameInput.PopLock();
            cutscene = false;
            ui.ShowHint("단서를 모으면 수사 노트(Tab)에 기록된다. 대화 중 '증거 제시'로 진술을 흔들 수 있다.");
            Save();
        }

        // ================================================================ hidden events
        IEnumerator HE1()
        {
            cm.SetFlag("he1_done");
            if (Scr == null) yield break;
            var pj = World.T("pos_projector");
            AudioManager.PlayAt("sfx_projector_loop", pj.position, 0.7f, 30f);
            Scr.Flicker(0.2f);
            yield return Scr.Play(("scr_he_hotel", 2.2f), ("scr_he_diner", 2.2f));
            ui.Glitch(0.25f);
            AudioManager.Play2D("sfx_whisper", 0.5f);
            Scr.Flicker(0.03f); Scr.Show("scr_freeze", 0.75f);
            ui.ShowExamine("영사기가 혼자 돌았다. 호텔 로비, 식당의 7번 테이블 — 그리고 두 장면 모두, 화면 앞쪽에 앉은 사람의 뒷모습.\n…내 뒷모습이었다.");
            Save();
        }

        IEnumerator HE2()
        {
            cm.SetFlag("photo_changed");
            var pa = World.T("photo_a");
            float t = 0;
            while (t < 30f && pa != null && SeesPoint(pa.position, 12f)) { t += Time.deltaTime; yield return null; }
            World.SetActive("photo_a", false);
            World.SetActive("photo_b", true);
            AudioManager.Play2D("sfx_whisper", 0.45f);
            yield return new WaitForSeconds(0.5f);
            ui.Toast("…로비의 개관 사진이 달라진 것 같다.");
            Save();
        }

        IEnumerator HE3()
        {
            cm.SetFlag("newdoor_open");
            var w = World.T("newdoor_wall");
            Vector3 p = w != null ? w.position : Vector3.zero;
            yield return new WaitForSeconds(2.5f);
            AudioManager.Play2D("sfx_film_snap", 0.5f);
            AudioManager.PlayAt("sfx_thud", p, 0.9f, 25f);
            P.Shake(0.5f);
            foreach (var l in lights) if (l != null) l.Burst(0.8f);
            World.SetActive("newdoor_wall", false);
            World.SetActive("newdoor_root", true);
            yield return new WaitForSeconds(1.2f);
            ui.Toast("영사실 서쪽 벽에… 문이 하나 더 있다.");
            Save();
        }

        // ================================================================ B08: the intercom → deduction
        void OpenDeduction()
        {
            if (cm.Phase != Phase.Investigation) return;
            bool thin = cm.CountType("evidence") < 4 && !cm.Has("D1");
            if (thin) ui.ShowExamine("인터폰 너머로 영사기 소리만 들린다. 아직 확신이 없다… 그래도 지금 말할까?");
            cm.SetTime("01:00");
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
                buttons.Add(new DeductionUI.ResultButton { label = "상영관으로 돌아간다", action = () => StartCoroutine(EnterEnding()) });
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

        IEnumerator SkipTo(string beat)
        {
            while (cutscene) yield return null;
            switch (beat)
            {
                case "B02": if (!cm.HasFlag("beat_B02")) { if (!cm.HasFlag("beat_B01")) OnBeat("B01"); cm.SetPhase(Phase.PreIncident); ApplyWorld(); yield return B02(); } break;
                case "B04": if (!cm.HasFlag("beat_B04")) { FinishB04Instant(); ApplyWorld(); } break;
                case "incident": yield return Screening(); break;
                case "investigation": yield return B06(); break;
            }
        }

        // ================================================================ HE4: the last show
        IEnumerator EnterEnding()
        {
            cutscene = true;
            GameInput.PushLock();
            yield return ui.Eyelids(0f, 0.5f);
            cm.SetPhase(Phase.Ending);
            ApplyWorld();
            var s = World.T("a3_end_view");
            P.Teleport(s.position, s.eulerAngles.y);
            P.LookAtPoint(World.T("pos_screen").position);
            yield return new WaitForSeconds(0.3f);
            yield return ui.Eyelids(1f, 0.8f);
            ui.Glitch(0.5f);
            yield return ui.Card("…영사기가 혼자 돌고 있다. 아무도 없다.", 1.8f, 0.6f, 0.8f, "01:30  ·  LUMEN CINEMA");
            AudioManager.PlayAt("sfx_printer", World.T("a3_counter_front").position, 0.6f, 30f);
            cm.SetObjective("매표소로 가자");
            GameInput.PopLock();
            cutscene = false;
        }

        IEnumerator FinalTicket()
        {
            cutscene = true;
            GameInput.PushLock();
            yield return new WaitForSeconds(0.4f);
            yield return ui.Receipt(new[]
            {
                "LUMEN CINEMA  ·  3회차 23:30", "",
                "SEAT ················ 7열 7번", "TITLE ········· 증언 — 1998",
                "PROJ ················ 백도현", "LOG 23:00 교대 ······· (삭제)", "",
                "상영 기록이 복원되었습니다.", "", "다음 상영을 기다립니다.",
            }, 2.6f);
            if (Scr != null) Scr.Off();
            var ordered = new List<FlickerLight>(lights); ordered.RemoveAll(l => l == null || !l.gameObject.activeInHierarchy);
            ordered.Sort((a, b) => Vector3.Distance(b.transform.position, P.transform.position).CompareTo(Vector3.Distance(a.transform.position, P.transform.position)));
            foreach (var l in ordered) { StartCoroutine(l.FadeOut(0.4f)); yield return new WaitForSeconds(0.12f); }
            yield return new WaitForSeconds(1.2f);
            AudioManager.SetFear(0);
            yield return ui.ArchiveEnding(new[]
            {
                "루멘 시네마의 간판 전구가 하나씩 꺼졌다.",
                "가져온 것은 찢어진 티켓 반쪽.\n7열 7번 — 1999년, 그리고 오늘.",
                "EP.03 마지막 상영 — 기록 보관 완료.",
                "다음 방문지  ·  EP.04 ???",
            });
            PlayerPrefs.SetInt("lv_ep03_cleared", 1);
            PlayerPrefs.Save();
            SaveSystem.Delete();
            GameInput.ResetAll();
            SceneManager.LoadScene(MenuUI.EpisodeScenes[0]);
        }
    }
}
