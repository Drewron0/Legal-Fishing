// Programmatic UI kit. Style: "Playful Lagoon" (Docs/10_PANDUAN_GAYA_UI.md, 2026-11-29): vibrant blue/violet cards with a
// thick white rim and a chunky base, candy pill buttons with gloss + deep bevel, floating HUD pills, outlined titles.
// Replaces the darker "Maritime Modern Glass" look of Docs/07_UI_STYLE_GUIDE.md; layout and public API are unchanged.
// TextMeshPro SDF text + pixel-perfect canvases keep the UI sharp at any resolution; rounded 9-slice sprites,
// borders and soft shadows are generated at runtime (2x supersampled), so there are no texture assets to maintain.
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DermagaLestari
{
    public static class UIStyleHelper
    {
        // ------------------------------------------------------------------ Palette (07 §1)
        public enum Tone { Emerald, Ocean, Amber, Crimson, Slate }

        // Names kept for compatibility. "Navy" bars are now invisible (alpha 0) so HUD pills and buttons float over the world.
        public static readonly Color Navy = Hex("4A3FD6", 0.0f);
        public static readonly Color NavyCard = Hex("4F63F0", 0.97f);      // lagoon blue-violet card
        public static readonly Color NavyInset = Hex("2A1F86", 0.92f);
        public static readonly Color NavyRow = Hex("6E7BFF", 0.97f);
        public static readonly Color HeaderTop = Hex("FFC24A");             // sunny header strip
        public static readonly Color HeaderBottom = Hex("FF8A3D");
        public static readonly Color BorderCyan = new Color(1f, 1f, 1f, 0.55f); // white rim (name kept)
        public static readonly Color TextBody = Hex("FFFFFF");
        public static readonly Color TextMuted = Hex("E4DEFF");
        static readonly Color CardBase = Hex("2E2496", 0.95f);              // chunky "tile" base under cards
        static readonly Color ShadowTint = new Color(0.12f, 0.04f, 0.32f, 0.45f);

        // Emerald = mint, Ocean = sky, Amber = sunny, Crimson = coral, Slate = grape (bright, never grey)
        static readonly Color[] ToneTop = { Hex("42F0B4"), Hex("52D3FF"), Hex("FFD84D"), Hex("FF8AA6"), Hex("B99CFF") };
        static readonly Color[] ToneBottom = { Hex("12C48A"), Hex("1F86FF"), Hex("FF9E1F"), Hex("FF4672"), Hex("7C5CFF") };
        static readonly Color[] ToneBevel = { Hex("0A8D63"), Hex("1556CF"), Hex("C26800"), Hex("C11E4E"), Hex("5233C9") };

        public static Color ToneColor(Tone t) => ToneTop[(int)t];
        public static Color ToneDark(Tone t) => ToneBottom[(int)t];

        // shortcut: callers still pass legacy RGB colours; hue decides the semantic tone. Pass a Tone directly if a colour lands wrong.
        public static Tone ToneOf(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out _);
            if (s < 0.55f) return Tone.Slate;
            float deg = h * 360f;
            if (deg < 20f || deg >= 300f) return Tone.Crimson;
            if (deg < 65f) return Tone.Amber;
            if (deg < 175f) return Tone.Emerald;
            return deg < 260f ? Tone.Ocean : Tone.Crimson;
        }

        static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = a;
            return c;
        }

        /// <summary>Monospaced digits (tabular numbers) for values that change every frame/day.</summary>
        public static string Num(string s) => $"<mspace=0.56em>{s}</mspace>";

        // ------------------------------------------------------------------ Font
        // Fredoka (rounded, SIL OFL, Assets/Fonts/Fredoka/OFL.txt). Bold style uses the Fredoka-Bold weight;
        // characters it lacks fall back to LiberationSans. Falls back to the TMP default if the asset is missing.
        static TMP_FontAsset fredoka;
        public static TMP_FontAsset DefaultFont
        {
            get
            {
                if (fredoka == null) fredoka = Resources.Load<TMP_FontAsset>("Fonts/Fredoka-SemiBold SDF");
                return fredoka != null ? fredoka : TMP_Settings.defaultFontAsset;
            }
        }

        // ------------------------------------------------------------------ Generated 9-slice sprites
        const int SS = 2; // texture pixels per canvas unit
        static Sprite sprPanel, sprPanelTop, sprButton, sprPill, sprRing, sprRingButton, sprRingPill, sprShadow, sprSmall;
        const float ShadowBlur = 18f;

        public static Sprite PanelSprite => Cached(ref sprPanel, 24, 0, 0, false);
        static Sprite PanelTopSprite => Cached(ref sprPanelTop, 24, 0, 0, true);
        static Sprite ButtonSprite => Cached(ref sprButton, 20, 0, 0, false);
        static Sprite PillSprite => Cached(ref sprPill, 22, 0, 0, false);
        static Sprite SmallSprite => Cached(ref sprSmall, 3, 0, 0, false);
        static Sprite RingSprite => Cached(ref sprRing, 24, 3f, 0, false);
        static Sprite RingButtonSprite => Cached(ref sprRingButton, 20, 2.5f, 0, false);
        static Sprite RingPillSprite => Cached(ref sprRingPill, 22, 2.5f, 0, false);
        static Sprite ShadowSprite => Cached(ref sprShadow, 24, 0, ShadowBlur, false);

        // Unity's == (not ??=): with domain reload off, statics survive play sessions but their textures are destroyed.
        static Sprite Cached(ref Sprite s, float radius, float stroke, float blur, bool topOnly)
        {
            if (s == null || s.texture == null) s = MakeSprite(radius, stroke, blur, topOnly);
            return s;
        }

        /// <param name="radius">corner radius in canvas units</param>
        /// <param name="stroke">0 = filled, else ring of this width (canvas units)</param>
        /// <param name="blur">0 = crisp, else soft falloff of this width (canvas units)</param>
        /// <param name="topOnly">round only the top corners (modal header strip)</param>
        static Sprite MakeSprite(float radius, float stroke, float blur, bool topOnly)
        {
            float r = radius * SS, w = stroke * SS, b = blur * SS;
            int border = Mathf.CeilToInt(r + b) + 2;
            int n = border * 2 + 2;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var px = new Color32[n * n];
            float half = n * 0.5f - b - 1f; // half extent of the shape inside the texture
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = x + 0.5f - n * 0.5f, cy = y + 0.5f - n * 0.5f;
                float rr = topOnly && cy < 0f ? 0f : r;
                float qx = Mathf.Abs(cx) - (half - rr), qy = Mathf.Abs(cy) - (half - rr);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - rr;
                float a;
                if (b > 0f) { float t = Mathf.Clamp01((d + b * 0.35f) / b); a = (1f - t) * (1f - t); }
                else if (w > 0f) a = Mathf.Clamp01(0.5f - (Mathf.Abs(d + w * 0.5f) - w * 0.5f));
                else a = Mathf.Clamp01(0.5f - d);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
        }

        static void ApplySprite(Image img, Sprite s)
        {
            img.sprite = s;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = SS;
        }

        // ------------------------------------------------------------------ Canvas
        public static Canvas CreateOverlayCanvas(string name, int sortOrder = 10)
        {
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
                Object.DontDestroyOnLoad(es);
            }

            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            canvas.pixelPerfect = true; // snap edges to whole pixels: no half-pixel blur on panels

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // ------------------------------------------------------------------ Panels
        public static RectTransform CreatePanel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var img = go.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        /// <summary>Rounded navy card + thin cyan border (+ soft shadow). Keeps the panel's rect untouched.</summary>
        public static void StyleCard(RectTransform rt, bool shadow = true, Color? fill = null)
        {
            var img = rt.GetComponent<Image>();
            ApplySprite(img, PanelSprite);
            img.color = fill ?? NavyCard;
            if (img.color.a < 0.05f) { img.raycastTarget = false; return; }   // floating bar: no frame, children float
            // top-lit shading that multiplies whatever colour is set later (toasts recolour at runtime)
            var g = rt.gameObject.AddComponent<VerticalGradient>();
            g.top = Color.white; g.bottom = new Color(0.8f, 0.8f, 0.86f, 1f);
            AddDecor(rt, "Border", RingSprite, BorderCyan).SetAsFirstSibling();
            if (shadow) AddShadow(rt);
        }

        /// <summary>Gradient header strip with a divider line at the top of a card.</summary>
        public static void AddHeaderStrip(RectTransform card, float height)
        {
            var strip = AddDecor(card, "HeaderStrip", PanelTopSprite, Color.white);
            strip.anchorMin = new Vector2(0, 1);
            strip.anchorMax = new Vector2(1, 1);
            strip.pivot = new Vector2(0.5f, 1);
            strip.sizeDelta = new Vector2(0, height);
            strip.anchoredPosition = Vector2.zero;
            var g = strip.gameObject.AddComponent<VerticalGradient>();
            g.top = HeaderTop; g.bottom = HeaderBottom;
            strip.SetAsFirstSibling(); // under the border ring and all content

            var line = AddDecor(strip, "Divider", null, BorderCyan);
            line.anchorMin = new Vector2(0, 0);
            line.anchorMax = new Vector2(1, 0);
            line.pivot = new Vector2(0.5f, 0);
            line.sizeDelta = new Vector2(0, 1.5f);
            line.anchoredPosition = Vector2.zero;
        }

        static RectTransform AddDecor(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.AddComponent<Image>();
            if (sprite != null) ApplySprite(img, sprite);
            img.color = color;
            img.raycastTarget = false;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            return rt;
        }

        static void AddShadow(RectTransform rt)
        {
            var go = new GameObject(rt.name + "_Shadow");
            go.transform.SetParent(rt.parent, false);
            go.transform.SetSiblingIndex(rt.GetSiblingIndex()); // drawn just before (behind) the panel
            var s = go.AddComponent<RectTransform>();
            s.anchorMin = rt.anchorMin;
            s.anchorMax = rt.anchorMax;
            s.pivot = rt.pivot;
            s.anchoredPosition = rt.anchoredPosition + new Vector2(0, -6);
            s.sizeDelta = rt.sizeDelta + new Vector2(ShadowBlur * 2f, ShadowBlur * 2f);
            var img = go.AddComponent<Image>();
            ApplySprite(img, ShadowSprite);
            img.color = ShadowTint;
            img.raycastTarget = false;
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            // crisp darker "base" 8 px under the card: the chunky toy-tile look of the reference UIs
            var baseRt = AddDecor(go.transform, "Base", PanelSprite, CardBase);
            baseRt.offsetMin = new Vector2(ShadowBlur, ShadowBlur - 2f);
            baseRt.offsetMax = new Vector2(-ShadowBlur, -ShadowBlur - 2f);
            rt.gameObject.AddComponent<ShadowLink>().shadow = go;
            go.SetActive(rt.gameObject.activeInHierarchy);
        }

        // ------------------------------------------------------------------ Text (TextMeshPro)
        public static TextMeshProUGUI CreateText(Transform parent, string name, string content, int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8, 4);
            rt.offsetMax = new Vector2(-8, -4);

            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.font = DefaultFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = MapAlign(alignment);
            txt.fontStyle = style == FontStyle.Bold || style == FontStyle.BoldAndItalic ? FontStyles.Bold : FontStyles.Normal;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.overflowMode = TextOverflowModes.Overflow;
            txt.raycastTarget = false;
            if (fontSize >= 26 && txt.fontStyle == FontStyles.Bold) Outline(txt, 0.22f, CardBase);   // titles
            return txt;
        }

        /// <summary>Thick outline (title / button-label look) via a shared outline material per (colour, width).
        /// Never touches txt.outlineWidth: that setter throws on texts built under inactive panels and makes one
        /// material instance per text.</summary>
        public static void Outline(TextMeshProUGUI txt, float width, Color color)
        {
            var font = txt.font != null ? txt.font : DefaultFont;
            if (font == null || font.material == null) return;
            Color32 c = color;
            int key = (c.r << 24) ^ (c.g << 16) ^ (c.b << 8) ^ Mathf.RoundToInt(width * 100f) ^ font.name.GetHashCode();
            if (!outlineMats.TryGetValue(key, out var m) || m == null)
            {
                m = new Material(font.material) { name = font.material.name + "_Outline", hideFlags = HideFlags.DontSave };
                m.EnableKeyword(ShaderUtilities.Keyword_Outline);
                m.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
                m.SetColor(ShaderUtilities.ID_OutlineColor, color);
                m.SetFloat(ShaderUtilities.ID_FaceDilate, width * 0.35f);   // keep the letter face thick inside the outline
                outlineMats[key] = m;
            }
            txt.fontSharedMaterial = m;
        }

        static readonly System.Collections.Generic.Dictionary<int, Material> outlineMats = new System.Collections.Generic.Dictionary<int, Material>();

        static TextAlignmentOptions MapAlign(TextAnchor a) => a switch
        {
            TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
            TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            _ => TextAlignmentOptions.BottomRight
        };

        // ------------------------------------------------------------------ Buttons
        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, UnityAction onClick, Vector2 sizeDelta)
            => CreateButton(parent, name, label, ToneOf(bgColor), onClick, sizeDelta, textColor);

        /// <summary>Gradient face on a darker bevel (3 px), hover +12% / press −15%, label auto-shrinks instead of wrapping.</summary>
        public static Button CreateButton(Transform parent, string name, string label, Tone tone, UnityAction onClick, Vector2 sizeDelta, Color? textColor = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = sizeDelta;

            var bevel = go.AddComponent<Image>();
            ApplySprite(bevel, ButtonSprite);
            bevel.color = ToneBevel[(int)tone];

            var faceRt = AddDecor(go.transform, "Face", ButtonSprite, Color.white);
            faceRt.offsetMin = new Vector2(0, 6);   // chunky 6 px bevel under the face
            var face = faceRt.GetComponent<Image>();
            var grad = faceRt.gameObject.AddComponent<VerticalGradient>();
            grad.top = ToneTop[(int)tone]; grad.bottom = ToneBottom[(int)tone];
            AddDecor(faceRt, "Rim", RingButtonSprite, new Color(1f, 1f, 1f, 0.45f));
            var gloss = AddDecor(faceRt, "Gloss", ButtonSprite, new Color(1f, 1f, 1f, 0.22f));   // candy shine on the top half
            gloss.anchorMin = new Vector2(0f, 0.52f);
            gloss.offsetMin = new Vector2(6f, 0f);
            gloss.offsetMax = new Vector2(-6f, -4f);
            go.AddComponent<PressBounce>();

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() =>
            {
                GameEvents.RaiseSfx(SfxType.Click);
                onClick?.Invoke();
            });

            var txt = CreateText(faceRt, "Label", label, 19, textColor ?? Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(14, 2);
            txt.rectTransform.offsetMax = new Vector2(-14, -2);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12;
            txt.fontSizeMax = 19;
            Outline(txt, 0.2f, ToneBevel[(int)tone]);
            return btn;
        }

        static ColorBlock InteractiveColors()
        {
            const float m = 1.12f; // colorMultiplier lets "highlighted" go 12% brighter than the base colour
            var cb = ColorBlock.defaultColorBlock;
            cb.colorMultiplier = m;
            cb.normalColor = Grey(1f / m);
            cb.selectedColor = Grey(1f / m);
            cb.highlightedColor = Grey(1f);
            cb.pressedColor = Grey(0.85f / m);
            cb.disabledColor = new Color(0.55f / m, 0.55f / m, 0.55f / m, 0.6f);
            cb.fadeDuration = 0.08f;
            return cb;
        }

        static Color Grey(float v) => new Color(v, v, v, 1f);

        // ------------------------------------------------------------------ Cinematic menu (text list)
        static readonly Color MenuGold = new Color(1f, 0.82f, 0.48f, 0.9f);

        /// <summary>Full-rect shade with a horizontal or vertical gradient (alpha only matters), no raycasts.</summary>
        public static RectTransform CreateShade(Transform parent, string name, Color from, Color to, bool horizontal)
        {
            var rt = AddDecor(parent, name, null, Color.white);
            if (horizontal) { var g = rt.gameObject.AddComponent<HorizontalGradient>(); g.left = from; g.right = to; }
            else { var g = rt.gameObject.AddComponent<VerticalGradient>(); g.bottom = from; g.top = to; }
            return rt;
        }

        /// <summary>Right-aligned text menu entry with a highlight bar (see <see cref="CinematicMenuItem"/>).</summary>
        public static Button CreateMenuItem(Transform parent, string name, string label, UnityAction onClick, float height = 64f, int fontSize = 40)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(600f, height);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);   // invisible but clickable

            var barRt = AddDecor(rt, "Bar", null, Color.white);
            var bg = barRt.gameObject.AddComponent<HorizontalGradient>();
            bg.left = new Color(0.04f, 0.03f, 0.08f, 0f); bg.right = new Color(0.06f, 0.04f, 0.10f, 0.82f);
            var cg = barRt.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false;
            for (int k = 0; k < 2; k++)
            {
                var line = AddDecor(barRt, k == 0 ? "LineTop" : "LineBottom", null, Color.white);
                line.anchorMin = new Vector2(0f, k == 0 ? 1f : 0f); line.anchorMax = new Vector2(1f, k == 0 ? 1f : 0f);
                line.pivot = new Vector2(0.5f, k == 0 ? 1f : 0f); line.sizeDelta = new Vector2(0f, 2f); line.anchoredPosition = Vector2.zero;
                var lg = line.gameObject.AddComponent<HorizontalGradient>();
                lg.left = new Color(MenuGold.r, MenuGold.g, MenuGold.b, 0f); lg.right = MenuGold;
            }

            var mi = go.AddComponent<CinematicMenuItem>();
            var txt = CreateText(rt, "Label", label, fontSize, mi.normal, TextAnchor.MiddleRight, FontStyle.Normal);
            txt.rectTransform.offsetMin = new Vector2(12, 0);
            txt.rectTransform.offsetMax = new Vector2(-28, 0);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            Outline(txt, 0.12f, new Color(0.05f, 0.03f, 0.08f));
            mi.bar = cg; mi.label = txt;

            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });
            return btn;
        }

        // ------------------------------------------------------------------ Pills, tags, row cards
        /// <summary>Status pill. solid = filled tag (legality, badges); otherwise tinted glass pill (HUD metrics).</summary>
        public static TextMeshProUGUI CreatePill(Transform parent, string name, string label, Tone tone, Vector2 size, bool solid, int fontSize = 16)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            ApplySprite(img, PillSprite);
            img.raycastTarget = false;
            AddDecor(rt, "Ring", RingPillSprite, Color.white);
            var txt = CreateText(rt, "Text", label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(10, 0);
            txt.rectTransform.offsetMax = new Vector2(-10, 0);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 12;
            txt.fontSizeMax = fontSize;
            SetPillTone(txt, tone, solid);
            return txt;
        }

        public static void SetPillTone(TextMeshProUGUI pillText, Tone tone, bool solid)
        {
            var pill = pillText.transform.parent;
            Color c = ToneTop[(int)tone];
            Color d = ToneBottom[(int)tone];
            pill.GetComponent<Image>().color = solid ? c : new Color(d.r, d.g, d.b, 0.93f);
            pill.Find("Ring").GetComponent<Image>().color = new Color(1f, 1f, 1f, solid ? 0.45f : 0.7f);
            Outline(pillText, 0.18f, ToneBevel[(int)tone]);   // cached shared material: cheap to call on every refresh
        }

        /// <summary>Caption colour that reads on a tinted pill of this tone (lighter tint of the tone).</summary>
        public static string CaptionHex(Tone tone) => ColorUtility.ToHtmlStringRGB(Color.Lerp(ToneTop[(int)tone], Color.white, 0.7f));

        /// <summary>List row: left accent strip, left-aligned title (+ optional subtitle), right badge. onClick null = static row.</summary>
        public static RectTransform CreateRowCard(Transform parent, string title, string subtitle, string badge, Tone accent, Tone badgeTone, UnityAction onClick, float height = 56f)
        {
            var go = new GameObject("Row");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(740f, height);
            var img = go.AddComponent<Image>();
            ApplySprite(img, PanelSprite);
            img.color = NavyRow;
            AddDecor(rt, "Border", RingSprite, new Color(1f, 1f, 1f, 0.35f));

            var strip = AddDecor(rt, "Accent", SmallSprite, ToneTop[(int)accent]);
            strip.anchorMin = new Vector2(0, 0);
            strip.anchorMax = new Vector2(0, 1);
            strip.pivot = new Vector2(0, 0.5f);
            strip.sizeDelta = new Vector2(5f, -14f);
            strip.anchoredPosition = new Vector2(8f, 0);

            float badgeW = string.IsNullOrEmpty(badge) ? 0f : Mathf.Clamp(badge.Length * 9.5f + 30f, 84f, 230f);
            bool hasSub = !string.IsNullOrEmpty(subtitle);
            var t = CreateText(rt, "Title", title, 16, Color.white, hasSub ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, FontStyle.Bold);
            t.rectTransform.offsetMin = new Vector2(24, hasSub ? 4 : 2);
            t.rectTransform.offsetMax = new Vector2(-(badgeW + 22f), hasSub ? -8 : -2);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Truncate; // TMP can't resolve "…" for the bold weight of the static font
            if (hasSub)
            {
                var s = CreateText(rt, "Sub", subtitle, 13, TextMuted, TextAnchor.LowerLeft);
                s.rectTransform.offsetMin = new Vector2(24, 7);
                s.rectTransform.offsetMax = new Vector2(-(badgeW + 22f), -4);
                s.textWrappingMode = TextWrappingModes.NoWrap;
                s.overflowMode = TextOverflowModes.Ellipsis;
            }

            if (badgeW > 0f)
            {
                var b = CreatePill(rt, "Badge", badge, badgeTone, new Vector2(badgeW, 30f), true, 14);
                var brt = (RectTransform)b.transform.parent;
                brt.anchorMin = brt.anchorMax = new Vector2(1, 0.5f);
                brt.pivot = new Vector2(1, 0.5f);
                brt.anchoredPosition = new Vector2(-12f, 0);
            }

            if (onClick != null)
            {
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.colors = InteractiveColors();
                btn.onClick.AddListener(() =>
                {
                    GameEvents.RaiseSfx(SfxType.Click);
                    onClick();
                });
            }
            else img.raycastTarget = false;
            return rt;
        }

        // ------------------------------------------------------------------ Scroll list
        /// <summary>Turns a panel into a clipped vertical ScrollRect with a thin scrollbar; returns the content to add rows to.</summary>
        public static RectTransform MakeScrollList(RectTransform panel, int spacing = 8, int padding = 4)
        {
            var viewport = AddDecor(panel, "Viewport", null, Color.clear);
            viewport.offsetMin = new Vector2(10, 10);
            viewport.offsetMax = new Vector2(-18, -10);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().raycastTarget = true; // lets the wheel/drag hit the list between rows

            var content = new GameObject("Content").AddComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var lg = AddVerticalLayout(content.gameObject, spacing, padding);
            lg.childControlHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sbRt = AddDecor(panel, "Scrollbar", PillSprite, new Color(BorderCyan.r, BorderCyan.g, BorderCyan.b, 0.10f));
            sbRt.anchorMin = new Vector2(1, 0);
            sbRt.anchorMax = new Vector2(1, 1);
            sbRt.pivot = new Vector2(1, 0.5f);
            sbRt.sizeDelta = new Vector2(6, -20);
            sbRt.anchoredPosition = new Vector2(-6, 0);
            sbRt.GetComponent<Image>().raycastTarget = true;
            var handle = AddDecor(sbRt, "Handle", PillSprite, new Color(BorderCyan.r, BorderCyan.g, BorderCyan.b, 0.65f));
            var sb = sbRt.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handle;
            sb.targetGraphic = handle.GetComponent<Image>();

            var sr = panel.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            sr.verticalScrollbar = sb;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        // ------------------------------------------------------------------ Layout
        public static HorizontalLayoutGroup AddHorizontalLayout(GameObject go, int spacing = 10, int padding = 12)
        {
            var lg = go.AddComponent<HorizontalLayoutGroup>();
            lg.spacing = spacing;
            lg.padding = new RectOffset(padding, padding, padding, padding);
            lg.childControlWidth = false;
            lg.childControlHeight = false;
            lg.childAlignment = TextAnchor.MiddleCenter;
            return lg;
        }

        public static VerticalLayoutGroup AddVerticalLayout(GameObject go, int spacing = 8, int padding = 16)
        {
            var lg = go.AddComponent<VerticalLayoutGroup>();
            lg.spacing = spacing;
            lg.padding = new RectOffset(padding, padding, padding, padding);
            lg.childControlWidth = true;
            lg.childControlHeight = false;
            lg.childForceExpandWidth = true;
            lg.childForceExpandHeight = false;
            return lg;
        }
    }

    /// <summary>Top→bottom vertex tint (button faces, header strips). Runs only when the mesh rebuilds.</summary>
    public class VerticalGradient : BaseMeshEffect
    {
        public Color top = Color.white, bottom = Color.white;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            float span = Mathf.Max(max - min, 0.001f);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.color = (Color32)((Color)v.color * Color.Lerp(bottom, top, (v.position.y - min) / span));
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Left-to-right vertex tint (cinematic menu shades, highlight bars). Runs only when the mesh rebuilds.</summary>
    public class HorizontalGradient : BaseMeshEffect
    {
        public Color left = Color.white, right = Color.white;

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); min = Mathf.Min(min, v.position.x); max = Mathf.Max(max, v.position.x); }
            float span = Mathf.Max(max - min, 0.001f);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.color = (Color32)((Color)v.color * Color.Lerp(left, right, (v.position.x - min) / span));
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Cinematic menu entry (text list, Docs/10 bagian 4.1): a dark highlight bar with thin gold lines fades in and
    /// the label slides left when the entry is hovered or selected with the keyboard (W/S, arrows, Enter).</summary>
    public class CinematicMenuItem : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        public CanvasGroup bar;
        public TMPro.TextMeshProUGUI label;
        public Color normal = new Color(0.95f, 0.90f, 0.80f), hot = Color.white;
        bool _on; float _a = -1f;

        public void OnPointerEnter(PointerEventData e) { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject); }
        public void OnSelect(BaseEventData e) { _on = true; }
        public void OnDeselect(BaseEventData e) { _on = false; }
        void OnDisable() { _on = false; Apply(0f); }

        void Update()
        {
            float target = _on ? 1f : 0f;
            if (Mathf.Abs(_a - target) < 0.001f) return;
            Apply(_a < 0f ? target : Mathf.MoveTowards(_a, target, Time.unscaledDeltaTime * 7f));
        }

        void Apply(float a)
        {
            _a = a;
            if (bar != null) bar.alpha = a;
            if (label != null)
            {
                label.color = Color.Lerp(normal, hot, a);
                label.rectTransform.anchoredPosition = new Vector2(-16f * a, 0f);
            }
        }
    }

    /// <summary>Playful press feedback: squash to 94% on press, overshoot back on release (unscaled time, no allocations).</summary>
    public class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        float _target = 1f, _scale = 1f, _vel;
        public void OnPointerDown(PointerEventData e) => _target = 0.94f;
        public void OnPointerUp(PointerEventData e) => _target = 1f;
        public void OnPointerEnter(PointerEventData e) => _target = 1.04f;
        public void OnPointerExit(PointerEventData e) => _target = 1f;
        void OnDisable() { _scale = _target = 1f; _vel = 0f; transform.localScale = Vector3.one; }
        void Update()
        {
            if (Mathf.Abs(_scale - _target) < 0.0005f && Mathf.Abs(_vel) < 0.0005f) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _vel += (_target - _scale) * 420f * dt;   // spring
            _vel *= Mathf.Exp(-22f * dt);            // damping (slight overshoot = bounce)
            _scale += _vel * dt;
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }
    }

    /// <summary>Keeps a panel's sibling shadow visible only while the panel is.</summary>
    public class ShadowLink : MonoBehaviour
    {
        public GameObject shadow;
        void OnEnable() { if (shadow) shadow.SetActive(true); }
        void OnDisable() { if (shadow) shadow.SetActive(false); }
        void OnDestroy() { if (shadow) Destroy(shadow); }
    }
}
