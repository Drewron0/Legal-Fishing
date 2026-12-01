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
        GameObject btnMainMenuGo;
        RectTransform pauseCardRt;
        Slider volSlider;
        Image muteBtnIcon;
        bool _paused;
        bool _muted;
        bool _wasFraming;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        // GameBootstrap creates this after the first scene has loaded, so its sceneLoaded may already have fired.
        void Start() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (ShowOnFirstDockLoad && scene.name == "DockScene")
            {
                ShowOnFirstDockLoad = false;
                OpenMainMenu();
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
            var t1 = UIStyleHelper.CreateText(logo, "Title", "LEGAL", 104, cream, TextAnchor.UpperRight, FontStyle.Bold);
            UIStyleHelper.ApplyTitleFont(t1);
            t1.rectTransform.offsetMin = new Vector2(0f, 100f); t1.rectTransform.offsetMax = Vector2.zero;
            t1.textWrappingMode = TextWrappingModes.NoWrap;
            UIStyleHelper.Outline(t1, 0.11f, ink);
            // game title is "Legal Fishing" (user 2026-11-29); body font with tracking under the Cinzel word
            var t2 = UIStyleHelper.CreateText(logo, "Title2", "FISHING", 46, new Color(1f, 0.80f, 0.45f), TextAnchor.UpperRight, FontStyle.Bold);
            t2.rectTransform.offsetMin = new Vector2(0f, 40f); t2.rectTransform.offsetMax = new Vector2(-6f, -128f);
            t2.textWrappingMode = TextWrappingModes.NoWrap;
            t2.characterSpacing = 42f;
            UIStyleHelper.Outline(t2, 0.11f, ink);
            var tag = UIStyleHelper.CreateText(logo, "Tagline", "SIMULATOR NELAYAN   -   SDG 14   -   HUKUM PERIKANAN RI", 18,
                new Color(0.95f, 0.90f, 0.80f, 0.9f), TextAnchor.UpperRight, FontStyle.Bold);
            tag.rectTransform.offsetMin = Vector2.zero; tag.rectTransform.offsetMax = new Vector2(-8f, -204f);
            tag.characterSpacing = 4f;
            tag.textWrappingMode = TextWrappingModes.NoWrap;

            var list = new GameObject("MenuList").AddComponent<RectTransform>();
            list.SetParent(mm, false);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(1f, 0.5f);
            list.anchoredPosition = new Vector2(-70f, -120f);
            list.sizeDelta = new Vector2(620f, 380f);
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 2f; vl.childAlignment = TextAnchor.UpperRight;
            vl.childControlWidth = false; vl.childControlHeight = false; vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

            var bCont = UIStyleHelper.CreateMenuItem(list, "BtnContinue", "Lanjutkan", () => LeaveMainMenu(), 58f, 38);
            btnContinueRt = bCont.GetComponent<RectTransform>();
            continueTitleTxt = bCont.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            var bNew = UIStyleHelper.CreateMenuItem(list, "BtnNew", "Permainan Baru", () =>
            {
                GameManager.Instance.StartNewGame();
                LeaveMainMenu();
            }, 58f, 38);
            btnNewRt = bNew.GetComponent<RectTransform>();
            UIStyleHelper.CreateMenuItem(list, "BtnFishdex", "Fishdex & Buku KKP", () =>
            {
                if (GameHUDController.Instance != null && GameHUDController.Instance.modals != null)
                    GameHUDController.Instance.modals.OpenReference();
            }, 58f, 38);
            UIStyleHelper.CreateMenuItem(list, "BtnSettings", "Pengaturan", OpenSettingsFromMenu, 58f, 38);
            UIStyleHelper.CreateMenuItem(list, "BtnHelp", "Panduan Kontrol", () => { controlsPanel.SetActive(true); }, 58f, 38);
            UIStyleHelper.CreateMenuItem(list, "BtnQuit", "Keluar", QuitGame, 58f, 38);

            var hint = UIStyleHelper.CreateText(mm, "Hint", "W / S atau mouse untuk memilih      Enter untuk masuk", 16,
                new Color(0.95f, 0.90f, 0.80f, 0.75f), TextAnchor.LowerRight);
            hint.rectTransform.offsetMin = new Vector2(90f, 54f); hint.rectTransform.offsetMax = new Vector2(-78f, -20f);
            var cr = UIStyleHelper.CreateText(mm, "Credit", "Proyek Grafika Komputer  -  SDG 14  -  UU 45/2009  -  Permen KP 7/2024 jo. 5/2026",
                14, new Color(1f, 0.94f, 0.82f, 0.62f), TextAnchor.LowerRight);
            cr.rectTransform.offsetMin = new Vector2(90f, 24f); cr.rectTransform.offsetMax = new Vector2(-78f, -20f);

            // ================================================================== Pause & Demo Panel
            // (tester 2026-11-30: X instead of "Lanjutkan Main", click outside to close, a real volume slider, scroll
            //  when the content is longer than the card, margins clear of the frame)
            var pmc = UIStyleHelper.CreateModalCard(canvas.transform, "PausePanel", new Vector2(560f, 486f), "JEDA & PENGATURAN",
                () => TogglePause(false), true, 64f);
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
            volTxt = UIStyleHelper.CreateText(volRow, "VolTxt", "100%", 16, Color.white, TextAnchor.MiddleRight, FontStyle.Bold);
            volTxt.rectTransform.anchorMin = volTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            volTxt.rectTransform.pivot = new Vector2(1f, 0.5f);
            volTxt.rectTransform.sizeDelta = new Vector2(74f, 40f);
            volTxt.rectTransform.anchoredPosition = Vector2.zero;
            volTxt.textWrappingMode = TextWrappingModes.NoWrap;

            UIStyleHelper.CreateButton(col, "BtnHelp", "KONTROL & SIMBOL", Tone.Ocean, () => controlsPanel.SetActive(true), new Vector2(440f, 48f), Color.white, "ico_help");
            btnMainMenuGo = UIStyleHelper.CreateButton(col, "BtnMM", "MENU UTAMA", Tone.Amber, () => { TogglePause(false); OpenMainMenu(); }, new Vector2(440f, 48f), Color.white, "ico_anchor").gameObject;

            // Demo shortcuts for the live showcase / QA
            var demoHead = UIStyleHelper.CreateCaptionText(col, "DemoHead", "LOMPAT DEMO", TextAnchor.MiddleCenter, UIStyleHelper.GoldBrass);
            demoHead.rectTransform.sizeDelta = new Vector2(440f, 26f);
            var demoRow = UIStyleHelper.CreatePanel(col, "DemoRow", Color.clear, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 46f));
            demoRow.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddHorizontalLayout(demoRow.gameObject, 9, 0);
            UIStyleHelper.CreateButton(demoRow, "DemoH3", "HARI 3", Tone.Slate, () => JumpDemoDay(3), new Vector2(140f, 44f));
            UIStyleHelper.CreateButton(demoRow, "DemoH5", "HARI 5", Tone.Slate, () => JumpDemoDay(5), new Vector2(140f, 44f));
            UIStyleHelper.CreateButton(demoRow, "DemoH6", "ENDING", Tone.Amber, () => JumpDemoDay(6), new Vector2(140f, 44f));
            var demoRow2 = UIStyleHelper.CreatePanel(col, "DemoRow2", Color.clear, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 46f));
            demoRow2.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddHorizontalLayout(demoRow2.gameObject, 10, 0);
            UIStyleHelper.CreateButton(demoRow2, "DemoEcoLow", "ECO 30%", Tone.Crimson, () => SetDemoEco(6), new Vector2(215f, 44f));
            UIStyleHelper.CreateButton(demoRow2, "DemoEcoHigh", "ECO 100%", Tone.Emerald, () => SetDemoEco(20), new Vector2(215f, 44f));

            // ================================================================== Visual Controls & Icon Guide Panel
            var cmc = UIStyleHelper.CreateModalCard(canvas.transform, "ControlsPanel", new Vector2(760f, 668f), "KONTROL & PANDUAN CEPAT",
                () => controlsPanel.SetActive(false), true, 64f);
            controlsPanel = cmc.backdrop.gameObject;
            var cList = UIStyleHelper.CreatePanel(cmc.body, "List", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var cScroll = UIStyleHelper.MakeScrollList(cList, 8, 2);

            AddGuideRow(cScroll, "ico_sail", "W A S D / Panah", "Kemudikan perahu", Tone.Ocean);
            AddGuideRow(cScroll, "ico_rod", "SPASI", "Lempar pancing, tahan atau hentak saat menarik", Tone.Emerald);
            AddGuideRow(cScroll, "ico_ruler", "Ukur & Sortir", "Ukur ikan, cek Buku Saku, lepas yang kecil/dilindungi", Tone.Amber);
            AddGuideRow(cScroll, "ico_bait", "Umpan", "Ikan lebih cepat menyambar dan zona tarik lebih lebar", Tone.Ocean);
            AddGuideRow(cScroll, "ico_clock", "Tunggu", "Waktu berjalan tanpa energi (bubu, malam)", Tone.Slate);
            AddGuideRow(cScroll, "ico_siren", "Patroli PSDKP", "Hindari alat ilegal; pelampung wajib mulai Hari 3", Tone.Crimson);
            AddGuideRow(cScroll, "ico_settings", "ESC", "Buka Jeda dan Pengaturan", Tone.Slate);

            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            mainMenuPanel.SetActive(false);
        }

        static void AddGuideRow(RectTransform parent, string iconName, string keyTitle, string desc, Tone tone)
        {
            var row = UIStyleHelper.CreateRowCard(parent, keyTitle, desc, "", tone, tone, null, 62f);
            row.sizeDelta = new Vector2(620f, 62f);
            var ic = UIStyleHelper.CreateIcon(row, "Ico", iconName, 32f, Color.white);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(20f, 0f);
            var titleRt = row.Find("Title")?.GetComponent<RectTransform>();
            var subRt = row.Find("Sub")?.GetComponent<RectTransform>();
            if (titleRt != null) titleRt.offsetMin = new Vector2(68f, titleRt.offsetMin.y);
            if (subRt != null) subRt.offsetMin = new Vector2(68f, subRt.offsetMin.y);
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
                if (hasSave && GameManager.Instance != null && GameManager.Instance.State != null)
                    continueTitleTxt.text = $"Lanjutkan  -  Hari {GameManager.Instance.State.day}";
                else
                    continueTitleTxt.text = "Mulai Berlayar";
            }
            if (btnNewRt != null) btnNewRt.gameObject.SetActive(hasSave);

            SetHudVisible(false);
            mainMenuPanel.SetActive(true);
            if (EventSystem.current != null && btnContinueRt != null)
                EventSystem.current.SetSelectedGameObject(btnContinueRt.gameObject);
        }

        public void LeaveMainMenu()
        {
            mainMenuPanel.SetActive(false);
            SetHudVisible(true);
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
            if (pauseTitleTxt != null) pauseTitleTxt.text = inGame ? "JEDA & PENGATURAN" : "PENGATURAN";
            if (btnMainMenuGo != null) btnMainMenuGo.SetActive(inGame);
            if (pauseCardRt != null) pauseCardRt.sizeDelta = new Vector2(560f, inGame ? 486f : 426f); // no empty band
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
            handleArea.offsetMin = new Vector2(12f, 0f); handleArea.offsetMax = new Vector2(-12f, 0f);
            var handle = UIStyleHelper.CreatePanel(handleArea, "Knob", Color.white, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(30f, 30f));
            var hImg = handle.GetComponent<Image>();
            UIStyleHelper.ApplySprite(hImg, UIStyleHelper.CircleWoodSprite, Image.Type.Simple);
            hImg.color = UIStyleHelper.GoldBrass;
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
            if (volSlider != null && Mathf.Abs(volSlider.value - AudioListener.volume) > 0.001f) volSlider.SetValueWithoutNotify(AudioListener.volume);
            if (volTxt != null) volTxt.text = UIStyleHelper.Num($"{Mathf.RoundToInt(AudioListener.volume * 100)}%");
        }

        void JumpDemoDay(int day)
        {
            var gm = GameManager.Instance;
            var s = gm.State;
            s.day = day;
            s.energy = 10;
            s.fuel = 20;
            if (day >= 3) s.story.blackMarketUnlocked = true;
            if (day >= 5) { s.reputation = 75; s.story.blackMarketUnlocked = true; }
            if (day >= 6) s.money = Mathf.Max(s.money, 120000);
            GameEvents.RaiseStateChanged();
            GameEvents.RaiseToast($"[Demo] Hari diset ke {day}", ToastType.Info);
            TogglePause(false);
        }

        void SetDemoEco(int reefPop)
        {
            var gm = GameManager.Instance;
            var m = gm.State.GetMap("coral_reef");
            if (m != null) m.population = reefPop;
            GameEvents.RaiseStateChanged();
            GameEvents.RaiseToast($"[Demo] Eco Terumbu Karang -> {EcoPopulationManager.CalculateEcoPercent(gm.State)}%", ToastType.Info);
            TogglePause(false);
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
