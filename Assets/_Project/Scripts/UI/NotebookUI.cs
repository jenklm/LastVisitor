using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>
    /// CASE FILE — the investigation notebook.
    ///   사건 보드: pinned cards (people polaroids, evidence, statements, memories, deductions) with red strings
    ///   증거 / 진술/목격: readable lists
    ///   타임라인: lanes per person over the episode's own hours, claims vs facts, contradictions
    ///   인물: profiles
    /// Right side: the selected record (paper sheet) with 연결하기 / 제시하기.
    /// Also used as a picker for "증거 제시" and the final report.
    /// </summary>
    public class NotebookUI
    {
        readonly GameObject root;
        readonly RectTransform area, detail, tabsRow;
        readonly Text header, status, dTag, dTitle, dMeta, dBody;
        readonly Image dImage, dStamp, dPhoto, dPhotoImg, dClip; readonly Text dPhotoCap;
        string personSel;
        readonly Button connectBtn, actionBtn, reportBtn;
        readonly List<Button> tabButtons = new List<Button>();

        static readonly string[] TabNames = { "사건 보드", "증거", "진술 · 목격", "타임라인", "인물" };
        static readonly string[] TabTags = { "BOARD", "EVIDENCE", "STATEMENTS", "TIMELINE", "PEOPLE" };

        int tab;
        string selected, connectFirst;
        bool picker; Action<string> onPick; Action onCancel;
        public bool IsOpen => root.activeSelf;
        int openedFrame;

        CaseManager cm => CaseManager.I;
        /// <summary>Automated playtest: item the picker returns immediately (null = cancel).</summary>
        public static bool AutoMode; public static string AutoPick;

        public NotebookUI(RectTransform parent)
        {
            var bg = UIKit.Img(parent, "CaseFile", UIKit.Charcoal.A(0.97f), null, true);
            bg.rectTransform.Fill();
            root = bg.gameObject;

            // header
            var tag = UIKit.Tag(root.transform, "Archive", $"ARCHIVE NO. {UIKit.EpNo}  ·  {UIKit.EpPlace}  ·  CASE FILE", 16, UIKit.RedBright);
            tag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(64, -54), new Vector2(-64, -30));
            header = UIKit.Label(root.transform, "Header", "사건 파일", 42, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Display);
            header.rectTransform.Anchor(new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(64, -112), new Vector2(0, -56));
            status = UIKit.Tag(root.transform, "Status", "", 15, UIKit.TextDim, TextAnchor.UpperRight);
            status.rectTransform.Anchor(new Vector2(0.4f, 1), new Vector2(1, 1), new Vector2(0, -100), new Vector2(-64, -66));
            UIKit.Rule(root.transform, "HeaderRule", UIKit.Line, 120, 64, 64);

            // main area (left) and record sheet (right)
            area = UIKit.Node("Area", root.transform).Anchor(new Vector2(0, 0), new Vector2(0.69f, 1), new Vector2(64, 110), new Vector2(-12, -136));
            area.gameObject.AddComponent<RectMask2D>();
            detail = UIKit.Img(root.transform, "Record", Color.white, "paper").rectTransform;
            detail.Anchor(new Vector2(0.69f, 0), new Vector2(1, 1), new Vector2(12, 110), new Vector2(-64, -136));
            UIKit.DropShadow(detail.GetComponent<Image>(), 10, 0.6f);
            UIKit.TapeOn(detail, 0, -3, 140);
            dTag = UIKit.Tag(detail, "Tag", "", 15, UIKit.RedC);
            dTag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -64), new Vector2(-34, -40));
            dTitle = UIKit.Label(detail, "Title", "", 30, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Display);
            dTitle.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -150), new Vector2(-34, -68));
            dImage = UIKit.Img(detail, "Image", Color.white);
            dImage.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -400), new Vector2(-34, -160));
            dImage.preserveAspect = true;
            // clipped photograph (people pages)
            dPhoto = UIKit.Img(detail, "PhotoFrame", Color.white, "photo_frame");
            dPhoto.rectTransform.Box(new Vector2(1, 1), new Vector2(168, 206), new Vector2(-30, -66)).Rot(2.5f);
            UIKit.DropShadow(dPhoto, 6, 0.5f);
            dPhotoImg = UIKit.Img(dPhoto.transform, "Photo", Color.white);
            dPhotoImg.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(9, 30), new Vector2(-9, -9));
            dPhotoImg.preserveAspect = true;
            dPhotoCap = UIKit.Label(dPhoto.transform, "Cap", "", 13, UIKit.InkC.A(0.75f), TextAnchor.MiddleCenter, UIKit.Hand);
            dPhotoCap.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(6, 4), new Vector2(-6, 28));
            dClip = UIKit.Img(dPhoto.transform, "Clip", Color.white, "clip");
            dClip.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(118, 36), new Vector2(-34, 16)).Rot(-5);
            dPhoto.gameObject.SetActive(false);
            dStamp = UIKit.Img(detail, "Stamp", Color.white, "stamp_suspect");
            dStamp.rectTransform.Box(new Vector2(1, 0), new Vector2(300, 98), new Vector2(-20, 110)).Rot(-9);
            dStamp.gameObject.SetActive(false);
            dMeta = UIKit.Tag(detail, "Meta", "", 15, UIKit.InkC.A(0.65f));
            dMeta.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -438), new Vector2(-34, -408));
            dBody = UIKit.Label(detail, "Body", "", 21, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Serif);
            dBody.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(34, 96), new Vector2(-34, -446));
            dBody.lineSpacing = UIKit.LS(1.3f);
            var dBtns = UIKit.Node("Buttons", detail).Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 26), new Vector2(-30, 80));
            UIKit.HLayout(dBtns.gameObject, 10);
            connectBtn = UIKit.Btn(dBtns, "Connect", "연결하기", 20, OnConnect, UIKit.InkC.A(0.92f), UIKit.PaperC);
            actionBtn = UIKit.Btn(dBtns, "Action", "이것을 제시한다", 20, OnAction, UIKit.RedC, UIKit.TextC);

            // bottom tabs
            tabsRow = UIKit.Node("Tabs", root.transform).Anchor(new Vector2(0, 0), new Vector2(0.69f, 0), new Vector2(64, 30), new Vector2(-12, 88));
            UIKit.HLayout(tabsRow.gameObject, 6);
            for (int i = 0; i < TabNames.Length; i++)
            {
                int idx = i;
                var b = UIKit.Btn(tabsRow, "Tab" + i, $"<size=13><color=#{UIKit.HexOf(UIKit.TextDim)}>{TabTags[i]}</color></size>\n{TabNames[i]}", 19, () => SetTab(idx), UIKit.Charcoal2);
                tabButtons.Add(b);
            }
            var side = UIKit.Node("Side", root.transform).Anchor(new Vector2(0.69f, 0), new Vector2(1, 0), new Vector2(12, 30), new Vector2(-64, 88));
            UIKit.HLayout(side.gameObject, 6);
            UIKit.Btn(side, "Hint", "힌트", 19, () => GameUI.I.ShowHint(cm.CurrentHint()), UIKit.Charcoal2, UIKit.TealC);
            reportBtn = UIKit.Btn(side, "Report", "최종 보고서", 19, () => { Close(); cm.Apply("deduction"); }, UIKit.Charcoal2, UIKit.RedBright);
            UIKit.Btn(side, "Close", "닫기  TAB", 19, Cancel, UIKit.Charcoal2);

            root.SetActive(false);
        }

        // ------------------------------------------------------------ open / close
        public void Open() { picker = false; connectFirst = null; Show(); }
        public void TestOpen(int t) { tab = t; if (!root.activeSelf) Open(); else SetTab(t); }
        public void TestPerson(string pid) { ShowPerson(pid); }
        public void TestClose() { Close(); }

        public void OpenPicker(string title, Action<string> pick, Action cancel)
        {
            if (AutoMode) { if (AutoPick != null && cm.Has(AutoPick)) pick(AutoPick); else cancel(); return; }
            picker = true; onPick = pick; onCancel = cancel; connectFirst = null;
            if (tab > 2) tab = 0;
            Show();
            header.text = title;
        }

        void Show()
        {
            if (!root.activeSelf) { GameInput.PushLock(); GameInput.PushCursor(); }
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            header.text = "사건 파일";
            selected = null;
            openedFrame = Time.frameCount;
            AudioManager.Play2D("sfx_page", 0.7f);
            reportBtn.gameObject.SetActive(!picker && cm.Phase == Phase.Investigation);
            SetTab(tab);
        }

        void Close()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            GameInput.PopLock(); GameInput.PopCursor();
        }

        void Cancel()
        {
            Close();
            if (picker) { picker = false; var c = onCancel; onCancel = null; onPick = null; c?.Invoke(); }
        }

        public void Tick()
        {
            if (!root.activeSelf) return;
            if (Time.frameCount > openedFrame && (GameInput.Notebook || GameInput.Pause)) Cancel();
        }

        // ------------------------------------------------------------ tabs
        void SetTab(int i)
        {
            tab = i;
            for (int k = 0; k < tabButtons.Count; k++)
            {
                tabButtons[k].GetComponent<Image>().color = k == i ? UIKit.RedC.A(0.9f) : UIKit.Charcoal2;
                tabButtons[k].gameObject.SetActive(!picker || k <= 2);
            }
            Refresh();
        }

        void Refresh()
        {
            UIKit.Clear(area);
            status.text = connectFirst != null
                ? $"<color=#{UIKit.HexOf(UIKit.RedBright)}>연결할 두 번째 기록을 고르세요</color>"
                : $"증거 {cm.CountType("evidence")}   진술 {cm.CountType("testimony")}   목격 {cm.CountType("experience")}   추론 {cm.CountType("deduction")}";
            switch (tab)
            {
                case 0: BuildBoard(); break;
                case 1: BuildList(new[] { "evidence", "world" }); break;
                case 2: BuildList(new[] { "testimony", "experience", "deduction" }); break;
                case 3: BuildTimeline(); break;
                default: BuildPeople(); break;
            }
            if (tab == 4 && personSel != null) FillPerson(personSel);
            else if (selected != null && cm.Has(selected)) ShowItem(selected); else ClearDetail();
        }

        // ------------------------------------------------------------ BOARD
        readonly Dictionary<string, RectTransform> cardPos = new Dictionary<string, RectTransform>();

        void BuildBoard()
        {
            cardPos.Clear();
            var board = UIKit.Img(area, "Board", Color.white, "board_map"); board.rectTransform.Fill();
            BoardProgress();
            var strings = UIKit.Node("Strings", area).Fill();
            var cards = UIKit.Node("Cards", area).Fill();
            // the area is anchored (0,0)-(0.69,1) with 64/12 and 110/136 margins on a 1920x1080 reference canvas;
            // its rect is not reliable on the first layout pass, so derive the size from the anchors
            float W = 0.69f * 1920f - 76f, H = 1080f - 246f;

            // people row (polaroids)
            var people = new List<NpcDef>();
            foreach (var p in cm.Data.npcs) if (p.id != "stranger" || cm.HasFlag("met_stranger")) people.Add(p);
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                float x = (i + 0.5f) / people.Count * W - W / 2;
                var c = PersonCard(cards, p, new Vector2(x, H / 2 - 120), Hash(p.id) % 7 - 3);
                cardPos["npc:" + p.id] = c;
            }

            // records grid
            var ids = new List<string>();
            foreach (var t in new[] { "evidence", "world", "testimony", "experience", "deduction" })
                foreach (var id in cm.Collected) { var it = cm.Item(id); if (it != null && it.type == t) ids.Add(id); }
            int cols = 7;
            float cw = W / cols, top = H / 2 - 270;
            int rows = Mathf.Max(1, Mathf.CeilToInt(ids.Count / (float)cols));
            float rh = Mathf.Min(170f, (H - 350f) / rows);
            for (int i = 0; i < ids.Count; i++)
            {
                int r = i / cols, cc = i % cols;
                float jitterX = (Hash(ids[i]) % 21) - 10, jitterY = (Hash(ids[i] + "y") % 17) - 8;
                var pos = new Vector2(-W / 2 + cw * (cc + 0.5f) + jitterX, top - r * rh + jitterY);
                cardPos[ids[i]] = RecordCard(cards, cm.Item(ids[i]), pos, (Hash(ids[i]) % 9) - 4, Mathf.Clamp(rh / 165f, 0.7f, 1f));
            }

            // red strings: deductions → the records they were built from; people → their statements (faint)
            foreach (var d in cm.Data.deductions)
            {
                if (!cm.Has(d.result) || !cardPos.TryGetValue(d.result, out var dc)) continue;
                foreach (var src in d.a) if (cardPos.TryGetValue(src, out var a)) DrawString(strings, a, dc, UIKit.RedC, 3f);
                foreach (var src in d.b) if (cardPos.TryGetValue(src, out var b)) DrawString(strings, b, dc, UIKit.RedC, 3f);
            }
            foreach (var id in ids)
            {
                var it = cm.Item(id);
                if (it.type == "testimony" && cardPos.TryGetValue("npc:" + it.person, out var pc)) DrawString(strings, pc, cardPos[id], UIKit.PaperDim.A(0.25f), 1.5f);
            }
            if (connectFirst != null && cardPos.TryGetValue(connectFirst, out var cf))
            {
                var ring = UIKit.Img(cards, "Selecting", UIKit.RedBright.A(0.9f), "ring");
                ring.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(200, 200), cf.anchoredPosition);
            }
            if (ids.Count == 0)
            {
                var empty = UIKit.Label(cards, "Empty", "아직 보드에 붙일 기록이 없다.\n현장을 조사하고, 사람들의 이야기를 들어 보자.", 24, UIKit.TextDim, TextAnchor.MiddleCenter, UIKit.Serif);
                empty.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(900, 200), new Vector2(0, -80));
            }
        }

        /// <summary>Category progress chips (단서, 진술, 목격, 인물 파일, 추론) like an investigation hub.</summary>
        void BoardProgress()
        {
            var row = UIKit.Node("Progress", area).Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 12), new Vector2(-16, 58));
            UIKit.HLayout(row.gameObject, 10);
            int Total(string t) { int n = 0; foreach (var it in cm.Data.items) if (it.type == t) n++; return Mathf.Max(1, n); }
            int met = 0; foreach (var p in cm.Data.npcs) if (p.id != "stranger" || cm.HasFlag("met_stranger")) met++;
            var cats = new (string icon, string name, int have, int total)[] {
                ("icon_evidence", "단서", cm.CountType("evidence"), Total("evidence")),
                ("icon_statement", "진술", cm.CountType("testimony"), Total("testimony")),
                ("icon_eye", "목격", cm.CountType("experience"), Total("experience")),
                ("icon_person", "인물 파일", met, cm.Data.npcs.Length),
                ("icon_link", "추론", cm.CountType("deduction"), Total("deduction")) };
            foreach (var c in cats)
            {
                var chip = UIKit.Img(row, "Chip", UIKit.Charcoal.A(0.82f));
                var ic = UIKit.Img(chip.transform, "Icon", UIKit.PaperC, c.icon);
                ic.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(26, 26), new Vector2(12, 0));
                int pct = Mathf.RoundToInt(100f * c.have / c.total);
                var t = UIKit.Label(chip.transform, "T", $"{c.name}  <color=#{UIKit.HexOf(UIKit.TextDim)}>진행도</color> <color=#{UIKit.HexOf(UIKit.RedBright)}>{pct}%</color>", 16, UIKit.TextC, TextAnchor.MiddleLeft);
                t.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(46, 0), new Vector2(-6, 0));
                var bar = UIKit.Img(chip.transform, "Bar", UIKit.Line); bar.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(46, 6), new Vector2(-12, 9));
                var fill = UIKit.Img(bar.transform, "Fill", UIKit.RedC); fill.rectTransform.Anchor(Vector2.zero, new Vector2(Mathf.Clamp01(c.have / (float)c.total), 1), Vector2.zero, Vector2.zero);
            }
        }

        static int Hash(string s) { unchecked { int h = 23; foreach (var ch in s) h = h * 31 + ch; return Mathf.Abs(h); } }

        RectTransform PersonCard(RectTransform parent, NpcDef p, Vector2 pos, float rot)
        {
            var card = UIKit.Img(parent, "P_" + p.id, UIKit.PaperC, null, true);
            card.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(132, 160), pos).Rot(rot);
            UIKit.DropShadow(card, 8, 0.6f);
            var ph = UIKit.Img(card.transform, "Photo", Color.white, UIKit.CharImg("portrait", p.id));
            ph.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(8, 34), new Vector2(-8, -8));
            ph.preserveAspect = true;
            var nm = UIKit.Label(card.transform, "Name", p.name, 17, UIKit.InkC, TextAnchor.MiddleCenter, UIKit.Serif);
            nm.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(4, 4), new Vector2(-4, 32));
            UIKit.PinOn(card.transform, 0);
            if (p.id == "victim")
            {
                var x = UIKit.Tag(card.transform, "Mark", "VICTIM", 13, UIKit.RedC, TextAnchor.UpperRight);
                x.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -22), new Vector2(-10, -8));
            }
            var pid = p.id;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => { tab = 4; SetTab(4); ShowPerson(pid); });
            return card.rectTransform;
        }

        RectTransform RecordCard(RectTransform parent, ItemDef it, Vector2 pos, float rot, float scale)
        {
            bool isEv = it.type == "evidence" || it.type == "world";
            Color bg = it.type == "experience" ? UIKit.Charcoal2 : it.type == "testimony" ? UIKit.Hex("CFC3A4") : UIKit.PaperC;
            var card = UIKit.Img(parent, "C_" + it.id, bg, it.type == "experience" ? "card_dark" : (it.type == "testimony" ? "paper_old" : "paper"), true);
            if (it.type == "experience") card.color = Color.white;
            card.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(160, 150), pos).Rot(rot);
            card.rectTransform.localScale = Vector3.one * scale;
            UIKit.DropShadow(card, 7, 0.6f);
            if (it.type == "deduction")
            {
                var o = card.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.RedC; o.effectDistance = new Vector2(3, -3);
            }
            if (it.type == "experience")
            {
                var o = card.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.TealC; o.effectDistance = new Vector2(2, -2);
            }
            Color ink = it.type == "experience" ? UIKit.TextC : UIKit.InkC;
            var tg = UIKit.Tag(card.transform, "Tag", it.id + "  " + (it.type == "testimony" ? "진술" : it.type == "experience" ? "MEMORY" : it.type == "deduction" ? "추론" : "증거"), 12,
                               it.type == "experience" ? UIKit.TealC : UIKit.RedC);
            tg.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -22), new Vector2(-8, -6));
            var spr = UIKit.Spr(it.image);
            float textTop = -24;
            if (spr != null && isEv)
            {
                var im = UIKit.Img(card.transform, "Img", Color.white); im.sprite = spr; im.preserveAspect = true;
                im.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -96), new Vector2(-8, -24));
                textTop = -98;
            }
            else if (it.type == "testimony" && spr != null)
            {
                var im = UIKit.Img(card.transform, "Img", Color.white); im.sprite = spr; im.preserveAspect = true;
                im.rectTransform.Box(new Vector2(1, 1), new Vector2(40, 48), new Vector2(-8, -24));
            }
            var tt = UIKit.Label(card.transform, "Title", it.title, 14, ink, TextAnchor.UpperLeft, UIKit.Serif);
            tt.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(10, 8), new Vector2(it.type == "testimony" ? -50 : -8, textTop));
            tt.lineSpacing = UIKit.LS(1.05f);
            if (it.type == "evidence") UIKit.TapeOn(card.transform, 0, rot * -1.5f, 70); else UIKit.PinOn(card.transform, 0);
            var id = it.id;
            card.gameObject.AddComponent<Button>().onClick.AddListener(() => Select(id));
            return card.rectTransform;
        }

        static void DrawString(RectTransform parent, RectTransform a, RectTransform b, Color c, float th)
        {
            Vector2 pa = a.anchoredPosition + new Vector2(0, a.sizeDelta.y * 0.42f * a.localScale.y);
            Vector2 pb = b.anchoredPosition + new Vector2(0, b.sizeDelta.y * 0.42f * b.localScale.y);
            var d = pb - pa;
            var line = UIKit.Img(parent, "String", c);
            var r = line.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0, 0.5f);
            r.sizeDelta = new Vector2(d.magnitude, th);
            r.anchoredPosition = pa;
            r.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            if (c.a > 0.5f) UIKit.DropShadow(line, 2, 0.5f);
        }

        // ------------------------------------------------------------ LISTS
        void BuildList(string[] types)
        {
            var listRoot = UIKit.Node("ListRoot", area).Fill();
            var content = UIKit.ScrollList(listRoot, "List", out _, 6);
            ((RectTransform)content.parent.parent).Fill();
            int n = 0;
            foreach (var t in types)
                foreach (var id in cm.Collected)
                {
                    var it = cm.Item(id);
                    if (it == null || it.type != t) continue;
                    n++;
                    var row = UIKit.Img(content, "Row", id == selected || id == connectFirst ? UIKit.RedC.A(0.35f) : UIKit.Charcoal2, null, true);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 78;
                    var ic = UIKit.Img(row.transform, "Icon", t == "experience" ? UIKit.TealC : t == "deduction" ? UIKit.RedBright : UIKit.PaperDim,
                                       t == "testimony" ? "icon_statement" : t == "experience" ? "icon_eye" : t == "deduction" ? "icon_link" : "icon_evidence");
                    ic.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(34, 34), new Vector2(22, 0));
                    var tg = UIKit.Tag(row.transform, "Id", it.id + (string.IsNullOrEmpty(it.time) ? "" : "   " + it.time), 14, UIKit.TextDim);
                    tg.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(76, -28), new Vector2(-16, -8));
                    var tl = UIKit.Label(row.transform, "Title", it.title, 23, UIKit.TextC);
                    tl.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(76, 8), new Vector2(-16, -30));
                    var idx = id;
                    row.gameObject.AddComponent<Button>().onClick.AddListener(() => Select(idx));
                    var hv = row.gameObject.AddComponent<UIHover>(); hv.label = tl; hv.normalColor = UIKit.TextC; hv.hoverColor = UIKit.PaperC;
                }
            if (n == 0)
            {
                var e = UIKit.Label(content, "Empty", "아직 기록이 없다.", 22, UIKit.TextDim, TextAnchor.MiddleCenter, UIKit.Serif);
                e.gameObject.AddComponent<LayoutElement>().preferredHeight = 120;
            }
        }

        // ------------------------------------------------------------ TIMELINE
        static readonly string[] Ep01Lanes = { "victim", "manager", "guest", "cleaner", "player" };
        /// <summary>Timeline rows: EP.01 keeps its fixed order; later cases use the victim, then every NPC that appears in the case timeline, then the player.</summary>
        string[] Lanes
        {
            get
            {
                if (cm == null || cm.Data == null || cm.Data.caseId == "ep01" || cm.Data.timeline == null) return Ep01Lanes;
                var l = new System.Collections.Generic.List<string> { "victim" };
                foreach (var n in cm.Data.npcs)
                {
                    if (n.id == "victim" || n.id == "stranger" || l.Contains(n.id)) continue;
                    foreach (var e in cm.Data.timeline) if (e.person == n.id) { l.Add(n.id); break; }
                }
                l.Add("player");
                return l.ToArray();
            }
        }

        /// <summary>True when the episode's night runs past midnight from the evening (times before noon count as the next day).</summary>
        static bool wrapDay;
        static float Minutes(string t)
        {
            if (string.IsNullOrEmpty(t) || !t.Contains(":")) return -1;
            var p = t.Split(':');
            int.TryParse(p[0], out var h); int.TryParse(p[1], out var m);
            float r = h * 60 + m;
            if (wrapDay && r < 720) r += 1440;
            return r;
        }

        /// <summary>Time axis of the current episode, from its own timeline (each night has its own hours).</summary>
        (float t0, float t1, string crime) TimeRange()
        {
            var raw = new List<string>();
            foreach (var e in cm.Data.timeline) { if (!string.IsNullOrEmpty(e.t)) raw.Add(e.t); if (!string.IsNullOrEmpty(e.t2)) raw.Add(e.t2); }
            var h0 = cm.Item("H00"); string crime = h0 != null && !string.IsNullOrEmpty(h0.time) ? h0.time : "";
            if (crime != "") raw.Add(crime);
            foreach (var f in FlashbackDirector.Available(cm)) raw.Add(f.time);
            wrapDay = false;
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var t in raw) { float m = Minutes(t); if (m < 0) continue; lo = Mathf.Min(lo, m); hi = Mathf.Max(hi, m); }
            if (hi - lo > 720f) wrapDay = true;           // e.g. 23:40 … 00:30
            lo = float.MaxValue; hi = float.MinValue;
            foreach (var t in raw) { float m = Minutes(t); if (m < 0) continue; lo = Mathf.Min(lo, m); hi = Mathf.Max(hi, m); }
            if (lo == float.MaxValue) { lo = 20 * 60 + 30; hi = 21 * 60 + 30; }
            float t0 = Mathf.Floor((lo - 5f) / 15f) * 15f, t1 = Mathf.Ceil((hi + 5f) / 15f) * 15f;
            if (t1 - t0 < 60f) t1 = t0 + 60f;
            return (t0, t1, crime);
        }

        bool Unlocked(TimelineDef e)
        {
            if (string.IsNullOrEmpty(e.item)) return true;
            if (e.item == "phase") return cm.Phase >= Phase.Incident;
            return cm.Has(e.item);
        }

        void BuildTimeline()
        {
            var bg = UIKit.Img(area, "TLBg", Color.white, "card_dark"); bg.rectTransform.Fill();
            // the area is anchored (0,0)-(0.69,1) with 64/12 and 110/136 margins on a 1920x1080 reference canvas;
            // its rect is not reliable on the first layout pass, so derive the size from the anchors
            float W = 0.69f * 1920f - 76f, H = 1080f - 246f;
            float left = 200, right = 40, topY = 70, laneH = (H - topY - 60) / Lanes.Length;
            var range = TimeRange();
            float t0 = range.t0, t1 = range.t1;
            float axisSpan = t1 - t0, step = axisSpan > 150f ? 10f : 5f, majorStep = axisSpan > 150f ? 30f : 15f;
            Func<float, float> X = m => left + (m - t0) / (t1 - t0) * (W - left - right);
            var lay = UIKit.Node("TL", area).Fill();

            // time grid
            for (float m = t0; m <= t1 + 0.1f; m += step)
            {
                bool major = Mathf.Abs(m % majorStep) < 0.1f;
                var g = UIKit.Img(lay, "Grid", UIKit.Line.A(major ? 0.9f : 0.35f));
                g.rectTransform.anchorMin = g.rectTransform.anchorMax = new Vector2(0, 1); g.rectTransform.pivot = new Vector2(0.5f, 1);
                g.rectTransform.sizeDelta = new Vector2(1, H - topY + 10); g.rectTransform.anchoredPosition = new Vector2(X(m), -topY + 10);
                if (major)
                {
                    var lab = UIKit.Tag(lay, "T", $"{(int)(m / 60) % 24:00}:{(int)(m % 60):00}", 15, UIKit.TextDim, TextAnchor.LowerCenter);
                    lab.rectTransform.anchorMin = lab.rectTransform.anchorMax = new Vector2(0, 1); lab.rectTransform.pivot = new Vector2(0.5f, 0);
                    lab.rectTransform.sizeDelta = new Vector2(80, 26); lab.rectTransform.anchoredPosition = new Vector2(X(m), -topY + 14);
                }
            }
            // crime time marker
            if (cm.Has("H00") && range.crime != "")
            {
                var ct = UIKit.Img(lay, "Crime", UIKit.RedC.A(0.8f));
                ct.rectTransform.anchorMin = ct.rectTransform.anchorMax = new Vector2(0, 1); ct.rectTransform.pivot = new Vector2(0.5f, 1);
                ct.rectTransform.sizeDelta = new Vector2(2, H - topY + 10); ct.rectTransform.anchoredPosition = new Vector2(X(Minutes(range.crime)), -topY + 10);
                var cl = UIKit.Tag(lay, "CrimeL", range.crime + "  추정 범행 시각", 13, UIKit.RedBright);
                cl.rectTransform.anchorMin = cl.rectTransform.anchorMax = new Vector2(0, 0); cl.rectTransform.pivot = new Vector2(0, 0);
                cl.rectTransform.sizeDelta = new Vector2(220, 22); cl.rectTransform.anchoredPosition = new Vector2(X(Minutes(range.crime)) + 6, 14);
            }

            bool proven = cm.Has("D1");
            for (int li = 0; li < Lanes.Length; li++)
            {
                string lane = Lanes[li];
                float y = -topY - laneH * li - laneH / 2;
                var stripe = UIKit.Img(lay, "Lane", li % 2 == 0 ? Color.white.A(0.025f) : Color.clear);
                stripe.rectTransform.anchorMin = new Vector2(0, 1); stripe.rectTransform.anchorMax = new Vector2(1, 1); stripe.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                stripe.rectTransform.sizeDelta = new Vector2(0, laneH); stripe.rectTransform.anchoredPosition = new Vector2(0, y);
                // lane label
                var spr = UIKit.Portrait(lane);
                if (spr != null)
                {
                    var ph = UIKit.Img(lay, "Face", Color.white); ph.sprite = spr; ph.preserveAspect = true;
                    ph.rectTransform.anchorMin = ph.rectTransform.anchorMax = new Vector2(0, 1); ph.rectTransform.pivot = new Vector2(0, 0.5f);
                    ph.rectTransform.sizeDelta = new Vector2(46, 56); ph.rectTransform.anchoredPosition = new Vector2(18, y);
                }
                var nm = UIKit.Label(lay, "Lane", lane == "player" ? "나 (방문자)" : cm.SpeakerName(lane), 19, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Serif);
                nm.rectTransform.anchorMin = nm.rectTransform.anchorMax = new Vector2(0, 1); nm.rectTransform.pivot = new Vector2(0, 0.5f);
                nm.rectTransform.sizeDelta = new Vector2(140, 40); nm.rectTransform.anchoredPosition = new Vector2(72, y);

                // claims first (spans), then facts
                var claims = new List<TimelineDef>();
                foreach (var e in cm.Data.timeline) if (e.person == lane && e.kind == "claim" && Unlocked(e)) claims.Add(e);
                foreach (var e in claims)
                {
                    float x0 = X(Minutes(e.t)), x1 = X(Minutes(string.IsNullOrEmpty(e.t2) ? e.t : e.t2));
                    var bar = UIKit.Img(lay, "Claim", UIKit.PaperC.A(0.08f), null, true);
                    bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0, 1); bar.rectTransform.pivot = new Vector2(0, 0.5f);
                    bar.rectTransform.sizeDelta = new Vector2(Mathf.Max(x1 - x0, 90f), laneH * 0.22f); bar.rectTransform.anchoredPosition = new Vector2(x0, y - laneH * 0.33f);   // lower band of the lane
                    var o = bar.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.PaperDim.A(0.8f); o.effectDistance = new Vector2(1.5f, -1.5f);
                    var ct = UIKit.Label(bar.transform, "Text", $"<color=#{UIKit.HexOf(UIKit.TextDim)}>주장</color>  {e.place}", 13, UIKit.PaperC, TextAnchor.MiddleLeft);
                    ct.rectTransform.Fill(4); ct.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                    var it = e.item; bar.gameObject.AddComponent<Button>().onClick.AddListener(() => Select(it));
                }
                // facts: sorted by time, each label goes to the first of three rows where it does not touch the previous one
                var facts = new List<TimelineDef>();
                foreach (var e in cm.Data.timeline) if (e.person == lane && e.kind != "claim" && Unlocked(e)) facts.Add(e);
                facts.Sort((a, b) => Minutes(a.t).CompareTo(Minutes(b.t)));
                var rowEnd = new float[] { -999f, -999f, -999f };
                foreach (var e in facts)
                {
                    float m = Minutes(e.t), x = X(m);
                    bool contradicts = false;
                    foreach (var c in claims)
                        if (m >= Minutes(c.t) && m <= Minutes(string.IsNullOrEmpty(c.t2) ? c.t : c.t2) && e.place != c.place) contradicts = true;
                    string lblText = $"<size=12><color=#{UIKit.HexOf(UIKit.TextDim)}>{e.t}</color></size> {e.place}" +
                                     (contradicts ? (proven ? $"  <color=#{UIKit.HexOf(UIKit.RedBright)}>■ 모순</color>" : "  <color=#B9B1A3>?</color>") : "");
                    float estW = Mathf.Min(250f, 30f + e.place.Length * 13.5f + (contradicts ? 40f : 0f));
                    int row = 0; while (row < 2 && rowEnd[row] > x - 6f) row++;
                    if (rowEnd[row] > x - 6f) { row = 0; for (int r = 1; r < 3; r++) if (rowEnd[r] < rowEnd[row]) row = r; }
                    rowEnd[row] = x + 14f + estW;
                    float yy = y + laneH * 0.3f - row * laneH * 0.2f;
                    if (!string.IsNullOrEmpty(e.t2))
                    {
                        var span = UIKit.Img(lay, "Span", UIKit.TealC.A(0.35f));
                        span.rectTransform.anchorMin = span.rectTransform.anchorMax = new Vector2(0, 1); span.rectTransform.pivot = new Vector2(0, 0.5f);
                        span.rectTransform.sizeDelta = new Vector2(X(Minutes(e.t2)) - x, 4); span.rectTransform.anchoredPosition = new Vector2(x, yy - 11);
                    }
                    Color col = e.kind == "witness" ? UIKit.TealC : UIKit.PaperC;
                    if (contradicts) col = proven ? UIKit.RedBright : UIKit.PaperC;
                    var dot = UIKit.Img(lay, "Dot", col, "dot", true);
                    dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0, 1);
                    dot.rectTransform.sizeDelta = new Vector2(16, 16); dot.rectTransform.anchoredPosition = new Vector2(x, yy);
                    var lbl = UIKit.Label(lay, "Lbl", lblText, 14, UIKit.TextC, TextAnchor.MiddleLeft);
                    lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0, 1); lbl.rectTransform.pivot = new Vector2(0, 0.5f);
                    lbl.rectTransform.sizeDelta = new Vector2(estW, 26); lbl.rectTransform.anchoredPosition = new Vector2(x + 12, yy);
                    lbl.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                    var lblBg = UIKit.Img(lay, "LblBg", UIKit.Charcoal.A(0.72f)); lblBg.raycastTarget = false;     // keeps labels readable over grid lines
                    lblBg.rectTransform.anchorMin = lblBg.rectTransform.anchorMax = new Vector2(0, 1); lblBg.rectTransform.pivot = new Vector2(0, 0.5f);
                    lblBg.rectTransform.sizeDelta = new Vector2(estW + 4f, 22); lblBg.rectTransform.anchoredPosition = new Vector2(x + 10, yy);
                    lblBg.transform.SetSiblingIndex(lbl.transform.GetSiblingIndex());
                    if (!string.IsNullOrEmpty(e.item) && e.item != "phase") { var it = e.item; dot.gameObject.AddComponent<Button>().onClick.AddListener(() => Select(it)); }
                }
            }
            // 과거 장면 재구성: replay buttons under the time axis
            var fbs = FlashbackDirector.Available(cm);
            if (fbs.Count > 0 && FlashbackDirector.I != null)
            {
                var fbT = UIKit.Tag(lay, "FbTag", "RECONSTRUCTION  ·  장면 재구성", 12, UIKit.RedBright).Spaced(3f);
                fbT.rectTransform.anchorMin = fbT.rectTransform.anchorMax = new Vector2(0, 0); fbT.rectTransform.pivot = new Vector2(0, 0);
                fbT.rectTransform.sizeDelta = new Vector2(240, 20); fbT.rectTransform.anchoredPosition = new Vector2(18, 42);
                foreach (var f in fbs)
                {
                    float fx = X(Minutes(f.time));
                    var b = UIKit.Img(lay, "Fb_" + f.id, Color.white, "paper", true);
                    b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(0, 0); b.rectTransform.pivot = new Vector2(0.5f, 0);
                    b.rectTransform.sizeDelta = new Vector2(118, 30); b.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(fx, left + 60, W - 70), 44);
                    UIKit.DropShadow(b, 4, 0.5f);
                    var l = UIKit.Label(b.transform, "L", $"▶  {f.time}", 14, UIKit.InkC, TextAnchor.MiddleCenter, UIKit.Mono);
                    l.rectTransform.Fill();
                    string fid = f.id;
                    b.gameObject.AddComponent<Button>().onClick.AddListener(() => { Close(); FlashbackDirector.I.Play(fid); });
                    b.gameObject.AddComponent<UIHover>().label = l;
                }
            }
            var legend = UIKit.Tag(lay, "Legend", $"<color=#{UIKit.HexOf(UIKit.TealC)}>●</color> 직접 목격   ● 기록·증언   □ 본인 주장" +
                                   (proven ? $"   <color=#{UIKit.HexOf(UIKit.RedBright)}>■ 모순 확인</color>" : "   ? 주장과 어긋나는 기록"), 14, UIKit.TextDim, TextAnchor.UpperLeft);
            legend.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -30), new Vector2(0, -8));
        }

        // ------------------------------------------------------------ PEOPLE
        void BuildPeople()
        {
            var people = new List<NpcDef>();
            foreach (var p in cm.Data.npcs) if (p.id != "stranger" || cm.HasFlag("met_stranger")) people.Add(p);
            if (personSel == null || !people.Exists(p => p.id == personSel)) personSel = people[0].id;
            var sel = cm.Npc(personSel);
            var lay = UIKit.Node("People", area).Fill();
            var bgm = UIKit.Img(lay, "Bg", Color.white.A(0.6f), "board_map"); bgm.rectTransform.Fill();
            // character select column
            var col = UIKit.Node("Select", lay).Anchor(new Vector2(0, 0), new Vector2(0, 1), new Vector2(14, 14), new Vector2(150, -14));
            UIKit.VLayout(col.gameObject, 10, 0, true);
            var colTag = UIKit.Tag(col, "Tag", "캐릭터 선택", 14, UIKit.TextDim); colTag.gameObject.AddComponent<LayoutElement>().preferredHeight = 22;
            foreach (var p in people)
            {
                var pid = p.id;
                bool on = pid == personSel;
                var card = UIKit.Img(col, "P_" + pid, on ? UIKit.PaperC : UIKit.PaperDim.A(0.75f), null, true);
                card.gameObject.AddComponent<LayoutElement>().preferredHeight = 128;
                var ph = UIKit.Img(card.transform, "Photo", on ? Color.white : new Color(0.7f, 0.7f, 0.7f), UIKit.CharImg("portrait", pid)); ph.preserveAspect = true;
                ph.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(6, 26), new Vector2(-6, -6));
                var nm = UIKit.Label(card.transform, "Name", p.name, 15, UIKit.InkC, TextAnchor.MiddleCenter, UIKit.Serif);
                nm.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(2, 2), new Vector2(-2, 26));
                if (on) { var o = card.gameObject.AddComponent<Outline>(); o.effectColor = UIKit.RedC; o.effectDistance = new Vector2(3, -3); }
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => ShowPerson(pid));
            }
            // spotlight + full body illustration
            var glow = UIKit.Img(lay, "Glow", new Color(1f, 0.9f, 0.75f, 0.28f), "glow");
            glow.rectTransform.Anchor(new Vector2(0.14f, 0.05f), new Vector2(0.62f, 1f), Vector2.zero, Vector2.zero);
            var ill = UIKit.Img(lay, "Illustration", Color.white, UIKit.CharImg("ill", personSel)); ill.preserveAspect = true;
            ill.rectTransform.Anchor(new Vector2(0.13f, 0f), new Vector2(0.6f, 1f), new Vector2(0, 0), new Vector2(0, -6));
            UIKit.DropShadow(ill, 10, 0.55f);
            // name block
            int idx = Array.IndexOf(cm.Data.npcs, sel);
            string subj = personSel == "victim" ? "VICTIM" : personSel == "stranger" ? "SUBJECT ??" : $"SUBJECT {idx + 1:00}";
            var tg = UIKit.Tag(lay, "Subject", subj + "  ·  CHARACTER FILE", 16, UIKit.RedBright);
            tg.rectTransform.Anchor(new Vector2(0.58f, 0.62f), new Vector2(1, 0.66f), Vector2.zero, new Vector2(-10, 0));
            var stars = UIKit.Label(lay, "Stars", Stars(personSel), 26, UIKit.Hex("D6B65C"), TextAnchor.LowerLeft);
            stars.rectTransform.Anchor(new Vector2(0.58f, 0.555f), new Vector2(1, 0.62f), Vector2.zero, new Vector2(-10, 0));
            var nmL = UIKit.Label(lay, "Name", sel.name, 68, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Display);
            nmL.rectTransform.Anchor(new Vector2(0.58f, 0.43f), new Vector2(1, 0.56f), Vector2.zero, new Vector2(-10, 0));
            UIKit.DropShadow(nmL, 4, 0.8f);
            var icon = UIKit.Img(lay, "Mag", UIKit.PaperC, "icon_search");
            icon.rectTransform.Box(new Vector2(1, 0.5f), new Vector2(38, 38), new Vector2(-24, 0.0f));
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.58f + Mathf.Min(0.38f, sel.name.Length * 0.042f), 0.49f);
            var desc = UIKit.Label(lay, "Desc", $"<color=#{UIKit.HexOf(UIKit.PaperDim)}>{sel.role}  ·  {sel.age}</color>\n\n{sel.profile}", 18, UIKit.TextC, TextAnchor.UpperLeft);
            desc.rectTransform.Anchor(new Vector2(0.58f, 0.08f), new Vector2(1, 0.42f), Vector2.zero, new Vector2(-18, 0));
            desc.lineSpacing = UIKit.LS(1.3f);
        }

        static string Stars(string pid)
        {
            int n = pid == "manager" ? 4 : pid == "stranger" ? 5 : pid == "victim" ? 3 : 3;
            return new string('★', n) + $"<color=#5A5248>{new string('★', 5 - n)}</color>";
        }

        int Contradictions(string pid)
        {
            int n = 0;
            foreach (var id in cm.Collected) { var it = cm.Item(id); if (it != null && it.type == "deduction" && it.person == pid) n++; }
            return n;
        }

        void FillPerson(string pid)
        {
            var p = cm.Npc(pid);
            dTag.text = "CHARACTER INFORMATION";
            dTitle.text = p.name;
            dTitle.rectTransform.offsetMax = new Vector2(-214, -68);
            dImage.enabled = false;
            var por = UIKit.Spr(UIKit.CharImg("portrait", pid));
            dPhoto.gameObject.SetActive(por != null);
            dPhotoImg.sprite = por;
            dPhotoCap.text = pid == "stranger" ? "?" : p.name;
            dMeta.text = p.role + (string.IsNullOrEmpty(p.age) ? "" : "  ·  " + p.age);
            dMeta.rectTransform.offsetMax = new Vector2(-214, -158); dMeta.rectTransform.offsetMin = new Vector2(34, -188);
            dBody.rectTransform.offsetMax = new Vector2(-34, -250);
            int st = 0, rec = 0;
            var lines = new System.Text.StringBuilder();
            foreach (var id in cm.Collected)
            {
                var it = cm.Item(id);
                if (it == null || it.person != pid) continue;
                rec++;
                if (it.type == "testimony") { st++; lines.Append("\n◎ ").Append(it.title); }
            }
            int con = Contradictions(pid);
            int trust = Mathf.Clamp(5 - con * 2 - (pid == "stranger" ? 3 : 0), 0, 5);
            string Bar(int v) => $"<color=#{UIKit.HexOf(UIKit.RedC)}>{new string('■', v)}</color><color=#{UIKit.HexOf(UIKit.InkC.A(0.3f))}>{new string('■', 5 - v)}</color>";
            string dim = UIKit.HexOf(UIKit.InkC.A(0.55f));
            var sb = new System.Text.StringBuilder();
            sb.Append(UIKit.Caps("ATTRIBUTE") + "\n");
            sb.Append($"<color=#{dim}>확보한 진술</color>   {st}        <color=#{dim}>관련 기록</color>   {rec}\n");
            sb.Append($"<color=#{dim}>드러난 모순</color>   {con}        <color=#{dim}>신뢰도</color>   {Bar(trust)}\n\n");
            sb.Append(UIKit.Caps("STATEMENTS"));
            sb.Append(st > 0 ? lines.ToString() : $"\n<color=#{dim}>아직 들은 진술이 없다.</color>");
            dBody.text = sb.ToString();
            dStamp.gameObject.SetActive(true);
            dStamp.sprite = UIKit.Spr(pid == "stranger" || pid == "victim" ? "stamp_topsecret" : "stamp_suspect");
            connectBtn.gameObject.SetActive(false);
            actionBtn.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ detail
        void ClearDetail()
        {
            dStamp.gameObject.SetActive(false);
            dPhoto.gameObject.SetActive(false);
            dTitle.rectTransform.offsetMax = new Vector2(-34, -68);
            dTag.text = "RECORD"; dTitle.text = "";
            dImage.enabled = false; dMeta.text = "";
            dBody.text = $"<color=#{UIKit.HexOf(UIKit.InkC.A(0.6f))}>기록을 선택하세요.\n\n두 기록을 '연결하기'로 이으면, 그 사이의 관계가 추론으로 남는다.</color>";
            connectBtn.gameObject.SetActive(false);
            actionBtn.gameObject.SetActive(false);
        }

        void Select(string id)
        {
            if (string.IsNullOrEmpty(id) || !cm.Has(id)) return;
            if (connectFirst != null && id != connectFirst) { TryConnect(connectFirst, id); return; }
            selected = id;
            ShowItem(id);
            if (tab == 0 || tab == 1 || tab == 2) { /* keep layout */ }
        }

        void ShowItem(string id)
        {
            dStamp.gameObject.SetActive(false);
            dPhoto.gameObject.SetActive(false);
            dTitle.rectTransform.offsetMax = new Vector2(-34, -68);
            var it = cm.Item(id);
            dTag.text = it.id + "  ·  " + GameUI.KindLabel(it);
            dTitle.text = it.title;
            var spr = UIKit.Spr(it.image);
            dImage.enabled = spr != null; dImage.sprite = spr;
            float imgH = spr != null ? 240 : 0;
            dImage.rectTransform.offsetMin = new Vector2(34, -160 - imgH);
            string who = string.IsNullOrEmpty(it.person) ? "" : cm.SpeakerName(it.person);
            dMeta.text = string.Join("  ·  ", new List<string> { who, it.time }.FindAll(s => !string.IsNullOrEmpty(s)));
            dMeta.rectTransform.offsetMax = new Vector2(-34, -168 - imgH); dMeta.rectTransform.offsetMin = new Vector2(34, -198 - imgH);
            dBody.rectTransform.offsetMax = new Vector2(-34, -206 - imgH);
            dBody.text = string.IsNullOrEmpty(it.detail) ? it.summary : it.summary + "\n\n" + it.detail;
            connectBtn.gameObject.SetActive(!picker && it.type != "deduction");
            connectBtn.SetLabel(connectFirst == id ? "연결 취소" : "연결하기");
            actionBtn.gameObject.SetActive(picker);
        }

        void ShowPerson(string pid)
        {
            selected = null;
            personSel = pid;
            if (tab != 4) { tab = 4; SetTab(4); } else Refresh();
        }

        void OnConnect()
        {
            if (selected == null) return;
            connectFirst = connectFirst == selected ? null : selected;
            Refresh();
        }

        void TryConnect(string a, string b)
        {
            connectFirst = null;
            var d = cm.FindDeduction(a, b);
            if (d != null && !cm.Has(d.result))
            {
                cm.Give(d.result);
                selected = d.result;
                Refresh();
            }
            else if (d != null) { GameUI.I.Toast("이미 정리한 추론이다."); Refresh(); }
            else
            {
                AudioManager.Play2D("sfx_ui_click", 0.6f);
                GameUI.I.Toast("두 기록 사이에서 특별한 관계를 찾지 못했다.");
                Refresh();
            }
        }

        void OnAction()
        {
            if (!picker || selected == null) return;
            var id = selected;
            var cb = onPick;
            picker = false; onPick = null; onCancel = null;
            Close();
            cb?.Invoke(id);
        }
    }
}
