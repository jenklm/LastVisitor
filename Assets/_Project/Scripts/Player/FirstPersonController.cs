using UnityEngine;

namespace LastVisitor
{
    /// <summary>First-person movement + look + head bob + footsteps + flashlight.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public static FirstPersonController I { get; private set; }

        public Transform cameraRoot;
        public Light flashlight;
        public float walkSpeed = 2.2f;
        public float runSpeed = 3.8f;
        public float eyeHeight = 1.62f;
        public float gravity = 18f;

        CharacterController cc;
        float pitch, yaw, vy, bob, stepTimer;
        float standHeight, standCenterY, crouchK;
        /// <summary>Held Ctrl / C. NPCs notice someone crouching in front of them.</summary>
        public bool Crouching { get; private set; }
        /// <summary>Scripted crouch (playtest / cutscenes), OR-ed with the key.</summary>
        [System.NonSerialized] public bool ForceCrouch;
        public bool Frozen { get; set; }

        public bool OnSecondFloor => transform.position.y > 5f;
        public Camera Cam { get; private set; }

        void Awake()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            if (cameraRoot == null) cameraRoot = GetComponentInChildren<Camera>().transform;
            Cam = cameraRoot.GetComponent<Camera>();
            yaw = transform.eulerAngles.y;
            standHeight = cc.height; standCenterY = cc.center.y;
        }

        public void Teleport(Vector3 pos, float yawDeg)
        {
            cc.enabled = false;
            transform.position = pos;
            yaw = yawDeg; pitch = 0;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cameraRoot.localRotation = Quaternion.identity;
            cc.enabled = true;
            vy = 0;
        }

        public void LookAtPoint(Vector3 p)
        {
            var d = p - cameraRoot.position;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        public float Yaw => yaw;
        public float Pitch => pitch;
        public Vector3 Velocity => cc != null ? cc.velocity : Vector3.zero;

        // ---- scripted driving (walkthrough recorder): consumed once per frame
        public Vector2 ExtMove, ExtLook;

        /// <summary>Turn toward a point by at most maxDeg (per call). Returns the remaining angle.</summary>
        public float LookTowards(Vector3 p, float maxDeg)
        {
            var d = p - cameraRoot.position;
            float ty = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float tp = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            float dy = Mathf.DeltaAngle(yaw, ty), dp = tp - pitch;
            float m = Mathf.Max(Mathf.Abs(dy), Mathf.Abs(dp));
            float k = m > maxDeg ? maxDeg / m : 1f;
            yaw += dy * k; pitch = Mathf.Clamp(pitch + dp * k, -80f, 80f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0, 0);
            return m * (1 - k);
        }

        // ---- cinematic camera override (lying on the bed, intro pans …)
        bool camOverride; Vector3 camPos; Quaternion camRot; float shake;
        public void SetCameraOverride(Vector3 worldPos, Quaternion rot) { camOverride = true; camPos = worldPos; camRot = rot; }
        public void ClearCameraOverride() { camOverride = false; }
        public void Shake(float amount) { shake = Mathf.Max(shake, amount); }
        public bool CameraOverridden => camOverride;

        void Update()
        {
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 1.5f);
            Vector3 jitter = shake > 0 ? Random.insideUnitSphere * shake * 0.04f : Vector3.zero;
            if (camOverride)
            {
                cameraRoot.position = camPos + jitter;
                cameraRoot.rotation = camRot * Quaternion.Euler(jitter.x * 40f, jitter.y * 40f, 0);
                return;
            }
            bool canAct = !Frozen && !GameInput.Locked;

            if (canAct)
            {
                var look = GameInput.Look();
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -80f, 80f);
                transform.rotation = Quaternion.Euler(0, yaw, 0);
            }

            if (canAct && ExtLook != Vector2.zero)
            {
                yaw += ExtLook.x; pitch = Mathf.Clamp(pitch - ExtLook.y, -80f, 80f);
                transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
            ExtLook = Vector2.zero;
            Vector2 mv = canAct ? Vector2.ClampMagnitude(GameInput.Move() + ExtMove, 1f) : Vector2.zero;
            ExtMove = Vector2.zero;
            // crouch: lower eyes and capsule; only stand back up if there is head room
            bool wantCrouch = (canAct && GameInput.Crouch) || ForceCrouch;
            if (!wantCrouch && Crouching)
            {
                float r = cc.radius * 0.9f;
                Vector3 top = transform.position + Vector3.up * (standHeight * 0.55f);
                if (Physics.SphereCast(top, r, Vector3.up, out _, standHeight * 0.5f - r, ~0, QueryTriggerInteraction.Ignore)) wantCrouch = true;
            }
            Crouching = wantCrouch;
            crouchK = Mathf.MoveTowards(crouchK, Crouching ? 1f : 0f, Time.deltaTime * 4f);
            float hNow = Mathf.Lerp(standHeight, standHeight * 0.62f, crouchK);
            cc.height = hNow; cc.center = new Vector3(cc.center.x, standCenterY - (standHeight - hNow) * 0.5f, cc.center.z);
            float speed = Crouching ? walkSpeed * 0.5f : GameInput.Run ? runSpeed : walkSpeed;
            Vector3 move = (transform.right * mv.x + transform.forward * mv.y) * speed;

            if (cc.isGrounded && vy < 0) vy = -1f;
            vy -= gravity * Time.deltaTime;
            move.y = vy;
            if (cc.enabled) cc.Move(move * Time.deltaTime);

            // head bob & footsteps
            float planar = new Vector2(cc.velocity.x, cc.velocity.z).magnitude;
            if (planar > 0.3f && cc.isGrounded)
            {
                bob += Time.deltaTime * planar * 2.6f;
                stepTimer -= Time.deltaTime * planar;
                if (stepTimer <= 0)
                {
                    stepTimer = 1.25f;
                    AudioManager.PlayAt("sfx_footstep_" + Random.Range(1, 5), transform.position, Crouching ? 0.12f : 0.35f, 6f);
                }
            }
            else bob = Mathf.Lerp(bob, Mathf.Round(bob / Mathf.PI) * Mathf.PI, Time.deltaTime * 6f);

            float bobAmt = MenuUI.HeadBob ? 1f : 0f;   // settings: 걸을 때 화면 흔들림
            float bobY = Mathf.Sin(bob * 2f) * 0.025f * bobAmt;
            float bobX = Mathf.Cos(bob) * 0.015f * bobAmt;
            float eyeNow = Mathf.Lerp(eyeHeight, eyeHeight - 0.58f, Mathf.SmoothStep(0, 1, crouchK));
            cameraRoot.localPosition = new Vector3(bobX, eyeNow + bobY * (1f - crouchK * 0.5f), 0) + jitter;
            cameraRoot.localRotation = Quaternion.Euler(pitch + jitter.x * 30f, 0, jitter.z * 20f);

            if (canAct && GameInput.Flashlight && flashlight != null)
            {
                flashlight.enabled = !flashlight.enabled;
                AudioManager.Play2D("sfx_flashlight", 0.7f);
            }
        }
    }
}
