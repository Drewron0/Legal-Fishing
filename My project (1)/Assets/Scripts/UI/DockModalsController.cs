// Maritime Wooden Modals: Sea-Chart Map Select (Sea of Thieves style),
// Split Showcase TPI/BlackMarket (Reference #3), Tackle-Box 3x3 Grid Shop (Reference #1),
// Open Parchment Book Fishdex (Dredge style), NPC Portrait Dialogue Overlay (Dredge style),
// Sleep/DailyReport Ledger, HarborHelper, Ending Screen & Credits Roll.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Tone =DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public class DockModalsController : MonoBehaviour
    {
        public static string[] CreditsTeam = { "Tim Pengembang Legal Fishing" };

        Canvas modalCanvas;
        GameObject panelRoot;
        RectTransform modalCard;
        TextMeshProUGUI headerTxt, bodyTxt;
        UIStyleHelper.HudBadge hdrMoneyBadge, hdrFuelBadge;

        // Mode 0: Standard list mode
        GameObject stdModeRoot;
        RectTransform contentList;
        ScrollRect listScroll;

        // Mode 1: Tackle-Box Grid mode (Shop & SPBUN)
        GameObject shopModeRoot;
        RectTransform shopTabRow, shopGridContent;
        ScrollRect shopGridScroll;
        int activeShopTab;

        // Mode 2: Split Showcase & List mode (TPI Market & Black Market)
        GameObject splitModeRoot;
        RectTransform splitFilterRow, splitListContent, splitActionBar;
        ScrollRect splitListScroll;
        Image splitShowImg;
        TextMeshProUGUI splitShowTitle, splitShowSub, splitShowTag, splitShowMeta, splitShowFact, splitListHeader;

        // Mode 3: Dredge Open Parchment Book (Fishdex & Hukum KKP)
        GameObject bookModeRoot;
        RectTransform bookTabRow, bookListContent;
        ScrollRect bookListScroll;
        Image bookHabitatBanner, bookShowImg;
        TextMeshProUGUI bookHabitatTxt, bookShowTitle, bookShowSub, bookShowTag, bookShowMeta, bookShowFact, bookCountTxt;
        int activeRefFilter;
        string selectedSpeciesId = "";

        // Mode 4: Sea-of-Thieves Nautical Chart (Map Selection)
        GameObject chartModeRoot;
        RectTransform chartCardsRow;
        TextMeshProUGUI chartStatusTxt;

        // Standalone Overlays (live 3D backdrop stays visible!)
        GameObject dialogueRoot;
        Image dlgPortraitImg;
        TextMeshProUGUI dlgSpeakerTxt, dlgLineTxt;
        RectTransform dlgChoicesCol;

        // Ending & Credits
        GameObject endingRoot, creditsRoot;
        TextMeshProUGUI endTitle, endSub, endBody, endCta, endTag, endEco, endRep, endViol, endDebt;
        RectTransform creditsContent;
        float creditsViewH;

        DialogueRequest activeDialogue;
        int dialogueLineIdx;

        void Awake()
        {
            BuildModalShell();
            BuildDialogueOverlay();
        }

        void OnEnable()
        {
            GameEvents.DialogueRequested += OpenDialogue;
            GameEvents.RandomEventRequested += OpenRandomEvent;
            GameEvents.EndingTriggered += OpenEnding;
        }

        void OnDisable()
        {
            GameEvents.DialogueRequested -= OpenDialogue;
            GameEvents.RandomEventRequested -= OpenRandomEvent;
            GameEvents.EndingTriggered -= OpenEnding;
        }

        void BuildModalShell()
        {
            modalCanvas = UIStyleHelper.CreateOverlayCanvas("ModalsCanvas", 20);
            modalCanvas.transform.SetParent(transform, false);

            // dark scrim keeps the 3D world visible behind the card (style guide rule 3) without HUD ghosting
            var bg = UIStyleHelper.CreatePanel(modalCanvas.transform, "ModalBackdrop", new Color(0.02f, 0.04f, 0.07f, 0.66f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panelRoot = bg.gameObject;

            modalCard = UIStyleHelper.CreatePanel(bg, "ModalCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 660f));
            UIStyleHelper.StyleCard(modalCard);
            UIStyleHelper.AddHeaderStrip(modalCard, 70f);

            headerTxt = UIStyleHelper.CreateText(modalCard, "Header", "Menu", 21, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIStyleHelper.ApplyTitleFont(headerTxt);
            headerTxt.rectTransform.offsetMin = new Vector2(28, 590);
            headerTxt.rectTransform.offsetMax = new Vector2(-430, 0);
            headerTxt.textWrappingMode = TextWrappingModes.NoWrap;
            headerTxt.enableAutoSizing = true; headerTxt.fontSizeMin = 15; headerTxt.fontSizeMax = 21;
            UIStyleHelper.Outline(headerTxt, 0.10f, UIStyleHelper.InkDark);

            var hdrStats = UIStyleHelper.CreatePanel(modalCard, "HeaderStats", Color.clear,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-84f, -35f), new Vector2(330f, 44f));
            hdrStats.pivot = new Vector2(1f, 0.5f);
            hdrStats.GetComponent<Image>().raycastTarget = false;
            var hsl = UIStyleHelper.AddHorizontalLayout(hdrStats.gameObject, 8, 0);
            hsl.childAlignment = TextAnchor.MiddleRight;
            hdrMoneyBadge = UIStyleHelper.CreateIconBadge(hdrStats, "HdrMoney", "badge_coin_stack", Tone.Emerald, new Vector2(158f, 38f), 14);
            hdrFuelBadge  = UIStyleHelper.CreateIconBadge(hdrStats, "HdrFuel",  "ico_fuel",         Tone.Ocean,   new Vector2(102f, 38f), 14);

            var closeBtn = UIStyleHelper.CreateCircleButton(modalCard, "CloseBtn", "ico_close", Tone.Crimson, Close, 44f, true, "X");
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(1, 1);
            cRt.anchoredPosition = new Vector2(-34, -35);

            // ---------------------------------------------------------------- Mode 0: Standard List
            var stdRt = UIStyleHelper.CreatePanel(modalCard, "StdMode", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            stdRt.GetComponent<Image>().raycastTarget = false;
            stdModeRoot = stdRt.gameObject;

            bodyTxt = UIStyleHelper.CreateText(stdRt, "Body", "", 16, UIStyleHelper.TextBody, TextAnchor.UpperLeft);
            bodyTxt.rectTransform.offsetMin = new Vector2(28, 405);
            bodyTxt.rectTransform.offsetMax = new Vector2(-28, -88);
            bodyTxt.lineSpacing = 7f;

            var listPanel = UIStyleHelper.CreatePanel(stdRt, "ActionList", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 212f), new Vector2(970f, 368f));
            UIStyleHelper.StyleCard(listPanel, false, UIStyleHelper.NavyInset);
            contentList = UIStyleHelper.MakeScrollList(listPanel, 10, 10);
            listScroll = listPanel.GetComponent<ScrollRect>();

            // ---------------------------------------------------------------- Mode 1: Tackle-Box Grid (Ref #1)
            var shopRt = UIStyleHelper.CreatePanel(modalCard, "ShopMode", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shopRt.GetComponent<Image>().raycastTarget = false;
            shopModeRoot = shopRt.gameObject;

            shopTabRow = UIStyleHelper.CreatePanel(shopRt, "ShopTabs", Color.clear,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(970f, 48f));
            shopTabRow.GetComponent<Image>().raycastTarget = false;
            var stl = UIStyleHelper.AddHorizontalLayout(shopTabRow.gameObject, 12, 0);
            stl.childAlignment = TextAnchor.MiddleLeft;

            var tackleBox = UIStyleHelper.CreatePanel(shopRt, "TackleBox", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 290f), new Vector2(970f, 400f));
            UIStyleHelper.StyleTackleBox(tackleBox, false);

            // item explanation line (hover a tile): legal notes such as "[ILEGAL - Pasal 85]" must be readable before buying
            shopDescTxt = UIStyleHelper.CreateText(shopRt, "ShopDesc", ShopDescDefault, 15, UIStyleHelper.TextBody, TextAnchor.MiddleLeft);
            shopDescTxt.rectTransform.anchorMin = shopDescTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            shopDescTxt.rectTransform.sizeDelta = new Vector2(940f, 52f);
            shopDescTxt.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            shopDescTxt.textWrappingMode = TextWrappingModes.Normal;

            var gridVp = UIStyleHelper.AddDecor(tackleBox, "Viewport", null, Color.clear);
            gridVp.offsetMin = new Vector2(18, 18); gridVp.offsetMax = new Vector2(-26, -18);
            gridVp.gameObject.AddComponent<RectMask2D>();
            gridVp.GetComponent<Image>().raycastTarget = true;

            shopGridContent = new GameObject("GridContent").AddComponent<RectTransform>();
            shopGridContent.SetParent(gridVp, false);
            shopGridContent.anchorMin = new Vector2(0, 1); shopGridContent.anchorMax = new Vector2(1, 1);
            shopGridContent.pivot = new Vector2(0.5f, 1);
            shopGridContent.sizeDelta = Vector2.zero;
            var glg = shopGridContent.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(292f, 152f);
            glg.spacing = new Vector2(14f, 14f);
            glg.padding = new RectOffset(8, 8, 8, 8);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            shopGridContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            shopGridScroll = tackleBox.gameObject.AddComponent<ScrollRect>();
            shopGridScroll.viewport = gridVp;
            shopGridScroll.content = shopGridContent;
            shopGridScroll.horizontal = false;
            shopGridScroll.movementType = ScrollRect.MovementType.Clamped;
            shopGridScroll.scrollSensitivity = 32f;

            // ---------------------------------------------------------------- Mode 2: Split Showcase & List (TPI / Black Market)
            var spRt = UIStyleHelper.CreatePanel(modalCard, "SplitMode", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            spRt.GetComponent<Image>().raycastTarget = false;
            splitModeRoot = spRt.gameObject;

            var showWell = UIStyleHelper.CreatePanel(spRt, "LeftShowcase", UIStyleHelper.NavyInset,
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(28f, -34f), new Vector2(396f, -118f));
            showWell.pivot = new Vector2(0f, 0.5f);
            UIStyleHelper.StyleCard(showWell, false, UIStyleHelper.NavyInset);

            splitShowImg = UIStyleHelper.CreateThumbnailImage(showWell, "BigThumb", "Fish_Kembung", "ico_fish", 176f);
            splitShowImg.rectTransform.anchorMin = splitShowImg.rectTransform.anchorMax = new Vector2(0.5f, 0.77f);

            splitShowTag = UIStyleHelper.CreatePill(showWell, "Tag", "LEGAL", Tone.Emerald, new Vector2(160f, 28f), true, 12);
            var stRt = (RectTransform)splitShowTag.transform.parent;
            stRt.anchorMin = stRt.anchorMax = new Vector2(0.5f, 0.55f);
            stRt.anchoredPosition = Vector2.zero;

            splitShowTitle = UIStyleHelper.CreateText(showWell, "ShowTitle", "", 20, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            splitShowTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.43f);
            splitShowTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.51f);
            splitShowTitle.rectTransform.offsetMin = splitShowTitle.rectTransform.offsetMax = Vector2.zero;
            UIStyleHelper.Outline(splitShowTitle, 0.20f, UIStyleHelper.InkDark);

            splitShowSub = UIStyleHelper.CreateText(showWell, "ShowSub", "", 13, UIStyleHelper.TextMuted, TextAnchor.MiddleCenter);
            splitShowSub.rectTransform.anchorMin = new Vector2(0.05f, 0.37f);
            splitShowSub.rectTransform.anchorMax = new Vector2(0.95f, 0.43f);
            splitShowSub.rectTransform.offsetMin = splitShowSub.rectTransform.offsetMax = Vector2.zero;

            splitShowMeta = UIStyleHelper.CreateText(showWell, "ShowMeta", "", 15, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter, FontStyle.Bold);
            splitShowMeta.rectTransform.anchorMin = new Vector2(0.05f, 0.29f);
            splitShowMeta.rectTransform.anchorMax = new Vector2(0.95f, 0.37f);
            splitShowMeta.rectTransform.offsetMin = splitShowMeta.rectTransform.offsetMax = Vector2.zero;

            splitShowFact = UIStyleHelper.CreateText(showWell, "ShowFact", "", 13, UIStyleHelper.TextBody, TextAnchor.UpperCenter);
            splitShowFact.rectTransform.anchorMin = new Vector2(0.06f, 0.04f);
            splitShowFact.rectTransform.anchorMax = new Vector2(0.94f, 0.28f);
            splitShowFact.rectTransform.offsetMin = splitShowFact.rectTransform.offsetMax = Vector2.zero;
            splitShowFact.enableAutoSizing = true; splitShowFact.fontSizeMin = UIStyleHelper.MinFontFit; splitShowFact.fontSizeMax = 15;

            var rightCol = UIStyleHelper.CreatePanel(spRt, "RightCol", Color.clear,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-28f, -34f), new Vector2(566f, -118f));
            rightCol.pivot = new Vector2(1f, 0.5f);
            rightCol.GetComponent<Image>().raycastTarget = false;

            splitFilterRow = UIStyleHelper.CreatePanel(rightCol, "FilterRow", Color.clear,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(566f, 40f));
            splitFilterRow.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddHorizontalLayout(splitFilterRow.gameObject, 8, 0).childAlignment = TextAnchor.MiddleLeft;

            var rListPanel = UIStyleHelper.CreatePanel(rightCol, "ListPanel", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(566f, 422f));
            UIStyleHelper.StyleCard(rListPanel, false, UIStyleHelper.NavyInset);
            splitListContent = UIStyleHelper.MakeScrollList(rListPanel, 8, 8);
            splitListScroll = rListPanel.GetComponent<ScrollRect>();

            splitListHeader = UIStyleHelper.CreateText(rightCol, "ListHdr", "", 14, UIStyleHelper.GoldBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            splitListHeader.rectTransform.anchorMin = new Vector2(0f, 0f); splitListHeader.rectTransform.anchorMax = new Vector2(0.46f, 0f);
            splitListHeader.rectTransform.offsetMin = new Vector2(4f, 6f);
            splitListHeader.rectTransform.offsetMax = new Vector2(0f, 46f);

            splitActionBar = UIStyleHelper.CreatePanel(rightCol, "ActionBar", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(566f, 54f));
            splitActionBar.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddHorizontalLayout(splitActionBar.gameObject, 10, 0).childAlignment = TextAnchor.MiddleRight;

            // ---------------------------------------------------------------- Mode 3: Dredge Open Parchment Book (Fishdex)
            var bkRt = UIStyleHelper.CreatePanel(modalCard, "BookMode", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bkRt.GetComponent<Image>().raycastTarget = false;
            bookModeRoot = bkRt.gameObject;

            bookTabRow = UIStyleHelper.CreatePanel(bkRt, "BookTabs", Color.clear,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(972f, 42f));
            bookTabRow.GetComponent<Image>().raycastTarget = false;
            var bkHlg = UIStyleHelper.AddHorizontalLayout(bookTabRow.gameObject, 8, 0);
            bkHlg.childAlignment = TextAnchor.MiddleLeft;
            bkHlg.childForceExpandWidth = false;

            bookCountTxt = UIStyleHelper.CreateText(bkRt, "BookCount", "0/18", 15, UIStyleHelper.GoldBrass, TextAnchor.MiddleRight, FontStyle.Bold);
            bookCountTxt.rectTransform.anchorMin = new Vector2(0.65f, 1f);
            bookCountTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bookCountTxt.rectTransform.offsetMin = new Vector2(0f, -124f);
            bookCountTxt.rectTransform.offsetMax = new Vector2(-36f, -86f);
            UIStyleHelper.Outline(bookCountTxt, 0.16f, UIStyleHelper.InkDark);

            var bookSpread = UIStyleHelper.CreatePanel(bkRt, "BookSpread", Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 266f), new Vector2(976f, 480f));
            UIStyleHelper.ApplySprite(bookSpread.GetComponent<Image>(), UIStyleHelper.OpenBookSprite, Image.Type.Simple);
            bookSpread.GetComponent<Image>().raycastTarget = false;

            // Left Page (0.04 .. 0.47)
            var leftPage = UIStyleHelper.CreatePanel(bookSpread, "LeftPage", Color.clear,
                new Vector2(0.04f, 0.05f), new Vector2(0.47f, 0.94f), Vector2.zero, Vector2.zero);
            leftPage.GetComponent<Image>().raycastTarget = false;

            var habBan = UIStyleHelper.CreatePanel(leftPage, "HabBanner", UIStyleHelper.ToneColor(Tone.Ocean),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -20f), new Vector2(-12f, 36f));
            UIStyleHelper.ApplySprite(habBan.GetComponent<Image>(), UIStyleHelper.SmallSprite);
            bookHabitatBanner = habBan.GetComponent<Image>();
            bookHabitatTxt = UIStyleHelper.CreateText(habBan, "Txt", "TERUMBU KARANG", 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyleHelper.Outline(bookHabitatTxt, 0.18f, UIStyleHelper.InkDark);

            var specFrame = UIStyleHelper.CreatePanel(leftPage, "SpecimenFrame", new Color(0.76f, 0.70f, 0.56f, 0.50f),
                new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), Vector2.zero, new Vector2(284f, 168f));
            UIStyleHelper.ApplySprite(specFrame.GetComponent<Image>(), UIStyleHelper.SmallSprite);
            bookShowImg = UIStyleHelper.CreateThumbnailImage(specFrame, "Fish", "Fish_Kembung", "ico_fish", 156f);
            bookShowImg.rectTransform.anchorMin = bookShowImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            bookShowTitle = UIStyleHelper.CreateText(leftPage, "Title", "", 22, UIStyleHelper.InkDark, TextAnchor.MiddleCenter, FontStyle.Bold);
            bookShowTitle.rectTransform.anchorMin = new Vector2(0.02f, 0.39f);
            bookShowTitle.rectTransform.anchorMax = new Vector2(0.98f, 0.48f);
            bookShowTitle.rectTransform.offsetMin = bookShowTitle.rectTransform.offsetMax = Vector2.zero;

            bookShowSub = UIStyleHelper.CreateText(leftPage, "Sci", "", 13, new Color(0.38f, 0.28f, 0.18f), TextAnchor.MiddleCenter);
            bookShowSub.rectTransform.anchorMin = new Vector2(0.02f, 0.33f);
            bookShowSub.rectTransform.anchorMax = new Vector2(0.98f, 0.39f);
            bookShowSub.rectTransform.offsetMin = bookShowSub.rectTransform.offsetMax = Vector2.zero;

            bookShowTag = UIStyleHelper.CreatePill(leftPage, "Tag", "Lm >= 20 cm", Tone.Emerald, new Vector2(180f, 28f), true, 12);
            var btRt = (RectTransform)bookShowTag.transform.parent;
            btRt.anchorMin = btRt.anchorMax = new Vector2(0.5f, 0.27f);
            btRt.anchoredPosition = Vector2.zero;

            bookShowMeta = UIStyleHelper.CreateText(leftPage, "Meta", "", 14, new Color(0.14f, 0.32f, 0.20f), TextAnchor.MiddleCenter, FontStyle.Bold);
            bookShowMeta.rectTransform.anchorMin = new Vector2(0.02f, 0.17f);
            bookShowMeta.rectTransform.anchorMax = new Vector2(0.98f, 0.23f);
            bookShowMeta.rectTransform.offsetMin = bookShowMeta.rectTransform.offsetMax = Vector2.zero;

            bookShowFact = UIStyleHelper.CreateText(leftPage, "Fact", "", 13, UIStyleHelper.InkDark, TextAnchor.UpperCenter);
            bookShowFact.rectTransform.anchorMin = new Vector2(0.04f, 0.01f);
            bookShowFact.rectTransform.anchorMax = new Vector2(0.96f, 0.17f);
            bookShowFact.rectTransform.offsetMin = bookShowFact.rectTransform.offsetMax = Vector2.zero;
            bookShowFact.enableAutoSizing = true; bookShowFact.fontSizeMin = UIStyleHelper.MinFontFit; bookShowFact.fontSizeMax = 15;

            // Right Page (0.53 .. 0.96)
            var rightPage = UIStyleHelper.CreatePanel(bookSpread, "RightPage", Color.clear,
                new Vector2(0.525f, 0.05f), new Vector2(0.96f, 0.94f), Vector2.zero, Vector2.zero);
            rightPage.GetComponent<Image>().raycastTarget = false;

            var bkListBg = UIStyleHelper.CreatePanel(rightPage, "ListBg", new Color(0.84f, 0.78f, 0.64f, 0.50f),
                new Vector2(0f, 0.02f), new Vector2(1f, 0.98f), Vector2.zero, Vector2.zero);
            UIStyleHelper.ApplySprite(bkListBg.GetComponent<Image>(), UIStyleHelper.SmallSprite);
            bookListContent = UIStyleHelper.MakeScrollList(bkListBg, 6, 8);
            bookListScroll = bkListBg.GetComponent<ScrollRect>();

            // ---------------------------------------------------------------- Mode 4: Sea-of-Thieves Nautical Chart (Map Selection)
            var chRt = UIStyleHelper.CreatePanel(modalCard, "ChartMode", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            chRt.GetComponent<Image>().raycastTarget = false;
            chartModeRoot = chRt.gameObject;

            chartStatusTxt = UIStyleHelper.CreateText(chRt, "ChartStatus", "", 15, UIStyleHelper.GoldBrass, TextAnchor.MiddleLeft, FontStyle.Bold);
            chartStatusTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            chartStatusTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            chartStatusTxt.rectTransform.offsetMin = new Vector2(36f, -124f);
            chartStatusTxt.rectTransform.offsetMax = new Vector2(-36f, -86f);
            UIStyleHelper.Outline(chartStatusTxt, 0.16f, UIStyleHelper.InkDark);

            var chartMap = UIStyleHelper.CreatePanel(chRt, "SeaChart", Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 270f), new Vector2(972f, 480f));
            UIStyleHelper.ApplySprite(chartMap.GetComponent<Image>(), UIStyleHelper.SeaChartSprite, Image.Type.Simple);
            chartMap.GetComponent<Image>().raycastTarget = false;

            chartCardsRow = UIStyleHelper.CreatePanel(chartMap, "ZonesRow", Color.clear,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 360f));
            chartCardsRow.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddHorizontalLayout(chartCardsRow.gameObject, 34, 0).childAlignment = TextAnchor.MiddleCenter;

            panelRoot.SetActive(false);
        }

        void BuildDialogueOverlay()
        {
            // Dredge-inspired translucent bottom-docked Dialogue + Right-side Choice Stack over live 3D sunset!
            var bg = UIStyleHelper.CreatePanel(modalCanvas.transform, "DialogueOverlay", new Color(0.02f, 0.02f, 0.03f, 0.36f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dialogueRoot = bg.gameObject;

            var portraitFrame = UIStyleHelper.CreatePanel(bg, "PortraitCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-345f, 160f), new Vector2(190f, 210f));
            UIStyleHelper.StyleCard(portraitFrame);
            dlgPortraitImg = UIStyleHelper.CreateThumbnailImage(portraitFrame, "NpcThumb", "NPC_PakSabar", "ico_anchor", 174f);
            dlgPortraitImg.rectTransform.anchorMin = dlgPortraitImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            // One centred unit (tester feedback 2026-11-29: the box sat off-centre and "Lanjut" floated top-right over the
            // name plaque): the speech box is centred, the portrait sits inside its left edge, choices are centred above.
            var speechCard = UIStyleHelper.CreatePanel(bg, "SpeechBox", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(920f, 176f));
            UIStyleHelper.StyleCard(speechCard);
            portraitFrame.SetAsLastSibling();

            var namePlaque = UIStyleHelper.CreatePanel(speechCard, "SpeakerPlaque", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(232f, 4f), new Vector2(310f, 42f));
            namePlaque.pivot = new Vector2(0f, 0.5f);
            UIStyleHelper.ApplySprite(namePlaque.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            dlgSpeakerTxt = UIStyleHelper.CreateText(namePlaque, "Speaker", "PAK HAJI SABAR", 17, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIStyleHelper.Outline(dlgSpeakerTxt, 0.20f, UIStyleHelper.InkDark);

            dlgLineTxt = UIStyleHelper.CreateText(speechCard, "Line", "", 17, UIStyleHelper.TextBody, TextAnchor.UpperLeft);
            dlgLineTxt.rectTransform.offsetMin = new Vector2(236f, 20f);
            dlgLineTxt.rectTransform.offsetMax = new Vector2(-26f, -32f);
            dlgLineTxt.lineSpacing = 6f;

            dlgChoicesCol = UIStyleHelper.CreatePanel(bg, "ChoicesCol", Color.clear,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 250f), new Vector2(520f, 220f));
            dlgChoicesCol.pivot = new Vector2(0.5f, 0f);
            dlgChoicesCol.GetComponent<Image>().raycastTarget = false;
            var vlg = UIStyleHelper.AddVerticalLayout(dlgChoicesCol.gameObject, 8, 0);
            vlg.childAlignment = TextAnchor.LowerCenter;

            dialogueRoot.SetActive(false);
        }

        void SwitchMode(int mode) // 0=Std, 1=ShopGrid, 2=SplitShowcase, 3=OpenBook, 4=SeaChart
        {
            stdModeRoot.SetActive(mode == 0);
            shopModeRoot.SetActive(mode == 1);
            splitModeRoot.SetActive(mode == 2);
            bookModeRoot.SetActive(mode == 3);
            chartModeRoot.SetActive(mode == 4);
            RefreshHeaderBadges();
        }

        void RefreshHeaderBadges()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            hdrMoneyBadge.value.text = $"Rp{gm.State.money:N0}";
            hdrFuelBadge.value.text = $"{gm.State.fuel}/20";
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
            => UIStyleHelper.CreateRowCard(contentList, title, subtitle, badge, accent, badgeTone, onClick, string.IsNullOrEmpty(subtitle) ? 54f : 62f);

        void AddActionBtn(string label, Color col, UnityEngine.Events.UnityAction onClick, string iconName = "")
            => UIStyleHelper.CreateButton(contentList, "Btn", label, UIStyleHelper.ToneOf(col), onClick, new Vector2(900, 48), Color.white, iconName);

        public bool IsPanelOpen => panelRoot != null && panelRoot.activeSelf;
        public bool IsDialogueOpen => dialogueRoot != null && dialogueRoot.activeSelf;

        public void Close()
        {
            panelRoot.SetActive(false);
            if (dialogueRoot != null) dialogueRoot.SetActive(false);
        }

        // ------------------------------------------------------------------ Map Selection (Sea of Thieves Nautical Chart)
        public void OpenMapSelect()
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            SwitchMode(4);
            ClearChildren(chartCardsRow);
            headerTxt.text = "PETA PELAYARAN — PILIH ZONA";
            chartStatusTxt.text = $"Energi: {s.energy}/10   ·   BBM: {s.fuel}/20   ·   Alat: {GameDatabase.GetGear(s.equippedGearId)?.name}";

            foreach (var kv in GameDatabase.Maps)
            {
                var def = kv.Value;
                var mState = s.GetMap(def.id);
                int fuel = gm.GetMapFuelCost(def.id);
                bool closed = EcoPopulationManager.IsMapClosed(s, def.id);
                bool locked = def.id == "open_sea" && !s.HasUpgrade("upg_engine_efficient") && !(s.day >= 5 && s.reputation >= 50);

                var card = UIStyleHelper.CreatePanel(chartCardsRow, "Zone_" + def.id, UIStyleHelper.NavyCard,
                    Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(400f, 344f));
                UIStyleHelper.StyleCard(card, false);
                UIStyleHelper.AddHeaderStrip(card, 54f);

                var title = UIStyleHelper.CreateText(card, "Title", def.name.ToUpperInvariant(), 19, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                title.rectTransform.offsetMin = new Vector2(14, 290);
                title.rectTransform.offsetMax = new Vector2(-14, -8);
                UIStyleHelper.Outline(title, 0.20f, UIStyleHelper.InkDark);

                var well = UIStyleHelper.CreatePanel(card, "Well", UIStyleHelper.NavyInset,
                    new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(350f, 124f));
                UIStyleHelper.StyleCard(well, false, UIStyleHelper.NavyInset);
                string thumbKey = def.id == "coral_reef" ? "Fish_Kembung" : "Fish_Tuna";
                var thumb = UIStyleHelper.CreateThumbnailImage(well, "Fish", thumbKey, "ico_sail", 112f);
                thumb.rectTransform.anchorMin = thumb.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

                var fuelPill = UIStyleHelper.CreatePill(well, "Fuel", $"{fuel} BBM", Tone.Ocean, new Vector2(104f, 28f), true, 12);
                var fRt = (RectTransform)fuelPill.transform.parent;
                fRt.anchorMin = fRt.anchorMax = new Vector2(1f, 1f);
                fRt.pivot = new Vector2(1f, 1f);
                fRt.anchoredPosition = new Vector2(-10f, -10f);

                var stats = UIStyleHelper.CreateText(card, "Stats",
                    $"{def.localName}\nPopulasi: {mState.population}/{def.maxPopulation}   ·   Kuota PIT: {def.sustainableLimit}/hari",
                    13, UIStyleHelper.TextBody, TextAnchor.MiddleCenter);
                stats.rectTransform.offsetMin = new Vector2(18, 68);
                stats.rectTransform.offsetMax = new Vector2(-18, -206);

                string btnLbl = closed ? $"TUTUP (HARI {mState.closedUntilDay})" : locked ? "BUTUH MESIN HEMAT" : "BERLAYAR";
                Tone btnTone = (closed || locked) ? Tone.Crimson : Tone.Emerald;
                var mapId = def.id;
                var btn = UIStyleHelper.CreateButton(card, "Depart_" + def.id, btnLbl, btnTone, () =>
                {
                    if (gm.TryDepartToMap(mapId, GameHUDController.LoadUnityScene)) Close();
                }, new Vector2(340f, 50f), Color.white, "ico_sail");
                btn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -134f);
            }
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Market (Split Showcase)
        public void OpenMarket(bool blackMarket)
        {
            var s = GameManager.Instance.State;
            SwitchMode(2);
            ClearChildren(splitFilterRow);
            ClearChildren(splitListContent, splitListScroll);
            ClearChildren(splitActionBar);

            headerTxt.text = blackMarket ? "DERMAGA TIKUS (PASAR GELAP)" : "TPI RESMI — LELANG IKAN";

            int estTotal = 0;
            int legalCount = 0;
            foreach (var f in s.storage)
            {
                if (blackMarket) estTotal += EconomyManager.GetBlackMarketPrice(f);
                else if (f.status == FishLegalStatus.LegalSize) { estTotal += EconomyManager.GetLegalTpiPrice(s, f); legalCount++; }
            }

            splitListHeader.text = blackMarket
                ? $"Palka: {s.storage.Count} ekor (Semua)"
                : $"Legal: {legalCount}/{s.storage.Count}" + (EconomyManager.HasEcolabelBonus(s) ? " · EKO +25%" : "");

            if (s.storage.Count == 0)
            {
                ShowMarketPlaceholder(blackMarket);
            }
            else
            {
                FishItem first = s.storage[0];
                foreach (var f in s.storage)
                {
                    var fish = f;
                    var sp = GameDatabase.GetSpecies(fish.speciesId);
                    bool legal = fish.status == FishLegalStatus.LegalSize;
                    int price = blackMarket ? EconomyManager.GetBlackMarketPrice(fish) : (legal ? EconomyManager.GetLegalTpiPrice(s, fish) : 0);
                    string badge = price > 0 ? $"Rp{price:N0}" : (fish.status == FishLegalStatus.TooSmall ? "KECIL" : "LINDUNG");
                    Tone t = blackMarket ? Tone.Crimson : (legal ? Tone.Emerald : (fish.status == FishLegalStatus.TooSmall ? Tone.Amber : Tone.Crimson));
                    string sub = $"{fish.sizeCm} cm" + (fish.isGradeA ? "  ·  Grade-A" : "");
                    UIStyleHelper.CreateSpeciesRow(splitListContent, sp, badge, sub, t, t, () => PreviewCatchInSplit(fish, blackMarket, s), true, 72f);
                }
                PreviewCatchInSplit(first, blackMarket, s);
            }

            if (blackMarket)
            {
                UIStyleHelper.CreateButton(splitActionBar, "SellAllBM", $"JUAL SEMUA (+Rp{estTotal:N0})", Tone.Crimson, () =>
                {
                    EconomyManager.SellAllAtBlackMarket(s);
                    OpenMarket(true);
                }, new Vector2(300, 48), Color.white, "ico_coin");
            }
            else
            {
                UIStyleHelper.CreateButton(splitActionBar, "SellAllTPI", $"JUAL LEGAL (+Rp{estTotal:N0})", Tone.Emerald, () =>
                {
                    EconomyManager.SellAllLegalAtTpi(s);
                    OpenMarket(false);
                }, new Vector2(300, 48), Color.white, "ico_coin");
            }

            panelRoot.SetActive(true);
        }

        void ShowMarketPlaceholder(bool blackMarket)
        {
            splitShowImg.sprite = UIStyleHelper.GetIcon("ico_crate");
            splitShowTitle.text = "Palka Kosong";
            splitShowSub.text = blackMarket ? "Juragan Darma menunggu..." : "Tempat Pelelangan Ikan";
            splitShowTag.text = blackMarket ? "PASAR GELAP" : "TPI RESMI";
            UIStyleHelper.SetPillTone(splitShowTag, blackMarket ? Tone.Crimson : Tone.Emerald, true);
            splitShowMeta.text = "Belum ada ikan di palka";
            splitShowFact.text = blackMarket
                ? "Menjual di sini cepat & tanpa batas ukuran, tapi menaikkan +20 Kecurigaan & -10 Reputasi."
                : "Hanya ikan legal (cukup Lm & tidak dilindungi) yang dibeli TPI. Raih Reputasi >= 70 untuk Ekolabel +25%!";
        }

        void PreviewCatchInSplit(FishItem fish, bool blackMarket, GameState s)
        {
            var sp = GameDatabase.GetSpecies(fish.speciesId);
            splitShowImg.sprite = UIStyleHelper.GetThumbnail(sp != null ? sp.modelId : "", "ico_fish");
            splitShowTitle.text = fish.speciesName;
            splitShowSub.text = sp != null ? $"{sp.scientificName} · {fish.sizeCm} cm" : $"{fish.sizeCm} cm";

            bool legal = fish.status == FishLegalStatus.LegalSize;
            splitShowTag.text = legal ? "LEGAL" : (fish.status == FishLegalStatus.TooSmall ? "TERLALU KECIL" : "DILINDUNGI");
            UIStyleHelper.SetPillTone(splitShowTag, legal ? Tone.Emerald : (fish.status == FishLegalStatus.TooSmall ? Tone.Amber : Tone.Crimson), true);

            int price = blackMarket ? EconomyManager.GetBlackMarketPrice(fish) : (legal ? EconomyManager.GetLegalTpiPrice(s, fish) : 0);
            splitShowMeta.text = price > 0 ? $"Harga: Rp{price:N0}" + (fish.isGradeA ? " (Grade-A)" : "") : "Tidak diterima TPI Resmi";
            splitShowFact.text = sp != null ? sp.educationalFact : "";
        }

        // ------------------------------------------------------------------ Shop & SPBUN (Tackle-Box 3x3 Grid)
        public void OpenShop()
        {
            SwitchMode(1);
            headerTxt.text = "TOKO PANCING, PERLENGKAPAN & SPBUN";
            BuildShopTabs();
            PopulateShopGrid();
            panelRoot.SetActive(true);
        }

        void BuildShopTabs()
        {
            ClearChildren(shopTabRow);
            AddShopTabBtn(0, "ico_rod",   "ALAT & BBM");
            AddShopTabBtn(1, "ico_bait",  "UMPAN & BEKAL");
            AddShopTabBtn(2, "ico_crate", "UPGRADE KAPAL");
        }

        void AddShopTabBtn(int tabIdx, string icon, string label)
        {
            bool active = activeShopTab == tabIdx;
            UIStyleHelper.CreateButton(shopTabRow, "Tab_" + tabIdx, label,
                active ? Tone.Emerald : Tone.Slate, () =>
                {
                    activeShopTab = tabIdx;
                    BuildShopTabs();
                    PopulateShopGrid();
                }, new Vector2(220f, 44f), Color.white, icon);
        }

        TextMeshProUGUI shopDescTxt;
        const string ShopDescDefault = "Arahkan kursor ke barang untuk membaca penjelasan dan status hukumnya.";

        void AttachShopHint(RectTransform tile, string text)
        {
            if (tile == null || shopDescTxt == null) return;
            var et = tile.gameObject.GetComponent<EventTrigger>() ?? tile.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => shopDescTxt.text = text);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => shopDescTxt.text = ShopDescDefault);
            et.triggers.Add(enter);
            et.triggers.Add(exit);
        }

        void PopulateShopGrid()
        {
            if (shopDescTxt != null) shopDescTxt.text = ShopDescDefault;
            var s = GameManager.Instance.State;
            ClearChildren(shopGridContent, shopGridScroll);
            RefreshHeaderBadges();

            if (activeShopTab == 0)
            {
                int fuelPrice = EconomyManager.GetCurrentFuelPrice(s);
                var fuelTile = UIStyleHelper.CreateItemTile(shopGridContent, "Tile_Fuel", "+5 BBM SPBUN",
                    UIStyleHelper.GetIcon("item_fuel"), $"Rp{fuelPrice * 5:N0}", Tone.Ocean, false, false,
                    () => { EconomyManager.BuyFuel(s, 5); PopulateShopGrid(); });
                AttachShopHint(fuelTile, $"Isi 5 liter BBM di SPBUN (Rp{fuelPrice:N0} per liter). Terumbu Karang butuh 5, Laut Lepas lebih banyak.");

                if (s.tengkulakDebt > 0)
                {
                    var debtTile = UIStyleHelper.CreateItemTile(shopGridContent, "Tile_Debt", $"Cicil Utang ({s.tengkulakDebt / 1000}K)",
                        UIStyleHelper.GetIcon("badge_coin_stack"), "Rp20.000", Tone.Amber, false, false,
                        () => { EconomyManager.PayDarmaDebt(s, 20000); PopulateShopGrid(); });
                    AttachShopHint(debtTile, "Cicil utang ke Juragan Darma Rp20.000. Utang yang lunas membuka jalan ke akhir cerita terbaik.");
                }

                foreach (var g in GameDatabase.Gears)
                {
                    if (g.requiresBlackMarket && !s.story.blackMarketUnlocked) continue;
                    bool owned = g.category != GearCategory.Destructive && s.HasGear(g.id);
                    bool equipped = s.equippedGearId == g.id;
                    bool illegal = g.category == GearCategory.NetIllegal || g.category == GearCategory.Destructive;
                    bool trap = g.category == GearCategory.Trap;
                    if (trap && s.trapsLost > 0) owned = false; // lost bubu can be bought again
                    string badge = equipped ? "TERPASANG" : owned ? (trap ? "DIMILIKI" : "PASANG") : $"Rp{g.price:N0}";
                    Tone bt = equipped ? Tone.Emerald : owned ? Tone.Ocean : (illegal ? Tone.Crimson : Tone.Amber);
                    var gear = g;
                    var gearTile = UIStyleHelper.CreateItemTile(shopGridContent, "Gear_" + gear.id, gear.name,
                        UIStyleHelper.GetGearSprite(gear.id), badge, bt, equipped, owned,
                        () => { EconomyManager.BuyGear(s, gear.id); PopulateShopGrid(); });
                    AttachShopHint(gearTile, gear.description);
                }
            }
            else if (activeShopTab == 1)
            {
                foreach (var item in GameDatabase.ShopItems)
                {
                    if (item.category != ShopItemCategory.Consumable) continue;
                    bool owned = item.isPermanent && (s.HasUpgrade(item.id) || (item.id == "cons_guide_kkp" && s.hasPocketGuide));
                    var it = item;
                    var itemTile = UIStyleHelper.CreateItemTile(shopGridContent, "Item_" + it.id, it.name,
                        UIStyleHelper.GetIcon(UIStyleHelper.GetShopItemIconName(it.id)),
                        owned ? "DIMILIKI" : $"Rp{it.price:N0}", owned ? Tone.Emerald : Tone.Ocean, owned, owned,
                        owned ? (UnityEngine.Events.UnityAction)null : () => { EconomyManager.BuyShopItem(s, it.id); PopulateShopGrid(); });
                    AttachShopHint(itemTile, it.description);
                }
            }
            else
            {
                foreach (var item in GameDatabase.ShopItems)
                {
                    if (item.category == ShopItemCategory.Consumable) continue;
                    bool owned = s.HasUpgrade(item.id) || s.HasDecoration(item.id);
                    var it = item;
                    var upgTile = UIStyleHelper.CreateItemTile(shopGridContent, "Upg_" + it.id, it.name,
                        UIStyleHelper.GetIcon(UIStyleHelper.GetShopItemIconName(it.id)),
                        owned ? "TERPASANG" : $"Rp{it.price:N0}", owned ? Tone.Emerald : Tone.Amber, owned, owned,
                        owned ? (UnityEngine.Events.UnityAction)null : () => { EconomyManager.BuyShopItem(s, it.id); PopulateShopGrid(); });
                    AttachShopHint(upgTile, it.description);
                }
            }
        }

        // ------------------------------------------------------------------ Sleep & Daily Report
        public void OpenSleep()
        {
            var s = GameManager.Instance.State;
            int upkeep = EconomyManager.GetCurrentDailyUpkeep(s);
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            headerTxt.text = $"PENGINAPAN — AKHIR HARI {s.day}";
            bodyTxt.text = $"Biaya hidup, tambat & perawatan hari ini: Rp{upkeep:N0}.\nEmergency Rest gratis memulihkan 5/10 Energi.";

            if (s.money >= upkeep)
            {
                AddActionBtn($"Istirahat & Lanjut ke Hari {s.day + 1} (-Rp{upkeep:N0})", UIStyleHelper.ToneColor(Tone.Amber), () =>
                {
                    var rep = GameManager.Instance.EndDayAndSleep(false);
                    if (!GameManager.Instance.State.story.endingShown) ShowDailyReport(s.day - 1, rep);
                }, "ico_inn");
            }
            else
            {
                AddActionBtn("Emergency Rest Gratis (Energi 5/10)", UIStyleHelper.ToneColor(Tone.Ocean), () =>
                {
                    var rep = GameManager.Instance.EndDayAndSleep(true);
                    if (!GameManager.Instance.State.story.endingShown) ShowDailyReport(s.day - 1, rep);
                }, "ico_inn");
            }
            panelRoot.SetActive(true);
        }

        void ShowDailyReport(int finishedDay, List<DailyZoneRecoverySummary> summary)
        {
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            headerTxt.text = $"LAPORAN EKOLOGI HARI {finishedDay}";
            var s = GameManager.Instance.State;
            bodyTxt.text = $"Eco Keseluruhan: {EcoPopulationManager.CalculateEcoPercent(s)}%   ·   Reputasi: {s.reputation}/100";

            if (summary != null)
            {
                foreach (var z in summary)
                {
                    Tone t = z.nextPop >= z.maxPop * 0.65f ? Tone.Emerald : Tone.Amber;
                    AddRow(z.mapName, $"Populasi {z.prevPop} -> {z.nextPop}/{z.maxPop} (+{z.recoveredDelta})", $"Sampah {z.trashCount}", t, z.trashCount > 0 ? Tone.Crimson : Tone.Emerald, null);
                }
            }
            AddActionBtn("Mulai Hari Baru", UIStyleHelper.ToneColor(Tone.Emerald), Close, "ico_play");
            panelRoot.SetActive(true);
        }

        public void OpenHarborHelper()
        {
            var s = GameManager.Instance.State;
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            headerTxt.text = "KERJA TAMBAHAN DERMAGA (+Rp12.000)";
            bodyTxt.text = "Bantu Pak Sabar & Mbak Sari di dermaga (0 Energi, 1x per hari).";
            AddRow("Sortir Peti Ikan", "Bantu TPI merapikan keranjang hasil tangkap", "+Rp12.000", Tone.Emerald, Tone.Emerald, () => { EconomyManager.CompleteHarborHelper(s, "Sortir Peti"); Close(); });
            AddRow("Bersihkan Dermaga", "Angkut sampah plastik & tali tambat bekas", "+Rp12.000", Tone.Ocean, Tone.Emerald, () => { EconomyManager.CompleteHarborHelper(s, "Bersihkan Dermaga"); Close(); });
            AddRow("Rapikan Jaring Koperasi", "Susun alat tangkap ramah lingkungan", "+Rp12.000", Tone.Amber, Tone.Emerald, () => { EconomyManager.CompleteHarborHelper(s, "Rapikan Jaring"); Close(); });
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Reference / Fishdex (Dredge Open Parchment Book)
        public void OpenReference()
        {
            SwitchMode(3);
            headerTxt.text = "BUKU SAKU HUKUM KKP & FISHDEX";
            BuildBookTabs();
            PopulateBookFishdex();
            panelRoot.SetActive(true);
        }

        void BuildBookTabs()
        {
            ClearChildren(bookTabRow);
            AddBookTabBtn(0, "Semua");
            AddBookTabBtn(1, "Karang");
            AddBookTabBtn(2, "Laut Lepas");
            AddBookTabBtn(3, "Dilindungi");
        }

        void AddBookTabBtn(int idx, string label)
        {
            UIStyleHelper.CreateButton(bookTabRow, "BkF_" + idx, label,
                activeRefFilter == idx ? Tone.Emerald : Tone.Slate, () =>
                {
                    activeRefFilter = idx;
                    BuildBookTabs();
                    PopulateBookFishdex();
                }, new Vector2(116f, 36f));
        }

        void PopulateBookFishdex()
        {
            var s = GameManager.Instance.State;
            ClearChildren(bookListContent, bookListScroll);
            bookCountTxt.text = $"Tercatat: {s.fishdex.Count}/{GameDatabase.Species.Count} Spesies";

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

            if (first != null && !filtered.Exists(x => x.id == selectedSpeciesId))
                selectedSpeciesId = first.id;

            foreach (var spec in filtered)
            {
                var sp = spec;
                var fx = s.fishdex.Find(e => e.speciesId == sp.id);
                bool banned = sp.isProtected || sp.isCitesRestricted;
                string badge = sp.isProtected ? "DILINDUNGI" : sp.isCitesRestricted ? "CITES II" : $"{sp.SizeRuleShort} >= {sp.minLegalSizeCm}cm";
                string rec = fx != null ? $"{fx.caughtCount}x · Rekor {fx.bestSizeCm} cm" : "Belum tercatat";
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
                PreviewSpeciesInBook(target, s.fishdex.Find(e => e.speciesId == target.id));
            }
        }

        void PreviewSpeciesInBook(SpeciesDef sp, FishdexEntry fx)
        {
            selectedSpeciesId = sp.id;
            bool isReef = sp.mapId == "coral_reef";
            bookHabitatBanner.color = UIStyleHelper.ToneColor(isReef ? Tone.Emerald : Tone.Ocean);
            bookHabitatTxt.text = isReef ? "HABITAT: TERUMBU KARANG (JALUR IA)" : "HABITAT: LAUT LEPAS (JALUR II-III)";

            bookShowImg.sprite = UIStyleHelper.GetThumbnail(sp.modelId, "ico_fish");
            bookShowTitle.text = sp.localName;
            bookShowSub.text = sp.scientificName;

            bool banned = sp.isProtected || sp.isCitesRestricted;
            bookShowTag.text = sp.isProtected ? "DILINDUNGI PENUH" : sp.isCitesRestricted ? "CITES APPENDIX II" : $"{sp.SizeRuleShort} >= {sp.minLegalSizeCm} cm";
            UIStyleHelper.SetPillTone(bookShowTag, banned ? Tone.Crimson : Tone.Emerald, true);

            bookShowMeta.text = banned
                ? "WAJIB DILEPAS KEMBALI KE LAUT"
                : $"TPI Rp{sp.priceTPI:N0} · {(fx != null ? $"Rekor {fx.bestSizeCm} cm ({fx.caughtCount}x)" : "Belum tercatat")}";
            bookShowMeta.color = banned ? UIStyleHelper.ToneColor(Tone.Crimson) : new Color(0.11f, 0.36f, 0.22f);
            bookShowFact.text = sp.educationalFact;
        }

        // ------------------------------------------------------------------ Dialogue (Dredge NPC Portrait Overlay) & Random Event
        void OpenDialogue(DialogueRequest req)
        {
            activeDialogue = req;
            dialogueLineIdx = 0;
            RenderDialogueLine();
        }

        void RenderDialogueLine()
        {
            if (activeDialogue == null || activeDialogue.lines.Length == 0) { Close(); return; }
            panelRoot.SetActive(false);

            var line = activeDialogue.lines[dialogueLineIdx];
            dlgSpeakerTxt.text = line.speaker.ToUpperInvariant();
            dlgLineTxt.text = line.text;
            dlgPortraitImg.sprite = UIStyleHelper.GetNpcPortrait($"{line.npcId} {line.speaker}");

            ClearChildren(dlgChoicesCol);
            bool isLast = dialogueLineIdx >= activeDialogue.lines.Length - 1;
            if (!isLast)
            {
                UIStyleHelper.CreateButton(dlgChoicesCol, "Next", "Lanjut", Tone.Ocean,
                    () => { if (activeDialogue != null && dialogueLineIdx < activeDialogue.lines.Length - 1) { dialogueLineIdx++; RenderDialogueLine(); } },
                    new Vector2(300, 44), Color.white, "ico_arrow_right");
            }
            else if (activeDialogue.choices != null && activeDialogue.choices.Length > 0)
            {
                foreach (var c in activeDialogue.choices)
                {
                    var choice = c;
                    UIStyleHelper.CreateButton(dlgChoicesCol, "Choice", choice.label, Tone.Emerald,
                        () => { Close(); choice.onPick?.Invoke(); }, new Vector2(440, 44), Color.white, "ico_check");
                }
            }
            else
            {
                UIStyleHelper.CreateButton(dlgChoicesCol, "Done", "Mengerti", Tone.Emerald, () =>
                {
                    var cb = activeDialogue.onComplete;
                    Close();
                    cb?.Invoke();
                }, new Vector2(260, 44), Color.white, "ico_check");
            }

            dialogueRoot.SetActive(true);
        }

        void OpenRandomEvent(RandomEventData evt)
        {
            if (evt == null) return;
            SwitchMode(0);
            ClearChildren(contentList, listScroll);
            headerTxt.text = $"KEJADIAN LAUT: {evt.title}";
            bodyTxt.text = evt.description;
            AddActionBtn(evt.acceptLabel, UIStyleHelper.ToneColor(Tone.Emerald), () => { Close(); GameManager.Instance.ResolveRandomEvent(evt, true); }, "ico_check");
            AddActionBtn(evt.declineLabel, UIStyleHelper.ToneColor(Tone.Slate), () => { Close(); GameManager.Instance.ResolveRandomEvent(evt, false); }, "ico_close");
            panelRoot.SetActive(true);
        }

        // ------------------------------------------------------------------ Ending & Credits
        void OpenEnding(EndingResult res)
        {
            if (endingRoot == null) BuildEndingScreen();
            Close();

            Tone tone = res.isGood ? Tone.Emerald : Tone.Crimson;
            endTitle.text = res.title;
            endTag.text = res.isGood ? "AKHIR BAIK" : "AKHIR BURUK";
            UIStyleHelper.SetPillTone(endTag, tone, true);
            endSub.text = res.subtitle;
            endSub.color = Color.Lerp(UIStyleHelper.ToneColor(tone), Color.white, 0.35f);
            endBody.text = res.body;
            endCta.text = res.callToAction;
            SetStat(endEco,  res.ecoPercent >= 70 ? Tone.Emerald : res.ecoPercent >= 40 ? Tone.Amber : Tone.Crimson, "ECO", $"{res.ecoPercent}%");
            SetStat(endRep,  res.reputation >= 70 ? Tone.Emerald : res.reputation >= 40 ? Tone.Amber : Tone.Crimson, "REP", $"{res.reputation}/100");
            SetStat(endViol, res.totalViolations == 0 ? Tone.Emerald : res.totalViolations <= 3 ? Tone.Amber : Tone.Crimson, "LANGGAR", res.totalViolations.ToString());
            SetStat(endDebt, res.debtRemaining > 0 ? Tone.Amber : Tone.Emerald, "UTANG", $"Rp{res.debtRemaining:N0}");
            endingRoot.SetActive(true);
            GameEvents.RaiseSfx(res.isGood ? SfxType.Success : SfxType.Alarm);
        }

        static void SetStat(TextMeshProUGUI pill, Tone tone, string caption, string value)
        {
            UIStyleHelper.SetPillTone(pill, tone, false);
            pill.text = $"<size=11><color=#{UIStyleHelper.CaptionHex(tone)}>{caption}</color></size>  {value}";
        }

        void BuildEndingScreen()
        {
            var bg = UIStyleHelper.CreatePlankBackdrop(modalCanvas.transform, "EndingScreen", 0.94f);
            endingRoot = bg.gameObject;

            var card = UIStyleHelper.CreatePanel(bg, "EndingCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 700f));
            UIStyleHelper.StyleCard(card);
            UIStyleHelper.AddHeaderStrip(card, 84f);

            endTitle = UIStyleHelper.CreateText(card, "Title", "", 24, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
            endTitle.rectTransform.offsetMin = new Vector2(30, 616);
            endTitle.rectTransform.offsetMax = new Vector2(-220, 0);
            UIStyleHelper.Outline(endTitle, 0.22f, UIStyleHelper.InkDark);

            endTag = UIStyleHelper.CreatePill(card, "Tag", "", Tone.Emerald, new Vector2(170f, 32f), true, 14);
            var tagRt = (RectTransform)endTag.transform.parent;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(1f, 1f);
            tagRt.pivot = new Vector2(1f, 0.5f);
            tagRt.anchoredPosition = new Vector2(-28f, -42f);

            endSub = UIStyleHelper.CreateText(card, "Subtitle", "", 18, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            endSub.rectTransform.offsetMin = new Vector2(30, 560);
            endSub.rectTransform.offsetMax = new Vector2(-30, -100);

            endBody = UIStyleHelper.CreateText(card, "Body", "", 16, UIStyleHelper.TextBody, TextAnchor.UpperLeft);
            endBody.rectTransform.offsetMin = new Vector2(30, 260);
            endBody.rectTransform.offsetMax = new Vector2(-30, -146);
            endBody.lineSpacing = 9f;
            endBody.enableAutoSizing = true; endBody.fontSizeMin = 13; endBody.fontSizeMax = 16;

            var stats = new GameObject("Stats").AddComponent<RectTransform>();
            stats.SetParent(card, false);
            stats.anchorMin = new Vector2(0f, 0f); stats.anchorMax = new Vector2(1f, 0f);
            stats.pivot = new Vector2(0.5f, 0f);
            stats.sizeDelta = new Vector2(-60f, 46f);
            stats.anchoredPosition = new Vector2(0f, 196f);
            var hl = UIStyleHelper.AddHorizontalLayout(stats.gameObject, 12, 0);
            hl.childControlWidth = true; hl.childForceExpandWidth = true;
            endEco  = UIStyleHelper.CreatePill(stats, "Eco", "", Tone.Emerald, new Vector2(200f, 44f), false);
            endRep  = UIStyleHelper.CreatePill(stats, "Rep", "", Tone.Emerald, new Vector2(200f, 44f), false);
            endViol = UIStyleHelper.CreatePill(stats, "Viol", "", Tone.Emerald, new Vector2(200f, 44f), false);
            endDebt = UIStyleHelper.CreatePill(stats, "Debt", "", Tone.Emerald, new Vector2(200f, 44f), false);

            endCta = UIStyleHelper.CreateText(card, "CTA", "", 15, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter, FontStyle.Bold);
            endCta.rectTransform.offsetMin = new Vector2(30, 108);
            endCta.rectTransform.offsetMax = new Vector2(-30, -520);

            var bCredits = UIStyleHelper.CreateButton(card, "BtnCredits", "KREDIT", Tone.Slate, OpenCredits, new Vector2(220, 52), Color.white, "ico_star");
            bCredits.GetComponent<RectTransform>().anchoredPosition = new Vector2(-270, -296);
            var bFree = UIStyleHelper.CreateButton(card, "BtnFreePlay", "MODE BEBAS", Tone.Emerald, () =>
            {
                EndingEvaluator.EnableFreePlay(GameManager.Instance.State);
                endingRoot.SetActive(false);
            }, new Vector2(240, 52), Color.white, "ico_sail");
            bFree.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -296);
            var bNew = UIStyleHelper.CreateButton(card, "BtnNewGame", "MAIN BARU", Tone.Ocean, () =>
            {
                endingRoot.SetActive(false);
                GameManager.Instance.StartNewGame();
            }, new Vector2(220, 52), Color.white, "ico_play");
            bNew.GetComponent<RectTransform>().anchoredPosition = new Vector2(270, -296);

            BuildCredits();
            endingRoot.SetActive(false);
        }

        void BuildCredits()
        {
            var bg = UIStyleHelper.CreatePlankBackdrop(modalCanvas.transform, "CreditsScreen", 0.96f);
            creditsRoot = bg.gameObject;

            var view = UIStyleHelper.CreatePanel(bg, "View", Color.clear, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, -160f));
            view.gameObject.AddComponent<RectMask2D>();
            view.anchoredPosition = new Vector2(0f, 40f);

            string team = string.Join("\n", CreditsTeam);
            var t = UIStyleHelper.CreateText(view, "Roll",
                "<size=40><b><color=#F0C04E>LEGAL FISHING</color></b></size>\n" +
                "Simulasi Nelayan Berkelanjutan · SDG 14 Life Below Water\n\n\n" +
                "<size=14><color=#CBB799>PROYEK MATA KULIAH</color></size>\nComputer Graphic · Semester 5\n\n" +
                $"<size=14><color=#CBB799>TIM PENGEMBANG</color></size>\n{team}\n\n" +
                "<size=14><color=#CBB799>MODEL 3D & TEKSTUR</color></size>\nDibuat prosedural dengan Python di Blender\n\n" +
                "<size=14><color=#CBB799>ENGINE & TEKNOLOGI</color></size>\nUnity 6 (URP) · Shader air Gerstner · TextMeshPro · Input System\n\n" +
                "<size=14><color=#CBB799>RUJUKAN HUKUM PERIKANAN</color></size>\nUU No. 45/2009 tentang Perikanan · UU No. 6/2023 (Cipta Kerja)\nPermen KP No. 18/2021 · CITES Appendix II\n\n\n" +
                "<i>\"Laut yang lestari adalah warisan untuk anak cucu.\"</i>\n\n" +
                "<size=20><b>Terima kasih telah bermain.</b></size>",
                18, Color.white, TextAnchor.UpperCenter);
            creditsContent = t.rectTransform;
            creditsContent.anchorMin = new Vector2(0f, 1f); creditsContent.anchorMax = new Vector2(1f, 1f);
            creditsContent.pivot = new Vector2(0.5f, 1f);
            creditsContent.sizeDelta = new Vector2(0f, 1100f);
            t.lineSpacing = 6f;

            var close = UIStyleHelper.CreateButton(bg, "BtnCloseCredits", "TUTUP", Tone.Slate, () =>
            {
                creditsRoot.SetActive(false);
                endingRoot.SetActive(true);
            }, new Vector2(200, 48), Color.white, "ico_close");
            var cRt = close.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 60f);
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
