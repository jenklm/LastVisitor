using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>Hover feedback for archive-style buttons: text color + red rule/dash + a soft tick.</summary>
    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Graphic rule, extra;
        public Text label;
        public Color hoverColor = Color.white, normalColor = Color.gray;
        public bool locked;    // keep "selected" look

        public void OnPointerEnter(PointerEventData e)
        {
            Set(true);
            AudioManager.Play2D("sfx_ui_click", 0.12f);
        }

        public void OnPointerExit(PointerEventData e) { if (!locked) Set(false); }

        public void Set(bool on)
        {
            if (rule != null) rule.enabled = on;
            if (extra != null) extra.enabled = on;
            if (label != null) label.color = on ? hoverColor : normalColor;
        }

        void OnDisable() { if (!locked) Set(false); }
    }
}
