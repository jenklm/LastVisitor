using System;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// First-person arms: the player's own Rocketbox body (only the arms are opaque) hangs under the camera.
    /// Drives the arm poses through the character's NPCController (override pose), adds a two-bone IK reach
    /// (door handles, items, buttons, the bell) and a hand-held torch when the flashlight is on.
    /// </summary>
    public class PlayerArms : MonoBehaviour
    {
        public static PlayerArms I { get; private set; }

        public NPCController rig;
        public Transform torch;            // visible flashlight body (child of this object; placed in the left hand)
        public Light spot;                 // the gameplay spotlight (moved to the torch head)
        public Transform cam;

        // ---- reach
        Vector3 reachTarget; float reachT = -1f, reachHold; Action onContact; bool contacted;
        public bool Busy => reachT >= 0f;
        public float TorchW => torchW;
        public string DebugState()
        {
            if (rig == null || cam == null) return "no rig";
            Vector3 L(Transform t) => t != null ? cam.InverseTransformPoint(t.position) : Vector3.zero;
            return $"torchW={torchW:0.00} handL={L(rig.handL)} foreL={L(rig.foreArmL)} upperL={L(rig.upperArmL)} handR={L(rig.handR)} torch={(torch != null ? L(torch) : Vector3.zero)} active={(torch != null && torch.gameObject.activeSelf)}";
        }
        public static float Scale => GameUI.Speed > 1f ? 1f / GameUI.Speed : 1f;

        // ---- flashlight
        float torchW;                      // 0 = arm down, 1 = torch raised
        Vector3 spotBase; Quaternion spotBaseRot;

        readonly Vector3[] pose = new Vector3[10];
        const int UAL = 0, FAL = 1, UAR = 2, FAR = 3, THL = 4, SHL = 5, THR = 6, SHR = 7, TOR = 8, HED = 9;   // same order as NPCController

        // arm poses (character frame, hanging rig): x = raise forward (negative), y = forearm turn, z = out to the side
        static readonly Vector3 IdleUA_L = new Vector3(-4f, 0, 9f), IdleFA_L = new Vector3(-16f, 0, 0);
        static readonly Vector3 IdleUA_R = new Vector3(-4f, 0, -9f), IdleFA_R = new Vector3(-16f, 0, 0);
        static readonly Vector3 TorchUA_L = new Vector3(-86f, 0, 6f), TorchFA_L = new Vector3(-28f, 30f, 0);
        public bool palmFlip = true;
        Transform fingerR, thumbR; Vector3 lFing, lNorm;   // hand-space finger direction / back-of-hand normal
        static readonly Vector3 ReachUA_R = new Vector3(-74f, 0, -12f), ReachFA_R = new Vector3(-22f, 0, 0);

        void Awake()
        {
            I = this;
            if (cam == null && FirstPersonController.I != null) cam = FirstPersonController.I.Cam.transform;
            if (spot != null) { spotBase = spot.transform.localPosition; spotBaseRot = spot.transform.localRotation; }
        }

        void Start()
        {
            if (rig != null) { rig.overridePose = pose; rig.afterJoints = AfterJoints; }
            if (rig != null && rig.handR != null)
            {
                foreach (var t in rig.handR.GetComponentsInChildren<Transform>())
                {
                    if (t.name.EndsWith("R Finger1")) fingerR = t;
                    else if (t.name.EndsWith("R Finger0")) thumbR = t;
                }
                if (fingerR != null && thumbR != null)
                {
                    lFing = rig.handR.InverseTransformDirection((fingerR.position - rig.handR.position).normalized);
                    var lThumb = rig.handR.InverseTransformDirection((thumbR.position - rig.handR.position).normalized);
                    lNorm = Vector3.Cross(lFing, lThumb).normalized;
                }
            }
            for (int i = 0; i < 10; i++) pose[i] = Vector3.zero;
            if (torch != null) torch.gameObject.SetActive(false);
        }

        /// <summary>Reach out with the right hand to a world point; onContact fires when the hand arrives.</summary>
        public void Reach(Vector3 worldPoint, Action contact, float hold = 0.18f)
        {
            if (cam != null)
            {
                // keep the target within arm's length of the shoulder
                Vector3 sh = cam.position + cam.right * 0.2f - cam.up * 0.2f;
                Vector3 d = worldPoint - sh;
                if (d.magnitude > 0.78f) worldPoint = sh + d.normalized * 0.78f;
            }
            reachTarget = worldPoint; onContact = contact; reachT = 0f; reachHold = hold; contacted = false;
            AudioManager.Play2D("sfx_cloth", 0.25f);
        }

        void Update()
        {
            var fpc = FirstPersonController.I;
            bool light = fpc != null && fpc.flashlight != null && fpc.flashlight.enabled;
            torchW = Mathf.MoveTowards(torchW, light ? 1f : 0f, Time.deltaTime * 3.2f);
            if (torch != null && torch.gameObject.activeSelf != (torchW > 0.02f)) torch.gameObject.SetActive(torchW > 0.02f);

            float walk = fpc != null ? Mathf.Clamp01(new Vector2(fpc.Velocity.x, fpc.Velocity.z).magnitude / 2.2f) : 0f;
            float sway = Mathf.Sin(Time.time * 6.5f) * 4f * walk;
            float breathe = Mathf.Sin(Time.time * 1.7f) * 1.2f;

            // left arm: hanging ↔ torch
            pose[UAL] = Vector3.Lerp(IdleUA_L + new Vector3(sway, 0, 0), TorchUA_L + new Vector3(breathe * 0.5f + sway * 0.3f, 0, 0), Mathf.SmoothStep(0, 1, torchW));
            pose[FAL] = Vector3.Lerp(IdleFA_L, TorchFA_L, Mathf.SmoothStep(0, 1, torchW));
            // right arm: hanging ↔ raised for the reach (IK finishes it after the joints are applied)
            float rw = ReachWeight();
            pose[UAR] = Vector3.Lerp(IdleUA_R + new Vector3(-sway, 0, 0), ReachUA_R, rw);
            pose[FAR] = Vector3.Lerp(IdleFA_R, ReachFA_R, rw);
            pose[TOR] = Vector3.zero; pose[HED] = Vector3.zero;

            if (reachT >= 0f)
            {
                reachT += Time.deltaTime;
                float tIn = 0.34f * Scale, tHold = reachHold * Scale, tOut = 0.42f * Scale;
                if (!contacted && reachT >= tIn)
                {
                    contacted = true;
                    var cb = onContact; onContact = null; cb?.Invoke();
                }
                if (reachT >= tIn + tHold + tOut) reachT = -1f;
            }
        }

        float ReachWeight()
        {
            if (reachT < 0f) return 0f;
            float tIn = 0.34f * Scale, tHold = reachHold * Scale, tOut = 0.42f * Scale;
            if (reachT < tIn) return Mathf.SmoothStep(0, 1, reachT / tIn);
            if (reachT < tIn + tHold) return 1f;
            return Mathf.SmoothStep(1, 0, (reachT - tIn - tHold) / tOut);
        }

        void AfterJoints()
        {
            if (rig == null) return;
            // ---- reach IK (right arm) blended over the posed arm
            float w = ReachWeight();
            if (w > 0.001f && rig.upperArmR != null && rig.foreArmR != null && rig.handR != null)
            {
                var q0u = rig.upperArmR.rotation; var q0f = rig.foreArmR.rotation;
                Vector3 pole = rig.upperArmR.position + Vector3.down * 0.6f + (cam != null ? cam.right : Vector3.right) * 0.5f;
                TwoBoneIK(rig.upperArmR, rig.foreArmR, rig.handR, reachTarget, pole);
                rig.upperArmR.rotation = Quaternion.Slerp(q0u, rig.upperArmR.rotation, w);
                rig.foreArmR.rotation = Quaternion.Slerp(q0f, rig.foreArmR.rotation, w);
                // palm down, fingers toward the thing being touched
                if (fingerR != null && thumbR != null && lNorm.sqrMagnitude > 0.5f)
                {
                    Vector3 df = (reachTarget - rig.handR.position); df.y *= 0.4f;
                    if (df.sqrMagnitude < 1e-4f) df = cam != null ? cam.forward : Vector3.forward;
                    Vector3 dn = (cam != null ? cam.up : Vector3.up) * (palmFlip ? -1f : 1f);
                    var wantHand = Quaternion.LookRotation(df.normalized, dn) * Quaternion.Inverse(Quaternion.LookRotation(lFing, lNorm));
                    rig.handR.rotation = Quaternion.Slerp(rig.handR.rotation, wantHand, w);
                }
            }
            // ---- torch in the left hand, beam along the forearm
            if (torch != null && torchW > 0.02f && rig.handL != null && rig.foreArmL != null)
            {
                Vector3 dir = (rig.handL.position - rig.foreArmL.position).normalized;
                Vector3 up = cam != null ? cam.up : Vector3.up;
                Vector3 aim = cam != null ? Vector3.Slerp(dir, cam.forward, 0.65f).normalized : dir;
                torch.position = rig.handL.position + aim * 0.05f;
                torch.rotation = Quaternion.LookRotation(aim, up);
            }
        }

        /// <summary>Analytic two-bone IK in world space (no assumptions about the bones' local axes).</summary>
        public static void TwoBoneIK(Transform upper, Transform fore, Transform hand, Vector3 target, Vector3 pole)
        {
            Vector3 S = upper.position, E = fore.position, W = hand.position;
            float a = (E - S).magnitude, b = (W - E).magnitude;
            if (a < 1e-4f || b < 1e-4f) return;
            float d = Mathf.Clamp((target - S).magnitude, 0.02f, a + b - 0.005f);
            // elbow angle from the law of cosines
            float wantE = Mathf.Acos(Mathf.Clamp((a * a + b * b - d * d) / (2f * a * b), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 v1 = (S - E).normalized, v2 = (W - E).normalized;
            float curE = Vector3.Angle(v1, v2);
            Vector3 axis = Vector3.Cross(v1, v2);
            if (axis.sqrMagnitude < 1e-6f) axis = Vector3.Cross(v1, pole - E);
            axis.Normalize();
            fore.rotation = Quaternion.AngleAxis(wantE - curE, axis) * fore.rotation;
            // swing the whole arm so the hand lands on the target
            W = hand.position;
            upper.rotation = Quaternion.FromToRotation(W - S, target - S) * upper.rotation;
            // roll about the shoulder→target axis so the elbow points at the pole
            E = fore.position;
            Vector3 ax = (target - S).normalized;
            Vector3 pe = Vector3.ProjectOnPlane(E - S, ax), pp = Vector3.ProjectOnPlane(pole - S, ax);
            if (pe.sqrMagnitude > 1e-6f && pp.sqrMagnitude > 1e-6f)
                upper.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(pe, pp, ax), ax) * upper.rotation;
        }
    }
}
