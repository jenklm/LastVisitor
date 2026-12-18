using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;
using Text = TMPro.TextMeshProUGUI;

namespace LastVisitor
{
    /// <summary>
    /// Runtime uGUI factory + the 'ARCHIVE NO. 00' design tokens.
    /// Analog / Archival / Minimal / Uncanny / Cinematic — modern digital 70% + old records 30%.
    /// </summary>
    public static class UIKit
    {
        /// <summary>Unscaled wait driven by frame deltas (follows Time.captureFramerate during video capture).</summary>
        public static System.Collections.IEnumerator WaitU(float s) { float t = 0f; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

        public static TMP_FontAsset Sans, SansBold, Serif, SerifBold, Display, Brush, Hand, Mono;

        // ---- color tokens
        public static readonly Color Charcoal = Hex("17191B");
        public static readonly Color Charcoal2 = Hex("222528");
        public static readonly Color Line = Hex("3A3F42");
        public static readonly Color PaperC = Hex("D8D1C3");
        public static readonly Color PaperDim = Hex("B9B1A3");
        public static readonly Color InkC = Hex("2A2522");
        public static readonly Color RedC = Hex("9A4140");
        public static readonly Color RedBright = Hex("C25A57");
        public static readonly Color TealC = Hex("607B79");
        public static readonly Color TextC = Hex("E6E1D6");
        public static readonly Color TextDim = Hex("8E877C");

        // legacy aliases used across screens
        public static Color Ink => TextC;
        public static Color InkDim => TextDim;
        public static Color Gold => PaperC;
        public static Color Red => RedC;
        public static Color Panel => new Color(Charcoal.r, Charcoal.g, Charcoal.b, 0.94f);
        public static Color PanelLight => Charcoal2;
        public static Color Paper => PaperC;
        public static Color PaperInk => InkC;

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }
        public static Color A(this Color c, float a) { c.a = a; return c; }
        public static string HexOf(Color c) => ColorUtility.ToHtmlStringRGB(c);

