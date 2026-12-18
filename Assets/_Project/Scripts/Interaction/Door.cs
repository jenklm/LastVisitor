using System.Collections;
using UnityEngine;

namespace LastVisitor
{
    /// <summary>
    /// Hinged door. Locked while <see cref="lockCond"/> passes; when locked it runs the interaction
    /// <see cref="lockedInteractionId"/> (if any) instead of a generic "잠겨 있다".
    /// </summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public Transform hinge;
        public float openAngle = -100f;
        public string lockCond = "";
        public string lockedInteractionId = "";
        /// <summary>Interaction shown the first time this (unlocked) door is opened — a sign on the door, a note taped to it.</summary>
        [System.NonSerialized] public string firstOpenInteractionId = "";
        bool firstOpenDone;
        public string openPromptOverride = "";
        public bool IsOpen { get; private set; }

        Quaternion closedRot;
        Coroutine anim;

        void Awake()
        {
            if (hinge == null) hinge = transform;
            closedRot = hinge.localRotation;
        }

        public bool Locked => CaseManager.I != null && !string.IsNullOrEmpty(lockCond) && CaseManager.I.Check(lockCond);

        public string Prompt
        {
            get
            {
                if (Locked)
                {
                    var d = CaseManager.I.Interaction(lockedInteractionId);
                    return d != null ? d.prompt : "문 열기";
                }
                if (!string.IsNullOrEmpty(openPromptOverride)) return openPromptOverride;
                return IsOpen ? "문 닫기" : "문 열기";
            }
        }

        public bool CanInteract => anim == null && (PlayerArms.I == null || !PlayerArms.I.Busy);

        /// <summary>World position of the handle on the side the player is standing.</summary>
        public Vector3 HandlePoint(Vector3 from)
        {
            float side = Vector3.Dot(from - hinge.position, hinge.forward) >= 0 ? 1f : -1f;
            return hinge.TransformPoint(new Vector3(0.80f, 1.0f, side * 0.06f));
        }

        public void Interact()
        {
            // the hand goes to the handle first, then the door answers
            var arms = PlayerArms.I;
            Vector3 from = FirstPersonController.I != null ? FirstPersonController.I.transform.position : hinge.position + hinge.forward;
            if (arms != null) arms.Reach(HandlePoint(from), Actuate, 0.12f);
            else Actuate();
        }

        void Actuate()
        {
            if (Locked)
            {
                AudioManager.PlayAt("sfx_door_handle", hinge.position, 0.5f);
                var d = CaseManager.I.Interaction(lockedInteractionId);
                if (d != null)
                {
                    foreach (var c in d.cases)
                        if (CaseManager.I.Check(c.cond)) { Interactable.Run(c); return; }
                }
                AudioManager.PlayAt("sfx_door_locked", hinge.position, 0.8f);
                GameUI.I.ShowExamine("잠겨 있다.");
                return;
            }
            AudioManager.PlayAt("sfx_door_handle", hinge.position, 0.45f);
            if (!IsOpen && !firstOpenDone && !string.IsNullOrEmpty(firstOpenInteractionId) && CaseManager.I != null)
            {
                firstOpenDone = true;
                var fd = CaseManager.I.Interaction(firstOpenInteractionId);
                if (fd != null) foreach (var c in fd.cases) if (CaseManager.I.Check(c.cond)) { Interactable.Run(c); break; }
            }
            SetOpen(!IsOpen, false);
        }

        public void SetOpen(bool open, bool instant, float duration = 0.7f)
        {
            if (anim != null) { StopCoroutine(anim); anim = null; }
            IsOpen = open;
            var target = open ? closedRot * Quaternion.Euler(0, openAngle, 0) : closedRot;
            if (instant || !gameObject.activeInHierarchy) { hinge.localRotation = target; return; }
            AudioManager.PlayAt(open ? "sfx_door_open" : "sfx_door_close", hinge.position, 0.8f);
            anim = StartCoroutine(Rotate(target, duration));
        }

        IEnumerator Rotate(Quaternion target, float dur)
        {
            var from = hinge.localRotation;
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime / dur;
                hinge.localRotation = Quaternion.Slerp(from, target, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            hinge.localRotation = target;
            anim = null;
        }
    }
}
