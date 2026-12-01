// Maritime Wooden HUD: top-left Eco ring & day clock, top-right badges (with hover labels), bottom orbs (energy & fuel),
// dock tile bar with fixed slots, sea action row around the CAST wheel, nearby-fish board, the two fishing minigames,
// the 3D measuring step and the catch card (the player decides legality with the rule book, the card does not tell).
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        bool patrolWasNear;
        float reelSfxTimer;
        int fightEndFrame = -10;

        // Sea nearby-fish board
        GameObject previewCard;
        Image previewFishImg;
        TextMeshProUGUI previewNameTxt;
        string lastPreviewSpeciesId = "__init__";

        TutorialGuide guide;

        Button btnHarborHelper, btnDisposeTrash, btnCollectTrash, btnCast, btnBubu;
        RectTransform dockWoodRt;
        GameObject seaControls;
        TextMeshProUGUI bubuLblTxt, trapInfoTxt, baitCountTxt;
        float trapInfoTimer;
        readonly Queue<FishItem> sortQueue = new Queue<FishItem>();

        // Minigame UI
        GameObject minigamePanel, mgTrackRoot, mgTimingRoot;
        TextMeshProUGUI mgTitleTxt, mgHintTxt;
        RectTransform mgFish, mgNeedle;
        Image mgArc, mgProgress, mgYellowArc, mgGreenArc, mgCenterFish;
        Image[] mgPips = new Image[FishingSession.TimingRounds];
        bool reelHeld;
        const float RingD = 236f, RingSpan = 300f, DialD = 320f;
        const float BobberW = 150f, BobberH = 190f, BobberPad = 14f; // Hentak water column
        RectTransform mgLine;

        /// <summary>A round sprite of diameter d centred in parent; filled images fill clockwise from 12 o'clock.</summary>
        static Image RingImage(RectTransform parent, string name, Sprite sp, Color col, float d, bool filled)
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sp;
            img.color = col;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.sizeDelta = new Vector2(d, d);
            if (filled)
            {
                img.type = Image.Type.Filled;
                img.fillMethod = Image.FillMethod.Radial360;
                img.fillOrigin = (int)Image.Origin360.Top;
                img.fillClockwise = true;
            }
            return img;
        }

        /// <summary>Arc from clockwise angle a0 (degrees from 12 o'clock) spanning span degrees.</summary>
        static void SetArc(Image img, float a0, float span)
        {
            img.fillAmount = Mathf.Clamp01(span / 360f);
            img.rectTransform.localEulerAngles = new Vector3(0f, 0f, -a0);
        }

        // Measuring step
        GameObject measurePanel;
        RawImage measureImg;
        RectTransform tapeRoot, tapeBar, tapeHandle, tapeTicks;
        TextMeshProUGUI measureReadTxt, measureTitleTxt;
        float handleX, snoutX, pxPerCm;
        int measuredCm, measureOpenFrame;
        FishItem measuringFish;

        // Catch card
        GameObject catchPanel;
        Image catchThumbImg, catchGradeStar;
        TextMeshProUGUI catchTitleTxt, catchSizeTxt;
        FishItem pendingSortFish;
        /// <summary>The fish on the catch card right now (null when no card is open); the tutorial reads it.</summary>
        public FishItem SortingFish => pendingSortFish;

        GameObject wrapperPanel;
        float toastTimer;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildUI();
            guide = gameObject.AddComponent<TutorialGuide>();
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

            // ================================================================== Top-Left: Eco ring + day plaque
            ecoGauge = UIStyleHelper.CreateRadialGauge(hudCanvas.transform, "EcoRadialGauge", 76f);
            ecoGauge.root.anchorMin = ecoGauge.root.anchorMax = new Vector2(0f, 1f);
            ecoGauge.root.pivot = new Vector2(0f, 1f);
            ecoGauge.root.anchoredPosition = new Vector2(18f, -14f);
            UIStyleHelper.AddTooltip(ecoGauge.ringFill.gameObject, "Kesehatan ekosistem laut (ECO)");

            var dayPlaque = UIStyleHelper.CreatePanel(hudCanvas.transform, "DayPlaque", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(102f, -18f), new Vector2(290f, 66f));
            dayPlaque.pivot = new Vector2(0f, 1f);
            UIStyleHelper.ApplySprite(dayPlaque.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            dayPlaque.GetComponent<Image>().raycastTarget = false;

            // text keeps clear of the plaque's bolts (tester 2026-11-30)
            dayClockTxt = UIStyleHelper.CreateText(dayPlaque, "DayClock", "HARI 1/7  -  06:00", 16, Color.white, TextAnchor.LowerLeft, FontStyle.Bold);
            dayClockTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 32f);
            dayClockTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -8f);
            dayClockTxt.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.Outline(dayClockTxt, 0.20f, UIStyleHelper.InkDark);

            locTxt = UIStyleHelper.CreateText(dayPlaque, "Loc", "Dermaga", 14, UIStyleHelper.GoldBrass, TextAnchor.UpperLeft, FontStyle.Bold);
            locTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 8f);
            locTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -36f);
            UIStyleHelper.Outline(locTxt, 0.16f, UIStyleHelper.InkDark);
            locTxt.textWrappingMode = TextWrappingModes.NoWrap; locTxt.enableAutoSizing = true; locTxt.fontSizeMin = UIStyleHelper.CaptionSize; locTxt.fontSizeMax = UIStyleHelper.CaptionSize;

            // ================================================================== Top-Right: badges (hover = what they mean) + book/pause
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
            UIStyleHelper.AddTooltip(badgeMoney.root.gameObject, "Uang");
            UIStyleHelper.AddTooltip(badgeHold.root.gameObject, "Isi palka: ikan disimpan / kapasitas");
            UIStyleHelper.AddTooltip(badgeRep.root.gameObject, "Reputasi nelayan (0-100)");
            UIStyleHelper.AddTooltip(badgeSus.root.gameObject, "Kecurigaan patroli PSDKP");
            var bBook = UIStyleHelper.CreateCircleButton(topRight, "BtnTopBook", "ico_book", Tone.Ocean, () => modals.OpenReference(), 44f, true);
            UIStyleHelper.AddTooltip(bBook.gameObject, "Buku Saku Hukum & Fishdex");
            var bPause = UIStyleHelper.CreateCircleButton(topRight, "BtnTopPause", "ico_settings", Tone.Slate, () =>
            {
                if (MainMenuAndPauseUI.Instance != null) MainMenuAndPauseUI.Instance.TogglePause(true);
            }, 44f, true);
            UIStyleHelper.AddTooltip(bPause.gameObject, "Jeda & Pengaturan (ESC)");

            // ================================================================== Toast (lower, clear of the badges) & tutorial board
            var tRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "ToastBanner", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -116f), new Vector2(720f, 46f));
            UIStyleHelper.ApplySprite(tRt.GetComponent<Image>(), UIStyleHelper.PillSprite);
            tRt.GetComponent<Image>().raycastTarget = false;
            toastTxt = UIStyleHelper.CreateText(tRt, "ToastText", "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastTxt.rectTransform.offsetMin = new Vector2(34, 4);
            toastTxt.rectTransform.offsetMax = new Vector2(-34, -4);
            toastTxt.enableAutoSizing = true; toastTxt.fontSizeMin = UIStyleHelper.MinFontFit; toastTxt.fontSizeMax = 15;
            UIStyleHelper.Outline(toastTxt, 0.18f, UIStyleHelper.InkDark);
            toastBox = tRt.gameObject;
            toastBox.SetActive(false);

            var hRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "TutorialHint", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -110f), new Vector2(440f, 112f));
            hRt.pivot = new Vector2(0f, 1f);
            UIStyleHelper.StyleBoard(hRt); // solid board, no hollow centre (tester 2026-11-30)
            hRt.GetComponent<Image>().raycastTarget = false;
            // (user 2026-12-01: margins too small and too much text) 24 px padding, caption + one short body sentence
            var tutCap = UIStyleHelper.CreateCaptionText(hRt, "Cap", "Panduan hari pertama", TextAnchor.UpperLeft, UIStyleHelper.GoldBrass);
            tutCap.rectTransform.anchorMin = new Vector2(0f, 1f); tutCap.rectTransform.anchorMax = new Vector2(1f, 1f);
            tutCap.rectTransform.pivot = new Vector2(0.5f, 1f);
            tutCap.rectTransform.offsetMin = new Vector2(24f, -48f);
            tutCap.rectTransform.offsetMax = new Vector2(-150f, -22f);
            tutCap.alignment = TextAlignmentOptions.MidlineLeft;
            tutorialTxt = UIStyleHelper.CreateBodyText(hRt, "Hint", "", TextAnchor.UpperLeft, UIStyleHelper.TextBody);
            tutorialTxt.rectTransform.offsetMin = new Vector2(24f, 18f);
            tutorialTxt.rectTransform.offsetMax = new Vector2(-24f, -54f);
            tutorialTxt.enableAutoSizing = true; tutorialTxt.fontSizeMin = UIStyleHelper.CaptionSize; tutorialTxt.fontSizeMax = UIStyleHelper.BodySize;
            var skip = UIStyleHelper.CreateButton(hRt, "BtnSkipTutorial", "Lewati", Tone.Slate, () =>
            {
                var st = GameManager.Instance.State;
                if (!st.story.storyFlags.Contains(TutorialGuide.DoneFlag)) st.story.storyFlags.Add(TutorialGuide.DoneFlag);
                SaveManager.Save(st);
            }, new Vector2(112f, 34f), Color.white);
            var sk = (RectTransform)skip.transform;
            sk.anchorMin = sk.anchorMax = new Vector2(1f, 1f); // top row, beside the caption: the body gets the full width
            sk.pivot = new Vector2(1f, 1f);
            sk.anchoredPosition = new Vector2(-24f, -20f);
            tutorialBox = hRt.gameObject;
            tutorialBox.SetActive(false);

            BuildDockBar();
            BuildSeaBar();
            BuildMinigamePanel();
            BuildMeasurePanel();
            BuildCatchSortPanel();
            BuildWrapperChoicePanel();
        }

        // ================================================================== Dock bar: fixed slots (buttons never jump around)
        void BuildDockBar()
        {
            var dockRoot = UIStyleHelper.CreatePanel(hudCanvas.transform, "DockBar", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(1150f, 94f));
            dockRoot.GetComponent<Image>().raycastTarget = false;
            dockBar = dockRoot.gameObject;

            var dockWood = UIStyleHelper.CreatePanel(dockRoot, "WoodFrame", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 80f));
            UIStyleHelper.ApplySprite(dockWood.GetComponent<Image>(), UIStyleHelper.BarSprite);
            var dockHl = UIStyleHelper.AddHorizontalLayout(dockWood.gameObject, 7, 10);
            dockHl.padding = new RectOffset(40, 40, 8, 8); // clear of the bar's end bolts
            dockHl.childAlignment = TextAnchor.MiddleCenter;
            dockHl.childForceExpandWidth = false;

            // fewer, merged buttons (tester 2026-12-01: the dock bar was too busy). Kerja / Sampah only show when usable
            // and sit at the right end, so the core buttons never move.
            var tile = new Vector2(88f, 62f);
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnSell", "ico_coin", "Jual", Tone.Emerald, OpenSellPicker, tile);
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnShop", "ico_shop", "Toko", Tone.Ocean, () => modals.OpenShop(), tile);
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnRest", "ico_inn", "Istirahat", Tone.Amber, OpenRestPicker, tile);
            btnHarborHelper = UIStyleHelper.CreateIconTileButton(dockWood, "BtnHelper", "ico_work", "Kerja", Tone.Amber, () => modals.OpenHarborHelper(), tile);
            btnDisposeTrash = UIStyleHelper.CreateIconTileButton(dockWood, "BtnTrash", "ico_trash", "Sampah", Tone.Emerald, () => EcoPopulationManager.DisposeWrappersAtDock(GameManager.Instance.State), tile);
            UIStyleHelper.CreateButton(dockWood, "BtnDepart", "MELAUT", Tone.Emerald, () => modals.OpenMapSelect(), new Vector2(150f, 60f), Color.white, "ico_sail");
            dockWoodRt = dockWood;

            orbEnergyDock = UIStyleHelper.CreateOrbGauge(dockRoot, "OrbEnergy", "ico_energy", new Color(0.95f, 0.65f, 0.14f), 90f, "ENERGI");
            orbEnergyDock.root.anchorMin = orbEnergyDock.root.anchorMax = new Vector2(0.5f, 0.5f);
            orbFuelDock = UIStyleHelper.CreateOrbGauge(dockRoot, "OrbFuel", "ico_fuel", new Color(0.14f, 0.70f, 0.94f), 90f, "BBM");
            orbFuelDock.root.anchorMin = orbFuelDock.root.anchorMax = new Vector2(0.5f, 0.5f);
        }

        // ================================================================== Sea bar: [Tunggu][Bekal][Umpan] (CAST) [Pulang][Bubu][Sampah]
        void BuildSeaBar()
        {
            var seaRoot = UIStyleHelper.CreatePanel(hudCanvas.transform, "SeaBar", Color.clear,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 195f));
            seaRoot.pivot = new Vector2(0.5f, 0f);
            seaRoot.GetComponent<Image>().raycastTarget = false;
            seaBar = seaRoot.gameObject;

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

            // one horizontal row centred on the CAST wheel; every button sits on the same centre line
            var group = UIStyleHelper.CreatePanel(seaRoot, "SeaCenterControls", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(720f, 128f));
            group.pivot = new Vector2(0.5f, 0f);
            group.GetComponent<Image>().raycastTarget = false;
            seaControls = group.gameObject;

            const float castD = 118f, gap = 8f;
            var tile = new Vector2(74f, 62f);

            var left = MakeRow(group, "LeftTools", new Vector2(1f, 0.5f), new Vector2(-castD * 0.5f - gap, 0f), TextAnchor.MiddleRight);
            var btnWait = UIStyleHelper.CreateIconTileButton(left, "BtnWaitSea", "ico_clock", "Tunggu", Tone.Slate, OpenWaitPicker, tile);
            var btnMeal = UIStyleHelper.CreateIconTileButton(left, "BtnMeal", "ico_meal", "Bekal", Tone.Amber, OpenMealPicker, tile);
            var btnBait = UIStyleHelper.CreateIconTileButton(left, "BtnBait", "ico_bait", "Umpan", Tone.Ocean, OpenBaitPicker, tile);
            baitCountTxt = AddCornerCount(btnBait.transform);
            btnWait.transform.SetAsFirstSibling();

            // CAST wheel: flat circle, icon and label centred inside (no arc, no white line)
            var castGo = new GameObject("BtnCast");
            castGo.transform.SetParent(group, false);
            var castRt = castGo.AddComponent<RectTransform>();
            castRt.anchorMin = castRt.anchorMax = new Vector2(0.5f, 0.5f);
            castRt.sizeDelta = new Vector2(castD, castD);
            castRt.anchoredPosition = Vector2.zero;
            var castImg = castGo.AddComponent<Image>();
            UIStyleHelper.ApplySprite(castImg, UIStyleHelper.CastCircleSprite, Image.Type.Simple);
            castGo.AddComponent<PressBounce>();
            btnCast = castGo.AddComponent<Button>();
            btnCast.targetGraphic = castImg;
            btnCast.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); OnCastClicked(); });
            var castIco = UIStyleHelper.CreateIcon(castRt, "Ico", "ico_rod", 40f, Color.white);
            castIco.rectTransform.anchorMin = castIco.rectTransform.anchorMax = new Vector2(0.5f, 0.58f);
            var castLbl = UIStyleHelper.CreateText(castRt, "Lbl", "CAST", 18, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            castLbl.rectTransform.anchorMin = new Vector2(0.15f, 0.18f);
            castLbl.rectTransform.anchorMax = new Vector2(0.85f, 0.40f);
            castLbl.rectTransform.offsetMin = castLbl.rectTransform.offsetMax = Vector2.zero;
            UIStyleHelper.Outline(castLbl, 0.24f, UIStyleHelper.InkDark);
            UIStyleHelper.AddTooltip(castGo, "Lempar pancing (SPASI)");

            var right = MakeRow(group, "RightTools", new Vector2(0f, 0.5f), new Vector2(castD * 0.5f + gap, 0f), TextAnchor.MiddleLeft);
            UIStyleHelper.CreateIconTileButton(right, "BtnReturn", "ico_anchor", "Pulang", Tone.Slate,
                () => GameManager.Instance.ReturnToDock(LoadUnityScene), tile);
            btnBubu = UIStyleHelper.CreateIconTileButton(right, "BtnBubu", "ico_bubu", "Bubu", Tone.Amber, OnBubuClicked, tile);
            bubuLblTxt = btnBubu.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>();
            btnCollectTrash = UIStyleHelper.CreateIconTileButton(right, "BtnClean", "ico_trash", "Sampah", Tone.Emerald,
                () => EcoPopulationManager.CollectOceanTrash(GameManager.Instance.State, GameManager.Instance.State.currentLocation), tile);

            trapInfoTxt = UIStyleHelper.CreateText(btnBubu.transform, "TrapInfo", "", 13, Color.white, TextAnchor.LowerCenter, FontStyle.Bold);
            trapInfoTxt.rectTransform.anchorMin = trapInfoTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            trapInfoTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            trapInfoTxt.rectTransform.sizeDelta = new Vector2(230f, 52f);
            trapInfoTxt.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            trapInfoTxt.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.Outline(trapInfoTxt, 0.22f, UIStyleHelper.InkDark);
            trapInfoTxt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            // Bottom-right: solid board with the fish swimming nearby (no hollow well, no label of our hook, no dot)
            var pCard = UIStyleHelper.CreatePanel(seaRoot, "SeaHabitatCard", Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 18f), new Vector2(210f, 150f));
            pCard.pivot = new Vector2(1f, 0f);
            UIStyleHelper.StyleBoard(pCard);
            pCard.GetComponent<Image>().raycastTarget = false;
            previewCard = pCard.gameObject;

            previewFishImg = UIStyleHelper.CreateThumbnailImage(pCard, "Thumb", "Fish_Kembung", "ico_fish", 86f);
            previewFishImg.rectTransform.anchorMin = previewFishImg.rectTransform.anchorMax = new Vector2(0.5f, 0.60f);
            previewFishImg.rectTransform.sizeDelta = new Vector2(140f, 74f);

            previewNameTxt = UIStyleHelper.CreateText(pCard, "SpName", "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyleHelper.SetRole(previewNameTxt, UIStyleHelper.TextRole.H3);
            previewNameTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            previewNameTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            previewNameTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            previewNameTxt.rectTransform.offsetMin = new Vector2(18f, 22f); // "Cari gerombolan ikan" fits at full size
            previewNameTxt.rectTransform.offsetMax = new Vector2(-18f, 50f);
            previewNameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            previewNameTxt.enableAutoSizing = true; previewNameTxt.fontSizeMin = UIStyleHelper.MinFontFit; previewNameTxt.fontSizeMax = 15;
            UIStyleHelper.Outline(previewNameTxt, 0.16f, UIStyleHelper.InkDark);
        }

        static RectTransform MakeRow(RectTransform parent, string name, Vector2 pivot, Vector2 pos, TextAnchor align)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(260f, 70f);
            var hl = UIStyleHelper.AddHorizontalLayout(rt.gameObject, 8, 0);
            hl.childAlignment = align;
            return rt;
        }

        static TextMeshProUGUI AddCornerCount(Transform tileBtn)
        {
            var dot = UIStyleHelper.CreatePanel(tileBtn, "Count", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(30f, 22f));
            UIStyleHelper.ApplySprite(dot.GetComponent<Image>(), UIStyleHelper.PillSprite);
            dot.GetComponent<Image>().raycastTarget = false;
            var t = UIStyleHelper.CreateText(dot, "N", "0", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        // ================================================================== Minigame panel (two kinds)
        void BuildMinigamePanel()
        {
            // Left-docked so the 3D boat, bending rod and the fish stay visible in the centre
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "MinigamePanel", UIStyleHelper.NavyCard,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(270f, -30f), new Vector2(470f, 510f));
            UIStyleHelper.StyleCard(rt);
            var strip = UIStyleHelper.AddHeaderStrip(rt, 56f);
            minigamePanel = rt.gameObject;

            mgTitleTxt = UIStyleHelper.CreateHeaderText(strip, "Title", "TARIK IKAN");
            mgTitleTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 2f);
            mgTitleTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -2f);

            mgHintTxt = UIStyleHelper.CreateText(rt, "Hint", "", 15, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter, FontStyle.Bold);
            mgHintTxt.rectTransform.anchorMin = new Vector2(0f, 1f); mgHintTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            mgHintTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            mgHintTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.CardPad - 8f, -134f);
            mgHintTxt.rectTransform.offsetMax = new Vector2(-(UIStyleHelper.CardPad - 8f), -72f);
            mgHintTxt.enableAutoSizing = true; mgHintTxt.fontSizeMin = UIStyleHelper.MinFontFit; mgHintTxt.fontSizeMax = 15;

            // ---- Tahan: a reel ring (not a Stardew bar; user 2026-12-01). The fish swims round the ring, holding turns the
            //      green catch arc clockwise, letting go lets it slip back. Inner gold ring = progress, centre = the fish.
            mgTrackRoot = new GameObject("ReelRing").AddComponent<RectTransform>().gameObject;
            var trRoot = (RectTransform)mgTrackRoot.transform;
            trRoot.SetParent(rt, false);
            trRoot.anchorMin = trRoot.anchorMax = new Vector2(0.5f, 0.5f);
            trRoot.anchoredPosition = new Vector2(0f, -22f);
            trRoot.sizeDelta = new Vector2(RingD, RingD);
            RingImage(trRoot, "Ring", UIStyleHelper.LoadUISprite("UI/ui_reel_ring"), Color.white, RingD, false);
            var track = RingImage(trRoot, "Track", UIStyleHelper.LoadUISprite("UI/ui_ring_band"), new Color(0.20f, 0.30f, 0.42f, 1f), RingD, true);
            track.fillAmount = RingSpan / 360f;
            track.rectTransform.localEulerAngles = new Vector3(0f, 0f, RingSpan * 0.5f);
            mgArc = RingImage(trRoot, "CatchArc", UIStyleHelper.LoadUISprite("UI/ui_ring_band"), new Color(0.30f, 0.86f, 0.50f, 1f), RingD, true);
            mgProgress = RingImage(trRoot, "Progress", UIStyleHelper.LoadUISprite("UI/ui_ring_band"), UIStyleHelper.GoldBrass, RingD * 0.62f, true);
            mgCenterFish = UIStyleHelper.CreateThumbnailImage(trRoot, "CenterFish", "Fish_Kembung", "ico_fish", RingD * 0.30f);
            mgCenterFish.rectTransform.anchorMin = mgCenterFish.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var fishDot = UIStyleHelper.CreatePanel(trRoot, "FishMarker", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            UIStyleHelper.ApplySprite(fishDot.GetComponent<Image>(), UIStyleHelper.CircleWoodSprite, Image.Type.Simple);
            fishDot.GetComponent<Image>().raycastTarget = false;
            var fishIco = UIStyleHelper.CreateIcon(fishDot, "Ico", "ico_fish", 26f, UIStyleHelper.InkDark);
            fishIco.rectTransform.anchorMin = fishIco.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            mgFish = fishDot;

            // ---- Hentak (pancing ulur): a column of water with a float that the fish pulls up and down. Strike when the
            // float is inside the yellow band, best in the green one (user 2026-12-01: the half-round needle dial looked
            // like a car speedometer, "ini mancing, kenapa kayak game balap").
            mgTimingRoot = new GameObject("Bobber").AddComponent<RectTransform>().gameObject;
            var tmRoot = (RectTransform)mgTimingRoot.transform;
            tmRoot.SetParent(rt, false);
            tmRoot.anchorMin = tmRoot.anchorMax = new Vector2(0.5f, 0.5f);
            tmRoot.anchoredPosition = new Vector2(0f, 16f);
            tmRoot.sizeDelta = new Vector2(BobberW, BobberH);
            var water = UIStyleHelper.CreatePanel(tmRoot, "Water", new Color(0.07f, 0.30f, 0.42f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIStyleHelper.ApplySprite(water.GetComponent<Image>(), UIStyleHelper.PillSprite);
            water.GetComponent<Image>().raycastTarget = false;
            var deep = UIStyleHelper.CreateShade(tmRoot, "Deep", new Color(0.02f, 0.10f, 0.18f, 0.85f), new Color(0.02f, 0.10f, 0.18f, 0f), false);
            deep.anchorMax = new Vector2(1f, 0.7f);
            var surf = UIStyleHelper.CreatePanel(tmRoot, "Surface", new Color(0.62f, 0.86f, 0.92f, 1f), new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 6f));
            surf.pivot = new Vector2(0.5f, 1f); surf.anchoredPosition = new Vector2(0f, -BobberPad + 3f);
            surf.GetComponent<Image>().raycastTarget = false;
            mgYellowArc = UIStyleHelper.CreatePanel(tmRoot, "Yellow", new Color(0.98f, 0.80f, 0.18f, 0.80f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(-16f, 10f)).GetComponent<Image>();
            mgGreenArc = UIStyleHelper.CreatePanel(tmRoot, "Green", new Color(0.24f, 0.82f, 0.46f, 0.95f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(-16f, 10f)).GetComponent<Image>();
            mgYellowArc.raycastTarget = mgGreenArc.raycastTarget = false;
            var line = UIStyleHelper.CreatePanel(tmRoot, "Line", new Color(0.95f, 0.92f, 0.82f, 0.85f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(2f, 10f));
            line.pivot = new Vector2(0.5f, 1f); line.anchoredPosition = new Vector2(0f, 12f); // from the hand above the water
            line.GetComponent<Image>().raycastTarget = false;
            mgLine = line;
            var bob = UIStyleHelper.CreateThumbnailImage(tmRoot, "Float", "Gear_Bobber", "ico_hook", 60f);
            mgNeedle = bob.rectTransform;
            mgNeedle.anchorMin = mgNeedle.anchorMax = new Vector2(0.5f, 0.5f);

            var pips = new GameObject("Pips").AddComponent<RectTransform>();
            pips.SetParent(tmRoot, false);
            pips.anchorMin = pips.anchorMax = new Vector2(0.5f, 0.5f);
            pips.anchoredPosition = new Vector2(0f, -BobberH * 0.5f - 26f);
            pips.sizeDelta = new Vector2(200f, 40f);
            UIStyleHelper.AddHorizontalLayout(pips.gameObject, 18, 0);
            for (int i = 0; i < mgPips.Length; i++)
            {
                var p = UIStyleHelper.CreatePanel(pips, "Pip" + i, Color.white, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(34f, 34f));
                var img = p.GetComponent<Image>();
                UIStyleHelper.ApplySprite(img, UIStyleHelper.CircleSprite, Image.Type.Simple);
                mgPips[i] = img;
            }

            // ---- Buttons: TARIK (hold or press) and POTONG TALI
            var btnReel = UIStyleHelper.CreateButton(rt, "BtnReel", "TARIK (SPASI)", Tone.Emerald, OnReelPressed, new Vector2(196, 48), Color.white, "ico_rod");
            var rr = (RectTransform)btnReel.transform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0f);
            rr.anchoredPosition = new Vector2(-94f, 58f);
            var et = btnReel.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => reelHeld = true);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => reelHeld = false);
            et.triggers.Add(down); et.triggers.Add(up);

            var btnCut = UIStyleHelper.CreateButton(rt, "BtnCut", "POTONG TALI", Tone.Crimson, CutLineEarly, new Vector2(160, 48), Color.white, "ico_close");
            var cr = (RectTransform)btnCut.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(112f, 58f);

            minigamePanel.SetActive(false);
        }

        // ================================================================== Measuring step (3D fish + tape measure)
        void BuildMeasurePanel()
        {
            var mc = UIStyleHelper.CreateModalCard(hudCanvas.transform, "MeasurePanel", new Vector2(960f, 590f), "Ukur Ikan", null, false, 64f, "ico_ruler");
            mc.backdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.45f);
            measurePanel = mc.backdrop.gameObject;
            measureTitleTxt = mc.title;

            var hint = UIStyleHelper.CreateBodyText(mc.body, "Hint", "Klik atau seret pita kuning sampai ujung ekor. Tunggu ikan diam, lalu klik CATAT UKURAN.", TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0f, 1f); hint.rectTransform.anchorMax = new Vector2(1f, 1f);
            hint.rectTransform.pivot = new Vector2(0.5f, 1f);
            hint.rectTransform.sizeDelta = new Vector2(0f, 44f);
            hint.rectTransform.anchoredPosition = Vector2.zero;

            float w = 860f, h = w * MeasureStage.TexH / MeasureStage.TexW;
            var imgGo = new GameObject("Board");
            imgGo.transform.SetParent(mc.body, false);
            measureImg = imgGo.AddComponent<RawImage>();
            var irt = measureImg.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(w, h);
            irt.anchoredPosition = new Vector2(0f, 18f); // clear of the hint above and the button below
            var drag = imgGo.AddComponent<MeasureDrag>();
            drag.onMove = SetHandleLocalX;

            tapeRoot = new GameObject("Tape").AddComponent<RectTransform>();
            tapeRoot.SetParent(irt, false);
            tapeRoot.anchorMin = new Vector2(0f, 0f); tapeRoot.anchorMax = new Vector2(1f, 0f);
            tapeRoot.pivot = new Vector2(0f, 0f);
            tapeRoot.sizeDelta = new Vector2(0f, 44f);
            tapeRoot.anchoredPosition = new Vector2(0f, 10f);

            tapeBar = UIStyleHelper.CreatePanel(tapeRoot, "Bar", new Color(0.98f, 0.84f, 0.22f, 1f),
                Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            tapeBar.pivot = new Vector2(0f, 0.5f);
            tapeBar.GetComponent<Image>().raycastTarget = false;
            tapeTicks = new GameObject("Ticks").AddComponent<RectTransform>();
            tapeTicks.SetParent(tapeBar, false);
            tapeTicks.anchorMin = Vector2.zero; tapeTicks.anchorMax = Vector2.one;
            tapeTicks.offsetMin = tapeTicks.offsetMax = Vector2.zero;
            tapeTicks.gameObject.AddComponent<RectMask2D>();

            tapeHandle = new GameObject("Handle").AddComponent<RectTransform>();
            tapeHandle.SetParent(irt, false);
            tapeHandle.anchorMin = new Vector2(0f, 0f); tapeHandle.anchorMax = new Vector2(0f, 1f);
            tapeHandle.pivot = new Vector2(0.5f, 0.5f);
            tapeHandle.sizeDelta = new Vector2(40f, 0f);
            var line = UIStyleHelper.CreatePanel(tapeHandle, "Line", new Color(0.92f, 0.20f, 0.16f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(3f, 0f));
            line.GetComponent<Image>().raycastTarget = false;
            var knob = UIStyleHelper.CreatePanel(tapeHandle, "Knob", UIStyleHelper.GoldBrass,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(34f, 34f));
            UIStyleHelper.ApplySprite(knob.GetComponent<Image>(), UIStyleHelper.CircleSprite, Image.Type.Simple);
            knob.GetComponent<Image>().raycastTarget = false;

            var readBox = UIStyleHelper.CreatePanel(tapeHandle, "Read", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(96f, 34f));
            UIStyleHelper.ApplySprite(readBox.GetComponent<Image>(), UIStyleHelper.PillSprite);
            readBox.GetComponent<Image>().raycastTarget = false;
            measureReadTxt = UIStyleHelper.CreateText(readBox, "Txt", "0 cm", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            measureReadTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var btn = UIStyleHelper.CreateButton(mc.body, "BtnRecord", "CATAT UKURAN", Tone.Emerald, RecordMeasurement, new Vector2(260f, 50f), Color.white, "ico_ruler");
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 22f);

            measurePanel.SetActive(false);
        }

        // ================================================================== Catch card: no LEGAL tag, no Lm, no price (check the book)
        void BuildCatchSortPanel()
        {
            var mc = UIStyleHelper.CreateModalCard(hudCanvas.transform, "CatchSortPanel", new Vector2(640f, 400f), "Hasil Tangkapan", null, false, 64f, "ico_fish");
            mc.backdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.45f);
            catchPanel = mc.backdrop.gameObject;
            catchTitleTxt = mc.title;

            var frame = UIStyleHelper.CreatePanel(mc.body, "ThumbFrame", new Color(0.10f, 0.17f, 0.24f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(200f, 170f));
            frame.pivot = new Vector2(0f, 1f);
            UIStyleHelper.ApplySprite(frame.GetComponent<Image>(), UIStyleHelper.RoundedSprite);
            catchThumbImg = UIStyleHelper.CreateThumbnailImage(frame, "FishThumb", "Fish_Kembung", "ico_fish", 170f);
            catchThumbImg.rectTransform.anchorMin = catchThumbImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            catchThumbImg.rectTransform.sizeDelta = new Vector2(176f, 150f);
            catchGradeStar = UIStyleHelper.CreateIcon(frame, "GradeStar", "badge_star_gold", 30f, Color.white);
            catchGradeStar.rectTransform.anchorMin = catchGradeStar.rectTransform.anchorMax = new Vector2(1f, 1f);
            catchGradeStar.rectTransform.anchoredPosition = new Vector2(-20f, -20f);

            catchSizeTxt = UIStyleHelper.CreateBodyText(mc.body, "Info", "", TextAnchor.MiddleLeft);
            catchSizeTxt.rectTransform.anchorMin = new Vector2(0f, 1f); catchSizeTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            catchSizeTxt.rectTransform.pivot = new Vector2(0f, 1f);
            catchSizeTxt.rectTransform.offsetMin = new Vector2(222f, -124f);
            catchSizeTxt.rectTransform.offsetMax = new Vector2(0f, -4f);

            var bBook = UIStyleHelper.CreateButton(mc.body, "BtnBook", "CEK BUKU SAKU", Tone.Ocean,
                () => { if (pendingSortFish != null) { TutorialGuide.BookChecked = true; modals.OpenReferenceAt(pendingSortFish.speciesId); } }, new Vector2(240f, 46f), Color.white, "ico_book");
            var bb = (RectTransform)bBook.transform;
            bb.anchorMin = bb.anchorMax = new Vector2(0f, 1f);
            bb.pivot = new Vector2(0f, 1f);
            bb.anchoredPosition = new Vector2(222f, -128f);

            var btnRel = UIStyleHelper.CreateButton(mc.body, "BtnRelease", "LEPAS", Tone.Emerald, () => ResolveSort(false), new Vector2(240, 52), Color.white, "ico_leaf");
            var r1 = (RectTransform)btnRel.transform;
            r1.anchorMin = r1.anchorMax = new Vector2(0.5f, 0f);
            r1.anchoredPosition = new Vector2(-132f, 30f);
            var btnKeep = UIStyleHelper.CreateButton(mc.body, "BtnKeep", "SIMPAN", Tone.Ocean, () => ResolveSort(true), new Vector2(240, 52), Color.white, "ico_crate");
            var r2 = (RectTransform)btnKeep.transform;
            r2.anchorMin = r2.anchorMax = new Vector2(0.5f, 0f);
            r2.anchoredPosition = new Vector2(132f, 30f);

            catchPanel.SetActive(false);
        }

        void BuildWrapperChoicePanel()
        {
            var mc = UIStyleHelper.CreateModalCard(hudCanvas.transform, "WrapperPanel", new Vector2(560f, 300f), "Bungkus Plastik Bekas", null, false, 64f, "ico_trash");
            wrapperPanel = mc.backdrop.gameObject;
            var t = UIStyleHelper.CreateBodyText(mc.body, "Msg", "Energi +2. Mau diapakan bungkus plastiknya?", TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = new Vector2(0f, 0.5f); t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;

            var b1 = UIStyleHelper.CreateButton(mc.body, "Store", "Simpan ke Tong", Tone.Emerald, () => ResolveWrapper(true), new Vector2(210, 52), Color.white, "ico_trash");
            var r1 = (RectTransform)b1.transform; r1.anchorMin = r1.anchorMax = new Vector2(0.5f, 0.3f); r1.anchoredPosition = new Vector2(-114f, 0f);
            var b2 = UIStyleHelper.CreateButton(mc.body, "Throw", "Buang ke Laut", Tone.Crimson, () => ResolveWrapper(false), new Vector2(210, 52), Color.white, "ico_siren");
            var r2 = (RectTransform)b2.transform; r2.anchorMin = r2.anchorMax = new Vector2(0.5f, 0.3f); r2.anchoredPosition = new Vector2(114f, 0f);
            wrapperPanel.SetActive(false);
        }

        // ================================================================== Refresh
        public void RefreshHUD()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;

            string locName = s.currentLocation == "dock" ? "Dermaga" : (GameDatabase.GetMap(s.currentLocation)?.name ?? s.currentLocation);
            int hour = Mathf.FloorToInt(s.ClockHour);
            dayClockTxt.text = $"Hari {s.day}/{GameConfig.CampaignDays}  -  {hour:00}:00";
            // a damaged hull shows next to the place (collisions, user 2026-12-01), red once it blocks departure
            locTxt.text = s.hullDamage > 0
                ? $"{locName} | <color=#{(s.hullDamage >= GameConfig.HullBlocksDepartAt ? "FF7A6B" : "F3B14E")}>Rusak {s.hullDamage}%</color>"
                : locName;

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

            Color energyCol = s.energy <= 2 ? new Color(0.86f, 0.28f, 0.22f) : new Color(0.95f, 0.65f, 0.14f);
            Color fuelCol = s.fuel <= 2 ? new Color(0.86f, 0.28f, 0.22f) : new Color(0.14f, 0.72f, 0.94f);
            UpdateOrb(orbEnergyDock, s.energy, GameConfig.MaxEnergy, energyCol);
            UpdateOrb(orbEnergySea, s.energy, GameConfig.MaxEnergy, energyCol);
            UpdateOrb(orbFuelDock, s.fuel, GameConfig.MaxFuel, fuelCol);
            UpdateOrb(orbFuelSea, s.fuel, GameConfig.MaxFuel, fuelCol);

            bool atDock = !s.IsAtSea;
            dockBar.SetActive(atDock);
            seaBar.SetActive(!atDock);

            if (atDock)
            {
                bool work = s.money < GameConfig.HarborHelperThreshold && !s.harborHelperUsedToday, trash = s.wrappersOnBoat > 0;
                btnHarborHelper.gameObject.SetActive(work);
                btnDisposeTrash.gameObject.SetActive(trash);
                // the wooden bar grows with the number of buttons so it never has empty gaps
                int n = 3 + (work ? 1 : 0) + (trash ? 1 : 0);
                float barW = 80f + n * 88f + n * 7f + 150f;
                dockWoodRt.sizeDelta = new Vector2(barW, 80f);
                orbEnergyDock.root.anchoredPosition = new Vector2(-(barW * 0.5f + 58f), 4f); // orbs hug the bar
                orbFuelDock.root.anchoredPosition = new Vector2(barW * 0.5f + 58f, 4f);
            }
            else
            {
                var map = s.GetMap(s.currentLocation);
                btnCollectTrash.gameObject.SetActive(map != null && map.trashCount > 0);
                bool canTrap = gm.CanUseTrapsHere;
                btnBubu.gameObject.SetActive(canTrap);
                trapInfoTimer = 0f;
                int baits = s.ActiveBaitCount;
                baitCountTxt.transform.parent.gameObject.SetActive(baits > 0);
                baitCountTxt.text = baits.ToString();
                RefreshSeaPreviewCard("");
            }
        }

        static void SetSlotEnabled(Button b, bool on, string offTip)
        {
            if (b == null) return;
            b.interactable = on;
            var cg = b.GetComponent<CanvasGroup>();
            if (cg != null) cg.alpha = on ? 1f : 0.45f;
            UIStyleHelper.AddTooltip(b.gameObject, on ? "" : offTip);
        }

        static void UpdateOrb(UIStyleHelper.OrbGauge orb, int val, int max, Color col)
        {
            if (orb == null) return;
            orb.liquid.fillAmount = Mathf.Clamp01(val / (float)Mathf.Max(1, max));
            orb.liquid.color = col;
            orb.value.text = $"{val}/{max}";
        }

        void RefreshSeaPreviewCard(string habitatSpeciesId)
        {
            if (previewCard == null || habitatSpeciesId == lastPreviewSpeciesId) return;
            lastPreviewSpeciesId = habitatSpeciesId;
            var sp = !string.IsNullOrEmpty(habitatSpeciesId) ? GameDatabase.GetSpecies(habitatSpeciesId) : null;
            if (sp != null)
            {
                previewFishImg.sprite = UIStyleHelper.GetThumbnail(sp.modelId, "ico_fish");
                previewNameTxt.text = sp.localName;
            }
            else
            {
                previewFishImg.sprite = UIStyleHelper.GetIcon("ico_compass");
                previewNameTxt.text = "Cari gerombolan ikan";
            }
        }

        // ================================================================== Update
        void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f) toastBox.SetActive(false);
            }

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var kb = Keyboard.current;

            // action-based tutorial: the board says what to do, the guide points at the real button
            bool tutOn = TutorialGuide.Current(gm.State, out string tutText, out string tutTarget);
            bool paused = MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen;
            // any window or fishing panel on screen: the board steps aside (it used to peek out behind cards) and the
            // step text moves to a bubble at the bottom edge of the screen (audit 2026-12-01)
            bool panelCovers = modals != null && (modals.IsPanelOpen || modals.IsDialogueOpen)
                               || minigamePanel.activeSelf || measurePanel.activeSelf || catchPanel.activeSelf;
            bool boardOn = tutOn && !paused && !panelCovers;
            if (tutorialBox.activeSelf != boardOn) tutorialBox.SetActive(boardOn);
            if (tutOn && tutorialTxt.text != tutText) tutorialTxt.text = tutText;
            if (guide != null) guide.PointAt(tutOn && !paused ? tutTarget : "", tutText, panelCovers);

            BoatMovementAndScouting boatMover = null;
            if (gm.State.IsAtSea && seaBar.activeSelf)
            {
                boatMover = FindAnyObjectByType<BoatMovementAndScouting>();
                RefreshSeaPreviewCard(boatMover != null ? boatMover.GetNearestHabitatSpeciesId() : "");
                trapInfoTimer -= Time.deltaTime;
                if (trapInfoTimer <= 0f && btnBubu.gameObject.activeSelf)
                {
                    trapInfoTimer = 0.3f;
                    RefreshTrapInfo(gm, boatMover);
                }
            }

            // one focus per screen: bottom controls step aside for dialogues, modals, the fight, measuring and sorting
            bool overlayOpen = (modals != null && (modals.IsDialogueOpen || modals.IsPanelOpen))
                               || (MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen);
            bool fishing = gm.ActiveFishing != null && gm.ActiveFishing.IsActive;
            bool fishingFocus = fishing || catchPanel.activeSelf || measurePanel.activeSelf || wrapperPanel.activeSelf;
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

            if (fishing)
            {
                var f = gm.ActiveFishing;
                bool spaceHeld = kb != null && kb.spaceKey.isPressed;
                if (!overlayOpen)
                {
                    f.Holding = reelHeld || spaceHeld;
                    if (f.Kind == MinigameKind.Timing && kb != null && kb.spaceKey.wasPressedThisFrame) f.PressTiming();
                    f.Tick(Time.deltaTime);
                }
                UpdateMinigameVisuals(f);
                reelSfxTimer -= Time.deltaTime;
                if (reelSfxTimer <= 0f)
                {
                    reelSfxTimer = 0.55f;
                    DermagaLestari.World.SfxLibrary.Play(DermagaLestari.World.SfxId.Reel, 0.35f);
                }
                if (!f.IsActive) fightEndFrame = Time.frameCount;
            }
            else if (minigamePanel != null && minigamePanel.activeSelf)
            {
                minigamePanel.SetActive(false);
                fightEndFrame = Time.frameCount;
            }
            else if (gm.State.IsAtSea && !overlayOpen && !fishingFocus && kb != null && kb.spaceKey.wasPressedThisFrame
                     && Time.frameCount > fightEndFrame + 1)
            {
                OnCastClicked(); // SPASI also casts (tester: "tarik pakai spasi, lempar juga harus bisa")
            }

            if (measurePanel.activeSelf) UpdateMeasure(kb);
        }

        // ================================================================== Fishing
        void OnCastClicked()
        {
            var gm = GameManager.Instance;
            if (gm.ActiveFishing != null && gm.ActiveFishing.IsActive) return;
            bool patrolNear = WorldVisualBridge.Instance != null && WorldVisualBridge.Instance.IsPlayerDetectedByPatrol(gm.State.equippedGearId == "gear_bomb_potas_illegal");
            var boatMover = FindAnyObjectByType<BoatMovementAndScouting>();
            string habitatSpeciesId = boatMover != null ? boatMover.GetNearestHabitatSpeciesId() : "";
            if (gm.TryStartCast(patrolNear, habitatSpeciesId) && gm.ActiveFishing.IsActive)
            {
                var f = gm.ActiveFishing;
                reelHeld = false;
                bool tracking = f.Kind == MinigameKind.Tracking;
                mgTrackRoot.SetActive(tracking);
                mgTimingRoot.SetActive(!tracking);
                mgTitleTxt.text = tracking ? "Joran: Putar Gulungan" : "Pancing Ulur: Hentak 3 Kali"; // the gear picks the minigame
                var spc = f.PendingFish != null ? GameDatabase.GetSpecies(f.PendingFish.speciesId) : null;
                mgCenterFish.sprite = UIStyleHelper.GetThumbnail(spc != null ? spc.modelId : "", "ico_fish");
                mgHintTxt.text = (tracking
                    ? "Tahan Spasi: jaga ikan di dalam busur hijau."
                    : "Hentak (Spasi) saat pelampung masuk zona kuning atau hijau, 3 kali.")
                    + "\n" + DescribePullStyle(f.CurrentPullStyle)
                    + (f.BaitCalm < 0.9f ? "  |  umpan favorit" : f.BaitCalm > 1f ? "  |  tanpa umpan: liar" : "")
                    + (f.FightStrength > 1.07f ? "  |  ikan besar" : "");
                minigamePanel.SetActive(true);
                UpdateMinigameVisuals(f);
            }
        }

        void UpdateMinigameVisuals(FishingSession f)
        {
            if (f.Kind == MinigameKind.Tracking)
            {
                float start = -RingSpan * 0.5f;
                SetArc(mgArc, start + f.BarPos * RingSpan, f.BarSize * RingSpan);
                mgArc.color = f.InZone ? new Color(0.32f, 0.92f, 0.52f, 1f) : new Color(0.24f, 0.62f, 0.44f, 1f);
                float th = (start + f.FishPos * RingSpan) * Mathf.Deg2Rad, r = RingD * 0.37f;
                mgFish.anchoredPosition = new Vector2(Mathf.Sin(th) * r, Mathf.Cos(th) * r);
                SetArc(mgProgress, 0f, f.Progress01 * 360f);
                mgProgress.color = f.Progress01 < 0.25f ? UIStyleHelper.ToneColor(Tone.Crimson) : UIStyleHelper.GoldBrass;
            }
            else
            {
                // 0 = float at the surface, 1 = pulled deepest; bands are depth ranges
                float span = BobberH - 2f * BobberPad;
                float DepthY(float d) => BobberH * 0.5f - BobberPad - d * span;
                var yr = mgYellowArc.rectTransform; var gr = mgGreenArc.rectTransform;
                yr.anchoredPosition = new Vector2(0f, DepthY(f.YellowStart + f.YellowWidth * 0.5f));
                yr.sizeDelta = new Vector2(-16f, f.YellowWidth * span);
                gr.anchoredPosition = new Vector2(0f, DepthY(f.GreenZoneStart + f.GreenZoneWidth * 0.5f));
                gr.sizeDelta = new Vector2(-16f, f.GreenZoneWidth * span);
                float by = DepthY(f.PointerPos);
                mgNeedle.anchoredPosition = new Vector2(0f, by);
                mgNeedle.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(Time.unscaledTime * 9f) * 6f); // the float wobbles
                mgLine.sizeDelta = new Vector2(2f, Mathf.Max(4f, BobberH * 0.5f + 12f - by - 14f));
                for (int i = 0; i < mgPips.Length; i++)
                {
                    int r = f.Results[i];
                    mgPips[i].color = r == 3 ? new Color(0.20f, 0.80f, 0.45f) : r == 2 ? new Color(0.98f, 0.80f, 0.18f)
                                    : r == 1 ? UIStyleHelper.ToneColor(Tone.Crimson) : new Color(0.25f, 0.30f, 0.36f);
                }
            }
        }

        void OnReelPressed()
        {
            var f = GameManager.Instance.ActiveFishing;
            if (f != null && f.IsActive && f.Kind == MinigameKind.Timing) f.PressTiming();
        }

        void CutLineEarly()
        {
            minigamePanel.SetActive(false);
            GameManager.Instance.ActiveFishing.CutLineReleaseEarly(GameManager.Instance.State);
        }

        // ================================================================== Measuring
        /// <summary>Entry point after a catch (also used by QA through reflection): measure first, then the catch card.</summary>
        void OpenCatchSortPanel(FishItem fish)
        {
            if (fish == null) return;
            if (pendingSortFish != null || measuringFish != null)
            {
                sortQueue.Enqueue(fish); // several fish from one bubu: one at a time
                return;
            }
            if (sortingTable != null) sortingTable.ShowFishOnTable(fish);
            measuringFish = fish;

            var stage = MeasureStage.Ensure();
            if (!stage.Show(fish)) { measuringFish = null; ShowCatchCard(fish, fish.sizeCm); return; }
            measureImg.texture = stage.Texture;
            measureTitleTxt.text = $"UKUR: {fish.speciesName.ToUpperInvariant()}";
            Canvas.ForceUpdateCanvases();
            float w = measureImg.rectTransform.rect.width;
            pxPerCm = w / (stage.ViewWidthM * 100f);
            snoutX = stage.SnoutU * w;
            BuildTicks(w);
            tapeBar.anchoredPosition = new Vector2(snoutX, 0f);
            SetHandleLocalX(snoutX + pxPerCm * 5f);
            measureOpenFrame = Time.frameCount; // the SPACE press that ended the fight must not also record
            measurePanel.SetActive(true);
        }

        void BuildTicks(float width)
        {
            for (int i = tapeTicks.childCount - 1; i >= 0; i--) Destroy(tapeTicks.GetChild(i).gameObject);
            int maxCm = Mathf.CeilToInt((width - snoutX) / pxPerCm);
            int step = pxPerCm < 3f ? 2 : 1;
            for (int cm = 0; cm <= maxCm; cm += step)
            {
                bool ten = cm % 10 == 0, five = cm % 5 == 0;
                var t = UIStyleHelper.CreatePanel(tapeTicks, "T", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(cm * pxPerCm, 0f), new Vector2(ten ? 2f : 1f, ten ? 22f : five ? 15f : 9f));
                t.pivot = new Vector2(0.5f, 1f);
                t.GetComponent<Image>().raycastTarget = false;
                if (ten && cm > 0)
                {
                    var l = UIStyleHelper.CreateText(tapeTicks, "L", cm.ToString(), 14, UIStyleHelper.InkDark, TextAnchor.LowerCenter, FontStyle.Bold);
                    l.rectTransform.anchorMin = l.rectTransform.anchorMax = new Vector2(0f, 0f);
                    l.rectTransform.pivot = new Vector2(0.5f, 0f);
                    l.rectTransform.sizeDelta = new Vector2(40f, 20f);
                    l.rectTransform.anchoredPosition = new Vector2(cm * pxPerCm, 1f);
                    l.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
        }

        void SetHandleLocalX(float x)
        {
            float w = measureImg.rectTransform.rect.width;
            handleX = Mathf.Clamp(x, snoutX + pxPerCm, w - 4f);
            tapeHandle.anchoredPosition = new Vector2(handleX, 0f);
            tapeBar.sizeDelta = new Vector2(handleX - snoutX, 0f);
            measuredCm = Mathf.Max(1, Mathf.RoundToInt((handleX - snoutX) / pxPerCm));
            measureReadTxt.text = $"{measuredCm} cm";
        }

        void UpdateMeasure(Keyboard kb)
        {
            if (kb == null || Time.frameCount <= measureOpenFrame + 1) return;
            if (kb.leftArrowKey.wasPressedThisFrame) SetHandleLocalX(snoutX + (measuredCm - 1) * pxPerCm);
            if (kb.rightArrowKey.wasPressedThisFrame) SetHandleLocalX(snoutX + (measuredCm + 1) * pxPerCm);
            // recording is a mouse click on CATAT UKURAN only (tester 2026-12-01: SPASI is for fishing, not for agreeing)
        }

        void RecordMeasurement()
        {
            if (measuringFish == null) return;
            var fish = measuringFish;
            measuringFish = null;
            measurePanel.SetActive(false);
            if (MeasureStage.Instance != null) MeasureStage.Instance.Hide();
            ShowCatchCard(fish, measuredCm);
        }

        void ShowCatchCard(FishItem fish, int measured)
        {
            pendingSortFish = fish;
            var spec = GameDatabase.GetSpecies(fish.speciesId);
            catchTitleTxt.text = fish.speciesName.ToUpperInvariant();
            catchThumbImg.sprite = UIStyleHelper.GetThumbnail(spec != null ? spec.modelId : "", "ico_fish");
            catchGradeStar.gameObject.SetActive(fish.isGradeA);
            catchSizeTxt.text = $"<b>Panjang terukur: {measured} cm</b>\nCek batas ukuran dan status perlindungan di Buku Saku, lalu putuskan.";
            catchPanel.SetActive(true);
        }

        void ResolveSort(bool keep)
        {
            catchPanel.SetActive(false);
            if (sortingTable != null) sortingTable.ClearTable();
            var fish = pendingSortFish;
            pendingSortFish = null;
            GameManager.Instance.ResolveCatchDecision(fish, keep);
            if (sortQueue.Count > 0) OpenCatchSortPanel(sortQueue.Dequeue());
        }

        // ================================================================== Bubu (trap)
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
                    new DialogueLine("sabar", who, "Pasang di pasir atau lamun, jangan di atas karang. Rendam sekitar 8 jam: pakai tombol Tunggu, atau tinggal semalam, tapi jangan lebih dari sehari."),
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

        // ================================================================== Pickers: bait, meal, wait
        void OpenBaitPicker()
        {
            var s = GameManager.Instance.State;
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("Umpan Udang Segar", "Disukai kakap, kerapu, lobster", $"Punya {s.baitUdangPacks}", "item_bait_shrimp",
                    s.activeBaitId == "cons_bait_udang", s.baitUdangPacks > 0, () => GameManager.Instance.SetActiveBait("cons_bait_udang")),
                new DockModalsController.PickRow("Umpan Potongan Cumi", "Disukai tuna, tenggiri, rajungan", $"Punya {s.baitCumiPacks}", "item_bait_squid",
                    s.activeBaitId == "cons_bait_cumi", s.baitCumiPacks > 0, () => GameManager.Instance.SetActiveBait("cons_bait_cumi")),
                new DockModalsController.PickRow("Tanpa umpan", "Ikan lebih lama menyambar", "", "ico_close",
                    string.IsNullOrEmpty(s.activeBaitId), true, () => GameManager.Instance.SetActiveBait(""))
            };
            modals.OpenPicker("Pilih Umpan", "Umpan dipakai 1 setiap lemparan dan setiap bubu dipasang.", rows, "ico_bait");
        }

        void OpenMealPicker()
        {
            var s = GameManager.Instance.State;
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("Bekal Kertas Zero-Waste", "+3 Energi, tanpa sampah", $"Punya {s.bekalKertasPacks}", "item_meal_paper",
                    false, s.bekalKertasPacks > 0, () => EatMeal(true)),
                new DockModalsController.PickRow("Nasi Bungkus Plastik", "+2 Energi, sisa 1 bungkus plastik", $"Punya {s.nasiBungkusPacks}", "item_meal_nasi",
                    false, s.nasiBungkusPacks > 0, () => EatMeal(false))
            };
            modals.OpenPicker("Makan", $"Energi {s.energy}/{GameConfig.MaxEnergy}. Makan agar bisa terus melaut sampai malam.", rows, "ico_meal");
        }

        void OpenSellPicker()
        {
            var s = GameManager.Instance.State;
            if (!s.story.blackMarketUnlocked) { modals.OpenMarket(false); return; }
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("TPI Resmi", "Lelang ikan legal, harga resmi", "", "ico_anchor", false, true, () => modals.OpenMarket(false)),
                new DockModalsController.PickRow("Dermaga Tikus", "Pasar gelap Juragan Darma: berisiko", "", "ico_siren", false, true, () => modals.OpenMarket(true))
            };
            modals.OpenPicker("Jual Tangkapan", $"Palka: {s.storage.Count} ekor.", rows, "ico_coin");
        }

        /// <summary>Makan, menunggu, tidur siang dan tidur malam in one place (was three separate dock buttons).</summary>
        void OpenRestPicker()
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("Makan Bekal Kertas", "+3 Energi, tanpa sampah", $"Punya {s.bekalKertasPacks}", "item_meal_paper",
                    false, s.bekalKertasPacks > 0, () => EatMeal(true)),
                new DockModalsController.PickRow("Makan Nasi Bungkus", "+2 Energi, bungkus ke tong dermaga", $"Punya {s.nasiBungkusPacks}", "item_meal_nasi",
                    false, s.nasiBungkusPacks > 0, () => EatMeal(false)),
                new DockModalsController.PickRow("Tunggu 1 jam", "Waktu berjalan tanpa energi", "", "ico_clock", false, true, () => gm.WaitHours(1f, false)),
                new DockModalsController.PickRow("Tidur siang 2 jam", "+1 Energi", "", "ico_energy", false, true, () => gm.WaitHours(2f, true)),
                new DockModalsController.PickRow("Tidur malam di Penginapan", "Akhiri hari, energi pulih", "", "ico_inn", false, true, () => modals.OpenSleep())
            };
            modals.OpenPicker("Istirahat", $"Pukul {Mathf.FloorToInt(s.ClockHour):00}:00  |  Energi {s.energy}/{GameConfig.MaxEnergy}", rows, "ico_inn");
        }

        void OpenWaitPicker()
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("Tunggu 1 jam", "Waktu berjalan tanpa memakai energi", "", "ico_clock", false, true, () => gm.WaitHours(1f, false)),
                new DockModalsController.PickRow("Tunggu 3 jam", "Cocok untuk merendam bubu", "", "ico_clock", false, true, () => gm.WaitHours(3f, false))
            };
            if (!s.IsAtSea)
                rows.Add(new DockModalsController.PickRow("Tidur siang 2 jam", "+1 Energi", "", "ico_energy", false, true, () => gm.WaitHours(2f, true)));
            modals.OpenPicker("Tunggu", $"Sekarang pukul {Mathf.FloorToInt(s.ClockHour):00}:00. Memancing setelah 18:00 butuh Lampu Navigasi.", rows, "ico_clock");
        }

        void EatMeal(bool kertas)
        {
            if (GameManager.Instance.UseMealPack(kertas)) wrapperPanel.SetActive(true);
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
            c.a = 1f;
            toastBox.GetComponent<Image>().color = c;
            toastBox.SetActive(true);
            toastTimer = 4f;
        }

        static string DescribePullStyle(PullStyle p) => p switch
        {
            PullStyle.Steady => "Tarikan stabil",
            PullStyle.Darting => "Gesit, sering melesat",
            PullStyle.HeavyBottom => "Berat, menarik ke dasar",
            PullStyle.ThrashingGiant => "Tarikan raksasa",
            PullStyle.SlowSteadyProtected => "Berat dan pelan: dilindungi? Potong tali!",
            _ => "Normal"
        };

        public static void LoadUnityScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>Click or drag on the measuring picture moves the tape handle (local x inside the picture).</summary>
    public class MeasureDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public System.Action<float> onMove;
        public void OnPointerDown(PointerEventData e) => Move(e);
        public void OnDrag(PointerEventData e) => Move(e);
        void Move(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp))
                onMove?.Invoke(lp.x - rt.rect.xMin);
        }
    }
}
