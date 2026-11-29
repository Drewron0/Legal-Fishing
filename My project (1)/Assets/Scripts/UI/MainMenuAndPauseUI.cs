// Start Menu (Main Menu) and Pause / Settings / Controls Overlay using Input System & SfxLibrary.
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class MainMenuAndPauseUI : MonoBehaviour
    {
        public static MainMenuAndPauseUI Instance { get; private set; }

        Canvas menuCanvas;
        GameObject mainMenuPanel, pausePanel, controlsPanel;
        Button btnContinue, btnNew;
        TextMeshProUGUI volLabelTxt;

        public bool IsMenuOpen => (mainMenuPanel != null && mainMenuPanel.activeSelf)
                               || (pausePanel != null && pausePanel.activeSelf)
                               || (controlsPanel != null && controlsPanel.activeSelf);

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            BuildUI();
        }

        static readonly Color MenuVeil = new Color(0.18f, 0.10f, 0.45f, 0.45f);   // playful violet veil (Docs/10)

        void BuildUI()
        {
            menuCanvas = UIStyleHelper.CreateOverlayCanvas("MenuCanvas", 30);
            menuCanvas.transform.SetParent(transform, false);

            // 1. MAIN MENU: cinematic layout (user reference 2026-11-29). The live 3D harbour at golden hour fills the
            // screen (Camera_MainMenu marker), a dark shade on the right carries a large logo and a plain text menu.
            var mmRt = UIStyleHelper.CreatePanel(menuCanvas.transform, "MainMenuPanel", new Color(0f, 0f, 0f, 0.001f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mainMenuPanel = mmRt.gameObject;
            var shadeR = UIStyleHelper.CreateShade(mmRt, "ShadeRight", new Color(0.03f, 0.02f, 0.06f, 0f), new Color(0.03f, 0.02f, 0.06f, 0.78f), true);
            shadeR.anchorMin = new Vector2(0.35f, 0f);
            var shadeB = UIStyleHelper.CreateShade(mmRt, "ShadeBottom", new Color(0.02f, 0.01f, 0.04f, 0.65f), new Color(0.02f, 0.01f, 0.04f, 0f), false);
            shadeB.anchorMax = new Vector2(1f, 0.22f);

            var logo = new GameObject("Logo").AddComponent<RectTransform>();
            logo.SetParent(mmRt, false);
            logo.anchorMin = logo.anchorMax = logo.pivot = new Vector2(1f, 1f);
            logo.anchoredPosition = new Vector2(-120f, -90f);
            logo.sizeDelta = new Vector2(980f, 300f);
            var cream = new Color(1f, 0.95f, 0.85f);
            var t1 = UIStyleHelper.CreateText(logo, "Title", "DERMAGA", 132, cream, TextAnchor.UpperRight, FontStyle.Bold);
            t1.rectTransform.offsetMin = new Vector2(0, 120); t1.rectTransform.offsetMax = Vector2.zero;
            t1.characterSpacing = 4f;
            UIStyleHelper.Outline(t1, 0.18f, new Color(0.22f, 0.10f, 0.04f));
            var t2 = UIStyleHelper.CreateText(logo, "Title2", "L E S T A R I", 50, new Color(1f, 0.80f, 0.45f), TextAnchor.UpperRight, FontStyle.Bold);
            t2.rectTransform.offsetMin = new Vector2(0, 40); t2.rectTransform.offsetMax = new Vector2(-8, -170);
            UIStyleHelper.Outline(t2, 0.16f, new Color(0.22f, 0.10f, 0.04f));
            var tag = UIStyleHelper.CreateText(logo, "Tagline", "SIMULATOR NELAYAN  -  SDG 14  -  HUKUM PERIKANAN RI", 20, new Color(0.95f, 0.9f, 0.8f, 0.85f), TextAnchor.UpperRight);
            tag.rectTransform.offsetMin = new Vector2(0, 0); tag.rectTransform.offsetMax = new Vector2(-10, -244);
            tag.characterSpacing = 6f;

            var list = new GameObject("MenuList").AddComponent<RectTransform>();
            list.SetParent(mmRt, false);
            list.anchorMin = list.anchorMax = list.pivot = new Vector2(1f, 0.5f);
            list.anchoredPosition = new Vector2(-90f, -150f);
            list.sizeDelta = new Vector2(620f, 300f);
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 6f; vl.childAlignment = TextAnchor.UpperRight;
            vl.childControlWidth = false; vl.childControlHeight = false; vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;

            btnContinue = UIStyleHelper.CreateMenuItem(list, "BtnContinue", "Lanjutkan", ContinueGame);
            btnNew = UIStyleHelper.CreateMenuItem(list, "BtnNew", "Permainan Baru", StartNewGame);
            UIStyleHelper.CreateMenuItem(list, "BtnControls", "Panduan & Hukum", () => controlsPanel.SetActive(true));
            UIStyleHelper.CreateMenuItem(list, "BtnQuit", "Keluar", QuitGame);

            var hint = UIStyleHelper.CreateText(mmRt, "Hint", "W / S atau mouse untuk memilih     Enter untuk masuk", 18, new Color(0.95f, 0.9f, 0.8f, 0.7f), TextAnchor.LowerLeft);
            hint.rectTransform.offsetMin = new Vector2(90, 54); hint.rectTransform.offsetMax = new Vector2(-90, -20);
            var credit = UIStyleHelper.CreateText(mmRt, "Credit", "Proyek Grafika Komputer 2026  |  KM HARAPAN II, 7 hari di Teluk Lestari", 16, new Color(0.95f, 0.9f, 0.8f, 0.55f), TextAnchor.LowerCenter);
            credit.rectTransform.offsetMin = new Vector2(90, 24); credit.rectTransform.offsetMax = new Vector2(-90, -20);

            // 2. PAUSE MENU OVERLAY
            var pmRt = UIStyleHelper.CreatePanel(menuCanvas.transform, "PausePanel", MenuVeil,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pausePanel = pmRt.gameObject;

            var pCard = UIStyleHelper.CreatePanel(pmRt, "PauseCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 470f));
            UIStyleHelper.StyleCard(pCard);
            UIStyleHelper.AddHeaderStrip(pCard, 62f);

            var pTitle = UIStyleHelper.CreateText(pCard, "Title", "MENU JEDA (ESC)", 24, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            pTitle.rectTransform.offsetMin = new Vector2(20, 408);
            pTitle.rectTransform.offsetMax = new Vector2(-20, 0);

            volLabelTxt = UIStyleHelper.CreateText(pCard, "VolTxt", "Volume Audio: 80%", 16, UIStyleHelper.TextBody, TextAnchor.MiddleCenter, FontStyle.Bold);
            volLabelTxt.rectTransform.anchoredPosition = new Vector2(0, 118);

            var btnVolDown = UIStyleHelper.CreateButton(pCard, "VolDown", "Audio -", new Color(0.22f, 0.35f, 0.48f), Color.white, () => AdjustVolume(-0.2f), new Vector2(120, 40));
            btnVolDown.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 74);

            var btnVolUp = UIStyleHelper.CreateButton(pCard, "VolUp", "Audio +", new Color(0.22f, 0.35f, 0.48f), Color.white, () => AdjustVolume(0.2f), new Vector2(120, 40));
            btnVolUp.GetComponent<RectTransform>().anchoredPosition = new Vector2(100, 74);

            var btnResume = UIStyleHelper.CreateButton(pCard, "BtnResume", "LANJUTKAN", new Color(0.08f, 0.62f, 0.42f), Color.white, TogglePause, new Vector2(340, 44));
            btnResume.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 18);

            var btnHelp = UIStyleHelper.CreateButton(pCard, "BtnHelp", "LIHAT KONTROL", new Color(0.05f, 0.48f, 0.78f), Color.white, () => controlsPanel.SetActive(true), new Vector2(340, 42));
            btnHelp.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -32);

            var btnBackMM = UIStyleHelper.CreateButton(pCard, "BtnMM", "KEMBALI KE MENU UTAMA", new Color(0.60f, 0.25f, 0.18f), Color.white, OpenMainMenu, new Vector2(340, 42));
            btnBackMM.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -82);

            // Demo / QA quick jump buttons (for 4-5 min lecturer presentation)
            var demoLbl = UIStyleHelper.CreateText(pCard, "DemoLbl", "DEMO & QA SHORTCUT (Presentasi):", 13, new Color(0.99f, 0.83f, 0.42f), TextAnchor.MiddleCenter, FontStyle.Bold);
            demoLbl.rectTransform.anchoredPosition = new Vector2(0, -124);

            var d3 = UIStyleHelper.CreateButton(pCard, "DemoH3", "Hari 3", new Color(0.25f, 0.32f, 0.45f), Color.white, () => DemoJumpDay(3), new Vector2(104, 36));
            d3.GetComponent<RectTransform>().anchoredPosition = new Vector2(-115, -162);
            var d5 = UIStyleHelper.CreateButton(pCard, "DemoH5", "Hari 5", new Color(0.25f, 0.32f, 0.45f), Color.white, () => DemoJumpDay(5), new Vector2(104, 36));
            d5.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -162);
            var d6 = UIStyleHelper.CreateButton(pCard, "DemoH6", "Hari 6", new Color(0.25f, 0.32f, 0.45f), Color.white, () => DemoJumpDay(6), new Vector2(104, 36));
            d6.GetComponent<RectTransform>().anchoredPosition = new Vector2(115, -162);

            var ecoLow = UIStyleHelper.CreateButton(pCard, "DemoEcoLow", "Eco 30% (Bleach)", new Color(0.55f, 0.25f, 0.22f), Color.white, () => DemoSetEco(0.25f), new Vector2(165, 36));
            ecoLow.GetComponent<RectTransform>().anchoredPosition = new Vector2(-88, -204);
            var ecoHigh = UIStyleHelper.CreateButton(pCard, "DemoEcoHigh", "Eco 85% (Lumba)", new Color(0.12f, 0.52f, 0.36f), Color.white, () => DemoSetEco(0.85f), new Vector2(165, 36));
            ecoHigh.GetComponent<RectTransform>().anchoredPosition = new Vector2(88, -204);

            pausePanel.SetActive(false);

            // 3. CONTROLS & TIPS OVERLAY
            var cRt = UIStyleHelper.CreatePanel(menuCanvas.transform, "ControlsPanel", MenuVeil,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controlsPanel = cRt.gameObject;

            var cCard = UIStyleHelper.CreatePanel(cRt, "ControlsCard", UIStyleHelper.NavyCard,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 440f));
            UIStyleHelper.StyleCard(cCard);
            UIStyleHelper.AddHeaderStrip(cCard, 62f);

            var cTitle = UIStyleHelper.CreateText(cCard, "Title", "KONTROL & PANDUAN SINGKAT", 22, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            cTitle.rectTransform.offsetMin = new Vector2(20, 378);
            cTitle.rectTransform.offsetMax = new Vector2(-20, 0);

            var cBody = UIStyleHelper.CreateText(cCard, "Body",
                "• DI DERMAGA: Klik langsung bangunan 3D (TPI hijau, Toko biru, SPBUN, Penginapan, Tong Sampah, atau kapal KM HARAPAN II) atau pakai tombol di bawah layar.\n\n" +
                "• DI LAUT: Kemudikan kapal dengan W/A/S/D atau Panah. Tahan Klik Kanan untuk memutar kamera. Dekati gerombolan ikan yang berenang di air untuk menangkap ikan habitat tersebut!\n\n" +
                "• MINIGAME & SORTIR 3D: Tekan SPASI saat jarum di zona hijau (emas = Grade-A!). Jika tarikan berat lambat (Penyu/Hiu), pakai 'Potong Tali'. Di Meja Sortir 3D, lepaskan (RELEASE) ikan kecil & satwa dilindungi.\n\n" +
                "• JEDA: Tekan ESC kapan saja untuk membuka Menu Jeda & Audio.",
                15, UIStyleHelper.TextBody, TextAnchor.UpperLeft);
            cBody.rectTransform.offsetMin = new Vector2(28, 90);
            cBody.rectTransform.offsetMax = new Vector2(-28, -75);

            var btnCloseCtrl = UIStyleHelper.CreateButton(cCard, "CloseCtrl", "MENGERTI", new Color(0.08f, 0.62f, 0.42f), Color.white, () => controlsPanel.SetActive(false), new Vector2(220, 46));
            btnCloseCtrl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -172);

            controlsPanel.SetActive(false);

            OpenMainMenu();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !mainMenuPanel.activeSelf)
            {
                if (controlsPanel.activeSelf) controlsPanel.SetActive(false);
                else TogglePause();
            }
        }

        public void OpenMainMenu()
        {
            pausePanel.SetActive(false);
            controlsPanel.SetActive(false);
            btnContinue.gameObject.SetActive(SaveManager.HasSave);
            mainMenuPanel.SetActive(true);
            SetHudVisible(false);
            DayNightLighting.Active?.SetTime(17.3f);   // golden-hour backdrop; SyncVisuals restores the game clock on leave
            var first = btnContinue.gameObject.activeSelf ? btnContinue.gameObject : btnNew.gameObject;
            if (UnityEngine.EventSystems.EventSystem.current != null) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(first);
        }

        void LeaveMainMenu()
        {
            mainMenuPanel.SetActive(false);
            SetHudVisible(true);
            WorldVisualBridge.Instance?.SyncVisuals();
        }

        Canvas hudCanvasCache;
        Transform menuCamMarker; string menuCamScene;

        /// <summary>The game HUD (top pills, dock/sea buttons) must not show behind the main menu (QA G-5).</summary>
        void SetHudVisible(bool on)
        {
            if (hudCanvasCache == null)
            {
                var go = GameObject.Find("GameHUDCanvas");
                if (go != null) hudCanvasCache = go.GetComponent<Canvas>();
            }
            if (hudCanvasCache != null) hudCanvasCache.enabled = on;
        }

        void LateUpdate()
        {
            // main-menu backdrop: render-time camera pose from the DockScene marker (never fights the follow camera)
            bool menu = mainMenuPanel != null && mainMenuPanel.activeSelf;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (menu && menuCamScene != scene)
            {
                menuCamScene = scene;
                var m = GameObject.Find("Camera_MainMenu");
                menuCamMarker = m != null ? m.transform : null;
                DayNightLighting.Active?.SetTime(17.3f);   // golden hour behind the menu (scene loads reset the clock)
            }
            if (menu && menuCamMarker != null)
                DermagaLestari.World.CameraShake.SetFraming(menuCamMarker.position, menuCamMarker.position + menuCamMarker.forward * 10f, 1f);
            else if (menuCamMarker != null)
            {
                DermagaLestari.World.CameraShake.SetFraming(Vector3.zero, Vector3.zero, 0f);
                menuCamMarker = null; menuCamScene = null;
            }
            if (menu) SetHudVisible(false);
        }

        public void TogglePause()
        {
            bool next = !pausePanel.activeSelf;
            pausePanel.SetActive(next);
            if (next && GameManager.Instance?.State != null)
            {
                float vol = GameManager.Instance.State.masterVolume;
                volLabelTxt.text = $"Volume Audio: {Mathf.RoundToInt(vol * 100f)}%";
            }
        }

        void DemoJumpDay(int targetDay)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            gm.State.day = targetDay;
            gm.State.energy = GameConfig.MaxEnergy;
            if (targetDay >= 5 && !gm.State.HasUpgrade("upg_engine_efficient"))
            {
                gm.State.ownedUpgradeIds.Add("upg_engine_efficient");
                var open = gm.State.GetMap("open_sea");
                if (open != null) open.unlocked = true;
            }
            SaveManager.Save(gm.State);
            TogglePause();
            GameEvents.RaiseDayAdvanced(targetDay);
            GameEvents.RaiseStateChanged();
            gm.Story.TryTriggerStory(gm.State, "OnMorningDock");
            GameEvents.RaiseToast($"[DEMO] Melompat ke Hari {targetDay}.", ToastType.Info);
        }

        void DemoSetEco(float ratio)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            foreach (var m in gm.State.maps)
            {
                var def = GameDatabase.GetMap(m.id);
                if (def != null) m.population = Mathf.RoundToInt(def.maxPopulation * ratio);
            }
            SaveManager.Save(gm.State);
            TogglePause();
            GameEvents.RaiseStateChanged();
            GameEvents.RaiseToast($"[DEMO] EcoHealth diset ke {Mathf.RoundToInt(ratio * 100)}%.", ToastType.Info);
        }

        void ContinueGame()
        {
            LeaveMainMenu();
            var gm = GameManager.Instance;
            if (gm != null && gm.State.IsAtSea)
            {
                string scene = GameDatabase.GetMap(gm.State.currentLocation)?.sceneName ?? "DockScene";
                GameHUDController.LoadUnityScene(scene);
            }
            else if (gm != null && gm.State.day == 1)
            {
                gm.Story.TryTriggerStory(gm.State, "OnMorningDock");
            }
        }

        void StartNewGame()
        {
            LeaveMainMenu();
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "DockScene")
                GameHUDController.LoadUnityScene("DockScene");
            GameManager.Instance.StartNewGame();
        }

        void AdjustVolume(float delta)
        {
            float nextVol = GameManager.Instance?.State != null
                ? Mathf.Clamp01(GameManager.Instance.State.masterVolume + delta)
                : (SfxLibrary.Active != null ? Mathf.Clamp01(SfxLibrary.Active.masterVolume + delta) : 0.8f);

            if (GameManager.Instance?.State != null)
            {
                GameManager.Instance.State.masterVolume = nextVol;
                SaveManager.Save(GameManager.Instance.State);
            }
            if (SfxLibrary.Active != null)
                SfxLibrary.Active.masterVolume = nextVol;

            volLabelTxt.text = $"Volume Audio: {Mathf.RoundToInt(nextVol * 100f)}%";
            SfxLibrary.Play(SfxId.Click);
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
