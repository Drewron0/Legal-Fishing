// Main Menu (3 carved wooden helm medallions over live 3D Camera_MainMenu sunset),
// bottom wooden utility bar, wooden Pause & visual Controls overlay.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DermagaLestari.World;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public class MainMenuAndPauseUI : MonoBehaviour
    {
        public static MainMenuAndPauseUI Instance { get; private set; }
        public static bool ShowOnFirstDockLoad = true;

        public bool IsMainMenuOpen => mainMenuPanel != null && mainMenuPanel.activeSelf;

        /// <summary>Main menu, pause or controls panel is showing (HUD bottom bars step aside).</summary>
        public bool IsOverlayOpen => (mainMenuPanel != null && mainMenuPanel.activeSelf) || (pausePanel != null && pausePanel.activeSelf)
                                     || (controlsPanel != null && controlsPanel.activeSelf);

        // Enter Play Mode runs without domain reload (ProjectSettings/EditorSettings): reset static state each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ShowOnFirstDockLoad = true; Instance = null; }

        Canvas canvas;
        GameObject mainMenuPanel, pausePanel, controlsPanel;
        RectTransform btnContinueRt, btnNewRt;
        TextMeshProUGUI continueTitleTxt, volTxt, pauseTitleTxt;
        GameObject btnMainMenuGo, btnExploreGo;
        RectTransform pauseCardRt;
        Slider volSlider;
        Image muteBtnIcon;
        const string VolumeKey = "dl_volume"; // PlayerPrefs: the volume used to reset every session (QA 2026-12-04)
        bool _paused;
        bool _muted;
        bool _wasFraming;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, AudioListener.volume); // the last volume the player chose
            BuildUI();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // GameBootstrap creates this after the first scene has loaded, so its sceneLoaded may already have fired.
        void Start() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (ShowOnFirstDockLoad)
            {
                // the very first scene decides: pressing Play in the Editor with a sea scene open must not open the main menu
                // later, on the first trip home (tester 2026-12-06: menu and Darma's dialogue at the same time)
                ShowOnFirstDockLoad = false;
                if (scene.name == "DockScene") OpenMainMenu();
            }
            else if (mainMenuPanel != null && mainMenuPanel.activeSelf)
            {
                LeaveMainMenu();
            }
        }

        void BuildUI()
        {
            canvas = UIStyleHelper.CreateOverlayCanvas("MainMenuPauseCanvas", 30);
            canvas.transform.SetParent(transform, false);

            // ================================================================== Main Menu (Reference #5)
            var mm = UIStyleHelper.CreatePanel(canvas.transform, "MainMenuPanel", Color.clear,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mm.GetComponent<Image>().raycastTarget = false;
            mainMenuPanel = mm.gameObject;

            // Cinematic layout (user reference 2026-11-29): the live 3D harbour fills the screen, a soft dark shade on the
            // right carries a large logo (top right) and a plain right-aligned text menu with a highlight bar.
            var shadeR = UIStyleHelper.CreateShade(mm, "ShadeRight", new Color(0.03f, 0.02f, 0.02f, 0f), new Color(0.03f, 0.02f, 0.02f, 0.80f), true);
            shadeR.anchorMin = new Vector2(0.38f, 0f);
            var shadeB = UIStyleHelper.CreateShade(mm, "ShadeBottom", new Color(0.02f, 0.01f, 0.01f, 0.60f), new Color(0.02f, 0.01f, 0.01f, 0f), false);
            shadeB.anchorMax = new Vector2(1f, 0.20f);

            var cream = new Color(1f, 0.95f, 0.85f);
            var ink = new Color(0.20f, 0.10f, 0.04f);
            var logo = new GameObject("Logo").AddComponent<RectTransform>();
            logo.SetParent(mm, false);
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(1f, 1f);
            logo.anchoredPosition = new Vector2(-90f, -70f);
            logo.sizeDelta = new Vector2(900f, 250f);
            // Logo only (user 2026-12-01: no slogan, no SDG/law line, no footer). Heading font, subtle controlled outline.
            var t1 = UIStyleHelper.CreateText(logo, "Title", "Legal\n<color=#FFCC73>Fishing</color>", 96, cream, TextAnchor.UpperRight, FontStyle.Bold);
            t1.rectTransform.offsetMin = Vector2.zero; t1.rectTransform.offsetMax = Vector2.zero;
            t1.textWrappingMode = TextWrappingModes.NoWrap;
            t1.lineSpacing = -16f;
            UIStyleHelper.Outline(t1, 0.06f, ink);

            var list = new GameObject("MenuList").AddComponent<RectTransform>();
            list.SetParent(mm, false);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(1f, 0.5f);
            list.anchoredPosition = new Vector2(-70f, -120f);
            list.sizeDelta = new Vector2(620f, 410f);
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 4f; vl.childAlignment = TextAnchor.UpperRight;
            vl.childControlWidth = false; vl.childControlHeight = false; vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

            var bCont = UIStyleHelper.CreateMenuItem(list, "BtnContinue", "Lanjutkan", () =>
            {
                // first launch ("Mulai berlayar"): nothing to continue, so start properly or the Day 1 story never plays
                // a seized boat ends the run: continuing starts a new one
                if (!SaveManager.HasSave || GameManager.Instance.State.bankrupt) GameManager.Instance.StartNewGame();
                LeaveMainMenu();
                GameBootstrap.LoadSceneForSavedLocation(GameManager.Instance); // saved at sea: continue there, not on the dock
            }, 60f, UIStyleHelper.H1Size);
            btnContinueRt = bCont.GetComponent<RectTransform>();
            continueTitleTxt = bCont.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            var bNew = UIStyleHelper.CreateMenuItem(list, "BtnNew", "Permainan baru", () =>
            {
                var hud = GameHUDController.Instance;
                if (hud != null && hud.modals != null) hud.modals.DiscardSuspended(); // a window of the old game must not come back
                GameManager.Instance.StartNewGame();
                LeaveMainMenu();
            }, 60f, UIStyleHelper.H1Size);
            btnNewRt = bNew.GetComponent<RectTransform>();
            UIStyleHelper.CreateMenuItem(list, "BtnFishdex", "Fishdex & Buku KKP", () =>
            {
                if (GameHUDController.Instance != null && GameHUDController.Instance.modals != null)
                    GameHUDController.Instance.modals.OpenReference();
            }, 60f, UIStyleHelper.H1Size);
            UIStyleHelper.CreateMenuItem(list, "BtnSettings", "Pengaturan", OpenSettingsFromMenu, 60f, UIStyleHelper.H1Size);
            UIStyleHelper.CreateMenuItem(list, "BtnHelp", "Panduan kontrol", () => { controlsPanel.SetActive(true); }, 60f, UIStyleHelper.H1Size);
            UIStyleHelper.CreateMenuItem(list, "BtnQuit", "Keluar", QuitGame, 60f, UIStyleHelper.H1Size);


            // ================================================================== Pause & Demo Panel
            // (tester 2026-11-30: X instead of "Lanjutkan Main", click outside to close, a real volume slider, scroll
            //  when the content is longer than the card, margins clear of the frame)
            var pmc = UIStyleHelper.CreateModalCard(canvas.transform, "PausePanel", new Vector2(560f, 500f), "Jeda & pengaturan",
                () => TogglePause(false), true, 64f, "ico_settings");
            pausePanel = pmc.backdrop.gameObject;
            pauseTitleTxt = pmc.title;
            pauseCardRt = pmc.card;
            var pList = UIStyleHelper.CreatePanel(pmc.body, "Scroll", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pList.GetComponent<Image>().raycastTarget = false;
            var col = UIStyleHelper.MakeScrollList(pList, 12, 4);
            col.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;

            // Volume: label, draggable slider, percentage
            var volRow = UIStyleHelper.CreatePanel(col, "VolRow", Color.clear, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 52f));
            volRow.GetComponent<Image>().raycastTarget = false;
            var volIco = UIStyleHelper.CreateIcon(volRow, "SndIco", "ico_sound_on", 28f, UIStyleHelper.GoldBrass);
            volIco.rectTransform.anchorMin = volIco.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            volIco.rectTransform.pivot = new Vector2(0f, 0.5f);
            volIco.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            volSlider = BuildSlider(volRow, new Vector2(46f, 0f), 300f);
            volSlider.onValueChanged.AddListener(v => { AudioListener.volume = v; _muted = v <= 0.01f; RefreshVolLabel(); });
            volTxt = UIStyleHelper.CreateText(volRow, "VolTxt", "100%", UIStyleHelper.TextRole.Body, Color.white, TextAnchor.MiddleRight);
            UIStyleHelper.SetNumberFace(volTxt);
            volTxt.rectTransform.anchorMin = volTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            volTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            volTxt.rectTransform.sizeDelta = new Vector2(78f, 40f);
            volTxt.rectTransform.anchoredPosition = Vector2.zero;
            volTxt.textWrappingMode = TextWrappingModes.NoWrap;

            UIStyleHelper.CreateButton(col, "BtnHelp", "Kontrol & simbol", Tone.Ocean, () => controlsPanel.SetActive(true), new Vector2(440f, 48f), Color.white, "ico_help");
            btnExploreGo = UIStyleHelper.CreateButton(col, "BtnExplore", "Jelajah dermaga", Tone.Ocean, () => { TogglePause(false); DockExploreController.Instance.Enter(); }, new Vector2(440f, 48f), Color.white, "ico_compass").gameObject;
            btnMainMenuGo = UIStyleHelper.CreateButton(col, "BtnMM", "Menu utama", Tone.Amber, () => { TogglePause(false); OpenMainMenu(); }, new Vector2(440f, 48f), Color.white, "ico_anchor").gameObject;

            if (SaveManager.IsQaSession) BuildQaControls(col);

            // ================================================================== Visual Controls & Icon Guide Panel
            var cmc = UIStyleHelper.CreateModalCard(canvas.transform, "ControlsPanel", new Vector2(780f, 690f), "Kontrol & panduan cepat",
                () => controlsPanel.SetActive(false), true, 64f, "ico_help");
            controlsPanel = cmc.backdrop.gameObject;
            var cList = UIStyleHelper.CreatePanel(cmc.body, "List", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cScroll = UIStyleHelper.MakeScrollList(cList, 8, 2);

            AddGuideRow(cScroll, "ico_sail", "W A S D / Panah", "Kemudikan perahu", Tone.Ocean);
            AddGuideRow(cScroll, "ico_rod", "Spasi", "Lempar pancing, tahan atau hentak saat menarik", Tone.Emerald);
            AddGuideRow(cScroll, "ico_ruler", "Ukur & sortir", "Ukur ikan, cek Buku Saku, lepas yang kecil/dilindungi", Tone.Amber);
            AddGuideRow(cScroll, "ico_bait", "Umpan", "Ikan lebih cepat menyambar dan zona tarik lebih lebar", Tone.Ocean);
            AddGuideRow(cScroll, "ico_clock", "Tunggu", "Waktu berjalan tanpa energi (bubu, malam)", Tone.Slate);
            AddGuideRow(cScroll, "ico_siren", "Patroli PSDKP", "Hindari alat ilegal; pelampung wajib mulai Hari 3", Tone.Crimson);
            AddGuideRow(cScroll, "ico_settings", "Esc", "Buka jeda dan pengaturan", Tone.Slate);

            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            mainMenuPanel.SetActive(false);
        }

        static void AddGuideRow(RectTransform parent, string iconName, string keyTitle, string desc, Tone tone)
        {
            var row = UIStyleHelper.CreateRowCard(parent, keyTitle, desc, "", tone, tone, null, 72f);
            row.sizeDelta = new Vector2(640f, 72f);
            var ic = UIStyleHelper.CreateIcon(row, "Ico", iconName, 34f, Color.white);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            var titleRt = row.Find("Title")?.GetComponent<RectTransform>();
            var subRt = row.Find("Sub")?.GetComponent<RectTransform>();
            if (titleRt != null) titleRt.offsetMin = new Vector2(70f, titleRt.offsetMin.y);
            if (subRt != null) subRt.offsetMin = new Vector2(70f, subRt.offsetMin.y);
        }

        public void OpenMainMenu()
        {
            Time.timeScale = 1f;
            _paused = false;
            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);

            bool hasSave = SaveManager.HasSave;
            if (continueTitleTxt != null)
            {
                if (hasSave && GameManager.Instance != null && GameManager.Instance.State != null && !GameManager.Instance.State.bankrupt)
                    continueTitleTxt.text = $"Lanjutkan  -  Hari {GameManager.Instance.State.day}";
                else
                    continueTitleTxt.text = "Mulai berlayar";
            }
            if (btnNewRt != null) btnNewRt.gameObject.SetActive(hasSave);

            // a dialogue or window that is open (pause -> Menu utama) waits behind the menu instead of showing on top of it
            if (GameHUDController.Instance != null && GameHUDController.Instance.modals != null)
                GameHUDController.Instance.modals.SuspendForMenu();
            SetHudVisible(false);
            mainMenuPanel.SetActive(true);
            if (EventSystem.current != null && btnContinueRt != null)
                EventSystem.current.SetSelectedGameObject(btnContinueRt.gameObject);
        }

        public void LeaveMainMenu()
        {
            mainMenuPanel.SetActive(false);
            SetHudVisible(true);
            if (GameHUDController.Instance != null && GameHUDController.Instance.modals != null)
                GameHUDController.Instance.modals.ResumeAfterMenu();
            var gm = GameManager.Instance;
            if (gm != null && gm.State != null) GameEvents.RaiseStateChanged();
        }

        void OpenSettingsFromMenu()
        {
            RefreshVolLabel();
            SetPauseMode(false);
            pausePanel.SetActive(true);
        }

        /// <summary>The same card serves as in-game pause and as settings from the main menu (audit 2026-12-01:
        /// "JEDA" and a "MENU UTAMA" button made no sense when already in the main menu).</summary>
        void SetPauseMode(bool inGame)
        {
            if (pauseTitleTxt != null) pauseTitleTxt.text = inGame ? "Jeda & pengaturan" : "Pengaturan";
            bool toMenu = inGame && !CutscenePlayer.BlocksMainMenu; // not during an acted scene: Lewati comes first
            if (btnMainMenuGo != null) btnMainMenuGo.SetActive(toMenu);
            bool explore = inGame && DockExploreController.AtQuietDock; // only at the dock, never from the main menu
            if (btnExploreGo != null) btnExploreGo.SetActive(explore);
            if (pauseCardRt != null) pauseCardRt.sizeDelta = new Vector2(560f, SaveManager.IsQaSession ? 500f : (toMenu ? 360f : 296f) + (explore ? 24f : 0f)); // no empty band (the QA panel only exists in -qa sessions)
        }

        void ToggleMute()
        {
            _muted = !_muted;
            AudioListener.volume = _muted ? 0f : 1f;
            if (muteBtnIcon != null)
                muteBtnIcon.sprite = UIStyleHelper.GetIcon(_muted ? "ico_sound_off" : "ico_sound_on");
            RefreshVolLabel();
        }

        static void SetHudVisible(bool visible)
        {
            var hud = GameHUDController.Instance;
            if (hud != null)
            {
                var c = hud.transform.Find("GameHUDCanvas")?.gameObject;
                if (c != null) c.SetActive(visible);
            }
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (DockExploreController.IsActive) { DockExploreController.Instance.Back(); return; }
                if (controlsPanel.activeSelf) { controlsPanel.SetActive(false); return; }
                if (mainMenuPanel.activeSelf) { if (pausePanel.activeSelf) pausePanel.SetActive(false); return; }
                TogglePause(!_paused);
            }
        }

        void LateUpdate()
        {
            var hud = GameHUDController.Instance;
            if (hud != null && hud.modals != null) hud.modals.SetAboveMainMenu(mainMenuPanel != null && mainMenuPanel.activeSelf);
            if (mainMenuPanel != null && mainMenuPanel.activeSelf)
            {
                var m = GameObject.Find("Camera_MainMenu");
                if (m != null)
                {
                    CameraShake.SetFraming(m.transform.position, m.transform.position + m.transform.forward * 10f, 1f);
                    _wasFraming = true;
                }
            }
            else if (_wasFraming)
            {
                CameraShake.SetFraming(Vector3.zero, Vector3.zero, 0f);
                _wasFraming = false;
            }
        }

        public void TogglePause(bool pause)
        {
            _paused = pause;
            Time.timeScale = pause ? 0f : 1f;
            RefreshVolLabel();
            if (pause) SetPauseMode(true);
            pausePanel.SetActive(pause);
        }

        void SetVolume(float delta)
        {
            AudioListener.volume = Mathf.Clamp01(AudioListener.volume + delta);
            _muted = AudioListener.volume <= 0.01f;
            RefreshVolLabel();
        }

        /// <summary>Horizontal slider that looks like one: dark groove, gold fill, round brass knob.</summary>
        static Slider BuildSlider(RectTransform parent, Vector2 leftPos, float width)
        {
            var root = new GameObject("VolSlider").AddComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0f, 0.5f);
            root.pivot = new Vector2(0f, 0.5f);
            root.anchoredPosition = leftPos;
            root.sizeDelta = new Vector2(width, 34f);
            var groove = UIStyleHelper.CreatePanel(root, "Groove", new Color(0.06f, 0.08f, 0.10f, 1f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
            UIStyleHelper.ApplySprite(groove.GetComponent<Image>(), UIStyleHelper.PillSprite);
            var fillArea = new GameObject("FillArea").AddComponent<RectTransform>();
            fillArea.SetParent(root, false);
            fillArea.anchorMin = new Vector2(0f, 0.5f); fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 12f);
            var fill = UIStyleHelper.CreatePanel(fillArea, "Fill", UIStyleHelper.GoldBrass, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UIStyleHelper.ApplySprite(fill.GetComponent<Image>(), UIStyleHelper.PillSprite);
            var handleArea = new GameObject("HandleArea").AddComponent<RectTransform>();
            handleArea.SetParent(root, false);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(15f, 0f); handleArea.offsetMax = new Vector2(-15f, 0f);
            // Slider stretches the handle over the full height of its area, so the height is "area minus 4" (34 - 4 = 30)
            var handle = UIStyleHelper.CreatePanel(handleArea, "Knob", Color.white, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(30f, -4f));
            var hImg = handle.GetComponent<Image>();
            UIStyleHelper.ApplySprite(hImg, UIStyleHelper.CircleWoodSprite, Image.Type.Simple);
            hImg.color = UIStyleHelper.GoldBrass;
            hImg.preserveAspect = true; // the knob stays round whatever the row height
            var sl = root.gameObject.AddComponent<Slider>();
            sl.fillRect = fill;
            sl.handleRect = handle;
            sl.targetGraphic = hImg;
            sl.direction = Slider.Direction.LeftToRight;
            sl.minValue = 0f; sl.maxValue = 1f;
            sl.value = AudioListener.volume;
            return sl;
        }

        void RefreshVolLabel()
        {
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume); // every volume change ends here
            if (volSlider != null && Mathf.Abs(volSlider.value - AudioListener.volume) > 0.001f) volSlider.SetValueWithoutNotify(AudioListener.volume);
            if (volTxt != null) volTxt.text = UIStyleHelper.Num($"{Mathf.RoundToInt(AudioListener.volume * 100)}%");
        }

        void BuildQaControls(RectTransform column)
        {
            var heading = UIStyleHelper.CreateCaptionText(column, "QaHeading", "Panel QA | Save terpisah",
                TextAnchor.MiddleCenter, UIStyleHelper.GoldBrass);
            heading.rectTransform.sizeDelta = new Vector2(440f, 28f);
            AddQaButton("QaSupplies", "Bekal uji", Tone.Emerald, s =>
            {
                s.money = Mathf.Max(s.money, 150000);
                s.energy = GameConfig.MaxEnergy;
                s.fuel = GameConfig.MaxFuel;
                s.baitUdangPacks = Mathf.Max(s.baitUdangPacks, 5);
            });
            AddQaButton("QaDay3", "Hari 3 | Terumbu", Tone.Slate, s => SetQaDay(s, 3));
            AddQaButton("QaDay5", "Hari 5 | Laut lepas", Tone.Slate, s =>
            {
                SetQaDay(s, 5);
                if (!s.HasUpgrade("upg_engine_efficient")) s.ownedUpgradeIds.Add("upg_engine_efficient");
            });
            AddQaButton("QaDay6", "Hari 6 | Malam", Tone.Amber, s =>
            {
                SetQaDay(s, 6);
                s.hoursWaitedToday = 14f;
            });
            AddQaButton("QaReefLow", "Populasi karang 6", Tone.Crimson, s => SetQaReef(s, 6));
            AddQaButton("QaReefHigh", "Populasi karang 20", Tone.Emerald, s => SetQaReef(s, 20));

            void AddQaButton(string id, string label, Tone tone, System.Action<GameState> change)
            {
                UIStyleHelper.CreateButton(column, id, label, tone, () =>
                {
                    var state = GameManager.Instance.State;
                    change(state);
                    GameEvents.RaiseStateChanged();
                    TogglePause(false);
                    GameEvents.RaiseToast($"[QA] {label}", ToastType.Info);
                }, new Vector2(440f, 44f));
            }
        }

        static void SetQaDay(GameState state, int day)
        {
            state.day = day;
            state.energy = GameConfig.MaxEnergy;
            state.fuel = GameConfig.MaxFuel;
            state.energyUsedToday = 0;
            state.hoursWaitedToday = 0f;
        }

        static void SetQaReef(GameState state, int population)
        {
            var reef = state.GetMap("coral_reef");
            if (reef != null) reef.population = population;
        }

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
