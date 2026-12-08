// Maritime wooden modals, all built on one standard card (UIStyleHelper.CreateModalCard: title centred in the header
// strip, round X centred in the strip, padding clear of the frame bolts, click outside to close where allowed):
// sea chart (map select), TPI / black market split view, shop with 4 tabs, open-book Fishdex, small pickers (bait,
// meal, wait), sleep / daily report, dock jobs, NPC dialogue overlay, ending screen and credits roll.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public class DockModalsController : MonoBehaviour
    {
        public static string[] CreditsTeam =
        {
            "Aaron Hans Adiputra",
            "Jermy Eklesia",
            "Gregory Edgard Christian",
            "Maverick Effenberg"
        };
        public static string[] CreditsLecturers =
        {
            "Caecilia Citra Lestari, S.Kom., M.Kom.",
            "Rudi Limantara, S.Kom., M.Kom., CDSS."
        };

        public sealed class PickRow
        {
            public string title, sub, badge, icon;
            public bool selected, enabled;
            public System.Action onPick;
            public PickRow(string title, string sub, string badge, string icon, bool selected, bool enabled, System.Action onPick)
            { this.title = title; this.sub = sub; this.badge = badge; this.icon = icon; this.selected = selected; this.enabled = enabled; this.onPick = onPick; }
        }

        Canvas modalCanvas;
        GameObject panelRoot;
        RectTransform modalCard, modalBody;
        TextMeshProUGUI headerTxt, bodyTxt;
        Image headerIcon, pickerIcon;
        Button closeBtn;
        bool dismissable = true;
        UIStyleHelper.HudBadge hdrMoneyBadge, hdrFuelBadge;
        RectTransform walletRow;

        // Mode 0: standard text + action list
        GameObject stdModeRoot;
        RectTransform contentList;
        ScrollRect listScroll;

        // Mode 1: shop grid
        GameObject shopModeRoot;
        RectTransform shopTabRow, shopGridContent;
        ScrollRect shopGridScroll;
        TextMeshProUGUI shopDescTxt;
        int activeShopTab;
        Transform shopGroup;          // where the next tile of PopulateShopGrid goes (see BeginShopGroup)
        const float ShopGroupW = 3 * 272f + 2 * 14f;
        const string ShopDescDefault = "Arahkan kursor ke barang untuk membaca kegunaan dan status hukumnya.";

        // Mode 2: split showcase (TPI / black market)
        GameObject splitModeRoot;
        RectTransform splitListContent, splitActionBar;
        ScrollRect splitListScroll;
        Image splitShowImg;
        TextMeshProUGUI splitShowTitle, splitShowSub, splitShowTag, splitShowMeta, splitShowFact, splitListHeader, splitEmptyTxt;

        // Mode 3: open book (Fishdex & law)
        GameObject bookModeRoot;
        RectTransform bookTabRow, bookListContent;
        ScrollRect bookListScroll;
        Image bookShowImg;
        TextMeshProUGUI bookShowTitle, bookShowSub, bookShowTag, bookShowFact, bookCountTxt;
        int activeRefFilter;
        string selectedSpeciesId = "";

        // Mode 4: sea chart
        GameObject chartModeRoot;
        RectTransform chartCardsRow, chartStatusRow;

        // Small picker
        GameObject pickerRoot;
        RectTransform pickerCard, pickerList;
        TextMeshProUGUI pickerTitle, pickerSub;

        // Dialogue overlay
        GameObject dialogueRoot;
        Image dlgPortraitImg;
        DialogueCinema dlgCinema;
        TextMeshProUGUI dlgSpeakerTxt, dlgLineTxt;
        RectTransform dlgChoicesCol;
        Button dlgNextBtn;
        TextMeshProUGUI dlgNextLbl;

        // Ending & credits
        GameObject endingRoot, creditsRoot, endFreePlayBtn;
        Sprite endPlanks;
        Color endPlankColor;
        TextMeshProUGUI endTitle, endBody, endCta, endTag, endEco, endRep, endViol, endDebt;
        RectTransform creditsContent;
        float creditsViewH;

        DialogueRequest activeDialogue;
        int dialogueLineIdx;

        // While the day ends, the morning story and the day's random event wait behind the daily report, so the report is
        // read first and nothing replaces it (QA 2026-12-04: the morning dialogue covered the report and hid it after one
        // line; in free play a random event was overwritten by the report).
        bool holdMorning;
        DialogueRequest heldDialogue;
        RandomEventData heldEvent;

        void Awake()
        {
            BuildModalShell();
            BuildPicker();
            BuildDialogueOverlay();
        }

        void OnEnable()
        {
            GameEvents.DialogueRequested += OpenDialogue;
            GameEvents.RandomEventRequested += OpenRandomEvent;
            GameEvents.EndingTriggered += OpenEnding;
            GameEvents.StateChanged += RefreshHeaderBadges;
        }

        void OnDisable()
        {
            GameEvents.DialogueRequested -= OpenDialogue;
            GameEvents.RandomEventRequested -= OpenRandomEvent;
            GameEvents.EndingTriggered -= OpenEnding;
            GameEvents.StateChanged -= RefreshHeaderBadges;
        }

        static RectTransform Box(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        static RectTransform Inset(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = UIStyleHelper.CreatePanel(parent, name, UIStyleHelper.NavyInset, anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            UIStyleHelper.StyleCard(rt, false, UIStyleHelper.NavyInset);
            return rt;
        }

        void BuildModalShell()
        {
            modalCanvas = UIStyleHelper.CreateOverlayCanvas("ModalsCanvas", 20);
            modalCanvas.transform.SetParent(transform, false);

            var mc = UIStyleHelper.CreateModalCard(modalCanvas.transform, "ModalBackdrop", new Vector2(1040f, 660f), "Menu", Close, false, 66f);
            UIStyleHelper.AddBackdropClose(mc.backdrop.gameObject, () => { if (dismissable) Close(); });
            panelRoot = mc.backdrop.gameObject;
            modalCard = mc.card;
            modalBody = mc.body;
            headerTxt = mc.title;
            headerIcon = mc.titleIcon;
            closeBtn = mc.close;

            // money & fuel only where they matter (shop, markets): bottom-right of the card, not in the title strip
            walletRow = Box(modalBody, "Wallet", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-332f, 0f), new Vector2(0f, 44f));
            var wl = UIStyleHelper.AddHorizontalLayout(walletRow.gameObject, 6, 0);
            wl.childAlignment = TextAnchor.MiddleRight;
            wl.childForceExpandWidth = false;
            hdrMoneyBadge = UIStyleHelper.CreateIconBadge(walletRow, "HdrMoney", "badge_coin_stack", Tone.Emerald, new Vector2(184f, 42f));
            hdrFuelBadge = UIStyleHelper.CreateIconBadge(walletRow, "HdrFuel", "ico_fuel", Tone.Ocean, new Vector2(136f, 42f));
            // money and fuel are read-outs, not buttons: flat dark pills with gold figures, no plank or screws (user 2026-12-06)
            UIStyleHelper.FlattenToReadout(hdrMoneyBadge.bg, hdrMoneyBadge.value);
            UIStyleHelper.FlattenToReadout(hdrFuelBadge.bg, hdrFuelBadge.value);

            // ---------------------------------------------------------------- Mode 0: text + centred action list
            stdModeRoot = Box(modalBody, "StdMode", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            bodyTxt = UIStyleHelper.CreateBodyText(stdModeRoot.transform, "Body", "", TextAnchor.MiddleCenter);
            bodyTxt.rectTransform.anchorMin = new Vector2(0f, 1f); bodyTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bodyTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            bodyTxt.rectTransform.offsetMin = new Vector2(16f, -112f);
            bodyTxt.rectTransform.offsetMax = new Vector2(-16f, 0f);
            bodyTxt.enableAutoSizing = true; bodyTxt.fontSizeMin = UIStyleHelper.MinFontFit; bodyTxt.fontSizeMax = UIStyleHelper.BodySize;
            // (audit 2026-12-01: a framed box inside the framed card around one or two buttons looked like a box in a box)
            var listPanel = UIStyleHelper.CreatePanel(stdModeRoot.transform, "ActionList", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            listPanel.offsetMin = Vector2.zero; listPanel.offsetMax = new Vector2(0f, -116f);
            contentList = UIStyleHelper.MakeScrollList(listPanel, 10, 14);
            listScroll = listPanel.GetComponent<ScrollRect>();

            // ---------------------------------------------------------------- Mode 1: shop (4 tabs + grid + description)
            shopModeRoot = Box(modalBody, "ShopMode", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            shopTabRow = Box(shopModeRoot.transform, "ShopTabs", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -52f), Vector2.zero);
            UIStyleHelper.AddHorizontalLayout(shopTabRow.gameObject, 12, 0).childAlignment = TextAnchor.MiddleCenter;

            var tackleBox = UIStyleHelper.CreatePanel(shopModeRoot.transform, "TackleBox", UIStyleHelper.NavyCard, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            tackleBox.offsetMin = new Vector2(0f, 60f); tackleBox.offsetMax = new Vector2(0f, -64f);
            UIStyleHelper.StyleTackleBox(tackleBox, false);
            var gridVp = UIStyleHelper.AddDecor(tackleBox, "Viewport", null, Color.clear);
            gridVp.offsetMin = new Vector2(26, 24); gridVp.offsetMax = new Vector2(-26, -24);
            gridVp.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 36); // a cut-off last row fades: more below
            gridVp.GetComponent<Image>().raycastTarget = true;
            shopGridContent = new GameObject("GridContent").AddComponent<RectTransform>();
            shopGridContent.SetParent(gridVp, false);
            shopGridContent.anchorMin = new Vector2(0, 1); shopGridContent.anchorMax = new Vector2(1, 1);
            shopGridContent.pivot = new Vector2(0.5f, 1);
            shopGridContent.sizeDelta = Vector2.zero;
            // a stack of groups (a heading and a 3-column grid of tiles each), so rods, hand lines, trolls and traps no longer
            // sit in one long mixed grid (user 2026-12-07: "alat dan bbm kelihatan penuh banget dan isinya ga beraturan")
            var vlg = shopGridContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(0, 0, 4, 4);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false; vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false; vlg.childForceExpandHeight = false;
            shopGridContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            shopGridScroll = tackleBox.gameObject.AddComponent<ScrollRect>();
            shopGridScroll.viewport = gridVp;
            shopGridScroll.content = shopGridContent;
            shopGridScroll.horizontal = false;
            shopGridScroll.movementType = ScrollRect.MovementType.Clamped;
            shopGridScroll.scrollSensitivity = 32f;

            shopDescTxt = UIStyleHelper.CreateBodyText(shopModeRoot.transform, "ShopDesc", ShopDescDefault, TextAnchor.MiddleLeft);
            shopDescTxt.rectTransform.anchorMin = new Vector2(0f, 0f); shopDescTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            shopDescTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            shopDescTxt.rectTransform.offsetMin = new Vector2(4f, 0f); shopDescTxt.rectTransform.offsetMax = new Vector2(-340f, 54f);
            shopDescTxt.enableAutoSizing = true; shopDescTxt.fontSizeMin = UIStyleHelper.MinFontFit; shopDescTxt.fontSizeMax = UIStyleHelper.BodySize;

            // ---------------------------------------------------------------- Mode 2: split showcase (TPI / black market)
            splitModeRoot = Box(modalBody, "SplitMode", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            var showWell = Inset(splitModeRoot.transform, "LeftShowcase", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(352f, 0f));
            var frame = UIStyleHelper.CreatePanel(showWell, "Frame", new Color(0.12f, 0.20f, 0.28f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -106f), new Vector2(272f, 144f));
            UIStyleHelper.ApplySprite(frame.GetComponent<Image>(), UIStyleHelper.RoundedSprite);
            splitShowImg = UIStyleHelper.CreateThumbnailImage(frame, "BigThumb", "Fish_Kembung", "ico_fish", 134f);
            splitShowImg.rectTransform.anchorMin = splitShowImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            splitShowImg.rectTransform.sizeDelta = new Vector2(244f, 130f);
            splitShowTitle = UIStyleHelper.CreateHeaderText(showWell, "ShowTitle", "");
            SetTopBand(splitShowTitle.rectTransform, -190f, 38f, 26f);
            splitShowSub = UIStyleHelper.CreateCaptionText(showWell, "ShowSub", "");
            SetTopBand(splitShowSub.rectTransform, -228f, 28f, 26f);
            splitShowTag = UIStyleHelper.CreatePill(showWell, "Tag", "Legal", Tone.Emerald, new Vector2(192f, 34f), true, UIStyleHelper.CaptionSize);
            var stRt = (RectTransform)splitShowTag.transform.parent;
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -276f);
            splitShowMeta = UIStyleHelper.CreateText(showWell, "ShowMeta", "", UIStyleHelper.TextRole.Body, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter);
            UIStyleHelper.SetNumberFace(splitShowMeta);
            SetTopBand(splitShowMeta.rectTransform, -302f, 32f, 26f);
            splitShowFact = UIStyleHelper.CreateBodyText(showWell, "ShowFact", "", TextAnchor.UpperCenter);
            splitShowFact.rectTransform.anchorMin = Vector2.zero; splitShowFact.rectTransform.anchorMax = Vector2.one;
            splitShowFact.rectTransform.offsetMin = new Vector2(28f, 24f); splitShowFact.rectTransform.offsetMax = new Vector2(-28f, -342f);
            splitShowFact.enableAutoSizing = true; splitShowFact.fontSizeMin = UIStyleHelper.MinFontFit; splitShowFact.fontSizeMax = UIStyleHelper.BodySize;

            // right column: summary line on top, list, then the sell button on the left of the wallet
            splitListHeader = UIStyleHelper.CreateText(splitModeRoot.transform, "ListHdr", "", UIStyleHelper.TextRole.H3, UIStyleHelper.GoldBrass, TextAnchor.MiddleLeft);
            splitListHeader.rectTransform.anchorMin = new Vector2(0f, 1f); splitListHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
            splitListHeader.rectTransform.offsetMin = new Vector2(374f, -36f); splitListHeader.rectTransform.offsetMax = new Vector2(-8f, 0f);
            splitListHeader.textWrappingMode = TextWrappingModes.NoWrap;
            var rListPanel = Inset(splitModeRoot.transform, "ListPanel", Vector2.zero, Vector2.one, new Vector2(366f, 62f), new Vector2(0f, -42f));
            splitListContent = UIStyleHelper.MakeScrollList(rListPanel, 8, 12);
            splitListScroll = rListPanel.GetComponent<ScrollRect>();
            splitEmptyTxt = UIStyleHelper.CreateBodyText(rListPanel, "Empty", "Palka kosong. Pergi melaut dulu, lalu jual tangkapan legal di sini.", TextAnchor.MiddleCenter, UIStyleHelper.TextMuted);
            splitEmptyTxt.rectTransform.offsetMin = new Vector2(40f, 40f); splitEmptyTxt.rectTransform.offsetMax = new Vector2(-40f, -40f);
            splitActionBar = Box(splitModeRoot.transform, "ActionBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(366f, 0f), new Vector2(-338f, 54f));
            UIStyleHelper.AddHorizontalLayout(splitActionBar.gameObject, 10, 0).childAlignment = TextAnchor.MiddleLeft;

            // ---------------------------------------------------------------- Mode 3: open book
            bookModeRoot = Box(modalBody, "BookMode", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            bookTabRow = Box(bookModeRoot.transform, "BookTabs", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -46f), new Vector2(-280f, 0f));
            var bkHlg = UIStyleHelper.AddHorizontalLayout(bookTabRow.gameObject, 8, 0);
            bkHlg.childAlignment = TextAnchor.MiddleLeft;
            bookCountTxt = UIStyleHelper.CreateCaptionText(bookModeRoot.transform, "BookCount", "0/18", TextAnchor.MiddleRight, UIStyleHelper.GoldBrass);
            UIStyleHelper.SetNumberFace(bookCountTxt);
            bookCountTxt.rectTransform.anchorMin = new Vector2(1f, 1f); bookCountTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bookCountTxt.rectTransform.pivot = new Vector2(1f, 1f);
            bookCountTxt.rectTransform.sizeDelta = new Vector2(270f, 46f);
            bookCountTxt.rectTransform.anchoredPosition = Vector2.zero;

            var bookSpread = UIStyleHelper.CreatePanel(bookModeRoot.transform, "BookSpread", Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bookSpread.offsetMin = Vector2.zero; bookSpread.offsetMax = new Vector2(0f, -54f);
            UIStyleHelper.ApplySprite(bookSpread.GetComponent<Image>(), UIStyleHelper.OpenBookSprite, Image.Type.Simple);
            bookSpread.GetComponent<Image>().raycastTarget = false;

            var leftPage = Box(bookSpread, "LeftPage", new Vector2(0.05f, 0.07f), new Vector2(0.47f, 0.93f), Vector2.zero, Vector2.zero);
            var specFrame = UIStyleHelper.CreatePanel(leftPage, "SpecimenFrame", new Color(0.76f, 0.69f, 0.55f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(300f, 170f));
            UIStyleHelper.ApplySprite(specFrame.GetComponent<Image>(), UIStyleHelper.RoundedSprite); // rounded frame (tester)
            bookShowImg = UIStyleHelper.CreateThumbnailImage(specFrame, "Fish", "Fish_Kembung", "ico_fish", 156f);
            bookShowImg.rectTransform.anchorMin = bookShowImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bookShowImg.rectTransform.sizeDelta = new Vector2(266f, 154f);
            bookShowTitle = UIStyleHelper.CreateHeaderText(leftPage, "Title", "", TextAnchor.MiddleCenter, UIStyleHelper.InkDark);
            SetTopBand(bookShowTitle.rectTransform, -190f, 40f, 6f);
            bookShowSub = UIStyleHelper.CreateCaptionText(leftPage, "Sci", "", TextAnchor.MiddleCenter, new Color(0.38f, 0.28f, 0.18f));
            SetTopBand(bookShowSub.rectTransform, -230f, 28f, 6f);
            bookShowTag = UIStyleHelper.CreatePill(leftPage, "Tag", "Lm >= 20 cm", Tone.Emerald, new Vector2(236f, 36f), true, UIStyleHelper.CaptionSize);
            var btRt = (RectTransform)bookShowTag.transform.parent;
            btRt.anchorMin = btRt.anchorMax = new Vector2(0.5f, 1f);
            btRt.anchoredPosition = new Vector2(0f, -278f);
            bookShowFact = UIStyleHelper.CreateBodyText(leftPage, "Fact", "", TextAnchor.UpperCenter, UIStyleHelper.InkDark);
            bookShowFact.rectTransform.anchorMin = Vector2.zero; bookShowFact.rectTransform.anchorMax = Vector2.one;
            bookShowFact.rectTransform.offsetMin = new Vector2(10f, 4f); bookShowFact.rectTransform.offsetMax = new Vector2(-10f, -308f);
            bookShowFact.enableAutoSizing = true; bookShowFact.fontSizeMin = UIStyleHelper.MinFontFit; bookShowFact.fontSizeMax = UIStyleHelper.BodySize;

            var rightPage = Box(bookSpread, "RightPage", new Vector2(0.53f, 0.07f), new Vector2(0.95f, 0.93f), Vector2.zero, Vector2.zero);
            var bkListBg = UIStyleHelper.CreatePanel(rightPage, "ListBg", new Color(0.84f, 0.78f, 0.64f, 0.50f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIStyleHelper.ApplySprite(bkListBg.GetComponent<Image>(), UIStyleHelper.RoundedSprite);
            bookListContent = UIStyleHelper.MakeScrollList(bkListBg, 6, 8);
            bookListContent.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            bookListScroll = bkListBg.GetComponent<ScrollRect>();

            // ---------------------------------------------------------------- Mode 4: sea chart
            chartModeRoot = Box(modalBody, "ChartMode", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
            chartStatusRow = Box(chartModeRoot.transform, "Status", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -46f), Vector2.zero);
            var csl = UIStyleHelper.AddHorizontalLayout(chartStatusRow.gameObject, 14, 0);
            csl.childAlignment = TextAnchor.MiddleCenter;
            csl.childForceExpandWidth = false;
            var chartMap = UIStyleHelper.CreatePanel(chartModeRoot.transform, "SeaChart", Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            chartMap.offsetMin = Vector2.zero; chartMap.offsetMax = new Vector2(0f, -56f);
            UIStyleHelper.ApplySprite(chartMap.GetComponent<Image>(), UIStyleHelper.SeaChartSprite, Image.Type.Simple);
            chartMap.GetComponent<Image>().raycastTarget = false;
            chartCardsRow = Box(chartMap, "ZonesRow", Vector2.zero, Vector2.one, new Vector2(30f, 20f), new Vector2(-30f, -20f));
            var chartGrid = chartCardsRow.gameObject.AddComponent<GridLayoutGroup>(); // four seas: a 2 x 2 grid of cards
            chartGrid.cellSize = new Vector2(450f, 236f);
            chartGrid.spacing = new Vector2(20f, 16f);
            chartGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            chartGrid.constraintCount = 2;
            chartGrid.childAlignment = TextAnchor.MiddleCenter;

            panelRoot.SetActive(false);
        }

        static void SetTopBand(RectTransform rt, float top, float height, float side)
        {
            rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(side, top - height);
            rt.offsetMax = new Vector2(-side, top);
        }

        void BuildPicker()
        {
            var mc = UIStyleHelper.CreateModalCard(modalCanvas.transform, "Picker", new Vector2(640f, 420f), "Pilih", ClosePicker, true, 62f);
            pickerRoot = mc.backdrop.gameObject;
            pickerCard = mc.card;
            pickerTitle = mc.title;
            pickerIcon = mc.titleIcon;
            pickerSub = UIStyleHelper.CreateBodyText(mc.body, "Sub", "", TextAnchor.MiddleCenter);
            SetTopBand(pickerSub.rectTransform, 0f, 52f, 0f);
            pickerSub.enableAutoSizing = true; pickerSub.fontSizeMin = UIStyleHelper.MinFontFit; pickerSub.fontSizeMax = UIStyleHelper.BodySize;
            pickerList = Box(mc.body, "List", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, -58f));
            var vl = UIStyleHelper.AddVerticalLayout(pickerList.gameObject, 10, 0);
            vl.childAlignment = TextAnchor.MiddleCenter;
            pickerRoot.SetActive(false);
        }

        void BuildDialogueOverlay()
        {
            var bg = UIStyleHelper.CreatePanel(modalCanvas.transform, "DialogueOverlay", new Color(0.02f, 0.02f, 0.03f, 0.36f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dialogueRoot = bg.gameObject;

            // One dialogue box: the portrait sits inside it, in its own recessed frame, not as a card poking out of the side
            // (user 2026-12-06). Frame 36 px + 14 px air on every side.
            var speechCard = UIStyleHelper.CreatePanel(bg, "SpeechBox", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(980f, 260f));
            UIStyleHelper.StyleCard(speechCard);
            UIStyleHelper.AddSoftShadow(speechCard);
            // clicking anywhere on the speech box goes to the next line (tester 2026-12-01: "Lanjut" belongs in the box)
            var boxBtn = speechCard.gameObject.AddComponent<Button>();
            boxBtn.transition = Selectable.Transition.None;
            boxBtn.onClick.AddListener(AdvanceDialogue);

            var portraitFrame = UIStyleHelper.CreatePanel(speechCard, "PortraitFrame", UIStyleHelper.NavyInset,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(52f, 0f), new Vector2(164f, 164f));
            portraitFrame.pivot = new Vector2(0f, 0.5f);
            UIStyleHelper.StyleCard(portraitFrame, false, UIStyleHelper.NavyInset);
            portraitFrame.GetComponent<Image>().raycastTarget = false;
            // the NPC_ thumbnails are rendered as head-and-shoulders portraits (DLThumbnailRenderer)
            var pMask = UIStyleHelper.CreatePanel(portraitFrame, "PortraitMask", new Color(0.10f, 0.15f, 0.21f, 1f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pMask.offsetMin = new Vector2(8f, 8f); pMask.offsetMax = new Vector2(-8f, -8f);
            pMask.GetComponent<Image>().raycastTarget = false;
            pMask.gameObject.AddComponent<RectMask2D>();
            dlgPortraitImg = UIStyleHelper.CreateThumbnailImage(pMask, "NpcThumb", "NPC_PakSabar", "ico_anchor", 148f);
            dlgPortraitImg.rectTransform.anchorMin = dlgPortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dlgPortraitImg.rectTransform.anchoredPosition = Vector2.zero;

            var namePlaque = UIStyleHelper.CreatePanel(speechCard, "SpeakerPlaque", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(240f, 4f), new Vector2(360f, 48f));
            namePlaque.pivot = new Vector2(0f, 0.5f);
            UIStyleHelper.ApplySprite(namePlaque.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            UIStyleHelper.AddFasteners((RectTransform)namePlaque.transform, UIStyleHelper.PlateKind.Modal, 9f, 12f);
            dlgSpeakerTxt = UIStyleHelper.CreateText(namePlaque, "Speaker", "Pak Haji Sabar", UIStyleHelper.TextRole.H3, UIStyleHelper.Parchment, TextAnchor.MiddleCenter);
            dlgSpeakerTxt.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 0f);
            dlgSpeakerTxt.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, 0f);
            dlgSpeakerTxt.textWrappingMode = TextWrappingModes.NoWrap;
            dlgSpeakerTxt.enableAutoSizing = true; dlgSpeakerTxt.fontSizeMin = UIStyleHelper.MinFontFit; dlgSpeakerTxt.fontSizeMax = UIStyleHelper.H3Size;

            dlgLineTxt = UIStyleHelper.CreateBodyText(speechCard, "Line", "", TextAnchor.UpperLeft);
            dlgLineTxt.rectTransform.offsetMin = new Vector2(252f, 100f);  // room for the Lanjut button below the text
            dlgLineTxt.rectTransform.offsetMax = new Vector2(-52f, -52f);  // clear of the frame, the bolts and the name plaque
            dlgLineTxt.enableAutoSizing = true; dlgLineTxt.fontSizeMin = UIStyleHelper.MinFontFit; dlgLineTxt.fontSizeMax = UIStyleHelper.BodySize;

            dlgNextBtn = UIStyleHelper.CreateButton(speechCard, "Next", "Lanjut", Tone.Ocean, AdvanceDialogue, new Vector2(180f, 44f), Color.white, "ico_arrow_right");
            var nrt = (RectTransform)dlgNextBtn.transform;
            nrt.anchorMin = nrt.anchorMax = new Vector2(1f, 0f);
            nrt.pivot = new Vector2(1f, 0f);
            nrt.anchoredPosition = new Vector2(-52f, 50f);
            dlgNextLbl = dlgNextBtn.transform.Find("Face/Label")?.GetComponent<TextMeshProUGUI>();

            dlgChoicesCol = UIStyleHelper.CreatePanel(bg, "ChoicesCol", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 334f), new Vector2(700f, 230f));   // clear of the speaker plaque that rises above the box
            dlgChoicesCol.pivot = new Vector2(0.5f, 0f);
            dlgChoicesCol.GetComponent<Image>().raycastTarget = false;
            var vlg = UIStyleHelper.AddVerticalLayout(dlgChoicesCol.gameObject, 12, 0);
            vlg.childAlignment = TextAnchor.LowerCenter;

            dlgCinema = dialogueRoot.AddComponent<DialogueCinema>();
            dlgCinema.Init(bg.GetComponent<Image>(), portraitFrame.gameObject, dlgLineTxt, dlgChoicesCol);

            dialogueRoot.SetActive(false);
        }

        static readonly Vector2 BigCard = new Vector2(1040f, 660f);

        void SwitchMode(int mode, bool showWallet = false, bool canDismiss = true, float stdHeight = 0f) // 0=Std, 1=Shop, 2=Split, 3=Book, 4=Chart
        {
            // short text + a few actions get a smaller card instead of a big empty one
            modalCard.sizeDelta = mode == 0 && stdHeight > 0f ? new Vector2(900f, stdHeight) : BigCard;
            stdModeRoot.SetActive(mode == 0);
            shopModeRoot.SetActive(mode == 1);
            splitModeRoot.SetActive(mode == 2);
            bookModeRoot.SetActive(mode == 3);
            chartModeRoot.SetActive(mode == 4);
            walletRow.gameObject.SetActive(showWallet);
            dismissable = canDismiss;
            if (closeBtn != null) closeBtn.gameObject.SetActive(canDismiss);
            RefreshHeaderBadges();
        }

        void RefreshHeaderBadges()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || hdrMoneyBadge == null) return;
            hdrMoneyBadge.value.text = $"Rp{gm.State.money:N0}";
            hdrFuelBadge.value.text = $"{gm.State.fuel}/{GameConfig.MaxFuel}";
        }

        static void ClearChildren(RectTransform parent, ScrollRect scroll = null)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
            if (scroll != null)
            {
                parent.anchoredPosition = Vector2.zero;
                scroll.velocity = Vector2.zero;
            }
        }

        void AddRow(string title, string subtitle, string badge, Tone accent, Tone badgeTone, UnityEngine.Events.UnityAction onClick)
            => UIStyleHelper.CreateRowCard(contentList, title, subtitle, badge, accent, badgeTone, onClick, string.IsNullOrEmpty(subtitle) ? 54f : 64f);

        void AddActionBtn(string label, Color col, UnityEngine.Events.UnityAction onClick, string iconName = "")
        {
            // a row the list can stretch, with a capsule button of a sensible width centred in it
            var row = new GameObject("BtnRow").AddComponent<RectTransform>();
            row.SetParent(contentList, false);
            row.sizeDelta = new Vector2(760f, 52f);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 52f; le.minHeight = 52f;
            var b = UIStyleHelper.CreateButton(row, "Btn", label, UIStyleHelper.ToneOf(col), onClick, new Vector2(460, 52), Color.white, iconName);
            var brt = (RectTransform)b.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0.5f);
            brt.anchoredPosition = Vector2.zero;
        }

        /// <summary>Lifts the windows above the main menu canvas (sort 30) while the main menu is open, so the book opened
        /// from the main menu is not drawn under the logo and the menu list (audit 2026-12-01).</summary>
        public void SetAboveMainMenu(bool above)
        {
            int order = above ? 35 : 20;
            if (modalCanvas != null && modalCanvas.sortingOrder != order) modalCanvas.sortingOrder = order;
        }

        public bool IsPanelOpen => (panelRoot != null && panelRoot.activeSelf) || (pickerRoot != null && pickerRoot.activeSelf);
        public bool IsDialogueOpen => (dialogueRoot != null && dialogueRoot.activeSelf) || waitingScene;
        bool waitingScene; // an acted scene has the screen and the dialogue waits for it

        /// <summary>The story line on screen, for the story camera. False for tutorials and other dialogues.</summary>
        public bool TryGetStoryLine(out string nodeId, out int line, out string npcId)
        {
            nodeId = null; line = 0; npcId = null;
            if (!IsDialogueOpen || activeDialogue == null || !activeDialogue.isStory) return false;
            nodeId = activeDialogue.nodeId;
            line = dialogueLineIdx;
            npcId = activeDialogue.lines[dialogueLineIdx].npcId;
            return true;
        }

        // ---- windows hidden while the main menu is open (they come back when the menu is left)
        bool susDialogue, susPanel, susPicker;
        readonly Queue<DialogueRequest> dialogueQueue = new Queue<DialogueRequest>();

        public void SuspendForMenu()
        {
            susDialogue = IsDialogueOpen;
            susPanel = panelRoot != null && panelRoot.activeSelf;
            susPicker = pickerRoot != null && pickerRoot.activeSelf;
            if (susPanel) panelRoot.SetActive(false);
            if (susPicker) pickerRoot.SetActive(false);
            if (susDialogue) dialogueRoot.SetActive(false);
        }

        public void ResumeAfterMenu()
        {
            if (susDialogue && activeDialogue != null && !IsDialogueOpen) RenderDialogueLine();
            else if (!IsDialogueOpen)
            {
                if (susPanel && !IsPanelOpen) panelRoot.SetActive(true);
                else if (susPicker && !IsPanelOpen) pickerRoot.SetActive(true);
            }
            susDialogue = susPanel = susPicker = false;
            ShowQueuedDialogue(); // a scene left half-way may have a follow-up waiting
        }

        public void DiscardSuspended()
        {
            susDialogue = susPanel = susPicker = waitingScene = false;
            activeDialogue = null;
            dialogueQueue.Clear();
            Close();
        }

        public void Close()
        {
            panelRoot.SetActive(false);
            if (pickerRoot != null) pickerRoot.SetActive(false);
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
        }

        void ClosePicker() => pickerRoot.SetActive(false);

        void Header(string text, string icon, bool important = false)
        {
            headerTxt.text = text;
            UIStyleHelper.SetTitleIcon(headerIcon, icon);
            UIStyleHelper.SetCardImportant(modalCard, important); // hollow frame only for important moments
            UIStyleHelper.ApplyBodyFont(bodyTxt);
        }

        // ------------------------------------------------------------------ Small picker (bait, meal, wait)
        public void OpenPicker(string title, string sub, List<PickRow> rows, string icon = null)
        {
            ClearChildren(pickerList);
            pickerTitle.text = title;
            UIStyleHelper.SetTitleIcon(pickerIcon, icon);
            pickerSub.text = sub;
            int idx = 0;
            foreach (var r in rows)
            {
                var row = r;
                int myIdx = idx++;
                Tone tone = row.selected ? Tone.Emerald : row.enabled ? Tone.Ocean : Tone.Slate;
                string badge = row.selected ? "Dipakai" : row.enabled ? row.badge : "Habis";
                var card = UIStyleHelper.CreateRowCard(pickerList, row.title, row.sub, badge, tone, tone,
                    row.enabled ? () => { ClosePicker(); row.onPick?.Invoke(); } : (UnityEngine.Events.UnityAction)null, 72f);
                card.sizeDelta = new Vector2(560f, 72f);
                card.name = "Pick_" + myIdx; // the tutorial points at picker rows by name
                var ic = UIStyleHelper.CreateIcon(card, "Ico", row.icon, 40f, Color.white);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                ic.rectTransform.anchoredPosition = new Vector2(20f, 0f);
                foreach (var n in new[] { "Title", "Sub" })
                {
                    var t = card.Find(n) as RectTransform;
                    if (t != null) t.offsetMin = new Vector2(72f, t.offsetMin.y);
                }
                var strip = card.Find("Accent");
                if (strip != null) strip.gameObject.SetActive(false);
                if (!row.enabled) card.gameObject.AddComponent<CanvasGroup>().alpha = 0.55f;
            }
            float h = 62f + 22f + 58f + rows.Count * 82f + 44f;
            pickerCard.sizeDelta = new Vector2(660f, Mathf.Clamp(h, 310f, 960f));
            pickerRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Map selection (sea chart)
        public void OpenMapSelect()
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            SwitchMode(4);
            ClearChildren(chartCardsRow);
            ClearChildren(chartStatusRow);
            Header("Peta Pelayaran", "ico_compass");

            // Read-only readouts: dark flat pills (no plank, no rivets) so nobody takes them for buttons (user 2026-12-06)
            Image InfoBadge(Transform parent, string name, string icon, Vector2 size, string value, string tip, out RectTransform root)
            {
                var bd = UIStyleHelper.CreateIconBadge(parent, name, icon, Tone.Slate, size);
                var bg = bd.root.GetComponent<Image>();
                UIStyleHelper.FlattenToReadout(bg, bd.value);
                bd.value.text = value;
                bd.root.GetComponent<Image>().raycastTarget = true; // keep the tooltip working
                UIStyleHelper.AddTooltip(bd.root.gameObject, tip);
                root = bd.root;
                return bg;
            }
            RectTransform rr;
            InfoBadge(chartStatusRow, "Energy", "ico_energy", new Vector2(142f, 44f), $"{s.energy}/{GameConfig.MaxEnergy}", "Energi", out rr);
            InfoBadge(chartStatusRow, "Fuel", "ico_fuel", new Vector2(142f, 44f), $"{s.fuel}/{GameConfig.MaxFuel}", "BBM", out rr);
            InfoBadge(chartStatusRow, "Gear", "ico_rod", new Vector2(320f, 44f), GameDatabase.GetGear(s.equippedGearId)?.name ?? "", "Alat yang terpasang", out rr);

            foreach (var kv in GameDatabase.Maps)
            {
                var def = kv.Value;
                var mState = s.GetMap(def.id);
                int fuel = gm.GetMapFuelCost(def.id);
                bool closed = EcoPopulationManager.IsMapClosed(s, def.id);
                string lockWhy = gm.MapLockReason(def);
                bool locked = lockWhy != null;

                var card = UIStyleHelper.CreatePanel(chartCardsRow, "Zone_" + def.id, UIStyleHelper.NavyCard,
                    Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(450f, 236f));
                UIStyleHelper.StyleBoard(card);
                card.GetComponent<Image>().color = new Color(0.50f, 0.42f, 0.36f, 1f); // darker than its wooden strip
                var strip = UIStyleHelper.AddHeaderStrip(card, 46f);
                var title = UIStyleHelper.CreateHeaderText(strip, "Title", def.name);
                title.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 2f);
                title.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -2f);

                // a photo of the sea itself (captured from its scene), in a dark well
                var well = UIStyleHelper.CreatePanel(card, "Well", new Color(0.06f, 0.10f, 0.14f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f + 98f, -58f - 56f), new Vector2(196f, 112f));
                UIStyleHelper.ApplySprite(well.GetComponent<Image>(), UIStyleHelper.RoundedSprite);
                var photo = UIStyleHelper.CreatePanel(well, "Photo", Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                photo.offsetMin = new Vector2(3f, 3f); photo.offsetMax = new Vector2(-3f, -3f);
                var photoImg = photo.GetComponent<Image>();
                photoImg.raycastTarget = false;
                var photoSprite = Resources.Load<Sprite>("UI/Maps/map_" + def.id);
                if (photoSprite != null) { photoImg.sprite = photoSprite; photoImg.type = Image.Type.Simple; photoImg.preserveAspect = false; }
                else photoImg.color = new Color(0.12f, 0.30f, 0.42f, 1f);
                if (locked || closed) photoImg.color = new Color(0.45f, 0.47f, 0.50f, 1f); // dimmed: not available now

                // right column: read-only facts
                Vector2 colSize = new Vector2(206f, 34f);
                InfoBadge(card, "FuelCost", "ico_fuel", colSize, $"-{fuel}", "BBM pulang-pergi", out var fuelRt);
                fuelRt.anchorMin = fuelRt.anchorMax = new Vector2(1f, 1f);
                fuelRt.anchoredPosition = new Vector2(-16f - 103f, -58f - 17f);
                InfoBadge(card, "Pop", "ico_fish", colSize, $"{mState.population}/{def.maxPopulation}", $"Populasi ikan. Kuota PIT {def.sustainableLimit} ekor per hari", out var popRt);
                popRt.anchorMin = popRt.anchorMax = new Vector2(1f, 1f);
                popRt.anchoredPosition = new Vector2(-16f - 103f, -58f - 17f - 40f);

                var cap = UIStyleHelper.CreateCaptionText(card, "Cap", def.shortNote);
                cap.rectTransform.anchorMin = cap.rectTransform.anchorMax = new Vector2(1f, 1f);
                cap.rectTransform.pivot = new Vector2(1f, 1f);
                cap.rectTransform.sizeDelta = new Vector2(206f, 28f);
                cap.rectTransform.anchoredPosition = new Vector2(-16f, -58f - 84f);
                cap.alignment = TextAlignmentOptions.MidlineLeft;
                cap.textWrappingMode = TextWrappingModes.NoWrap; // one line, never touching the depart button
                cap.enableAutoSizing = true; cap.fontSizeMin = UIStyleHelper.MinFontFit; cap.fontSizeMax = UIStyleHelper.CaptionSize;

                string btnLbl = closed ? $"Tutup (Hari {mState.closedUntilDay})" : locked ? lockWhy : "Berlayar";
                Tone btnTone = (closed || locked) ? Tone.Crimson : Tone.Emerald;
                var mapId = def.id;
                var btn = UIStyleHelper.CreateButton(card, "Depart_" + def.id, btnLbl, btnTone, () =>
                {
                    if (gm.TryDepartToMap(mapId, GameHUDController.LoadUnityScene)) Close();
                }, new Vector2(418f, 44f), Color.white, "ico_sail");
                var brt = (RectTransform)btn.transform;
                brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0f);
                brt.anchoredPosition = new Vector2(0f, 38f);
            }
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Market (split showcase)
        public void OpenMarket(bool blackMarket)
        {
            var s = GameManager.Instance.State;
            SwitchMode(2, true);
            ClearChildren(splitListContent, splitListScroll);
            ClearChildren(splitActionBar);

            Header(blackMarket ? "Dermaga Tikus (Pasar Gelap)" : "TPI Resmi, Lelang Ikan", blackMarket ? "ico_warn" : "ico_anchor");

            int estTotal = 0, legalCount = 0, darmaCount = 0;
            bool layingLow = blackMarket && EconomyManager.IsDarmaLayingLow(s);
            if (blackMarket) estTotal = EconomyManager.GetBlackMarketQuote(s, out darmaCount);
            else
                foreach (var f in s.storage)
                    if (f.status == FishLegalStatus.LegalSize) { estTotal += EconomyManager.GetLegalTpiPrice(s, f); legalCount++; }
            splitListHeader.text = blackMarket
                ? (layingLow ? "Darma tiarap: patroli waspada" : $"Pesanan Darma: {s.darmaFishSoldToday}/{GameConfig.DarmaDailyFishLimit} hari ini")
                : $"Legal: {legalCount}/{s.storage.Count}" + (EconomyManager.HasEcolabelBonus(s) ? "  |  Eko +25%" : "");

            splitEmptyTxt.gameObject.SetActive(s.storage.Count == 0);
            if (s.storage.Count == 0) ShowMarketPlaceholder(blackMarket);
            else
            {
                FishItem first = s.storage[0];
                foreach (var f in s.storage)
                {
                    var fish = f;
                    var sp = GameDatabase.GetSpecies(fish.speciesId);
                    bool legal = fish.status == FishLegalStatus.LegalSize;
                    int price = blackMarket ? EconomyManager.GetBlackMarketPrice(fish) : (legal ? EconomyManager.GetLegalTpiPrice(s, fish) : 0);
                    string badge = price > 0 ? $"Rp{price:N0}" : blackMarket ? "TPI saja" : (fish.status == FishLegalStatus.TooSmall ? "Kecil" : "Dilindungi");
                    Tone t = blackMarket ? (price > 0 ? Tone.Crimson : Tone.Slate) : (legal ? Tone.Emerald : (fish.status == FishLegalStatus.TooSmall ? Tone.Amber : Tone.Crimson));
                    string sub = $"{fish.sizeCm} cm" + (fish.isPerfect ? "  |  Grade-S" : "") + (fish.isGradeA ? "  |  Es" : "");
                    var row = UIStyleHelper.CreateSpeciesRow(splitListContent, sp, badge, sub, t, t, () => PreviewCatchInSplit(fish, blackMarket, s), true, 78f);
                    row.sizeDelta = new Vector2(540f, 78f);
                }
                PreviewCatchInSplit(first, blackMarket, s);
            }

            if (blackMarket)
                UIStyleHelper.CreateButton(splitActionBar, "SellAllBM", layingLow ? "Darma tiarap" : darmaCount == 0 ? "Tak ada pesanan" : $"Jual {darmaCount} (+Rp{estTotal:N0})", layingLow || darmaCount == 0 ? Tone.Slate : Tone.Crimson, () =>
                {
                    EconomyManager.SellAllAtBlackMarket(s);
                    OpenMarket(true);
                }, new Vector2(216, 50), Color.white, "ico_coin");
            else
                UIStyleHelper.CreateButton(splitActionBar, "SellAllTPI", $"Jual legal (+Rp{estTotal:N0})", Tone.Emerald, () =>
                {
                    EconomyManager.SellAllLegalAtTpi(s);
                    OpenMarket(false);
                }, new Vector2(216, 50), Color.white, "ico_coin");

            panelRoot.SetActive(true);
        }

        void ShowMarketPlaceholder(bool blackMarket)
        {
            splitShowImg.sprite = UIStyleHelper.GetIcon("ico_crate");
            splitShowTitle.text = "Palka Kosong";
            splitShowSub.text = blackMarket ? "Juragan Darma menunggu..." : "Tempat Pelelangan Ikan";
            splitShowTag.text = blackMarket ? "Pasar gelap" : "TPI resmi";
            UIStyleHelper.SetPillTone(splitShowTag, blackMarket ? Tone.Crimson : Tone.Emerald, true);
            splitShowMeta.text = "";
            splitShowFact.text = blackMarket
                ? $"Darma hanya membeli yang ditolak TPI, tunai, maksimal {GameConfig.DarmaDailyFishLimit} ekor per hari. Tiap transaksi menaikkan Kecurigaan dan tercatat untuk audit Hari {GameConfig.AuditDay}."
                : "TPI hanya membeli ikan legal (cukup Lm dan tidak dilindungi). Reputasi >= 70 membuka Ekolabel +25%.";
        }

        void PreviewCatchInSplit(FishItem fish, bool blackMarket, GameState s)
        {
            var sp = GameDatabase.GetSpecies(fish.speciesId);
            splitShowImg.sprite = UIStyleHelper.GetThumbnail(sp != null ? sp.modelId : "", "ico_fish");
            splitShowTitle.text = fish.speciesName;
            splitShowSub.text = sp != null ? $"{sp.scientificName}  |  {fish.sizeCm} cm" : $"{fish.sizeCm} cm";

            bool legal = fish.status == FishLegalStatus.LegalSize;
            splitShowTag.text = legal ? "Legal" : (fish.status == FishLegalStatus.TooSmall ? "Terlalu kecil" : "Dilindungi");
            UIStyleHelper.SetPillTone(splitShowTag, legal ? Tone.Emerald : (fish.status == FishLegalStatus.TooSmall ? Tone.Amber : Tone.Crimson), true);

            int price = blackMarket ? EconomyManager.GetBlackMarketPrice(fish) : (legal ? EconomyManager.GetLegalTpiPrice(s, fish) : 0);
            string grade = fish.isPerfect ? " (Grade-S)" : fish.isGradeA ? " (Es)" : "";
            splitShowMeta.text = price > 0 ? $"Rp{price:N0}" + grade : blackMarket ? "Jual di TPI" : "Tidak diterima TPI";
            splitShowFact.text = sp != null ? sp.educationalFact : "";
        }

        // ------------------------------------------------------------------ Shop: Alat, Umpan, Makanan, BBM, Kapal
        public void OpenShop()
        {
            SwitchMode(1, true);
            Header("Toko Pancing & SPBUN", "ico_shop");
            BuildShopTabs();
            PopulateShopGrid();
            panelRoot.SetActive(true);
        }

        void BuildShopTabs()
        {
            ClearChildren(shopTabRow);
            AddShopTabBtn(0, "ico_rod", "Alat");
            AddShopTabBtn(1, "ico_bait", "Umpan");
            AddShopTabBtn(2, "ico_meal", "Makanan");
            AddShopTabBtn(3, "ico_fuel", "BBM");
            AddShopTabBtn(4, "ico_crate", "Kapal");
        }

        void AddShopTabBtn(int tabIdx, string icon, string label)
        {
            bool active = activeShopTab == tabIdx;
            UIStyleHelper.CreateButton(shopTabRow, "Tab_" + tabIdx, label, active ? Tone.Emerald : Tone.Slate, () =>
            {
                activeShopTab = tabIdx;
                BuildShopTabs();
                PopulateShopGrid();
            }, new Vector2(164f, 46f), Color.white, icon);
        }

        void AttachShopHint(RectTransform tile, string text)
        {
            if (tile == null || shopDescTxt == null) return;
            var hc = tile.gameObject.GetComponent<HoverCallback>() ?? tile.gameObject.AddComponent<HoverCallback>();
            hc.onEnter = () => shopDescTxt.text = text;
            hc.onExit = () => shopDescTxt.text = ShopDescDefault;
        }

        /// <summary>Starts a group of shop tiles: a gold heading (when titled) and a left-aligned 3-column grid.
        /// Tiles are created into <see cref="shopGroup"/> afterwards.</summary>
        void BeginShopGroup(string title)
        {
            if (!string.IsNullOrEmpty(title))
            {
                var head = UIStyleHelper.CreateBodyText(shopGridContent, "GroupTitle", title, TextAnchor.LowerLeft, UIStyleHelper.GoldBrass);
                head.rectTransform.sizeDelta = new Vector2(ShopGroupW, 34f);
                head.textWrappingMode = TextWrappingModes.NoWrap;
                var le = head.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = 34f; le.preferredWidth = ShopGroupW;
            }
            var go = new GameObject("Group");
            go.transform.SetParent(shopGridContent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(ShopGroupW, 152f);
            var g = go.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(272f, 152f);
            g.spacing = new Vector2(14f, 14f);
            g.padding = new RectOffset(0, 0, 0, 8);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            g.childAlignment = TextAnchor.UpperLeft;
            shopGroup = rt;
        }

        void AddConsumableTile(GameState s, string itemId, int owned)
        {
            var it = GameDatabase.GetShopItem(itemId);
            if (it == null) return;
            bool isGuide = it.id == "cons_guide_kkp";
            bool done = isGuide && s.hasPocketGuide;
            string title = owned > 0 ? $"{it.name} ({owned})" : it.name;
            var tile = UIStyleHelper.CreateItemTile(shopGroup, "Item_" + it.id, title,
                UIStyleHelper.GetIcon(!string.IsNullOrEmpty(it.iconKey) ? it.iconKey : UIStyleHelper.GetShopItemIconName(it.id)),
                done ? "Dimiliki" : $"Rp{it.price:N0}", done ? Tone.Emerald : Tone.Amber, done, done,
                done ? (UnityEngine.Events.UnityAction)null : () => { EconomyManager.BuyShopItem(s, it.id); PopulateShopGrid(); });
            AttachShopHint(tile, it.description + (owned > 0 ? $" Kamu punya {owned}." : ""));
        }

        void AddGearTile(GameState s, GearDef g)
        {
            bool owned = g.category != GearCategory.Destructive && s.HasGear(g.id);
            bool equipped = s.equippedGearId == g.id;
            bool illegal = g.category == GearCategory.NetIllegal || g.category == GearCategory.Destructive;
            bool trap = g.category == GearCategory.Trap;
            if (trap && s.trapsLost > 0) owned = false;
            // bomb packs are used up: the tile keeps its price (buy another) and shows how many are left
            bool packs = g.category == GearCategory.Destructive;
            string badge = equipped && !packs ? "Terpasang" : owned ? (trap ? "Dimiliki" : "Pasang") : $"Rp{g.price:N0}";
            Tone bt = equipped && !packs ? Tone.Emerald : owned ? Tone.Ocean : (illegal ? Tone.Crimson : Tone.Amber);
            var gear = g;
            string title = packs && s.bombPacks > 0 ? gear.name.Replace("(1 Pak)", $"({s.bombPacks} pak)") : gear.name;
            var gearTile = UIStyleHelper.CreateItemTile(shopGroup, "Gear_" + gear.id, title,
                UIStyleHelper.GetGearSprite(gear.id, gear.iconKey), badge, bt, equipped, owned,
                () => { EconomyManager.BuyGear(s, gear.id); PopulateShopGrid(); });
            AttachShopHint(gearTile, gear.description);
            if (GameHUDController.HasHowTo(gear)) // "?" = Cara main: the explanation and a practice round (no loss, no cost)
            {
                var how = UIStyleHelper.CreateButton(gearTile, "HowTo", "?", Tone.Ocean,
                    () => GameHUDController.Instance.ShowGearHowTo(gear), new Vector2(38f, 38f));
                var hrt = (RectTransform)how.transform;
                hrt.anchorMin = hrt.anchorMax = Vector2.zero;
                hrt.pivot = Vector2.zero;
                hrt.anchoredPosition = new Vector2(8f, 8f);
                AttachShopHint(hrt, $"Cara main {gear.name}: penjelasan Pak Haji Sabar dan latihan yang tidak bisa gagal, tanpa energi atau umpan.");
            }
        }

        void PopulateShopGrid()
        {
            if (shopDescTxt != null) shopDescTxt.text = ShopDescDefault;
            var s = GameManager.Instance.State;
            ClearChildren(shopGridContent, shopGridScroll);
            RefreshHeaderBadges();

            if (activeShopTab == 0)
            {
                // gears grouped by how they catch fish, cheapest first inside a group
                var gears = new List<GearDef>(GameDatabase.Gears);
                gears.Sort((x, y) => x.price != y.price ? x.price.CompareTo(y.price) : string.CompareOrdinal(x.name, y.name));
                var groups = new[]
                {
                    new KeyValuePair<string, FishingMethod[]>("Joran", new[] { FishingMethod.Rod }),
                    new KeyValuePair<string, FishingMethod[]>("Pancing ulur", new[] { FishingMethod.Handline }),
                    new KeyValuePair<string, FishingMethod[]>("Pancing tonda", new[] { FishingMethod.Troll }),
                    new KeyValuePair<string, FishingMethod[]>("Bubu", new[] { FishingMethod.Trap }),
                    new KeyValuePair<string, FishingMethod[]>("Alat terlarang", new[] { FishingMethod.Net, FishingMethod.Bomb })
                };
                foreach (var grp in groups)
                {
                    var members = gears.FindAll(g => System.Array.IndexOf(grp.Value, g.method) >= 0 && !(g.requiresBlackMarket && !s.story.blackMarketUnlocked));
                    if (members.Count == 0) continue;
                    BeginShopGroup(grp.Key);
                    foreach (var g in members) AddGearTile(s, g);
                }
            }
            else if (activeShopTab == 1)
            {
                BeginShopGroup(null);
                foreach (var b in GameDatabase.ItemsOf("bait")) AddConsumableTile(s, b.id, s.GetStock(b.id));
            }
            else if (activeShopTab == 2)
            {
                BeginShopGroup(null);
                foreach (var m in GameDatabase.ItemsOf("meal")) AddConsumableTile(s, m.id, s.GetStock(m.id));
            }
            else if (activeShopTab == 3)
            {
                int fuelPrice = EconomyManager.GetCurrentFuelPrice(s);
                BeginShopGroup("BBM dan perbekalan");
                var fuelTile = UIStyleHelper.CreateItemTile(shopGroup, "Tile_Fuel", "+5 BBM SPBUN",
                    UIStyleHelper.GetIcon("item_fuel"), $"Rp{fuelPrice * 5:N0}", Tone.Amber, false, false,
                    () => { EconomyManager.BuyFuel(s, 5); PopulateShopGrid(); });
                AttachShopHint(fuelTile, $"Isi 5 liter BBM (Rp{fuelPrice:N0} per liter). Terumbu Karang butuh 5, Laut Lepas lebih banyak.");

                AddConsumableTile(s, "cons_ice_block", s.GetStock("cons_ice_block"));
                AddConsumableTile(s, "cons_guide_kkp", 0);

                if (s.tengkulakDebt > 0)
                {
                    BeginShopGroup("Utang");
                    var debtTile = UIStyleHelper.CreateItemTile(shopGroup, "Tile_Debt", $"Cicil Utang ({s.tengkulakDebt / 1000}K)",
                        UIStyleHelper.GetIcon("badge_coin_stack"), $"Rp{GameConfig.DebtInstalment:N0}", Tone.Amber, false, false,
                        () => { EconomyManager.PayDarmaDebt(s, GameConfig.DebtInstalment); PopulateShopGrid(); });
                    AttachShopHint(debtTile, $"Cicil utang ke Juragan Darma Rp{GameConfig.DebtInstalment:N0}. Utang lunas membuka akhir cerita terbaik.");
                }
            }
            else
            {
                BeginShopGroup(null);
                if (s.hullDamage > 0)
                {
                    int cost = EconomyManager.RepairCost(s);
                    var rep = UIStyleHelper.CreateItemTile(shopGroup, "Tile_Repair", $"Perbaiki Lambung ({s.hullDamage}%)",
                        UIStyleHelper.GetIcon("ico_work"), $"Rp{cost:N0}", Tone.Crimson, false, false,
                        () => { EconomyManager.RepairBoat(s); PopulateShopGrid(); });
                    AttachShopHint(rep, $"Bengkel dermaga menambal lambung yang rusak karena tabrakan. Kapal rusak lebih lambat, dan di atas {GameConfig.HullBlocksDepartAt}% tidak boleh melaut.");
                }
                foreach (var item in GameDatabase.ShopItems)
                {
                    if (item.category == ShopItemCategory.Consumable) continue;
                    bool owned = s.HasUpgrade(item.id) || s.HasDecoration(item.id);
                    var it = item;
                    var upgTile = UIStyleHelper.CreateItemTile(shopGroup, "Upg_" + it.id, it.name,
                        UIStyleHelper.GetIcon(UIStyleHelper.GetShopItemIconName(it.id)),
                        owned ? "Terpasang" : $"Rp{it.price:N0}", owned ? Tone.Emerald : Tone.Amber, owned, owned,
                        owned ? (UnityEngine.Events.UnityAction)null : () => { EconomyManager.BuyShopItem(s, it.id); PopulateShopGrid(); });
                    AttachShopHint(upgTile, it.description);
                }
            }
        }

        // ------------------------------------------------------------------ Sleep & daily report
        public void OpenSleep()
        {
            var s = GameManager.Instance.State;
            int upkeep = EconomyManager.GetCurrentDailyUpkeep(s);
            var outcome = EconomyManager.GetSleepOutcome(s);
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            SwitchMode(0, false, true, outcome == SleepOutcome.Broke ? 460f : 380f);
            Header($"Penginapan, Akhir Hari {s.day}", "ico_inn");

            if (outcome == SleepOutcome.Paid)
            {
                string owed = s.arrears > 0 ? $" (termasuk tunggakan Rp{s.arrears:N0})" : "";
                string next = s.day < GameConfig.CampaignDays && !s.story.freePlay ? $" Besok malam Rp{EconomyManager.GetDailyTarget(s.day + 1):N0}." : "";
                bodyTxt.text = $"Setoran hari ini: Rp{upkeep:N0}{owed}. Energi pulih penuh.{next}";
                AddActionBtn($"Istirahat, lanjut ke Hari {s.day + 1} (-Rp{upkeep:N0})", UIStyleHelper.ToneColor(Tone.Amber), () => SleepNow(false), "ico_inn");
            }
            else if (outcome == SleepOutcome.Short)
            {
                string warn = s.day < GameConfig.CampaignDays && !s.story.freePlay
                    ? " Sisanya jadi tunggakan plus denda. Kurang lagi besok malam, penagih datang." : "";
                bodyTxt.text = $"Setoran Rp{upkeep:N0}, uangmu Rp{s.money:N0}. Energi besok hanya {GameConfig.EmergencyRestEnergy}/{GameConfig.MaxEnergy}.{warn}";
                AddActionBtn($"Istirahat darurat (Energi {GameConfig.EmergencyRestEnergy}/{GameConfig.MaxEnergy})", UIStyleHelper.ToneColor(Tone.Ocean), () => SleepNow(true), "ico_inn");
            }
            else
            {
                bodyTxt.text = $"Dua malam setoran tidak terbayar: perlu Rp{upkeep:N0}, uangmu Rp{s.money:N0}. Penagih menunggu. Tutup jendela ini kalau masih bisa mencari uang.";
                if (!s.darmaBailoutUsed)
                    AddActionBtn($"Ambil talangan Darma (utang +Rp{EconomyManager.GetBailoutDebt(s):N0})", UIStyleHelper.ToneColor(Tone.Crimson),
                        () => { if (EconomyManager.TakeDarmaBailout(s)) SleepNow(false); }, "ico_coin");
                AddActionBtn("Menyerah: perahu disita", UIStyleHelper.ToneColor(Tone.Slate),
                    () => GameEvents.RaiseEnding(EndingEvaluator.Bankrupt(s)), "ico_warn");
            }
            panelRoot.SetActive(true);
        }

        void SleepNow(bool emergency)
        {
            var gm = GameManager.Instance;
            int finishedDay = gm.State.day;
            bool endingBefore = gm.State.story.endingShown;
            heldDialogue = null; heldEvent = null;
            holdMorning = true;
            List<DailyZoneRecoverySummary> rep;
            try { rep = gm.EndDayAndSleep(emergency); }
            finally { holdMorning = false; }

            // the report shows unless the campaign ending just opened (in free play endingShown stays true from before)
            bool endingNow = !endingBefore && gm.State.story.endingShown;
            if (rep == null || endingNow) { heldDialogue = null; heldEvent = null; if (rep == null) Close(); return; }
            ShowDailyReport(finishedDay, rep);
        }

        void ReleaseMorning()
        {
            var d = heldDialogue;
            var e = heldEvent;
            heldDialogue = null; heldEvent = null;
            Close();
            if (d != null)
            {
                if (e != null) { var cb = d.onComplete; d.onComplete = () => { cb?.Invoke(); OpenRandomEvent(e); }; }
                OpenDialogue(d);
            }
            else if (e != null) OpenRandomEvent(e);
        }

        void ShowDailyReport(int finishedDay, List<DailyZoneRecoverySummary> summary)
        {
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            SwitchMode(0, false, false, 560f); // closed only through Mulai Hari Baru, which brings in the morning
            Header($"Laporan Ekologi Hari {finishedDay}", "ico_leaf", true);
            UIStyleHelper.ApplyDocumentFont(bodyTxt); // a typed report
            var s = GameManager.Instance.State;
            bodyTxt.text = $"Eco keseluruhan {EcoPopulationManager.CalculateEcoPercent(s)}%  |  Reputasi {s.reputation}/100";
            if (summary != null)
                foreach (var z in summary)
                {
                    Tone t = z.nextPop >= z.maxPop * 0.65f ? Tone.Emerald : Tone.Amber;
                    var r = AddRowRet(z.mapName, $"Populasi {z.prevPop} -> {z.nextPop}/{z.maxPop} (+{z.recoveredDelta})", $"Sampah {z.trashCount}", t, z.trashCount > 0 ? Tone.Crimson : Tone.Emerald);
                    r.sizeDelta = new Vector2(760f, 64f);
                }
            AddActionBtn("Mulai Hari Baru", UIStyleHelper.ToneColor(Tone.Emerald), ReleaseMorning, "ico_play");
            panelRoot.SetActive(true);
        }

        RectTransform AddRowRet(string title, string sub, string badge, Tone accent, Tone badgeTone)
            => UIStyleHelper.CreateRowCard(contentList, title, sub, badge, accent, badgeTone, null, 64f);

        // dock jobs: each pays differently (tester: "banyak pilihan kerja, tapi sama semua hasilnya")
        public void OpenHarborHelper()
        {
            var s = GameManager.Instance.State;
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            SwitchMode(0, false, true, 540f);
            Header("Kerja Tambahan Dermaga", "ico_work");
            bodyTxt.text = "Satu pekerjaan per hari, tanpa energi. Pilih yang paling kamu butuhkan.";
            UnityEngine.Events.UnityAction a1 = () => { EconomyManager.CompleteHarborHelper(s, "Sortir peti ikan TPI", 12000, 1, 2f, 0, 0); Close(); };
            UnityEngine.Events.UnityAction a2 = () => { EconomyManager.CompleteHarborHelper(s, "Bersih-bersih pantai", 8000, 5, 2f, 0, 1); Close(); };
            UnityEngine.Events.UnityAction a3 = () => { EconomyManager.CompleteHarborHelper(s, "Bantu Pak Sabar", 6000, 2, 1f, 2, 0); Close(); };
            AddRowRet2("Sortir Peti Ikan TPI", "Paling banyak uang, makan waktu 2 jam", "+Rp12.000", Tone.Emerald, a1);
            AddRowRet2("Bersih-bersih Pantai", "+5 Reputasi, sampah di Terumbu Karang berkurang, 2 jam", "+Rp8.000", Tone.Ocean, a2);
            AddRowRet2("Bantu Pak Sabar", "+2 Reputasi dan 2 umpan udang gratis, 1 jam", "+Rp6.000", Tone.Amber, a3);
            panelRoot.SetActive(true);
        }

        void AddRowRet2(string title, string sub, string badge, Tone tone, UnityEngine.Events.UnityAction onClick)
        {
            var r = UIStyleHelper.CreateRowCard(contentList, title, sub, badge, tone, Tone.Emerald, onClick, 72f);
            r.sizeDelta = new Vector2(780f, 72f);
        }

        // ------------------------------------------------------------------ Reference / Fishdex (open book)
        public void OpenReference()
        {
            SwitchMode(3);
            Header("Buku Saku Hukum & Fishdex", "ico_book");
            UIStyleHelper.SetCardLeather(modalCard);
            BuildBookTabs();
            PopulateBookFishdex();
            panelRoot.SetActive(true);
        }

        /// <summary>Opens the book on one species (from the catch card: "Cek buku saku").</summary>
        public void OpenReferenceAt(string speciesId)
        {
            activeRefFilter = 0;
            selectedSpeciesId = speciesId ?? "";
            OpenReference();
        }

        void BuildBookTabs()
        {
            ClearChildren(bookTabRow);
            AddBookTabBtn(0, "Semua");
            AddBookTabBtn(1, "Karang");
            AddBookTabBtn(2, "Laut lepas");
            AddBookTabBtn(3, "Dilindungi");
        }

        void AddBookTabBtn(int idx, string label)
        {
            UIStyleHelper.CreateButton(bookTabRow, "BkF_" + idx, label, activeRefFilter == idx ? Tone.Emerald : Tone.Slate, () =>
            {
                activeRefFilter = idx;
                BuildBookTabs();
                PopulateBookFishdex();
            }, new Vector2(150f, 42f));
        }

        void PopulateBookFishdex()
        {
            var s = GameManager.Instance.State;
            ClearChildren(bookListContent, bookListScroll);
            bookCountTxt.text = $"Tercatat {s.fishdex.Count}/{GameDatabase.Species.Count} spesies";

            SpeciesDef first = null;
            var filtered = new List<SpeciesDef>();
            foreach (var sp in GameDatabase.Species)
            {
                bool banned = sp.isProtected || sp.isCitesRestricted;
                if (activeRefFilter == 1 && sp.mapId != "coral_reef") continue;
                if (activeRefFilter == 2 && sp.mapId != "open_sea") continue;
                if (activeRefFilter == 3 && !banned) continue;
                filtered.Add(sp);
                if (first == null) first = sp;
            }
            if (first != null && !filtered.Exists(x => x.id == selectedSpeciesId)) selectedSpeciesId = first.id;

            foreach (var spec in filtered)
            {
                var sp = spec;
                var fx = s.fishdex.Find(e => e.speciesId == sp.id);
                bool banned = sp.isProtected || sp.isCitesRestricted;
                // short badge for the narrow list column; the left page spells the rule out in full
                string badge = sp.isProtected ? "Dilindungi" : sp.isCitesRestricted ? "CITES II"
                             : sp.sizeIsLegalMinimum ? $"Min {sp.minLegalSizeCm} cm" : $"Lm {sp.minLegalSizeCm} cm"; // short: the page on the left spells out ">="
                string rec = fx != null ? $"{fx.caughtCount}x, rekor {fx.bestSizeCm} cm" : "Belum tercatat";
                Tone t = banned ? Tone.Crimson : Tone.Emerald;
                UIStyleHelper.CreateBookSpeciesRow(bookListContent, sp, badge, rec, t, t, () =>
                {
                    selectedSpeciesId = sp.id;
                    PopulateBookFishdex();
                }, selectedSpeciesId == sp.id);
            }

            if (first != null)
            {
                var target = GameDatabase.GetSpecies(selectedSpeciesId) ?? first;
                PreviewSpeciesInBook(target);
                // scroll the list to the open species (opened from the catch card it can be far down the list)
                int idx = filtered.FindIndex(x => x.id == target.id);
                Canvas.ForceUpdateCanvases();
                if (filtered.Count > 1 && idx >= 0) bookListScroll.verticalNormalizedPosition = 1f - idx / (float)(filtered.Count - 1);
            }
        }

        void PreviewSpeciesInBook(SpeciesDef sp)
        {
            selectedSpeciesId = sp.id;
            bool isReef = sp.mapId == "coral_reef";
            bookShowImg.sprite = UIStyleHelper.GetThumbnail(sp.modelId, "ico_fish");
            bookShowTitle.text = sp.localName;
            bookShowSub.text = $"<i>{sp.scientificName}</i>  |  {(isReef ? "Terumbu Karang" : "Laut Lepas")}";
            bool banned = sp.isProtected || sp.isCitesRestricted;
            bookShowTag.text = sp.isProtected ? "Dilindungi penuh" : sp.isCitesRestricted ? "CITES Appendix II" : $"{sp.SizeRuleShort} >= {sp.minLegalSizeCm} cm";
            UIStyleHelper.StyleBookTag(bookShowTag, banned ? Tone.Crimson : Tone.Emerald);
            bookShowFact.text = (banned ? "<color=#7A201A>Wajib dilepas kembali ke laut.</color> " : $"<color=#185C3A>Lepas bila lebih pendek dari {sp.minLegalSizeCm} cm.</color> ") + sp.educationalFact;
        }

        // ------------------------------------------------------------------ Dialogue & random event
        void OpenDialogue(DialogueRequest req)
        {
            if (holdMorning) { heldDialogue = req; return; }
            // a second dialogue waits for the first one instead of replacing it (its choices would be lost for good)
            if (waitingScene || (IsDialogueOpen && activeDialogue != null && activeDialogue != req)) { dialogueQueue.Enqueue(req); return; }
            susDialogue = false;
            activeDialogue = req;
            dialogueLineIdx = 0;
            if (req.isStory && CutscenePlayer.Has(req.nodeId))
            {
                // the event is acted out first; its words then come up over the last picture
                Close();
                waitingScene = true;
                if (CutscenePlayer.Play(req.nodeId, () => OpeningSceneDone(req), true, () => OpeningSceneDone(req))) return;
                waitingScene = false;
            }
            RenderDialogueLine();
        }

        static bool MainMenuUp => MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsMainMenuOpen;

        void OpeningSceneDone(DialogueRequest req)
        {
            if (!waitingScene || activeDialogue != req) return;
            waitingScene = false;
            if (MainMenuUp) susDialogue = true; // comes back when the menu is left
            else RenderDialogueLine();
        }

        /// <summary>The choice is made: act out what follows. Returns false when there is nothing to act.</summary>
        bool PlayChoiceScene(string scene)
        {
            if (!CutscenePlayer.Has(scene))
            {
                CutscenePlayer.Release();
                return false;
            }
            activeDialogue = null; // the choice is spent: it must not come back after a visit to the menu
            waitingScene = true;
            if (CutscenePlayer.Play(scene, null, false, ChoiceSceneDone)) return true; // only once the world is back
            waitingScene = false;
            return false;
        }

        void ChoiceSceneDone()
        {
            if (!waitingScene) return;
            waitingScene = false;
            if (!MainMenuUp) ShowQueuedDialogue();
        }

        void RenderDialogueLine()
        {
            if (activeDialogue == null || activeDialogue.lines.Length == 0) { Close(); return; }
            panelRoot.SetActive(false);
            pickerRoot.SetActive(false);

            var line = activeDialogue.lines[dialogueLineIdx];
            dlgSpeakerTxt.text = line.speaker;
            dlgLineTxt.text = line.text;
            dlgPortraitImg.sprite = UIStyleHelper.GetNpcPortrait($"{line.npcId} {line.speaker}");

            ClearChildren(dlgChoicesCol);
            bool isLast = dialogueLineIdx >= activeDialogue.lines.Length - 1;
            bool hasChoices = isLast && activeDialogue.choices != null && activeDialogue.choices.Length > 0;
            // "Lanjut" / "Mengerti" live inside the speech box; only real choices get their own buttons above it
            dlgNextBtn.gameObject.SetActive(!hasChoices);
            if (dlgNextLbl != null) dlgNextLbl.text = isLast ? "Mengerti" : "Lanjut";
            if (hasChoices)
                foreach (var c in activeDialogue.choices)
                {
                    var choice = c;
                    UIStyleHelper.CreateButton(dlgChoicesCol, "Choice", choice.label, Tone.Emerald,
                        () =>
                        {
                            Close();
                            bool acting = activeDialogue != null && activeDialogue.isStory && PlayChoiceScene(choice.scene);
                            choice.onPick?.Invoke(); // saved at once; a follow-up dialogue waits for the scene
                            if (!acting) ShowQueuedDialogue();
                        }, new Vector2(DialogueCinema.ChoiceWidth(activeDialogue.isStory), 48), Color.white, "ico_check");
                }

            dialogueRoot.SetActive(true);
            dlgCinema.Show(activeDialogue.isStory);
        }

        void AdvanceDialogue()
        {
            if (activeDialogue == null) return;
            if (dlgCinema.FinishTyping()) return; // first click shows the whole line
            bool isLast = dialogueLineIdx >= activeDialogue.lines.Length - 1;
            if (!isLast) { dialogueLineIdx++; GameEvents.RaiseSfx(SfxType.Click); RenderDialogueLine(); return; }
            if (activeDialogue.choices != null && activeDialogue.choices.Length > 0) return; // must pick one
            var cb = activeDialogue.onComplete;
            Close();
            cb?.Invoke();
            ShowQueuedDialogue();
        }

        void ShowQueuedDialogue()
        {
            if (IsDialogueOpen || IsPanelOpen || holdMorning) return;
            while (dialogueQueue.Count > 0)
            {
                var next = dialogueQueue.Dequeue();
                if (next != null && next.lines != null && next.lines.Length > 0) { OpenDialogue(next); return; }
            }
        }

        void OpenRandomEvent(RandomEventData evt)
        {
            if (evt == null) return;
            if (holdMorning) { heldEvent = evt; return; }
            SwitchMode(0, false, false, 430f); // a choice is required: no X, no click-outside
            ClearChildren(contentList, listScroll);
            Header(evt.title, "ico_warn", true);
            UIStyleHelper.ApplyDocumentFont(bodyTxt); // reads like a radio / harbour notice
            bodyTxt.text = evt.description;
            // the event stays open when accepting is not possible (toast says why), so it is never lost silently
            AddActionBtn(evt.acceptLabel, UIStyleHelper.ToneColor(Tone.Emerald), () => { if (GameManager.Instance.ResolveRandomEvent(evt, true)) Close(); }, "ico_check");
            AddActionBtn(evt.declineLabel, UIStyleHelper.ToneColor(Tone.Slate), () => { Close(); GameManager.Instance.ResolveRandomEvent(evt, false); }, "ico_close");
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Ending & credits
        void OpenEnding(EndingResult res)
        {
            if (endingRoot == null) BuildEndingScreen();
            Close();
            endingRoot.SetActive(false);
            SetHudVisible(false); // nothing of the HUD shows through the ending (tester 2026-11-30)

            // the ending is acted out first, the card then stands over its last picture
            bool shown = false;
            System.Action show = () =>
            {
                if (shown) return;
                shown = true;
                ShowEndingCard(res);
            };
            // leaving halfway (main menu) still brings up the card, as before there were scenes
            if (CutscenePlayer.Play(res.id, show, true, () => { SetEndingBackdrop(false); show(); })) return;
            show();
        }

        void SetEndingBackdrop(bool overScene)
        {
            var image = endingRoot.GetComponent<Image>();
            image.sprite = overScene ? null : endPlanks;
            image.color = overScene ? new Color(0.02f, 0.05f, 0.09f, 0.55f) : endPlankColor;
        }

        void ShowEndingCard(EndingResult res)
        {
            SetHudVisible(false);
            SetEndingBackdrop(CutscenePlayer.IsHolding);
            Tone tone = res.isGood ? Tone.Emerald : Tone.Crimson;
            endTitle.text = res.title;
            endTag.text = res.isGood ? "Akhir baik" : "Akhir buruk";
            UIStyleHelper.SetPillTone(endTag, tone, true);
            string subHex = ColorUtility.ToHtmlStringRGB(Color.Lerp(UIStyleHelper.ToneColor(tone), Color.white, 0.35f));
            endBody.text = $"<size=22><color=#{subHex}>{res.subtitle}</color></size>\n\n{res.body}";
            endCta.text = res.callToAction;
            endFreePlayBtn.SetActive(res.id != EndingEvaluator.BankruptId); // no boat left to sail
            SetStat(endEco, res.ecoPercent >= 70 ? Tone.Emerald : res.ecoPercent >= 40 ? Tone.Amber : Tone.Crimson, "Eco", $"{res.ecoPercent}%");
            SetStat(endRep, res.reputation >= 70 ? Tone.Emerald : res.reputation >= 40 ? Tone.Amber : Tone.Crimson, "Reputasi", $"{res.reputation}/100");
            SetStat(endViol, res.totalViolations == 0 ? Tone.Emerald : res.totalViolations <= 3 ? Tone.Amber : Tone.Crimson, "Pelanggaran", res.totalViolations.ToString());
            SetStat(endDebt, res.debtRemaining > 0 ? Tone.Amber : Tone.Emerald, "Utang", $"Rp{res.debtRemaining:N0}");
            endingRoot.SetActive(true);
            GameEvents.RaiseSfx(res.isGood ? SfxType.Success : SfxType.Alarm);
        }

        static void SetHudVisible(bool visible)
        {
            var hud = GameHUDController.Instance;
            var c = hud != null ? hud.transform.Find("GameHUDCanvas")?.gameObject : null;
            if (c != null) c.SetActive(visible);
        }

        static void SetStat(TextMeshProUGUI pill, Tone tone, string caption, string value)
        {
            UIStyleHelper.SetPillTone(pill, tone, false);
            pill.text = $"<color=#{UIStyleHelper.CaptionHex(tone)}>{caption}</color>   {value}";
        }

        void BuildEndingScreen()
        {
            var bg = UIStyleHelper.CreatePlankBackdrop(modalCanvas.transform, "EndingScreen", 1f); // opaque
            bg.GetComponent<Image>().color = new Color(0.42f, 0.36f, 0.31f, 1f); // darker planks: the card is the focus
            endingRoot = bg.gameObject;
            endPlanks = bg.GetComponent<Image>().sprite;
            endPlankColor = bg.GetComponent<Image>().color;

            var card = UIStyleHelper.CreatePanel(bg, "EndingCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 660f));
            UIStyleHelper.StyleCard(card);
            var strip = UIStyleHelper.AddHeaderStrip(card, 70f);
            endTitle = UIStyleHelper.CreateHeaderText(strip, "Title", "");
            endTitle.rectTransform.offsetMin = new Vector2(220f, 2f);
            endTitle.rectTransform.offsetMax = new Vector2(-220f, -2f);
            endTag = UIStyleHelper.CreatePill(strip, "Tag", "", Tone.Emerald, new Vector2(180f, 36f), true, UIStyleHelper.CaptionSize);
            var tagRt = (RectTransform)endTag.transform.parent;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(1f, 0.5f);
            tagRt.pivot = new Vector2(1f, 0.5f);
            tagRt.anchoredPosition = new Vector2(-UIStyleHelper.StripPad, 0f);

            var body = Box(card, "Body", Vector2.zero, Vector2.one, new Vector2(70f, 44f), new Vector2(-70f, -94f));
            endBody = UIStyleHelper.CreateBodyText(body, "Story", "", TextAnchor.MiddleCenter); // centred like the stats and buttons below
            endBody.rectTransform.offsetMin = new Vector2(0f, 280f);
            endBody.rectTransform.offsetMax = Vector2.zero;
            endBody.lineSpacing = 8f;
            endBody.enableAutoSizing = true; endBody.fontSizeMin = UIStyleHelper.MinFontFit; endBody.fontSizeMax = UIStyleHelper.BodySize;

            // stats as a tidy 2 x 2 grid
            var stats = Box(body, "Stats", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-330f, 158f), new Vector2(330f, 276f));
            var grid = stats.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(318f, 50f);
            grid.spacing = new Vector2(24f, 16f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.MiddleCenter;
            endEco = UIStyleHelper.CreatePill(stats, "Eco", "", Tone.Emerald, new Vector2(318f, 50f), false, UIStyleHelper.CaptionSize);
            endRep = UIStyleHelper.CreatePill(stats, "Rep", "", Tone.Emerald, new Vector2(318f, 50f), false, UIStyleHelper.CaptionSize);
            endViol = UIStyleHelper.CreatePill(stats, "Viol", "", Tone.Emerald, new Vector2(318f, 50f), false, UIStyleHelper.CaptionSize);
            endDebt = UIStyleHelper.CreatePill(stats, "Debt", "", Tone.Emerald, new Vector2(318f, 50f), false, UIStyleHelper.CaptionSize);

            endCta = UIStyleHelper.CreateCaptionText(body, "CTA", "", TextAnchor.MiddleCenter, UIStyleHelper.GoldBrass);
            endCta.rectTransform.anchorMin = new Vector2(0f, 0f); endCta.rectTransform.anchorMax = new Vector2(1f, 0f);
            endCta.rectTransform.offsetMin = new Vector2(20f, 82f); endCta.rectTransform.offsetMax = new Vector2(-20f, 148f);
            endCta.enableAutoSizing = true; endCta.fontSizeMin = UIStyleHelper.MinFontFit; endCta.fontSizeMax = UIStyleHelper.CaptionSize;

            var row = Box(body, "Buttons", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 60f));
            UIStyleHelper.AddHorizontalLayout(row.gameObject, 24, 0).childAlignment = TextAnchor.MiddleCenter;
            UIStyleHelper.CreateButton(row, "BtnCredits", "Kredit", Tone.Slate, OpenCredits, new Vector2(220, 54), Color.white, "ico_star");
            var freePlayBtn = UIStyleHelper.CreateButton(row, "BtnFreePlay", "Mode bebas", Tone.Emerald, () =>
            {
                endingRoot.SetActive(false);
                CutscenePlayer.Release();
                EndingEvaluator.EnableFreePlay(GameManager.Instance.State);
                SetHudVisible(true);
            }, new Vector2(240, 54), Color.white, "ico_sail");
            endFreePlayBtn = freePlayBtn.gameObject;
            UIStyleHelper.CreateButton(row, "BtnNewGame", "Main baru", Tone.Ocean, () =>
            {
                endingRoot.SetActive(false);
                CutscenePlayer.Release();
                SetHudVisible(true);
                GameManager.Instance.StartNewGame();
            }, new Vector2(220, 54), Color.white, "ico_play");

            BuildCredits();
            endingRoot.SetActive(false);
        }

        void BuildCredits()
        {
            var bg = UIStyleHelper.CreatePlankBackdrop(modalCanvas.transform, "CreditsScreen", 1f);
            bg.GetComponent<Image>().color = new Color(0.42f, 0.36f, 0.31f, 1f);
            creditsRoot = bg.gameObject;
            // (audit 2026-12-01: white lines on bright planks were hard to read and were cut off hard at the edges)
            var sheet = UIStyleHelper.CreatePanel(bg, "Sheet", UIStyleHelper.NavyCard, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1000f, -60f));
            UIStyleHelper.StyleCard(sheet);

            var view = UIStyleHelper.CreatePanel(bg, "View", Color.clear, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, -230f));
            view.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 90);
            view.anchoredPosition = new Vector2(0f, 40f);

            string team = string.Join("\n", CreditsTeam);
            string lecturers = string.Join("\n", CreditsLecturers);
            var t = UIStyleHelper.CreateBodyText(view, "Roll",
                "<size=42><color=#F0C04E>Legal Fishing</color></size>\n" +
                "Simulasi Nelayan Berkelanjutan  |  SDG 14 Life Below Water\n\n\n" +
                "<size=18><color=#CBB799>Proyek mata kuliah</color></size>\nComputer Graphic, Semester 5\n\n" +
                $"<size=18><color=#CBB799>Dosen pengampu</color></size>\n{lecturers}\n\n" +
                $"<size=18><color=#CBB799>Tim pengembang</color></size>\n{team}\n\n" +
                "<size=18><color=#CBB799>Model 3D & tekstur</color></size>\nDibuat prosedural dengan Python di Blender\nBasis tubuh NPC: Human Base Meshes, Blender Studio (CC0)\n\n" +
                "<size=18><color=#CBB799>Engine & teknologi</color></size>\nUnity 6 (URP), shader air Gerstner, TextMeshPro, Input System\n\n" +
                "<size=18><color=#CBB799>Rujukan hukum perikanan</color></size>\nUU No. 31/2004 jo. 45/2009 tentang Perikanan, UU No. 6/2023 (Cipta Kerja)\nPermen KP No. 36/2023, CITES Appendix II\n\n\n" +
                "<i>\"Laut yang lestari adalah warisan untuk anak cucu.\"</i>\n\n" +
                "<size=22><color=#F2E5C6>Terima kasih telah bermain.</color></size>",
                TextAnchor.UpperCenter, Color.white);
            creditsContent = t.rectTransform;
            creditsContent.anchorMin = new Vector2(0f, 1f); creditsContent.anchorMax = new Vector2(1f, 1f);
            creditsContent.pivot = new Vector2(0.5f, 1f);
            creditsContent.sizeDelta = new Vector2(0f, 1180f);
            t.lineSpacing = 8f;

            var close = UIStyleHelper.CreateButton(bg, "BtnCloseCredits", "Tutup", Tone.Slate, () =>
            {
                creditsRoot.SetActive(false);
                endingRoot.SetActive(true);
            }, new Vector2(200, 50), Color.white, "ico_close");
            var cRt = close.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 66f);
            creditsRoot.SetActive(false);
        }

        void OpenCredits()
        {
            creditsViewH = ((RectTransform)creditsContent.parent).rect.height;
            creditsContent.anchoredPosition = new Vector2(0f, -creditsViewH);
            endingRoot.SetActive(false);
            creditsRoot.SetActive(true);
        }

        void Update()
        {
            if (creditsRoot == null || !creditsRoot.activeSelf) return;
            var p = creditsContent.anchoredPosition;
            float end = creditsContent.rect.height * 0.55f;
            if (p.y < end) creditsContent.anchoredPosition = new Vector2(0f, Mathf.Min(end, p.y + 55f * Time.unscaledDeltaTime));
        }
    }
}
