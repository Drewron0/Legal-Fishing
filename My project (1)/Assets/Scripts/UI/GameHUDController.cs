// Persistent HUD, Dock/Sea action bars, Minigame overlay, Catch Keep/Release popup,
// Patrol Radar Vignette, and Toast notifications.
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
        TextMeshProUGUI pillDay, pillMoney, pillEnergy, pillFuel, pillHold, pillEco, pillRep, pillSus, toastTxt;
        GameObject dockBar, seaBar, toastBox;
        bool patrolWasNear;
        float reelSfxTimer;
        GameObject tutorialBox;
        TextMeshProUGUI tutorialTxt;
        int tutorialStep = -1;

        static readonly string[] TutorialSteps =
        {
            "<b>TUTORIAL 1/5</b>  Klik <b>MELAUT</b> (atau kapal KM HARAPAN II) lalu pilih <b>Terumbu Karang</b>.",
            "<b>TUTORIAL 2/5</b>  Kemudikan kapal dengan <b>W/A/S/D</b> ke gerombolan ikan, lalu tekan <b>Lempar Alat</b>.",
            "<b>TUTORIAL 3/5</b>  Tekan <b>SPASI</b> saat jarum di <color=#34D399>zona hijau</color> (<color=#FACC15>emas</color> = Grade-A).",
            "<b>TUTORIAL 4/5</b>  Cek ukuran di Meja Sortir: <b>lepas</b> ikan di bawah ukuran minimum & satwa dilindungi.",
            "<b>TUTORIAL 5/5</b>  Pulang, jual ikan legal di <b>TPI</b>, lalu tidur di <b>Penginapan</b> untuk lanjut ke Hari 2."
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

        // Minigame UI
        GameObject minigamePanel;
        RectTransform mgGreenZone, mgSweetSpot, mgPointer;
        TextMeshProUGUI mgPullHintTxt;

        // Catch Sort UI
        GameObject catchPanel;
        TextMeshProUGUI catchTitleTxt, catchInfoTxt, catchWarningTxt, catchTagTxt;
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

            // Radar vignette = post-process ScreenFx.SetAlert01 (see Update), not a UI panel.

            // Top Bar
            var topBar = UIStyleHelper.CreatePanel(hudCanvas.transform, "TopHUD", UIStyleHelper.Navy,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -45f), new Vector2(-24f, 76f));
            UIStyleHelper.StyleCard(topBar, true, UIStyleHelper.Navy);
            var topLayout = UIStyleHelper.AddHorizontalLayout(topBar.gameObject, 10, 16);
            topLayout.childControlWidth = true;
            topLayout.childForceExpandWidth = true;

            pillDay = HudPill(topBar, "PillDay", Tone.Slate, 2.1f);
            pillMoney = HudPill(topBar, "PillMoney", Tone.Emerald, 1.3f);
            pillEnergy = HudPill(topBar, "PillEnergy", Tone.Amber, 1f);
            pillFuel = HudPill(topBar, "PillFuel", Tone.Ocean, 1f);
            pillHold = HudPill(topBar, "PillHold", Tone.Slate, 1f);
            pillEco = HudPill(topBar, "PillEco", Tone.Emerald, 1f);
            pillRep = HudPill(topBar, "PillRep", Tone.Slate, 1.3f);
            pillSus = HudPill(topBar, "PillSus", Tone.Slate, 1f);

            // Toast Banner
            var tRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "ToastBanner", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(820f, 46f));
            UIStyleHelper.StyleCard(tRt);
            toastTxt = UIStyleHelper.CreateText(tRt, "ToastText", "", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            toastTxt.rectTransform.offsetMin = new Vector2(16, 2);
            toastTxt.rectTransform.offsetMax = new Vector2(-16, -2);
            toastTxt.enableAutoSizing = true;
            toastTxt.fontSizeMin = 12;
            toastTxt.fontSizeMax = 16;
            toastBox = tRt.gameObject;
            toastBox.SetActive(false);

            // Day-1 tutorial hint card (top-left, under the HUD); text follows the player's current step
            var hRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "TutorialHint", UIStyleHelper.NavyCard,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(430f, 74f));
            hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(24f, -96f);
            UIStyleHelper.StyleCard(hRt);
            var accent = UIStyleHelper.CreatePanel(hRt, "Accent", UIStyleHelper.ToneColor(Tone.Amber),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(10f, 0f), new Vector2(5f, -16f));
            accent.GetComponent<Image>().raycastTarget = false;
            tutorialTxt = UIStyleHelper.CreateText(hRt, "Hint", "", 14, UIStyleHelper.TextBody, TextAnchor.MiddleLeft);
            tutorialTxt.rectTransform.offsetMin = new Vector2(24, 6);
            tutorialTxt.rectTransform.offsetMax = new Vector2(-14, -6);
            tutorialBox = hRt.gameObject;
            tutorialBox.SetActive(false);

            // Bottom Dock Bar
            var dockRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "DockBar", UIStyleHelper.Navy,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(1380f, 68f));
            UIStyleHelper.StyleCard(dockRt, true, UIStyleHelper.Navy);
            UIStyleHelper.AddHorizontalLayout(dockRt.gameObject, 10, 10);
            dockBar = dockRt.gameObject;

            UIStyleHelper.CreateButton(dockRt, "BtnTPI", "TPI (Jual Legal)", new Color(0.06f, 0.62f, 0.42f), Color.white, () => modals.OpenMarket(false), new Vector2(165, 48));
            btnBlackMarket = UIStyleHelper.CreateButton(dockRt, "BtnTikus", "Dermaga Tikus", new Color(0.45f, 0.16f, 0.24f), Color.white, () => modals.OpenMarket(true), new Vector2(150, 48));
            UIStyleHelper.CreateButton(dockRt, "BtnShop", "Toko & SPBUN", new Color(0.05f, 0.48f, 0.78f), Color.white, () => modals.OpenShop(), new Vector2(155, 48));
            UIStyleHelper.CreateButton(dockRt, "BtnSleep", "Penginapan (Tidur)", new Color(0.75f, 0.44f, 0.08f), Color.white, () => modals.OpenSleep(), new Vector2(175, 48));
            btnHarborHelper = UIStyleHelper.CreateButton(dockRt, "BtnHelper", "Kerja Dermaga", new Color(0.85f, 0.62f, 0.10f), Color.black, () => modals.OpenHarborHelper(), new Vector2(150, 48));
            btnDisposeTrash = UIStyleHelper.CreateButton(dockRt, "BtnTrash", "Buang Sampah", new Color(0.15f, 0.55f, 0.35f), Color.white, () => EcoPopulationManager.DisposeWrappersAtDock(GameManager.Instance.State), new Vector2(155, 48));
            UIStyleHelper.CreateButton(dockRt, "BtnGuide", "Buku KKP & Fishdex", new Color(0.24f, 0.32f, 0.45f), Color.white, () => modals.OpenReference(), new Vector2(175, 48));
            UIStyleHelper.CreateButton(dockRt, "BtnDepart", "MELAUT >>", new Color(0.02f, 0.60f, 0.85f), Color.white, () => modals.OpenMapSelect(), new Vector2(150, 48));

            // Bottom Sea Bar
            var seaRt = UIStyleHelper.CreatePanel(hudCanvas.transform, "SeaBar", UIStyleHelper.Navy,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(1140f, 68f));
            UIStyleHelper.StyleCard(seaRt, true, UIStyleHelper.Navy);
            UIStyleHelper.AddHorizontalLayout(seaRt.gameObject, 12, 10);
            seaBar = seaRt.gameObject;

            btnCast = UIStyleHelper.CreateButton(seaRt, "BtnCast", "Lempar Alat (-1 Energi)", new Color(0.02f, 0.55f, 0.85f), Color.white, OnCastClicked, new Vector2(220, 48));
            UIStyleHelper.CreateButton(seaRt, "BtnBait", "Pakai Umpan", new Color(0.22f, 0.44f, 0.62f), Color.white, ToggleBait, new Vector2(150, 48));
            UIStyleHelper.CreateButton(seaRt, "BtnMeal", "Makan Bekal", new Color(0.75f, 0.44f, 0.08f), Color.white, EatMealAtSea, new Vector2(150, 48));
            btnCollectTrash = UIStyleHelper.CreateButton(seaRt, "BtnClean", "Pungut Sampah", new Color(0.08f, 0.64f, 0.42f), Color.white, () => EcoPopulationManager.CollectOceanTrash(GameManager.Instance.State, GameManager.Instance.State.currentLocation), new Vector2(170, 48));
            UIStyleHelper.CreateButton(seaRt, "BtnReturn", "Kembali ke Dermaga", new Color(0.32f, 0.38f, 0.48f), Color.white, () => GameManager.Instance.ReturnToDock(LoadUnityScene), new Vector2(200, 48));

            BuildMinigamePanel();
            BuildCatchSortPanel();
            BuildWrapperChoicePanel();
        }

        static TextMeshProUGUI HudPill(RectTransform bar, string name, Tone tone, float flex)
        {
            var t = UIStyleHelper.CreatePill(bar, name, "", tone, new Vector2(120f, 44f), false, 16);
            var le = t.transform.parent.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 96f;
            le.flexibleWidth = flex;
            return t;
        }

        /// <summary>"CAPTION value" pill text; the value uses tabular digits.</summary>
        static void SetPill(TextMeshProUGUI pill, Tone tone, string caption, string value)
        {
            UIStyleHelper.SetPillTone(pill, tone, false);
            pill.text = $"<size=12><color=#{UIStyleHelper.CaptionHex(tone)}>{caption}</color></size>  {value}";
        }

        void BuildMinigamePanel()
        {
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "MinigamePanel", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 240f));
            UIStyleHelper.StyleCard(rt);
            minigamePanel = rt.gameObject;

            var title = UIStyleHelper.CreateText(rt, "Title", "Ikan Menyambar! Tekan SPASI atau TARIK di zona hijau", 20, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(20, 175);
            title.rectTransform.offsetMax = new Vector2(-20, -16);
            title.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            title.enableAutoSizing = true;
            title.fontSizeMin = 14;
            title.fontSizeMax = 20;

            mgPullHintTxt = UIStyleHelper.CreateText(rt, "PullHint", "Pola Tarikan: ...", 16, new Color(0.7f, 0.92f, 1f), TextAnchor.MiddleCenter);
            mgPullHintTxt.rectTransform.anchoredPosition = new Vector2(0, 42);

            var track = UIStyleHelper.CreatePanel(rt, "Track", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(460f, 38f));
            track.GetComponent<Image>().color = new Color(0.04f, 0.08f, 0.14f, 1f);
            // 2 px cyan frame: a slightly larger panel drawn just behind the track
            var frame = UIStyleHelper.CreatePanel(rt, "TrackFrame", new Color(0.40f, 0.83f, 0.96f, 0.55f),
                track.anchorMin, track.anchorMax, track.anchoredPosition, track.sizeDelta + new Vector2(4f, 4f));
            frame.GetComponent<Image>().raycastTarget = false;
            frame.SetSiblingIndex(track.GetSiblingIndex());

            // Zones are positioned by their LEFT edge (FishingSession.*Start), so pivot x = 0.
            mgGreenZone = UIStyleHelper.CreatePanel(track, "GreenZone", new Color(0.204f, 0.827f, 0.600f, 0.95f), // #34D399
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            mgGreenZone.pivot = new Vector2(0f, 0.5f);
            mgSweetSpot = UIStyleHelper.CreatePanel(track, "SweetSpot", new Color(0.980f, 0.800f, 0.082f, 1f), // #FACC15
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            mgSweetSpot.pivot = new Vector2(0f, 0.5f);
            var hl = mgSweetSpot.gameObject.AddComponent<Outline>();
            hl.effectColor = new Color(1f, 0.97f, 0.75f, 0.95f);
            hl.effectDistance = new Vector2(1.5f, 0f);
            mgPointer = UIStyleHelper.CreatePanel(track, "Pointer", Color.white,
                new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 12f));
            var po = mgPointer.gameObject.AddComponent<Outline>();
            po.effectColor = new Color(0.976f, 0.451f, 0.086f, 1f); // orange #F97316
            po.effectDistance = new Vector2(2f, 2f);

            var btnReel = UIStyleHelper.CreateButton(rt, "BtnReel", "TARIK! (SPASI)", new Color(0.08f, 0.68f, 0.42f), Color.white, FinishMinigame, new Vector2(220, 46));
            btnReel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-115, -72);

            var btnCut = UIStyleHelper.CreateButton(rt, "BtnCut", "Potong Tali (Lepas Cepat)", new Color(0.75f, 0.28f, 0.22f), Color.white, CutLineEarly, new Vector2(220, 46));
            btnCut.GetComponent<RectTransform>().anchoredPosition = new Vector2(115, -72);

            minigamePanel.SetActive(false);
        }

        void BuildCatchSortPanel()
        {
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "CatchSortPanel", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(560f, 320f));
            UIStyleHelper.StyleCard(rt);
            catchPanel = rt.gameObject;

            catchTitleTxt = UIStyleHelper.CreateText(rt, "Title", "Hasil Tangkapan", 22, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            catchTitleTxt.rectTransform.offsetMin = new Vector2(18, 250);
            catchTitleTxt.rectTransform.offsetMax = new Vector2(-18, -16);

            // Legality tag: LEGAL (green) / TERLALU KECIL (amber) / DILINDUNGI (red)
            catchTagTxt = UIStyleHelper.CreatePill(rt, "LegalTag", "LEGAL", Tone.Emerald, new Vector2(230f, 30f), true, 14);
            var tagRt = (RectTransform)catchTagTxt.transform.parent;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(0.5f, 1f);
            tagRt.anchoredPosition = new Vector2(0, -72);

            catchInfoTxt = UIStyleHelper.CreateText(rt, "Info", "", 16, UIStyleHelper.TextBody, TextAnchor.MiddleCenter);
            catchInfoTxt.rectTransform.offsetMin = new Vector2(24, 128);
            catchInfoTxt.rectTransform.offsetMax = new Vector2(-24, -94);

            catchWarningTxt = UIStyleHelper.CreateText(rt, "Warn", "", 14, new Color(0.99f, 0.83f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
            catchWarningTxt.rectTransform.offsetMin = new Vector2(24, 86);
            catchWarningTxt.rectTransform.offsetMax = new Vector2(-24, -194);

            var btnRel = UIStyleHelper.CreateButton(rt, "BtnRelease", "RELEASE (Lepas)", new Color(0.08f, 0.68f, 0.42f), Color.white, () => ResolveSort(false), new Vector2(220, 50));
            btnRel.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120, -115);

            var btnKeep = UIStyleHelper.CreateButton(rt, "BtnKeep", "KEEP (Simpan)", new Color(0.05f, 0.50f, 0.82f), Color.white, () => ResolveSort(true), new Vector2(220, 50));
            btnKeep.GetComponent<RectTransform>().anchoredPosition = new Vector2(120, -115);

            catchPanel.SetActive(false);
        }

        void BuildWrapperChoicePanel()
        {
            var rt = UIStyleHelper.CreatePanel(hudCanvas.transform, "WrapperPanel", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 220f));
            UIStyleHelper.StyleCard(rt);
            wrapperPanel = rt.gameObject;

            var t = UIStyleHelper.CreateText(rt, "Msg", "Energi +2! Ada 1 bungkus plastik bekas nasi bungkus.\nApa yang akan kamu lakukan?", 16, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            t.rectTransform.offsetMin = new Vector2(24, 95);
            t.rectTransform.offsetMax = new Vector2(-24, -20);

            var b1 = UIStyleHelper.CreateButton(rt, "Store", "Simpan di Kapal\n(Buang di Tong)", new Color(0.08f, 0.65f, 0.42f), Color.white, () => ResolveWrapper(true), new Vector2(200, 56));
            b1.GetComponent<RectTransform>().anchoredPosition = new Vector2(-110, -55);

            var b2 = UIStyleHelper.CreateButton(rt, "Throw", "Buang ke Laut\n(Polusi + Pelanggaran)", new Color(0.80f, 0.22f, 0.22f), Color.white, () => ResolveWrapper(false), new Vector2(200, 56));
            b2.GetComponent<RectTransform>().anchoredPosition = new Vector2(110, -55);

            wrapperPanel.SetActive(false);
        }

        public void RefreshHUD()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;

            string locName = s.currentLocation == "dock" ? "Dermaga" : (GameDatabase.GetMap(s.currentLocation)?.name ?? s.currentLocation);
            int hour = Mathf.FloorToInt(GameConfig.DayStartHour + s.energyUsedToday * GameConfig.HoursPerEnergy);
            string N(object v) => UIStyleHelper.Num(v.ToString());
            SetPill(pillDay, Tone.Slate, $"HARI {N($"{s.day}/{GameConfig.CampaignDays}")}", $"{N($"{hour:00}:00")}  ·  {locName}");

            int maxStore = EconomyManager.GetMaxStorage(s);
            SetPill(pillMoney, Tone.Emerald, "UANG", "Rp" + N(s.money.ToString("N0")));
            SetPill(pillEnergy, s.energy <= 2 ? Tone.Crimson : Tone.Amber, "ENERGI", N($"{s.energy}/10"));
            SetPill(pillFuel, s.fuel <= 2 ? Tone.Crimson : Tone.Ocean, "BBM", N($"{s.fuel}/20"));
            SetPill(pillHold, s.storage.Count >= maxStore ? Tone.Amber : Tone.Slate, "PALKA", N($"{s.storage.Count}/{maxStore}"));

            int eco = EcoPopulationManager.CalculateEcoPercent(s);
            SetPill(pillEco, eco >= 70 ? Tone.Emerald : eco >= 40 ? Tone.Amber : Tone.Crimson, "ECO", N($"{eco}%"));
            bool ecolabel = EconomyManager.HasEcolabelBonus(s);
            SetPill(pillRep, ecolabel ? Tone.Emerald : Tone.Slate, ecolabel ? "REP · EKOLABEL" : "REPUTASI", N(s.reputation));
            SetPill(pillSus, s.suspicion >= 60 ? Tone.Crimson : s.suspicion >= 30 ? Tone.Amber : Tone.Slate, "CURIGA", N($"{s.suspicion}%"));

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
            if (step != tutorialStep) // only touches UI when the step changes
            {
                tutorialStep = step;
                tutorialBox.SetActive(step >= 0);
                if (step >= 0) tutorialTxt.text = TutorialSteps[step];
            }

            // Patrol radar: red/blue vignette grows as PSDKP closes in; siren once when entering detection range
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

            // Tick Fishing Minigame
            if (gm.ActiveFishing != null && gm.ActiveFishing.IsActive)
            {
                gm.ActiveFishing.Tick(Time.deltaTime);
                UpdateMinigameVisuals(gm.ActiveFishing);
                reelSfxTimer -= Time.deltaTime;
                if (reelSfxTimer <= 0f) // reel clicks while the fish fights
                {
                    reelSfxTimer = 0.55f;
                    DermagaLestari.World.SfxLibrary.Play(DermagaLestari.World.SfxId.Reel, 0.35f);
                }
                if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) FinishMinigame();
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
                string habitatLabel = string.IsNullOrEmpty(habitatSpeciesId) ? "" : $" [Area: {GameDatabase.GetSpecies(habitatSpeciesId)?.localName}]";
                mgPullHintTxt.text = "Pola Tarikan: " + DescribePullStyle(gm.ActiveFishing.CurrentPullStyle) + habitatLabel;
            }
        }

        void UpdateMinigameVisuals(FishingSession f)
        {
            const float trackW = 460f;
            mgGreenZone.anchoredPosition = new Vector2(f.GreenZoneStart * trackW, 0);
            mgGreenZone.sizeDelta = new Vector2(f.GreenZoneWidth * trackW, 0);
            mgSweetSpot.anchoredPosition = new Vector2(f.SweetSpotStart * trackW, 0);
            mgSweetSpot.sizeDelta = new Vector2(f.SweetSpotWidth * trackW, 0);
            mgPointer.anchoredPosition = new Vector2(f.PointerPos * trackW, 0);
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
            pendingSortFish = fish;
            if (sortingTable != null) sortingTable.ShowFishOnTable(fish);

            var spec = GameDatabase.GetSpecies(fish.speciesId);
            catchTitleTxt.text = $"{fish.speciesName} — {fish.sizeCm} cm";

            bool legal = fish.status == FishLegalStatus.LegalSize, small = fish.status == FishLegalStatus.TooSmall;
            catchTagTxt.text = legal ? "LEGAL" : small ? "TERLALU KECIL" : "DILINDUNGI";
            UIStyleHelper.SetPillTone(catchTagTxt, legal ? Tone.Emerald : small ? Tone.Amber : Tone.Crimson, true);

            string statusStr = legal
                ? $"Min {fish.minLegalSizeCm} cm  ·  Harga TPI: Rp{EconomyManager.GetLegalTpiPrice(GameManager.Instance.State, fish):N0}"
                : small
                    ? $"Di bawah {fish.minLegalSizeCm} cm — Wajib Lepas!"
                    : "Satwa dilindungi / CITES II — Wajib Lepas!";

            catchInfoTxt.text = $"{statusStr}\n\n{(spec != null ? spec.educationalFact : "")}";
            catchWarningTxt.text = fish.status != FishLegalStatus.LegalSize
                ? "Menyimpan ikan ini berisiko disita & didenda saat pemeriksaan!"
                : (fish.isGradeA ? "Grade-A (+15% harga TPI)!" : "");
            catchPanel.SetActive(true);
        }

        void ResolveSort(bool keep)
        {
            catchPanel.SetActive(false);
            if (sortingTable != null) sortingTable.ClearTable();
            GameManager.Instance.ResolveCatchDecision(pendingSortFish, keep);
            pendingSortFish = null;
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
            if (gm.State.bekalKertasPacks > 0)
            {
                gm.UseMealPack(true);
            }
            else if (gm.State.nasiBungkusPacks > 0)
            {
                if (gm.UseMealPack(false)) wrapperPanel.SetActive(true);
            }
            else
            {
                ShowToast("Tidak membawa bekal! Beli di Toko Pancing.", ToastType.Warn);
            }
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
            PullStyle.Steady => "Stabil & ringan (Ikan Karang)",
            PullStyle.Darting => "Gesit menyentak tiba-tiba (Pelagis Cepat)",
            PullStyle.HeavyBottom => "Menahan berat di dasar (Kakap/Kerapu)",
            PullStyle.ThrashingGiant => "Tarikan raksasa liar (Tuna!)",
            PullStyle.SlowSteadyProtected => "Sangat berat tapi lambat konstan (Awas Satwa Dilindungi!)",
            _ => "Normal"
        };

        public static void LoadUnityScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }
    }
}
