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

        // Enter Play Mode runs without domain reload (ProjectSettings/EditorSettings): reset static state each Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ShowOnFirstDockLoad = true; Instance = null; }

        Canvas canvas;
        GameObject mainMenuPanel, pausePanel, controlsPanel;
        RectTransform btnContinueRt, btnNewRt;
        TextMeshProUGUI continueTitleTxt, volTxt;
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

            // Gentle top & bottom cinema shades so 3D sunset pier remains the star
            UIStyleHelper.CreateShade(mm, "TopShade", new Color(0.05f, 0.04f, 0.03f, 0.0f), new Color(0.05f, 0.04f, 0.03f, 0.65f), false);
            UIStyleHelper.CreateShade(mm, "BotShade", new Color(0.05f, 0.03f, 0.02f, 0.78f), new Color(0.05f, 0.03f, 0.02f, 0.0f), false);

            // Top-left carved wooden title crest
            var crest = UIStyleHelper.CreatePanel(mm, "TitleCrest", Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(440f, 88f));
            crest.pivot = new Vector2(0f, 1f);
            UIStyleHelper.ApplySprite(crest.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            crest.GetComponent<Image>().raycastTarget = false;

            var emblem = UIStyleHelper.CreateIcon(crest, "Emblem", "ico_anchor", 46f, UIStyleHelper.GoldBrass);
            emblem.rectTransform.anchorMin = emblem.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            emblem.rectTransform.pivot = new Vector2(0f, 0.5f);
            emblem.rectTransform.anchoredPosition = new Vector2(20f, 0f);

            var logoTitle = UIStyleHelper.CreateText(crest, "Title", "DERMAGA LESTARI", 26, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            UIStyleHelper.ApplyTitleFont(logoTitle);
            logoTitle.rectTransform.offsetMin = new Vector2(78f, 32f);
            logoTitle.rectTransform.offsetMax = new Vector2(-18f, -12f);
            UIStyleHelper.Outline(logoTitle, 0.11f, UIStyleHelper.InkDark);

            var logoSub = UIStyleHelper.CreateText(crest, "Sub", "SIMULASI NELAYAN 3D", 12, UIStyleHelper.GoldBrass, TextAnchor.LowerLeft, FontStyle.Bold);
            logoSub.rectTransform.offsetMin = new Vector2(80f, 14f);
            logoSub.rectTransform.offsetMax = new Vector2(-18f, -44f);
            UIStyleHelper.Outline(logoSub, 0.16f, UIStyleHelper.InkDark);

            // Center 3 circular wooden helm medallions
            var row = UIStyleHelper.CreatePanel(mm, "MedallionRow", Color.clear,
                new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(960f, 300f));
            row.GetComponent<Image>().raycastTarget = false;
            var hlg = UIStyleHelper.AddHorizontalLayout(row.gameObject, 52, 0);
            hlg.childAlignment = TextAnchor.MiddleCenter;

            // Left Medallion: Permainan Baru
            var bNew = UIStyleHelper.CreateMedallionButton(row, "BtnNew", "Menu_Raka", "ico_sail",
                "PERMAINAN BARU", Tone.Amber, () =>
                {
                    GameManager.Instance.StartNewGame();
                    LeaveMainMenu();
                }, 182f);
            btnNewRt = bNew.GetComponent<RectTransform>();

            // Center Hero Medallion: Lanjutkan / Mulai Berlayar
            var bCont = UIStyleHelper.CreateMedallionButton(row, "BtnContinue", "Menu_SailBoat", "ico_play",
                "LANJUTKAN", Tone.Emerald, () =>
                {
                    LeaveMainMenu();
                }, 226f);
            btnContinueRt = bCont.GetComponent<RectTransform>();
            continueTitleTxt = bCont.transform.Find("Banner/Title")?.GetComponent<TextMeshProUGUI>();

            // Right Medallion: Fishdex & Hukum KKP
            UIStyleHelper.CreateMedallionButton(row, "BtnFishdex", "Fish_Tuna", "ico_book",
                "FISHDEX & KKP", Tone.Ocean, () =>
                {
                    if (GameHUDController.Instance != null && GameHUDController.Instance.modals != null)
                        GameHUDController.Instance.modals.OpenReference();
                }, 182f);

            // Bottom sleek wooden utility bar (Reference #5 bottom dock)
            var botBar = UIStyleHelper.CreatePanel(mm, "BottomUtilityBar", Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(980f, 64f));
            botBar.pivot = new Vector2(0.5f, 0f);
            UIStyleHelper.ApplySprite(botBar.GetComponent<Image>(), UIStyleHelper.BarSprite);
            var blg = UIStyleHelper.AddHorizontalLayout(botBar.gameObject, 14, 8);
            blg.childAlignment = TextAnchor.MiddleCenter;

            UIStyleHelper.CreateButton(botBar, "BtnSettings", "PENGATURAN", Tone.Slate, OpenSettingsFromMenu, new Vector2(170f, 44f), Color.white, "ico_settings");
            var muteBtn = UIStyleHelper.CreateButton(botBar, "BtnMute", "SUARA", Tone.Slate, ToggleMute, new Vector2(138f, 44f), Color.white, "ico_sound_on");
            muteBtnIcon = muteBtn.transform.Find("Face/Icon")?.GetComponent<Image>();
            UIStyleHelper.CreateButton(botBar, "BtnHelp", "KONTROL", Tone.Ocean, () => { controlsPanel.SetActive(true); }, new Vector2(150f, 44f), Color.white, "ico_help");
            UIStyleHelper.CreateButton(botBar, "BtnQuit", "KELUAR", Tone.Crimson, QuitGame, new Vector2(142f, 44f), Color.white, "ico_close");

            var cr = UIStyleHelper.CreateText(mm, "Credit", "Computer Graphic · SDG 14 · UU No. 45/2009 · Permen KP 18/2021",
                12, new Color(1f, 0.94f, 0.82f, 0.62f), TextAnchor.LowerLeft);
            cr.rectTransform.offsetMin = new Vector2(24f, 8f);
            cr.rectTransform.offsetMax = new Vector2(-24f, -8f);

            // ================================================================== Pause & Demo Panel
            var pBg = UIStyleHelper.CreatePanel(canvas.transform, "PausePanel", new Color(0.03f, 0.02f, 0.01f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pausePanel = pBg.gameObject;

            var pCard = UIStyleHelper.CreatePanel(pBg, "Card", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 540f));
            UIStyleHelper.StyleCard(pCard);
            UIStyleHelper.AddHeaderStrip(pCard, 66f);

            var pt = UIStyleHelper.CreateText(pCard, "Title", "JEDA & PENGATURAN", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            pt.rectTransform.offsetMin = new Vector2(24f, 474f);
            pt.rectTransform.offsetMax = new Vector2(-24f, 0f);
            UIStyleHelper.Outline(pt, 0.22f, UIStyleHelper.InkDark);

            var col = UIStyleHelper.CreatePanel(pCard, "Body", Color.clear,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(460f, 420f));
            UIStyleHelper.AddVerticalLayout(col.gameObject, 10, 8);

            // Volume row
            var volRow = UIStyleHelper.CreatePanel(col, "VolRow", UIStyleHelper.NavyInset, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 50f));
            UIStyleHelper.StyleCard(volRow, false, UIStyleHelper.NavyInset);
            var vlg = UIStyleHelper.AddHorizontalLayout(volRow.gameObject, 10, 6);
            UIStyleHelper.CreateIcon(volRow, "SndIco", "ico_sound_on", 24f, UIStyleHelper.GoldBrass);
            UIStyleHelper.CreateCircleButton(volRow, "VolDown", "ico_arrow_left", Tone.Slate, () => SetVolume(-0.15f), 36f, true, "-");
            volTxt = UIStyleHelper.CreateText(volRow, "VolTxt", "100%", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            volTxt.gameObject.AddComponent<LayoutElement>().minWidth = 90f;
            UIStyleHelper.CreateCircleButton(volRow, "VolUp", "ico_arrow_right", Tone.Slate, () => SetVolume(+0.15f), 36f, true, "+");

            UIStyleHelper.CreateButton(col, "BtnResume", "LANJUTKAN MAIN", Tone.Emerald, () => TogglePause(false), new Vector2(440f, 48f), Color.white, "ico_play");
            UIStyleHelper.CreateButton(col, "BtnHelp", "KONTROL & SIMBOL", Tone.Ocean, () => controlsPanel.SetActive(true), new Vector2(440f, 46f), Color.white, "ico_help");
            UIStyleHelper.CreateButton(col, "BtnMM", "MENU UTAMA", Tone.Amber, () => { TogglePause(false); OpenMainMenu(); }, new Vector2(440f, 46f), Color.white, "ico_anchor");

            // Compact Demo Shortcuts row for live showcase/QA
            var demoHead = UIStyleHelper.CreateText(col, "DemoHead", "LOMPAT DEMO", 12, UIStyleHelper.GoldBrass, TextAnchor.MiddleCenter, FontStyle.Bold);
            demoHead.gameObject.AddComponent<LayoutElement>().minHeight = 20f;
            var demoRow = UIStyleHelper.CreatePanel(col, "DemoRow", Color.clear, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 44f));
            UIStyleHelper.AddHorizontalLayout(demoRow.gameObject, 8, 0);
            UIStyleHelper.CreateButton(demoRow, "DemoH3", "HARI 3", Tone.Slate, () => JumpDemoDay(3), new Vector2(138f, 40f));
            UIStyleHelper.CreateButton(demoRow, "DemoH5", "HARI 5", Tone.Slate, () => JumpDemoDay(5), new Vector2(138f, 40f));
            UIStyleHelper.CreateButton(demoRow, "DemoH6", "ENDING", Tone.Amber, () => JumpDemoDay(6), new Vector2(138f, 40f));

            var demoRow2 = UIStyleHelper.CreatePanel(col, "DemoRow2", Color.clear, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 44f));
            UIStyleHelper.AddHorizontalLayout(demoRow2.gameObject, 10, 0);
            UIStyleHelper.CreateButton(demoRow2, "DemoEcoLow", "ECO 30%", Tone.Crimson, () => SetDemoEco(6), new Vector2(210f, 40f));
            UIStyleHelper.CreateButton(demoRow2, "DemoEcoHigh", "ECO 100%", Tone.Emerald, () => SetDemoEco(20), new Vector2(210f, 40f));

            // ================================================================== Visual Controls & Icon Guide Panel
            var cBg = UIStyleHelper.CreatePanel(canvas.transform, "ControlsPanel", new Color(0.03f, 0.02f, 0.01f, 0.78f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controlsPanel = cBg.gameObject;
            var cCard = UIStyleHelper.CreatePanel(cBg, "Card", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 520f));
            UIStyleHelper.StyleCard(cCard);
            UIStyleHelper.AddHeaderStrip(cCard, 64f);

            var ct = UIStyleHelper.CreateText(cCard, "Title", "KONTROL & PANDUAN CEPAT", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            ct.rectTransform.offsetMin = new Vector2(24f, 456f);
            ct.rectTransform.offsetMax = new Vector2(-24f, 0f);
            UIStyleHelper.Outline(ct, 0.22f, UIStyleHelper.InkDark);

            var cList = UIStyleHelper.CreatePanel(cCard, "List", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(620f, 340f));
            UIStyleHelper.StyleCard(cList, false, UIStyleHelper.NavyInset);
            var cScroll = UIStyleHelper.MakeScrollList(cList, 10, 10);

            AddGuideRow(cScroll, "ico_sail", "W A S D / Panah", "Kemudi perahu & gerakkan karakter di dermaga", Tone.Ocean);
            AddGuideRow(cScroll, "ico_rod", "SPASI / Klik", "Mulai memancing & tarik di zona hijau/emas", Tone.Emerald);
            AddGuideRow(cScroll, "ico_ruler", "Sortir Tangkap", "Lepas ikan di bawah Lm & satwa dilindungi (CITES)", Tone.Amber);
            AddGuideRow(cScroll, "ico_siren", "Patroli PSDKP", "Hindari alat ilegal; lengkapi pelampung di Hari 3", Tone.Crimson);
            AddGuideRow(cScroll, "ico_settings", "ESC", "Buka Jeda, Audio, & Pintasan Demo", Tone.Slate);

            var okC = UIStyleHelper.CreateButton(cCard, "BtnCloseControls", "MENGERTI", Tone.Emerald,
                () => controlsPanel.SetActive(false), new Vector2(210f, 46f), Color.white, "ico_check");
            okC.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -216f);

            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            mainMenuPanel.SetActive(false);
        }

        static void AddGuideRow(RectTransform parent, string iconName, string keyTitle, string desc, Tone tone)
        {
            var row = UIStyleHelper.CreateRowCard(parent, keyTitle, desc, "", tone, tone, null, 58f);
            var ic = UIStyleHelper.CreateIcon(row, "Ico", iconName, 30f, Color.white);
            ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            ic.rectTransform.pivot = new Vector2(0f, 0.5f);
            ic.rectTransform.anchoredPosition = new Vector2(18f, 0f);
            var titleRt = row.Find("Title")?.GetComponent<RectTransform>();
            var subRt = row.Find("Sub")?.GetComponent<RectTransform>();
            if (titleRt != null) titleRt.offsetMin = new Vector2(60f, titleRt.offsetMin.y);
            if (subRt != null) subRt.offsetMin = new Vector2(60f, subRt.offsetMin.y);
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
                    continueTitleTxt.text = $"LANJUT · HARI {GameManager.Instance.State.day}";
                else
                    continueTitleTxt.text = "MULAI BERLAYAR";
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
            pausePanel.SetActive(true);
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
            pausePanel.SetActive(pause);
        }

        void SetVolume(float delta)
        {
            AudioListener.volume = Mathf.Clamp01(AudioListener.volume + delta);
            _muted = AudioListener.volume <= 0.01f;
            RefreshVolLabel();
        }

        void RefreshVolLabel()
        {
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
