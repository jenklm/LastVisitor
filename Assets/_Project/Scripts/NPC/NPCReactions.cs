using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// POV reactions: every NPC reads what the first-person player is doing to *them* and answers with
    /// body, face and (now and then) a muttered line, in their own character.
    ///
    ///   자극 (player)                      반응 (NPC)
    ///   손전등을 눈에 비춤                  눈을 가리고 찡그림 → 반복하면 몸을 돌림 / 한 발 물러남
    ///   손전등을 몸에 비춤                  자기 옷을 내려다봤다가 불빛 쪽을 봄
    ///   얼굴을 오래 응시                    시선을 피함(눈/고개) 또는 노려봄 — 성격에 따라
    ///   등 뒤로 바짝 다가감                 움찔, 눈 커짐, 고개/몸을 휙 돌림
    ///   너무 가까이 서 있음                 몸을 젖힘 → 반 발 물러남
    ///   근처에서 뛰어다님                   멀리서도 고개를 돌려 지켜봄, 인상
    ///   웅크려 앉음 (Ctrl / C)              내려다보며 의아해함
    ///   물건/문을 만짐 (상호작용)           손이 닿은 곳을 쳐다봄 — 범인은 순간 굳음
    ///   (이현)                              빛에도 눈을 감지 않고, 등을 돌리면 어느새 이쪽을 보고 있음
    ///
    /// Lines never interrupt story subtitles (GameUI.Murmur skips while one is showing) and each kind
    /// has its own cooldown, so the space stays quiet unless the player keeps pushing.
    /// </summary>
    public partial class NPCController
    {
        // ------------------------------------------------------------ persona
        class Persona
        {
            public string dazzle, dazzleAgain, beam, close, stare, startle, run, crouch;
            public float gazeHold = 3f;      // seconds of being stared at before reacting
            public bool glare;               // stares back (frown) instead of looking away
            public float flinch = 1f;        // startle size
            public bool stepsBack = true;    // gives ground when crowded / dazzled again
            public float smile;              // resting smirk when watched (critic, 이현)
        }

        static readonly Dictionary<string, Persona> Personas = new Dictionary<string, Persona>
        {
            // ---- EP.01 Hotel Lumen
            { "ep01/manager", new Persona { dazzle = "…손님, 불빛은 좀 내려 주시겠습니까.", dazzleAgain = "손님. 두 번 말씀드리지 않겠습니다.", beam = "제 옷에 뭐라도 묻었습니까?",
                close = "…조금만 떨어져 주시겠습니까, 손님.", stare = "필요하신 게 있으시면 말씀하시죠.", startle = "…! 기척 좀 내 주시죠.",
                run = "로비에서는 뛰지 말아 주십시오.", crouch = "바닥에 뭘 떨어뜨리셨습니까?", gazeHold = 2.2f, flinch = 0.6f, stepsBack = false } },
            { "ep01/guest", new Persona { dazzle = "야, 눈 아프잖아. 치워.", dazzleAgain = "치우라고 했지.", beam = "뭘 비춰, 사람한테.",
                close = "뭐야, 왜 이렇게 가까이 와.", stare = "뭘 그렇게 봐? 할 말 있어?", startle = "아 씨, 깜짝이야!",
                run = "어디 불났어?", crouch = "…거기 뭐 있어?", gazeHold = 3.5f, glare = true, flinch = 1f, stepsBack = false } },
            { "ep01/cleaner", new Persona { dazzle = "아, 죄송해요… 눈이…", dazzleAgain = "저기… 그것 좀…", beam = "네? 저, 저요?",
                close = "저, 저기… 죄송한데요…", stare = "…제가 뭘 잘못했나요?", startle = "엄마야!",
                crouch = "거기 아까 닦았는데요…", gazeHold = 1.2f, flinch = 1.3f } },
            { "ep01/victim", new Persona { dazzle = "실례지만, 그거 좀 치워 주시죠.", dazzleAgain = "지금 장난하는 겁니까?", beam = "…용건이 뭡니까.",
                close = "볼일 있으십니까?", stare = "사람 처음 봅니까.", startle = "뭡니까, 갑자기.", gazeHold = 4f, glare = true, flinch = 0.7f, stepsBack = false } },
            // ---- EP.02 Lumen Diner
            { "ep02/owner", new Persona { dazzle = "그거 비추지 마세요. 눈 버려요.", dazzleAgain = "끄세요. 지금.", beam = "앞치마에 뭐 튀었어요?",
                close = "뜨거운 거 들고 있어요. 좀 비켜요.", stare = "…주문 더 하실 거 있어요?", startle = "아, 놀래라.",
                run = "바닥 미끄러워요. 뛰지 마세요.", crouch = "바닥에 뭐 흘렸어요?", gazeHold = 2f, flinch = 0.8f, stepsBack = false } },
            { "ep02/parttime", new Persona { dazzle = "아, 눈부셔요…!", dazzleAgain = "손님, 진짜 그거 좀…", beam = "어, 저요? 왜요?",
                close = "어… 필요하신 거 있으세요?", stare = "…제 얼굴에 뭐 묻었어요?", startle = "꺅—! 아, 손님이세요?",
                crouch = "뭐 떨어뜨리셨어요? 같이 찾아드릴까요?", gazeHold = 1.5f, flinch = 1.3f } },
            { "ep02/trucker", new Persona { dazzle = "거, 불 좀 치워요.", dazzleAgain = "한 번만 더 비추면 그거 뺏습니다.", beam = "…뭐요.",
                close = "거리 좀 둡시다.", stare = "할 말 있으면 하쇼.", startle = "…허, 뒤에서 그러지 맙시다.", gazeHold = 4f, glare = true, flinch = 0.5f, stepsBack = false } },
            { "ep02/victim", new Persona { dazzle = "아, 눈부셔요. 좀 치워 주세요.", dazzleAgain = "아, 진짜…", beam = "네?",
                close = "…저한테 볼일 있으세요?", stare = "저 아세요?", startle = "어우, 깜짝아.", gazeHold = 2.5f } },
            // ---- EP.03 Lumen Cinema
            { "ep03/owner", new Persona { dazzle = "상영관에선 불빛 금지예요. 끄세요.", dazzleAgain = "관람 예절, 모르세요?", beam = "…표 확인하시게요?",
                close = "줄은 뒤에서 서 주세요.", stare = "…표 끊으실 거예요?", startle = "…! 언제 들어오셨어요?",
                run = "극장에서 뛰지 마세요.", crouch = "의자 밑에 뭐 떨어뜨리셨어요?", gazeHold = 1.8f, flinch = 0.9f, stepsBack = false } },
            { "ep03/cleaner", new Persona { dazzle = "아이고, 눈이야.", dazzleAgain = "젊은 양반, 그만 좀 비춰요.", beam = "왜, 나한테 뭐 묻었수?",
                close = "아이고, 좁아요. 좀 비켜 봐요.", stare = "…왜, 내 얼굴이 신기해?", startle = "아이고, 간 떨어지겠네!",
                run = "뛰다 넘어져요, 거기 미끄러워.", crouch = "거기 껌 붙어 있어요, 조심해요.", gazeHold = 3f, flinch = 1.2f } },
            { "ep03/critic", new Persona { dazzle = "조명 감독이라도 되시나? 치우시죠.", dazzleAgain = "연출이 과하군요.", beam = "…이 장면, 클로즈업인가요?",
                close = "인터뷰는 사양입니다.", stare = "관찰은 제 일인데요.", startle = "허, 등장 타이밍이 좋군요.", gazeHold = 4f, glare = true, flinch = 0.6f, stepsBack = false, smile = 0.6f } },
            { "ep03/victim", new Persona { dazzle = "영사기 불빛보다 더하네요. 치워 주세요.", dazzleAgain = "그만 좀 하세요.", beam = "…뭡니까?",
                close = "영사실 사람한테 무슨 볼일이세요?", stare = "…저 아세요?", startle = "어이쿠.", gazeHold = 2.5f } },
            // ---- 이현 (every episode): never flinches, never looks away
            { "*/stranger", new Persona { dazzle = "…빛이 없어도 보여요.", close = "…가까워요.", stare = "계속 보고 있었어요.", crouch = "…거기 아니에요.",
                gazeHold = 4.5f, glare = true, flinch = 0f, stepsBack = false, smile = 0.45f } },
        };

        static readonly Persona Plain = new Persona();
        Persona persona; string personaCase;

        Persona Me()
        {
            string c = CaseManager.I != null && CaseManager.I.Data != null ? CaseManager.I.Data.caseId : "";
            if (persona != null && personaCase == c) return persona;
            personaCase = c;
            if (!Personas.TryGetValue(c + "/" + npcId, out persona) && !Personas.TryGetValue("*/" + npcId, out persona)) persona = Plain;
            return persona;
        }

        bool IsCulprit => CaseManager.I != null && CaseManager.I.Data != null && CaseManager.I.Data.answer != null && CaseManager.I.Data.answer.culprit == npcId;

        // ------------------------------------------------------------ interaction broadcast
        static readonly List<NPCController> Listeners = new List<NPCController>();
        void OnEnable() { if (!Listeners.Contains(this)) Listeners.Add(this); }
        void OnDisable() { Listeners.Remove(this); ResetReactions(); }

        /// <summary>The player touched / opened something at <paramref name="point"/>: NPCs who can see it look over.</summary>
        public static void NotifyInteraction(Vector3 point)
        {
            foreach (var n in Listeners)
            {
                if (n == null || n.noLook || n.Walking || n.Talking || n.head == null || !n.gameObject.activeInHierarchy) continue;
                Vector3 to = point - n.head.position;
                if (to.magnitude > 7f || to.magnitude < 0.3f) continue;
                Vector3 flat = to; flat.y = 0;
                if (Vector3.Dot(n.transform.forward, flat.normalized) < -0.35f) continue;       // behind them
                if (Physics.Raycast(n.head.position, to.normalized, out var h, to.magnitude - 0.25f, ~0, QueryTriggerInteraction.Ignore)
                    && !h.collider.transform.IsChildOf(n.transform)) continue;                    // can't see it
                n.reactLookPoint = point; n.reactLookT = n.Still ? 5f : 3.2f;
                n.Seen("watch");
                if (n.IsCulprit) { n.tenseT = 2.2f; n.Note("watch", "근처의 물건을 만지자 잠깐 몸이 굳었다."); }      // the one with something to hide freezes for a beat
            }
        }

        // ------------------------------------------------------------ state
        public float Dazzle { get; private set; }
        /// <summary>Counts of each reaction this session (for the playtest and for tuning).</summary>
        public readonly Dictionary<string, int> ReactionLog = new Dictionary<string, int>();
        public float StareLevel => stareT;
        [System.NonSerialized] public string CrouchDiag = "";
        /// <summary>Moved off their spot by a reaction (half step back / turned away) and not yet settled back.</summary>
        public bool Displaced => displaced || shiftCo != null;
        public float Startled => startleW;

        float nextNotice, tooClose; bool noticed;
        int dazzleHits; float lastDazzleEnd = -99f; bool dazzleOn;
        float stareT, startleW, startleCool, attentionT, beamW, beamT, crouchT, tenseT, surpriseW, frownW, smileW, gazeAway, gazeSideSign = 1f;
        Vector3 reactLookPoint; float reactLookT;
        float avertYaw, avertPitch;
        bool displaced; Vector3 homePos; Quaternion homeRot; float calmT; Coroutine shiftCo;
        float lastFacedT = -99f, strangerTurnT;
        readonly Dictionary<string, float> lineCool = new Dictionary<string, float>();

        void Seen(string kind) { ReactionLog.TryGetValue(kind, out int c); ReactionLog[kind] = c + 1; }

        // ---- 관찰 메모: what the player could have noticed, written once per person and kind (soft clues, never verdicts)
        readonly HashSet<string> observed = new HashSet<string>();
        string MyName => CaseManager.I != null ? CaseManager.I.SpeakerName(npcId) : npcId;
        void Note(string kind, string text)
        {
            if (observed.Contains(kind) || GameUI.I == null) return;
            observed.Add(kind);
            GameUI.I.Observe($"{MyName} — {text}");
        }

        void ResetReactions()
        {
            Dazzle = 0; stareT = 0; startleW = 0; beamW = 0; reactLookT = 0; avertYaw = 0; avertPitch = 0; tenseT = 0;
            surpriseW = 0; frownW = 0; smileW = 0; gazeAway = 0; attentionT = 0;
            if (shiftCo != null) { StopCoroutine(shiftCo); shiftCo = null; }
            displaced = false;
        }

        void Say(string kind, string line, float cooldown, float dur = 2.6f)
        {
            if (string.IsNullOrEmpty(line) || GameUI.I == null) return;
            if (Talking || (DialogueRunner.I != null && DialogueRunner.I.Active)) return;
            if (lineCool.TryGetValue(kind, out float t) && Time.time < t) return;
            if (!GameUI.I.Murmur(CaseManager.I != null ? CaseManager.I.SpeakerName(npcId) : npcId, line, dur)) return;
            lineCool[kind] = Time.time + cooldown;
        }

        bool CanShift => !Walking && pose != NpcPose.Seated && pose != NpcPose.Lying && pose != NpcPose.Wipe && overridePose == null;

        void Remember()
        {
            if (displaced) return;
            displaced = true; homePos = transform.position; homeRot = transform.rotation;
        }

        /// <summary>Small body move (half step back, turn away) as a short eased slide; anchors stay untouched.</summary>
        void Shift(Vector3 dPos, float dYaw, float dur)
        {
            if (!CanShift) return;
            if (dPos.sqrMagnitude > 0.0001f)
            {
                Vector3 from = transform.position + Vector3.up * 0.9f;
                if (Physics.SphereCast(from, 0.22f, dPos.normalized, out var h, dPos.magnitude + 0.25f, ~0, QueryTriggerInteraction.Ignore)
                    && !h.collider.transform.IsChildOf(transform) && h.collider.GetComponentInParent<FirstPersonController>() == null)
                    dPos = Vector3.zero;                                   // wall / furniture behind: just lean
            }
            Remember();
            if (shiftCo != null) StopCoroutine(shiftCo);
            shiftCo = StartCoroutine(ShiftRoutine(transform.position + dPos, Quaternion.Euler(0, dYaw, 0) * transform.rotation, dur));
        }

        IEnumerator ShiftRoutine(Vector3 to, Quaternion rot, float dur)
        {
            Vector3 p0 = transform.position; Quaternion r0 = transform.rotation; float t = 0;
            while (t < dur)
            {
                t += Time.deltaTime; float k = Mathf.SmoothStep(0, 1, t / dur);
                transform.SetPositionAndRotation(Vector3.Lerp(p0, to, k), Quaternion.Slerp(r0, rot, k));
                yield return null;
            }
            shiftCo = null;
        }

        /// <summary>Line of sight from this NPC's eyes to a point (a counter, a wall or a door in between blocks it).</summary>
        bool CanSee(Vector3 p)
        {
            Vector3 from = head != null ? head.position : transform.position + Vector3.up * 1.6f;
            Vector3 to = p - from; float len = to.magnitude;
            if (len < 0.05f) return true;
            if (!Physics.Raycast(from, to / len, out var h, len - 0.15f, ~0, QueryTriggerInteraction.Ignore)) return true;
            return h.collider.transform.IsChildOf(transform) || h.collider.GetComponentInParent<FirstPersonController>() != null;
        }

        // ------------------------------------------------------------ per frame
        void React(Vector3[] target, float dt)
        {
            var pl = FirstPersonController.I;
            if (pl == null || pl.Cam == null || noLook || pose == NpcPose.Lying)
            {
                Dazzle = Mathf.MoveTowards(Dazzle, 0, dt * 2f);
                if (face != null) face.SetReactions(Dazzle, 0, 0, 0, 0, 0);
                return;
            }
            var me = Me();
            bool chatting = Talking || (DialogueRunner.I != null && DialogueRunner.I.Active);
            bool cutscene = (EP01Director.I != null && EP01Director.I.Busy) || (EP02Director.I != null && EP02Director.I.Busy) || (EP03Director.I != null && EP03Director.I.Busy);
            Transform cam = pl.Cam.transform;
            Vector3 toP = pl.transform.position - transform.position; toP.y = 0;
            float d = toP.magnitude;
            Vector3 dirP = d > 0.01f ? toP / d : transform.forward;
            float facing = Vector3.Dot(transform.forward, dirP);
            bool inFront = facing > 0.3f, behind = facing < -0.25f;
            Vector3 pv = pl.Velocity; pv.y = 0; float pSpeed = pv.magnitude;
            Vector3 headPos = head != null ? head.position : transform.position + Vector3.up * 1.6f;
            Vector3 camToHead = headPos - cam.position;
            float lookAng = Vector3.Angle(cam.forward, camToHead);
            bool playerSeesMe = lookAng < 40f;
            if (inFront || playerSeesMe && facing > -0.1f) lastFacedT = Time.time;

            reactLookT -= dt; tenseT -= dt; attentionT -= dt; startleCool -= dt;

            // ---- 1. personal space: nod on approach, lean back when crowded, then half a step back
            if (!Still && !Walking && !cutscene)
            {
                if (d < 2.4f && inFront)
                {
                    if (!noticed && Time.time > nextNotice && !Talking && gesture == null)
                    {
                        noticed = true; nextNotice = Time.time + 25f;
                        PlayGesture(npcId == "cleaner" || npcId == "parttime" ? "LookDown" : npcId == "guest" || npcId == "trucker" ? "LookBack" : "Nod", 1.3f);
                    }
                }
                else if (d > 3.5f) noticed = false;
                tooClose = d < 0.85f && inFront ? tooClose + dt : Mathf.Max(0, tooClose - dt * 2f);
                float lean = Mathf.Clamp01((tooClose - 0.6f) / 0.8f);
                if (lean > 0)
                {
                    target[TOR] += new Vector3(-7f, 0, 0) * lean; target[HED] += new Vector3(-5f, 0, 0) * lean;
                    frownW = Mathf.Max(frownW, lean * 0.5f);
                    if (tooClose > 2.4f)
                    {
                        Say("close", me.close, 18f);
                        if (me.stepsBack && shiftCo == null && Vector3.Distance(transform.position, displaced ? homePos : transform.position) < 0.5f)
                        { Shift(-dirP * 0.38f, 0f, 0.45f); Seen("stepback"); }
                    }
                }
            }
            else if (Still && d < 0.9f && inFront) Say("close", me.close, 30f, 2.2f);

            // ---- 2. flashlight in the eyes: shield + squint; again soon after → turn the shoulder / step away
            float dz = 0f;
            bool torchOn = pl.flashlight != null && pl.flashlight.enabled;
            if (torchOn && head != null && !chatting)
            {
                Vector3 toHead = head.position - pl.flashlight.transform.position;
                float dist = toHead.magnitude;
                float ang = Vector3.Angle(pl.flashlight.transform.forward, toHead);
                bool faceMe = Vector3.Dot(transform.forward, -toHead.normalized) > 0.1f;
                float cone = Mathf.Max(14f, pl.flashlight.spotAngle * 0.5f - 3f);
                if (dist < 5.5f && ang < cone && faceMe && CanSee(pl.flashlight.transform.position)) dz = 1f;   // no light through walls
                // beam on the body (not the face): glance down at yourself, then at the light
                else if (dist < 5.5f && faceMe && !Still)
                {
                    Vector3 chest = transform.position + Vector3.up * (pose == NpcPose.Seated ? 0.75f : 1.15f);
                    if (Vector3.Angle(pl.flashlight.transform.forward, chest - pl.flashlight.transform.position) < cone) beamT += dt; else beamT = 0;
                }
                else beamT = 0;
            }
            else beamT = 0;
            if (Still) dz = 0f;   // 이현 doesn't squint (see below)
            if (dz > 0 && !dazzleOn)
            {
                dazzleOn = true;
                dazzleHits = Time.time - lastDazzleEnd < 30f ? dazzleHits + 1 : 1;
                Seen("dazzle");
                if (dazzleHits >= 2 && CanShift && !cutscene)
                {
                    Seen("dazzle_again");
                    float side = Vector3.SignedAngle(transform.forward, dirP, Vector3.up) >= 0 ? -1f : 1f;
                    Shift(me.stepsBack ? -dirP * 0.3f : Vector3.zero, side * (me.stepsBack ? 30f : 42f), 0.5f);
                }
            }
            if (dz <= 0 && dazzleOn) { dazzleOn = false; lastDazzleEnd = Time.time; }
            Dazzle = Mathf.MoveTowards(Dazzle, dz, dt * (dz > 0 ? 4.5f : 1.4f));
            if (Dazzle > 0.01f && !Walking)
            {
                target[UAR] = Vector3.Lerp(target[UAR], new Vector3(-62, 0, -16), Dazzle);
                target[FAR] = Vector3.Lerp(target[FAR], new Vector3(-126, -34, 0), Dazzle);
                target[TOR] += new Vector3(-4f, 0, 0) * Dazzle;
                target[HED] += new Vector3(10f, 26f, -8f) * Dazzle;
                if (Dazzle > 0.85f) Say("dazzle", dazzleHits >= 2 && me.dazzleAgain != null ? me.dazzleAgain : me.dazzle, 9f, 2.8f);
            }
            beamW = Mathf.MoveTowards(beamW, beamT > 0.35f && beamT < 2.2f ? 1f : 0f, dt * 3f);
            if (beamW > 0.01f) { target[HED] += new Vector3(26f, 0, 0) * beamW; target[UAL] += new Vector3(-8f, 0, 4f) * beamW; }
            if (beamT > 1.0f && beamT - dt <= 1.0f) { Seen("beam"); Say("beam", me.beam, 40f); }

            // ---- 3. being stared at (crosshair on the face, close, standing still)
            bool stared = !chatting && !cutscene && !Walking && d < 3.4f && lookAng < 7f && facing > 0.2f && pSpeed < 0.6f && Dazzle < 0.3f && CanSee(cam.position);
            stareT = stared ? stareT + dt : Mathf.Max(0f, stareT - dt * 1.5f);
            float hold = IsCulprit && !Still ? me.gazeHold * 0.75f : me.gazeHold;   // the culprit breaks eye contact sooner
            float over = Mathf.Clamp01((stareT - hold) / 0.6f);
            if (stareT >= hold && stareT - dt < hold)
            {
                Seen("stare");
                if (Still) Note("stare", "끝까지 눈을 피하지 않았다. 눈도 깜빡이지 않는다.");
                else if (me.glare) Note("stare", "시선을 피하지 않고 마주 노려봤다.");
                else Note("stare", $"눈을 마주친 지 {hold:0.0}초 만에 시선을 피했다.");
                gazeSideSign = Random.value < 0.5f ? -1f : 1f;
                if (!me.glare && gesture == null) PlayGesture(npcId == "manager" || npcId == "victim" ? "Adjust" : npcId == "cleaner" || npcId == "parttime" ? "LookDown" : "HairRub", 1.6f);
            }
            if (stareT > hold + 1.3f) Say("stare", me.stare, 35f);
            if (me.glare) { frownW = Mathf.Max(frownW, over * (Still ? 0f : 0.8f)); smileW = Mathf.Max(smileW, over * me.smile); gazeAway = Mathf.MoveTowards(gazeAway, 0, dt * 3f); }
            else gazeAway = Mathf.MoveTowards(gazeAway, over, dt * 3.5f);
            avertYaw = Mathf.Lerp(avertYaw, gazeAway * 34f * gazeSideSign, 1f - Mathf.Exp(-dt * 6f));
            avertPitch = Mathf.Lerp(avertPitch, gazeAway * 14f, 1f - Mathf.Exp(-dt * 6f));

            // ---- 4. crept up on from behind: flinch, eyes wide, spin round to look
            if (!Still && me.flinch > 0f && !chatting && !cutscene && !Walking && behind && d < 1.15f && startleCool <= 0f && Time.time - lastFacedT > 2.5f)
            {
                startleCool = 25f; startleW = 1f; attentionT = 6f;
                Seen("startle");
                Note("startle", me.flinch >= 1f ? "등 뒤에서 다가가자 크게 놀랐다." : "등 뒤에서 다가가자 짧게 움찔했을 뿐이다.");
                float turn = Vector3.SignedAngle(transform.forward, dirP, Vector3.up);
                if (CanShift) Shift(me.stepsBack ? -dirP * 0.25f : Vector3.zero, turn * 0.75f, 0.35f);
                Say("startle", me.startle, 20f, 2.2f);
            }
            startleW = Mathf.MoveTowards(startleW, 0f, dt / 1.4f);
            if (startleW > 0.01f)
            {
                float s = Mathf.Sin(Mathf.Clamp01(startleW) * Mathf.PI * 0.5f) * me.flinch;
                target[TOR] += new Vector3(-9f, 0, 0) * s;
                target[UAL] += new Vector3(-16f, 0, 12f) * s; target[UAR] += new Vector3(-16f, 0, -12f) * s;   // shoulders jump
                target[FAL] += new Vector3(-30f, 0, 0) * s; target[FAR] += new Vector3(-30f, 0, 0) * s;
                surpriseW = Mathf.Max(surpriseW, Mathf.Clamp01(startleW * 1.4f));
            }

            // ---- 5. running nearby: everyone turns to look; the person in charge says something
            if (!Still && !cutscene && pSpeed > 3.0f && d < 7f) { attentionT = Mathf.Max(attentionT, 3f); frownW = Mathf.Max(frownW, 0.35f); if (d < 3.5f) { Seen("run"); Say("run", me.run, 40f); } }

            // ---- 6. crouching in front of them
            bool crouchNear = pl.Crouching && d < 2.2f && facing > 0.2f && !chatting && !cutscene && CanSee(cam.position);   // hidden behind a counter = not noticed
            crouchT = crouchNear ? crouchT + dt : 0f;
            if (pl.Crouching) CrouchDiag = $"d={d:0.00} facing={facing:0.00} see={CanSee(cam.position)} chat={chatting} cut={cutscene} t={crouchT:0.0}";
            if (crouchT > 1.6f && crouchT - dt <= 1.6f) { Seen("crouch"); attentionT = Mathf.Max(attentionT, 3f); if (gesture == null && !Still) PlayGesture("Tilt", 1.4f); Say("crouch", me.crouch, 40f); }

            // ---- 7. something touched nearby (NotifyInteraction): culprit tenses
            if (tenseT > 0f) { frownW = Mathf.Max(frownW, 0.55f); target[TOR] += new Vector3(-2f, 0, 0); }

            // ---- 8. 이현: never flinches; when you turn your back he turns to face you
            if (Still)
            {
                if (torchOn && head != null && Vector3.Angle(pl.flashlight.transform.forward, head.position - pl.flashlight.transform.position) < 15f && d < 6f)
                {
                    smileW = Mathf.Max(smileW, 0.6f);
                    Say("dazzle", me.dazzle, 45f, 2.6f);
                    Seen("dazzle");
                    Note("dazzle", "손전등을 정면으로 비춰도 눈을 감지 않았다.");
                }
                if (!chatting && !cutscene && !Walking && pose != NpcPose.Seated && d < 7f && lookAng > 75f && facing < 0.95f)
                {
                    strangerTurnT += dt;
                    if (strangerTurnT > 1.2f)
                    {
                        var want = Quaternion.LookRotation(dirP);
                        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 35f * dt);
                        if (facing > 0.9f) Seen("turned");
                    }
                }
                else strangerTurnT = 0f;
            }

            // ---- go back to where they were once things calm down
            bool calm = Dazzle < 0.05f && tooClose <= 0f && startleW <= 0.05f && d > 1.3f && !chatting;
            calmT = calm ? calmT + dt : 0f;
            if (displaced && calmT > 3.5f && shiftCo == null && CanShift)
            {
                displaced = false;
                shiftCo = StartCoroutine(ShiftRoutine(homePos, homeRot, 0.9f));
            }

            // ---- face
            surpriseW = Mathf.MoveTowards(surpriseW, 0f, dt * 1.2f);
            frownW = Mathf.MoveTowards(frownW, 0f, dt * 0.8f);
            smileW = Mathf.MoveTowards(smileW, me.smile > 0 && d < 4f && playerSeesMe ? me.smile * 0.4f : 0f, dt * 0.6f);
            if (face != null) face.SetReactions(Dazzle, surpriseW, frownW, smileW, gazeAway * gazeSideSign, gazeAway * 0.7f);
        }

        /// <summary>Called by Place(): a director moved this NPC, so the reaction offsets start fresh.</summary>
        void OnPlaced() { if (shiftCo != null) { StopCoroutine(shiftCo); shiftCo = null; } displaced = false; tooClose = 0; stareT = 0; }
    }

}
