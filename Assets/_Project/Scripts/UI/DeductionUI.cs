using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>FINAL REPORT clipboard (범인, 동기, 수법, 결정적 증거 → CLOSE CASE) and the CASE RECORD result.</summary>
    public class DeductionUI
    {
        readonly GameObject root, optRoot;
        readonly RectTransform sheet, optList;
        readonly Text optTitle;
        readonly Text caseMeta;
        readonly Text[] fieldValue = new Text[4];
        readonly Button closeCase;
        readonly GameObject resultRoot;
        readonly Text resultTitle, resultBody, resultFound, resultMarks;
        readonly Image resultStamp, resultIll;
        readonly RectTransform resultButtons, resultChecks, resultRewards, resultFiles;
        readonly Text resultTag, resultEp;

        static readonly string[] Fields = { "culprit", "motive", "method", "key" };
        static readonly string[] FieldLabels = { "SUSPECT · 범인", "MOTIVE · 동기", "METHOD · 수법", "KEY EVIDENCE · 결정적 증거" };
        readonly string[] value = new string[4];
        Action<string, string, string, string> onSubmit;
        Action onCancel;
        bool open;
        int guardFrame;

        CaseManager cm => CaseManager.I;

        RectTransform uiParent;
        GameObject collapseRoot;

        public DeductionUI(RectTransform parent)
        {
            uiParent = parent;
            var bg = UIKit.Img(parent, "FinalReport", Color.black.A(0.82f), null, true);
            bg.rectTransform.Fill();
            root = bg.gameObject;
            var deco = UIKit.Img(root.transform, "Board", Color.white.A(0.35f), "board"); deco.rectTransform.Fill();

            // clipboard
            var boardBack = UIKit.Img(root.transform, "Clipboard", UIKit.Hex("5A4636"));
            boardBack.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(900, 980), new Vector2(0, -20)).Rot(-1.2f);
            UIKit.DropShadow(boardBack, 18, 0.7f);
            var paper = UIKit.Img(boardBack.transform, "Sheet", Color.white, "paper");
            sheet = paper.rectTransform;
            sheet.Anchor(Vector2.zero, Vector2.one, new Vector2(34, 34), new Vector2(-34, -70));
            var clip = UIKit.Img(boardBack.transform, "Clip", Color.white, "clip");
            clip.rectTransform.Box(new Vector2(0.5f, 1f), new Vector2(330, 100), new Vector2(0, 36));

            var tag = UIKit.Tag(sheet, "Tag", $"ARCHIVE NO. {UIKit.EpNo}  ·  {UIKit.EpPlace}", 16, UIKit.RedC);
            tag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -76), new Vector2(-56, -52));
            var title = UIKit.Label(sheet, "Title", "FINAL REPORT  ·  최종 보고서", 40, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Display);
            title.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -138), new Vector2(-56, -80));
            UIKit.Rule(sheet, "Rule", UIKit.InkC.A(0.5f), 150, 56, 56, 2);
            var meta = caseMeta = UIKit.Tag(sheet, "Meta", "", 15, UIKit.InkC.A(0.7f));   // filled per episode in Open()
            meta.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -192), new Vector2(-56, -162));

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float y = -240 - i * 120;
                var lab = UIKit.Tag(sheet, "L" + i, FieldLabels[i], 15, UIKit.RedC);
                lab.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, y - 26), new Vector2(-56, y));
                var field = UIKit.Img(sheet, "F" + i, UIKit.InkC.A(0.06f), null, true);
                field.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, y - 94), new Vector2(-56, y - 32));
                var rl = UIKit.Img(field.transform, "Line", UIKit.InkC.A(0.5f)); rl.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 2));
                fieldValue[i] = UIKit.Label(field.transform, "Value", "", 26, UIKit.InkC, TextAnchor.MiddleLeft, UIKit.Serif);
                fieldValue[i].rectTransform.Fill(14);
                var ch = UIKit.Tag(field.transform, "Choose", "선택 ▾", 16, UIKit.RedC, TextAnchor.MiddleRight);
                ch.rectTransform.Fill(14);
                field.gameObject.AddComponent<Button>().onClick.AddListener(() => Choose(idx));
            }
            closeCase = UIKit.Btn(sheet, "CloseCase", "CLOSE CASE  ·  사건 종결", 28, Submit, UIKit.RedC, UIKit.TextC);
            closeCase.GetComponent<RectTransform>().Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(56, 60), new Vector2(-56, 130));
            var back = UIKit.TextBtn(sheet, "Back", "아직 아니다 — 수사로 돌아가기", 20, () => { Close(); onCancel?.Invoke(); }, null, TextAnchor.MiddleCenter);
            back.GetComponent<RectTransform>().Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(56, 14), new Vector2(-56, 56));
            back.GetComponent<UIHover>().normalColor = UIKit.InkC.A(0.7f); back.GetComponent<UIHover>().hoverColor = UIKit.RedC; back.GetComponent<UIHover>().Set(false);

            // option chooser
            var ob = UIKit.Img(root.transform, "Options", UIKit.Charcoal.A(0.97f), null, true);
            ob.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(720, 620), new Vector2(0, -10));
            UIKit.DropShadow(ob, 14, 0.7f);
            optRoot = ob.gameObject;
            optTitle = UIKit.Label(ob.transform, "Title", "", 28, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Serif);
            optTitle.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -80), new Vector2(-40, -30));
            optList = UIKit.Node("List", ob.transform).Anchor(Vector2.zero, Vector2.one, new Vector2(30, 30), new Vector2(-30, -100));
            UIKit.VLayout(optList.gameObject, 4);
            optRoot.SetActive(false);
            root.SetActive(false);

            // ---- result: "수사 완료" screen (brush title, checklist, character art, records gained)
            var rb = UIKit.Img(parent, "CaseRecord", Color.black.A(0.92f), null, true);
            rb.rectTransform.Fill();
            resultRoot = rb.gameObject;
            var rmap = UIKit.Img(rb.transform, "Map", Color.white.A(0.42f), "board_map"); rmap.rectTransform.Fill();
            var rvig = UIKit.Img(rb.transform, "Vig", Color.white, "vignette"); rvig.rectTransform.Fill();
            // character art on the right with a spotlight
            var rglow = UIKit.Img(rb.transform, "Glow", new Color(1f, 0.9f, 0.72f, 0.32f), "glow");
            rglow.rectTransform.Box(new Vector2(0.595f, 0.5f), new Vector2(820, 960), Vector2.zero);
            resultIll = UIKit.Img(rb.transform, "Illustration", Color.white, "ill_manager"); resultIll.preserveAspect = true;
            resultIll.rectTransform.Box(new Vector2(0.595f, 0f), new Vector2(500, 940), new Vector2(0, -10));
            UIKit.DropShadow(resultIll, 14, 0.6f);
            // brush banner title
            var banner = UIKit.Img(rb.transform, "Banner", Color.white, "brush_banner");
            banner.rectTransform.Box(new Vector2(0, 1), new Vector2(940, 210), new Vector2(40, -66)).Rot(2.5f);
            resultTag = UIKit.Label(rb.transform, "Tag", "COMPLETED", 34, UIKit.PaperC, TextAnchor.LowerLeft, UIKit.Display);
            resultTag.rectTransform.Box(new Vector2(0, 1), new Vector2(600, 60), new Vector2(160, -34)).Rot(2.5f);
            UIKit.DropShadow(resultTag, 3, 0.8f);
            resultTitle = UIKit.Label(rb.transform, "Title", "", 118, UIKit.InkC, TextAnchor.MiddleCenter, UIKit.Brush);
            resultTitle.rectTransform.Box(new Vector2(0, 1), new Vector2(900, 180), new Vector2(60, -84)).Rot(2.5f);
            var rib = UIKit.Img(rb.transform, "Ribbon", Color.white, "ribbon");
            rib.rectTransform.Box(new Vector2(0, 1), new Vector2(640, 72), new Vector2(60, -300)).Rot(1f);
            resultEp = UIKit.Label(rib.transform, "Ep", "", 32, UIKit.InkC, TextAnchor.MiddleLeft, UIKit.Display);
            resultEp.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(40, 0), new Vector2(-80, 0));
            resultEp.enableAutoSizing = true; resultEp.fontSizeMin = 18; resultEp.fontSizeMax = 32;
            resultEp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            resultStamp = UIKit.Img(rb.transform, "Stamp", Color.white, "stamp_closed");
            resultStamp.rectTransform.Box(new Vector2(0, 0), new Vector2(280, 100), new Vector2(560, 400)).Rot(-9f);
            // checklist
            var chkT = UIKit.Label(rb.transform, "ChecksTitle", "완벽한 수사", 28, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Display);
            chkT.rectTransform.Box(new Vector2(0, 1), new Vector2(500, 44), new Vector2(110, -388));
            resultChecks = UIKit.Node("Checks", rb.transform);
            resultChecks.Box(new Vector2(0, 1), new Vector2(560, 160), new Vector2(110, -430));
            UIKit.VLayout(resultChecks.gameObject, 2);
            resultMarks = UIKit.Tag(rb.transform, "Marks", "", 14, UIKit.TextDim);
            resultMarks.rectTransform.Box(new Vector2(0, 1), new Vector2(560, 24), new Vector2(110, -596));
            // case summary on paper
            var rsheet = UIKit.Img(rb.transform, "Sheet", Color.white, "paper");
            rsheet.rectTransform.Box(new Vector2(0, 0), new Vector2(760, 300), new Vector2(90, 134)).Rot(-0.8f);
            UIKit.DropShadow(rsheet, 10, 0.6f); UIKit.TapeOn(rsheet.transform, -260, -6, 120);
            resultBody = UIKit.Label(rsheet.transform, "Body", "", 16, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Serif);
            resultBody.enableAutoSizing = true; resultBody.fontSizeMin = 10; resultBody.fontSizeMax = 16; resultBody.overflowMode = TextOverflowModes.Truncate;
            resultBody.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(30, 20), new Vector2(-30, -30));
            resultBody.lineSpacing = UIKit.LS(1.2f);
            // files updated (right top)
            resultFiles = UIKit.Node("Files", rb.transform);
            var rfT = UIKit.Tag(rb.transform, "FilesTitle", "CASE FILE UPDATED", 14, UIKit.RedBright);
            rfT.rectTransform.Box(new Vector2(1, 1), new Vector2(560, 24), new Vector2(-70, -96));
            resultFiles.Box(new Vector2(1, 1), new Vector2(560, 160), new Vector2(-70, -124));
            UIKit.VLayout(resultFiles.gameObject, 4);
            // records gained (right bottom): 3 x 2 grid
            var rwT = UIKit.Label(rb.transform, "RewardsTitle", "기록 획득", 24, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Display);
            rwT.rectTransform.Box(new Vector2(1, 0), new Vector2(560, 36), new Vector2(-70, 452));
            resultRewards = UIKit.Node("Rewards", rb.transform);
            resultRewards.Box(new Vector2(1, 0), new Vector2(560, 340), new Vector2(-70, 104));
            var grid = resultRewards.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(178, 160); grid.spacing = new Vector2(13, 12); grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            resultFound = UIKit.Tag(rb.transform, "Found", "", 15, UIKit.PaperDim, TextAnchor.MiddleRight);
            resultFound.rectTransform.Box(new Vector2(1, 0), new Vector2(560, 30), new Vector2(-70, 68));
            resultButtons = UIKit.Node("Buttons", rb.transform);
            resultButtons.Box(new Vector2(0, 0), new Vector2(760, 60), new Vector2(90, 52));
            UIKit.HLayout(resultButtons.gameObject, 14);
            resultRoot.SetActive(false);
        }

        public bool IsOpen => open;
        public void TestClose() { Close(); onCancel?.Invoke(); }

        public void Open(Action<string, string, string, string> submit, Action cancel)
        {
            onSubmit = submit; onCancel = cancel;
            var cmx = CaseManager.I;
            if (cmx != null && cmx.Data != null)
            {
                var h0 = cmx.Item("H00");
                string when = h0 != null && !string.IsNullOrEmpty(h0.time) ? $"  ·  {h0.time} (추정)" : "";
                caseMeta.text = $"CASE  {cmx.SpeakerName("victim")} 사망 사건  ·  {cmx.Data.subtitle}{when}";
            }
            for (int i = 0; i < 4; i++) value[i] = null;
            if (!open) { GameInput.PushLock(); GameInput.PushCursor(); }
            open = true;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            optRoot.SetActive(false);
            RefreshFields();
            AudioManager.Play2D("sfx_page", 0.8f);
        }

        void Close()
        {
            root.SetActive(false);
            if (open) { GameInput.PopLock(); GameInput.PopCursor(); }
            open = false;
        }

        ChoiceSet Set(string id)
        {
            foreach (var s in cm.Data.verdictChoices) if (s.id == id) return s;
            return new ChoiceSet();
        }

        string OptionLabel(string set, string id)
        {
            foreach (var o in Set(set).options) if (o.id == id) return o.label;
            return id;
        }

        void RefreshFields()
        {
            for (int i = 0; i < 4; i++)
            {
                string v = value[i];
                fieldValue[i].text = v == null ? $"<color=#{UIKit.HexOf(UIKit.InkC.A(0.4f))}>—</color>" :
                                     (i == 3 ? (cm.Item(v)?.title ?? v) : OptionLabel(Fields[i], v));
            }
            bool ready = value[0] != null && value[1] != null && value[2] != null && value[3] != null;
            closeCase.interactable = ready;
            closeCase.GetComponent<Image>().color = ready ? UIKit.RedC : UIKit.RedC.A(0.35f);
        }

        void Choose(int idx)
        {
            if (idx == 3)
            {
                root.SetActive(false);
                GameUI.I.Notebook.OpenPicker("결정적 증거를 선택하세요", id => { value[3] = id; guardFrame = Time.frameCount; root.SetActive(true); RefreshFields(); },
                                             () => { guardFrame = Time.frameCount; root.SetActive(true); });
                return;
            }
            var s = Set(Fields[idx]);
            optTitle.text = s.title;
            UIKit.Clear(optList);
            foreach (var o in s.options)
            {
                var oid = o.id;
                var b = UIKit.TextBtn(optList, "Opt", o.label, 26, () => { value[idx] = oid; optRoot.SetActive(false); RefreshFields(); }, UIKit.Serif);
                b.transform.Find("Dash").GetComponent<Text>().text = "›";
                if (value[idx] == oid) { var hv = b.GetComponent<UIHover>(); hv.locked = true; hv.Set(true); }
            }
            optRoot.SetActive(true);
            optRoot.transform.SetAsLastSibling();
        }

        void Submit()
        {
            if (value[0] == null || value[1] == null || value[2] == null || value[3] == null) return;
            Close();
            onSubmit?.Invoke(value[0], value[1], value[2], value[3]);
        }

        public void Tick()
        {
            if (!open || !root.activeSelf || Time.frameCount <= guardFrame || !GameInput.Pause) return;
            if (optRoot.activeSelf) optRoot.SetActive(false);
            else { Close(); onCancel?.Invoke(); }
        }

        // ------------------------------------------------------------ result
        public struct ResultButton { public string label; public Action action; }

        public void ShowResult(CaseManager.Verdict v, EndingDef ending, IList<ResultButton> buttons)
        {
            GameInput.PushLock(); GameInput.PushCursor();
            resultRoot.SetActive(true);
            resultRoot.transform.SetAsLastSibling();
            bool solved = v.endingId == "correct";
            bool reveal = solved || v.endingId == "partial";
            resultTag.text = solved ? "CASE CLOSED" : reveal ? "PARTIAL RECORD" : "UNRESOLVED";
            resultTitle.text = solved ? "수사 완료" : reveal ? "불완전한 복원" : "기록 불일치";
            resultEp.text = $"EP.{UIKit.EpNo}   {UIKit.EpTitle}";
            resultStamp.sprite = UIKit.Spr(solved ? "stamp_completed" : "stamp_unresolved");
            resultIll.sprite = reveal ? UIKit.Ill(CaseManager.I.Data.answer.culprit) : UIKit.Ill("stranger");
            resultMarks.text = ending.title;
            resultBody.text = ending.text;
            if (!reveal)
            {
                // 오답 1~2회: the warning record shows the chances left (기록 붕괴 at 0)
                int left = RecordCollapse.Left(cm);
                string marks = "";
                for (int i = 0; i < RecordCollapse.Max; i++) marks += i < RecordCollapse.Max - left ? "<color=#C25A57>×</color> " : "□ ";
                resultEp.text = $"EP.{UIKit.EpNo}   {UIKit.EpTitle}   ·   추리 기회 {left} / {RecordCollapse.Max}";
                resultMarks.text = ending.title + "     " + marks + (left == 1 ? "  — 한 번 더 틀리면 기록이 붕괴한다" : "");
            }

            UIKit.Clear(resultChecks);
            void Row(bool ok, string label)
            {
                var row = UIKit.Node("Row", resultChecks); row.gameObject.AddComponent<LayoutElement>().preferredHeight = 40;
                var ic = UIKit.Img(row, "Icon", ok ? Color.white : Color.white.A(0.25f), ok ? "icon_check" : "icon_lock");
                ic.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(32, 32), new Vector2(0, 0));
                var t = UIKit.Label(row, "Label", label, 23, ok ? UIKit.TextC : UIKit.TextDim, TextAnchor.MiddleLeft);
                t.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(46, 0), Vector2.zero);
            }
            Row(v.culprit, "범인을 지목했다");
            Row(v.motive, "동기를 밝혔다");
            Row(v.method, "수법을 특정했다");
            Row(v.key, "결정적 증거를 제시했다");

            UIKit.Clear(resultFiles);
            foreach (var (icon, label) in new[] { ("icon_doc", "수사 일지"), ("icon_clock", "타임라인"), ("icon_person", "인물 파일") })
            {
                var row = UIKit.Img(resultFiles, "File", UIKit.Charcoal.A(0.7f)); row.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;
                var ic = UIKit.Img(row.transform, "Icon", UIKit.PaperC, icon); ic.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(28, 28), new Vector2(14, 0));
                var t = UIKit.Label(row.transform, "T", label + $"  <color=#D8C868><size=16>New!</size></color>", 21, UIKit.TextC, TextAnchor.MiddleLeft);
                t.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(54, 0), Vector2.zero);
            }

            UIKit.Clear(resultRewards);
            int found = 0, shown = 0;
            foreach (var id in cm.Data.coreItems) if (cm.Has(id)) found++;
            foreach (var id in cm.Data.coreItems)
            {
                var it = cm.Item(id);
                if (it == null) continue;
                bool has = cm.Has(id);
                if (shown >= 6) break;
                if (!has && !reveal && shown >= 4) continue;
                shown++;
                var slot = UIKit.Img(resultRewards, "Slot", has ? UIKit.Charcoal2 : UIKit.Charcoal.A(0.6f));
                var o = slot.gameObject.AddComponent<Outline>(); o.effectColor = has ? UIKit.PaperDim.A(0.6f) : UIKit.Line; o.effectDistance = new Vector2(2, -2);
                var spr = UIKit.Spr(string.IsNullOrEmpty(it.image) ? "icon_evidence" : it.image);
                var im = UIKit.Img(slot.transform, "Img", has ? Color.white : Color.white.A(0.12f), null); im.sprite = spr; im.preserveAspect = true;
                im.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(8, 32), new Vector2(-8, -8));
                var cap = UIKit.Label(slot.transform, "Cap", has || reveal ? it.title : "??????", 14, has ? UIKit.TextC : UIKit.TextDim, TextAnchor.MiddleCenter);
                cap.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(4, 4), new Vector2(-4, 30));
                if (has && solved)
                {
                    var nb = UIKit.Label(slot.transform, "First", "첫 해결", 12, UIKit.InkC, TextAnchor.MiddleCenter);
                    var bg = nb.gameObject.AddComponent<Outline>(); bg.effectColor = UIKit.Hex("D6B65C"); bg.effectDistance = new Vector2(1, -1);
                    nb.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(70, 20), new Vector2(0, 10));
                    nb.color = UIKit.Hex("D6B65C");
                }
            }
            resultFound.text = $"핵심 단서 {found} / {cm.Data.coreItems.Length}";

            UIKit.Clear(resultButtons);
            foreach (var b in buttons)
            {
                var act = b.action;
                UIKit.Btn(resultButtons, "Btn", b.label, 24, () =>
                {
                    resultRoot.SetActive(false);
                    GameInput.PopLock(); GameInput.PopCursor();
                    act?.Invoke();
                }, UIKit.InkC.A(0.92f), UIKit.PaperC);
            }
            GameUI.I.Glitch(0.3f);
            AudioManager.Play2D("sfx_door_close", 0.5f);
        }
            // ------------------------------------------------------------ 기록 붕괴 (game over after three wrong verdicts)
        public bool CollapseOpen => collapseRoot != null && collapseRoot.activeSelf;

        public void ShowCollapse(string body, Action retryFromSave, Action toTitle)
        {
            if (collapseRoot != null) UnityEngine.Object.Destroy(collapseRoot);
            GameInput.PushLock(); GameInput.PushCursor();
            var bg = UIKit.Img(uiParent, "RecordCollapsed", Color.black.A(0.94f), null, true);
            bg.rectTransform.Fill();
            collapseRoot = bg.gameObject;
            var vig = UIKit.Img(bg.transform, "Vig", Color.white, "vignette"); vig.rectTransform.Fill();
            // red scan lines across the frame
            foreach (float y in new[] { 0.82f, 0.52f, 0.25f })
            {
                var ln = UIKit.Img(bg.transform, "Scan", UIKit.RedC.A(0.85f));
                ln.rectTransform.Anchor(new Vector2(0, y), new Vector2(1, y), new Vector2(0, -1), new Vector2(0, 1));
            }
            // the figure on the right: the record keeps someone else's version of the night
            var glow = UIKit.Img(bg.transform, "Glow", new Color(0.8f, 0.82f, 0.9f, 0.16f), "glow");
            glow.rectTransform.Box(new Vector2(0.72f, 0.5f), new Vector2(760, 960), Vector2.zero);
            var ill = UIKit.Img(bg.transform, "Figure", new Color(0.82f, 0.84f, 0.9f, 0.9f), null); ill.sprite = UIKit.Ill("stranger"); ill.preserveAspect = true;
            ill.rectTransform.Box(new Vector2(0.72f, 0f), new Vector2(460, 900), new Vector2(0, 40));
            // the paper record
            var card = UIKit.Img(bg.transform, "Record", Color.white, "paper_old");
            card.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(860, 560), new Vector2(150, 40)).Rot(-1.2f);
            UIKit.DropShadow(card, 16, 0.8f);
            var ct = card.transform;
            var tag = UIKit.Tag(ct, "Tag", "RECORD COLLAPSED", 18, UIKit.RedC);
            tag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -76), new Vector2(-40, -44));
            var title = UIKit.Label(ct, "Title", "기록 붕괴", 92, UIKit.InkC, TextAnchor.MiddleLeft, UIKit.Display);
            title.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(52, -190), new Vector2(-40, -76));
            var ep = UIKit.Tag(ct, "Ep", $"EP.{UIKit.EpNo}   {UIKit.EpTitle}      추리 기회 0 / {RecordCollapse.Max}", 17, UIKit.InkC.A(0.8f));
            ep.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -226), new Vector2(-40, -196));
            UIKit.Rule(ct, "Rule", UIKit.InkC.A(0.45f), 236, 56, 56, 2);
            var tx = UIKit.Label(ct, "Body", body, 22, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Serif);
            tx.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(56, 120), new Vector2(-56, -254));
            tx.lineSpacing = UIKit.LS(1.4f);
            for (int i = 0; i < RecordCollapse.Max; i++)
            {
                var box = UIKit.Img(ct, "Mark" + i, Color.clear);
                box.rectTransform.Box(new Vector2(0, 0), new Vector2(44, 44), new Vector2(56 + i * 58, 56));
                var o = box.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.RedC; o.effectDistance = new Vector2(2, -2);
                var x = UIKit.Label(box.transform, "X", "×", 34, UIKit.RedC, TextAnchor.MiddleCenter, UIKit.Display);
                x.rectTransform.Fill();
            }
            var cnt = UIKit.Label(ct, "Count", $"오답 제출 {RecordCollapse.Max}회", 21, UIKit.RedC, TextAnchor.MiddleLeft, UIKit.SerifBold);
            cnt.rectTransform.Box(new Vector2(0, 0), new Vector2(300, 44), new Vector2(56 + RecordCollapse.Max * 58 + 18, 56));
            var stamp = UIKit.Img(ct, "Stamp", Color.white, "stamp_unresolved");
            stamp.rectTransform.Box(new Vector2(1, 1), new Vector2(330, 112), new Vector2(-30, -40)).Rot(-8f);
            // buttons under the record
            var row = UIKit.Node("Buttons", bg.transform);
            row.Box(new Vector2(0, 0.5f), new Vector2(860, 64), new Vector2(150, -290));
            UIKit.HLayout(row.gameObject, 18);
            UIKit.Btn(row, "Retry", "마지막 저장에서 다시", 24, () => Finish(retryFromSave), UIKit.PaperC, UIKit.InkC);
            UIKit.Btn(row, "Title", "타이틀로", 24, () => Finish(toTitle), UIKit.Charcoal2.A(0.96f), UIKit.TextC);
            collapseRoot.transform.SetAsLastSibling();
            GameUI.I.Glitch(0.5f);
        }

        void Finish(Action a)
        {
            if (collapseRoot != null) UnityEngine.Object.Destroy(collapseRoot);
            collapseRoot = null;
            GameInput.PopLock(); GameInput.PopCursor();
            a?.Invoke();
        }

        /// <summary>Playtest: press one of the collapse buttons (0 = retry from save, 1 = title).</summary>
        public void TestCollapseButton(int i)
        {
            if (collapseRoot == null) return;
            var bs = collapseRoot.GetComponentsInChildren<Button>();
            if (i < bs.Length) bs[i].onClick.Invoke();
        }
    }
}
