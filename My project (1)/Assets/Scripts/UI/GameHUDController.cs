// Maritime Wooden HUD: Top-left Eco Ring & Day clock, Top-right icon badges,
// Bottom RPG Liquid Orbs (Energy & Fuel), Dock Wooden Tile Bar, Sea Circular CAST Wheel,
// Live Nearby Habitat Fish Card, Wooden Minigame & Visual Catch Sort Overlay.
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public class GameHUDController : MonoBehaviour
    {
        public static GameHUDController Instance { get; private set; }

        public DockModalsController modals;
        public SortingTable3DController sortingTable;

        Canvas hudCanvas;
        UIStyleHelper.RadialGauge ecoGauge;
        TextMeshProUGUI dayClockTxt, locTxt, toastTxt;
        UIStyleHelper.HudBadge badgeMoney, badgeHold, badgeRep, badgeSus;
        UIStyleHelper.OrbGauge orbEnergyDock, orbFuelDock, orbEnergySea, orbFuelSea;

        GameObject dockBar, seaBar, toastBox, tutorialBox;
        TextMeshProUGUI tutorialTxt;
        int tutorialStep = -1;
        bool patrolWasNear;
        float reelSfxTimer;

        // Sea Bottom-Right Habitat Preview Card (Reference #2)
        GameObject previewCard;
        Image previewFishImg, previewLegalDot;
        TextMeshProUGUI previewNameTxt, previewRuleTxt, previewGearTxt;
        string lastPreviewSpeciesId = "__init__";
        string lastPreviewGearId = "__init__";

        static readonly string[] TutorialSteps =
        {
            "<b>LANGKAH 1/5</b>  Tekan <b>MELAUT</b> (atau klik kapal KM HARAPAN II) -> <b>Terumbu Karang</b>.",
            "<b>LANGKAH 2/5</b>  Kemudikan <b>W A S D</b> mendekati gerombolan ikan, lalu tekan <b>CAST</b>.",
            "<b>LANGKAH 3/5</b>  Tekan <b>SPASI</b> saat jarum di <color=#34D399>zona hijau</color> (<color=#FACC15>emas</color> = Grade-A).",
            "<b>LANGKAH 4/5</b>  Sortir tangkapan: <b>lepas</b> ikan di bawah Lm & satwa dilindungi!",
            "<b>LANGKAH 5/5</b>  Kembali ke dermaga, jual di <b>TPI</b>, lalu tidur di <b>Penginapan</b>."
        };

        int CurrentTutorialStep(GameState s)
        {
            if (s.day != 1 || s.story.endingShown) return -1;
            if (catchPanel.activeSelf) return 3;
            if (minigamePanel.activeSelf) return 2;
            if (s.IsAtSea) return s.storage.Count > 0 || s.dailyLedger.fishReleasedCount > 0 ? 4 : 1;
            return s.storage.Count > 0 || s.dailyLedger.fishReleasedCount > 0 ? 4 : 0;
        }

        Button btnHarborHelper, btnDisposeTrash, btnBlackMarket, btnCollectTrash, btnCast;

        // Bubu (trap) controls - Docs/08 bagian 5.7
        Button btnBubu;
        GameObject seaControls; // CAST wheel + quick buttons: hidden while fishing, sorting or in a dialogue
        TextMeshProUGUI bubuLblTxt, trapInfoTxt;
        float trapInfoTimer;
        readonly System.Collections.Generic.Queue<FishItem> sortQueue = new System.Collections.Generic.Queue<FishItem>();

        // Minigame UI
        GameObject minigamePanel;
        RectTransform mgGreenZone, mgSweetSpot, mgPointer;
        Image mgTensionFill;
        TextMeshProUGUI mgPullHintTxt;

        // Catch Sort UI (Visual Thumbnail Card)
        GameObject catchPanel;
        Image catchThumbImg, catchGradeStar;
        TextMeshProUGUI catchTitleTxt, catchSizeTxt, catchInfoTxt, catchWarningTxt, catchTagTxt, catchPriceTxt;
        FishItem pendingSortFish;

        // Wrapper Choice UI
        GameObject wrapperPanel;
        float toastTimer;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildUI();
            if (modals == null) modals = gameObject.AddComponent<DockModalsController>();
            if (sortingTable == null) sortingTable = gameObject.AddComponent<SortingTable3DController>();
        }

        void OnEnable()
        {
            GameEvents.StateChanged += RefreshHUD;
            GameEvents.Toast += ShowToast;
            GameEvents.FishCaught += OpenCatchSortPanel;
        }

        void OnDisable()
        {
            GameEvents.StateChanged -= RefreshHUD;
            GameEvents.Toast -= ShowToast;
            GameEvents.FishCaught -= OpenCatchSortPanel;
        }

        void Start() => RefreshHUD();

        void BuildUI()
        {
            hudCanvas = UIStyleHelper.CreateOverlayCanvas("GameHUDCanvas", 10);
            hudCanvas.transform.SetParent(transform, false);

            // ================================================================== Top-Left: Eco Ring + Day/Zone Wooden Plaque
            ecoGauge = UIStyleHelper.CreateRadialGauge(hudCanvas.transform, "EcoRadialGauge", 76f);
            ecoGauge.root.anchorMin = ecoGauge.root.anchorMax = new Vector2(0f, 1f);
            ecoGauge.root.pivot = new Vector2(0f, 1f);
            ecoGauge.root.anchoredPosition = new Vector2(18f, -14f);

            var dayPlaque = UIStyleHelper.CreatePanel(hudCanvas.transform, "DayPlaque", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(102f, -18f), new Vector2(280f, 66f));
            dayPlaque.pivot = new Vector2(0f, 1f);
            UIStyleHelper.ApplySprite(dayPlaque.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            dayPlaque.GetComponent<Image>().raycastTarget = false;

            dayClockTxt = UIStyleHelper.CreateText(dayPlaque, "DayClock", "HARI 1/6 · 07:00", 16, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            dayClockTxt.rectTransform.offsetMin = new Vector2(18f, 30f);
            dayClockTxt.rectTransform.offsetMax = new Vector2(-16f, -10f);
            UIStyleHelper.Outline(dayClockTxt, 0.20f, UIStyleHelper.InkDark);

            locTxt = UIStyleHelper.CreateText(dayPlaque, "Loc", "Dermaga", 13, UIStyleHelper.GoldBrass, TextAnchor.LowerLeft, FontStyle.Bold);
            locTxt.rectTransform.offsetMin = new Vector2(18f, 10f);
            locTxt.rectTransform.offsetMax = new Vector2(-16f, -34f);
            UIStyleHelper.Outline(locTxt, 0.16f, UIStyleHelper.InkDark);

            // ================================================================== Top-Right: Compact Icon-First Badges + Help/Pause
            var topRight = UIStyleHelper.CreatePanel(hudCanvas.transform, "TopRightBadges", Color.clear,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(650f, 52f));
            topRight.pivot = new Vector2(1f, 1f);
            topRight.GetComponent<Image>().raycastTarget = false;
            var trl = UIStyleHelper.AddHorizontalLayout(topRight.gameObject, 8, 0);
            trl.childAlignment = TextAnchor.MiddleRight;

            badgeMoney = UIStyleHelper.CreateIconBadge(topRight, "BadgeMoney", "badge_coin_stack", Tone.Emerald, new Vector2(154f, 44f), 16);
            badgeHold  = UIStyleHelper.CreateIconBadge(topRight, "BadgeHold",  "ico_crate",        Tone.Slate,   new Vector2(104f, 44f), 16);
            badgeRep   = UIStyleHelper.CreateIconBadge(topRight, "BadgeRep",   "ico_star",         Tone.Amber,   new Vector2(96f, 44f), 16);
            badgeSus   = UIStyleHelper.CreateIconBadge(topRight, "BadgeSus",   "ico_siren",        Tone.Slate,   new Vector2(96f, 44f), 16);
            UIStyleHelper.CreateCircleButton(topRight, "BtnTopBook", "ico_book", Tone.Ocean, () => modals.OpenReference(), 44f, true);
            UIStyleHelper.CreateCircleButton(topRight, "BtnTopPause", "ico_settings", Tone.Slate, () =>
            {
                if (MainMenuAndPauseUI.Instance != null) MainMenuAndPauseUI.Instance.TogglePause(true);
            }, 44f, true);

            // ================================================================== Toast & Tutorial Ribbon
            var tRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "ToastBanner", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(740f, 44f));
            UIStyleHelper.ApplySprite(tRt.GetComponent<Image>(), UIStyleHelper.PillSprite);
            toastTxt = UIStyleHelper.CreateText(tRt, "ToastText", "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastTxt.rectTransform.offsetMin = new Vector2(22, 4);
            toastTxt.rectTransform.offsetMax = new Vector2(-22, -4);
            toastTxt.enableAutoSizing = true; toastTxt.fontSizeMin = 12; toastTxt.fontSizeMax = 15;
            UIStyleHelper.Outline(toastTxt, 0.18f, UIStyleHelper.InkDark);
            toastBox = tRt.gameObject;
            toastBox.SetActive(false);

            var hRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "TutorialHint", UIStyleHelper.NavyCard,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -114f), new Vector2(390f, 70f));
            hRt.pivot = new Vector2(0f, 1f);
            UIStyleHelper.StyleCard(hRt);
            var hIco = UIStyleHelper.CreateIcon(hRt, "Ico", "ico_compass", 28f, UIStyleHelper.GoldBrass);
            hIco.rectTransform.anchorMin = hIco.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            hIco.rectTransform.pivot = new Vector2(0f, 0.5f);
            hIco.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            tutorialTxt = UIStyleHelper.CreateText(hRt, "Hint", "", 13, UIStyleHelper.TextBody, TextAnchor.MiddleLeft);
            tutorialTxt.rectTransform.offsetMin = new Vector2(50f, 8f);
            tutorialTxt.rectTransform.offsetMax = new Vector2(-14f, -8f);
            tutorialBox = hRt.gameObject;
            tutorialBox.SetActive(false);

            // ================================================================== Bottom Dock Bar (Orbs + Wooden Tile Bar, Ref #4)
            var dockRoot = UIStyleHelper.CreatePanel(hudCanvas.transform, "DockBar", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(960f, 94f));
            dockRoot.GetComponent<Image>().raycastTarget = false;
            dockBar = dockRoot.gameObject;

            var dockWood = UIStyleHelper.CreatePanel(dockRoot, "WoodFrame", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 76f));
            UIStyleHelper.ApplySprite(dockWood.GetComponent<Image>(), UIStyleHelper.BarSprite);
            var dockHl = UIStyleHelper.AddHorizontalLayout(dockWood.gameObject, 8, 12);
            dockHl.childAlignment = TextAnchor.MiddleCenter;

            UIStyleHelper.CreateIconTileButton(dockWood, "BtnTPI",    "ico_anchor", "TPI",    Tone.Emerald, () => modals.OpenMarket(false), new Vector2(78f, 60f));
            btnBlackMarket = UIStyleHelper.CreateIconTileButton(dockWood, "BtnTikus", "ico_siren", "Tikus", Tone.Crimson, () => modals.OpenMarket(true), new Vector2(76f, 60f));
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnShop",   "ico_shop",   "Toko",   Tone.Ocean,   () => modals.OpenShop(), new Vector2(78f, 60f));
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnSleep",  "ico_inn",    "Tidur",  Tone.Amber,   () => modals.OpenSleep(), new Vector2(78f, 60f));
            btnHarborHelper = UIStyleHelper.CreateIconTileButton(dockWood, "BtnHelper", "ico_work", "Kerja", Tone.Amber, () => modals.OpenHarborHelper(), new Vector2(76f, 60f));
            btnDisposeTrash = UIStyleHelper.CreateIconTileButton(dockWood, "BtnTrash", "ico_trash", "Sampah", Tone.Emerald, () => EcoPopulationManager.DisposeWrappersAtDock(GameManager.Instance.State), new Vector2(78f, 60f));
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnGuide",  "ico_book",   "Buku",   Tone.Slate,   () => modals.OpenReference(), new Vector2(78f, 60f));
            UIStyleHelper.CreateButton(dockWood, "BtnDepart", "MELAUT", Tone.Emerald, () => modals.OpenMapSelect(), new Vector2(142f, 58f), Color.white, "ico_sail");

            orbEnergyDock = UIStyleHelper.CreateOrbGauge(dockRoot, "OrbEnergy", "ico_energy", new Color(0.95f, 0.65f, 0.14f), 90f, "ENERGI");
            orbEnergyDock.root.anchorMin = orbEnergyDock.root.anchorMax = new Vector2(0f, 0.5f);
            orbEnergyDock.root.anchoredPosition = new Vector2(46f, 4f);

            orbFuelDock = UIStyleHelper.CreateOrbGauge(dockRoot, "OrbFuel", "ico_fuel", new Color(0.14f, 0.70f, 0.94f), 90f, "BBM");
            orbFuelDock.root.anchorMin = orbFuelDock.root.anchorMax = new Vector2(1f, 0.5f);
            orbFuelDock.root.anchoredPosition = new Vector2(-46f, 4f);

            // ================================================================== Bottom Sea Bar (Orbs Left + Circular CAST Wheel Center + Habitat Card Right, Ref #2 & #4)
            var seaRoot = UIStyleHelper.CreatePanel(hudCanvas.transform, "SeaBar", Color.clear,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 195f));
            seaRoot.pivot = new Vector2(0.5f, 0f);
            seaRoot.GetComponent<Image>().raycastTarget = false;
            seaBar = seaRoot.gameObject;

            // Left Orbs cluster
            var seaOrbs = UIStyleHelper.CreatePanel(seaRoot, "SeaOrbs", Color.clear,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 22f), new Vector2(190f, 100f));
            seaOrbs.pivot = new Vector2(0f, 0f);
            seaOrbs.GetComponent<Image>().raycastTarget = false;
            orbEnergySea = UIStyleHelper.CreateOrbGauge(seaOrbs, "OrbEnergySea", "ico_energy", new Color(0.95f, 0.65f, 0.14f), 84f, "ENERGI");
            orbEnergySea.root.anchorMin = orbEnergySea.root.anchorMax = new Vector2(0f, 0.5f);
            orbEnergySea.root.anchoredPosition = new Vector2(42f, 8f);
            orbFuelSea = UIStyleHelper.CreateOrbGauge(seaOrbs, "OrbFuelSea", "ico_fuel", new Color(0.14f, 0.70f, 0.94f), 84f, "BBM");
            orbFuelSea.root.anchorMin = orbFuelSea.root.anchorMax = new Vector2(0f, 0.5f);
            orbFuelSea.root.anchoredPosition = new Vector2(138f, 8f);

            // Center-Bottom: Circular CAST Wheel + Flanking Wooden Icon Tools
            var seaWheelGroup = UIStyleHelper.CreatePanel(seaRoot, "SeaCenterControls", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(460f, 152f));
            seaWheelGroup.pivot = new Vector2(0.5f, 0f);
            seaWheelGroup.GetComponent<Image>().raycastTarget = false;
            seaControls = seaWheelGroup.gameObject;

            // Left quick buttons
            var btnBait = UIStyleHelper.CreateIconTileButton(seaWheelGroup, "BtnBait", "ico_bait", "Umpan", Tone.Ocean, ToggleBait, new Vector2(74f, 62f));
            btnBait.GetComponent<RectTransform>().anchoredPosition = new Vector2(-172f, -14f);
            var btnMeal = UIStyleHelper.CreateIconTileButton(seaWheelGroup, "BtnMeal", "ico_meal", "Bekal", Tone.Amber, EatMealAtSea, new Vector2(74f, 62f));
            btnMeal.GetComponent<RectTransform>().anchoredPosition = new Vector2(-94f, -14f);

            // Center CAST Wheel (Reference #2!)
            var arc = UIStyleHelper.AddDecor(seaWheelGroup, "CastArc", UIStyleHelper.CastArcSprite, Color.white);
            arc.GetComponent<Image>().type = Image.Type.Simple;
            arc.anchorMin = arc.anchorMax = new Vector2(0.5f, 0.5f);
            arc.sizeDelta = new Vector2(190f, 62f);
            arc.anchoredPosition = new Vector2(0f, 52f);
            var arcTxt = UIStyleHelper.CreateText(arc, "ArcTxt", "LEMPAR ALAT", 12, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyleHelper.Outline(arcTxt, 0.18f, UIStyleHelper.InkDark);

            var castGo = new GameObject("BtnCast");
            castGo.transform.SetParent(seaWheelGroup, false);
            var castRt = castGo.AddComponent<RectTransform>();
            castRt.sizeDelta = new Vector2(118f, 118f);
            castRt.anchoredPosition = new Vector2(0f, -8f);
            var castImg = castGo.AddComponent<Image>();
            UIStyleHelper.ApplySprite(castImg, UIStyleHelper.CastCircleSprite, Image.Type.Simple);
            castGo.AddComponent<PressBounce>();
            btnCast = castGo.AddComponent<Button>();
            btnCast.targetGraphic = castImg;
            btnCast.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); OnCastClicked(); });

            var castIco = UIStyleHelper.CreateIcon(castRt, "Ico", "ico_rod", 38f, Color.white);
            castIco.rectTransform.anchorMin = castIco.rectTransform.anchorMax = new Vector2(0.5f, 0.64f);
            var castLbl = UIStyleHelper.CreateText(castRt, "Lbl", "CAST", 18, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            castLbl.rectTransform.offsetMin = new Vector2(10f, 16f);
            castLbl.rectTransform.offsetMax = new Vector2(-10f, -10f);
            UIStyleHelper.Outline(castLbl, 0.24f, UIStyleHelper.InkDark);

            // Right quick buttons
            btnCollectTrash = UIStyleHelper.CreateIconTileButton(seaWheelGroup, "BtnClean", "ico_trash", "Sampah", Tone.Emerald,
                () => EcoPopulationManager.CollectOceanTrash(GameManager.Instance.State, GameManager.Instance.State.currentLocation), new Vector2(74f, 62f));
            btnCollectTrash.GetComponent<RectTransform>().anchoredPosition = new Vector2(94f, -14f);

            var btnRet = UIStyleHelper.CreateIconTileButton(seaWheelGroup, "BtnReturn", "ico_anchor", "Pulang", Tone.Slate,
                () => GameManager.Instance.ReturnToDock(LoadUnityScene), new Vector2(74f, 62f));
            btnRet.GetComponent<RectTransform>().anchoredPosition = new Vector2(172f, -14f);

            // Bubu: place at the boat side, or haul when the boat is next to one of your buoys
            btnBubu = UIStyleHelper.CreateIconTileButton(seaWheelGroup, "BtnBubu", "ico_bubu", "Bubu", Tone.Amber, OnBubuClicked, new Vector2(74f, 62f));
            btnBubu.GetComponent<RectTransform>().anchoredPosition = new Vector2(250f, -14f);
            bubuLblTxt = btnBubu.GetComponentInChildren<TextMeshProUGUI>(true);
            trapInfoTxt = UIStyleHelper.CreateText(seaWheelGroup, "TrapInfo", "", 12, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            trapInfoTxt.rectTransform.anchorMin = trapInfoTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            trapInfoTxt.rectTransform.sizeDelta = new Vector2(220f, 54f);
            trapInfoTxt.rectTransform.anchoredPosition = new Vector2(250f, 50f);
            trapInfoTxt.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.Outline(trapInfoTxt, 0.22f, UIStyleHelper.InkDark);

            // Bottom-Right: Live Habitat Fish & Gear Preview Card (Reference #2 bottom-right card)
            var pCard = UIStyleHelper.CreatePanel(seaRoot, "SeaHabitatCard", UIStyleHelper.NavyCard,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 16f), new Vector2(214f, 168f));
            pCard.pivot = new Vector2(1f, 0f);
            UIStyleHelper.StyleCard(pCard);
            previewCard = pCard.gameObject;

            previewGearTxt = UIStyleHelper.CreateText(pCard, "GearLbl", "ALAT: JORAN", 11, UIStyleHelper.GoldBrass, TextAnchor.UpperCenter, FontStyle.Bold);
            previewGearTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.80f);
            previewGearTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            previewGearTxt.rectTransform.offsetMin = previewGearTxt.rectTransform.offsetMax = Vector2.zero;
            previewGearTxt.textWrappingMode = TextWrappingModes.NoWrap;
            previewGearTxt.overflowMode = TextOverflowModes.Truncate;
            previewGearTxt.enableAutoSizing = true; // long gear names ("JORAN BAMBU TRADISIONAL") shrink instead of being cut
            previewGearTxt.fontSizeMin = UIStyleHelper.MinFontFit; previewGearTxt.fontSizeMax = UIStyleHelper.MinFont;

            var well = UIStyleHelper.CreatePanel(pCard, "Well", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(176f, 76f));
            UIStyleHelper.StyleCard(well, false, UIStyleHelper.NavyInset);

            previewFishImg = UIStyleHelper.CreateThumbnailImage(well, "Thumb", "Fish_Kembung", "ico_fish", 66f);
            previewFishImg.rectTransform.anchorMin = previewFishImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var dotGo = UIStyleHelper.AddDecor(well, "LegalDot", UIStyleHelper.CircleSprite, UIStyleHelper.ToneColor(Tone.Emerald));
            dotGo.GetComponent<Image>().type = Image.Type.Simple;
            dotGo.anchorMin = dotGo.anchorMax = new Vector2(1f, 1f);
            dotGo.sizeDelta = new Vector2(14f, 14f);
            dotGo.anchoredPosition = new Vector2(-10f, -10f);
            previewLegalDot = dotGo.GetComponent<Image>();

            previewNameTxt = UIStyleHelper.CreateText(pCard, "SpName", "Area Bebas", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            previewNameTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.16f);
            previewNameTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.30f);
            previewNameTxt.rectTransform.offsetMin = previewNameTxt.rectTransform.offsetMax = Vector2.zero;
            previewNameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            previewNameTxt.overflowMode = TextOverflowModes.Truncate;
            UIStyleHelper.Outline(previewNameTxt, 0.16f, UIStyleHelper.InkDark);

            previewRuleTxt = UIStyleHelper.CreateText(pCard, "SpRule", "Dekati ikan di laut", 11, UIStyleHelper.TextMuted, TextAnchor.MiddleCenter);
            previewRuleTxt.rectTransform.anchorMin = new Vector2(0.05f, 0.04f);
            previewRuleTxt.rectTransform.anchorMax = new Vector2(0.95f, 0.16f);
            previewRuleTxt.rectTransform.offsetMin = previewRuleTxt.rectTransform.offsetMax = Vector2.zero;
            previewRuleTxt.textWrappingMode = TextWrappingModes.NoWrap;

            BuildMinigamePanel();
            BuildCatchSortPanel();
            BuildWrapperChoicePanel();
        }

        void BuildMinigamePanel()
        {
            // Left-docked (Dredge style) so the 3D boat, bending rod, bobber & jumping fish remain visible in center!
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "MinigamePanel", UIStyleHelper.NavyCard,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(280f, 10f), new Vector2(468f, 246f));
            UIStyleHelper.StyleCard(rt);
            UIStyleHelper.AddHeaderStrip(rt, 50f);
            minigamePanel = rt.gameObject;

            var title = UIStyleHelper.CreateText(rt, "Title", "TARIK DI ZONA HIJAU!", 18, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(18, 194);
            title.rectTransform.offsetMax = new Vector2(-18, -12);
            UIStyleHelper.Outline(title, 0.10f, UIStyleHelper.InkDark);

            mgPullHintTxt = UIStyleHelper.CreateText(rt, "PullHint", "Pola: ...", 14, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter, FontStyle.Bold);
            mgPullHintTxt.rectTransform.anchoredPosition = new Vector2(0, 48);

            var track = UIStyleHelper.CreatePanel(rt, "Track", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(396f, 44f));
            UIStyleHelper.StyleCard(track, false, UIStyleHelper.NavyInset);

            mgGreenZone = UIStyleHelper.CreatePanel(track, "GreenZone", new Color(0.18f, 0.78f, 0.52f, 0.94f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            mgGreenZone.pivot = new Vector2(0f, 0.5f);
            mgGreenZone.offsetMin = new Vector2(0, 6);
            mgGreenZone.offsetMax = new Vector2(0, -6);

            mgSweetSpot = UIStyleHelper.CreatePanel(track, "SweetSpot", new Color(0.98f, 0.78f, 0.14f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            mgSweetSpot.pivot = new Vector2(0f, 0.5f);
            mgSweetSpot.offsetMin = new Vector2(0, 6);
            mgSweetSpot.offsetMax = new Vector2(0, -6);

            mgPointer = UIStyleHelper.CreatePanel(track, "Pointer", Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(7f, 12f));
            var po = mgPointer.gameObject.AddComponent<Outline>();
            po.effectColor = new Color(0.96f, 0.44f, 0.10f, 1f);
            po.effectDistance = new Vector2(2f, 2f);

            // Live Line Tension bar underneath track (Docs/08)
            var tLbl = UIStyleHelper.CreateText(rt, "TensLbl", "TENSI", 11, UIStyleHelper.TextMuted, TextAnchor.MiddleLeft, FontStyle.Bold);
            tLbl.rectTransform.anchorMin = tLbl.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tLbl.rectTransform.sizeDelta = new Vector2(54, 18);
            tLbl.rectTransform.anchoredPosition = new Vector2(-172, -24);

            var tBg = UIStyleHelper.CreatePanel(rt, "TensionBg", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(26, -24), new Vector2(336f, 14f));
            UIStyleHelper.ApplySprite(tBg.GetComponent<Image>(), UIStyleHelper.PillSprite);
            var tFillRt = UIStyleHelper.CreatePanel(tBg, "Fill", UIStyleHelper.ToneColor(Tone.Emerald),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tFillRt.offsetMin = new Vector2(2, 2); tFillRt.offsetMax = new Vector2(-2, -2);
            mgTensionFill = tFillRt.GetComponent<Image>();
            mgTensionFill.type = Image.Type.Filled;
            mgTensionFill.fillMethod = Image.FillMethod.Horizontal;

            var btnReel = UIStyleHelper.CreateButton(rt, "BtnReel", "TARIK (SPASI)", Tone.Emerald, FinishMinigame, new Vector2(158, 44), Color.white, "ico_rod");
            btnReel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-132, -78);

            var btnEase = UIStyleHelper.CreateButton(rt, "BtnEase", "ULUR (SHIFT)", Tone.Ocean, EaseMinigameTension, new Vector2(138, 44), Color.white, "ico_arrow_left");
            btnEase.GetComponent<RectTransform>().anchoredPosition = new Vector2(18, -78);

            var btnCut = UIStyleHelper.CreateButton(rt, "BtnCut", "POTONG", Tone.Crimson, CutLineEarly, new Vector2(114, 44), Color.white, "ico_close");
            btnCut.GetComponent<RectTransform>().anchoredPosition = new Vector2(152, -78);

            minigamePanel.SetActive(false);
        }

        void BuildCatchSortPanel()
        {
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "CatchSortPanel", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 12), new Vector2(580f, 360f));
            UIStyleHelper.StyleCard(rt);
            UIStyleHelper.AddHeaderStrip(rt, 60f);
            catchPanel = rt.gameObject;

            catchTitleTxt = UIStyleHelper.CreateText(rt, "Title", "Hasil Tangkapan", 21, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            catchTitleTxt.rectTransform.offsetMin = new Vector2(24, 298);
            catchTitleTxt.rectTransform.offsetMax = new Vector2(-190, -6);
            UIStyleHelper.Outline(catchTitleTxt, 0.20f, UIStyleHelper.InkDark);

            catchTagTxt = UIStyleHelper.CreatePill(rt, "LegalTag", "LEGAL", Tone.Emerald, new Vector2(160f, 32f), true, 13);
            var tagRt = (RectTransform)catchTagTxt.transform.parent;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(1f, 1f);
            tagRt.pivot = new Vector2(1f, 0.5f);
            tagRt.anchoredPosition = new Vector2(-20f, -35f);

            // Visual 3D Fish Showcase Well on Left
            var artBox = UIStyleHelper.CreatePanel(rt, "ArtBox", UIStyleHelper.NavyInset,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 12f), new Vector2(180f, 174f));
            artBox.pivot = new Vector2(0f, 0.5f);
            UIStyleHelper.StyleCard(artBox, false, UIStyleHelper.NavyInset);

            catchThumbImg = UIStyleHelper.CreateThumbnailImage(artBox, "FishThumb", "Fish_Kembung", "ico_fish", 142f);
            catchThumbImg.rectTransform.anchorMin = catchThumbImg.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);

            catchSizeTxt = UIStyleHelper.CreatePill(artBox, "SizePill", "25 cm", Tone.Slate, new Vector2(118f, 28f), true, 14);
            var sRt = (RectTransform)catchSizeTxt.transform.parent;
            sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0f);
            sRt.pivot = new Vector2(0.5f, 0f);
            sRt.anchoredPosition = new Vector2(0f, 8f);

            catchGradeStar = UIStyleHelper.CreateIcon(artBox, "GradeStar", "badge_star_gold", 30f, Color.white);
            catchGradeStar.rectTransform.anchorMin = catchGradeStar.rectTransform.anchorMax = new Vector2(1f, 1f);
            catchGradeStar.rectTransform.anchoredPosition = new Vector2(-20f, -20f);

            // Right side: concise rule & value readout
            catchPriceTxt = UIStyleHelper.CreateText(rt, "Price", "Rp0", 20, UIStyleHelper.GoldBrass, TextAnchor.UpperLeft, FontStyle.Bold);
            catchPriceTxt.rectTransform.offsetMin = new Vector2(222f, 232f);
            catchPriceTxt.rectTransform.offsetMax = new Vector2(-22f, -78f);
            UIStyleHelper.Outline(catchPriceTxt, 0.18f, UIStyleHelper.InkDark);

            catchInfoTxt = UIStyleHelper.CreateText(rt, "Info", "", 14, UIStyleHelper.TextBody, TextAnchor.UpperLeft);
            catchInfoTxt.rectTransform.offsetMin = new Vector2(222f, 118f);
            catchInfoTxt.rectTransform.offsetMax = new Vector2(-22f, -112f);

            catchWarningTxt = UIStyleHelper.CreateText(rt, "Warn", "", 13, new Color(1f, 0.80f, 0.36f), TextAnchor.LowerLeft, FontStyle.Bold);
            catchWarningTxt.rectTransform.offsetMin = new Vector2(222f, 86f);
            catchWarningTxt.rectTransform.offsetMax = new Vector2(-22f, -238f);

            var btnRel = UIStyleHelper.CreateButton(rt, "BtnRelease", "LEPAS", Tone.Emerald, () => ResolveSort(false), new Vector2(246, 52), Color.white, "ico_leaf");
            btnRel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-132, -132);

            var btnKeep = UIStyleHelper.CreateButton(rt, "BtnKeep", "SIMPAN", Tone.Ocean, () => ResolveSort(true), new Vector2(246, 52), Color.white, "ico_crate");
            btnKeep.GetComponent<RectTransform>().anchoredPosition = new Vector2(132, -132);

            catchPanel.SetActive(false);
        }

        void BuildWrapperChoicePanel()
        {
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "WrapperPanel", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490f, 226f));
            UIStyleHelper.StyleCard(rt);
            UIStyleHelper.AddHeaderStrip(rt, 54f);
            wrapperPanel = rt.gameObject;

            var h = UIStyleHelper.CreateText(rt, "Head", "BUNGKUS PLASTIK BEKAS", 18, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            h.rectTransform.offsetMin = new Vector2(20, 174);
            h.rectTransform.offsetMax = new Vector2(-20, -12);
            UIStyleHelper.Outline(h, 0.18f, UIStyleHelper.InkDark);

            var t = UIStyleHelper.CreateText(rt, "Msg", "Energi +2! Mau diapakan bungkus plastiknya?", 15, UIStyleHelper.TextBody, TextAnchor.MiddleCenter);
            t.rectTransform.offsetMin = new Vector2(24, 92);
            t.rectTransform.offsetMax = new Vector2(-24, -64);

            var b1 = UIStyleHelper.CreateButton(rt, "Store", "Simpan ke Tong", Tone.Emerald, () => ResolveWrapper(true), new Vector2(206, 54), Color.white, "ico_trash");
            b1.GetComponent<RectTransform>().anchoredPosition = new Vector2(-112, -60);

            var b2 = UIStyleHelper.CreateButton(rt, "Throw", "Buang ke Laut", Tone.Crimson, () => ResolveWrapper(false), new Vector2(206, 54), Color.white, "ico_siren");
            b2.GetComponent<RectTransform>().anchoredPosition = new Vector2(112, -60);

            wrapperPanel.SetActive(false);
        }

        public void RefreshHUD()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;

            string locName = s.currentLocation == "dock" ? "Dermaga" : (GameDatabase.GetMap(s.currentLocation)?.name ?? s.currentLocation);
            int hour = Mathf.FloorToInt(GameConfig.DayStartHour + s.energyUsedToday * GameConfig.HoursPerEnergy);
            dayClockTxt.text = $"HARI {s.day}/{GameConfig.CampaignDays} · {hour:00}:00";
            locTxt.text = locName;

            int eco = EcoPopulationManager.CalculateEcoPercent(s);
            Tone ecoTone = eco >= 70 ? Tone.Emerald : eco >= 40 ? Tone.Amber : Tone.Crimson;
            ecoGauge.ringFill.fillAmount = eco / 100f;
            ecoGauge.ringFill.color = UIStyleHelper.ToneColor(ecoTone);
            ecoGauge.percentTxt.text = $"{eco}%";

            int maxStore = EconomyManager.GetMaxStorage(s);
            badgeMoney.value.text = $"Rp{s.money:N0}";
            badgeHold.value.text = $"{s.storage.Count}/{maxStore}";
            UIStyleHelper.SetBadgeTone(badgeHold, s.storage.Count >= maxStore ? Tone.Amber : Tone.Slate);

            bool ecolabel = EconomyManager.HasEcolabelBonus(s);
            badgeRep.value.text = ecolabel ? $"{s.reputation} EKO" : $"{s.reputation}";
            UIStyleHelper.SetBadgeTone(badgeRep, ecolabel ? Tone.Emerald : Tone.Amber);

            badgeSus.value.text = $"{s.suspicion}%";
            UIStyleHelper.SetBadgeTone(badgeSus, s.suspicion >= 60 ? Tone.Crimson : s.suspicion >= 30 ? Tone.Amber : Tone.Slate);

            // Orbs
            UpdateOrb(orbEnergyDock, s.energy, 10, s.energy <= 2 ? new Color(0.86f, 0.28f, 0.22f) : new Color(0.95f, 0.65f, 0.14f));
            UpdateOrb(orbEnergySea,  s.energy, 10, s.energy <= 2 ? new Color(0.86f, 0.28f, 0.22f) : new Color(0.95f, 0.65f, 0.14f));
            UpdateOrb(orbFuelDock,   s.fuel,   20, s.fuel <= 2   ? new Color(0.86f, 0.28f, 0.22f) : new Color(0.14f, 0.72f, 0.94f));
            UpdateOrb(orbFuelSea,    s.fuel,   20, s.fuel <= 2   ? new Color(0.86f, 0.28f, 0.22f) : new Color(0.14f, 0.72f, 0.94f));

            bool atDock = !s.IsAtSea;
            dockBar.SetActive(atDock);
            seaBar.SetActive(!atDock);

            if (atDock)
            {
                btnBlackMarket.gameObject.SetActive(s.story.blackMarketUnlocked);
                btnHarborHelper.gameObject.SetActive(s.money < GameConfig.HarborHelperThreshold && !s.harborHelperUsedToday);
                btnDisposeTrash.gameObject.SetActive(s.wrappersOnBoat > 0);
            }
            else
            {
                var map = s.GetMap(s.currentLocation);
                btnCollectTrash.gameObject.SetActive(map != null && map.trashCount > 0);
                bool canTrap = gm.CanUseTrapsHere;
                btnBubu.gameObject.SetActive(canTrap);
                trapInfoTxt.gameObject.SetActive(canTrap);
                trapInfoTimer = 0f;
                RefreshSeaPreviewCard(s, "");
            }
        }

        static void UpdateOrb(UIStyleHelper.OrbGauge orb, int val, int max, Color col)
        {
            if (orb == null) return;
            orb.liquid.fillAmount = Mathf.Clamp01(val / (float)Mathf.Max(1, max));
            orb.liquid.color = col;
            orb.value.text = $"{val}/{max}";
        }

        void RefreshSeaPreviewCard(GameState s, string habitatSpeciesId)
        {
            if (previewCard == null) return;
            if (s.equippedGearId != lastPreviewGearId)
            {
                lastPreviewGearId = s.equippedGearId;
                var gear = GameDatabase.GetGear(s.equippedGearId);
                previewGearTxt.text = gear != null ? gear.name.ToUpperInvariant() : "JORAN";
            }

            if (habitatSpeciesId == lastPreviewSpeciesId) return;
            lastPreviewSpeciesId = habitatSpeciesId;

            var sp = !string.IsNullOrEmpty(habitatSpeciesId) ? GameDatabase.GetSpecies(habitatSpeciesId) : null;
            if (sp != null)
            {
                previewFishImg.sprite = UIStyleHelper.GetThumbnail(sp.modelId, "ico_fish");
                previewNameTxt.text = sp.localName;
                bool banned = sp.isProtected || sp.isCitesRestricted;
                previewRuleTxt.text = banned ? "WAJIB LEPAS (LINDUNG)" : $"{sp.SizeRuleShort} >= {sp.minLegalSizeCm} cm";
                previewLegalDot.color = UIStyleHelper.ToneColor(banned ? Tone.Crimson : Tone.Emerald);
            }
            else
            {
                previewFishImg.sprite = UIStyleHelper.GetIcon("ico_compass");
                previewNameTxt.text = "Jelajahi Spot";
                previewRuleTxt.text = "Dekati gerombolan ikan";
                previewLegalDot.color = UIStyleHelper.ToneColor(Tone.Ocean);
            }
        }

        void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f) toastBox.SetActive(false);
            }

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;

            int step = CurrentTutorialStep(gm.State);
            if (step != tutorialStep)
            {
                tutorialStep = step;
                tutorialBox.SetActive(step >= 0);
                if (step >= 0) tutorialTxt.text = TutorialSteps[step];
            }

            if (gm.State.IsAtSea && seaBar.activeSelf)
            {
                var boatMover = FindAnyObjectByType<BoatMovementAndScouting>();
                RefreshSeaPreviewCard(gm.State, boatMover != null ? boatMover.GetNearestHabitatSpeciesId() : "");
                trapInfoTimer -= Time.deltaTime;
                if (trapInfoTimer <= 0f && btnBubu.gameObject.activeSelf)
                {
                    trapInfoTimer = 0.3f;
                    RefreshTrapInfo(gm, boatMover);
                }
            }

            // one focus per screen: bottom controls step aside for dialogues, modals, the fight and sorting
            bool overlayOpen = (modals != null && (modals.IsDialogueOpen || modals.IsPanelOpen))
                               || (MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen);
            bool fishingFocus = (gm.ActiveFishing != null && gm.ActiveFishing.IsActive) || catchPanel.activeSelf;
            if (dockBar != null) dockBar.SetActive(!gm.State.IsAtSea && !overlayOpen);
            if (seaControls != null) seaControls.SetActive(!overlayOpen && !fishingFocus);

            var bridge = WorldVisualBridge.Instance;
            bool atSea = gm.State.IsAtSea && bridge != null;
            DermagaLestari.World.ScreenFx.SetAlert01(atSea ? bridge.GetPatrolAlert01() : 0f);
            bool detected = atSea && bridge.IsPlayerDetectedByPatrol(false);
            if (detected && !patrolWasNear)
            {
                DermagaLestari.World.SfxLibrary.Play(DermagaLestari.World.SfxId.Siren);
                ShowToast("Kapal Patroli PSDKP mendekat! Pastikan alat & tangkapanmu legal.", ToastType.Warn);
            }
            patrolWasNear = detected;

            if (gm.ActiveFishing != null && gm.ActiveFishing.IsActive)
            {
                gm.ActiveFishing.Tick(Time.deltaTime);
                UpdateMinigameVisuals(gm.ActiveFishing);
                reelSfxTimer -= Time.deltaTime;
                if (reelSfxTimer <= 0f)
                {
                    reelSfxTimer = 0.55f;
                    DermagaLestari.World.SfxLibrary.Play(DermagaLestari.World.SfxId.Reel, 0.35f);
                }
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) FinishMinigame();
                if (Keyboard.current != null && (Keyboard.current.leftShiftKey.wasPressedThisFrame || Keyboard.current.rightShiftKey.wasPressedThisFrame)) EaseMinigameTension();
            }
            else if (minigamePanel != null && minigamePanel.activeSelf)
            {
                minigamePanel.SetActive(false);
            }
        }

        void OnCastClicked()
        {
            var gm = GameManager.Instance;
            bool patrolNear = WorldVisualBridge.Instance != null && WorldVisualBridge.Instance.IsPlayerDetectedByPatrol(gm.State.equippedGearId == "gear_bomb_potas_illegal");
            var boatMover = FindAnyObjectByType<BoatMovementAndScouting>();
            string habitatSpeciesId = boatMover != null ? boatMover.GetNearestHabitatSpeciesId() : "";
            if (gm.TryStartCast(patrolNear, habitatSpeciesId) && gm.ActiveFishing.IsActive)
            {
                minigamePanel.SetActive(true);
                string habitatLabel = string.IsNullOrEmpty(habitatSpeciesId) ? "" : $" · {GameDatabase.GetSpecies(habitatSpeciesId)?.localName}";
                mgPullHintTxt.text = DescribePullStyle(gm.ActiveFishing.CurrentPullStyle) + habitatLabel;
            }
        }

        void UpdateMinigameVisuals(FishingSession f)
        {
            const float trackW = 396f;
            mgGreenZone.anchoredPosition = new Vector2(f.GreenZoneStart * trackW, 0);
            mgGreenZone.sizeDelta = new Vector2(f.GreenZoneWidth * trackW, 0);
            mgSweetSpot.anchoredPosition = new Vector2(f.SweetSpotStart * trackW, 0);
            mgSweetSpot.sizeDelta = new Vector2(f.SweetSpotWidth * trackW, 0);
            mgPointer.anchoredPosition = new Vector2(f.PointerPos * trackW, 0);
            if (mgTensionFill != null)
            {
                mgTensionFill.fillAmount = f.Tension01;
                mgTensionFill.color = UIStyleHelper.ToneColor(f.Tension01 >= 0.72f ? Tone.Crimson : f.Tension01 >= 0.45f ? Tone.Amber : Tone.Emerald);
            }
        }

        void EaseMinigameTension()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveFishing == null || !gm.ActiveFishing.IsActive) return;
            gm.ActiveFishing.EaseTension();
            if (DermagaLestari.World.FishingRig.Active != null)
            {
                DermagaLestari.World.FishingRig.Active.LetLineOut(true);
                DermagaLestari.World.FishingRig.Active.HandPull();
            }
        }

        void FinishMinigame()
        {
            minigamePanel.SetActive(false);
            GameManager.Instance.ActiveFishing.FinishReelIn(out _);
        }

        void CutLineEarly()
        {
            minigamePanel.SetActive(false);
            GameManager.Instance.ActiveFishing.CutLineReleaseEarly(GameManager.Instance.State);
        }

        void OpenCatchSortPanel(FishItem fish)
        {
            if (catchPanel.activeSelf && pendingSortFish != null)
            {
                sortQueue.Enqueue(fish); // several fish from one bubu: sort them one by one
                return;
            }
            pendingSortFish = fish;
            if (sortingTable != null) sortingTable.ShowFishOnTable(fish);

            var spec = GameDatabase.GetSpecies(fish.speciesId);
            catchTitleTxt.text = fish.speciesName;
            catchSizeTxt.text = $"{fish.sizeCm} cm";
            catchThumbImg.sprite = UIStyleHelper.GetThumbnail(spec != null ? spec.modelId : "", "ico_fish");
            catchGradeStar.gameObject.SetActive(fish.isGradeA);

            bool legal = fish.status == FishLegalStatus.LegalSize, small = fish.status == FishLegalStatus.TooSmall;
            catchTagTxt.text = legal ? "LEGAL" : small ? "KECIL" : "DILINDUNGI";
            UIStyleHelper.SetPillTone(catchTagTxt, legal ? Tone.Emerald : small ? Tone.Amber : Tone.Crimson, true);

            int tpiVal = legal ? EconomyManager.GetLegalTpiPrice(GameManager.Instance.State, fish) : 0;
            catchPriceTxt.text = legal ? $"Rp{tpiVal:N0}" + (fish.isGradeA ? "  (Grade-A)" : "") : "Tidak dijual di TPI";

            string ruleLine = spec != null && spec.minLegalSizeCm > 0
                ? $"Batas {spec.SizeRuleShort}: >= {fish.minLegalSizeCm} cm"
                : "Status: Dilindungi / CITES II";
            catchInfoTxt.text = $"{ruleLine}\n\n{(spec != null ? spec.educationalFact : "")}";
            catchWarningTxt.text = !legal ? "Menyimpan ikan ini berisiko disita & didenda!" : "";
            catchPanel.SetActive(true);
        }

        void ResolveSort(bool keep)
        {
            catchPanel.SetActive(false);
            if (sortingTable != null) sortingTable.ClearTable();
            GameManager.Instance.ResolveCatchDecision(pendingSortFish, keep);
            pendingSortFish = null;
            if (sortQueue.Count > 0) OpenCatchSortPanel(sortQueue.Dequeue());
        }

        // ------------------------------------------------------------------ Bubu (trap)
        static Vector3 TrapDropPoint(Transform boat) => boat.position + boat.right * 2f;

        void RefreshTrapInfo(GameManager gm, BoatMovementAndScouting boat)
        {
            var s = gm.State;
            var dir = TrapLogic.CurrentDir(s.day, TrapLogic.MapId);
            var sb = new System.Text.StringBuilder();
            sb.Append("Arus ke ").Append(TrapLogic.CompassName(dir));
            sb.Append("\nBubu ").Append(s.traps.Count).Append('/').Append(gm.TrapCapacity);
            for (int i = 0; i < s.traps.Count; i++)
                sb.Append(i == 0 ? ": " : ", ").Append(Mathf.FloorToInt(TrapLogic.SoakHours(s, s.traps[i]))).Append(" jam");
            trapInfoTxt.text = sb.ToString();

            bool nearOwn = boat != null && gm.FindOwnTrapNear(boat.transform.position, TrapLogic.HaulReach) != null;
            if (bubuLblTxt != null) bubuLblTxt.text = nearOwn ? "Angkat" : "Pasang";
        }

        void OnBubuClicked()
        {
            var gm = GameManager.Instance;
            var boat = FindAnyObjectByType<BoatMovementAndScouting>();
            if (gm == null || boat == null) return;
            if (gm.ActiveFishing != null && gm.ActiveFishing.IsActive) return;

            var near = gm.FindOwnTrapNear(boat.transform.position, TrapLogic.HaulReach);
            if (near != null) { HaulTrap(near); return; }

            Vector3 drop = TrapDropPoint(boat.transform);
            if (!gm.State.trapTutorialSeen) { ShowTrapTutorial(drop); return; }
            AskPlaceTrap(drop);
        }

        void ShowTrapTutorial(Vector3 drop)
        {
            const string who = "Pak Haji Sabar";
            GameEvents.RaiseDialogue(new DialogueRequest
            {
                nodeId = "TUTORIAL_BUBU",
                lines = new[]
                {
                    new DialogueLine("sabar", who, "Bubu itu tanam lalu panen. Cari tanda ikan: gelembung yang naik ke permukaan. Gerombolannya ada di sekitar gelembung, bukan persis di bawahnya."),
                    new DialogueLine("sabar", who, "Lihat bintik plankton yang hanyut, itu arah arus. Bau umpan terbawa ke hilir, jadi pasang bubu di HULU gerombolan, kira-kira 5 sampai 15 meter."),
                    new DialogueLine("sabar", who, "Pasang di pasir atau lamun, jangan di atas karang. Rendam sekitar 8 jam, boleh ditinggal semalam, tapi jangan lebih dari sehari. Pelampung wajib diberi tanda nama pemilik."),
                    new DialogueLine("sabar", who, "Celah pelolosan membuat ikan kecil keluar sendiri. Lobster dan rajungan yang bertelur atau di bawah ukuran minimum legal tetap wajib dilepas.")
                },
                onComplete = () =>
                {
                    var st = GameManager.Instance.State;
                    st.trapTutorialSeen = true;
                    SaveManager.Save(st);
                    AskPlaceTrap(drop);
                }
            });
        }

        void AskPlaceTrap(Vector3 drop)
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            if (s.traps.Count >= gm.TrapCapacity)
            {
                ShowToast(gm.TrapCapacity == 0 ? "Semua bubu hilang. Beli lagi di Toko Pancing." : "Semua bubu sudah terpasang. Dekati pelampungmu untuk mengangkat.", ToastType.Warn);
                return;
            }
            bool onCoral, nearCoral;
            TrapLogic.ClassifySeabed(new Vector2(drop.x, drop.z), out onCoral, out nearCoral);
            string seabed = onCoral ? "<color=#F87171>KARANG HIDUP (bubu akan merusaknya)</color>"
                : nearCoral ? "<color=#FACC15>pasir dekat karang (tali bisa tersangkut)</color>"
                : "<color=#34D399>pasir / lamun (aman)</color>";
            string bait = s.activeBaitId == "cons_bait_udang" ? "udang (menarik kerapu, lobster)"
                : s.activeBaitId == "cons_bait_cumi" ? "potongan cumi (menarik kakap, rajungan)" : "tanpa umpan (hasil kecil)";
            string text = $"Arus mengalir ke {TrapLogic.CompassName(TrapLogic.CurrentDir(s.day, TrapLogic.MapId))}.\n" +
                          $"Dasar laut: {seabed}.\nUmpan: {bait}.\nBubu terpasang {s.traps.Count}/{gm.TrapCapacity}.";
            bool patrolNear = WorldVisualBridge.Instance != null && WorldVisualBridge.Instance.IsPlayerDetectedByPatrol(false);
            GameEvents.RaiseDialogue(new DialogueRequest
            {
                nodeId = "BUBU_PASANG",
                lines = new[] { new DialogueLine("", "Pasang Bubu", text) },
                choices = new[]
                {
                    new DialogueChoice($"Pasang + pelampung bertanda nama (Rp{TrapLogic.TagCost:N0})", () => gm.TryPlaceTrap(drop, true, patrolNear)),
                    new DialogueChoice("Pasang tanpa tanda (bisa disita)", () => gm.TryPlaceTrap(drop, false, patrolNear)),
                    new DialogueChoice("Batal", null)
                }
            });
        }

        void HaulTrap(TrapState t)
        {
            var gm = GameManager.Instance;
            bool snagged;
            if (!gm.BeginTrapHaul(t, out snagged) || !snagged) return;
            GameEvents.RaiseDialogue(new DialogueRequest
            {
                nodeId = "BUBU_TERSANGKUT",
                lines = new[] { new DialogueLine("", "Tali Tersangkut", "Tali bubu tersangkut di karang! Goyang pelan butuh waktu dan tenaga. Tarik paksa lebih cepat, tetapi bisa mematahkan karang atau memutus tali sehingga bubu hilang.") },
                choices = new[]
                {
                    new DialogueChoice("Goyang pelan (+1 Energi, aman)", () => gm.FinishTrapHaul(t, TrapHaulMode.GentleShake)),
                    new DialogueChoice("Tarik paksa (cepat, berisiko)", () => gm.FinishTrapHaul(t, TrapHaulMode.ForcePull))
                }
            });
        }

        void ToggleBait()
        {
            var s = GameManager.Instance.State;
            if (string.IsNullOrEmpty(s.activeBaitId))
            {
                if (s.currentLocation == "coral_reef" && s.baitUdangPacks > 0) s.activeBaitId = "cons_bait_udang";
                else if (s.currentLocation == "open_sea" && s.baitCumiPacks > 0) s.activeBaitId = "cons_bait_cumi";
                else if (s.baitUdangPacks > 0) s.activeBaitId = "cons_bait_udang";
                else if (s.baitCumiPacks > 0) s.activeBaitId = "cons_bait_cumi";
                else { ShowToast("Tidak ada umpan di tas! Beli di Toko Pancing.", ToastType.Warn); return; }
                ShowToast($"Umpan aktif: {GameDatabase.GetShopItem(s.activeBaitId)?.name}", ToastType.Info);
            }
            else
            {
                s.activeBaitId = "";
                ShowToast("Umpan dinonaktifkan.", ToastType.Info);
            }
            RefreshHUD();
        }

        void EatMealAtSea()
        {
            var gm = GameManager.Instance;
            if (gm.State.bekalKertasPacks > 0) gm.UseMealPack(true);
            else if (gm.State.nasiBungkusPacks > 0) { if (gm.UseMealPack(false)) wrapperPanel.SetActive(true); }
            else ShowToast("Tidak membawa bekal! Beli di Toko Pancing.", ToastType.Warn);
        }

        void ResolveWrapper(bool storeOnBoat)
        {
            wrapperPanel.SetActive(false);
            bool patrolNear = WorldVisualBridge.Instance != null && WorldVisualBridge.Instance.IsPlayerDetectedByPatrol(false);
            GameManager.Instance.ResolveWrapperChoice(storeOnBoat, patrolNear);
        }

        void ShowToast(string msg, ToastType type)
        {
            toastTxt.text = msg;
            Color c = type == ToastType.Danger ? UIStyleHelper.ToneDark(Tone.Crimson)
                : type == ToastType.Success ? UIStyleHelper.ToneDark(Tone.Emerald)
                : type == ToastType.Warn ? UIStyleHelper.ToneDark(Tone.Amber)
                : UIStyleHelper.NavyCard;
            c.a = 0.96f;
            toastBox.GetComponent<Image>().color = c;
            toastBox.SetActive(true);
            toastTimer = 4f;
        }

        static string DescribePullStyle(PullStyle p) => p switch
        {
            PullStyle.Steady => "Stabil (Ikan Karang)",
            PullStyle.Darting => "Gesit menyentak (Pelagis)",
            PullStyle.HeavyBottom => "Menahan dasar (Kakap/Kerapu)",
            PullStyle.ThrashingGiant => "Tarikan raksasa (Tuna/GT)",
            PullStyle.SlowSteadyProtected => "Berat konstan (Awas Satwa Dilindungi!)",
            _ => "Normal"
        };

        public static void LoadUnityScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }
}
