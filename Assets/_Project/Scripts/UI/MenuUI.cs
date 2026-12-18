using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>Title menu, pause menu and settings — ARCHIVE NO. 00 style.</summary>
    public class MenuUI
    {
        readonly GameObject mainRoot, pauseRoot, settingsRoot, epRoot;
        readonly Button continueBtn;
        readonly Text sensText, volText, fearText, bobText, textSizeText, saveInfo;
        public bool InGame { get; private set; }
        bool paused;

        public event Action NewGame, Continue, BackToTitle;

        public static float HorrorIntensity = 1f;
        /// <summary>Subtitle / dialogue text size multiplier (설정, 자막 크기).</summary>
        public static float TextScale = 1f;
        /// <summary>Walking head bob on/off (motion sickness).</summary>
        public static bool HeadBob = true;

        public MenuUI(RectTransform parent)
        {
            // ---- main
            var m = UIKit.Node("MainMenu", parent).Fill();
            mainRoot = m.gameObject;
            // soft dark gradient on the left so the lobby shows through
            var side = UIKit.Img(m, "Side", Color.white, "grad_left");
            side.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0.62f, 1), Vector2.zero, Vector2.zero);
            var redRule = UIKit.Img(side.transform, "Red", UIKit.RedC); redRule.rectTransform.Anchor(new Vector2(0, 0.715f), new Vector2(0, 0.885f), new Vector2(112, 0), new Vector2(114, 0));

            var arch = UIKit.Tag(side.transform, "Archive", "ARCHIVE No. 00", 15, UIKit.RedBright).Spaced(7f);
            arch.rectTransform.Anchor(new Vector2(0, 0.885f), new Vector2(1, 0.92f), new Vector2(134, 0), new Vector2(-40, 0));
            var t = UIKit.Label(side.transform, "Title", "마지막 방문자", 108, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Display);
            t.characterSpacing = 6f;
            t.rectTransform.Anchor(new Vector2(0, 0.715f), new Vector2(1, 0.885f), new Vector2(130, 0), new Vector2(-30, 0));
            UIKit.DropShadow(t, 4, 0.7f);
            var rule = UIKit.Img(side.transform, "Rule", UIKit.PaperDim.A(0.45f));
            rule.rectTransform.Anchor(new Vector2(0, 0.705f), new Vector2(0, 0.705f), new Vector2(134, 0), new Vector2(640, 1));
            var st = UIKit.Tag(side.transform, "Sub", $"THE LAST VISITOR   ·   EP.{UIKit.EpNo}  {UIKit.EpTitle}", 16, UIKit.PaperDim).Spaced(3f);
            st.rectTransform.Anchor(new Vector2(0, 0.66f), new Vector2(1, 0.70f), new Vector2(134, 0), new Vector2(-30, 0));

            var col = UIKit.Node("Buttons", side.transform).Anchor(new Vector2(0, 0.27f), new Vector2(1, 0.58f), new Vector2(100, 0), new Vector2(-60, 0));
            UIKit.VLayout(col.gameObject, 2);
            string No(string n) => $"<font=\"LV-Mono\"><size=15><color=#{UIKit.HexOf(UIKit.TextDim)}>{n}</color></size></font>     ";
            UIKit.TextBtn(col, "New", No("01") + "새로운 방문", 30, () => ShowEpisodes(true), UIKit.Serif);
            continueBtn = UIKit.TextBtn(col, "Continue", No("02") + "기록 이어보기", 30, () => { Hide(); Continue?.Invoke(); }, UIKit.Serif);
            UIKit.TextBtn(col, "Settings", No("03") + "설정", 30, () => ShowSettings(true), UIKit.Serif);
            UIKit.TextBtn(col, "Quit", No("04") + "떠나기", 30, Quit, UIKit.Serif);
            saveInfo = UIKit.Tag(side.transform, "SaveInfo", "", 13, UIKit.TextDim);
            saveInfo.rectTransform.Anchor(new Vector2(0, 0.215f), new Vector2(1, 0.26f), new Vector2(134, 0), new Vector2(-40, 0));

            var foot = UIKit.Tag(side.transform, "Foot", (UIKit.Ep3 ? "CASE FILE 03 — LUMEN CINEMA  ·  1999 / 2026" : UIKit.Ep2 ? "CASE FILE 02 — LUMEN DINER  ·  1999 / 2026" : "CASE FILE 01 — HOTEL LUMEN  ·  1987 / 1998 / 2026") + "\nUnity 6 · URP · v1.0", 12, UIKit.TextDim.A(0.7f)).Spaced(2f);
            foot.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(134, 44), new Vector2(-30, 100));

            // pinned invitation card (right)
            var inv = UIKit.Img(m, "Invitation", Color.white, UIKit.EpSprite("invitation"));
            inv.rectTransform.Box(new Vector2(1, 0), new Vector2(470, 301), new Vector2(-96, 84)).Rot(3f);
            UIKit.DropShadow(inv, 14, 0.7f);
            UIKit.TapeOn(inv.transform, -150, -8, 120);

            // ---- episode (chapter) select: pinned case cards + clipboard
            epRoot = BuildEpisodes(parent);
            epRoot.SetActive(false);

            // ---- pause
            var p = UIKit.Img(parent, "Pause", UIKit.Charcoal.A(0.86f), null, true);
            p.rectTransform.Fill();
            pauseRoot = p.gameObject;
            var pt = UIKit.Tag(pauseRoot.transform, "Tag", "PAUSED  ·  기록 일시 정지", 18, UIKit.RedBright);
            pt.rectTransform.Anchor(new Vector2(0, 0.66f), new Vector2(1, 0.7f), new Vector2(160, 0), new Vector2(0, 0));
            var ptt = UIKit.Label(pauseRoot.transform, "Title", "잠시 멈춤", 64, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Display);
            ptt.rectTransform.Anchor(new Vector2(0, 0.56f), new Vector2(1, 0.66f), new Vector2(154, 0), new Vector2(0, 0));
            var pc = UIKit.Node("Buttons", pauseRoot.transform).Anchor(new Vector2(0, 0.24f), new Vector2(0.4f, 0.52f), new Vector2(136, 0), new Vector2(0, 0));
            UIKit.VLayout(pc.gameObject, 4);
            UIKit.TextBtn(pc, "Resume", "계속하기", 30, Resume, UIKit.Serif);
            UIKit.TextBtn(pc, "Settings", "설정", 30, () => ShowSettings(true), UIKit.Serif);
            UIKit.TextBtn(pc, "Title", "기록을 저장하고 타이틀로", 30, () => { Resume(); BackToTitle?.Invoke(); }, UIKit.Serif);
            UIKit.TextBtn(pc, "Quit", "게임 종료", 30, Quit, UIKit.Serif);
            pauseRoot.SetActive(false);

            // ---- settings
            var s = UIKit.Img(parent, "Settings", UIKit.Charcoal.A(0.97f), null, true);
            s.rectTransform.Fill();
            settingsRoot = s.gameObject;
            var sTag = UIKit.Tag(settingsRoot.transform, "Tag", "SETTINGS", 18, UIKit.RedBright);
            sTag.rectTransform.Anchor(new Vector2(0.3f, 0.76f), new Vector2(0.7f, 0.8f), Vector2.zero, Vector2.zero);
            var stt = UIKit.Label(settingsRoot.transform, "Title", "설정", 56, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Display);
            stt.rectTransform.Anchor(new Vector2(0.3f, 0.66f), new Vector2(0.7f, 0.76f), Vector2.zero, Vector2.zero);
            var sc = UIKit.Node("Rows", settingsRoot.transform).Anchor(new Vector2(0.3f, 0.16f), new Vector2(0.7f, 0.64f), Vector2.zero, Vector2.zero);
            UIKit.VLayout(sc.gameObject, 12);
            sensText = Row(sc, "마우스 감도", d => { GameInput.Sensitivity = Mathf.Clamp(GameInput.Sensitivity + d * 0.1f, 0.2f, 3f); Save(); });
            volText = Row(sc, "음량", d => { AudioManager.MasterVolume = Mathf.Clamp01(AudioManager.MasterVolume + d * 0.1f); Save(); });
            fearText = Row(sc, "공포 연출 강도", d => { HorrorIntensity = Mathf.Clamp(HorrorIntensity + d * 0.5f, 0.5f, 1f); Save(); });
            bobText = Row(sc, "걸을 때 화면 흔들림", d => { HeadBob = d > 0; Save(); });
            textSizeText = Row(sc, "자막 · 대사 크기", d => { TextScale = Mathf.Clamp(Mathf.Round((TextScale + d * 0.15f) * 100f) / 100f, 0.85f, 1.3f); Save(); });
            UIKit.TextBtn(sc, "Back", "돌아가기", 28, () => ShowSettings(false), UIKit.Serif);
            settingsRoot.SetActive(false);

            Load();
            Refresh();
        }

        static readonly (string no, string title, string desc)[] Episodes = {
            ("01", "마지막 체크인", "폭우로 고립된 호텔 루멘. 체크인한 그날 밤, 203호에서 투숙객이 숨진 채 발견된다."),
            ("02", "마지막 주문", "기록이 지워진 심야 식당. 영수증의 마지막 주문은 누구의 것이었을까."),
            ("03", "마지막 상영", "폐관일 밤의 단관 극장. 마지막 회차의 제목은 왜 지워졌고, 영사실의 영사기는 누가 걸어 두었을까."),
            ("04", "???", "아직 열람할 수 없는 기록입니다."),
            ("05", "???", "아직 열람할 수 없는 기록입니다.") };

        GameObject BuildEpisodes(RectTransform parent)
        {
            var bg = UIKit.Img(parent, "Episodes", UIKit.Charcoal, null, true); bg.rectTransform.Fill();
            var map = UIKit.Img(bg.transform, "Map", Color.white.A(0.75f), "board_map"); map.rectTransform.Fill();
            var vig = UIKit.Img(bg.transform, "Vig", Color.white, "vignette"); vig.rectTransform.Fill();
            var back = UIKit.TextBtn(bg.transform, "Back", "←  돌아가기", 26, () => ShowEpisodes(false), UIKit.Serif);
            back.GetComponent<RectTransform>().Box(new Vector2(0, 1), new Vector2(300, 60), new Vector2(50, -36));
            var hdr = UIKit.Label(bg.transform, "Chapter", "Chapter 1 :  마지막 방문자의 초대장", 40, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Display);
            hdr.rectTransform.Box(new Vector2(0, 1), new Vector2(1100, 70), new Vector2(70, -110));
            UIKit.DropShadow(hdr, 3, 0.8f);
            var cards = UIKit.Node("Cards", bg.transform).Anchor(new Vector2(0, 0.12f), new Vector2(0.68f, 0.86f), Vector2.zero, Vector2.zero);
            for (int i = 0; i < Episodes.Length; i++)
            {
                var e = Episodes[i];
                bool open = EpisodeOpen(i);
                float x = 40 + i * 252, y = (i % 2 == 0 ? 0 : -34) - 10;
                var card = UIKit.Img(cards, "Ep" + e.no, Color.white, i == 0 ? "paper" : "paper_old", true);
                card.rectTransform.Box(new Vector2(0, 0.62f), new Vector2(228, 310), new Vector2(x, y)).Rot((i * 37 % 7) - 3);
                UIKit.DropShadow(card, 12, 0.7f);
                var ph = UIKit.Img(card.transform, "Photo", open ? Color.white : Color.white.A(0.85f), "ep_" + e.no);
                ph.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -196), new Vector2(-16, -46));
                var no = UIKit.Label(card.transform, "No", e.no, 30, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Serif);
                no.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -44), new Vector2(-16, -8));
                var tt = UIKit.Label(card.transform, "Title", e.title, 24, UIKit.InkC, TextAnchor.UpperCenter, UIKit.Display);
                tt.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(10, 70), new Vector2(-10, 112));
                var ds = UIKit.Label(card.transform, "Desc", e.desc, 13, UIKit.InkC.A(0.7f), TextAnchor.UpperLeft);
                ds.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 10), new Vector2(-16, 70));
                UIKit.PinOn(card.transform, 0);
                if (!open)
                {
                    var st = UIKit.Img(card.transform, "Locked", Color.white, "stamp_locked");
                    st.rectTransform.Box(new Vector2(0.5f, 0.6f), new Vector2(230, 76), Vector2.zero).Rot(-12);
                    var lk = UIKit.Img(card.transform, "Lock", UIKit.InkC.A(0.8f), "icon_lock");
                    lk.rectTransform.Box(new Vector2(1, 0), new Vector2(34, 34), new Vector2(-14, 14));
                }
                else if (PlayerPrefs.GetInt($"lv_ep0{i + 1}_cleared", 0) == 1)
                {
                    var st = UIKit.Img(card.transform, "Done", Color.white, "stamp_completed");
                    st.rectTransform.Box(new Vector2(0.5f, 0.62f), new Vector2(230, 76), Vector2.zero).Rot(-10);
                }
                int idx = i;
                card.gameObject.AddComponent<Button>().onClick.AddListener(() => SelectEpisode(idx));
            }
            // clipboard detail (right)
            var clip = UIKit.Img(bg.transform, "Clipboard", Color.white, "paper_old");
            clip.rectTransform.Anchor(new Vector2(0.68f, 0.08f), new Vector2(0.97f, 0.93f), Vector2.zero, Vector2.zero);
            UIKit.DropShadow(clip, 14, 0.7f);
            var clipImg = UIKit.Img(clip.transform, "Clip", Color.white, "clip"); clipImg.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(170, 90), new Vector2(0, 40));
            epNo = UIKit.Tag(clip.transform, "No", "", 18, UIKit.RedC);
            epNo.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -96), new Vector2(-40, -64));
            epTitle = UIKit.Label(clip.transform, "Title", "", 40, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Display);
            epTitle.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -160), new Vector2(-40, -98));
            UIKit.Rule(clip.transform, "Rule", UIKit.InkC.A(0.4f), 170, 40, 40, 2);
            epBody = UIKit.Label(clip.transform, "Body", "", 19, UIKit.InkC, TextAnchor.UpperLeft, UIKit.Serif);
            epBody.rectTransform.Anchor(new Vector2(0, 0), new Vector2(1, 1), new Vector2(40, 130), new Vector2(-40, -186));
            epBody.lineSpacing = UIKit.LS(1.35f);
            epGo = UIKit.Btn(clip.transform, "Go", "수사하기", 28, () => StartEpisode(epSel), UIKit.InkC.A(0.92f), UIKit.PaperC);
            epGo.GetComponent<RectTransform>().Anchor(new Vector2(0, 0), new Vector2(1, 0), new Vector2(40, 40), new Vector2(-40, 104));
            var prog = UIKit.Label(bg.transform, "Progress", $"수사 현황   {PlayerPrefs.GetInt("lv_ep01_cleared", 0) + PlayerPrefs.GetInt("lv_ep02_cleared", 0) + PlayerPrefs.GetInt("lv_ep03_cleared", 0)} / {EpisodeScenes.Length}", 24, UIKit.TextC, TextAnchor.MiddleLeft, UIKit.Serif);
            prog.rectTransform.Box(new Vector2(0, 0), new Vector2(500, 50), new Vector2(70, 40));
            return bg.gameObject;
        }

        Text epNo, epTitle, epBody; Button epGo; int epSel;

        public static readonly string[] EpisodeScenes = { "Hotel", "Diner", "Cinema" };
        public static bool EpisodeOpen(int i) => i == 0 || (i < EpisodeScenes.Length && (PlayerPrefs.GetInt($"lv_ep0{i}_cleared", 0) == 1 || Application.isEditor));
        public const string PendingKey = "lv_pending_episode";

        /// <summary>Start an episode: in its own scene → new game; otherwise load that scene and start on arrival.</summary>
        void StartEpisode(int i)
        {
            if (!EpisodeOpen(i)) return;
            string want = EpisodeScenes[Mathf.Clamp(i, 0, EpisodeScenes.Length - 1)];
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == want) { epRoot.SetActive(false); Hide(); NewGame?.Invoke(); return; }
            PlayerPrefs.SetInt(PendingKey, i + 1); PlayerPrefs.Save();
            GameInput.ResetAll();
            UnityEngine.SceneManagement.SceneManager.LoadScene(want);
        }

        void SelectEpisode(int i)
        {
            epSel = i;
            var e = Episodes[i];
            epNo.text = $"EP.{e.no}   ·   CASE FILE";
            epTitle.text = e.title;
            bool open = EpisodeOpen(i);
            string dim = UIKit.HexOf(UIKit.InkC.A(0.55f));
            epBody.text = e.desc + "\n\n" +
                (open ? $"<b>통과 조건</b>\n<color=#{dim}>□</color> 범인을 지목한다\n<color=#{dim}>□</color> 동기와 수법을 밝힌다\n<color=#{dim}>□</color> 결정적 증거를 제시한다\n\n<b>장르</b>\n알리바이 추리 × 심리 호러\n\n<b>장소</b>\n" + (i == 0 ? "호텔 루멘 1F · 2F" : i == 1 ? "루멘 다이너 · 뒷마당" : "루멘 시네마 · 로비 · 상영관 · 2층 영사실")
                      : $"<color=#{dim}>이전 기록을 모두 보관하면 열람할 수 있습니다.</color>");
            epGo.gameObject.SetActive(open);
            AudioManager.Play2D("sfx_page", 0.6f);
        }

        void ShowEpisodes(bool on)
        {
            epRoot.SetActive(on);
            if (on) { epRoot.transform.SetAsLastSibling(); SelectEpisode(0); }
        }

        Text Row(RectTransform parent, string label, Action<int> change)
        {
            var row = UIKit.Img(parent, "Row", UIKit.Charcoal2).rectTransform;
            UIKit.HLayout(row.gameObject, 10, 10);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            var l = UIKit.Label(row, "Label", label, 25, UIKit.TextC, TextAnchor.MiddleLeft);
            l.gameObject.AddComponent<LayoutElement>().flexibleWidth = 3;
            UIKit.Btn(row, "Minus", "－", 26, () => { change(-1); Refresh(); }, UIKit.Charcoal);
            var v = UIKit.Tag(row, "Value", "", 24, UIKit.PaperC, TextAnchor.MiddleCenter);
            v.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UIKit.Btn(row, "Plus", "＋", 26, () => { change(1); Refresh(); }, UIKit.Charcoal);
            return v;
        }

        void Refresh()
        {
            sensText.text = GameInput.Sensitivity.ToString("0.0");
            volText.text = Mathf.RoundToInt(AudioManager.MasterVolume * 100) + "%";
            fearText.text = HorrorIntensity >= 1f ? "기본" : "약하게";
            bobText.text = HeadBob ? "켜기" : "끄기";
            textSizeText.text = TextScale < 0.95f ? "작게" : TextScale < 1.1f ? "기본" : TextScale < 1.25f ? "크게" : "아주 크게";
        }

        static void Save()
        {
            PlayerPrefs.SetFloat("lv_sens", GameInput.Sensitivity);
            PlayerPrefs.SetFloat("lv_vol", AudioManager.MasterVolume);
            PlayerPrefs.SetFloat("lv_fear", HorrorIntensity);
            PlayerPrefs.SetFloat("lv_text", TextScale);
            PlayerPrefs.SetInt("lv_bob", HeadBob ? 1 : 0);
            PlayerPrefs.Save();
        }

        static void Load()
        {
            GameInput.Sensitivity = PlayerPrefs.GetFloat("lv_sens", 1f);
            AudioManager.MasterVolume = PlayerPrefs.GetFloat("lv_vol", 1f);
            HorrorIntensity = PlayerPrefs.GetFloat("lv_fear", 1f);
            TextScale = Mathf.Clamp(PlayerPrefs.GetFloat("lv_text", 1f), 0.85f, 1.3f);
            HeadBob = PlayerPrefs.GetInt("lv_bob", 1) == 1;
        }

        void ShowSettings(bool on)
        {
            settingsRoot.SetActive(on);
            settingsRoot.transform.SetAsLastSibling();
            Refresh();
        }

        // ------------------------------------------------------------ flow
        public void TestNewGame() { Hide(); NewGame?.Invoke(); }
        public void TestShowEpisodes(bool on) { ShowEpisodes(on); }
        public void TestContinue() { Hide(); Continue?.Invoke(); }

        public void ShowMain()
        {
            InGame = false;
            mainRoot.SetActive(true);
            mainRoot.transform.SetAsLastSibling();
            continueBtn.gameObject.SetActive(SaveSystem.HasSave);
            var sd = SaveSystem.HasSave ? SaveSystem.Load() : null;
            saveInfo.text = sd != null ? $"LAST RECORD  ·  {sd.savedAt}  ·  {sd.time}  ·  기록 {sd.items.Length}건" :
                            (PlayerPrefs.GetInt("lv_ep03_cleared", 0) == 1 ? "EP.01 · EP.02 · EP.03  ·  CASE CLOSED" : PlayerPrefs.GetInt("lv_ep02_cleared", 0) == 1 ? "EP.01 · EP.02  ·  CASE CLOSED" : PlayerPrefs.GetInt("lv_ep01_cleared", 0) == 1 ? "EP.01  ·  CASE CLOSED" : "");
            GameInput.ResetAll();
            GameInput.PushLock(); GameInput.PushCursor();
            AudioManager.SetMusic(true);
        }

        void Hide()
        {
            mainRoot.SetActive(false);
            if (epRoot != null) epRoot.SetActive(false);
            settingsRoot.SetActive(false);
            GameInput.ResetAll();
            InGame = true;
            AudioManager.SetMusic(false);
        }

        void Resume()
        {
            if (!paused) return;
            paused = false;
            pauseRoot.SetActive(false);
            settingsRoot.SetActive(false);
            Time.timeScale = 1f;
            GameInput.PopLock(); GameInput.PopCursor();
        }

        public void Tick(bool lockedBefore)
        {
            if (!InGame) return;
            if (paused)
            {
                if (GameInput.Pause && !settingsRoot.activeSelf) Resume();
                else if (GameInput.Pause) ShowSettings(false);
                return;
            }
            if (GameInput.Pause && !lockedBefore && !GameInput.Locked)
            {
                paused = true;
                pauseRoot.SetActive(true);
                pauseRoot.transform.SetAsLastSibling();
                Time.timeScale = 0f;
                GameInput.PushLock(); GameInput.PushCursor();
            }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
