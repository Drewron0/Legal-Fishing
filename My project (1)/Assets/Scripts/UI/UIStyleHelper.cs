// Tactile Wooden & Maritime UI toolkit ("let the picture do the work").
// Uses generated wooden 9-slice panels, dock planks, RPG liquid orbs, helm medallions,
// and custom vector icons + 3D thumbnails in Assets/Resources/UI/.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DermagaLestari
{
    public static class UIStyleHelper
    {
        public enum Tone { Emerald, Ocean, Amber, Crimson, Slate }

        public sealed class HudBadge
        {
            public RectTransform root;
            public Image bg;
            public Image icon;
            public TextMeshProUGUI value;
            public TextMeshProUGUI sub;
            public PlateKind kind;
        }

        public sealed class OrbGauge
        {
            public RectTransform root;
            public Image liquid;
            public Image icon;
            public TextMeshProUGUI value;
            public TextMeshProUGUI caption;
        }

        public sealed class RadialGauge
        {
            public RectTransform root;
            public Image ringFill;
            public Image icon;
            public TextMeshProUGUI percentTxt;
            public TextMeshProUGUI captionTxt;
        }

        // ------------------------------------------------------------------ Maritime Wood Palette
        public static readonly Color Navy        = Hex(0x1E1610, 0.96f); // Warm dark teak wood (back-compat name)
        public static readonly Color NavyCard    = Hex(0x281D15, 0.98f); // Carved oak panel
        public static readonly Color NavyInset   = Hex(0x161B20, 0.94f); // Sunken slate/timber well
        public static readonly Color NavyRow     = Hex(0x2D2218, 0.95f); // Warm wooden list card
        public static readonly Color HeaderTop   = Hex(0x8C582D, 1.00f); // Weathered teak banner top
        public static readonly Color HeaderBottom= Hex(0x5E381A, 1.00f); // Teak banner bottom
        public static readonly Color BorderCyan  = Hex(0xD8A84E, 0.85f); // Brushed brass trim (back-compat name)
        public static readonly Color GoldBrass   = Hex(0xF0C04E, 1.00f);
        public static readonly Color Parchment   = Hex(0xF2E5C6, 1.00f);
        public static readonly Color InkDark     = Hex(0x23170E, 1.00f);
        public static readonly Color TextBody    = Hex(0xF4EAD5, 1.00f); // Warm ivory-cream
        public static readonly Color TextMuted   = Hex(0xCBB799, 1.00f); // Sand/driftwood subtext
        public static readonly Color ShadowColor = new Color(0.03f, 0.02f, 0.01f, 0.62f);

        static readonly Color[] ToneTop = {
            Hex(0x2A9D68), // Emerald (Sea-moss / legal green)
            Hex(0x1D789C), // Ocean (Teal-cerulean)
            Hex(0xD98A2B), // Amber (Warm brass-ochre)
            Hex(0xBA3B34), // Crimson (Coral-terracotta red)
            Hex(0x524438)  // Slate (Driftwood umber)
        };
        static readonly Color[] ToneBottom = {
            Hex(0x186E47), Hex(0x12526D), Hex(0xA66218), Hex(0x88241F), Hex(0x362B22)
        };
        static readonly Color[] ToneBevel = {
            Hex(0x0D422A), Hex(0x0B3347), Hex(0x63380C), Hex(0x521411), Hex(0x1E1610)
        };

        public static Color ToneColor(Tone t) => ToneTop[(int)t];
        public static Color ToneDark(Tone t)  => ToneBottom[(int)t];

        public static Tone ToneOf(Color c)
        {
            if (c.r > 0.55f && c.g < 0.35f) return Tone.Crimson;
            if (c.r > 0.65f && c.g > 0.35f && c.b < 0.30f) return Tone.Amber;
            if (c.g > 0.52f && c.g >= c.b * 1.15f) return Tone.Emerald;
            if (c.b > 0.50f && c.b >= c.r * 1.3f) return Tone.Ocean;
            return Tone.Slate;
        }

        public static Color Opaque(Color c) { c.a = 1f; return c; }

        public static Color Hex(int rgb, float a = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, a);

        public static string Num(string text) => text;

        // ------------------------------------------------------------------ Fonts & Sprite Cache
        // Enter Play Mode runs without domain reload (ProjectSettings/EditorSettings): reset static state each Play.
        // Without this, cached outline materials keep pointing at a dynamic font atlas from the previous Play
        // session and every outlined text renders invisible (found in QA 2026-11-29).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            foreach (var m in outlineMats.Values) if (m != null) Object.Destroy(m);
            outlineMats.Clear();
            _spriteCache.Clear();
            _font = _condensedFont = _titleFont = _docFont = null;
            _fallbackPanel = _fallbackButton = _fallbackPill = _fallbackRing = _fallbackSmall = _fallbackRounded = null;
        }

        // Fonts are the user's picks (Docs/13 bagian 2); sizes and spacing follow the feat/ui-refinement layout:
        // - New Rocker: headings (H1-H3), button labels, navigation items
        // - Domine: body text, descriptions, dialogue, HUD stats, captions, numeric values
        // - Special Elite: document-style overlays only (daily ecological report, harbour notices)
        static TMP_FontAsset _font, _condensedFont, _titleFont, _docFont;

        /// <summary>Primary body, caption, and numeric font (Domine; Barlow SemiBold as fallback).</summary>
        public static TMP_FontAsset DefaultFont =>
            _font != null ? _font : (_font = Resources.Load<TMP_FontAsset>("Fonts/Domine SDF") ?? Resources.Load<TMP_FontAsset>("Fonts/Barlow-SemiBold SDF"));

        /// <summary>Primary heading and button font (New Rocker).</summary>
        public static TMP_FontAsset TitleFont =>
            _titleFont != null ? _titleFont : (_titleFont = Resources.Load<TMP_FontAsset>("Fonts/NewRocker-Regular SDF") ?? DefaultFont);

        /// <summary>Typewriter (Special Elite) for document-style UI only (daily ecological report, harbour event notices).</summary>
        public static TMP_FontAsset DocumentFont =>
            _docFont != null ? _docFont : (_docFont = Resources.Load<TMP_FontAsset>("Fonts/SpecialElite-Regular SDF") ?? DefaultFont);

        public static void ApplyDocumentFont(TextMeshProUGUI t)
        {
            if (t == null || DocumentFont == null) return;
            t.font = DocumentFont;
            t.fontSharedMaterial = DocumentFont.material;
            t.fontStyle = FontStyles.Normal;
        }

        public static void ApplyBodyFont(TextMeshProUGUI t)
        {
            if (t == null || DefaultFont == null) return;
            t.font = DefaultFont;
            t.fontSharedMaterial = DefaultFont.material;
            t.fontStyle = FontStyles.Normal;
        }

        /// <summary>Legacy alias: numeric values and statistics use the body font (<see cref="DefaultFont"/>).</summary>
        public static TMP_FontAsset CondensedFont => DefaultFont;

        static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        static Sprite _fallbackPanel, _fallbackButton, _fallbackPill, _fallbackRing, _fallbackSmall, _fallbackRounded;

        public static Sprite PanelSprite    => LoadUI("UI/ui_wood_panel", ref _fallbackPanel, () => MakeRounded(40, 12, 0f, 12, 1f, 0.35f));
        public static Sprite TackleSprite   => LoadUI("UI/ui_wood_panel_tackle", ref _fallbackPanel, () => PanelSprite);
        public static Sprite SlotSprite     => LoadUI("UI/ui_wood_slot", ref _fallbackPanel, () => PanelSprite);
        public static Sprite ParchmentSprite=> LoadUI("UI/ui_parchment_card", ref _fallbackPanel, () => PanelSprite);
        /// <summary>Solid wooden board without the dark hollow centre, for small boards such as the tutorial ribbon.</summary>
        public static Sprite BoardSprite    => LoadUI("UI/ui_wood_board", ref _fallbackPanel, () => PanelSprite);
        /// <summary>Plain white rounded rectangle (9-sliced) for tinted frames such as thumbnail frames.</summary>
        public static Sprite RoundedSprite  => _fallbackRounded ?? (_fallbackRounded = MakeRounded(48, 14, 0f, 16, 1f, 0f));
        public static Sprite HeaderSprite   => LoadUI("UI/ui_wood_header", ref _fallbackButton, () => ButtonSprite);
        public static Sprite BarSprite      => LoadUI("UI/ui_wood_bar", ref _fallbackButton, () => PanelSprite);
        public static Sprite PlanksBgSprite => LoadUI("UI/ui_wood_planks_bg", ref _fallbackSmall, () => SmallSprite);
        public static Sprite TabSprite      => LoadUI("UI/ui_tab_wood", ref _fallbackButton, () => ButtonSprite);
        // rounded 3D button (user 2026-12-01: "buttonnya jangan kotak tapi agak melingkar"); radius ~45% of the height
        public static Sprite ButtonSprite   => LoadUI("UI/Badges/btn_round", ref _fallbackButton, () => MakeRounded(32, 14, 0f, 14, 1f, 0.3f));

        /// <summary>Keeps the button ends round at any height (the 9-slice border scales with the button).</summary>
        public static void RoundButtonImage(Image img, float h)
        {
            ApplySprite(img, ButtonSprite);
            img.pixelsPerUnitMultiplier = 96f / Mathf.Max(20f, h);
        }

        // Layered 3D buttons (user 2026-12-02: round buttons like the red X, long buttons more 3D and realistic):
        // tinted enamel face over a thick dark lip, brass bezel and a glass highlight. generate_ui_buttons3d.py
        public static Sprite Btn3DFace  => LoadUI("UI/Badges/btn3d_face", ref _fallbackButton, () => ButtonSprite);
        public static Sprite Btn3DRim   => LoadUISprite("UI/Badges/btn3d_rim");
        public static Sprite Btn3DGloss => LoadUISprite("UI/Badges/btn3d_gloss");
        public static Sprite Circ3DFace => LoadUI("UI/Badges/circ3d_face", ref _fallbackRing, () => CircleSprite);
        public static Sprite Circ3DRim  => LoadUISprite("UI/Badges/circ3d_rim");
        public static Sprite Circ3DGloss=> LoadUISprite("UI/Badges/circ3d_gloss");

        /// <summary>Height of the visible side wall under a button face: the face sinks onto it when pressed.</summary>
        public static float ButtonLip(float h) => Mathf.Clamp(h * 0.12f, 4f, 7f);

        static void Capsule3D(Image img, Sprite sp, float h)
        {
            ApplySprite(img, sp);
            img.pixelsPerUnitMultiplier = 96f / Mathf.Max(20f, h);
        }

        /// <summary>Lip + face + bezel + gloss for a long (capsule) button. Returns the face; labels and icons go inside it.</summary>
        static RectTransform BuildCapsuleButton(GameObject go, Tone tone, float h)
        {
            float lip = ButtonLip(h);
            var lipImg = go.AddComponent<Image>();
            Capsule3D(lipImg, Btn3DFace, h);
            lipImg.color = ToneBevel[(int)tone];

            var faceRt = AddDecor(go.transform, "Face", Btn3DFace, Color.white);
            faceRt.offsetMin = new Vector2(0f, lip);
            Capsule3D(faceRt.GetComponent<Image>(), Btn3DFace, h - lip);
            var grad = faceRt.gameObject.AddComponent<VerticalGradient>();
            grad.top = ToneTop[(int)tone]; grad.bottom = ToneBottom[(int)tone];
            if (Btn3DRim != null) Capsule3D(AddDecor(faceRt, "Rim", Btn3DRim, Color.white).GetComponent<Image>(), Btn3DRim, h - lip);
            if (Btn3DGloss != null) Capsule3D(AddDecor(faceRt, "Gloss", Btn3DGloss, Color.white).GetComponent<Image>(), Btn3DGloss, h - lip);

            var pb = go.AddComponent<PressBounce>();
            pb.sink = faceRt; pb.depth = lip * 0.8f;
            return faceRt;
        }
        // Badges, chips and stat backgrounds: flat rounded rectangle, radius 8 (Docs/13 bagian 4). The old wood pill had a
        // 28 px 9-slice end on a 22-26 px tall badge, which squeezed its ends into points (user 2026-12-01).
        public static Sprite PillSprite     => _fallbackPill ?? (_fallbackPill = MakeRounded(32, 8, 0f, 10, 1f, 0f));
        public static Sprite CircleSprite   => LoadUI("UI/ui_circle_btn", ref _fallbackRing, () => PillSprite);
        public static Sprite CircleWoodSprite => LoadUI("UI/ui_circle_wood_btn", ref _fallbackRing, () => PillSprite);
        public static Sprite OrbRingSprite  => LoadUI("UI/ui_orb_ring", ref _fallbackRing, () => PillSprite);
        public static Sprite OrbFillSprite  => LoadUI("UI/ui_orb_fill", ref _fallbackRing, () => PillSprite);
        public static Sprite OrbMaskSprite  => LoadUI("UI/ui_orb_mask", ref _fallbackRing, () => PillSprite);
        public static Sprite RadialRingSprite => LoadUI("UI/ui_ring_progress", ref _fallbackRing, () => PillSprite);
        public static Sprite CastCircleSprite => LoadUI("UI/ui_cast_circle", ref _fallbackRing, () => CircleWoodSprite);
        public static Sprite CastArcSprite  => LoadUI("UI/ui_cast_arc", ref _fallbackButton, () => PillSprite);
        public static Sprite MedallionSprite=> LoadUI("UI/ui_medallion_ring", ref _fallbackRing, () => CircleWoodSprite);
        public static Sprite OpenBookSprite => LoadUI("UI/ui_open_book", ref _fallbackPanel, () => PanelSprite);
        public static Sprite SeaChartSprite => LoadUI("UI/ui_sea_chart", ref _fallbackPanel, () => ParchmentSprite);
        public static Sprite RingSprite     => _fallbackRing ?? (_fallbackRing = MakeRounded(40, 12, 2f, 12, 0.55f, 0f));
        public static Sprite RingButtonSprite => RingSprite;
        public static Sprite RingPillSprite => RingSprite;
        public static Sprite ShadowSprite   => MakeShadow();
        public static Sprite SmallSprite    => _fallbackSmall ?? (_fallbackSmall = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));

        static Sprite LoadUI(string resourcePath, ref Sprite fallbackSlot, System.Func<Sprite> fallbackBuilder)
        {
            if (_spriteCache.TryGetValue(resourcePath, out var cached) && cached != null) return cached;
            var loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded != null) { _spriteCache[resourcePath] = loaded; return loaded; }
            if (fallbackSlot == null) fallbackSlot = fallbackBuilder();
            return fallbackSlot;
        }

        /// <summary>Any sprite under Resources (cached), e.g. "UI/ui_reel_ring".</summary>
        public static Sprite LoadUISprite(string resourcePath)
        {
            if (_spriteCache.TryGetValue(resourcePath, out var cached) && cached != null) return cached;
            var s = Resources.Load<Sprite>(resourcePath);
            if (s != null) _spriteCache[resourcePath] = s;
            return s;
        }

        public static Sprite GetIcon(string iconName)
        {
            if (string.IsNullOrEmpty(iconName)) return null;
            string key = "UI/Icons/" + iconName;
            if (_spriteCache.TryGetValue(key, out var cached)) return cached;
            var s = Resources.Load<Sprite>(key);
            if (s != null) _spriteCache[key] = s;
            return s;
        }

        public static Sprite GetThumbnail(string modelOrKey, string fallbackIcon = "ico_fish")
        {
            if (!string.IsNullOrEmpty(modelOrKey))
            {
                string key = "UI/Thumbnails/" + modelOrKey;
                if (_spriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
                var s = Resources.Load<Sprite>(key);
                if (s != null) { _spriteCache[key] = s; return s; }
            }
            return GetIcon(fallbackIcon);
        }

        public static Sprite GetGearSprite(string gearId, string iconKey = null)
        {
            if (!string.IsNullOrEmpty(iconKey))
            {
                var own = GetIcon(iconKey);
                if (own != null) return own; // new gear with its own rendered icon
            }
            string icon = gearId switch
            {
                "gear_rod_bamboo"        => "item_rod_bamboo",
                "gear_rod_carbon_pro"    => "item_rod_carbon",
                "gear_circle_hook_rig"   => "item_hook",
                "gear_handline"          => "ico_hook",
                "gear_handline_nylon"    => "ico_hook",
                "gear_rod_fiber"         => "item_rod_bamboo",
                "gear_troll_basic"       => "item_rod_carbon",
                "gear_troll_jig"         => "item_rod_carbon",
                "gear_bubu_fold"         => "item_bubu",
                "gear_net_fine_illegal"  => "item_net",
                "gear_bomb_potas_illegal"=> "item_bomb",
                _ => "item_rod_bamboo"
            };
            return GetIcon(icon) ?? GetIcon("ico_rod");
        }

        public static string GetShopItemIconName(string itemId) => itemId switch
        {
            "cons_bait_udang" => "item_bait_shrimp",
            "cons_bait_cumi" => "item_bait_squid",
            "cons_meal_nasi" => "item_meal_nasi",
            "cons_meal_kotak_kertas" => "item_meal_paper",
            "cons_ice_block" => "item_ice",
            "cons_guide_kkp" => "item_book_kkp",
            "upg_cooler_large" => "item_cooler",
            "upg_engine_efficient" => "item_engine",
            "upg_vms_transponder" => "item_vms",
            "dec_lifejacket_kit" => "item_lifejacket",
            "dec_nav_lights" => "item_lights",
            "dec_paint_stealth" => "item_paint",
            _ => "ico_crate"
        };

        public static Sprite GetNpcPortrait(string speaker)
        {
            string s = (speaker ?? "").ToLowerInvariant();
            string key = s.Contains("larasati") || s.Contains("psdkp") ? "NPC_Larasati"
                : s.Contains("darma") || s.Contains("penadah") ? "NPC_Darma"
                : s.Contains("sari") ? "NPC_MbakSari"
                : s.Contains("sabar") ? "NPC_PakSabar"
                : "NPC_Raka";
            return GetThumbnail(key, "ico_anchor");
        }

        static Sprite MakeRounded(int size, int r, float stroke, int border, float bodyAlpha, float topEdge)
        {
            var tex = new Texture2D(size, size, TextureFormat.ARGB32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            float maxD = size - 1f, sMin = r - stroke;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Clamp(x, r, maxD - r) - x, py = Mathf.Clamp(y, r, maxD - r) - y;
                float d = Mathf.Sqrt(px * px + py * py);
                float outA = Mathf.Clamp01(r - d + 0.5f);
                float a = stroke > 0f ? outA * (1f - Mathf.Clamp01(sMin - d + 0.5f)) : outA * bodyAlpha;
                float rim = stroke == 0f && topEdge > 0f && y >= size - r ? ((y - (size - r)) / (float)r) * topEdge : 0f;
                float c = stroke > 0f ? 1f : Mathf.Clamp01(1f + rim);
                tex.SetPixel(x, y, new Color(c, c, c, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        }

        static Sprite MakeShadow()
        {
            const int S = 44, pad = 10, r = 10;
            var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp };
            float min = pad + r, max = S - 1 - pad - r;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float px = Mathf.Clamp(x, min, max) - x, py = Mathf.Clamp(y, min, max) - y;
                float d = Mathf.Sqrt(px * px + py * py) - r;
                float a = Mathf.Clamp01(1f - Mathf.Max(d, 0f) / pad);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        }

        // ---- soft contact shadow + orb shading (user 2026-12-06: the tutorial board had none, the Eco ring looked flat)
        static Sprite _softCircle, _orbShade;

        /// <summary>Round, feathered blob: the shadow under a ring or orb.</summary>
        public static Sprite SoftCircleSprite
        {
            get
            {
                if (_softCircle != null) return _softCircle;
                const int S = 64;
                var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float r = Mathf.Sqrt(Mathf.Pow((x + 0.5f) / S - 0.5f, 2f) + Mathf.Pow((y + 0.5f) / S - 0.5f, 2f)) * 2f;
                    float a = 1f - Mathf.SmoothStep(0.55f, 1f, r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                tex.Apply();
                return _softCircle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        /// <summary>Light and dark painted over a ring gauge (same geometry as ui_ring_progress: ring from 0.72 to 0.94 of the
        /// radius): a rounded tube lit from the top left, a glassy dome with a highlight above and a dark crescent below.</summary>
        public static Sprite OrbShadeSprite
        {
            get
            {
                if (_orbShade != null) return _orbShade;
                const int S = 192;
                var tex = new Texture2D(S, S, TextureFormat.ARGB32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color[S * S];
                var light = new Vector2(-0.5f, 0.86f).normalized;
                for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float nx = ((x + 0.5f) / S - 0.5f) * 2f, ny = ((y + 0.5f) / S - 0.5f) * 2f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color c = new Color(1f, 1f, 1f, 0f);
                    if (r >= 0.70f && r <= 0.96f)
                    {
                        // ring: tube cross-section u 0..1, lit side by the angle to the light
                        float u = Mathf.Clamp01((r - 0.72f) / 0.22f);
                        float tube = 1f - Mathf.Pow(Mathf.Abs(2f * u - 1f), 2f);
                        float t = (nx * light.x + ny * light.y) / Mathf.Max(r, 0.001f);
                        float edge = Mathf.Clamp01((r - 0.70f) / 0.03f) * Mathf.Clamp01((0.96f - r) / 0.03f);
                        if (t > 0f) c = new Color(1f, 1f, 1f, 0.55f * Mathf.Pow(t, 1.4f) * Mathf.Lerp(0.35f, 1f, tube) * edge);
                        else c = new Color(0f, 0f, 0f, 0.45f * Mathf.Pow(-t, 1.2f) * edge);
                        // thin dark seam on the outside edge, light seam on the inside edge: a raised lip
                        if (u > 0.9f) c = Color.Lerp(c, new Color(0f, 0f, 0f, 0.35f), (u - 0.9f) * 6f * edge);
                    }
                    else if (r < 0.70f)
                    {
                        // dome: highlight ellipse in the upper half, dark crescent at the bottom edge, soft rim shade all round
                        float ex = nx / 0.50f, ey = (ny - 0.36f) / 0.22f;
                        float hi = Mathf.Clamp01(1f - Mathf.Sqrt(ex * ex + ey * ey));
                        float low = Mathf.Clamp01((-ny - 0.15f) / 0.55f) * Mathf.Clamp01((r - 0.25f) / 0.45f);
                        float rim = Mathf.Clamp01((r - 0.56f) / 0.14f);
                        float a = hi * hi * (3f - 2f * hi) * 0.42f;
                        if (a > 0.001f) c = new Color(1f, 1f, 1f, a);
                        float d = Mathf.Clamp01(low * 0.24f + rim * 0.10f);
                        if (d > 0.001f)
                        {   // dark over the highlight: straight-alpha 'over', so the colour fades to black as the dark wins
                            float outA = d + c.a * (1f - d);
                            float k = c.a * (1f - d) / Mathf.Max(outA, 0.001f);
                            c = new Color(k, k, k, outA);
                        }
                    }
                    px[y * S + x] = c;
                }
                tex.SetPixels(px);
                tex.Apply();
                return _orbShade = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
            }
        }

        /// <summary>A hard-edged shadow lip: the panel's own sprite, dark, a few pixels lower, exactly the panel's shape (like the
        /// thick lip under the settings and X buttons and the colourful plates). Follows the panel's size, position and sprite and
        /// shows and hides with it. A blurred rectangle did not match the wooden shapes and read as too big (user 2026-12-06).</summary>
        public static void AddSoftShadow(RectTransform rt, float spread = 0f, float drop = 4f, float alpha = 0.55f)
        {
            if (rt == null || rt.parent == null || rt.parent.Find(rt.name + "_Shadow") != null) return;
            var sh = new GameObject(rt.name + "_Shadow").AddComponent<RectTransform>();
            sh.SetParent(rt.parent, false);
            sh.SetSiblingIndex(rt.GetSiblingIndex());
            var si = sh.gameObject.AddComponent<Image>();
            si.color = new Color(0.02f, 0.015f, 0.01f, alpha);
            si.raycastTarget = false;
            sh.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var f = rt.gameObject.AddComponent<ShadowFollow>();
            f.target = rt; f.shadow = sh; f.shadowImg = si; f.targetImg = rt.GetComponent<Image>(); f.spread = spread; f.drop = drop;
            f.Sync();
        }

        public static void ApplySprite(Image img, Sprite sp, Image.Type type = Image.Type.Sliced)
        {
            img.sprite = sp;
            img.type = (sp != null && sp.border != Vector4.zero) ? type : Image.Type.Simple;
        }

        // ------------------------------------------------------------------ Canvas & Panels
        /// <summary>Exactly one persistent EventSystem with the Input System UI module. Without it no button reacts to mouse
        /// or keyboard (it was dropped in the wooden UI rewrite and found in QA 2026-11-29; scripted tests did not notice).</summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            Object.DontDestroyOnLoad(es);
        }

        public static Canvas CreateOverlayCanvas(string name, int sortOrder = 10)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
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

        public static RectTransform CreatePlankBackdrop(Transform parent, string name = "PlankBackdrop", float alpha = 0.96f)
        {
            var rt = CreatePanel(parent, name, new Color(1f, 1f, 1f, alpha), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = rt.GetComponent<Image>();
            var sp = PlanksBgSprite;
            if (sp != null && sp != SmallSprite)
            {
                img.sprite = sp;
                img.type = Image.Type.Tiled;
                img.color = new Color(0.86f, 0.78f, 0.68f, alpha);
            }
            else
            {
                img.color = new Color(0.16f, 0.11f, 0.08f, alpha);
            }
            var shade = CreateShade(rt, "Vignette", new Color(0.05f, 0.03f, 0.01f, 0.55f), new Color(0.05f, 0.03f, 0.01f, 0.15f), false);
            shade.GetComponent<Image>().raycastTarget = false;
            return rt;
        }

        /// <summary>Drop shadows under 2D UI are off (tester 2026-11-30: not needed, and they read as too far).</summary>
        static readonly bool DrawShadows = false;

        public static void StyleCard(RectTransform rt, bool shadow = true, Color? fill = null)
        {
            var img = rt.GetComponent<Image>();
            bool useWoodTex = fill == null || fill.Value == NavyCard || fill.Value == Navy || fill.Value == NavyRow;
            if (useWoodTex && PanelSprite != _fallbackPanel)
            {
                ApplySprite(img, PanelSprite);
                img.color = Color.white;
            }
            else if (fill != null && fill.Value == Parchment && ParchmentSprite != _fallbackPanel)
            {
                ApplySprite(img, ParchmentSprite);
                img.color = Color.white;
            }
            else if (fill != null && fill.Value == NavyInset && SlotSprite != _fallbackPanel)
            {
                ApplySprite(img, SlotSprite);
                img.color = Color.white;
            }
            else
            {
                ApplySprite(img, PanelSprite);
                img.color = fill ?? NavyCard;
            }

            if (DrawShadows && shadow && rt.parent != null && rt.parent.Find(rt.name + "_Shadow") == null) // no drop shadows on 2D UI (tester 2026-11-30)
            {
                var sh = new GameObject(rt.name + "_Shadow").AddComponent<RectTransform>();
                sh.SetParent(rt.parent, false);
                sh.SetSiblingIndex(rt.GetSiblingIndex());
                sh.anchorMin = rt.anchorMin; sh.anchorMax = rt.anchorMax; sh.pivot = rt.pivot;
                sh.sizeDelta = rt.sizeDelta + new Vector2(28, 28);
                sh.anchoredPosition = rt.anchoredPosition + new Vector2(0, -8);
                var si = sh.gameObject.AddComponent<Image>();
                ApplySprite(si, ShadowSprite);
                si.color = ShadowColor; si.raycastTarget = false;
                sh.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                rt.gameObject.AddComponent<ShadowLink>().shadow = sh.gameObject;
            }
        }

        public static void StyleTackleBox(RectTransform rt, bool shadow = true)
        {
            var img = rt.GetComponent<Image>();
            ApplySprite(img, TackleSprite);
            img.color = Color.white;
            if (DrawShadows && shadow && rt.parent != null && rt.parent.Find(rt.name + "_Shadow") == null) // no drop shadows on 2D UI (tester 2026-11-30)
            {
                var sh = new GameObject(rt.name + "_Shadow").AddComponent<RectTransform>();
                sh.SetParent(rt.parent, false);
                sh.SetSiblingIndex(rt.GetSiblingIndex());
                sh.anchorMin = rt.anchorMin; sh.anchorMax = rt.anchorMax; sh.pivot = rt.pivot;
                sh.sizeDelta = rt.sizeDelta + new Vector2(32, 32);
                sh.anchoredPosition = rt.anchoredPosition + new Vector2(0, -10);
                var si = sh.gameObject.AddComponent<Image>();
                ApplySprite(si, ShadowSprite);
                si.color = ShadowColor; si.raycastTarget = false;
                sh.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                rt.gameObject.AddComponent<ShadowLink>().shadow = sh.gameObject;
            }
        }

        /// <summary>Solid wooden board (no hollow centre, no shadow). Keep text <see cref="BoardPad"/> away from the edges:
        /// the corner bolts sit inside that margin.</summary>
        /// <summary>Window style (user 2026-12-01): the hollow wooden frame is only for important moments (sea events, the
        /// day report, story dialogue, the ending); every other window is a solid plank board.</summary>
        public static void SetCardImportant(RectTransform card, bool important)
        {
            HideLeather(card);
            if (important) { StyleCard(card); return; }
            StyleBoard(card);
            // a lighter wooden strip sits on this board: darken the board so the two woods do not blend (user 2026-12-01:
            // never stack two boxes with the same texture without contrast)
            card.GetComponent<Image>().color = new Color(0.70f, 0.62f, 0.56f, 1f);
        }

        /// <summary>The pocket book window is bound in leather (user 2026-12-01).</summary>
        /// Three layers so the grain never stretches (user 2026-12-02): the rounded base with a dark rim, the pebbled
        /// grain tiled at its real size inside it, and the stitched seam with worn edges on top.
        public static void SetCardLeather(RectTransform card)
        {
            var img = card.GetComponent<Image>();
            var baseSp = LoadUISprite("UI/Badges/leather_base");
            var grainSp = LoadUISprite("UI/Badges/leather_tile");
            var stitchSp = LoadUISprite("UI/Badges/leather_stitch");
            if (baseSp == null || grainSp == null || stitchSp == null) return;
            ApplySprite(img, baseSp);
            img.pixelsPerUnitMultiplier = 1f;
            img.color = Color.white;
            var grain = LeatherLayer(card, "LeatherGrain", grainSp, 14f);
            grain.type = Image.Type.Tiled;
            grain.pixelsPerUnitMultiplier = 1f;
            var stitch = LeatherLayer(card, "LeatherStitch", stitchSp, 0f);
            ApplySprite(stitch, stitchSp);
            grain.transform.SetSiblingIndex(0);
            stitch.transform.SetSiblingIndex(1);
        }

        static Image LeatherLayer(RectTransform card, string name, Sprite sp, float inset)
        {
            var t = card.Find(name);
            Image im;
            if (t == null)
            {
                im = new GameObject(name).AddComponent<Image>();
                im.transform.SetParent(card, false);
                im.raycastTarget = false;
            }
            else im = t.GetComponent<Image>();
            im.gameObject.SetActive(true);
            im.sprite = sp;
            var r = im.rectTransform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset); r.offsetMax = new Vector2(-inset, -inset);
            return im;
        }

        static void HideLeather(RectTransform card)
        {
            foreach (var n in new[] { "LeatherGrain", "LeatherStitch" })
            {
                var t = card.Find(n);
                if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
            }
        }

        public static void StyleBoard(RectTransform rt)
        {
            var img = rt.GetComponent<Image>();
            ApplySprite(img, BoardSprite);
            img.color = Color.white;
        }

        // ------------------------------------------------------------------ Spacing & text roles (tester 2026-11-30)
        /// <summary>Inner margin of a framed card: clears the 36 px wooden frame and its corner bolts.</summary>
        public const float CardPad = 52f;
        /// <summary>Inner margin of a solid board (bolts sit about 13 px in from each corner).</summary>
        public const float BoardPad = 30f;
        /// <summary>Side margin inside a header strip / plaque: its bolts sit about 20 px in from each end.</summary>
        public const float StripPad = 44f;
        /// <summary>Five-step typographic hierarchy at 1600x900 reference (Docs/13 bagian 2.2):
        /// H1 40 (main screen titles), H2 27 (modal/card titles), H3 20 (section headings &amp; buttons),
        /// Body 18 (descriptions &amp; dialogue), Caption 16 (secondary labels &amp; stats). One step under the
        /// feat/ui-refinement numbers because Domine and New Rocker are wider than Barlow.</summary>
        public const int H1Size = 40, H2Size = 27, H3Size = 20;
        public const int HeaderSize = H2Size, BodySize = 18, CaptionSize = 16;

        /// <summary>Gap between an icon and its text, and the least distance from an icon to its container edge.</summary>
        public const float IconGap = 10f, IconInset = 12f;

        public enum TextRole { H1, H2, H3, Body, Caption }

        public static int RoleSize(TextRole role) => role switch
        {
            TextRole.H1 => H1Size,
            TextRole.H2 => H2Size,
            TextRole.H3 => H3Size,
            TextRole.Body => BodySize,
            _ => CaptionSize
        };

        public static bool IsHeadingRole(TextRole role) => role == TextRole.H1 || role == TextRole.H2 || role == TextRole.H3;

        /// <summary>Applies an explicit typographic role: font family, clean default material, normal style, and size.</summary>
        public static void SetRole(TextMeshProUGUI t, TextRole role)
        {
            if (t == null) return;
            var f = IsHeadingRole(role) ? TitleFont : DefaultFont;
            if (f != null) { t.font = f; t.fontSharedMaterial = f.material; }
            t.fontStyle = FontStyles.Normal;
            float size = RoleSize(role);
            t.fontSize = size;
            if (t.enableAutoSizing) { t.fontSizeMax = size; t.fontSizeMin = Mathf.Min(t.fontSizeMin, size); }
        }

        /// <summary>Snaps any requested size to the five-step scale (display sizes of 60+ are kept for the main menu logo).</summary>
        public static int SnapSize(float size, bool heading)
        {
            if (size >= 60f) return Mathf.RoundToInt(size);
            if (heading)
            {
                if (size >= 35f) return H1Size;
                if (size >= 25f) return H2Size;
                return H3Size;
            }
            return size >= 17f ? BodySize : CaptionSize;
        }

        public static TextMeshProUGUI CreateHeaderText(Transform parent, string name, string content, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
        {
            var t = CreateText(parent, name, content, TextRole.H2, color ?? Parchment, align);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = H3Size; t.fontSizeMax = H2Size; // at most one controlled step to H3
            return t;
        }

        public static TextMeshProUGUI CreateBodyText(Transform parent, string name, string content, TextAnchor align = TextAnchor.UpperLeft, Color? color = null)
        {
            var t = CreateText(parent, name, content, TextRole.Body, color ?? TextBody, align);
            t.lineSpacing = 6f;
            return t;
        }

        public static TextMeshProUGUI CreateCaptionText(Transform parent, string name, string content, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
        {
            var t = CreateText(parent, name, content, TextRole.Caption, color ?? TextMuted, align);
            t.lineSpacing = 4f;
            return t;
        }

        public sealed class ModalCard
        {
            public RectTransform backdrop, card, strip, body;
            public TextMeshProUGUI title;
            public Image titleIcon;
            public Button close;
        }

        /// <summary>Sets a card title and its icon (every H2 card title has one, Docs/13 bagian 4).</summary>
        public static void SetModalTitle(ModalCard mc, string text, string icon)
        {
            if (mc == null) return;
            mc.title.text = text;
            SetTitleIcon(mc.titleIcon, icon);
        }

        public static void SetTitleIcon(Image titleIcon, string icon)
        {
            if (titleIcon == null) return;
            var sp = GetIcon(icon);
            titleIcon.sprite = sp;
            titleIcon.enabled = sp != null;
            var c = titleIcon.transform.parent != null ? titleIcon.transform.parent.GetComponent<IconLabelCentering>() : null;
            if (c != null) { c.icon = sp != null ? titleIcon.rectTransform : null; c.Refresh(); }
        }

        /// <summary>Standard modal: dark backdrop (a click outside the card closes it when allowed), framed card, header strip
        /// with the title centred both ways and the round X centred in the strip, and a padded body rect clear of the frame.</summary>
        public static ModalCard CreateModalCard(Transform parent, string name, Vector2 size, string title,
            UnityAction onClose, bool closeOnBackdrop, float stripH = 64f, string icon = null, bool important = false)
        {
            var bg = CreatePanel(parent, name, new Color(0.02f, 0.03f, 0.05f, 0.72f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var mc = new ModalCard { backdrop = bg };
            if (closeOnBackdrop && onClose != null) AddBackdropClose(bg.gameObject, onClose);

            var card = CreatePanel(bg, "Card", NavyCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
            SetCardImportant(card, important);
            card.gameObject.AddComponent<ClickBlocker>(); // clicks on the card never reach the backdrop
            mc.card = card;

            var strip = AddHeaderStrip(card, stripH);
            mc.strip = strip;
            // title group: icon + H2 title centred together in the strip, clear of the close button
            var group = new GameObject("TitleGroup").AddComponent<RectTransform>();
            group.SetParent(strip, false);
            group.anchorMin = Vector2.zero; group.anchorMax = Vector2.one;
            group.offsetMin = new Vector2(96f, 4f); group.offsetMax = new Vector2(-96f, -2f);
            mc.title = CreateHeaderText(group, "Title", title);
            mc.titleIcon = CreateIcon(group, "TitleIcon", icon, 28f, Parchment);
            var ilc = group.gameObject.AddComponent<IconLabelCentering>();
            ilc.label = mc.title; ilc.maxSize = H2Size; ilc.minSize = H3Size; ilc.gap = IconGap; ilc.pad = 0f;
            SetTitleIcon(mc.titleIcon, icon);

            if (onClose != null) mc.close = AddStripClose(strip, onClose);

            var body = new GameObject("Body").AddComponent<RectTransform>();
            body.SetParent(card, false);
            body.anchorMin = Vector2.zero; body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(CardPad - 4f, CardPad - 12f);
            body.offsetMax = new Vector2(-(CardPad - 4f), -(stripH + 22f));
            mc.body = body;
            return mc;
        }

        /// <summary>Round red X centred vertically inside a header strip, clear of the strip's right bolt.</summary>
        public static Button AddStripClose(RectTransform strip, UnityAction onClose)
        {
            var b = CreateCircleButton(strip, "CloseBtn", "ico_close", Tone.Crimson, onClose, 42f, true, "X");
            var c = (RectTransform)b.transform;
            c.anchorMin = c.anchorMax = new Vector2(1f, 0.5f);
            c.pivot = new Vector2(0.5f, 0.5f);
            c.anchoredPosition = new Vector2(-StripPad - 21f, 0f);
            return b;
        }

        /// <summary>Clicking the dark area behind a card runs onClose (the card itself needs a <see cref="ClickBlocker"/>).</summary>
        public static void AddBackdropClose(GameObject backdrop, UnityAction onClose)
        {
            var b = backdrop.GetComponent<Button>() ?? backdrop.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(onClose);
        }

        public static RectTransform AddHeaderStrip(RectTransform card, float height)
        {
            var bar = AddDecor(card, "HeaderStrip", HeaderSprite, Color.white);
            AddFasteners(bar, PlateKind.Modal, 11f, 14f);
            bar.anchorMin = new Vector2(0f, 1f); bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.sizeDelta = new Vector2(-18f, height);
            bar.anchoredPosition = new Vector2(0f, -8f);
            bar.SetAsFirstSibling();
            return bar;
        }

        public static RectTransform AddDecor(Transform parent, string name, Sprite sp, Color c)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            if (sp != null) ApplySprite(img, sp);
            img.color = c; img.raycastTarget = false;
            return rt;
        }

        public static Image CreateIcon(Transform parent, string name, string iconName, float size, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.sprite = GetIcon(iconName);
            img.preserveAspect = true;
            img.color = tint ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static Image CreateThumbnailImage(Transform parent, string name, string thumbKey, string fallbackIcon, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            img.sprite = GetThumbnail(thumbKey, fallbackIcon);
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        // ------------------------------------------------------------------ Typography
        /// <summary>Smallest readable text size in canvas units (reference 1600x900). Auto-sized labels may shrink at most
        /// one controlled step to <see cref="MinFontFit"/> (14 = ~11 px at 1280x720) when a narrow container requires it.</summary>
        public const int MinFont = CaptionSize;
        public const int MinFontFit = 14;

        /// <summary>Creates a TextMeshProUGUI element using an explicit <see cref="TextRole"/>.</summary>
        public static TextMeshProUGUI CreateText(Transform parent, string name, string content, TextRole role, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var txt = CreateTextBase(parent, name, content, RoleSize(role), color, alignment, IsHeadingRole(role));
            SetRole(txt, role);
            return txt;
        }

        /// <summary>Creates a TextMeshProUGUI element, snapping sizes to the 5-step scale (preserving display sizes &gt;= 60).</summary>
        public static TextMeshProUGUI CreateText(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            bool heading = style == FontStyle.Bold || fontSize >= H3Size;
            int snapped = SnapSize(Mathf.Max(fontSize, MinFont), heading);
            return CreateTextBase(parent, name, content, snapped, color, alignment, heading);
        }

        static TextMeshProUGUI CreateTextBase(Transform parent, string name, string content, int fontSize, Color color,
            TextAnchor alignment, bool heading)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = MapAlign(alignment);
            txt.fontStyle = FontStyles.Normal; // one weight per font, no faux bold (Docs/13 bagian 2.1)
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.raycastTarget = false;
            var face = heading ? TitleFont : DefaultFont;
            if (face != null)
            {
                txt.font = face;
                txt.fontSharedMaterial = face.material;
            }
            txt.textPreprocessor = KeyboardText.Instance; // no em dash, middle dot or arrows on screen
            return txt;
        }

        public static void Outline(TextMeshProUGUI txt, float width, Color color)
        {
            if (txt == null || txt.font == null || txt.font.material == null) return;
            float crispWidth = Mathf.Clamp(width, 0.04f, 0.11f);
            int key = (txt.font.GetEntityId().GetHashCode() * 397) ^ color.GetHashCode() ^ crispWidth.GetHashCode();
            if (!outlineMats.TryGetValue(key, out var mat))
            {
                mat = new Material(txt.font.material);
                mat.SetFloat(ShaderUtilities.ID_OutlineWidth, crispWidth);
                mat.SetColor(ShaderUtilities.ID_OutlineColor, color);
                outlineMats[key] = mat;
            }
            txt.fontSharedMaterial = mat;
        }

        public static void ApplyTitleFont(TextMeshProUGUI txt)
        {
            if (txt == null || TitleFont == null) return;
            txt.font = TitleFont;
            txt.fontSharedMaterial = TitleFont.material;
            txt.fontStyle = FontStyles.Normal;
        }

        /// <summary>Numeric values, badges, and statistics use the primary body font (Domine).</summary>
        public static void ApplyCondensedFont(TextMeshProUGUI txt) => SetNumberFace(txt);

        static readonly Dictionary<int, Material> outlineMats = new Dictionary<int, Material>();

        static TextAlignmentOptions MapAlign(TextAnchor a) => a switch
        {
            TextAnchor.UpperLeft   => TextAlignmentOptions.TopLeft,
            TextAnchor.UpperCenter => TextAlignmentOptions.Top,
            TextAnchor.UpperRight  => TextAlignmentOptions.TopRight,
            TextAnchor.MiddleLeft  => TextAlignmentOptions.Left,
            TextAnchor.MiddleCenter=> TextAlignmentOptions.Center,
            TextAnchor.MiddleRight => TextAlignmentOptions.Right,
            TextAnchor.LowerLeft   => TextAlignmentOptions.BottomLeft,
            TextAnchor.LowerCenter => TextAlignmentOptions.Bottom,
            _ => TextAlignmentOptions.BottomRight
        };

        // ------------------------------------------------------------------ Tactile Wooden Buttons
        public static Button CreateButton(Transform parent, string name, string label, Color bgColor, Color textColor, UnityAction onClick, Vector2 sizeDelta)
            => CreateButton(parent, name, label, ToneOf(bgColor), onClick, sizeDelta, textColor, null);

        public static Button CreateButton(Transform parent, string name, string label, Tone tone, UnityAction onClick, Vector2 sizeDelta, Color? textColor = null)
            => CreateButton(parent, name, label, tone, onClick, sizeDelta, textColor, null);

        public static Button CreateButton(Transform parent, string name, string label, Tone tone, UnityAction onClick, Vector2 sizeDelta, Color? textColor, string iconName)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = sizeDelta;

            var faceRt = BuildCapsuleButton(go, tone, sizeDelta.y);
            var face = faceRt.GetComponent<Image>();

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });

            bool hasIcon = !string.IsNullOrEmpty(iconName) && GetIcon(iconName) != null;
            float iconSize = Mathf.Clamp(sizeDelta.y * 0.56f, 20f, 34f);

            if (hasIcon)
            {
                var ic = CreateIcon(faceRt, "Icon", iconName, iconSize, textColor ?? Color.white);
                var irt = ic.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(Mathf.Max(16f, sizeDelta.y * 0.4f), 0f); // clear of the round end
            }

            if (!string.IsNullOrEmpty(label))
            {
                var txt = CreateText(faceRt, "Label", label, TextRole.H3, textColor ?? Color.white, TextAnchor.MiddleCenter);
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                var centre = faceRt.gameObject.AddComponent<IconLabelCentering>();
                centre.label = txt;
                centre.icon = hasIcon ? faceRt.Find("Icon") as RectTransform : null;
                centre.maxSize = H3Size;
                centre.minSize = MinFontFit;
                centre.gap = 8f;
                centre.pad = Mathf.Max(14f, sizeDelta.y * 0.28f);
            }
            else if (hasIcon)
            {
                var irt = faceRt.Find("Icon")?.GetComponent<RectTransform>();
                if (irt != null)
                {
                    irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = Vector2.zero;
                }
            }
            return btn;
        }

        /// <summary>Compact vertical dock action tile: wooden carved square button with large centered icon + tiny 1-2 word caption.</summary>
        public static Button CreateIconTileButton(Transform parent, string name, string iconName, string shortLabel, Tone tone, UnityAction onClick, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;

            var faceRt = BuildCapsuleButton(go, tone, Mathf.Min(size.x, size.y));
            var face = faceRt.GetComponent<Image>();

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });

            float iconSz = Mathf.Min(size.x * 0.38f, size.y * 0.42f);
            var ic = CreateIcon(faceRt, "Icon", iconName, iconSz, Color.white);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.66f);   // 8 px of air above the icon
            ic.rectTransform.anchoredPosition = Vector2.zero;

            if (!string.IsNullOrEmpty(shortLabel))
            {
                var txt = CreateText(faceRt, "Label", shortLabel, TextRole.H3, Color.white, TextAnchor.MiddleCenter);
                txt.rectTransform.anchorMin = new Vector2(0f, 0f);
                txt.rectTransform.anchorMax = new Vector2(1f, 0.48f); // New Rocker needs a 24 px line
                txt.rectTransform.offsetMin = new Vector2(12f, 4f);   // the capsule ends are round: 12 px of air each side
                txt.rectTransform.offsetMax = new Vector2(-12f, 0f);
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                txt.enableAutoSizing = true;
                txt.fontSizeMin = MinFontFit;
                txt.fontSizeMax = H3Size;
            }
            return btn;
        }

        /// <summary>Circular tactile button (X, ?, audio, settings, quick icon controls).</summary>
        public static Button CreateCircleButton(Transform parent, string name, string iconName, Tone tone, UnityAction onClick, float diameter = 48f, bool woodRing = true, string fallbackGlyph = "")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter);

            // Every round button is built like the red X (user 2026-12-02): same lip, enamel dome, brass bezel and
            // gloss, only the tone differs. The root stays an invisible hit area so the face can sink when pressed.
            // (woodRing is kept for old callers; the bezel is always brass now.)
            var hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            float lip = ButtonLip(diameter);
            var lipRt = AddDecor(rt, "Lip", Circ3DFace, ToneBevel[(int)tone]);
            lipRt.offsetMin = new Vector2(0f, -lip); lipRt.offsetMax = new Vector2(0f, -lip);
            lipRt.GetComponent<Image>().type = Image.Type.Simple;

            var faceRt = AddDecor(rt, "Face", Circ3DFace, Color.white);
            var img = faceRt.GetComponent<Image>();
            img.type = Image.Type.Simple;
            var grad = faceRt.gameObject.AddComponent<VerticalGradient>();
            grad.top = ToneTop[(int)tone]; grad.bottom = ToneBottom[(int)tone];
            if (Circ3DRim != null) AddDecor(faceRt, "Rim", Circ3DRim, Color.white).GetComponent<Image>().type = Image.Type.Simple;
            if (Circ3DGloss != null) AddDecor(faceRt, "Gloss", Circ3DGloss, Color.white).GetComponent<Image>().type = Image.Type.Simple;

            var pb = go.AddComponent<PressBounce>();
            pb.sink = faceRt; pb.depth = lip * 0.8f;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });

            var sp = GetIcon(iconName);
            if (sp != null)
            {
                var ic = CreateIcon(faceRt, "Icon", iconName, diameter * 0.50f, Color.white);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            }
            else if (!string.IsNullOrEmpty(fallbackGlyph))
            {
                CreateText(faceRt, "Glyph", fallbackGlyph, TextRole.H3, Color.white, TextAnchor.MiddleCenter);
            }
            return btn;
        }

        /// <summary>Big round primary button (the CAST wheel; user 2026-12-06: "tidak 3D"). Same layers as <see cref="CreateCircleButton"/>
        /// but with a thick brass-dark base, a deep lip and a soft contact shadow, so it stands clearly off the screen. Icon and label
        /// go inside the child "Face", which sinks onto the base when pressed.</summary>
        public static Button CreateDomeButton(Transform parent, string name, Tone tone, UnityAction onClick, float diameter, float lip = 10f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);

            var soft = AddDecor(rt, "Shadow", SoftCircleSprite, new Color(0.02f, 0.015f, 0.01f, 0.55f));
            soft.GetComponent<Image>().type = Image.Type.Simple;
            soft.offsetMin = new Vector2(-12f, -lip - 20f); soft.offsetMax = new Vector2(12f, -lip + 2f);

            var baseRt = AddDecor(rt, "Base", Circ3DFace, Color.Lerp(ToneBevel[(int)tone], Hex(0x5A4318), 0.45f));
            baseRt.GetComponent<Image>().type = Image.Type.Simple;
            baseRt.offsetMin = new Vector2(-4f, -lip - 4f); baseRt.offsetMax = new Vector2(4f, 4f);

            var faceRt = AddDecor(rt, "Face", Circ3DFace, Color.white);
            var img = faceRt.GetComponent<Image>();
            img.type = Image.Type.Simple;
            var grad = faceRt.gameObject.AddComponent<VerticalGradient>();
            grad.top = Color.Lerp(ToneTop[(int)tone], Color.white, 0.12f); grad.bottom = ToneBottom[(int)tone];
            if (Circ3DRim != null) AddDecor(faceRt, "Rim", Circ3DRim, Color.white).GetComponent<Image>().type = Image.Type.Simple;
            if (Circ3DGloss != null) AddDecor(faceRt, "Gloss", Circ3DGloss, Color.white).GetComponent<Image>().type = Image.Type.Simple;

            var pb = go.AddComponent<PressBounce>();
            pb.sink = faceRt; pb.depth = lip * 0.8f;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });
            return btn;
        }

        /// <summary>Turns a plank-style badge or chip into a flat, dark read-out (a wallet display, not a button): no bevel, no
        /// screws, no lift. Used where the wooden plate looked clickable (user 2026-12-06: the shop's currency badges).</summary>
        public static void FlattenToReadout(Image bg, TextMeshProUGUI value = null)
        {
            if (bg == null) return;
            var rt = bg.rectTransform;
            for (int i = rt.childCount - 1; i >= 0; i--)
                if (rt.GetChild(i).name.StartsWith("Fastener")) Object.Destroy(rt.GetChild(i).gameObject);
            ApplySprite(bg, PillSprite);
            bg.pixelsPerUnitMultiplier = 1f;
            bg.color = new Color(0.05f, 0.07f, 0.09f, 0.92f);
            if (value != null) value.color = GoldBrass;
        }

        // ------------------------------------------------------------------ Circular Liquid Orbs & Gauges
        /// <summary>Reference #4 RPG glowing circular orb gauge with wood/brass bezel & vertical liquid level.</summary>
        public static OrbGauge CreateOrbGauge(Transform parent, string name, string iconName, Color liquidColor, float diameter = 88f, string caption = "")
        {
            var root = new GameObject(name).AddComponent<RectTransform>();
            root.SetParent(parent, false);
            root.sizeDelta = new Vector2(diameter, diameter);

            // Inner dark glass well
            var maskRt = AddDecor(root, "Mask", OrbMaskSprite, new Color(0.06f, 0.08f, 0.10f, 0.94f));
            maskRt.GetComponent<Image>().type = Image.Type.Simple;
            maskRt.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            // Liquid fill image (deepened slightly so white numeric text stays crisp without an outline)
            var liqRt = AddDecor(maskRt, "Liquid", OrbFillSprite, Color.Lerp(liquidColor, Color.black, 0.20f));
            var liq = liqRt.GetComponent<Image>();
            liq.type = Image.Type.Filled;
            liq.fillMethod = Image.FillMethod.Vertical;
            liq.fillOrigin = (int)Image.OriginVertical.Bottom;
            liq.fillAmount = 1f;

            // Ornate wood + brass ring bezel
            var ringRt = AddDecor(root, "Bezel", OrbRingSprite, Color.white);
            ringRt.GetComponent<Image>().type = Image.Type.Simple;

            var ic = CreateIcon(root, "Icon", iconName, diameter * 0.34f, new Color(1f, 1f, 1f, 0.95f));
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.65f);

            var val = CreateText(root, "Value", "10/10", TextRole.Body, Color.white, TextAnchor.MiddleCenter);
            SetNumberFace(val);
            val.rectTransform.anchorMin = new Vector2(0.1f, 0.16f);
            val.rectTransform.anchorMax = new Vector2(0.9f, 0.50f);
            val.textWrappingMode = TextWrappingModes.NoWrap;
            val.enableAutoSizing = true; val.fontSizeMin = MinFontFit; val.fontSizeMax = BodySize;

            TextMeshProUGUI capTxt = null;
            if (!string.IsNullOrEmpty(caption))
            {
                capTxt = CaptionTag(root, caption, -0.10f);
            }

            return new OrbGauge { root = root, liquid = liq, icon = ic, value = val, caption = capTxt };
        }

        /// <summary>Reference #2 top-left circular radial gauge (Eco % / status ring).</summary>
        /// <summary>Small gold caption on a dark tag under a gauge (audit 2026-12-01: bare 11 px gold text vanished
        /// against the bright sky and sand).</summary>
        static TextMeshProUGUI CaptionTag(RectTransform root, string caption, float y)
        {
            var tag = CreatePanel(root, "CapTag", Opaque(InkDark), new Vector2(0.5f, y), new Vector2(0.5f, y), Vector2.zero,
                new Vector2(Mathf.Max(68f, caption.Length * 11f + 34f), 26f));
            ApplySprite(tag.GetComponent<Image>(), PillSprite);
            tag.GetComponent<Image>().raycastTarget = false;
            var t = CreateCaptionText(tag, "Cap", caption, TextAnchor.MiddleCenter, GoldBrass);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        public static RadialGauge CreateRadialGauge(Transform parent, string name, float diameter = 78f)
        {
            var root = new GameObject(name).AddComponent<RectTransform>();
            root.SetParent(parent, false);
            root.sizeDelta = new Vector2(diameter, diameter);

            // hard-edged lip, the ring's own shape a few pixels lower: the same shadow as the day plaque (user 2026-12-06)
            var drop = AddDecor(root, "DropShadow", CircleWoodSprite, new Color(0.02f, 0.015f, 0.01f, 0.55f));
            drop.GetComponent<Image>().type = Image.Type.Simple;
            drop.offsetMin = new Vector2(0f, -5f); drop.offsetMax = new Vector2(0f, -5f);
            var track = AddDecor(root, "Track", CircleWoodSprite, new Color(0.10f, 0.24f, 0.22f, 0.98f));   // deep sea glass under the dome
            track.GetComponent<Image>().type = Image.Type.Simple;

            var fillRt = AddDecor(root, "RingFill", RadialRingSprite, ToneTop[(int)Tone.Emerald]);
            var ring = fillRt.GetComponent<Image>();
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
            ring.fillAmount = 1f;

            var shade = AddDecor(root, "Shading", OrbShadeSprite, Color.white);   // lit tube and glass dome over the ring
            shade.GetComponent<Image>().type = Image.Type.Simple;

            var ic = CreateIcon(root, "Icon", "ico_leaf", diameter * 0.28f, new Color(0.75f, 1f, 0.85f));
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0.5f, 0.68f);

            var pct = CreateText(root, "Pct", "100%", TextRole.Body, Color.white, TextAnchor.MiddleCenter);
            SetNumberFace(pct);
            pct.rectTransform.anchorMin = new Vector2(0.1f, 0.18f);
            pct.rectTransform.anchorMax = new Vector2(0.9f, 0.54f);
            pct.textWrappingMode = TextWrappingModes.NoWrap;
            pct.enableAutoSizing = true; pct.fontSizeMin = MinFontFit; pct.fontSizeMax = BodySize;

            var cap = CaptionTag(root, "Eco", -0.12f);

            return new RadialGauge { root = root, ringFill = ring, icon = ic, percentTxt = pct, captionTxt = cap };
        }

        // ------------------------------------------------------------------ Stat plates (Docs/13 bagian 4)
        /// <summary>Which 3D plate a stat or chip sits on (user 2026-12-01): painted steel for the HUD outside any window,
        /// a wooden plank inside windows and dialogues, brass for value chips (prices, Lm limits, status tags).</summary>
        public enum PlateKind { Hud, Modal, Chip }

        // the brass plate looked odd in the game (user 2026-12-01): chips use the wooden plank too
        public static Sprite PlateSprite(PlateKind k) => LoadUISprite(k == PlateKind.Hud ? "UI/Badges/badge_steel" : "UI/Badges/badge_wood") ?? PillSprite;

        /// <summary>Hud when the element lives on the HUD canvas, Modal otherwise.</summary>
        public static PlateKind PlateFor(Transform parent)
        {
            var c = parent != null ? parent.GetComponentInParent<Canvas>() : null;
            var root = c != null ? c.rootCanvas : null;
            return root != null && root.name.Contains("HUD") ? PlateKind.Hud : PlateKind.Modal;
        }

        /// <summary>Numbers on plates, chips, badges, and gauges use the body font (Domine has lining numerals), size unchanged.</summary>
        public static void SetNumberFace(TextMeshProUGUI t)
        {
            var f = DefaultFont;
            if (t == null || f == null) return;
            t.font = f;
            t.fontSharedMaterial = f.material;
            t.fontStyle = FontStyles.Normal;
        }

        public static Color PlateTint(PlateKind k, Tone tone) =>
            k == PlateKind.Hud ? Opaque(Color.Lerp(ToneTop[(int)tone], Color.black, tone == Tone.Amber ? 0.28f : 0.20f))
            : k == PlateKind.Chip ? Color.Lerp(Color.white, ToneBottom[(int)tone], tone == Tone.Amber || tone == Tone.Slate ? 0.22f : 0.65f)
            : Color.white;

        /// <summary>Book chips (Lm limit, CITES, Dilindungi): shaped wooden ribbon without fasteners
        /// (user 2026-12-01) and darkened enough for crisp white text without outlines.</summary>
        public static void StyleBookTag(TextMeshProUGUI chipText, Tone tone)
        {
            if (chipText == null) return;
            var img = chipText.transform.parent.GetComponent<Image>();
            var rt = img.rectTransform;
            for (int i = rt.childCount - 1; i >= 0; i--)
                if (rt.GetChild(i).name.StartsWith("Fastener")) Object.Destroy(rt.GetChild(i).gameObject);
            var sp = LoadUISprite("UI/ui_wood_pill");
            if (sp != null) ApplySprite(img, sp);
            img.pixelsPerUnitMultiplier = 1f;
            img.color = Opaque(Color.Lerp(ToneTop[(int)tone], ToneBottom[(int)tone], 0.55f));
            chipText.rectTransform.offsetMin = new Vector2(16f, 0f);
            chipText.rectTransform.offsetMax = new Vector2(-16f, 0f);
            SetNumberFace(chipText);
        }

        /// <summary>Fastener size and distance from the plate end for a plate of height h.</summary>
        public static float FastenerSize(float h) => Mathf.Clamp(h * 0.22f, 7f, 12f);
        public static float FastenerInset(float h) => Mathf.Max(6f, h * 0.20f);

        /// <summary>Puts the 3D plate on an image and adds two round fasteners at its ends. The fasteners are their own
        /// images, so they stay round however the plate is stretched (user 2026-12-01: "sekrupnya ke stretch").</summary>
        public static void StylePlate(Image img, PlateKind k, Tone tone, float h)
        {
            ApplySprite(img, PlateSprite(k));
            img.pixelsPerUnitMultiplier = 96f / Mathf.Max(16f, h); // the bevel scales with the plate height
            img.color = PlateTint(k, tone);
            AddFasteners(img.rectTransform, k, FastenerSize(h), FastenerInset(h));
        }

        /// <summary>Two round rivets / screws at the ends of a plate, strip or plaque, as their own images so they never
        /// stretch with the plate (user 2026-12-01).</summary>
        public static void AddFasteners(RectTransform rt, PlateKind k, float f, float inset)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
                if (rt.GetChild(i).name.StartsWith("Fastener")) Object.Destroy(rt.GetChild(i).gameObject);
            var sp = LoadUISprite(k == PlateKind.Hud ? "UI/Badges/screw_steel" : "UI/Badges/rivet_brass");
            for (int side = 0; side < 2; side++)
            {
                var g = new GameObject(side == 0 ? "FastenerL" : "FastenerR").AddComponent<Image>();
                g.transform.SetParent(rt, false);
                g.sprite = sp; g.preserveAspect = true; g.raycastTarget = false;
                g.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; // a layout group on the plate must not line them up
                var r = g.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(side, 0.5f);
                r.pivot = new Vector2(0.5f, 0.5f);
                r.sizeDelta = new Vector2(f, f);
                r.anchoredPosition = new Vector2(side == 0 ? inset + f * 0.5f : -(inset + f * 0.5f), 0f);
                g.transform.SetAsFirstSibling(); // under the icon and the text
            }
        }

        /// <summary>Reference #1 & #2 icon-first status badge (crisp icon left + concise number right).</summary>
        public static HudBadge CreateIconBadge(Transform parent, string name, string iconName, Tone tone, Vector2 size, int fontSize = 16)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            var bg = go.AddComponent<Image>();
            bg.raycastTarget = false;
            var kind = PlateFor(parent);
            StylePlate(bg, kind, tone, size.y);

            // icon 55% of the badge height, after the fastener and 10 px clear of it (user 2026-12-01: "jangan mepet")
            float icSz = Mathf.Clamp(size.y * 0.55f, 18f, 28f);
            float inset = FastenerInset(size.y) + FastenerSize(size.y) + 8f;
            var ic = CreateIcon(rt, "Icon", iconName, icSz, Color.white);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(inset, 0f);

            var val = CreateText(rt, "Val", "", TextRole.Body, Color.white, TextAnchor.MiddleCenter);
            SetNumberFace(val);
            val.rectTransform.offsetMin = new Vector2(inset + icSz + IconGap, 2f);
            val.rectTransform.offsetMax = new Vector2(-(inset + 2f), -2f);
            val.textWrappingMode = TextWrappingModes.NoWrap;
            val.enableAutoSizing = true; val.fontSizeMin = MinFontFit; val.fontSizeMax = BodySize;

            return new HudBadge { root = rt, bg = bg, icon = ic, value = val, kind = kind };
        }

        /// <summary>Shows a small label under the element while the mouse is over it (what a HUD badge means).</summary>
        public static void AddTooltip(GameObject go, string text)
        {
            var g = go.GetComponent<Graphic>();
            if (g != null) g.raycastTarget = true;
            var tip = go.GetComponent<HoverTip>() ?? go.AddComponent<HoverTip>();
            tip.text = text;
        }

        public static void SetBadgeTone(HudBadge badge, Tone tone)
        {
            if (badge == null || badge.bg == null) return;
            badge.bg.color = PlateTint(badge.kind, tone);
        }

        /// <summary>Reference #5 circular ornate wooden helm medallion for Main Menu modes.</summary>
        public static Button CreateMedallionButton(Transform parent, string name, string thumbKey, string fallbackIcon,
            string title, Tone accent, UnityAction onClick, float diameter = 190f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(diameter, diameter + 54f);

            var circleRoot = CreatePanel(rt, "RingRoot", new Color(0.09f, 0.14f, 0.18f, 0.94f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -diameter * 0.5f), new Vector2(diameter, diameter));
            ApplySprite(circleRoot.GetComponent<Image>(), OrbMaskSprite, Image.Type.Simple);
            circleRoot.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            // Soft colored radial glow behind subject
            var glow = AddDecor(circleRoot, "Glow", OrbFillSprite, Color.Lerp(ToneTop[(int)accent], Navy, 0.35f));
            glow.GetComponent<Image>().type = Image.Type.Simple;

            var thumb = CreateThumbnailImage(circleRoot, "Thumb", thumbKey, fallbackIcon, diameter * 0.84f);
            thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            // Ornate helm frame over the portrait
            var helm = AddDecor(rt, "Helm", MedallionSprite, Color.white);
            helm.GetComponent<Image>().type = Image.Type.Simple;
            helm.anchorMin = helm.anchorMax = new Vector2(0.5f, 1f);
            helm.sizeDelta = new Vector2(diameter * 1.12f, diameter * 1.12f);
            helm.anchoredPosition = new Vector2(0f, -diameter * 0.5f);

            // Carved wooden banner underneath
            var tag = CreatePanel(rt, "Banner", ToneTop[(int)accent],
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(diameter + 18f, 44f));
            ApplySprite(tag.GetComponent<Image>(), HeaderSprite);
            tag.GetComponent<Image>().color = Color.Lerp(Color.white, ToneTop[(int)accent], 0.35f);

            var lbl = CreateText(tag, "Title", title, TextRole.H3, Color.white, TextAnchor.MiddleCenter);
            lbl.rectTransform.offsetMin = new Vector2(14f, 2f);
            lbl.rectTransform.offsetMax = new Vector2(-14f, -2f);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            lbl.enableAutoSizing = true; lbl.fontSizeMin = MinFontFit; lbl.fontSizeMax = H3Size;

            go.AddComponent<PressBounce>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = tag.GetComponent<Image>();
            btn.colors = InteractiveColors();
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });
            return btn;
        }

        /// <summary>Reference #1 Tackle-Box 3x3 Item Tile: centered artwork/icon + compact title + price coin pill.</summary>
        public static RectTransform CreateItemTile(Transform parent, string name, string title, Sprite artwork,
            string badgeText, Tone badgeTone, bool equipped, bool owned, UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(210f, 152f);

            var bg = go.AddComponent<Image>();
            ApplySprite(bg, SlotSprite);
            bg.color = equipped ? new Color(0.88f, 1.0f, 0.88f, 1f) : Color.white;

            if (equipped)
            {
                var hl = AddDecor(rt, "EquippedRim", RingSprite, GoldBrass);
                hl.offsetMin = new Vector2(3, 3); hl.offsetMax = new Vector2(-3, -3);
            }

            var t = CreateText(rt, "Title", title, TextRole.H3, TextBody, TextAnchor.UpperCenter);
            t.enableAutoSizing = true; t.fontSizeMin = MinFontFit; t.fontSizeMax = H3Size;
            t.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.98f);
            t.rectTransform.offsetMin = new Vector2(18f, 0f);
            t.rectTransform.offsetMax = new Vector2(-18f, -6f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Truncate;

            if (artwork != null)
            {
                var artGo = new GameObject("Art");
                artGo.transform.SetParent(rt, false);
                var artRt = artGo.AddComponent<RectTransform>();
                artRt.anchorMin = new Vector2(0.10f, 0.25f);   // bigger art: the item reads as an object, not a sticker
                artRt.anchorMax = new Vector2(0.90f, 0.82f);
                artRt.sizeDelta = Vector2.zero;
                var artImg = artGo.AddComponent<Image>();
                artImg.sprite = artwork;
                artImg.preserveAspect = true;
                artImg.raycastTarget = false;
            }

            // Bottom coin / status pill
            var pill = CreatePill(rt, "PricePill", badgeText, badgeTone, new Vector2(160f, 34f), true, CaptionSize);
            var pRt = (RectTransform)pill.transform.parent;
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0f);
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(0f, 8f);

            if (!owned && GetIcon("badge_coin_stack") != null && badgeText.StartsWith("Rp"))
            {
                var c = CreateIcon(pRt, "Coin", "badge_coin_stack", 20f, Color.white);
                c.rectTransform.anchorMin = c.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                c.rectTransform.anchoredPosition = new Vector2(14f, 0f);
                pill.rectTransform.offsetMin = new Vector2(26f, 0f);
            }
            if (onClick != null)
            {
                go.AddComponent<PressBounce>();
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.colors = InteractiveColors();
                btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick(); });
            }
            else bg.raycastTarget = false;

            return rt;
        }

        /// <summary>Reference #3 Visual Species Row Card (left thumbnail + stars/size + price/legal badge).</summary>
        /// <summary>Row frames are drawn at 1/RowFrameScale of their sprite border, so a 60 px row keeps room for two lines.</summary>
        public const float RowFrameScale = 1.7f;

        /// <summary>Positions a title (upper=true) just above the row's midline and a subtitle just below it,
        /// giving H3 (22) and Caption (18) enough vertical height inside the row frame.</summary>
        public static void CentreLine(RectTransform r, float left, float right, bool upper)
        {
            r.anchorMin = new Vector2(0f, 0.5f);
            r.anchorMax = new Vector2(1f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.offsetMin = new Vector2(left, upper ? 0f : -26f);
            r.offsetMax = new Vector2(-right, upper ? 28f : 0f);
        }

        public static RectTransform CreateSpeciesRow(Transform parent, SpeciesDef sp, string rightBadge,
            string subInfo, Tone accent, Tone badgeTone, UnityAction onClick, bool discovered = true, float height = 78f)
        {
            var go = new GameObject("SpeciesRow_" + (sp != null ? sp.id : "item"));
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(440f, height);

            var img = go.AddComponent<Image>();
            ApplySprite(img, SlotSprite);
            img.pixelsPerUnitMultiplier = RowFrameScale; // thin frame so two text lines fit inside it
            img.color = Color.white;

            // Left framed thumbnail box
            var thumbBox = CreatePanel(rt, "ThumbBox", new Color(0.08f, 0.15f, 0.22f, 0.92f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(height - 14f, height - 14f));
            thumbBox.pivot = new Vector2(0f, 0.5f);
            ApplySprite(thumbBox.GetComponent<Image>(), SlotSprite);
            thumbBox.GetComponent<Image>().pixelsPerUnitMultiplier = RowFrameScale;
            var thumb = CreateThumbnailImage(thumbBox, "Fish", sp != null ? sp.modelId : "", "ico_fish", height - 22f);
            thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            if (!discovered) thumb.color = new Color(0.15f, 0.15f, 0.15f, 0.75f);

            float textLeft = height + 10f;
            float badgeW = string.IsNullOrEmpty(rightBadge) ? 10f : 136f;
            var t = CreateText(rt, "Title", sp != null ? sp.localName : "", TextRole.H3, TextBody, TextAnchor.LowerLeft);
            t.enableAutoSizing = true; t.fontSizeMin = MinFontFit; t.fontSizeMax = H3Size;
            CentreLine(t.rectTransform, textLeft, badgeW + 14f, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Truncate;

            var sub = CreateText(rt, "Sub", subInfo, TextRole.Caption, TextMuted, TextAnchor.UpperLeft);
            sub.enableAutoSizing = true; sub.fontSizeMin = MinFontFit; sub.fontSizeMax = CaptionSize;
            CentreLine(sub.rectTransform, textLeft, badgeW + 14f, false);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Truncate;

            if (!string.IsNullOrEmpty(rightBadge))
            {
                var p = CreatePill(rt, "Badge", rightBadge, badgeTone, new Vector2(126f, 34f), true, CaptionSize);
                var prt = (RectTransform)p.transform.parent;
                prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
                prt.pivot = new Vector2(1f, 0.5f);
                prt.anchoredPosition = new Vector2(-10f, 0f);
            }

            if (onClick != null)
            {
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.colors = InteractiveColors();
                btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick(); });
            }
            else img.raycastTarget = false;
            return rt;
        }

        /// <summary>Dredge-style light-parchment row inside the Open Book Fishdex (dark-ink text on cream).</summary>
        public static RectTransform CreateBookSpeciesRow(Transform parent, SpeciesDef sp, string rightBadge,
            string subInfo, Tone accent, Tone badgeTone, UnityAction onClick, bool selected = false)
        {
            var go = new GameObject("BookRow_" + (sp != null ? sp.id : "x"));
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(400f, 72f);

            var img = go.AddComponent<Image>();
            ApplySprite(img, PillSprite);
            img.color = selected ? new Color(0.84f, 0.77f, 0.60f, 0.98f) : new Color(0.91f, 0.86f, 0.75f, 0.95f);

            var thumbBox = CreatePanel(rt, "ThumbBox", new Color(0.79f, 0.73f, 0.60f, 0.85f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(54f, 54f));
            thumbBox.pivot = new Vector2(0f, 0.5f);
            ApplySprite(thumbBox.GetComponent<Image>(), PillSprite);
            var thumb = CreateThumbnailImage(thumbBox, "Fish", sp != null ? sp.modelId : "", "ico_fish", 48f);
            thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var t = CreateText(rt, "Title", sp != null ? sp.localName : "", TextRole.H3, InkDark, TextAnchor.LowerLeft);
            t.fontSize = BodySize; // book column is narrow: long names such as "Kuwe Rambe (GT)" must fit
            t.enableAutoSizing = true; t.fontSizeMin = MinFontFit; t.fontSizeMax = BodySize;
            CentreLine(t.rectTransform, 70f, 130f, true);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;

            var sub = CreateText(rt, "Sub", subInfo, TextRole.Caption, new Color(0.36f, 0.27f, 0.18f), TextAnchor.UpperLeft);
            sub.enableAutoSizing = true; sub.fontSizeMin = MinFontFit; sub.fontSizeMax = CaptionSize;
            CentreLine(sub.rectTransform, 70f, 130f, false);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            sub.overflowMode = TextOverflowModes.Truncate;

            if (!string.IsNullOrEmpty(rightBadge))
            {
                var p = CreatePill(rt, "Badge", rightBadge, badgeTone, new Vector2(118f, 32f), true, CaptionSize);
                StyleBookTag(p, badgeTone);
                var prt = (RectTransform)p.transform.parent;
                prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
                prt.pivot = new Vector2(1f, 0.5f);
                prt.anchoredPosition = new Vector2(-10f, 0f);
            }

            if (onClick != null)
            {
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.colors = InteractiveColors();
                btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick(); });
            }
            else img.raycastTarget = false;
            return rt;
        }

        static ColorBlock InteractiveColors()
        {
            const float m = 1.12f;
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

        // ------------------------------------------------------------------ Cinematic menu (preserved for compat)
        static readonly Color MenuGold = new Color(1f, 0.82f, 0.48f, 0.9f);

        public static RectTransform CreateShade(Transform parent, string name, Color from, Color to, bool horizontal)
        {
            var rt = AddDecor(parent, name, null, Color.white);
            if (horizontal) { var g = rt.gameObject.AddComponent<HorizontalGradient>(); g.left = from; g.right = to; }
            else { var g = rt.gameObject.AddComponent<VerticalGradient>(); g.bottom = from; g.top = to; }
            return rt;
        }

        public static Button CreateMenuItem(Transform parent, string name, string label, UnityAction onClick, float height = 64f, int fontSize = 40)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(600f, height);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0.001f);

            var barRt = AddDecor(rt, "Bar", null, Color.white);
            var bg = barRt.gameObject.AddComponent<HorizontalGradient>();
            bg.left = new Color(0.08f, 0.05f, 0.02f, 0f); bg.right = new Color(0.14f, 0.09f, 0.04f, 0.85f);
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
            var txt = CreateText(rt, "Label", label, fontSize, mi.normal, TextAnchor.MiddleRight, FontStyle.Bold);
            ApplyTitleFont(txt);
            txt.rectTransform.offsetMin = new Vector2(12, 0);
            txt.rectTransform.offsetMax = new Vector2(-28, 0);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            mi.bar = cg; mi.label = txt;

            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick?.Invoke(); });
            return btn;
        }

        // ------------------------------------------------------------------ Pills, tags, row cards
        public static TextMeshProUGUI CreatePill(Transform parent, string name, string label, Tone tone, Vector2 size, bool solid, int fontSize = CaptionSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            StylePlate(img, PlateKind.Chip, tone, size.y);
            // a chip is caption text on a wooden plate, clear of its two screws (Docs/13 bagian 3, 4)
            float pad = FastenerInset(size.y) + FastenerSize(size.y) + 4f;
            var txt = CreateText(rt, "Text", label, TextRole.Caption, Color.white, TextAnchor.MiddleCenter);
            SetNumberFace(txt);
            txt.rectTransform.offsetMin = new Vector2(pad, 0);
            txt.rectTransform.offsetMax = new Vector2(-pad, 0);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = MinFontFit;
            txt.fontSizeMax = CaptionSize;
            SetPillTone(txt, tone, solid);
            return txt;
        }

        public static void SetPillTone(TextMeshProUGUI pillText, Tone tone, bool solid)
        {
            if (pillText == null) return;
            var pill = pillText.transform.parent;
            pill.GetComponent<Image>().color = PlateTint(PlateKind.Chip, tone);
        }

        public static string CaptionHex(Tone tone) => ColorUtility.ToHtmlStringRGB(Color.Lerp(ToneTop[(int)tone], GoldBrass, 0.45f));

        public static RectTransform CreateRowCard(Transform parent, string title, string subtitle, string badge, Tone accent, Tone badgeTone, UnityAction onClick, float height = 68f)
        {
            var go = new GameObject("Row");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(740f, height);
            var img = go.AddComponent<Image>();
            ApplySprite(img, SlotSprite);
            img.pixelsPerUnitMultiplier = RowFrameScale;
            img.color = Color.white;

            float badgeW = string.IsNullOrEmpty(badge) ? 0f : Mathf.Clamp(badge.Length * 10.5f + 40f, 104f, 250f);
            bool hasSub = !string.IsNullOrEmpty(subtitle);
            var t = CreateText(rt, "Title", title, TextRole.H3, TextBody, hasSub ? TextAnchor.LowerLeft : TextAnchor.MiddleLeft);
            t.enableAutoSizing = true; t.fontSizeMin = MinFontFit; t.fontSizeMax = H3Size;
            if (hasSub) CentreLine(t.rectTransform, 24f, badgeW + 22f, true);
            else { t.rectTransform.offsetMin = new Vector2(24, 2); t.rectTransform.offsetMax = new Vector2(-(badgeW + 22f), -2); }
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Truncate;
            if (hasSub)
            {
                var s = CreateText(rt, "Sub", subtitle, TextRole.Caption, TextMuted, TextAnchor.UpperLeft);
                s.enableAutoSizing = true; s.fontSizeMin = MinFontFit; s.fontSizeMax = CaptionSize;
                CentreLine(s.rectTransform, 24f, badgeW + 22f, false);
                s.textWrappingMode = TextWrappingModes.NoWrap;
                s.overflowMode = TextOverflowModes.Ellipsis;
            }

            if (badgeW > 0f)
            {
                var b = CreatePill(rt, "Badge", badge, badgeTone, new Vector2(badgeW, 34f), true, CaptionSize);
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
                btn.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); onClick(); });
                var bounce = go.AddComponent<PressBounce>(); // rows float up when hovered, like the buttons (user 2026-12-07)
                bounce.hoverScale = 1.025f; bounce.pressScale = 0.985f;
            }
            else img.raycastTarget = false;
            return rt;
        }

        // ------------------------------------------------------------------ Scroll list & Grid
        public static RectTransform MakeScrollList(RectTransform panel, int spacing = 8, int padding = 8)
        {
            var viewport = AddDecor(panel, "Viewport", null, Color.clear);
            viewport.offsetMin = new Vector2(12, 12);
            viewport.offsetMax = new Vector2(-20, -12);
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.GetComponent<Image>().raycastTarget = true;

            var content = new GameObject("Content").AddComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var lg = AddVerticalLayout(content.gameObject, spacing, padding);
            lg.childControlHeight = false;
            lg.childAlignment = TextAnchor.MiddleCenter; // a few rows sit in the middle of the well, not in its corner
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            content.gameObject.AddComponent<LayoutElement>();
            content.gameObject.AddComponent<FillViewportHeight>().viewport = viewport;

            var sbRt = AddDecor(panel, "Scrollbar", PillSprite, new Color(GoldBrass.r, GoldBrass.g, GoldBrass.b, 0.14f));
            sbRt.anchorMin = new Vector2(1, 0);
            sbRt.anchorMax = new Vector2(1, 1);
            sbRt.pivot = new Vector2(1, 0.5f);
            sbRt.sizeDelta = new Vector2(7, -24);
            sbRt.anchoredPosition = new Vector2(-8, 0);
            sbRt.GetComponent<Image>().raycastTarget = true;
            var handle = AddDecor(sbRt, "Handle", PillSprite, new Color(GoldBrass.r, GoldBrass.g, GoldBrass.b, 0.72f));
            var sb = sbRt.gameObject.AddComponent<Scrollbar>();
            sb.direction = Scrollbar.Direction.BottomToTop;
            sb.handleRect = handle;
            sb.targetGraphic = handle.GetComponent<Image>();

            var sr = panel.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 32f;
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

    public class VerticalGradient : BaseMeshEffect
    {
        public Color top = Color.white, bottom = Color.white;
        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            var v = new UIVertex();
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); min = Mathf.Min(min, v.position.y); max = Mathf.Max(max, v.position.y); }
            float span = Mathf.Max(max - min, 0.001f);
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); v.color = (Color32)((Color)v.color * Color.Lerp(bottom, top, (v.position.y - min) / span)); vh.SetUIVertex(v, i); }
        }
    }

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
            for (int i = 0; i < vh.currentVertCount; i++) { vh.PopulateUIVertex(ref v, i); v.color = (Color32)((Color)v.color * Color.Lerp(left, right, (v.position.x - min) / span)); vh.SetUIVertex(v, i); }
        }
    }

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
            if (label != null) { label.color = Color.Lerp(normal, hot, a); label.rectTransform.anchoredPosition = new Vector2(-16f * a, 0f); }
        }
    }

    public class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>Optional face that sinks onto the button lip by <see cref="depth"/> while pressed (3D buttons).</summary>
        public RectTransform sink;
        public float depth;
        /// <summary>Scale while hovered / pressed (list rows use a gentler 1.025 / 0.985 than round buttons).</summary>
        public float hoverScale = 1.04f, pressScale = 0.94f;
        float _target = 1f, _scale = 1f, _vel;
        bool _sunk;
        public void OnPointerDown(PointerEventData e) { _target = sink != null ? 0.98f : pressScale; Sink(true); }
        public void OnPointerUp(PointerEventData e) { _target = 1f; Sink(false); }
        public void OnPointerEnter(PointerEventData e) => _target = hoverScale;
        public void OnPointerExit(PointerEventData e) { _target = 1f; Sink(false); }
        void OnDisable() { _scale = _target = 1f; _vel = 0f; transform.localScale = Vector3.one; Sink(false); }

        void Sink(bool down)
        {
            if (sink == null || down == _sunk) return;
            _sunk = down;
            var d = new Vector2(0f, down ? -depth : depth);
            sink.offsetMin += d; sink.offsetMax += d;
        }
        void Update()
        {
            if (Mathf.Abs(_scale - _target) < 0.0005f && Mathf.Abs(_vel) < 0.0005f) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _vel += (_target - _scale) * 420f * dt;
            _vel *= Mathf.Exp(-22f * dt);
            _scale += _vel * dt;
            transform.localScale = new Vector3(_scale, _scale, 1f);
        }
    }

    /// <summary>Centres a button's icon and label as one group and fits the label size to the button width
    /// (labels used to be left-aligned after the icon and could spill out, e.g. "TARIK (SPASI)"). Re-lays out only
    /// when the text or the button width changes.</summary>
    public class IconLabelCentering : MonoBehaviour
    {
        public RectTransform icon;
        public TextMeshProUGUI label;
        public float maxSize = UIStyleHelper.H3Size, minSize = UIStyleHelper.MinFontFit, gap = 8f, pad = 14f;
        string _lastText; float _lastWidth = -1f;

        void OnEnable() { _lastText = null; }
        public void Refresh() { _lastText = null; _lastWidth = -1f; }

        void LateUpdate()
        {
            if (label == null) return;
            float w = ((RectTransform)transform).rect.width;
            if (ReferenceEquals(_lastText, label.text) && Mathf.Abs(w - _lastWidth) < 0.5f) return;
            _lastText = label.text; _lastWidth = w;
            Layout(w);
        }

        void Layout(float width)
        {
            label.enableAutoSizing = false;
            label.fontSize = maxSize;
            bool useIcon = icon != null;
            float iw = useIcon ? icon.sizeDelta.x : 0f;
            float textW = label.GetPreferredValues(label.text, 9999f, 0f).x;
            float avail = width - 2f * pad - (useIcon ? iw + gap : 0f);
            if (textW > avail && useIcon)
            {
                // not enough room: the words matter more than the icon
                float sizeWithIcon = maxSize * avail / Mathf.Max(1f, textW);
                if (sizeWithIcon < minSize) { useIcon = false; iw = 0f; avail = width - 2f * pad; }
            }
            if (icon != null) icon.gameObject.SetActive(useIcon);
            if (icon == null) { var stray = transform.Find("TitleIcon"); if (stray != null) stray.gameObject.SetActive(false); }
            float size = Mathf.Clamp(maxSize * avail / Mathf.Max(1f, textW), minSize, maxSize);
            label.fontSize = size;
            textW = Mathf.Min(label.GetPreferredValues(label.text, 9999f, 0f).x, avail);

            float total = textW + (useIcon ? iw + gap : 0f);
            float x = -total * 0.5f;
            var lr = label.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
            lr.pivot = new Vector2(0f, 0.5f);
            lr.sizeDelta = new Vector2(textW + 2f, ((RectTransform)transform).rect.height - 4f);
            if (useIcon)
            {
                icon.anchorMin = icon.anchorMax = new Vector2(0.5f, 0.5f);
                icon.pivot = new Vector2(0f, 0.5f);
                icon.anchoredPosition = new Vector2(x, 0f);
                x += iw + gap;
            }
            lr.anchoredPosition = new Vector2(x, 1f);
        }
    }

    /// <summary>Replaces characters that are not on a keyboard (em dash, middle dot, arrows, bullets) in every text
    /// built by <see cref="UIStyleHelper.CreateText"/> (tester 2026-11-30: no symbols that are not on a keyboard).</summary>
    public sealed class KeyboardText : ITextPreprocessor
    {
        public static readonly KeyboardText Instance = new KeyboardText();
        // Acronyms keep their capitals; every other ALL-CAPS word becomes Capitalised (Docs/13 bagian 2.2).
        static readonly HashSet<string> Acronyms = new HashSet<string>
        {
            "TPI", "SPBUN", "KKP", "CITES", "BBM", "PSDKP", "UU", "PP", "SDG", "KM", "II", "III", "IV", "VMS", "AIS",
            "SAJI", "SIPJI", "RI", "NKRI", "WPP", "WPPNRI", "PIT", "LHK", "KP", "OK", "ID", "TED", "BKSDA", "ABK",
            "GT", "X", "URP", "CDSS", "SOS", "IA", "QA"
        };
        static readonly System.Text.StringBuilder _sb = new System.Text.StringBuilder();

        public string PreprocessText(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (text.IndexOf("<b>", System.StringComparison.Ordinal) >= 0 || text.IndexOf("</b>", System.StringComparison.Ordinal) >= 0)
                text = text.Replace("<b>", "").Replace("</b>", ""); // one weight per font: no bold inside text
            text = SentenceCaps(text);
            bool any = false;
            foreach (char ch in text) if (ch > 126) { any = true; break; }
            if (!any) return text;
            return text.Replace("\u2014", " - ").Replace("\u2013", "-").Replace("\u00B7", "|").Replace("\u2022", "-")
                       .Replace("\u2192", "->").Replace("\u2190", "<-").Replace("\u2265", ">=").Replace("\u2264", "<=")
                       .Replace("\u00D7", "x").Replace("\u2248", "~").Replace("\u2026", "...");
        }

        /// <summary>"TOKO PANCING & SPBUN" -> "Toko Pancing & SPBUN". Only words of 2+ letters written fully in capitals
        /// change; mixed-case words and rich-text tags are left alone.</summary>
        public static string SentenceCaps(string text)
        {
            bool hasRun = false;
            for (int i = 1; i < text.Length; i++)
                if (char.IsUpper(text[i]) && char.IsUpper(text[i - 1])) { hasRun = true; break; }
            if (!hasRun) return text;
            _sb.Clear();
            int n = text.Length, k = 0;
            while (k < n)
            {
                char ch = text[k];
                if (ch == '<') { int e = text.IndexOf('>', k); if (e < 0) e = n - 1; _sb.Append(text, k, e - k + 1); k = e + 1; continue; }
                if (!char.IsLetter(ch)) { _sb.Append(ch); k++; continue; }
                int st = k;
                while (k < n && (char.IsLetterOrDigit(text[k]) || text[k] == '\'')) k++;
                string w = text.Substring(st, k - st);
                bool allCaps = w.Length >= 2;
                foreach (char c in w) if (char.IsLower(c)) { allCaps = false; break; }
                if (allCaps && !Acronyms.Contains(w)) w = w.Substring(0, 1) + w.Substring(1).ToLowerInvariant();
                _sb.Append(w);
            }
            return _sb.ToString();
        }
    }

    /// <summary>Consumes pointer clicks so a click on a modal card does not bubble up to the backdrop's close button.</summary>
    public class ClickBlocker : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e) { }
    }

    /// <summary>Gives a scroll list content at least the viewport height, so a few rows are centred in the well.</summary>
    public class FillViewportHeight : MonoBehaviour
    {
        public RectTransform viewport;
        LayoutElement _le; float _last = -1f;
        void LateUpdate()
        {
            if (viewport == null) return;
            if (_le == null) _le = GetComponent<LayoutElement>();
            float h = viewport.rect.height;
            if (Mathf.Abs(h - _last) < 0.5f) return;
            _last = h; _le.minHeight = h;
        }
    }

    /// <summary>Small dark label shown below an element while hovered.</summary>
    public class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string text;
        static GameObject _box; static TMPro.TextMeshProUGUI _label;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _box = null; _label = null; }

        public void OnPointerEnter(PointerEventData e)
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null || string.IsNullOrEmpty(text)) return;
            canvas = canvas.rootCanvas;
            if (_box == null || _box.transform.parent != canvas.transform)
            {
                if (_box != null) Destroy(_box);
                var rt = UIStyleHelper.CreatePanel(canvas.transform, "HoverTip", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                    Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(240f, 38f));
                UIStyleHelper.ApplySprite(rt.GetComponent<Image>(), UIStyleHelper.PillSprite);
                rt.GetComponent<Image>().raycastTarget = false;
                _label = UIStyleHelper.CreateCaptionText(rt, "Txt", "", TextAnchor.MiddleCenter, Color.white);
                _label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                _box = rt.gameObject;
            }
            _label.text = text;
            var box = (RectTransform)_box.transform;
            box.sizeDelta = new Vector2(_label.GetPreferredValues(text, 9999f, 0f).x + 48f, 42f);
            var me = (RectTransform)transform;
            box.position = me.TransformPoint(new Vector3(me.rect.center.x, me.rect.yMin - 30f, 0f));
            var p = box.anchoredPosition; // keep it on screen (user 2026-12-01: the CAST tip was cut at the bottom edge)
            float half = box.sizeDelta.x * 0.5f, halfH = box.sizeDelta.y * 0.5f;
            var cr = ((RectTransform)canvas.transform).rect;
            if (p.y - halfH < 16f)
            {
                box.position = me.TransformPoint(new Vector3(me.rect.center.x, me.rect.yMax + 30f, 0f));
                p = box.anchoredPosition;
            }
            p.x = Mathf.Clamp(p.x, half + 16f, cr.width - half - 16f);
            p.y = Mathf.Clamp(p.y, halfH + 16f, cr.height - halfH - 16f);
            box.anchoredPosition = p;
            _box.transform.SetAsLastSibling();
            _box.SetActive(true);
        }

        public void OnPointerExit(PointerEventData e) { if (_box != null) _box.SetActive(false); }
        void OnDisable() { if (_box != null) _box.SetActive(false); }
    }

    public class ShadowFollow : MonoBehaviour
    {
        public RectTransform target, shadow;
        public Image targetImg, shadowImg;
        public float spread = 0f, drop = 4f;
        CanvasGroup _cg;
        public void Sync()
        {
            if (target == null || shadow == null) return;
            if (targetImg != null && shadowImg != null && shadowImg.sprite != targetImg.sprite)
            {
                shadowImg.sprite = targetImg.sprite; shadowImg.type = targetImg.type;
                shadowImg.pixelsPerUnitMultiplier = targetImg.pixelsPerUnitMultiplier;
            }
            if (_cg == null) _cg = target.GetComponent<CanvasGroup>();
            if (_cg != null && shadowImg != null) shadowImg.canvasRenderer.SetAlpha(_cg.alpha); // fades with its panel
            shadow.anchorMin = target.anchorMin; shadow.anchorMax = target.anchorMax; shadow.pivot = target.pivot;
            shadow.sizeDelta = target.sizeDelta + new Vector2(spread * 2f, spread * 2f);
            var p = target.pivot;
            shadow.anchoredPosition = target.anchoredPosition + new Vector2(spread * (2f * p.x - 1f), spread * (2f * p.y - 1f) - drop);
        }
        void OnEnable() { if (shadow) { shadow.gameObject.SetActive(true); Sync(); } }
        void OnDisable() { if (shadow) shadow.gameObject.SetActive(false); }
        void LateUpdate() => Sync();
        void OnDestroy() { if (shadow) Destroy(shadow.gameObject); }
    }

    /// <summary>Pointer enter/exit callbacks that do NOT swallow other events. An EventTrigger implements every handler, so it ate the
    /// mouse wheel and a shop list stopped scrolling while the cursor was over a tile (user 2026-12-06).</summary>
    public class HoverCallback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public System.Action onEnter, onExit;
        public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
        public void OnPointerExit(PointerEventData e) => onExit?.Invoke();
    }

    /// <summary>Whenever it is enabled (or <see cref="Replay"/> is called) the element fades in while sliding up from below, then
    /// rests where it was laid out. Used by the action toast (sell, fine, ...) (user 2026-12-06: "fade scroll up").</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class RiseFadeIn : MonoBehaviour
    {
        public float rise = 30f, duration = 0.38f;
        RectTransform _rt; CanvasGroup _cg; Vector2 _rest; bool _hasRest; float _t = 1f;

        void Init()
        {
            if (_hasRest) return;
            _rt = (RectTransform)transform; _cg = GetComponent<CanvasGroup>();
            _rest = _rt.anchoredPosition; _hasRest = true;
        }
        void OnEnable() => Replay();
        public void Replay()
        {
            Init();
            _t = 0f; Apply();
        }
        void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
            Apply();
        }
        void Apply()
        {
            float e = 1f - Mathf.Pow(1f - _t, 3f);   // ease out
            _cg.alpha = e;
            _rt.anchoredPosition = _rest + new Vector2(0f, -rise * (1f - e));
        }
        void OnDisable() { if (_hasRest) { _rt.anchoredPosition = _rest; _cg.alpha = 1f; } }
    }

    public class ShadowLink : MonoBehaviour
    {
        public GameObject shadow;
        void OnEnable() { if (shadow) shadow.SetActive(true); }
        void OnDisable() { if (shadow) shadow.SetActive(false); }
        void OnDestroy() { if (shadow) Destroy(shadow); }
    }
}
