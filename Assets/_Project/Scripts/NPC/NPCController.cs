using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LastVisitor
{
    public enum NpcPose { Idle, HandsClasped, ArmsCrossed, HandsInPockets, CoverMouth, Nervous, Wipe, Lying, Seated }

    /// <summary>
    /// NPC: talkable, waypoint walking, and a procedural joint animator. Each character is built from
    /// parts split at real joints (shoulder/elbow/hip/knee/neck/eyes), so poses, gestures, walking and
    /// blinking are driven here without an Animator. Every character has its own idle behaviour:
    ///   한서진: 꼿꼿, 손을 모은 자세, 시계 확인, 윤태오: 팔짱, 체중 이동, 머리 긁기, 두리번
    ///   박미정: 걸레질/불안한 손, 고개 숙임, 이현: 미동 없음, 기울인 고개, 느린 시선, 강도윤: 손가락질
    /// </summary>
    public partial class NPCController : MonoBehaviour, IInteractable
    {
        public static readonly Dictionary<string, NPCController> All = new Dictionary<string, NPCController>();
        public static NPCController Get(string id)
        {
            if (All.TryGetValue(id, out var n) && n != null) return n;
            n = World.Comp<NPCController>("npc_" + id);   // works for inactive NPCs too
            if (n != null) All[id] = n;
            return n;
        }

        public string npcId;
        public bool talkable = true;
        public NpcPose pose = NpcPose.Idle;
        public float walkSpeed = 1.3f;

        [Header("Joints")]
        public Transform body, torso, head, eyes;
        public Transform upperArmL, foreArmL, upperArmR, foreArmR, thighL, shinL, thighR, shinR;

        [Header("Imported rig (Rocketbox / any humanoid FBX)")]
        [Tooltip("Pose tables are applied as deltas in the character frame on top of the bind pose, so any skeleton works.")]
        public bool importedRig;
        public Transform handL, handR, footL, footR;
        public Quaternion[] bindChar = new Quaternion[10];   // bind rotation of each joint, in the character (body) frame
        public Quaternion[] restFix = new Quaternion[10];    // brings A-pose limbs to hanging straight down
        public FaceController face;
        Quaternion headCur = Quaternion.identity;

        public bool Walking { get; private set; }
        public bool Talking { get; set; }
        /// <summary>Optional override: point the head looks at.</summary>
        public Transform lookTarget;
        [NonSerialized] public bool noLook;      // ghosts in reconstructions ignore the player

        float phase, talkT, seed, blinkT, nextBlink, gestureT, nextGesture, stepAcc;
        string gesture; float gestureLen;
        Coroutine walkCo;
        Vector3 bodyBase;

        // joint order: uaL, faL, uaR, faR, thL, shL, thR, shR, torso, head
        const int UAL = 0, FAL = 1, UAR = 2, FAR = 3, THL = 4, SHL = 5, THR = 6, SHR = 7, TOR = 8, HED = 9;
        static readonly Vector3 N = new Vector3(float.NaN, 0, 0);   // "not specified"
        readonly Vector3[] cur = new Vector3[10];

        static Vector3[] P(Vector3? uaL = null, Vector3? faL = null, Vector3? uaR = null, Vector3? faR = null,
                           Vector3? torso = null, Vector3? head = null)
        {
            var a = new Vector3[10];
            for (int i = 0; i < 10; i++) a[i] = N;
            if (uaL.HasValue) a[UAL] = uaL.Value; if (faL.HasValue) a[FAL] = faL.Value;
            if (uaR.HasValue) a[UAR] = uaR.Value; if (faR.HasValue) a[FAR] = faR.Value;
            if (torso.HasValue) a[TOR] = torso.Value; if (head.HasValue) a[HED] = head.Value;
            return a;
        }

        // Same table as Tools/pose_preview.py (verified visually there)
        static readonly Dictionary<NpcPose, Vector3[]> Poses = new Dictionary<NpcPose, Vector3[]>
        {
            { NpcPose.Idle,           P(new Vector3(2, 0, 6), new Vector3(-8, 0, 0), new Vector3(2, 0, -6), new Vector3(-8, 0, 0)) },
            { NpcPose.HandsClasped,   P(new Vector3(-12, 0, 10), new Vector3(-62, 52, 0), new Vector3(-12, 0, -10), new Vector3(-62, -52, 0)) },
            { NpcPose.ArmsCrossed,    P(new Vector3(-22, 0, 14), new Vector3(-98, 72, 0), new Vector3(-26, 0, -14), new Vector3(-92, -72, 0)) },
            { NpcPose.HandsInPockets, P(new Vector3(6, 0, -9), new Vector3(-22, 0, 0), new Vector3(6, 0, 9), new Vector3(-22, 0, 0)) },
            { NpcPose.CoverMouth,     P(new Vector3(-42, 0, 16), new Vector3(-112, 34, 0), new Vector3(-12, 0, -10), new Vector3(-96, -48, 0), null, new Vector3(12, 0, 0)) },
            { NpcPose.Nervous,        P(new Vector3(-14, 0, 12), new Vector3(-82, 58, 0), new Vector3(-14, 0, -12), new Vector3(-82, -58, 0), null, new Vector3(14, 0, 0)) },
            { NpcPose.Wipe,           P(new Vector3(2, 0, 6), new Vector3(-10, 0, 0), new Vector3(-48, 0, -8), new Vector3(-58, 0, 0)) },
            { NpcPose.Seated,         Seat() },
        };

        static Vector3[] Seat()
        {
            var a = P(new Vector3(-20, 0, 8), new Vector3(-70, 30, 0), new Vector3(-20, 0, -8), new Vector3(-70, -30, 0));
            a[THL] = new Vector3(-86, 0, 6); a[THR] = new Vector3(-86, 0, -6); a[SHL] = new Vector3(88, 0, 0); a[SHR] = new Vector3(88, 0, 0);
            return a;
        }

        static readonly Dictionary<string, Vector3[]> Gestures = new Dictionary<string, Vector3[]>
        {
            { "CheckWatch", P(new Vector3(-34, 0, 22), new Vector3(-100, 62, 0), null, null, null, new Vector3(22, -18, 0)) },
            { "Nod",        P(null, null, null, null, null, new Vector3(14, 0, 0)) },
            { "HairRub",    P(null, null, new Vector3(-150, 0, -24), new Vector3(-70, 0, 0), null, new Vector3(8, 10, 0)) },
            { "LookAround", P(null, null, null, null, null, new Vector3(-4, 55, 0)) },
            { "LookBack",   P(null, null, null, null, null, new Vector3(-4, -60, 0)) },
            { "LookDown",   P(null, null, null, null, null, new Vector3(26, 0, 0)) },
            { "Point",      P(null, null, new Vector3(-72, 0, -6), new Vector3(-8, 0, 0)) },
            { "Explain",    P(null, null, new Vector3(-30, 0, -10), new Vector3(-55, -25, 0)) },
            { "Shrug",      P(new Vector3(-10, 0, -18), new Vector3(-70, -30, 0), new Vector3(-10, 0, 18), new Vector3(-70, 30, 0), null, new Vector3(0, 0, 8)) },
            { "Adjust",     P(null, null, new Vector3(-118, 0, -12), new Vector3(-112, -10, 0), null, new Vector3(-6, 0, 0)) },
            { "Tilt",       P(null, null, null, null, null, new Vector3(4, 0, 16)) },
        };

        void Awake()
        {
            if (!string.IsNullOrEmpty(npcId)) All[npcId] = this;
            seed = UnityEngine.Random.value * 10f;
            nextBlink = UnityEngine.Random.Range(1f, 4f);
            nextGesture = UnityEngine.Random.Range(4f, 9f);
            if (body != null) bodyBase = body.localPosition;
        }

        void OnDestroy() { if (All.TryGetValue(npcId, out var n) && n == this) All.Remove(npcId); }

        // ------------------------------------------------------------ interactable
        public string Prompt
        {
            get
            {
                var d = CaseManager.I != null ? CaseManager.I.Npc(npcId) : null;
                return (d != null ? d.name : npcId) + "에게 말 걸기";
            }
        }

        public bool CanInteract => talkable && !Walking && gameObject.activeInHierarchy;

        public void Interact()
        {
            if (DialogueRunner.I != null) DialogueRunner.I.StartConversation(this);
        }

        // ------------------------------------------------------------ placement
        public void Place(Transform anchor)
        {
            if (anchor == null) return;
            StopWalk();
            gameObject.SetActive(true);
            OnPlaced();
            transform.SetPositionAndRotation(anchor.position, Quaternion.Euler(0, anchor.eulerAngles.y, 0));
        }

        public void Hide() { StopWalk(); gameObject.SetActive(false); }

        public void FaceTowards(Vector3 p)
        {
            var d = p - transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d);
        }

        public void StopWalk()
        {
            if (walkCo != null) StopCoroutine(walkCo);
            walkCo = null; Walking = false;
        }

        public Coroutine WalkPath(IList<Transform> points, Action onArrive = null, bool faceLast = true)
        {
            StopWalk();
            OnPlaced();
            gameObject.SetActive(true);
            walkCo = StartCoroutine(WalkRoutine(points, onArrive, faceLast));
            return walkCo;
        }

        IEnumerator WalkRoutine(IList<Transform> pts, Action onArrive, bool faceLast)
        {
            Walking = true;
            for (int i = 0; i < pts.Count; i++)
            {
                if (pts[i] == null) continue;
                Vector3 target = pts[i].position;
                while (true)
                {
                    Vector3 d = target - transform.position; d.y = 0;
                    if (d.magnitude < 0.05f) break;
                    var want = Quaternion.LookRotation(d);
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 300f * Time.deltaTime);
                    float step = Mathf.Min(walkSpeed * Time.deltaTime, d.magnitude);
                    transform.position += d.normalized * step;
                    var p = transform.position; p.y = Mathf.MoveTowards(p.y, target.y, 2f * Time.deltaTime); transform.position = p;
                    stepAcc += step;
                    if (stepAcc > 0.62f) { stepAcc = 0; AudioManager.PlayAt("sfx_footstep_" + UnityEngine.Random.Range(1, 5), transform.position, 0.25f, 9f); }
                    yield return null;
                }
            }
            if (faceLast && pts.Count > 0 && pts[pts.Count - 1] != null)
            {
                var want = Quaternion.Euler(0, pts[pts.Count - 1].eulerAngles.y, 0);
                float t = 0;
                while (t < 0.4f) { t += Time.deltaTime; transform.rotation = Quaternion.Slerp(transform.rotation, want, t / 0.4f); yield return null; }
            }
            Walking = false; walkCo = null;
            onArrive?.Invoke();
        }

        /// <summary>Play a named gesture now (e.g. "Point" during the argument).</summary>
        public void PlayGesture(string g, float len = 1.6f)
        {
            if (!Gestures.ContainsKey(g)) return;
            gesture = g; gestureLen = len; gestureT = 0;
        }

        // ------------------------------------------------------------ personality
        string[] IdleGestures()
        {
            switch (npcId)
            {
                case "manager": return new[] { "CheckWatch", "Nod", "LookAround" };
                case "guest": return new[] { "HairRub", "LookAround", "LookBack", "Shrug" };
                case "cleaner": return new[] { "LookDown", "LookAround", "LookDown" };
                case "victim": return new[] { "Adjust", "LookAround" };
                case "stranger": return new[] { "Tilt" };
                case "owner": return new[] { "Nod", "LookDown", "LookAround", "CheckWatch" };
                case "parttime": return new[] { "HairRub", "LookDown", "LookBack" };
                case "trucker": return new[] { "Shrug", "LookAround", "Adjust" };
                default: return new[] { "LookAround" };
            }
        }

        bool Still => npcId == "stranger";

        // ------------------------------------------------------------ animation
        // ---- scripted driving (first-person arms): pose supplied from outside, no idle behaviour, no head look
        [NonSerialized] public Vector3[] overridePose;
        public Action afterJoints;

        void LateUpdate()
        {
            if (pose == NpcPose.Lying) return;
            float dt = Time.deltaTime, time = Time.time + seed;
            if (overridePose != null)
            {
                float kk = 1f - Mathf.Exp(-dt * 12f);
                for (int i = 0; i < 9; i++) cur[i] = Vector3.Lerp(cur[i], overridePose[i], kk);
                if (body != null) body.localRotation = Quaternion.identity;
                ApplyJoints(cur, Quaternion.identity);
                afterJoints?.Invoke();
                return;
            }

            // ---- base pose
            var basePose = Poses.TryGetValue(pose, out var bp) ? bp : Poses[NpcPose.Idle];
            var target = new Vector3[10];
            var idle = Poses[NpcPose.Idle];
            for (int i = 0; i < 10; i++)
                target[i] = !float.IsNaN(basePose[i].x) ? basePose[i] : (!float.IsNaN(idle[i].x) ? idle[i] : Vector3.zero);

            // ---- gestures (idle or while talking)
            if (!Walking)
            {
                nextGesture -= dt;
                if (gesture == null && nextGesture <= 0)
                {
                    var list = Talking ? new[] { "Explain", "Nod", "Shrug" } : IdleGestures();
                    if (npcId == "stranger") list = new[] { "Tilt" };
                    if (pose == NpcPose.CoverMouth || pose == NpcPose.Wipe) list = new[] { "LookDown", "LookAround" };
                    PlayGesture(list[UnityEngine.Random.Range(0, list.Length)], UnityEngine.Random.Range(1.4f, 2.4f));
                    nextGesture = Talking ? UnityEngine.Random.Range(2.5f, 5f) : UnityEngine.Random.Range(6f, 13f);
                }
            }
            float gw = 0;
            if (gesture != null)
            {
                gestureT += dt;
                float a = Mathf.Clamp01(gestureT / 0.35f), b = Mathf.Clamp01((gestureLen - gestureT) / 0.35f);
                gw = Mathf.SmoothStep(0, 1, Mathf.Min(a, b));
                var g = Gestures[gesture];
                for (int i = 0; i < 10; i++)
                    if (!float.IsNaN(g[i].x)) target[i] = Vector3.Lerp(target[i], g[i], gw);
                if (gestureT >= gestureLen) gesture = null;
            }

            // ---- procedural layers
            if (pose == NpcPose.Wipe && !Walking)
            {
                float w = Mathf.Sin(time * 3.2f);
                target[UAR] += new Vector3(w * 6f, 0, w * 14f);
                target[FAR] += new Vector3(0, w * 18f, 0);
                target[HED] += new Vector3(18, 0, 0);
            }
            if (pose == NpcPose.Nervous && !Walking)
            {
                float w = Mathf.Sin(time * 5f) * 6f;
                target[FAL] += new Vector3(w, 0, 0); target[FAR] -= new Vector3(w, 0, 0);
            }
            if (npcId == "guest" && !Walking && pose != NpcPose.Lying)
            {
                float sway = Mathf.Sin(time * 0.7f);
                target[TOR] += new Vector3(4f, 0, sway * 2.5f);         // slouch + weight shifting
                target[THL] += new Vector3(0, 0, Mathf.Max(0, sway) * 3f);
                target[SHL] += new Vector3(Mathf.Max(0, sway) * 6f, 0, 0);
            }
            if (npcId == "cleaner") target[TOR] += new Vector3(5f, 0, 0);   // slight hunch
            if (Still) target[HED] += new Vector3(4, 0, 12);                 // unnervingly tilted head

            // ---- POV reactions to what the player does (see NPCReactions.cs)
            React(target, dt);

            // ---- walking
            float swing = 0;
            if (Walking) { phase += dt * walkSpeed * 5.4f; swing = Mathf.Sin(phase); }
            else phase = Mathf.MoveTowards(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, dt * 4f);
            if (Walking)
            {
                float leg = swing * 26f;
                target[THL] = new Vector3(-leg, 0, 0); target[THR] = new Vector3(leg, 0, 0);
                target[SHL] = new Vector3(Mathf.Max(0, swing) * 34f + 4f, 0, 0);
                target[SHR] = new Vector3(Mathf.Max(0, -swing) * 34f + 4f, 0, 0);
                if (pose != NpcPose.ArmsCrossed && pose != NpcPose.HandsInPockets && pose != NpcPose.HandsClasped)
                {
                    target[UAL] = new Vector3(leg * 0.65f, 0, 6); target[UAR] = new Vector3(-leg * 0.65f, 0, -6);
                    target[FAL] = new Vector3(-14 - Mathf.Max(0, swing) * 12f, 0, 0); target[FAR] = new Vector3(-14 - Mathf.Max(0, -swing) * 12f, 0, 0);
                }
            }

            // ---- apply (smoothed)
            float k = 1f - Mathf.Exp(-dt * 10f);
            for (int i = 0; i < 9; i++) cur[i] = Vector3.Lerp(cur[i], target[i], k);
            if (body != null)
            {
                float breathe = Still ? 0f : Mathf.Sin(time * 1.6f) * 0.004f;
                float bob = Walking ? Mathf.Abs(Mathf.Cos(phase)) * 0.025f : 0f;
                float seat = pose == NpcPose.Seated ? -0.44f : 0f;
                body.localPosition = bodyBase + new Vector3(0, breathe + bob + seat, 0);
                body.localRotation = Quaternion.Slerp(body.localRotation, Quaternion.Euler(cur[TOR]), k);
            }

            // ---- head: look at player/target, add gesture offset, nod while talking
            Quaternion want = Quaternion.Euler(target[HED]);
            if (head != null)
            {
                Vector3? tp = lookTarget != null ? lookTarget.position : (Vector3?)null;
                if (tp == null && reactLookT > 0f) tp = reactLookPoint;
                var player = FirstPersonController.I;
                if (tp == null && !noLook && player != null && player.Cam != null)
                {
                    float dist = Vector3.Distance(player.transform.position, transform.position);
                    if (dist < (Still ? 9f : attentionT > 0f ? 9f : 4.5f) || Talking) tp = player.Cam.transform.position;
                }
                if (tp.HasValue && !Walking && gw < 0.5f)
                {
                    Vector3 local = transform.InverseTransformPoint(tp.Value) - transform.InverseTransformPoint(head.position);
                    float rawYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
                    if (Mathf.Abs(rawYaw) < 120f)
                    {
                        float yawA = Mathf.Clamp(rawYaw + avertYaw, -70f, 70f);
                        float pitchA = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg + avertPitch, -30f, 32f);
                        want = Quaternion.Euler(pitchA + target[HED].x * 0.3f + Dazzle * 10f, yawA + Dazzle * 30f * (rawYaw >= 0 ? -1f : 1f), target[HED].z);
                    }
                }
                if (Talking) { talkT += dt; want = Quaternion.Euler(Mathf.Sin(talkT * 7f) * 2.5f, 0, 0) * want; }
                headCur = Quaternion.Slerp(headCur, want, dt * (Still ? 1.2f : startleW > 0.2f ? 14f : 5f));
            }
            ApplyJoints(cur, headCur);
            if (face != null) { face.SetTalk(Talking ? 1f : 0f); }

            // ---- blink (real eyelids via the "blink" blend shape on skinned characters, eye squash otherwise)
            if (eyes != null)
            {
                nextBlink -= dt;
                if (nextBlink <= 0) { blinkT = 0.16f; nextBlink = Still ? UnityEngine.Random.Range(9f, 16f) : UnityEngine.Random.Range(2f, 5.5f); }
                float closed = 0f;
                if (blinkT > 0) { blinkT -= dt; closed = Mathf.Sin(Mathf.Clamp01(1f - blinkT / 0.16f) * Mathf.PI); }
                if (face != null) { face.SetBlink(eyesShut ? 1f : closed); goto blinkDone; }
                if (skin == null && !skinChecked) { skin = GetComponentInChildren<SkinnedMeshRenderer>(); skinChecked = true; if (skin != null && skin.sharedMesh != null) blinkShape = skin.sharedMesh.GetBlendShapeIndex("blink"); }
                if (skin != null && blinkShape >= 0) skin.SetBlendShapeWeight(blinkShape, Mathf.Max(closed * 100f, eyesShut ? 100f : 0f));
                else eyes.localScale = new Vector3(1, closed > 0.3f ? 0.12f : 1f, 1);
                blinkDone:;
            }
            else if (face != null)
            {
                nextBlink -= dt;
                if (nextBlink <= 0) { blinkT = 0.16f; nextBlink = Still ? UnityEngine.Random.Range(9f, 16f) : UnityEngine.Random.Range(2f, 5.5f); }
                float closed = 0f;
                if (blinkT > 0) { blinkT -= dt; closed = Mathf.Sin(Mathf.Clamp01(1f - blinkT / 0.16f) * Mathf.PI); }
                face.SetBlink(eyesShut ? 1f : closed);
            }
        }

        // ------------------------------------------------------------ joint application
        Transform Joint(int i)
        {
            switch (i)
            {
                case UAL: return upperArmL; case FAL: return foreArmL; case UAR: return upperArmR; case FAR: return foreArmR;
                case THL: return thighL; case SHL: return shinL; case THR: return thighR; case SHR: return shinR;
                case TOR: return torso; default: return head;
            }
        }
        static int Parent(int i)
        {
            switch (i) { case FAL: return UAL; case FAR: return UAR; case SHL: return THL; case SHR: return THR; case UAL: case UAR: case HED: return TOR; default: return -1; }
        }
        static readonly int[] Order = { TOR, UAL, FAL, UAR, FAR, THL, SHL, THR, SHR, HED };

        /// <summary>
        /// Apply joint angles. Procedural rig: the angles are local Euler rotations (joint axes = character axes).
        /// Imported rig: the same angles are applied as rotations in the character frame on top of the bind pose,
        /// composed down the logical chain (shoulder → elbow), after a rest fix that hangs the limbs straight.
        /// </summary>
        void ApplyJoints(Vector3[] angles, Quaternion headWant)
        {
            if (!importedRig)
            {
                Set(upperArmL, angles[UAL]); Set(foreArmL, angles[FAL]); Set(upperArmR, angles[UAR]); Set(foreArmR, angles[FAR]);
                Set(thighL, angles[THL]); Set(shinL, angles[SHL]); Set(thighR, angles[THR]); Set(shinR, angles[SHR]);
                Set(torso, Vector3.zero);
                if (head != null) head.localRotation = headWant;
                return;
            }
            Quaternion C = body != null ? body.rotation : transform.rotation;
            var D = new Quaternion[10];
            foreach (int j in Order)
            {
                int p = Parent(j);
                Quaternion dp = p >= 0 ? D[p] : Quaternion.identity;
                Quaternion own = j == TOR ? Quaternion.identity : j == HED ? headWant : Quaternion.Euler(angles[j]);
                D[j] = dp * own * restFix[j];   // pose in the parent's frame, applied to the rest-fixed (hanging) limb
                var t = Joint(j);
                if (t != null) t.rotation = C * D[j] * bindChar[j];
            }
        }

        /// <summary>Editor/build helper: pose the character immediately (no smoothing).</summary>
        public void ApplyPoseImmediate(NpcPose p)
        {
            var basePose = Poses.TryGetValue(p, out var bp) ? bp : Poses[NpcPose.Idle];
            var idle = Poses[NpcPose.Idle];
            for (int i = 0; i < 10; i++) cur[i] = !float.IsNaN(basePose[i].x) ? basePose[i] : (!float.IsNaN(idle[i].x) ? idle[i] : Vector3.zero);
            if (body != null) body.localRotation = Quaternion.Euler(cur[TOR]);
            headCur = Quaternion.Euler(cur[HED]);
            ApplyJoints(cur, headCur);
        }

        /// <summary>
        /// Capture the bind pose of an imported rig (call once after the model is instantiated, in its import pose).
        /// restFix hangs arms/legs straight down so the pose tables (made for a hanging rig) apply unchanged.
        /// </summary>
        public void CaptureBind()
        {
            importedRig = true;
            Quaternion C = body != null ? body.rotation : transform.rotation;
            Quaternion ci = Quaternion.Inverse(C);
            bindChar = new Quaternion[10]; restFix = new Quaternion[10];
            var Drest = new Quaternion[10];
            foreach (int j in Order)
            {
                var t = Joint(j);
                bindChar[j] = t != null ? ci * t.rotation : Quaternion.identity;
                Transform child = null;
                switch (j)
                {
                    case UAL: child = foreArmL; break; case UAR: child = foreArmR; break;
                    case FAL: child = handL; break; case FAR: child = handR; break;
                    case THL: child = shinL; break; case THR: child = shinR; break;
                    case SHL: child = footL; break; case SHR: child = footR; break;
                }
                int p = Parent(j);
                Quaternion dp = p >= 0 ? Drest[p] : Quaternion.identity;
                if (t != null && child != null)
                {
                    Vector3 dir0 = (ci * (child.position - t.position)).normalized;
                    Vector3 want = Quaternion.Inverse(dp) * Vector3.down;
                    restFix[j] = Quaternion.FromToRotation(dir0, want);
                }
                else restFix[j] = Quaternion.identity;
                Drest[j] = dp * restFix[j];
            }
        }

        SkinnedMeshRenderer skin; bool skinChecked; int blinkShape = -1; bool eyesShut;

        static void Set(Transform t, Vector3 e) { if (t != null) t.localRotation = Quaternion.Euler(e); }

        /// <summary>Lay the body on the floor (victim). Root is rotated; limbs splayed.</summary>
        public void ApplyLying()
        {
            pose = NpcPose.Lying;
            if (body != null) { body.localRotation = Quaternion.Euler(-90, 0, 0); body.localPosition = new Vector3(0, 0.13f, 0); }
            var a = new Vector3[10];
            a[UAL] = new Vector3(-160, 0, -25); a[FAL] = new Vector3(-20, 0, 0);
            a[UAR] = new Vector3(-25, 0, 40); a[FAR] = new Vector3(-35, 0, 0);
            a[THL] = new Vector3(0, 0, -8); a[SHL] = new Vector3(10, 0, 0);
            a[THR] = new Vector3(-12, 0, 10); a[SHR] = new Vector3(25, 0, 0);
            ApplyJoints(a, Quaternion.Euler(10, 70, 0));
            eyesShut = true;
            if (face != null) { face.eyesShut = true; face.Init(); face.SetBlink(1f); }
        }
    }
}
