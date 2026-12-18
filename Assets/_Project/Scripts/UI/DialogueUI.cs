using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>Cinematic dialogue: letterbox, subject file tag + portrait, typewriter line, "›" topic list.</summary>
    public class DialogueUI
    {
        readonly GameObject root, menuRoot, nameBlock;
        readonly Text nameText, roleText, fileTag, bodyText, nextMark, menuTitle;
        readonly Image portrait;
        readonly RectTransform menuList;

        string full = ""; float shown; bool typing; Action onNext; int lineFrame;
        bool cursorHeld;
        float lineStart;
        string plain = "";

        // ---- automated playtest hooks
        public static bool AutoMode;
        /// <summary>Seconds a line stays before auto-advancing; &lt;= 0 = reading pace (walkthrough recording).</summary>
        public static float AutoDelay = 0.12f;
        float AutoNeed => AutoDelay > 0 ? AutoDelay : Mathf.Min(5f, 1.1f + plain.Length * 0.055f);
        /// <summary>Given menu labels, returns the index to pick (AutoMode only).</summary>
        public static Func<List<string>, List<bool>, int> AutoPicker;
        public static readonly List<string> Transcript = new List<string>();

        static readonly Dictionary<string, string> FileNo = new Dictionary<string, string>
        { { "manager", "SUBJECT 01" }, { "guest", "SUBJECT 02" }, { "cleaner", "SUBJECT 03" }, { "stranger", "SUBJECT ??" }, { "victim", "VICTIM" } };

        public DialogueUI(RectTransform parent)
        {
            root = UIKit.Node("Dialogue", parent).Fill().gameObject;

            // bottom band (gradient-ish: two layers)
            var band = UIKit.Img(root.transform, "Band", UIKit.Charcoal.A(0.93f));
            band.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 92), new Vector2(0, 392));
            var fadeTop = UIKit.Img(root.transform, "BandFade", UIKit.Charcoal.A(0.45f));
            fadeTop.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 392), new Vector2(0, 422));
            UIKit.Rule(band.transform, "Rule", UIKit.Line, 0);

            // left: subject block
            nameBlock = UIKit.Node("Subject", band.transform).Anchor(new Vector2(0, 0), new Vector2(0, 1), new Vector2(120, 30), new Vector2(520, -30)).gameObject;
            var frame = UIKit.Img(nameBlock.transform, "PhotoFrame", UIKit.PaperC);
            frame.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(150, 180), new Vector2(0, 0)).Rot(-3f);
            UIKit.DropShadow(frame, 8, 0.6f);
            portrait = UIKit.Img(frame.transform, "Photo", Color.white);
            portrait.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(8, 26), new Vector2(-8, -8));
            portrait.preserveAspect = true;
            UIKit.PinOn(frame.transform, 0);
            fileTag = UIKit.Tag(nameBlock.transform, "File", "", 15, UIKit.RedBright);
            fileTag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(182, -64), new Vector2(0, -40));
            nameText = UIKit.Label(nameBlock.transform, "Name", "", 38, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Display);
            nameText.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(182, -116), new Vector2(0, -66));
            roleText = UIKit.Tag(nameBlock.transform, "Role", "", 15, UIKit.TextDim);
            roleText.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(182, -150), new Vector2(0, -122));

            // center: line
            bodyText = UIKit.Label(band.transform, "Body", "", 30, UIKit.TextC, TextAnchor.UpperLeft);
            bodyText.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(560, 40), new Vector2(-560, -54));
            bodyText.lineSpacing = UIKit.LS(1.3f);
            nextMark = UIKit.Tag(band.transform, "Next", "▼", 20, UIKit.RedBright, TextAnchor.LowerRight);
            nextMark.rectTransform.Anchor(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-600, 30), new Vector2(-560, 62));

            // right: topic list
            menuRoot = UIKit.Node("Menu", band.transform).Anchor(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-520, 24), new Vector2(-110, -30)).gameObject;
            menuTitle = UIKit.Tag(menuRoot.transform, "Title", "QUESTIONS", 14, UIKit.TextDim);
            menuTitle.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -22), Vector2.zero);
            menuList = UIKit.Node("List", menuRoot.transform).Anchor(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -28));
            var v = UIKit.VLayout(menuList.gameObject, 0);
            v.childAlignment = TextAnchor.UpperLeft;

            root.SetActive(false);
        }

        public bool Visible => root.activeSelf;

        void Open()
        {
            if (!root.activeSelf) GameUI.I.Letterbox(true, 0.45f);
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void ShowLine(string speaker, string text, bool narration, Action next, string speakerId = null)
        {
            Open();
            SetCursor(false);
            menuRoot.SetActive(false);
            bodyText.fontSize = 30f * MenuUI.TextScale;
            SetSubject(speaker, speakerId, narration);
            full = narration ? $"<i><color=#{UIKit.HexOf(UIKit.PaperDim)}>{text}</color></i>" : text;
            plain = text;
            shown = 0; typing = true;
            bodyText.text = "";
            onNext = next;
            lineFrame = Time.frameCount;
            lineStart = Time.unscaledTime;
            if (AutoMode) Transcript.Add((string.IsNullOrEmpty(speaker) ? "*" : speaker) + ": " + text);
        }

        void SetSubject(string speaker, string id, bool narration)
        {
            bool show = !narration && !string.IsNullOrEmpty(speaker);
            nameBlock.SetActive(show);
            if (!show) return;
            nameText.text = speaker;
            var npc = !string.IsNullOrEmpty(id) && CaseManager.I != null ? CaseManager.I.Npc(id) : null;
            roleText.text = npc != null ? $"{npc.role}  ·  {npc.age}" : (id == "player" ? "VISITOR · 방문자" : "");
            fileTag.text = id != null && FileNo.TryGetValue(id, out var f) ? f : (id == "player" ? "THE LAST VISITOR" : "");
            var spr = id != null ? UIKit.Portrait(id) : null;
            portrait.transform.parent.gameObject.SetActive(spr != null);
            portrait.sprite = spr;
        }

        public void ShowMenu(string npcName, List<string> labels, List<bool> heard, Action<int> pick)
        {
            Open();
            menuRoot.SetActive(true);
            nextMark.enabled = false;
            if (!typing) bodyText.text = full;
            UIKit.Clear(menuList);
            for (int i = 0; i < labels.Count; i++)
            {
                int idx = i;
                bool isSystem = i >= labels.Count - 2;
                string label = labels[i];
                if (heard[i]) label += $"  <size=15><color=#{UIKit.HexOf(UIKit.TextDim)}>· 확인함</color></size>";
                var b = UIKit.TextBtn(menuList, "Opt" + i, label, 24, () => { SetCursor(false); pick(idx); });
                var dash = b.transform.Find("Dash").GetComponent<Text>(); dash.text = "›";
                var hv = b.GetComponent<UIHover>();
                hv.normalColor = isSystem ? UIKit.RedBright : (heard[i] ? UIKit.TextDim : UIKit.PaperC);
                hv.hoverColor = UIKit.TextC;
                hv.Set(false);
            }
            SetCursor(true);
            if (AutoMode)
            {
                int k = AutoPicker != null ? AutoPicker(labels, heard) : labels.Count - 1;
                k = Mathf.Clamp(k, 0, labels.Count - 1);
                if (AutoDelay > 0) { SetCursor(false); pick(k); }
                else GameUI.I.StartCoroutine(AutoPickLater(k, pick));
            }
        }

        IEnumerator AutoPickLater(int k, Action<int> pick)
        {
            float t = 0; while (t < 1.4f) { t += Time.unscaledDeltaTime; yield return null; }
            if (!menuRoot.activeSelf) yield break;
            SetCursor(false); pick(k);
        }

        void SetCursor(bool on)
        {
            if (on == cursorHeld) return;
            cursorHeld = on;
            if (on) GameInput.PushCursor(); else GameInput.PopCursor();
        }

        public void Hide()
        {
            SetCursor(false);
            if (root.activeSelf) GameUI.I.Letterbox(false, 0.45f);
            root.SetActive(false);
        }

        public void Tick()
        {
            if (!root.activeSelf || menuRoot.activeSelf) return;
            if (typing)
            {
                shown += Time.unscaledDeltaTime * 44f;
                int n = Mathf.Min(plain.Length, (int)shown);
                bodyText.text = n >= plain.Length ? full : plain.Substring(0, n);
                if (n >= plain.Length) typing = false;
            }
            nextMark.enabled = !typing && Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;

            if (AutoMode && Time.unscaledTime - lineStart > AutoNeed) { typing = false; var acb = onNext; onNext = null; acb?.Invoke(); return; }
            if (Time.frameCount > lineFrame && GameInput.Advance)
            {
                if (typing) { typing = false; bodyText.text = full; }
                else { var cb = onNext; onNext = null; cb?.Invoke(); }
            }
        }
    }
}
