using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>
    /// UI root built at runtime in the 'ARCHIVE NO. 00' style: HUD, toast slips, subtitles, examine text,
    /// evidence document viewer (with 3D inspect), cinematic letterbox, eyelids, stamps, archive cards,
    /// film grain/vignette and short glitches — plus the sub screens (dialogue, case file, report, menus).
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class GameUI : MonoBehaviour
    {
        public static GameUI I { get; private set; }
        /// <summary>Automated playtest speed-up for cards/fades (1 = normal).</summary>
        public static float Speed = 1f;

        public Canvas Canvas { get; private set; }
        public DialogueUI Dialogue { get; private set; }
        public NotebookUI Notebook { get; private set; }
        public DeductionUI Deduction { get; private set; }
        public MenuUI Menu { get; private set; }

        RectTransform root, hud;
        Text prompt, objective, objLabel, clock, place, keys, toastTitle, toastKind, subtitle, examine, hint;
        Image crossDot, crossRing, fade, letterTop, letterBottom, lidTop, lidBottom, stampImg;
        public RawImage grainImg; public RawImage scanImg; public Image vigImg;
        CanvasGroup toastGroup, subtitleGroup, examineGroup, hintGroup, cardGroup, stampGroup, objGroup;
        RectTransform toastRT, cardRT;
        Text cardLabel, cardText;
        readonly Queue<ItemDef> toasts = new Queue<ItemDef>();
        readonly Queue<(string kind, string msg)> plainToasts = new Queue<(string, string)>();
        // subtitle (plate + speaker line with off-screen direction)
        RectTransform subRT; Image subPlate; Text subSpeaker;
        // objective: full on change, then settles back
        float objDimAt; bool reconActive; CanvasGroup clockGroup;
        // control keys: shown at the start, then only when asked for
        float keysUntil; bool keysArmed;
        // 현장 기록 (field log): every line heard + observations, L to open
        public struct LogEntry { public string time, who, text; public bool obs; }
        public readonly List<LogEntry> FieldLog = new List<LogEntry>();
        GameObject logRoot; Text logText, logCount;
        public bool FieldLogOpen => logRoot != null && logRoot.activeSelf;
        public float ObjectiveAlpha => objGroup != null ? objGroup.alpha : 0f;
        Coroutine toastCo, subCo, examineCo, hintCo, letterCo, stampCo;
        float letterAmt;

        // document viewer
        GameObject docRoot; RectTransform docPaper; Text docTag, docTitle, docBody, docFooter; Image docThumb; RawImage docInspect;
        Text docCallout; Action docClosed; int docOpenedFrame;
        public bool DocumentOpen => docRoot != null && docRoot.activeSelf;

        void Awake()
        {
            I = this;
            UIKit.LoadFonts();
            Build();
        }

        void Start()
        {
            var cm = CaseManager.I;
            cm.ItemAdded += OnItemAdded;
            cm.ObjectiveChanged += OnObjective;
            cm.TimeChanged += t => clock.text = t;
            clock.text = cm.StoryTime;
        }

        // ------------------------------------------------------------ build
        void Build()
        {
            var cgo = new GameObject("UICanvas", typeof(RectTransform));
            cgo.transform.SetParent(transform, false);
            cgo.layer = 5;
            Canvas = cgo.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            root = (RectTransform)cgo.transform;

            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }

            // ---- cinematic letterbox + eyelids (under the HUD)
            letterTop = UIKit.Img(root, "LetterTop", Color.black); letterTop.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 0));
            letterBottom = UIKit.Img(root, "LetterBottom", Color.black); letterBottom.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 0));
            lidTop = UIKit.Img(root, "LidTop", Color.black); lidTop.rectTransform.Anchor(new Vector2(0, 0.5f), new Vector2(1, 1.6f), Vector2.zero, Vector2.zero);
            lidBottom = UIKit.Img(root, "LidBottom", Color.black); lidBottom.rectTransform.Anchor(new Vector2(0, -0.6f), new Vector2(1, 0.5f), Vector2.zero, Vector2.zero);
            SetEyelids(1f);

            // ---- HUD
            hud = UIKit.Node("HUD", root).Fill();
            crossRing = UIKit.Img(hud, "CrossRing", Color.white.A(0f), "ring");
            crossRing.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(26, 26), Vector2.zero);
            crossDot = UIKit.Img(hud, "CrossDot", Color.white.A(0.7f), "dot");
            crossDot.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(5, 5), Vector2.zero);

            prompt = UIKit.Tag(hud, "Prompt", "", 22, UIKit.TextC, TextAnchor.UpperCenter);
            prompt.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(800, 40), new Vector2(0, -26));
            prompt.rectTransform.pivot = new Vector2(0.5f, 1f);
            UIKit.DropShadow(prompt, 3, 0.8f);

            var obj = UIKit.Node("Objective", hud).Box(new Vector2(0, 1), new Vector2(820, 90), new Vector2(56, -46));
            objGroup = UIKit.Group(obj.gameObject);
            var bar = UIKit.Img(obj, "Bar", UIKit.RedC); bar.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 8), new Vector2(2, -4));
            var objShade = UIKit.Img(obj, "Shade", Color.black.A(0.5f), "fade_right"); objShade.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(-56, -18), new Vector2(40, 16));
            objShade.transform.SetAsFirstSibling();
            objLabel = UIKit.Tag(obj, "Label", "CURRENT OBJECTIVE  ·  현재 목표", 15, UIKit.RedBright);
            objLabel.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -24), new Vector2(0, 0));
            objective = UIKit.Label(obj, "Text", "", 26, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Serif);
            objective.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(16, 0), new Vector2(0, -28));
            UIKit.DropShadow(objective, 3, 0.8f);

            var clk = UIKit.Node("Clock", hud).Box(new Vector2(1, 1), new Vector2(420, 90), new Vector2(-56, -46));
            clockGroup = UIKit.Group(clk.gameObject);
            clock = UIKit.Tag(clk, "Time", "", 40, UIKit.TextC, TextAnchor.UpperRight);
            clock.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -50), Vector2.zero);
            UIKit.DropShadow(clock, 3, 0.8f);
            place = UIKit.Tag(clk, "Place", UIKit.EpPlace + (UIKit.Ep2 ? "" : " · 1F"), 15, UIKit.TextDim, TextAnchor.UpperRight);
            place.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -76), new Vector2(0, -52));

            keys = UIKit.Tag(hud, "Keys", "E 조사   TAB 사건 파일   L 현장 기록   F 손전등   CTRL 웅크리기   H 힌트   ESC 메뉴", 15, UIKit.TextDim.A(0.75f), TextAnchor.LowerRight);
            keys.rectTransform.Box(new Vector2(1, 0), new Vector2(900, 30), new Vector2(-48, 26));

            // toast slip (slides in from the right)
            toastRT = UIKit.Node("Toast", hud).Box(new Vector2(1, 1), new Vector2(460, 92), new Vector2(-56, -150));
            toastGroup = UIKit.Group(toastRT.gameObject); toastGroup.alpha = 0;
            var slip = UIKit.Img(toastRT, "Slip", Color.white, "paper"); slip.rectTransform.Fill();
            UIKit.DropShadow(slip, 8, 0.6f);
            UIKit.TapeOn(slip.transform, -150, -6, 90);
            toastKind = UIKit.Tag(slip.transform, "Kind", "RECORD ADDED", 14, UIKit.RedC);
            toastKind.fontStyle = TMPro.FontStyles.Bold;
            toastKind.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -36), new Vector2(-16, -12));
            toastTitle = UIKit.Label(slip.transform, "Title", "", 22, UIKit.InkC, TextAnchor.UpperLeft, UIKit.SansBold);   // thin serif greys out on the paper
            toastTitle.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(22, 8), new Vector2(-16, -38));

            // subtitles
            // soft dark plate (no hard box), speaker line in small caps with a direction arrow when they are off-screen
            subRT = UIKit.Node("Subtitle", hud).Box(new Vector2(0.5f, 0), new Vector2(1560, 176), new Vector2(0, 112));
            subPlate = UIKit.Img(subRT, "Plate", Color.white.A(0.82f), "sub_plate"); subPlate.rectTransform.Fill();
            subSpeaker = UIKit.Label(subRT, "Speaker", "", 20, UIKit.PaperC, TextAnchor.UpperCenter, UIKit.SansBold).Spaced(2f);
            subSpeaker.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -52), new Vector2(0, -22));
            subtitle = UIKit.Label(subRT, "Text", "", 30, UIKit.TextC, TextAnchor.UpperCenter);
            subtitle.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(230, 14), new Vector2(-230, -56));
            subtitle.lineSpacing = UIKit.LS(1.2f);
            subtitle.Shadowed(0.5f, 0.85f, 0.3f);
            subtitleGroup = UIKit.Group(subRT.gameObject); subtitleGroup.alpha = 0; subtitleGroup.blocksRaycasts = false;

            BuildFieldLog();

            // examine note
            // same soft plate as the subtitles (no hard box), a small centred tag over a red tick
            var ex = UIKit.Img(hud, "Examine", Color.white.A(0.88f), "sub_plate");
            ex.rectTransform.Box(new Vector2(0.5f, 0), new Vector2(1480, 170), new Vector2(0, 96));
            var exBar = UIKit.Img(ex.transform, "Bar", UIKit.RedC.A(0.85f)); exBar.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(40, 2), new Vector2(0, -24));
            var exTag = UIKit.Tag(ex.transform, "Tag", "EXAMINE  ·  조사", 13, UIKit.PaperDim, TextAnchor.UpperCenter); exTag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -52), new Vector2(0, -30));
            examine = UIKit.Label(ex.transform, "Text", "", 26, UIKit.TextC, TextAnchor.UpperCenter, UIKit.Serif);
            examine.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(240, 16), new Vector2(-240, -58));
            examine.Shadowed(0.5f, 0.85f, 0.3f);
            examineGroup = UIKit.Group(ex.gameObject); examineGroup.alpha = 0; examineGroup.blocksRaycasts = false;

            // hint card
            var hb = UIKit.Img(hud, "Hint", UIKit.Charcoal2.A(0.95f));
            hb.rectTransform.Box(new Vector2(0, 1), new Vector2(640, 104), new Vector2(56, -150));
            var hbBar = UIKit.Img(hb.transform, "Bar", UIKit.TealC); hbBar.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(3, 0));
            var hTag = UIKit.Tag(hb.transform, "Tag", "DETECTIVE NOTE", 13, UIKit.TealC); hTag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(22, -28), new Vector2(0, -10));
            hint = UIKit.Label(hb.transform, "Text", "", 21, UIKit.TextC, TextAnchor.MiddleLeft);
            hint.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(22, 10), new Vector2(-18, -28));
            hintGroup = UIKit.Group(hb.gameObject); hintGroup.alpha = 0; hintGroup.blocksRaycasts = false;

            // sub screens
            Dialogue = new DialogueUI(root);
            Notebook = new NotebookUI(root);
            Deduction = new DeductionUI(root);
            BuildDocument();

            // archive card (over the live scene, not a black screen)
            cardRT = UIKit.Node("ArchiveCard", root).Fill();
            cardGroup = UIKit.Group(cardRT.gameObject); cardGroup.alpha = 0; cardGroup.blocksRaycasts = false;
            var shade = UIKit.Img(cardRT, "Shade", Color.black.A(0.62f)); shade.rectTransform.Fill();
            var cvig = UIKit.Img(cardRT, "Vig", Color.white.A(0.9f), "vignette"); cvig.rectTransform.Fill();
            var band = UIKit.Img(cardRT, "Band", Color.clear);
            band.rectTransform.Anchor(new Vector2(0, 0.34f), new Vector2(1, 0.66f), Vector2.zero, Vector2.zero);
            var r1 = UIKit.Img(band.transform, "RuleT", UIKit.RedC.A(0.8f)); r1.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(64, 2), new Vector2(0, -78));
            var r2 = UIKit.Img(band.transform, "RuleB", UIKit.PaperDim.A(0.35f)); r2.rectTransform.Box(new Vector2(0.5f, 0), new Vector2(360, 1), new Vector2(0, 36));
            cardLabel = UIKit.Tag(band.transform, "Label", "", 17, UIKit.RedBright, TextAnchor.UpperCenter);
            cardLabel.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -60), new Vector2(0, -30));
            cardText = UIKit.Label(band.transform, "Text", "", 60, UIKit.TextC, TextAnchor.MiddleCenter, UIKit.Display).Spaced(6f);
            cardText.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(120, 50), new Vector2(-120, -86));
            cardText.Shadowed(0.6f, 0.9f, 0.4f);

            // stamp
            stampImg = UIKit.Img(root, "Stamp", Color.white, "stamp_open");
            stampImg.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(560, 230), new Vector2(0, 120));
            stampGroup = UIKit.Group(stampImg.gameObject); stampGroup.alpha = 0; stampGroup.blocksRaycasts = false;

            // fade (black) — only for very short dips now
            fade = UIKit.Img(root, "Fade", Color.black);
            fade.rectTransform.Fill();

            // film grain + vignette on top of everything
            var vig = UIKit.Img(root, "Vignette", Color.white.A(0.42f), "vignette"); vig.rectTransform.Fill(); vigImg = vig;
            // (the UI grain/scanline overlays read as video noise on top of URP's film grain — kept but switched off)
            grainImg = UIKit.Raw(root, "Grain", UIKit.Tex("grain"), Color.white.A(0.22f)); grainImg.rectTransform.Fill(); grainImg.enabled = false;
            if (grainImg.texture != null) grainImg.texture.wrapMode = TextureWrapMode.Repeat;
            var scan = UIKit.Raw(root, "Scan", UIKit.Tex("scan"), Color.white.A(0.10f)); scan.rectTransform.Fill(); scanImg = scan; scan.enabled = false;
            if (scan.texture != null) { scan.texture.wrapMode = TextureWrapMode.Repeat; scan.uvRect = new Rect(0, 0, 240, 4.2f); }

            Menu = new MenuUI(root);
            vig.transform.SetAsLastSibling(); grainImg.transform.SetAsLastSibling(); scan.transform.SetAsLastSibling();
        }

        void BuildDocument()
        {
            var bg = UIKit.Img(root, "Document", Color.black.A(0.78f), null, true);
            bg.rectTransform.Fill();
            docRoot = bg.gameObject;
            // inspect view (left) — 3D object or image
            docInspect = UIKit.Raw(bg.transform, "Inspect", null, Color.white);
            docInspect.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(620, 620), new Vector2(-430, 10));
            docThumb = UIKit.Img(bg.transform, "Thumb", Color.white);
            docThumb.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(560, 420), new Vector2(-430, 30)).Rot(2.5f);
            docThumb.preserveAspect = true;
            UIKit.DropShadow(docThumb, 12, 0.6f);
            docCallout = UIKit.Tag(bg.transform, "Callout", "", 16, UIKit.PaperC, TextAnchor.UpperLeft);
            docCallout.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(420, 60), new Vector2(-640, -300));
            // paper sheet (right)
            var paper = UIKit.Img(bg.transform, "Paper", Color.white, "paper");
            docPaper = paper.rectTransform;
            docPaper.Box(new Vector2(0.5f, 0.5f), new Vector2(760, 860), new Vector2(260, 0)).Rot(-1.2f);
            UIKit.DropShadow(paper, 14, 0.65f);
            UIKit.TapeOn(paper.transform, -220, -5, 150);
            UIKit.TapeOn(paper.transform, 230, 6, 120);
            docTag = UIKit.Tag(paper.transform, "Tag", "", 17, UIKit.RedC);
            docTag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -78), new Vector2(-56, -50));
            docTitle = UIKit.Label(paper.transform, "Title", "", 36, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Display);
            docTitle.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -150), new Vector2(-56, -82));
            var rl = UIKit.Img(paper.transform, "Rule", UIKit.InkC.A(0.45f));
            rl.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -160), new Vector2(-56, -158));
            docBody = UIKit.Label(paper.transform, "Body", "", 25, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Serif);
            docBody.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(60, 100), new Vector2(-60, -180));
            docBody.lineSpacing = UIKit.LS(1.35f);
            docFooter = UIKit.Tag(paper.transform, "Footer", "E / CLICK — 닫기", 15, UIKit.InkC.A(0.6f), TextAnchor.LowerCenter);
            docFooter.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 32), new Vector2(-40, 70));
            docRoot.SetActive(false);
        }

        // ------------------------------------------------------------ update
        void Update()
        {
            // keys that close a screen must not re-open another one in the same frame
            bool lockedBefore = GameInput.Locked;
            Dialogue.Tick();
            Notebook.Tick();
            Deduction.Tick();
            Menu.Tick(lockedBefore);

            if (DocumentOpen && Time.frameCount > docOpenedFrame + 1 && (GameInput.Advance || GameInput.Pause || (DialogueUI.AutoMode && Time.frameCount > docOpenedFrame + 10)))
                CloseDocument();
            if (DocumentOpen && docInspect.enabled && InspectStage.I != null) InspectStage.I.Spin(GameInput.Look().x);

            bool playing = Menu.InGame && !lockedBefore && !GameInput.Locked;
            hud.gameObject.SetActive(Menu.InGame);
            crossDot.enabled = crossRing.enabled = playing;
            if (FirstPersonController.I != null)
                place.text = UIKit.Ep2 ? UIKit.EpPlace : UIKit.Ep3 ? UIKit.EpPlace + " · " + (FirstPersonController.I.transform.position.y > 2.5f ? "2F" : "1F")
                           : "HOTEL LUMEN · " + (FirstPersonController.I.OnSecondFloor ? "2F" : "1F");

            // grain animation
            if (grainImg.texture != null)
                grainImg.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, Screen.width / 256f, Screen.height / 256f);

            // letterbox
            float lb = Mathf.Lerp(0, 92, letterAmt);
            letterTop.rectTransform.offsetMin = new Vector2(0, -lb);
            letterBottom.rectTransform.offsetMax = new Vector2(0, lb);

            if (playing && GameInput.Hint) { ShowHint(CaseManager.I.CurrentHint()); objDimAt = Time.unscaledTime + 6f; keysUntil = Time.unscaledTime + 8f; }
            if (Menu.InGame && !keysArmed) { keysArmed = true; keysUntil = Time.unscaledTime + 45f; }
            keys.alpha = Mathf.MoveTowards(keys.alpha, Time.unscaledTime < keysUntil ? 1f : 0f, Time.unscaledDeltaTime * 0.8f);
            bool hasObj = !string.IsNullOrEmpty(objective.text);
            // a screen on top (case file, dialogue, report, document) owns the frame: objective and clock step back
            bool overlay = !playing && Menu.InGame;
            float objWant = !hasObj || reconActive || overlay ? 0f : Time.unscaledTime < objDimAt ? 1f : 0.42f;
            objGroup.alpha = Mathf.MoveTowards(objGroup.alpha, objWant, Time.unscaledDeltaTime * (objWant > objGroup.alpha ? 4f : overlay || reconActive ? 8f : 0.6f));
            if (Time.unscaledTime > objDimAt && objLabel.text.StartsWith("NEW")) objLabel.text = "CURRENT OBJECTIVE  ·  현재 목표";
            if (clockGroup != null) clockGroup.alpha = Mathf.MoveTowards(clockGroup.alpha, reconActive || overlay ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            keys.enabled = !overlay;
            if (playing && GameInput.FieldLog) ToggleFieldLog(!FieldLogOpen);
            if (FieldLogOpen && (!Menu.InGame || GameInput.Locked)) ToggleFieldLog(false);
            if (playing && GameInput.Notebook && !DialogueRunner.I.Active) Notebook.Open();
        }

        // ------------------------------------------------------------ API
        public void SetPrompt(string p)
        {
            if (prompt == null) return;
            bool on = !string.IsNullOrEmpty(p);
            prompt.text = on ? $"<color=#{UIKit.HexOf(UIKit.RedBright)}>[E]</color>  {p}" : "";
            crossRing.color = Color.white.A(on ? 0.85f : 0f);
            crossDot.color = on ? UIKit.RedBright : Color.white.A(0.7f);
        }

        void OnItemAdded(ItemDef it)
        {
            toasts.Enqueue(it);
            if (toastCo == null) toastCo = StartCoroutine(ToastRoutine());
            AudioManager.Play2D(it.type == "deduction" ? "sfx_stinger" : "sfx_evidence", it.type == "deduction" ? 0.35f : 0.8f);
            if (it.type == "deduction") Glitch(0.35f);
        }

        public static string KindLabel(ItemDef it) =>
            it.type == "testimony" ? "STATEMENT · 진술" : it.type == "experience" ? "MEMORY · 목격 기록" :
            it.type == "deduction" ? "DEDUCTION · 추론" : it.type == "world" ? "ARCHIVE · 기록" : "EVIDENCE · 증거";

        public void Toast(string msg)
        {
            plainToasts.Enqueue(("NOTE", msg));
            if (toastCo == null) toastCo = StartCoroutine(ToastRoutine());
        }

        IEnumerator ToastRoutine()
        {
            while (toasts.Count > 0 || plainToasts.Count > 0)
            {
                if (toasts.Count > 0)
                {
                    var it = toasts.Dequeue();
                    toastKind.text = $"RECORD ADDED  ·  {it.id}   {KindLabel(it)}";
                    toastTitle.text = it.title;
                }
                else { var pt = plainToasts.Dequeue(); toastKind.text = pt.kind; toastTitle.text = pt.msg; }
                float t = 0;
                while (t < 1) { t += Time.unscaledDeltaTime / 0.3f; toastRT.anchoredPosition = new Vector2(Mathf.Lerp(420, -56, Mathf.SmoothStep(0, 1, t)), -150); toastGroup.alpha = t; yield return null; }
                yield return UIKit.WaitU(2.6f);
                yield return FadeGroup(toastGroup, 0, 0.35f);
            }
            toastCo = null;
        }

        /// <summary>A character's passing remark (POV reactions): shown only if no story subtitle is up. Returns whether it was shown.</summary>
        public bool Murmur(string speaker, string text, float dur = 2.6f)
        {
            if (subCo != null) return false;
            Subtitle(speaker, text, dur);
            return true;
        }

        public void Subtitle(string speaker, string text, float dur = 3.5f)
        {
            if (subCo != null) StopCoroutine(subCo);
            subCo = StartCoroutine(SubRoutine(speaker, text, dur));
        }

        IEnumerator SubRoutine(string speaker, string text, float dur)
        {
            AddLog(speaker, text, false);
            bool narr = string.IsNullOrEmpty(speaker);
            subtitle.fontSize = 30f * MenuUI.TextScale; subSpeaker.fontSize = 20f * MenuUI.TextScale;
            subtitle.text = narr ? $"<i><color=#{UIKit.HexOf(UIKit.PaperDim)}>{text}</color></i>" : text;
            var who = narr ? null : FindSpeaker(speaker);
            SpeakerLine(speaker, who);
            float t = 0f; var basePos = new Vector2(0, SubY());
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / 0.22f;
                subtitleGroup.alpha = Mathf.Clamp01(t);
                subRT.anchoredPosition = basePos + Vector2.down * 10f * (1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(t)));
                SpeakerLine(speaker, who);
                yield return null;
            }
            subRT.anchoredPosition = basePos;
            float h = 0f;
            while (h < dur) { h += Time.deltaTime; SpeakerLine(speaker, who); subRT.anchoredPosition = Vector2.Lerp(subRT.anchoredPosition, new Vector2(0, SubY()), Time.unscaledDeltaTime * 10f); yield return null; }
            yield return FadeGroup(subtitleGroup, 0, 0.3f);
            subCo = null;
        }

        /// <summary>Subtitles sit just above the examine note while one is up, so the two never overlap.</summary>
        float SubY() => examineGroup != null && examineGroup.alpha > 0.05f ? 250f : 112f;

        /// <summary>The NPC whose display name is <paramref name="speaker"/> (for the direction arrow).</summary>
        static Transform FindSpeaker(string speaker)
        {
            if (CaseManager.I == null) return null;
            foreach (var n in NPCController.All.Values)
                if (n != null && n.isActiveAndEnabled && CaseManager.I.SpeakerName(n.npcId) == speaker) return n.head != null ? n.head : n.transform;
            return null;
        }

        /// <summary>Speaker name over the line; when they are off-screen an arrow points to where the voice comes from.</summary>
        void SpeakerLine(string speaker, Transform who)
        {
            if (string.IsNullOrEmpty(speaker)) { subSpeaker.text = ""; return; }
            string arrowC = UIKit.HexOf(UIKit.RedBright);
            var pl = FirstPersonController.I;
            if (who == null || pl == null || pl.Cam == null) { subSpeaker.text = $"<color=#{arrowC}>—</color>  {speaker}  <color=#{arrowC}>—</color>"; return; }
            var cam = pl.Cam;
            Vector3 vp = cam.WorldToViewportPoint(who.position);
            bool off = vp.z < 0f || vp.x < 0.06f || vp.x > 0.94f || vp.y < 0f || vp.y > 1f;
            if (!off) { subSpeaker.text = $"<color=#{arrowC}>—</color>  {speaker}  <color=#{arrowC}>—</color>"; return; }
            bool right = Vector3.Dot(cam.transform.right, who.position - cam.transform.position) > 0f;
            subSpeaker.text = right ? $"{speaker}   <color=#{arrowC}>→</color>" : $"<color=#{arrowC}>←</color>   {speaker}";
        }

        // ------------------------------------------------------------ 현장 기록 (field log) + 관찰 메모
        void AddLog(string who, string text, bool obs)
        {
            FieldLog.Add(new LogEntry { time = CaseManager.I != null ? CaseManager.I.StoryTime : "", who = who ?? "", text = text, obs = obs });
            if (FieldLog.Count > 80) FieldLog.RemoveAt(0);
            if (FieldLogOpen) RefreshFieldLog();
        }

        /// <summary>
        /// Something the player noticed about a person (a POV reaction): written to the field log and shown as a slip.
        /// These are soft clues — how long someone held your gaze, who froze when you touched what — never verdicts.
        /// </summary>
        public void Observe(string text)
        {
            AddLog(null, text, true);
            plainToasts.Enqueue(("OBSERVATION  ·  관찰 메모", text));
            if (toastCo == null) toastCo = StartCoroutine(ToastRoutine());
        }

        void BuildFieldLog()
        {
            var bg = UIKit.Img(hud, "FieldLog", UIKit.Charcoal.A(0.93f));
            bg.rectTransform.Anchor(new Vector2(1, 0.12f), new Vector2(1, 0.76f), new Vector2(-700, 0), new Vector2(-40, 0));   // below the toast slip
            logRoot = bg.gameObject;
            var bar = UIKit.Img(bg.transform, "Bar", UIKit.RedC); bar.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(3, 0));
            var tag = UIKit.Tag(bg.transform, "Tag", "FIELD LOG  ·  현장 기록", 16, UIKit.RedBright);
            tag.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -50), new Vector2(-30, -22));
            logCount = UIKit.Tag(bg.transform, "Count", "", 14, UIKit.TextDim, TextAnchor.UpperRight);
            logCount.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -50), new Vector2(-30, -24));
            var rule = UIKit.Img(bg.transform, "Rule", UIKit.Line); rule.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(34, -62), new Vector2(-30, -61));
            logText = UIKit.Label(bg.transform, "Text", "", 19, UIKit.TextC, TextAnchor.LowerLeft, UIKit.Serif);
            logText.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(34, 64), new Vector2(-30, -76));
            logText.lineSpacing = UIKit.LS(1.15f);
            logText.overflowMode = TMPro.TextOverflowModes.Truncate;
            var foot = UIKit.Tag(bg.transform, "Foot", "L  닫기   ·   대사와 관찰은 자동으로 기록됩니다", 13, UIKit.TextDim);
            foot.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(34, 22), new Vector2(-30, 46));
            logRoot.SetActive(false);
        }

        public void ToggleFieldLog(bool on)
        {
            if (logRoot == null) return;
            logRoot.SetActive(on);
            if (on) { RefreshFieldLog(); AudioManager.Play2D("sfx_page", 0.5f); }
        }

        void RefreshFieldLog()
        {
            var sb = new System.Text.StringBuilder();
            int from = Mathf.Max(0, FieldLog.Count - 16);
            string dim = UIKit.HexOf(UIKit.TextDim), red = UIKit.HexOf(UIKit.RedBright), teal = UIKit.HexOf(UIKit.TealC), paper = UIKit.HexOf(UIKit.PaperDim);
            int obsN = 0; foreach (var e in FieldLog) if (e.obs) obsN++;
            for (int i = from; i < FieldLog.Count; i++)
            {
                var e = FieldLog[i];
                sb.Append($"<font=\"LV-Mono\"><size=13><color=#{dim}>{e.time}</color></size></font>   ");
                if (e.obs) sb.Append($"<color=#{teal}><b>관찰</b></color>   <color=#{paper}>{e.text}</color>");
                else if (string.IsNullOrEmpty(e.who)) sb.Append($"<i><color=#{dim}>{e.text}</color></i>");
                else sb.Append($"<color=#{red}>{e.who}</color>   {e.text}");
                if (i < FieldLog.Count - 1) sb.Append("\n");
            }
            logText.text = FieldLog.Count == 0 ? $"<color=#{dim}>아직 기록된 대사가 없습니다.</color>" : sb.ToString();
            logCount.text = $"대사 {FieldLog.Count - obsN}  ·  관찰 {obsN}";
        }

        void OnObjective(string o)
        {
            objective.text = o ?? "";
            if (string.IsNullOrEmpty(o)) return;
            objLabel.text = "NEW OBJECTIVE  ·  새 목표";
            objDimAt = Time.unscaledTime + 9f;
            StartCoroutine(Pulse(objLabel));
            StartCoroutine(ObjectiveSlide());
        }

        IEnumerator ObjectiveSlide()
        {
            var rt = (RectTransform)objGroup.transform; var basePos = new Vector2(56, -46); float t = 0;
            while (t < 1f) { t += Time.unscaledDeltaTime / 0.45f; rt.anchoredPosition = basePos + Vector2.left * 36f * (1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(t))); yield return null; }
            rt.anchoredPosition = basePos;
        }

        public void ShowExamine(string text, float dur = -1)
        {
            if (examineCo != null) StopCoroutine(examineCo);
            if (dur < 0) dur = Mathf.Clamp(1.8f + text.Length * 0.055f, 2.5f, 7f);
            examineCo = StartCoroutine(ExamineRoutine(text, dur));
        }

        IEnumerator ExamineRoutine(string text, float dur)
        {
            examine.text = text;
            yield return FadeGroup(examineGroup, 1, 0.15f);
            yield return new WaitForSeconds(dur);
            yield return FadeGroup(examineGroup, 0, 0.25f);
            examineCo = null;
        }

        public void ShowHint(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (hintCo != null) StopCoroutine(hintCo);
            hintCo = StartCoroutine(HintRoutine(text));
        }

        IEnumerator HintRoutine(string text)
        {
            hint.text = text;
            yield return FadeGroup(hintGroup, 1, 0.2f);
            yield return new WaitForSeconds(6f);
            yield return FadeGroup(hintGroup, 0, 0.4f);
            hintCo = null;
        }

        IEnumerator Pulse(Text t)
        {
            var c0 = UIKit.RedBright;
            for (int i = 0; i < 3; i++)
            {
                t.color = UIKit.TextC; yield return UIKit.WaitU(0.12f);
                t.color = c0; yield return UIKit.WaitU(0.12f);
            }
        }

        // ------------------------------------------------------------ document
        public void ShowDocument(ItemDef item, Action onClosed, string titleOverride = null)
        {
            if (item == null) { onClosed?.Invoke(); return; }
            docTag.text = $"{item.id}  ·  {KindLabel(item)}" + (string.IsNullOrEmpty(item.time) ? "" : "  ·  " + item.time);
            docTitle.text = titleOverride ?? item.title;
            docBody.text = string.IsNullOrEmpty(item.detail) ? item.summary : item.detail;
            bool hand = item.id == "H02" || item.id == "H07" || item.id == "H10";       // handwritten memo / work log / old registry
            bool typed = item.id == "H01";                                               // key-log printout
            docBody.font = hand ? UIKit.Hand : typed ? UIKit.Mono : UIKit.Serif;
            docBody.fontSize = hand ? 30 : typed ? 22 : 25;
            docTitle.font = hand ? UIKit.Hand : UIKit.Display;
            docClosed = onClosed;

            // left: rotating 3D object if we have one, else the thumbnail image
            var rt = InspectStage.I != null ? InspectStage.I.Show(item.id) : null;
            docInspect.enabled = rt != null;
            docInspect.texture = rt;
            var spr = rt == null ? UIKit.Spr(item.image) : null;
            docThumb.enabled = spr != null;
            docThumb.sprite = spr;
            docCallout.text = rt != null ? $"<color=#{UIKit.HexOf(UIKit.RedBright)}>●</color> {item.title}\n마우스로 돌려 보기" : "";
            docPaper.anchoredPosition = new Vector2(rt != null || spr != null ? 260 : 0, 0);

            docRoot.SetActive(true);
            docRoot.transform.SetAsLastSibling();
            BringOverlaysToFront();
            docOpenedFrame = Time.frameCount;
            GameInput.PushLock(); GameInput.PushCursor();
            AudioManager.Play2D("sfx_page", 0.8f);
        }

        void CloseDocument()
        {
            docRoot.SetActive(false);
            if (InspectStage.I != null) InspectStage.I.Hide();
            GameInput.PopLock(); GameInput.PopCursor();
            var cb = docClosed; docClosed = null;
            cb?.Invoke();
        }

        void BringOverlaysToFront()
        {
            cardRT.SetAsLastSibling(); stampImg.transform.SetAsLastSibling(); fade.transform.SetAsLastSibling();
            root.Find("Vignette").SetAsLastSibling(); grainImg.transform.SetAsLastSibling(); root.Find("Scan").SetAsLastSibling();
        }

        // ------------------------------------------------------------ cinematic helpers
        public float FadeAlpha => fade.color.a;

        public IEnumerator FadeTo(float a, float dur)
        {
            dur /= Speed;
            float from = fade.color.a, t = 0;
            fade.raycastTarget = a > 0.5f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                var c = fade.color; c.a = Mathf.Lerp(from, a, t / dur); fade.color = c;
                yield return null;
            }
            var cc = fade.color; cc.a = a; fade.color = cc;
            fade.raycastTarget = a > 0.5f;
        }

        public void SetFade(float a) { var c = fade.color; c.a = a; fade.color = c; fade.raycastTarget = a > 0.5f; }

        /// <summary>Archive card over the live scene (dimmed), e.g. "ARCHIVE NO. 01 / 마지막 체크인".</summary>
        public IEnumerator Card(string text, float hold, float fadeIn = 0.8f, float fadeOut = 0.8f, string label = "ARCHIVE NO. 00")
        {
            cardLabel.text = label;
            cardText.text = text;
            cardRT.SetAsLastSibling(); BringOverlaysToFront();
            // the title settles slowly into place while it is up (a camera push, not a pop)
            var ct = cardText.rectTransform; float total = (fadeIn + hold) / Speed, tt = 0f;
            StartCoroutine(FadeGroup(cardGroup, 1, fadeIn / Speed));
            while (tt < total) { tt += Time.unscaledDeltaTime; ct.localScale = Vector3.one * Mathf.Lerp(1.05f, 1f, Mathf.SmoothStep(0, 1, tt / total)); yield return null; }
            ct.localScale = Vector3.one;
            yield return FadeGroup(cardGroup, 0, fadeOut / Speed);
        }

        public void Letterbox(bool on, float dur = 0.6f)
        {
            if (letterCo != null) StopCoroutine(letterCo);
            letterCo = StartCoroutine(LetterRoutine(on ? 1 : 0, dur));
        }

        IEnumerator LetterRoutine(float to, float dur)
        {
            float from = letterAmt, t = 0;
            while (t < 1) { t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dur / Speed); letterAmt = Mathf.SmoothStep(from, to, t); yield return null; }
            letterAmt = to; letterCo = null;
        }

        /// <summary>1 = eyes open, 0 = closed.</summary>
        public void SetEyelids(float open)
        {
            open = Mathf.Clamp01(open);
            float h = 0.5f + (1 - open) * 0.0f;
            lidTop.rectTransform.anchorMin = new Vector2(0, Mathf.Lerp(0.5f, 1.02f, open));
            lidTop.rectTransform.anchorMax = new Vector2(1, Mathf.Lerp(0.5f, 1.02f, open) + 1.1f);
            lidBottom.rectTransform.anchorMax = new Vector2(1, Mathf.Lerp(0.5f, -0.02f, open));
            lidBottom.rectTransform.anchorMin = new Vector2(0, Mathf.Lerp(0.5f, -0.02f, open) - 1.1f);
        }

        public IEnumerator Eyelids(float to, float dur)
        {
            float from = lidTop.rectTransform.anchorMin.y;   // 0.5 closed … 1.02 open
            float fromOpen = Mathf.InverseLerp(0.5f, 1.02f, from), t = 0;
            dur /= Speed;
            while (t < 1) { t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dur); SetEyelids(Mathf.SmoothStep(fromOpen, to, t)); yield return null; }
            SetEyelids(to);
        }

        public void Stamp(string sprite, float hold = 1.6f)
        {
            if (stampCo != null) StopCoroutine(stampCo);
            stampCo = StartCoroutine(StampRoutine(sprite, hold));
        }

        IEnumerator StampRoutine(string sprite, float hold)
        {
            stampImg.sprite = UIKit.Spr(sprite);
            stampImg.transform.SetAsLastSibling(); BringOverlaysToFront();
            float t = 0;
            AudioManager.Play2D("sfx_door_close", 0.5f);
            while (t < 1) { t += Time.unscaledDeltaTime / 0.18f; stampGroup.alpha = t; stampImg.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, t); yield return null; }
            yield return UIKit.WaitU(hold / Speed);
            yield return FadeGroup(stampGroup, 0, 0.5f);
            stampCo = null;
        }

        /// <summary>Short uncanny distortion: UI jitter + chromatic aberration spike.</summary>
        public void Glitch(float dur) { StartCoroutine(GlitchRoutine(dur)); }

        IEnumerator GlitchRoutine(float dur)
        {
            float t = 0;
            var vol = FindFirstObjectByType<UnityEngine.Rendering.Volume>();
            UnityEngine.Rendering.Universal.ChromaticAberration ca = null;
            float baseCa = 0;
            if (vol != null && vol.profile != null && vol.profile.TryGet(out ca)) baseCa = ca.intensity.value;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                root.anchoredPosition = new Vector2(UnityEngine.Random.Range(-6f, 6f), UnityEngine.Random.Range(-2f, 2f));
                if (ca != null) ca.intensity.value = Mathf.Lerp(1f, baseCa, t / dur);
                yield return null;
            }
            root.anchoredPosition = Vector2.zero;
            if (ca != null) ca.intensity.value = baseCa;
        }

        // ------------------------------------------------------------ 과거 장면 재구성 overlay
        GameObject reconLayer;
        public void BeginReconstruction(string time, string title)
        {
            EndReconstruction();
            reconActive = true; objGroup.alpha = 0f; if (clockGroup != null) clockGroup.alpha = 0f;
            var layer = UIKit.Node("Reconstruction", root).Fill();
            reconLayer = layer.gameObject;
            var tint = UIKit.Img(layer, "Tint", new Color(0.45f, 0.62f, 0.7f, 0.08f)); tint.rectTransform.Fill();
            var frameT = UIKit.Img(layer, "FrameT", Color.black.A(0.85f)); frameT.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -90), Vector2.zero);
            var frameB = UIKit.Img(layer, "FrameB", Color.black.A(0.85f)); frameB.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 90));
            var tag = UIKit.Tag(layer, "Tag", "RECONSTRUCTION  ·  과거 장면 재구성", 15, UIKit.RedBright).Spaced(5f);
            tag.rectTransform.Box(new Vector2(0, 1), new Vector2(700, 26), new Vector2(64, -30));
            var tt = UIKit.Label(layer, "Title", $"{time}   {title}", 30, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Display);
            tt.rectTransform.Box(new Vector2(0, 1), new Vector2(900, 44), new Vector2(64, -50));
            var hint = UIKit.Tag(layer, "Skip", "E  건너뛰기", 14, UIKit.TextDim);
            hint.rectTransform.Box(new Vector2(1, 1), new Vector2(200, 24), new Vector2(-64, -40)); hint.alignment = TMPro.TextAlignmentOptions.TopRight;
            var rec = UIKit.Img(layer, "Rec", UIKit.RedBright, "dot"); rec.rectTransform.Box(new Vector2(1, 0), new Vector2(14, 14), new Vector2(-64, 40));
            rec.gameObject.AddComponent<Blink>();
            var tc = UIKit.Tag(layer, "Tc", time + "  ·  " + UIKit.EpPlace, 15, UIKit.PaperDim).Spaced(3f);
            tc.rectTransform.Box(new Vector2(1, 0), new Vector2(360, 24), new Vector2(-86, 35)); tc.alignment = TMPro.TextAlignmentOptions.BottomRight;
            BringOverlaysToFront();
        }
        public void EndReconstruction() { if (reconLayer != null) Destroy(reconLayer); reconLayer = null; reconActive = false; }

        class Blink : MonoBehaviour { Graphic g; void Awake() { g = GetComponent<Graphic>(); } void Update() { if (g != null) g.enabled = Mathf.Repeat(Time.unscaledTime, 1.2f) < 0.7f; } }

        /// <summary>The check-out receipt, held up before the lights go out (ending).</summary>
        public IEnumerator Receipt(string[] lines, float hold)
        {
            var layer = UIKit.Node("ReceiptLayer", root).Fill();
            var g = UIKit.Group(layer.gameObject); g.alpha = 0;
            var shade = UIKit.Img(layer, "Shade", Color.black.A(0.55f)); shade.rectTransform.Fill();
            var slip = UIKit.Img(layer, "Slip", Color.white, UIKit.EpSprite("receipt"));
            slip.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(432, 702), new Vector2(0, -40)).Rot(-2.5f);
            UIKit.DropShadow(slip, 22, 0.8f);
            var body = UIKit.Label(slip.transform, "Body", "", 19, UIKit.Hex("2C2A2E"), TextAnchor.UpperLeft, UIKit.Mono);
            body.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(34, 150), new Vector2(-30, -160));
            body.lineSpacing = UIKit.LS(1.45f);
            BringOverlaysToFront();
            AudioManager.Play2D("sfx_page", 0.7f);
            float t = 0;
            while (t < 0.6f)
            {
                t += Time.unscaledDeltaTime; float k = Mathf.SmoothStep(0, 1, t / 0.6f);
                g.alpha = k; slip.rectTransform.anchoredPosition = new Vector2(0, -40 - (1 - k) * 60);
                yield return null;
            }
            string acc = "";
            foreach (var l in lines)
            {
                acc += (acc.Length > 0 ? "\n" : "") + l;
                for (int i = acc.Length - l.Length; i <= acc.Length; i++)
                {
                    body.text = acc.Substring(0, i);
                    if (i % 2 == 0) AudioManager.Play2D("sfx_ui_click", 0.05f);
                    yield return UIKit.WaitU(0.03f / Speed);
                }
                yield return UIKit.WaitU(0.5f / Speed);
            }
            yield return UIKit.WaitU(hold / Speed);
            yield return FadeGroup(g, 0, 0.6f / Speed);
            Destroy(layer.gameObject);
        }

        /// <summary>The unsigned invitation, held up over the rainy lobby.</summary>
        public IEnumerator Invitation(float hold)
        {
            var layer = UIKit.Node("InvitationLayer", root).Fill();
            var g = UIKit.Group(layer.gameObject); g.alpha = 0;
            var shade = UIKit.Img(layer, "Shade", Color.black.A(0.5f)); shade.rectTransform.Fill();
            var card = UIKit.Img(layer, "Card", Color.white, "invitation");
            card.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(1000, 640), new Vector2(0, 10)).Rot(-2f);
            UIKit.DropShadow(card, 20, 0.75f);
            var cap = UIKit.Tag(layer, "Caption", "발신인 없는 초대장  ·  E / CLICK", 16, UIKit.PaperDim, TextAnchor.LowerCenter);
            cap.rectTransform.Box(new Vector2(0.5f, 0), new Vector2(800, 40), new Vector2(0, 120));
            BringOverlaysToFront();
            AudioManager.Play2D("sfx_page", 0.9f);
            float t = 0;
            while (t < 1) { t += Time.unscaledDeltaTime / (0.9f / Speed); g.alpha = t; card.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, t); yield return null; }
            t = 0; int f0 = Time.frameCount;
            while (t < hold / Speed && !(Time.frameCount > f0 + 30 && GameInput.Advance))
            {
                t += Time.unscaledDeltaTime;
                card.rectTransform.localRotation = Quaternion.Euler(0, 0, -2f + Mathf.Sin(Time.unscaledTime * 0.6f) * 0.6f);
                yield return null;
            }
            yield return FadeGroup(g, 0, 0.7f / Speed);
            Destroy(layer.gameObject);
        }

        /// <summary>Closing archive: the case board, the five-person photo pinned, typed lines and the stamp.</summary>
        public IEnumerator ArchiveEnding(string[] lines)
        {
            var layer = UIKit.Node("ArchiveEnding", root).Fill();
            var g = UIKit.Group(layer.gameObject); g.alpha = 0;
            var bgb = UIKit.Img(layer, "Board", Color.white, "board"); bgb.rectTransform.Fill();
            var photo = UIKit.Img(layer, "Photo", UIKit.PaperC);
            photo.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(560, 460), new Vector2(-380, 40)).Rot(-4f);
            UIKit.DropShadow(photo, 16, 0.7f);
            var ph = UIKit.Img(photo.transform, "Img", Color.white, "thumb_H09"); ph.rectTransform.Anchor(Vector2.zero, Vector2.one, new Vector2(16, 70), new Vector2(-16, -16));
            var cap = UIKit.Label(photo.transform, "Cap", "1998. 11. — 다섯 명", 24, UIKit.InkC, TextAnchor.MiddleCenter, UIKit.Hand);
            cap.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(10, 14), new Vector2(-10, 64));
            UIKit.PinOn(photo.transform, 0);
            var tag = UIKit.Tag(layer, "Tag", $"ARCHIVE NO. {UIKit.EpNo}  ·  {UIKit.EpPlace}  ·  CLOSED", 18, UIKit.RedBright);
            tag.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(760, 30), new Vector2(330, 250));
            var text = UIKit.Label(layer, "Text", "", 36, UIKit.TextC, TextAnchor.UpperLeft, UIKit.Display);
            text.rectTransform.Box(new Vector2(0.5f, 0.5f), new Vector2(760, 420), new Vector2(330, 20));
            text.lineSpacing = UIKit.LS(1.4f);
            BringOverlaysToFront();
            yield return FadeGroup(g, 1, 1.4f / Speed);
            string acc = "";
            foreach (var l in lines)
            {
                string target = acc + (acc.Length > 0 ? "\n\n" : "") + l;
                for (int i = acc.Length; i <= target.Length; i++)
                {
                    text.text = target.Substring(0, i);
                    if (i % 3 == 0) AudioManager.Play2D("sfx_ui_click", 0.06f);
                    yield return UIKit.WaitU(0.035f / Speed);
                }
                acc = target;
                yield return UIKit.WaitU(1.4f / Speed);
            }
            Stamp("stamp_closed", 2.4f);
            yield return UIKit.WaitU(3.2f / Speed);
            yield return FadeTo(1f, 1.2f);
            Destroy(layer.gameObject);
        }

        public static IEnumerator FadeGroup(CanvasGroup g, float to, float dur)
        {
            float from = g.alpha, t = 0;
            while (t < dur) { t += Time.unscaledDeltaTime; g.alpha = Mathf.Lerp(from, to, t / dur); yield return null; }
            g.alpha = to;
        }
    }
}