        /// <summary>
        /// Builds SDF font assets (dynamic atlases) from the OFL fonts in Resources/Fonts.
        /// Every face falls back to Sans so symbols missing from a display face still render.
        /// </summary>
        public static void LoadFonts()
        {
            if (Sans != null) return;
            TMP_FontAsset F(string n, int sample = 64, int pad = 7)
            {
                var f = Resources.Load<Font>("Fonts/" + n);
                if (f == null) return null;
                TMP_FontAsset a = null;
                try { a = TMP_FontAsset.CreateFontAsset(f, sample, pad, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true); }
                catch (Exception e) { Debug.LogWarning("[UIKit] font asset " + n + ": " + e.Message); }
                if (a != null) a.name = n;
                return a;
            }
            Sans = F("LV-Sans"); SansBold = F("LV-SansBold");
            Serif = F("LV-Serif"); SerifBold = F("LV-SerifBold");
            Display = F("LV-Display", 72, 8); Brush = F("LV-Brush", 72, 8); Hand = F("LV-Hand"); Mono = F("LV-Mono");
            if (Sans == null)
            {
                var os = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "AppleGothic", "Arial" }, 32);
                Sans = os != null ? TMP_FontAsset.CreateFontAsset(os) : TMP_Settings.defaultFontAsset;
            }
            if (SansBold == null) SansBold = Sans;
            if (Serif == null) Serif = Sans;
            if (SerifBold == null) SerifBold = Serif;
            if (Display == null) Display = SerifBold;
            if (Brush == null) Brush = Display;
            if (Hand == null) Hand = Serif;
            if (Mono == null) Mono = Sans;
            foreach (var a in new[] { SansBold, Serif, SerifBold, Display, Brush, Hand, Mono })
            {
                if (a == null || a == Sans) continue;
                if (a.fallbackFontAssetTable == null) a.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!a.fallbackFontAssetTable.Contains(Sans)) a.fallbackFontAssetTable.Add(Sans);
            }
            // register by name so rich text can switch faces: <font="LV-Mono">…</font>
            var seen = new HashSet<TMP_FontAsset>();
            foreach (var a in new[] { Sans, SansBold, Serif, SerifBold, Display, Brush, Hand, Mono })
            {
                if (a == null || !seen.Add(a)) continue;
                // the <font="…"> parser hashes the tag value case-insensitively (TMP_TextUtilities.GetHashCode);
                // dynamic font materials all share a name, so give each its own name/hash or the second Add throws
                a.hashCode = TMP_TextUtilities.GetHashCode(a.name);
                if (a.material != null) { a.material.name = a.name + " Material"; a.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(a.material.name); }
                if (!MaterialReferenceManager.TryGetFontAsset(a.hashCode, out _))
                    try { MaterialReferenceManager.AddFontAsset(a); } catch (Exception e) { Debug.LogWarning("[UIKit] font register " + a.name + ": " + e.Message); }
            }
            Debug.Log($"[UIKit] fonts: sans={Sans?.name} serif={Serif?.name} display={Display?.name} mono={Mono?.name} hand={Hand?.name} brush={Brush?.name}");
        }

        /// <summary>Rich-text helper: typewriter small caps in red (section labels on paper).</summary>
        public static string Caps(string text, Color? c = null, int size = 14, float space = 3f)
            => $"<font=\"LV-Mono\"><size={size}><cspace={space}><color=#{HexOf(c ?? RedC)}>{text}</color></cspace></size></font>";

        static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }

        /// <summary>Legacy multiplier (1.3 = 130 %) → TMP line spacing (em-hundredths).</summary>
        public static float LS(float legacyMultiplier) => (legacyMultiplier - 1f) * 100f;

        /// <summary>Soft drop shadow baked into the SDF material (replaces UI.Shadow on text).</summary>
        public static Text Shadowed(this Text t, float dist = 0.6f, float alpha = 0.8f, float soft = 0.25f)
        {
            var m = new Material(t.fontSharedMaterial);
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0, 0, 0, alpha));
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, dist * 0.5f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -dist);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.15f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, soft);
            t.fontMaterial = m;
            return t;
        }

        /// <summary>Letter-spaced small caps voice for archival tags.</summary>
        public static Text Spaced(this Text t, float spacing) { t.characterSpacing = spacing; return t; }

        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        /// <summary>Episode identity for labels (works before CaseManager exists: falls back to the scene name).</summary>
        public static int EpIndex
        {
            get
            {
                if (CaseManager.I != null && CaseManager.I.Data != null && !string.IsNullOrEmpty(CaseManager.I.Data.caseId))
                { var c = CaseManager.I.Data.caseId; return c == "ep03" ? 3 : c == "ep02" ? 2 : 1; }
                var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                return s == "Cinema" ? 3 : s == "Diner" ? 2 : 1;
            }
        }
        public static bool Ep2 => EpIndex == 2;
        public static bool Ep3 => EpIndex == 3;
        public static string EpNo => "0" + EpIndex;
        public static string EpPlace => EpIndex == 3 ? "LUMEN CINEMA" : EpIndex == 2 ? "LUMEN DINER" : "HOTEL LUMEN";
        public static string EpTitle => EpIndex == 3 ? "마지막 상영" : EpIndex == 2 ? "마지막 주문" : "마지막 체크인";
        /// <summary>Per-episode variant of a sprite ("invitation" → "invitation3") when it exists.</summary>
        public static string EpSprite(string baseName) => EpIndex > 1 && Spr(baseName + EpIndex) != null ? baseName + EpIndex : baseName;

        /// <summary>Character images are per episode when a case-specific render exists (portrait_ep02_victim), else shared.</summary>
        public static string CharImg(string prefix, string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var cm = CaseManager.I;
            if (cm != null && cm.Data != null && cm.Data.caseId != "ep01" && Spr($"{prefix}_{cm.Data.caseId}_{id}") != null) return $"{prefix}_{cm.Data.caseId}_{id}";
            return $"{prefix}_{id}";
        }
        public static Sprite Portrait(string id) => Spr(CharImg("portrait", id));
        public static Sprite Ill(string id) => Spr(CharImg("ill", id));

        public static Sprite Spr(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (sprites.TryGetValue(name, out var s)) return s;
            var tex = Resources.Load<Texture2D>("UI/" + name);
            if (tex == null) { sprites[name] = null; return null; }
            tex.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = name;
            sprites[name] = s;
            return s;
        }
        public static Texture2D Tex(string name)
        {
            var t = Resources.Load<Texture2D>("UI/" + name);
            return t;
        }

        // ---- nodes
        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = 5;
            return (RectTransform)go.transform;
        }

        public static RectTransform Anchor(this RectTransform r, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
        {
            r.anchorMin = min; r.anchorMax = max; r.offsetMin = offMin; r.offsetMax = offMax;
            return r;
        }

        public static RectTransform Fill(this RectTransform r, float pad = 0)
            => r.Anchor(Vector2.zero, Vector2.one, new Vector2(pad, pad), new Vector2(-pad, -pad));

        /// <summary>Anchored box: anchor point + pivot + size + position.</summary>
        public static RectTransform Box(this RectTransform r, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = anchor; r.sizeDelta = size; r.anchoredPosition = pos;
            return r;
        }

        public static RectTransform Rot(this RectTransform r, float deg) { r.localRotation = Quaternion.Euler(0, 0, deg); return r; }

        public static Image Img(Transform parent, string name, Color c, string sprite = null, bool raycast = false)
        {
            var r = Node(name, parent);
            var img = r.gameObject.AddComponent<Image>();
            img.color = c;
            if (sprite != null) img.sprite = Spr(sprite);
            img.raycastTarget = raycast;
            return img;
        }

        public static RawImage Raw(Transform parent, string name, Texture tex, Color c)
        {
            var r = Node(name, parent);
            var img = r.gameObject.AddComponent<RawImage>();
            img.texture = tex; img.color = c; img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color c,
                                 TextAnchor align = TextAnchor.UpperLeft, TMP_FontAsset font = null)
        {
            var r = Node(name, parent);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font != null ? font : Sans;
            t.text = text; t.fontSize = size; t.color = c; t.alignment = Align(align);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.lineSpacing = LS(1.15f);
            t.richText = true;
            t.raycastTarget = false;
            t.extraPadding = true;
            if (font == Display) t.characterSpacing = 1.5f;
            return t;
        }

        /// <summary>Typewriter uppercase label — the archival "file tab" voice (letter-spaced).</summary>
        public static Text Tag(Transform parent, string name, string text, int size, Color c, TextAnchor align = TextAnchor.UpperLeft)
            => Label(parent, name, text, size, c, align, Mono).Spaced(4f);

        /// <summary>Solid button (panel background). Hover: lighter + red rule on the left.</summary>
        public static Button Btn(Transform parent, string name, string label, int size, UnityAction onClick,
                                 Color? bg = null, Color? fg = null)
        {
            var img = Img(parent, name, bg ?? Charcoal2.A(0.96f), null, true);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1.3f, 1.25f, 1.2f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.selectedColor = Color.white; cb.fadeDuration = 0.08f;
            b.colors = cb; b.targetGraphic = img;
            var t = Label(img.transform, "Label", label, size, fg ?? TextC, TextAnchor.MiddleCenter);
            t.rectTransform.Fill(8);
            var rule = Img(img.transform, "Rule", RedC);
            rule.rectTransform.Anchor(new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(3, 0));
            rule.enabled = false;
            var hv = img.gameObject.AddComponent<UIHover>();
            hv.rule = rule; hv.label = t; hv.hoverColor = TextC; hv.normalColor = t.color;
            if (onClick != null) b.onClick.AddListener(onClick);
            b.onClick.AddListener(() => AudioManager.Play2D("sfx_ui_click", 0.5f));
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = size * 2.1f; le.preferredHeight = size * 2.1f;
            return b;
        }

        /// <summary>Text-only menu row: "— 새 게임". Hover: text turns paper-white, red dash.</summary>
        public static Button TextBtn(Transform parent, string name, string label, int size, UnityAction onClick, TMP_FontAsset font = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var img = Img(parent, name, new Color(0, 0, 0, 0.001f), null, true);
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            var t = Label(img.transform, "Label", label, size, TextDim, align, font ?? Sans);
            t.rectTransform.Fill(); t.rectTransform.offsetMin = new Vector2(34, 0);
            var dash = Label(img.transform, "Dash", "—", size, RedC, TextAnchor.MiddleLeft, Mono);
            dash.rectTransform.Fill(); dash.enabled = false;
            var hv = img.gameObject.AddComponent<UIHover>();
            hv.label = t; hv.extra = dash; hv.hoverColor = TextC; hv.normalColor = TextDim;
            if (onClick != null) b.onClick.AddListener(onClick);
            b.onClick.AddListener(() => AudioManager.Play2D("sfx_ui_click", 0.5f));
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = size * 1.9f; le.preferredHeight = size * 1.9f;
            return b;
        }

        public static void SetLabel(this Button b, string s)
        {
            var t = b.transform.Find("Label")?.GetComponent<Text>() ?? b.GetComponentInChildren<Text>();
            if (t != null) t.text = s;
        }

        public static VerticalLayoutGroup VLayout(GameObject go, float spacing, int pad = 0, bool expandW = true)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.padding = new RectOffset(pad, pad, pad, pad);
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = expandW; v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(GameObject go, float spacing, int pad = 0)
        {
            var h = go.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing; h.padding = new RectOffset(pad, pad, pad, pad);
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = true; h.childForceExpandHeight = true;
            return h;
        }

        /// <summary>Vertical scroll list. Returns the content transform (add children there).</summary>
        public static RectTransform ScrollList(Transform parent, string name, out ScrollRect scroll, float spacing = 6)
        {
            var root = Node(name, parent);
            var bg = root.gameObject.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.0f);
            scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            var vp = Node("Viewport", root).Fill();
            vp.gameObject.AddComponent<RectMask2D>();
            var vpImg = vp.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0.01f);
            var content = Node("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            VLayout(content.gameObject, spacing, 4);
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = vp; scroll.content = content;
            return content;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static CanvasGroup Group(GameObject go)
        {
            var g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            return g;
        }

        /// <summary>Thin horizontal rule.</summary>
        public static Image Rule(Transform parent, string name, Color c, float y, float l = 0, float r = 0, float th = 1)
        {
            var img = Img(parent, name, c);
            img.rectTransform.Anchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(l, -y - th), new Vector2(-r, -y));
            return img;
        }

        /// <summary>A strip of translucent tape at the top of a card.</summary>
        public static Image TapeOn(Transform card, float x = 0, float rot = -4, float w = 120)
        {
            var t = Img(card, "Tape", Color.white, "tape");
            t.rectTransform.Box(new Vector2(0.5f, 1f), new Vector2(w, w * 0.3f), new Vector2(x, w * 0.1f)).Rot(rot);
            return t;
        }

        public static Image PinOn(Transform card, float x = 0)
        {
            var p = Img(card, "Pin", Color.white, "pin");
            p.rectTransform.Box(new Vector2(0.5f, 1f), new Vector2(30, 30), new Vector2(x, 14));
            return p;
        }

        public static Shadow DropShadow(Graphic g, float d = 6, float a = 0.55f)
        {
            if (g is Text t) { t.Shadowed(Mathf.Clamp(d * 0.25f, 0.3f, 1f), a); return null; }
            var s = g.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0, 0, 0, a); s.effectDistance = new Vector2(d * 0.4f, -d);
            return s;
        }
    }
}
