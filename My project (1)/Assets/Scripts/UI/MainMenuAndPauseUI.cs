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
            var pBg = UIStyleHelper.CreatePanel(canvas.transform, "PausePanel", new Color(0.03f, 0.02f, 0.01f, 0.72f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pausePanel = pBg.gameObject;

            var pCard = UIStyleHelper.CreatePanel(pBg, "Card", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 500f)); // fits its content
            UIStyleHelper.StyleCard(pCard);
            UIStyleHelper.AddHeaderStrip(pCard, 66f);

            var pt = UIStyleHelper.CreateText(pCard, "Title", "JEDA & PENGATURAN", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            pt.rectTransform.offsetMin = new Vector2(24f, 434f);
            pt.rectTransform.offsetMax = new Vector2(-24f, 0f);
            UIStyleHelper.Outline(pt, 0.22f, UIStyleHelper.InkDark);

            var col = UIStyleHelper.CreatePanel(pCard, "Body", Color.clear,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(460f, 380f));
            UIStyleHelper.AddVerticalLayout(col.gameObject, 10, 8);

            // Volume row
            var volRow = UIStyleHelper.CreatePanel(col, "VolRow", UIStyleHelper.NavyInset, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(440f, 50f));
            UIStyleHelper.StyleCard(volRow, false, UIStyleHelper.NavyInset);
            var vlg = UIStyleHelper.AddHorizontalLayout(volRow.gameObject, 10, 6);
            UIStyleHelper.CreateIcon(volRow, "SndIco", "ico_sound_on", 24f, UIStyleHelper.GoldBrass);
            UIStyleHelper.CreateCircleButton(volRow, "VolDown", "ico_arrow_left", Tone.Slate, () => SetVolume(-0.15f), 36f, true, "-");
            volTxt = UIStyleHelper.CreateText(volRow, "VolTxt", "100%", 16, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            volTxt.gameObject.AddComponent<LayoutElement>().minWidth = 90f;
            volTxt.rectTransform.sizeDelta = new Vector2(90f, 40f); // had zero width: "100%" stacked one letter per line
            volTxt.textWrappingMode = TextWrappingModes.NoWrap;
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
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 580f)); // all 5 rows fit, no cut-off
            UIStyleHelper.StyleCard(cCard);
            UIStyleHelper.AddHeaderStrip(cCard, 64f);

            var ct = UIStyleHelper.CreateText(cCard, "Title", "KONTROL & PANDUAN CEPAT", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            ct.rectTransform.offsetMin = new Vector2(24f, 516f);
            ct.rectTransform.offsetMax = new Vector2(-24f, 0f);
            UIStyleHelper.Outline(ct, 0.22f, UIStyleHelper.InkDark);

            var cList = UIStyleHelper.CreatePanel(cCard, "List", UIStyleHelper.NavyInset,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(620f, 392f));
            UIStyleHelper.StyleCard(cList, false, UIStyleHelper.NavyInset);
            var cScroll = UIStyleHelper.MakeScrollList(cList, 10, 10);

            AddGuideRow(cScroll, "ico_sail", "W A S D / Panah", "Kemudi perahu & gerakkan karakter di dermaga", Tone.Ocean);
            AddGuideRow(cScroll, "ico_rod", "SPASI / Klik", "Mulai memancing & tarik di zona hijau/emas", Tone.Emerald);
            AddGuideRow(cScroll, "ico_ruler", "Sortir Tangkap", "Lepas ikan di bawah Lm & satwa dilindungi (CITES)", Tone.Amber);
            AddGuideRow(cScroll, "ico_siren", "Patroli PSDKP", "Hindari alat ilegal; lengkapi pelampung di Hari 3", Tone.Crimson);
            AddGuideRow(cScroll, "ico_settings", "ESC", "Buka Jeda, Audio, & Pintasan Demo", Tone.Slate);

            var okC = UIStyleHelper.CreateButton(cCard, "BtnCloseControls", "MENGERTI", Tone.Emerald,
                () => controlsPanel.SetActive(false), new Vector2(210f, 46f), Color.white, "ico_check");
            okC.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -240f);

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
