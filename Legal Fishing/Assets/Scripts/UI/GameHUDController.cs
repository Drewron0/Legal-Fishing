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
        TextMeshProUGUI tutorialTxt, setoranTxt;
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
        GameObject minigamePanel, mgTrackRoot, mgTimingRoot, mgChaseRoot;
        RawImage mgChaseShot;
        RectTransform mgChaseProg, mgChaseSentak;
        Image mgChaseProgImg, mgChaseSentakImg, mgChaseSentakBack;
        TextMeshProUGUI mgChaseCue, btnReelLabel;
        bool steerLeftHeld, steerRightHeld;
        TextMeshProUGUI mgTitleTxt, mgHintTxt;
        RectTransform mgFish, mgNeedle;
        Image mgGoldArc;
        Image mgArc, mgProgress, mgYellowArc, mgGreenArc, mgCenterFish;
        Image[] mgPips = new Image[FishingSession.TimingRounds];
        bool reelHeld;
        const float RingD = 236f, RingSpan = 300f, DialD = 320f;
        const float BobberW = 184f, BobberH = 220f, BobberPad = 14f; // Hentak water column
        const float ChaseW = 372f, ChaseH = 286f;                    // Kejar 3D shot
        RectTransform mgLine;
        RawImage mgBobberShot;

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
        RectTransform tapeHandle;
        TextMeshProUGUI measureReadTxt, measureTitleTxt;
        float handleX;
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
            ecoGauge = UIStyleHelper.CreateRadialGauge(hudCanvas.transform, "EcoRadialGauge", 78f);
            ecoGauge.root.anchorMin = ecoGauge.root.anchorMax = new Vector2(0f, 1f);
            ecoGauge.root.pivot = new Vector2(0f, 1f);
            ecoGauge.root.anchoredPosition = new Vector2(18f, -14f);
            UIStyleHelper.AddTooltip(ecoGauge.ringFill.gameObject, "Kesehatan ekosistem laut (Eco)");

            var dayPlaque = UIStyleHelper.CreatePanel(hudCanvas.transform, "DayPlaque", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(106f, -16f), new Vector2(316f, 74f));
            dayPlaque.pivot = new Vector2(0f, 1f);
            UIStyleHelper.ApplySprite(dayPlaque.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            UIStyleHelper.AddFasteners(dayPlaque, UIStyleHelper.PlateKind.Modal, 10f, 13f);
            dayPlaque.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddSoftShadow(dayPlaque);

            // text keeps clear of the plaque's bolts (tester 2026-11-30)
            dayClockTxt = UIStyleHelper.CreateText(dayPlaque, "DayClock", "Hari 1/7  -  06:00", UIStyleHelper.TextRole.Body, Color.white, TextAnchor.LowerLeft);
            dayClockTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 38f);
            dayClockTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -4f);
            dayClockTxt.textWrappingMode = TextWrappingModes.NoWrap; dayClockTxt.enableAutoSizing = true; dayClockTxt.fontSizeMin = UIStyleHelper.MinFontFit; dayClockTxt.fontSizeMax = UIStyleHelper.BodySize;

            locTxt = UIStyleHelper.CreateCaptionText(dayPlaque, "Loc", "Dermaga", TextAnchor.UpperLeft, UIStyleHelper.GoldBrass);
            locTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 12f);
            locTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -36f);
            locTxt.textWrappingMode = TextWrappingModes.NoWrap; locTxt.enableAutoSizing = true; locTxt.fontSizeMin = UIStyleHelper.MinFontFit; locTxt.fontSizeMax = UIStyleHelper.CaptionSize;

            // tonight's bill, always in sight under the day plaque: the pressure has to be visible to be felt
            setoranTxt = UIStyleHelper.CreatePill(hudCanvas.transform, "SetoranPill", "", Tone.Amber, new Vector2(316f, 32f), false, UIStyleHelper.CaptionSize);
            var sr = (RectTransform)setoranTxt.transform.parent;
            sr.anchorMin = sr.anchorMax = sr.pivot = new Vector2(0f, 1f);
            sr.anchoredPosition = new Vector2(106f, -96f);
            setoranTxt.enableAutoSizing = true; setoranTxt.fontSizeMin = UIStyleHelper.MinFontFit; setoranTxt.fontSizeMax = UIStyleHelper.CaptionSize;
            UIStyleHelper.AddTooltip(sr.gameObject, "Setoran malam ini: makan keluarga, tambat, cicilan perahu");

            // ================================================================== Top-Right: badges (hover = what they mean) + book/pause
            var topRight = UIStyleHelper.CreatePanel(hudCanvas.transform, "TopRightBadges", Color.clear,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -18f), new Vector2(820f, 52f));
            topRight.pivot = new Vector2(1f, 1f);
            topRight.GetComponent<Image>().raycastTarget = false;
            var trl = UIStyleHelper.AddHorizontalLayout(topRight.gameObject, 8, 0);
            trl.childAlignment = TextAnchor.MiddleRight;

            badgeMoney = UIStyleHelper.CreateIconBadge(topRight, "BadgeMoney", "badge_coin_stack", Tone.Emerald, new Vector2(198f, 46f));
            badgeHold  = UIStyleHelper.CreateIconBadge(topRight, "BadgeHold",  "ico_crate",        Tone.Slate,   new Vector2(142f, 46f));
            badgeRep   = UIStyleHelper.CreateIconBadge(topRight, "BadgeRep",   "ico_star",         Tone.Amber,   new Vector2(138f, 46f));
            badgeSus   = UIStyleHelper.CreateIconBadge(topRight, "BadgeSus",   "ico_siren",        Tone.Slate,   new Vector2(126f, 46f));
            UIStyleHelper.AddTooltip(badgeMoney.root.gameObject, "Uang");
            UIStyleHelper.AddTooltip(badgeHold.root.gameObject, "Isi palka: ikan disimpan / kapasitas");
            UIStyleHelper.AddTooltip(badgeRep.root.gameObject, "Reputasi nelayan (0-100)");
            UIStyleHelper.AddTooltip(badgeSus.root.gameObject, "Kecurigaan patroli PSDKP");
            var bBook = UIStyleHelper.CreateCircleButton(topRight, "BtnTopBook", "ico_book", Tone.Ocean, () => modals.OpenReference(), 46f, true);
            UIStyleHelper.AddTooltip(bBook.gameObject, "Buku Saku Hukum & Fishdex");
            var bPause = UIStyleHelper.CreateCircleButton(topRight, "BtnTopPause", "ico_settings", Tone.Slate, () =>
            {
                if (MainMenuAndPauseUI.Instance != null) MainMenuAndPauseUI.Instance.TogglePause(true);
            }, 46f, true);
            UIStyleHelper.AddTooltip(bPause.gameObject, "Jeda & pengaturan (Esc)");

            // ================================================================== Toast (lower, clear of the badges) & tutorial board
            var tRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "ToastBanner", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -118f), new Vector2(780f, 52f));
            UIStyleHelper.ApplySprite(tRt.GetComponent<Image>(), UIStyleHelper.PillSprite);
            tRt.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddSoftShadow(tRt);
            toastTxt = UIStyleHelper.CreateText(tRt, "ToastText", "", UIStyleHelper.TextRole.Body, Color.white, TextAnchor.MiddleCenter);
            toastTxt.rectTransform.offsetMin = new Vector2(34, 4);
            toastTxt.rectTransform.offsetMax = new Vector2(-34, -4);
            toastTxt.enableAutoSizing = true; toastTxt.fontSizeMin = UIStyleHelper.MinFontFit; toastTxt.fontSizeMax = UIStyleHelper.BodySize;
            toastBox = tRt.gameObject;
            // own sort order above the windows (20, 35 over the main menu): a refusal toast shown while a window is open
            // was dimmed by its backdrop (QA 2026-12-04, event SOS without fuel)
            var toastCanvas = toastBox.AddComponent<Canvas>();
            toastCanvas.overrideSorting = true;
            toastCanvas.sortingOrder = 40;
            toastBox.AddComponent<CanvasGroup>().blocksRaycasts = false;
            toastBox.AddComponent<RiseFadeIn>();
            toastBox.SetActive(false);

            // Tutorial board. Margins (user 2026-12-06): 40 px left and right, 28 px top and bottom, the title is the biggest
            // text (H2) so it leads the button and the body, and the board clears the Eco label and the day plaque by 24 px.
            var hRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "TutorialHint", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -150f), new Vector2(540f, 168f));
            hRt.pivot = new Vector2(0f, 1f);
            UIStyleHelper.StyleBoard(hRt); // solid board, no hollow centre (tester 2026-11-30)
            hRt.GetComponent<Image>().color = new Color(0.84f, 0.78f, 0.72f, 1f);
            hRt.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddSoftShadow(hRt);
            var tutCap = UIStyleHelper.CreateText(hRt, "Cap", "Panduan hari pertama", UIStyleHelper.TextRole.H2, UIStyleHelper.GoldBrass, TextAnchor.MiddleLeft);
            tutCap.rectTransform.anchorMin = new Vector2(0f, 1f); tutCap.rectTransform.anchorMax = new Vector2(1f, 1f);
            tutCap.rectTransform.pivot = new Vector2(0.5f, 1f);
            tutCap.rectTransform.offsetMin = new Vector2(40f, -76f);
            tutCap.rectTransform.offsetMax = new Vector2(-180f, -28f);
            tutCap.textWrappingMode = TextWrappingModes.NoWrap;
            tutCap.enableAutoSizing = true; tutCap.fontSizeMin = UIStyleHelper.H3Size; tutCap.fontSizeMax = UIStyleHelper.H2Size;
            tutorialTxt = UIStyleHelper.CreateBodyText(hRt, "Hint", "", TextAnchor.UpperLeft, UIStyleHelper.TextBody);
            tutorialTxt.rectTransform.offsetMin = new Vector2(40f, 26f);
            tutorialTxt.rectTransform.offsetMax = new Vector2(-40f, -84f);
            tutorialTxt.enableAutoSizing = true; tutorialTxt.fontSizeMin = UIStyleHelper.MinFontFit; tutorialTxt.fontSizeMax = UIStyleHelper.BodySize;
            var skip = UIStyleHelper.CreateButton(hRt, "BtnSkipTutorial", "Lewati", Tone.Slate, () =>
            {
                var st = GameManager.Instance.State;
                if (!st.story.storyFlags.Contains(TutorialGuide.DoneFlag)) st.story.storyFlags.Add(TutorialGuide.DoneFlag);
                SaveManager.Save(st);
            }, new Vector2(124f, 40f), Color.white);
            var sk = (RectTransform)skip.transform;
            sk.anchorMin = sk.anchorMax = new Vector2(1f, 1f); // top row, beside the title: the body gets the full width
            sk.pivot = new Vector2(1f, 0.5f);
            sk.anchoredPosition = new Vector2(-40f, -52f);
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
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(1240f, 96f));
            dockRoot.GetComponent<Image>().raycastTarget = false;
            dockBar = dockRoot.gameObject;

            var dockWood = UIStyleHelper.CreatePanel(dockRoot, "WoodFrame", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 84f));
            UIStyleHelper.ApplySprite(dockWood.GetComponent<Image>(), UIStyleHelper.BarSprite);
            UIStyleHelper.AddFasteners((RectTransform)dockWood.transform, UIStyleHelper.PlateKind.Modal, 11f, 14f); // bolts as images: never squashed
            var dockHl = UIStyleHelper.AddHorizontalLayout(dockWood.gameObject, 7, 10);
            dockHl.padding = new RectOffset(40, 40, 8, 8); // clear of the bar's end bolts
            dockHl.childAlignment = TextAnchor.MiddleCenter;
            dockHl.childForceExpandWidth = false;

            // fewer, merged buttons (tester 2026-12-01: the dock bar was too busy). Kerja / Sampah only show when usable
            // and sit at the right end, so the core buttons never move.
            var tile = new Vector2(104f, 66f); // 104: "Istirahat" (74 px) fits inside the 12 px round ends (was 96, label overflowed)
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnSell", "ico_coin", "Jual", Tone.Emerald, OpenSellPicker, tile);
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnShop", "ico_shop", "Toko", Tone.Ocean, () => modals.OpenShop(), tile);
            UIStyleHelper.CreateIconTileButton(dockWood, "BtnRest", "ico_inn", "Istirahat", Tone.Amber, OpenRestPicker, tile);
            btnHarborHelper = UIStyleHelper.CreateIconTileButton(dockWood, "BtnHelper", "ico_work", "Kerja", Tone.Amber, () => modals.OpenHarborHelper(), tile);
            btnDisposeTrash = UIStyleHelper.CreateIconTileButton(dockWood, "BtnTrash", "ico_trash", "Sampah", Tone.Emerald, () => EcoPopulationManager.DisposeWrappersAtDock(GameManager.Instance.State), tile);
            UIStyleHelper.CreateButton(dockWood, "BtnDepart", "Melaut", Tone.Emerald, () => modals.OpenMapSelect(), new Vector2(160f, 64f), Color.white, "ico_sail");
            dockWoodRt = dockWood;

            orbEnergyDock = UIStyleHelper.CreateOrbGauge(dockRoot, "OrbEnergy", "ico_energy", new Color(0.95f, 0.65f, 0.14f), 90f, "Energi");
            orbEnergyDock.root.anchorMin = orbEnergyDock.root.anchorMax = new Vector2(0.5f, 0.5f);
            orbFuelDock = UIStyleHelper.CreateOrbGauge(dockRoot, "OrbFuel", "ico_fuel", new Color(0.14f, 0.70f, 0.94f), 90f, "BBM");
            orbFuelDock.root.anchorMin = orbFuelDock.root.anchorMax = new Vector2(0.5f, 0.5f);
        }

        // ================================================================== Sea bar: [Tunggu][Bekal][Umpan] (Cast) [Pulang][Bubu][Sampah]
        void BuildSeaBar()
        {
            var seaRoot = UIStyleHelper.CreatePanel(hudCanvas.transform, "SeaBar", Color.clear,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 200f));
            seaRoot.pivot = new Vector2(0.5f, 0f);
            seaRoot.GetComponent<Image>().raycastTarget = false;
            seaBar = seaRoot.gameObject;

            var seaOrbs = UIStyleHelper.CreatePanel(seaRoot, "SeaOrbs", Color.clear,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f, 22f), new Vector2(196f, 104f));
            seaOrbs.pivot = new Vector2(0f, 0f);
            seaOrbs.GetComponent<Image>().raycastTarget = false;
            orbEnergySea = UIStyleHelper.CreateOrbGauge(seaOrbs, "OrbEnergySea", "ico_energy", new Color(0.95f, 0.65f, 0.14f), 84f, "Energi");
            orbEnergySea.root.anchorMin = orbEnergySea.root.anchorMax = new Vector2(0f, 0.5f);
            orbEnergySea.root.anchoredPosition = new Vector2(42f, 8f);
            orbFuelSea = UIStyleHelper.CreateOrbGauge(seaOrbs, "OrbFuelSea", "ico_fuel", new Color(0.14f, 0.70f, 0.94f), 84f, "BBM");
            orbFuelSea.root.anchorMin = orbFuelSea.root.anchorMax = new Vector2(0f, 0.5f);
            orbFuelSea.root.anchoredPosition = new Vector2(140f, 8f);

            // one horizontal row centred on the Cast wheel; every button sits on the same centre line
            var group = UIStyleHelper.CreatePanel(seaRoot, "SeaCenterControls", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(780f, 132f));
            group.pivot = new Vector2(0.5f, 0f);
            group.GetComponent<Image>().raycastTarget = false;
            seaControls = group.gameObject;

            const float castD = 118f, gap = 8f;
            var tile = new Vector2(92f, 64f); // 92: "Tunggu" / "Angkat" / "Sampah" fit inside the round ends (was 84, labels overflowed)

            var left = MakeRow(group, "LeftTools", new Vector2(1f, 0.5f), new Vector2(-castD * 0.5f - gap, 0f), TextAnchor.MiddleRight);
            var btnWait = UIStyleHelper.CreateIconTileButton(left, "BtnWaitSea", "ico_clock", "Tunggu", Tone.Slate, OpenWaitPicker, tile);
            var btnMeal = UIStyleHelper.CreateIconTileButton(left, "BtnMeal", "ico_meal", "Bekal", Tone.Amber, OpenMealPicker, tile);
            var btnBait = UIStyleHelper.CreateIconTileButton(left, "BtnBait", "ico_bait", "Umpan", Tone.Ocean, OpenBaitPicker, tile);
            baitCountTxt = AddCornerCount(btnBait.transform);
            btnWait.transform.SetAsFirstSibling();

            // Cast wheel: a real 3D dome (brass base, enamel face, bezel, gloss, soft contact shadow); icon and label sit on the
            // face and sink with it when pressed (user 2026-12-06: "tombol cast tidak 3D")
            btnCast = UIStyleHelper.CreateDomeButton(group, "BtnCast", Tone.Amber, OnCastClicked, castD, 10f);
            var castGo = btnCast.gameObject;
            var castRt = (RectTransform)castGo.transform;
            castRt.anchorMin = castRt.anchorMax = new Vector2(0.5f, 0.5f);
            castRt.anchoredPosition = new Vector2(0f, 4f);
            var castFace = (RectTransform)castRt.Find("Face");
            var castIco = UIStyleHelper.CreateIcon(castFace, "Ico", "ico_rod", 42f, Color.white);
            castIco.rectTransform.anchorMin = castIco.rectTransform.anchorMax = new Vector2(0.5f, 0.60f);
            var castLbl = UIStyleHelper.CreateText(castFace, "Lbl", "Cast", UIStyleHelper.TextRole.H3, Color.white, TextAnchor.MiddleCenter);
            castLbl.rectTransform.anchorMin = new Vector2(0.15f, 0.16f);
            castLbl.rectTransform.anchorMax = new Vector2(0.85f, 0.42f);
            castLbl.rectTransform.offsetMin = castLbl.rectTransform.offsetMax = Vector2.zero;
            UIStyleHelper.AddTooltip(castGo, "Lempar pancing (Spasi)");

            var right = MakeRow(group, "RightTools", new Vector2(0f, 0.5f), new Vector2(castD * 0.5f + gap, 0f), TextAnchor.MiddleLeft);
            UIStyleHelper.CreateIconTileButton(right, "BtnReturn", "ico_anchor", "Pulang", Tone.Slate,
                () => GameManager.Instance.ReturnToDock(LoadUnityScene), tile);
            btnBubu = UIStyleHelper.CreateIconTileButton(right, "BtnBubu", "ico_bubu", "Bubu", Tone.Amber, OnBubuClicked, tile);
            bubuLblTxt = btnBubu.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>();
            btnCollectTrash = UIStyleHelper.CreateIconTileButton(right, "BtnClean", "ico_trash", "Sampah", Tone.Emerald,
                () => EcoPopulationManager.CollectOceanTrash(GameManager.Instance.State, GameManager.Instance.State.currentLocation), tile);

            var trapBox = UIStyleHelper.CreatePanel(btnBubu.transform, "TrapInfoBox",
                new Color(UIStyleHelper.InkDark.r, UIStyleHelper.InkDark.g, UIStyleHelper.InkDark.b, 0.86f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 8f), new Vector2(248f, 54f));
            trapBox.pivot = new Vector2(0.5f, 0f);
            UIStyleHelper.ApplySprite(trapBox.GetComponent<Image>(), UIStyleHelper.PillSprite);
            trapBox.GetComponent<Image>().raycastTarget = false;
            trapBox.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            trapInfoTxt = UIStyleHelper.CreateCaptionText(trapBox, "TrapInfo", "", TextAnchor.MiddleCenter, UIStyleHelper.TextBody);
            trapInfoTxt.rectTransform.offsetMin = new Vector2(12f, 4f);
            trapInfoTxt.rectTransform.offsetMax = new Vector2(-12f, -4f);
            trapInfoTxt.textWrappingMode = TextWrappingModes.NoWrap;
            trapInfoTxt.enableAutoSizing = true; trapInfoTxt.fontSizeMin = UIStyleHelper.MinFontFit; trapInfoTxt.fontSizeMax = UIStyleHelper.CaptionSize;

            // Bottom-right: solid board with the fish swimming nearby
            var pCard = UIStyleHelper.CreatePanel(seaRoot, "SeaHabitatCard", Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 18f), new Vector2(224f, 156f));
            pCard.pivot = new Vector2(1f, 0f);
            UIStyleHelper.StyleBoard(pCard);
            pCard.GetComponent<Image>().color = new Color(0.84f, 0.78f, 0.72f, 1f);
            pCard.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddSoftShadow(pCard);
            previewCard = pCard.gameObject;

            previewFishImg = UIStyleHelper.CreateThumbnailImage(pCard, "Thumb", "Fish_Kembung", "ico_fish", 86f);
            previewFishImg.rectTransform.anchorMin = previewFishImg.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            previewFishImg.rectTransform.sizeDelta = new Vector2(144f, 76f);

            previewNameTxt = UIStyleHelper.CreateText(pCard, "SpName", "", UIStyleHelper.TextRole.H3, UIStyleHelper.TextBody, TextAnchor.MiddleCenter);
            previewNameTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            previewNameTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            previewNameTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            previewNameTxt.rectTransform.offsetMin = new Vector2(18f, 18f);
            previewNameTxt.rectTransform.offsetMax = new Vector2(-18f, 52f);
            previewNameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            previewNameTxt.enableAutoSizing = true; previewNameTxt.fontSizeMin = UIStyleHelper.MinFontFit; previewNameTxt.fontSizeMax = UIStyleHelper.H3Size;
        }

        static RectTransform MakeRow(RectTransform parent, string name, Vector2 pivot, Vector2 pos, TextAnchor align)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(290f, 72f);
            var hl = UIStyleHelper.AddHorizontalLayout(rt.gameObject, 8, 0);
            hl.childAlignment = align;
            return rt;
        }

        static TextMeshProUGUI AddCornerCount(Transform tileBtn)
        {
            var dot = UIStyleHelper.CreatePanel(tileBtn, "Count", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-4f, -4f), new Vector2(32f, 24f));
            UIStyleHelper.ApplySprite(dot.GetComponent<Image>(), UIStyleHelper.PillSprite);
            dot.GetComponent<Image>().raycastTarget = false;
            var t = UIStyleHelper.CreateCaptionText(dot, "N", "0", TextAnchor.MiddleCenter, Color.white);
            UIStyleHelper.SetNumberFace(t);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = UIStyleHelper.MinFontFit; t.fontSizeMax = UIStyleHelper.CaptionSize;
            return t;
        }

        // ================================================================== Minigame panel (two kinds)
        void BuildMinigamePanel()
        {
            // Left-docked so the 3D boat, bending rod and the fish stay visible in the centre
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "MinigamePanel", UIStyleHelper.NavyCard,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(270f, -30f), new Vector2(470f, 510f));
            UIStyleHelper.StyleBoard(rt); // minigame: solid board, the hollow frame is for important moments
            var strip = UIStyleHelper.AddHeaderStrip(rt, 56f);
            minigamePanel = rt.gameObject;

            mgTitleTxt = UIStyleHelper.CreateHeaderText(strip, "Title", "Tarik ikan");
            mgTitleTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 2f);
            mgTitleTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -2f);

            mgHintTxt = UIStyleHelper.CreateBodyText(rt, "Hint", "", TextAnchor.MiddleCenter, UIStyleHelper.GoldBrass);
            mgHintTxt.rectTransform.anchorMin = new Vector2(0f, 1f); mgHintTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            mgHintTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            mgHintTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.BoardPad + 6f, -142f);
            mgHintTxt.rectTransform.offsetMax = new Vector2(-(UIStyleHelper.BoardPad + 6f), -68f);
            mgHintTxt.enableAutoSizing = true; mgHintTxt.fontSizeMin = UIStyleHelper.MinFontFit; mgHintTxt.fontSizeMax = UIStyleHelper.CaptionSize;
            mgHintTxt.lineSpacing = 0f; // up to three lines of Domine must fit above the reel ring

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
            mgGoldArc = RingImage(trRoot, "GoldArc", UIStyleHelper.LoadUISprite("UI/ui_ring_band"), new Color(0.99f, 0.84f, 0.28f, 0.95f), RingD, true);
            mgProgress = RingImage(trRoot, "Progress", UIStyleHelper.LoadUISprite("UI/ui_ring_band"), UIStyleHelper.GoldBrass, RingD * 0.62f, true);
            mgCenterFish = UIStyleHelper.CreateThumbnailImage(trRoot, "CenterFish", "Fish_Kembung", "ico_fish", RingD * 0.30f);
            mgCenterFish.rectTransform.anchorMin = mgCenterFish.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var fishDot = UIStyleHelper.CreatePanel(trRoot, "FishMarker", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            UIStyleHelper.ApplySprite(fishDot.GetComponent<Image>(), UIStyleHelper.CircleWoodSprite, Image.Type.Simple);
            fishDot.GetComponent<Image>().raycastTarget = false;
            var fishIco = UIStyleHelper.CreateIcon(fishDot, "Ico", "ico_fish", 26f, UIStyleHelper.InkDark);
            fishIco.rectTransform.anchorMin = fishIco.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            mgFish = fishDot;


            // ---- Kejar (troll line): a real 3D shot from behind the boat (ChaseStage). Steer the lure under the fish with the
            //      two round buttons (or A/D, arrows); when the fish surges, tap Sentak until the bar under the picture is full.
            mgChaseRoot = new GameObject("Chase").AddComponent<RectTransform>().gameObject;
            var chRoot = (RectTransform)mgChaseRoot.transform;
            chRoot.SetParent(rt, false);
            chRoot.anchorMin = chRoot.anchorMax = new Vector2(0.5f, 0.5f);
            chRoot.anchoredPosition = new Vector2(0f, -27f);
            chRoot.sizeDelta = new Vector2(ChaseW, ChaseH);
            var chFrame = UIStyleHelper.CreatePanel(chRoot, "Frame", UIStyleHelper.GoldBrass, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(8f, 8f));
            UIStyleHelper.ApplySprite(chFrame.GetComponent<Image>(), UIStyleHelper.PillSprite);
            chFrame.GetComponent<Image>().raycastTarget = false;
            var chShot = new GameObject("Shot").AddComponent<RawImage>();
            chShot.transform.SetParent(chRoot, false);
            chShot.raycastTarget = false;
            chShot.rectTransform.anchorMin = Vector2.zero; chShot.rectTransform.anchorMax = Vector2.one;
            chShot.rectTransform.offsetMin = Vector2.zero; chShot.rectTransform.offsetMax = Vector2.zero;
            mgChaseShot = chShot;
            var chBack = UIStyleHelper.CreatePanel(chRoot, "ProgBack", new Color(0.04f, 0.07f, 0.10f, 0.78f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(ChaseW - 70f, 14f));
            UIStyleHelper.ApplySprite(chBack.GetComponent<Image>(), UIStyleHelper.PillSprite);
            chBack.GetComponent<Image>().raycastTarget = false;
            var chFill = UIStyleHelper.CreatePanel(chBack, "ProgFill", UIStyleHelper.GoldBrass, Vector2.zero, new Vector2(0.3f, 1f), Vector2.zero, Vector2.zero);
            UIStyleHelper.ApplySprite(chFill.GetComponent<Image>(), UIStyleHelper.PillSprite);
            chFill.GetComponent<Image>().raycastTarget = false;
            chFill.offsetMin = new Vector2(2f, 2f); chFill.offsetMax = new Vector2(-2f, -2f);
            mgChaseProg = chFill; mgChaseProgImg = chFill.GetComponent<Image>();
            mgChaseCue = UIStyleHelper.CreateHeaderText(chRoot, "Cue", "Sentak terus!", TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.30f));
            mgChaseCue.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); mgChaseCue.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            mgChaseCue.rectTransform.sizeDelta = new Vector2(300f, 44f);
            mgChaseCue.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            mgChaseCue.gameObject.SetActive(false);
            // Sentak bar: fills tap by tap while the fish surges (taps needed depend on the gear)
            var skBack = UIStyleHelper.CreatePanel(chRoot, "SentakBack", new Color(0.04f, 0.07f, 0.10f, 0.82f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(188f, 24f));
            UIStyleHelper.ApplySprite(skBack.GetComponent<Image>(), UIStyleHelper.PillSprite);
            skBack.GetComponent<Image>().raycastTarget = false;
            mgChaseSentakBack = skBack.GetComponent<Image>();
            var skFill = UIStyleHelper.CreatePanel(skBack, "SentakFill", new Color(0.32f, 0.92f, 0.52f, 1f), Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            UIStyleHelper.ApplySprite(skFill.GetComponent<Image>(), UIStyleHelper.PillSprite);
            skFill.GetComponent<Image>().raycastTarget = false;
            skFill.offsetMin = new Vector2(3f, 3f); skFill.offsetMax = new Vector2(-3f, -3f);
            mgChaseSentak = skFill; mgChaseSentakImg = skFill.GetComponent<Image>();
            MakeSteerButton(chRoot, "BtnLeft", "<", new Vector2(-(ChaseW * 0.5f - 52f), 52f), true);
            MakeSteerButton(chRoot, "BtnRight", ">", new Vector2(ChaseW * 0.5f - 52f, 52f), false);

            // ---- Hentak (pancing ulur): a column of water with a float that the fish pulls up and down. Strike when the
            // float is inside the yellow band, best in the green one (user 2026-12-01: the half-round needle dial looked
            // like a car speedometer, "ini mancing, kenapa kayak game balap").
            mgTimingRoot = new GameObject("Bobber").AddComponent<RectTransform>().gameObject;
            var tmRoot = (RectTransform)mgTimingRoot.transform;
            tmRoot.SetParent(rt, false);
            tmRoot.anchorMin = tmRoot.anchorMax = new Vector2(0.5f, 0.5f);
            tmRoot.anchoredPosition = new Vector2(0f, -14f);
            tmRoot.sizeDelta = new Vector2(BobberW, BobberH);
            // a real 3D shot of the float in the water (BobberStage) inside a brass frame
            var frame = UIStyleHelper.CreatePanel(tmRoot, "Frame", UIStyleHelper.GoldBrass, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(8f, 8f));
            UIStyleHelper.ApplySprite(frame.GetComponent<Image>(), UIStyleHelper.PillSprite);
            frame.GetComponent<Image>().raycastTarget = false;
            var shot = new GameObject("Shot").AddComponent<RawImage>();
            shot.transform.SetParent(tmRoot, false);
            shot.raycastTarget = false;
            shot.rectTransform.anchorMin = Vector2.zero; shot.rectTransform.anchorMax = Vector2.one;
            shot.rectTransform.offsetMin = Vector2.zero; shot.rectTransform.offsetMax = Vector2.zero;
            mgBobberShot = shot;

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

            // ---- Buttons: Tarik (hold or press) and Potong tali
            var btnReel = UIStyleHelper.CreateButton(rt, "BtnReel", "Tarik (Spasi)", Tone.Emerald, OnReelPressed, new Vector2(204, 50), Color.white, "ico_rod");
            btnReelLabel = btnReel.GetComponentInChildren<TextMeshProUGUI>();
            var rr = (RectTransform)btnReel.transform;
            rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0f);
            rr.anchoredPosition = new Vector2(-96f, 58f);
            var et = btnReel.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => reelHeld = true);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => reelHeld = false);
            et.triggers.Add(down); et.triggers.Add(up);

            var btnCut = UIStyleHelper.CreateButton(rt, "BtnCut", "Potong tali", Tone.Crimson, CutLineEarly, new Vector2(168, 50), Color.white, "ico_close");
            var cr = (RectTransform)btnCut.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(112f, 58f);

            minigamePanel.SetActive(false);
        }


        void MakeSteerButton(RectTransform parent, string name, string glyph, Vector2 pos, bool left)
        {
            var b = UIStyleHelper.CreateDomeButton(parent, name, Tone.Ocean, () => { }, 64f, 8f);
            var brt = (RectTransform)b.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = pos - new Vector2(0f, ChaseH * 0.5f);
            var face = brt.Find("Face") ?? brt;
            var t = UIStyleHelper.CreateHeaderText(face, "Glyph", glyph, TextAnchor.MiddleCenter, Color.white);
            t.rectTransform.anchorMin = Vector2.zero; t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero; t.rectTransform.offsetMax = Vector2.zero;
            t.raycastTarget = false;
            var et = b.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => { if (left) steerLeftHeld = true; else steerRightHeld = true; });
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => { if (left) steerLeftHeld = false; else steerRightHeld = false; });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => { if (left) steerLeftHeld = false; else steerRightHeld = false; });
            et.triggers.Add(down); et.triggers.Add(up); et.triggers.Add(exit);
        }

        // ================================================================== Measuring step (3D fish + tape measure)
        void BuildMeasurePanel()
        {
            var mc = UIStyleHelper.CreateModalCard(hudCanvas.transform, "MeasurePanel", new Vector2(960f, 704f), "Ukur Ikan", null, false, 64f, "ico_ruler");
            mc.backdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.45f);
            measurePanel = mc.backdrop.gameObject;
            measureTitleTxt = mc.title;

            var hint = UIStyleHelper.CreateBodyText(mc.body, "Hint", "Seret ujung meteran sampai ujung ekor. Tunggu ikan diam, lalu klik Catat ukuran.", TextAnchor.MiddleCenter);
            hint.rectTransform.anchorMin = new Vector2(0f, 1f); hint.rectTransform.anchorMax = new Vector2(1f, 1f);
            hint.rectTransform.pivot = new Vector2(0.5f, 1f);
            hint.rectTransform.sizeDelta = new Vector2(0f, 44f);
            hint.rectTransform.anchoredPosition = Vector2.zero;

            float w = 840f, h = w * MeasureStage.TexH / MeasureStage.TexW;
            var well = UIStyleHelper.CreatePanel(mc.body, "Well", UIStyleHelper.NavyInset, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(w + 16f, h + 16f));
            UIStyleHelper.StyleCard(well, false, UIStyleHelper.NavyInset); // dark well: deck planks on a wooden board would blend
            var imgGo = new GameObject("Board");
            imgGo.transform.SetParent(mc.body, false);
            measureImg = imgGo.AddComponent<RawImage>();
            var irt = measureImg.rectTransform;
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.5f);
            irt.sizeDelta = new Vector2(w, h);
            irt.anchoredPosition = new Vector2(0f, 18f); // 7 px under the hint and 16 px above the button
            var drag = imgGo.AddComponent<MeasureDrag>();
            drag.onMoveUV = uv => { var st = MeasureStage.Instance; if (st != null) st.SetTapeFromViewport(uv); };

            // the 3D tape lives in MeasureStage; the HUD only shows the reading next to its hook
            tapeHandle = new GameObject("Handle").AddComponent<RectTransform>();
            tapeHandle.SetParent(irt, false);
            tapeHandle.anchorMin = tapeHandle.anchorMax = Vector2.zero;
            tapeHandle.pivot = new Vector2(0.5f, 0f);
            tapeHandle.sizeDelta = new Vector2(106f, 40f);
            var readBox = UIStyleHelper.CreatePanel(tapeHandle, "Read", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(104f, 38f)); // under the hook, clear of the tail
            UIStyleHelper.ApplySprite(readBox.GetComponent<Image>(), UIStyleHelper.PillSprite);
            readBox.GetComponent<Image>().raycastTarget = false;
            measureReadTxt = UIStyleHelper.CreateCaptionText(readBox, "Txt", "0 cm", TextAnchor.MiddleCenter, Color.white);
            UIStyleHelper.SetNumberFace(measureReadTxt);
            measureReadTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var btn = UIStyleHelper.CreateButton(mc.body, "BtnRecord", "Catat ukuran", Tone.Emerald, RecordMeasurement, new Vector2(270f, 52f), Color.white, "ico_ruler");
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 20f);

            measurePanel.SetActive(false);
        }

        // ================================================================== Catch card: no legal tag, no Lm, no price (check the book)
        void BuildCatchSortPanel()
        {
            var mc = UIStyleHelper.CreateModalCard(hudCanvas.transform, "CatchSortPanel", new Vector2(660f, 420f), "Hasil Tangkapan", null, false, 64f, "ico_fish");
            mc.backdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.45f);
            catchPanel = mc.backdrop.gameObject;
            catchTitleTxt = mc.title;

            var frame = UIStyleHelper.CreatePanel(mc.body, "ThumbFrame", new Color(0.10f, 0.17f, 0.24f, 1f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -4f), new Vector2(204f, 174f));
            frame.pivot = new Vector2(0f, 1f);
            UIStyleHelper.ApplySprite(frame.GetComponent<Image>(), UIStyleHelper.RoundedSprite);
            catchThumbImg = UIStyleHelper.CreateThumbnailImage(frame, "FishThumb", "Fish_Kembung", "ico_fish", 174f);
            catchThumbImg.rectTransform.anchorMin = catchThumbImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            catchThumbImg.rectTransform.sizeDelta = new Vector2(180f, 152f);
            catchGradeStar = UIStyleHelper.CreateIcon(frame, "GradeStar", "badge_star_gold", 30f, Color.white);
            catchGradeStar.rectTransform.anchorMin = catchGradeStar.rectTransform.anchorMax = new Vector2(1f, 1f);
            catchGradeStar.rectTransform.anchoredPosition = new Vector2(-20f, -20f);

            catchSizeTxt = UIStyleHelper.CreateBodyText(mc.body, "Info", "", TextAnchor.MiddleLeft);
            catchSizeTxt.rectTransform.anchorMin = new Vector2(0f, 1f); catchSizeTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            catchSizeTxt.rectTransform.pivot = new Vector2(0f, 1f);
            catchSizeTxt.rectTransform.offsetMin = new Vector2(224f, -134f);
            catchSizeTxt.rectTransform.offsetMax = new Vector2(0f, -4f);
            catchSizeTxt.enableAutoSizing = true; catchSizeTxt.fontSizeMin = UIStyleHelper.MinFontFit; catchSizeTxt.fontSizeMax = UIStyleHelper.BodySize;

            var bBook = UIStyleHelper.CreateButton(mc.body, "BtnBook", "Cek buku saku", Tone.Ocean,
                () => { if (pendingSortFish != null) { TutorialGuide.BookChecked = true; modals.OpenReferenceAt(pendingSortFish.speciesId); } }, new Vector2(256f, 48f), Color.white, "ico_book");
            var bb = (RectTransform)bBook.transform;
            bb.anchorMin = bb.anchorMax = new Vector2(0f, 1f);
            bb.pivot = new Vector2(0f, 1f);
            bb.anchoredPosition = new Vector2(224f, -142f);

            var btnRel = UIStyleHelper.CreateButton(mc.body, "BtnRelease", "Lepas", Tone.Emerald, () => ResolveSort(false), new Vector2(246, 52), Color.white, "ico_leaf");
            var r1 = (RectTransform)btnRel.transform;
            r1.anchorMin = r1.anchorMax = new Vector2(0.5f, 0f);
            r1.anchoredPosition = new Vector2(-134f, 26f);
            var btnKeep = UIStyleHelper.CreateButton(mc.body, "BtnKeep", "Simpan", Tone.Ocean, () => ResolveSort(true), new Vector2(246, 52), Color.white, "ico_crate");
            var r2 = (RectTransform)btnKeep.transform;
            r2.anchorMin = r2.anchorMax = new Vector2(0.5f, 0f);
            r2.anchoredPosition = new Vector2(134f, 26f);

            catchPanel.SetActive(false);
        }

        void BuildWrapperChoicePanel()
        {
            var mc = UIStyleHelper.CreateModalCard(hudCanvas.transform, "WrapperPanel", new Vector2(560f, 300f), "Bungkus Plastik Bekas", null, false, 64f, "ico_trash");
            wrapperPanel = mc.backdrop.gameObject;
            var t = UIStyleHelper.CreateBodyText(mc.body, "Msg", "Energi +2. Mau diapakan bungkus plastiknya?", TextAnchor.MiddleCenter);
            t.rectTransform.anchorMin = new Vector2(0f, 0.5f); t.rectTransform.anchorMax = new Vector2(1f, 1f);
            t.rectTransform.offsetMin = t.rectTransform.offsetMax = Vector2.zero;

            var b1 = UIStyleHelper.CreateButton(mc.body, "Store", "Simpan ke tong", Tone.Emerald, () => ResolveWrapper(true), new Vector2(220, 52), Color.white, "ico_trash");
            var r1 = (RectTransform)b1.transform; r1.anchorMin = r1.anchorMax = new Vector2(0.5f, 0.3f); r1.anchoredPosition = new Vector2(-118f, 0f);
            var b2 = UIStyleHelper.CreateButton(mc.body, "Throw", "Buang ke laut", Tone.Crimson, () => ResolveWrapper(false), new Vector2(220, 52), Color.white, "ico_siren");
            var r2 = (RectTransform)b2.transform; r2.anchorMin = r2.anchorMax = new Vector2(0.5f, 0.3f); r2.anchoredPosition = new Vector2(118f, 0f);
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

            int due = EconomyManager.GetCurrentDailyUpkeep(s);
            bool covered = s.money >= due;
            setoranTxt.text = covered ? $"Setoran Rp{due:N0}: cukup" : $"Kurang Rp{due - s.money:N0} dari Rp{due:N0}";
            UIStyleHelper.SetPillTone(setoranTxt, covered ? Tone.Emerald : s.missedTargetStreak > 0 ? Tone.Crimson : Tone.Amber, false);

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
            badgeRep.value.text = ecolabel ? $"{s.reputation} Eko" : $"{s.reputation}";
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
                float barW = 80f + n * 96f + n * 7f + 160f;
                dockWoodRt.sizeDelta = new Vector2(barW, 84f);
                // the left edge stays put: Jual / Toko / Istirahat never jump when Kerja or Sampah appears (tester 2026-12-05)
                float baseW = 80f + 3 * 96f + 3 * 7f + 160f, grow = (barW - baseW) * 0.5f;
                dockWoodRt.anchoredPosition = new Vector2(grow, 0f);
                orbEnergyDock.root.anchoredPosition = new Vector2(grow - (barW * 0.5f + 58f), 4f); // orbs hug the bar
                orbFuelDock.root.anchoredPosition = new Vector2(grow + barW * 0.5f + 58f, 4f);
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
            bool paused = (MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen)
                          || DockExploreController.IsActive; // nothing of the tutorial over the explore view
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
            if (dockBar != null) dockBar.SetActive(!gm.State.IsAtSea && !overlayOpen && !fishing); // not behind a practice round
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
                    if (f.Kind == MinigameKind.Chase)
                    {
                        bool l = steerLeftHeld || (kb != null && (kb.aKey.isPressed || kb.leftArrowKey.isPressed));
                        bool r = steerRightHeld || (kb != null && (kb.dKey.isPressed || kb.rightArrowKey.isPressed));
                        f.Steer = (r ? 1f : 0f) - (l ? 1f : 0f);
                        if (kb != null && kb.spaceKey.wasPressedThisFrame) f.Sentak();
                    }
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
            if (ShowGearTutorialIfNew()) return;
            bool patrolNear = WorldVisualBridge.Instance != null && WorldVisualBridge.Instance.IsPlayerDetectedByPatrol(gm.State.equippedGearId == "gear_bomb_potas_illegal");
            var boatMover = FindAnyObjectByType<BoatMovementAndScouting>();
            string habitatSpeciesId = boatMover != null ? boatMover.GetNearestHabitatSpeciesId() : "";
            if (gm.TryStartCast(patrolNear, habitatSpeciesId) && gm.ActiveFishing.IsActive)
                ShowMinigamePanel(gm.ActiveFishing);
        }

        /// <summary>Opens the minigame panel for the session that just started (a real cast or a practice round).</summary>
        void ShowMinigamePanel(FishingSession f)
        {
            {
                reelHeld = false;
                bool tracking = f.Kind == MinigameKind.Tracking, chase = f.Kind == MinigameKind.Chase;
                steerLeftHeld = steerRightHeld = false;
                mgTrackRoot.SetActive(tracking);
                mgTimingRoot.SetActive(f.Kind == MinigameKind.Timing);
                mgChaseRoot.SetActive(chase);
                if (btnReelLabel != null) btnReelLabel.text = chase ? "Sentak (Spasi)" : "Tarik (Spasi)";
                mgTitleTxt.text = tracking ? "Joran: Putar Gulungan" : chase ? "Tali Troll: Kejar Ikan" : "Pancing Ulur: Hentak 3 Kali"; // the gear picks the minigame
                if (f.Practice) mgTitleTxt.text += " (Latihan)";
                var spc = f.PendingFish != null ? GameDatabase.GetSpecies(f.PendingFish.speciesId) : null;
                mgCenterFish.sprite = UIStyleHelper.GetThumbnail(spc != null ? spc.modelId : "", "ico_fish");
                mgHintTxt.text = (tracking
                    ? "Tahan Spasi: ikan di hijau, emas = sempurna."
                    : chase ? "A/D atau panah: ikuti ikan. Saat ikan menyambar, tekan Spasi berkali-kali sampai bar penuh."
                    : "Spasi saat pelampung di kuning atau hijau, 3 kali. Meleset -1.") // fits two lines with the pull style (QA 2026-12-04)
                    + "\n" + DescribePullStyle(f.CurrentPullStyle)
                    + (f.Practice ? "  |  latihan, tidak bisa gagal" : f.BaitCalm < 0.9f ? "  |  umpan favorit" : f.BaitCalm > 1f ? "  |  tanpa umpan: liar" : "")
                    + (!f.Practice && f.FightStrength > 1.07f ? "  |  ikan besar" : "");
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
                SetArc(mgGoldArc, start + f.GoldStart * RingSpan, f.GoldWidth * RingSpan);
                float th = (start + f.FishPos * RingSpan) * Mathf.Deg2Rad, r = RingD * 0.37f;
                mgFish.anchoredPosition = new Vector2(Mathf.Sin(th) * r, Mathf.Cos(th) * r);
                SetArc(mgProgress, 0f, f.Progress01 * 360f);
                mgProgress.color = f.Progress01 < 0.25f ? UIStyleHelper.ToneColor(Tone.Crimson) : UIStyleHelper.GoldBrass;
            }
            else if (f.Kind == MinigameKind.Chase)
            {
                var cs = ChaseStage.Ensure();
                var spC = f.PendingFish != null ? GameDatabase.GetSpecies(f.PendingFish.speciesId) : null;
                cs.Feed(f, spC != null ? spC.modelId : "");
                if (mgChaseShot.texture != cs.Texture) mgChaseShot.texture = cs.Texture;
                mgChaseProg.anchorMax = new Vector2(Mathf.Clamp01(f.Progress01), 1f);
                mgChaseProgImg.color = f.Progress01 < 0.25f ? UIStyleHelper.ToneColor(Tone.Crimson) : UIStyleHelper.GoldBrass;
                bool cue = f.SurgeActive;
                if (mgChaseCue.gameObject.activeSelf != cue) mgChaseCue.gameObject.SetActive(cue);
                mgChaseSentak.anchorMax = new Vector2(Mathf.Clamp01(f.SentakFill01), 1f);
                mgChaseSentakBack.color = cue ? new Color(0.22f, 0.16f, 0.05f, 0.92f) : new Color(0.04f, 0.07f, 0.10f, 0.55f);
                mgChaseSentakImg.color = f.SentakFill01 > 0.8f ? new Color(0.32f, 0.92f, 0.52f, 1f) : UIStyleHelper.GoldBrass;
                if (cue)
                {
                    mgChaseCue.text = $"Sentak terus!  {Mathf.RoundToInt(f.SentakFill01 * f.SentakNeeded)}/{f.SentakNeeded}";
                    mgChaseCue.transform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 18f));
                }
            }
            else
            {
                var stage = BobberStage.Ensure();
                var spB = f.PendingFish != null ? GameDatabase.GetSpecies(f.PendingFish.speciesId) : null;
                stage.Feed(f, spB != null ? spB.modelId : "");
                if (mgBobberShot.texture != stage.Texture) mgBobberShot.texture = stage.Texture;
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
            if (f == null || !f.IsActive) return;
            if (f.Kind == MinigameKind.Timing) f.PressTiming();
            else if (f.Kind == MinigameKind.Chase) f.Sentak();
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
            measureTitleTxt.text = $"Ukur: {fish.speciesName}";
            measureOpenFrame = Time.frameCount; // the SPACE press that ended the fight must not also record
            measurePanel.SetActive(true);
        }

        void UpdateMeasure(Keyboard kb)
        {
            var st = MeasureStage.Instance;
            if (st == null) return;
            if (kb != null && Time.frameCount > measureOpenFrame + 1)
            {
                if (kb.leftArrowKey.wasPressedThisFrame) st.NudgeTape(-1);
                if (kb.rightArrowKey.wasPressedThisFrame) st.NudgeTape(1);
            }
            // recording is a mouse click on Catat Ukuran only (tester 2026-12-01: SPASI is for fishing, not for agreeing)
            measuredCm = st.TapeCm;
            measureReadTxt.text = $"{measuredCm} cm";
            var r = measureImg.rectTransform.rect;
            var uv = st.HookViewport;
            tapeHandle.anchoredPosition = new Vector2(Mathf.Clamp(uv.x, 0.06f, 0.94f) * r.width, Mathf.Clamp(uv.y, 0.22f, 1f) * r.height - 40f);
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
            catchTitleTxt.text = fish.speciesName;
            catchThumbImg.sprite = UIStyleHelper.GetThumbnail(spec != null ? spec.modelId : "", "ico_fish");
            catchGradeStar.gameObject.SetActive(fish.isPerfect || fish.isGradeA);
            catchSizeTxt.text = $"<color=#F0C04E>Panjang terukur: {measured} cm</color>\nCek batas ukuran dan status perlindungan di Buku Saku, lalu putuskan.";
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

        /// <summary>Pak Haji Sabar's explanation of one minigame (the first-cast tutorial and the shop's Cara main share it).</summary>
        static DialogueLine[] HowToLines(FishingMethod method)
        {
            const string who = "Pak Haji Sabar";
            switch (method)
            {
                case FishingMethod.Rod:
                    return new[]
                    {
                        new DialogueLine("sabar", who, "Joran itu soal gulungan. Lempar dulu, lalu tunggu sampai ikan menyambar umpan."),
                        new DialogueLine("sabar", who, "Busur hijau di lingkaran itu tarikanmu. Tahan Spasi untuk menggeser busur, lepas supaya busur kembali."),
                        new DialogueLine("sabar", who, "Jaga ikan tetap di dalam busur hijau, cincin emas akan penuh. Kalau ikan lepas dari busur terlalu lama, ia kabur."),
                        new DialogueLine("sabar", who, "Ikan besar dan ikan tanpa umpan lebih liar. Umpan favoritnya membuat ikan lebih tenang."),
                        new DialogueLine("sabar", who, "Mau harga tinggi? Jangan biarkan ikan keluar dari busur hijau, dan sering tahan ia di tengah yang emas. Tangkapan sempurna dibayar jauh lebih mahal dan menghemat waktu.")
                    };
                case FishingMethod.Handline:
                    return new[]
                    {
                        new DialogueLine("sabar", who, "Pancing ulur tidak pakai gulungan. Talinya kamu pegang sendiri, jadi yang penting waktu menghentak."),
                        new DialogueLine("sabar", who, "Perhatikan pelampung. Tekan Spasi saat pelampung di kuning atau hijau. Hijau paling bagus."),
                        new DialogueLine("sabar", who, "Tiga hentakan yang kena, ikan naik. Hentakan meleset mengurangi satu hentakan, dan ikan baru lepas setelah tiga kali meleset.")
                    };
                case FishingMethod.Troll:
                    return new[]
                    {
                        new DialogueLine("sabar", who, "Tali troll diseret di belakang perahu. Ikan menyambar umpan buatan, lalu berenang ke kiri dan kanan."),
                        new DialogueLine("sabar", who, "Geser umpan ke bawah ikan dengan A dan D, atau dua tombol bulat di layar. Arus laut ikut mendorong umpanmu."),
                        new DialogueLine("sabar", who, "Kadang ikan menyambar keras. Saat itu tekan Spasi atau tombol Sentak berkali-kali sampai bar di bawah gambar penuh. Alat yang lebih bagus butuh tekanan lebih sedikit."),
                        new DialogueLine("sabar", who, "Kalau bar belum penuh saat ikan berhenti menyambar, tali kendur dan progres berkurang. Kalau umpan lepas dari ikan terlalu lama, ia kabur.")
                    };
            }
            return null;
        }

        /// <summary>True for gear whose minigame can be explained and practised (rod, handline, troll).</summary>
        public static bool HasHowTo(GearDef gear) => gear != null && HowToLines(gear.method) != null;

        /// <summary>Shop "Cara main": the explanation for this gear, then a choice to try a practice round that cannot be lost.</summary>
        public void ShowGearHowTo(GearDef gear)
        {
            var lines = gear != null ? HowToLines(gear.method) : null;
            if (lines == null) return;
            GameEvents.RaiseDialogue(new DialogueRequest
            {
                nodeId = "CARA_MAIN",
                lines = lines,
                choices = new[]
                {
                    new DialogueChoice("Coba latihan (tidak bisa gagal)", () => StartPractice(gear)),
                    new DialogueChoice("Tutup", null)
                }
            });
        }

        /// <summary>A practice round at the dock: the real minigame panel, a calm fish, nothing caught, no energy or bait used.</summary>
        public void StartPractice(GearDef gear)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.ActiveFishing == null || gm.ActiveFishing.IsActive) return;
            if (modals != null) modals.Close();
            if (gm.ActiveFishing.BeginPractice(gear)) ShowMinigamePanel(gm.ActiveFishing);
        }

        /// <summary>First cast with a rod or a handline: Pak Haji Sabar explains that gear's minigame in a few lines,
        /// then the cast goes ahead (Docs/08 bagian 12). Returns true while the explanation is showing.</summary>
        bool ShowGearTutorialIfNew()
        {
            var st = GameManager.Instance.State;
            var gear = GameDatabase.GetGear(st.equippedGearId);
            if (gear == null) return false;
            DialogueLine[] lines;
            string node;
            if (gear.method == FishingMethod.Rod && !st.rodTutorialSeen) { node = "TUTORIAL_JORAN"; lines = HowToLines(FishingMethod.Rod); }
            else if (gear.method == FishingMethod.Handline && !st.handlineTutorialSeen) { node = "TUTORIAL_ULUR"; lines = HowToLines(FishingMethod.Handline); }
            else if (gear.method == FishingMethod.Troll && !st.trollTutorialSeen) { node = "TUTORIAL_TROLL"; lines = HowToLines(FishingMethod.Troll); }
            else return false;

            GameEvents.RaiseDialogue(new DialogueRequest
            {
                nodeId = node,
                lines = lines,
                onComplete = () =>
                {
                    var s = GameManager.Instance.State;
                    if (node == "TUTORIAL_JORAN") s.rodTutorialSeen = true; else if (node == "TUTORIAL_TROLL") s.trollTutorialSeen = true; else s.handlineTutorialSeen = true;
                    SaveManager.Save(s);
                    fightEndFrame = Time.frameCount; // the key that closed the dialogue must not cast as well
                }
            });
            return true;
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
                    new DialogueLine("sabar", who, "Lihat bintik plankton yang hanyut, itu arah arus. Bau umpan terbawa ke hilir, jadi pasang bubu di hulu gerombolan, kira-kira 5 sampai 15 meter."),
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
            string seabed = onCoral ? "<color=#F87171>Karang hidup (bubu akan merusaknya)</color>"
                : nearCoral ? "<color=#FACC15>pasir dekat karang (tali bisa tersangkut)</color>"
                : "<color=#34D399>pasir / lamun (aman)</color>";
            var baitDef = GameDatabase.IsBait(s.activeBaitId) ? GameDatabase.GetShopItem(s.activeBaitId) : null;
            string bait = baitDef != null ? $"{baitDef.name.Replace("Umpan ", "").ToLowerInvariant()} ({baitDef.pickerNote.ToLowerInvariant().Replace("disukai", "menarik")})" : "tanpa umpan (hasil kecil)";
            string text = $"Arus mengalir ke {TrapLogic.CompassName(TrapLogic.CurrentDir(s.day, TrapLogic.MapId))}.\n" +
                          $"Dasar laut: {seabed}.\nUmpan: {bait}.\nBubu terpasang {s.traps.Count}/{gm.TrapCapacity}.";
            if (TrapLogic.IsFarFromDock(drop.x, drop.z))
                text += "\nJauh dari dermaga: bubu yang ditinggal semalam bisa dikosongkan pencuri.";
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
            // a full bubu (3+ fish) is winched up with the derek minigame; its quality decides how many fish slip out
            gm.TrapWinchHandler = (res, done) => TrapWinchUI.Open(hudCanvas.transform, res.fish.Count, done);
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
            var rows = new List<DockModalsController.PickRow>();
            foreach (var b in GameDatabase.ItemsOf("bait"))
            {
                var bait = b;
                int have = s.GetStock(bait.id);
                // every bait stays listed so the player sees what the shop sells; the ones not owned show as "Habis"
                rows.Add(new DockModalsController.PickRow(bait.name, bait.pickerNote, $"Punya {have}", GameDatabase.IconOfItem(bait.id),
                    s.activeBaitId == bait.id, have > 0, () => GameManager.Instance.SetActiveBait(bait.id)));
            }
            rows.Add(new DockModalsController.PickRow("Tanpa umpan", "Ikan lebih lama menyambar", "", "ico_close",
                string.IsNullOrEmpty(s.activeBaitId), true, () => GameManager.Instance.SetActiveBait("")));
            modals.OpenPicker("Pilih Umpan", "Umpan dipakai 1 setiap lemparan dan setiap bubu dipasang.", rows, "ico_bait");
        }

        void OpenMealPicker()
        {
            var s = GameManager.Instance.State;
            var rows = new List<DockModalsController.PickRow>();
            foreach (var m in GameDatabase.ItemsOf("meal"))
            {
                var meal = m;
                int have = s.GetStock(meal.id);
                rows.Add(new DockModalsController.PickRow(meal.name, meal.pickerNote, $"Punya {have}", GameDatabase.IconOfItem(meal.id),
                    false, have > 0, () => EatMeal(meal.id)));
            }
            modals.OpenPicker("Makan", $"Energi {s.energy}/{GameConfig.MaxEnergy}. Makan agar bisa terus melaut sampai malam.", rows, "ico_meal");
        }

        void OpenSellPicker()
        {
            var s = GameManager.Instance.State;
            // Darma makes his offer exactly when it tempts: the hold has fish TPI refuses
            bool offer = !s.story.blackMarketUnlocked && s.day >= GameConfig.DarmaOpenDay
                         && s.storage.Exists(f => f.status != FishLegalStatus.LegalSize);
            if (!s.story.blackMarketUnlocked && !offer) { modals.OpenMarket(false); return; }
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("TPI Resmi", "Lelang ikan legal, harga resmi", "", "ico_anchor", false, true, () => modals.OpenMarket(false)),
                offer
                    ? new DockModalsController.PickRow("Tawaran Juragan Darma", "Ikan yang ditolak TPI dibayar tunai", "", "ico_siren", false, true, OpenDarmaOffer)
                    : new DockModalsController.PickRow("Dermaga Tikus", EconomyManager.IsDarmaLayingLow(s) ? "Darma tiarap: patroli terlalu waspada" : "Pasar gelap Juragan Darma: berisiko", "", "ico_siren", false, true, () => modals.OpenMarket(true))
            };
            modals.OpenPicker("Jual Tangkapan", $"Palka: {s.storage.Count} ekor.", rows, "ico_coin");
        }

        void OpenDarmaOffer()
        {
            var s = GameManager.Instance.State;
            int quote = EconomyManager.GetBlackMarketQuote(s, out int count);
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("Terima tawaran", "Reputasi -10, Kecurigaan +10", "", "ico_coin", false, true,
                    () => { if (EconomyManager.OpenDarmaAccess(s)) modals.OpenMarket(true); }),
                new DockModalsController.PickRow("Tolak", "Jual yang legal di TPI saja", "", "ico_anchor", false, true, () => modals.OpenMarket(false))
            };
            modals.OpenPicker("Tawaran Juragan Darma", $"{count} ekor ditolak TPI. Darma bayar Rp{quote:N0} tunai.", rows, "ico_warn");
        }

        /// <summary>Makan, menunggu, tidur siang dan tidur malam in one place (was three separate dock buttons).</summary>
        void OpenRestPicker()
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            var rows = new List<DockModalsController.PickRow>
            {
                new DockModalsController.PickRow("Tunggu 1 jam", "Waktu berjalan tanpa energi", "", "ico_clock", false, true, () => gm.WaitHours(1f, false)),
                new DockModalsController.PickRow("Tidur siang 2 jam", "+1 Energi", "", "ico_energy", false, true, () => gm.WaitHours(2f, true)),
                new DockModalsController.PickRow("Tidur malam di Penginapan", "Akhiri hari, energi pulih", "", "ico_inn", false, true, () => modals.OpenSleep())
            };
            // one Makan row that opens the same meal menu as Bekal on the boat (was one row per meal pack)
            int meals = 0;
            foreach (var m in GameDatabase.ItemsOf("meal")) meals += s.GetStock(m.id);
            rows.Insert(0, new DockModalsController.PickRow("Makan", "Pilih bekal untuk memulihkan energi", $"Punya {meals}", "ico_meal",
                false, meals > 0, OpenMealPicker));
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
            modals.OpenPicker("Tunggu", $"Sekarang pukul {Mathf.FloorToInt(s.ClockHour):00}:00. Memancing setelah {GameConfig.LastCastHour(s.day):00}:00 butuh Lampu Navigasi.", rows, "ico_clock");
        }

        void EatMeal(string mealId)
        {
            if (GameManager.Instance.UseMeal(mealId)) wrapperPanel.SetActive(true);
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
            bool wasOn = toastBox.activeSelf;
            toastBox.SetActive(true);
            if (wasOn) toastBox.GetComponent<RiseFadeIn>().Replay(); // a new message while one is showing slides up again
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
        public System.Action<Vector2> onMoveUV;   // 0..1 inside the picture (the 3D tape)
        public void OnPointerDown(PointerEventData e) => Move(e);
        public void OnDrag(PointerEventData e) => Move(e);
        void Move(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp))
            {
                onMove?.Invoke(lp.x - rt.rect.xMin);
                onMoveUV?.Invoke(new Vector2((lp.x - rt.rect.xMin) / rt.rect.width, (lp.y - rt.rect.yMin) / rt.rect.height));
            }
        }
    }
}
