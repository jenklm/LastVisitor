using UnityEngine;

namespace LastVisitor
{
    /// <summary>Camera raycast that finds IInteractable objects and triggers them with E.</summary>
    public class Interactor : MonoBehaviour
    {
        public float range = 2.4f;
        public LayerMask mask = ~0;
        public IInteractable Current { get; private set; }

        void Update()
        {
            Current = null;
            if (GameInput.Locked || (FirstPersonController.I != null && FirstPersonController.I.Frozen))
            {
                GameUI.I?.SetPrompt(null);
                return;
            }
            if (PlayerArms.I != null && PlayerArms.I.Busy) return;   // hand is already reaching
            var ray = new Ray(transform.position, transform.forward);
            if (Physics.SphereCast(ray, 0.05f, out var hit, range, mask, QueryTriggerInteraction.Collide))
            {
                var it = hit.collider.GetComponentInParent<IInteractable>();
                if (it != null && it.CanInteract) Current = it;
            }
            // the thin sphere can graze a neighbour (booth back, next seat): fall back to the exact centre ray
            if (Current == null && Physics.Raycast(ray, out var hit2, range, mask, QueryTriggerInteraction.Collide))
            {
                var it2 = hit2.collider.GetComponentInParent<IInteractable>();
                if (it2 != null && it2.CanInteract) Current = it2;
            }
            GameUI.I?.SetPrompt(Current != null ? Current.Prompt : null);
            if (Current != null && GameInput.Interact)
            {
                var c = Current as Component;
                var col = c != null ? c.GetComponentInChildren<Collider>() : null;
                NPCController.NotifyInteraction(col != null ? col.bounds.center : transform.position + transform.forward * 1.5f);
                Current.Interact();
            }
        }
    }
}

