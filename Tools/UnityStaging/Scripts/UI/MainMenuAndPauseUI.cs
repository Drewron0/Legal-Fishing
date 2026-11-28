// Start Menu (Main Menu) and Pause / Settings / Controls Overlay using Input System & SfxLibrary.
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
        Button btnContinue;
        Text volLabelTxt;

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

        void BuildUI()
        {
            menuCanvas = UIStyleHelper.CreateOverlayCanvas("MenuCanvas", 30);
            menuCanvas.transform.SetParent(transform, false);

            // 1. MAIN MENU OVERLAY
            var mmRt = UIStyleHelper.CreatePanel(menuCanvas.transform, "MainMenuPanel", new Color(0.03f, 0.08f, 0.16f, 0.86f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            mainMenuPanel = mmRt.gameObject;

            var card = UIStyleHelper.CreatePanel(mmRt, "MenuCard", new Color(0.06f, 0.14f, 0.25f, 0.96f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 470f));

            var title = UIStyleHelper.CreateText(card, "Title", "DERMAGA LESTARI 3D", 34, new Color(0.45f, 0.92f, 1f), TextAnchor.UpperCenter, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(20, 360);

            var sub = UIStyleHelper.CreateText(card, "Sub", "Simulasi Nelayan Berkelanjutan • SDG 14 & Hukum Perikanan RI\nKM HARAPAN II — Siklus 7 Hari", 16, new Color(0.85f, 0.94f, 1f), TextAnchor.UpperCenter);
            sub.rectTransform.offsetMin = new Vector2(24, 290);
            sub.rectTransform.offsetMax = new Vector2(-24, -95);

            btnContinue = UIStyleHelper.CreateButton(card, "BtnContinue", "LANJUTKAN PERMAINAN", new Color(0.06f, 0.62f, 0.42f), Color.white, ContinueGame, new Vector2(360, 52));
            btnContinue.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 20);

            var btnNew = UIStyleHelper.CreateButton(card, "BtnNew", "MULAI PERMAINAN BARU (HARI 1)", new Color(0.05f, 0.48f, 0.78f), Color.white, StartNewGame, new Vector2(360, 52));
            btnNew.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -45);

            var btnCtrl = UIStyleHelper.CreateButton(card, "BtnControls", "PANDUAN KONTROL & HUKUM", new Color(0.24f, 0.34f, 0.48f), Color.white, () => controlsPanel.SetActive(true), new Vector2(360, 48));
            btnCtrl.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -108);

            var btnQuit = UIStyleHelper.CreateButton(card, "BtnQuit", "KELUAR", new Color(0.58f, 0.18f, 0.22f), Color.white, QuitGame, new Vector2(360, 46));
            btnQuit.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -168);

            // 2. PAUSE MENU OVERLAY
            var pmRt = UIStyleHelper.CreatePanel(menuCanvas.transform, "PausePanel", new Color(0.02f, 0.06f, 0.12f, 0.78f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pausePanel = pmRt.gameObject;

            var pCard = UIStyleHelper.CreatePanel(pmRt, "PauseCard", new Color(0.07f, 0.14f, 0.24f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 380f));

            var pTitle = UIStyleHelper.CreateText(pCard, "Title", "MENU JEDA (ESC)", 26, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            pTitle.rectTransform.offsetMin = new Vector2(20, 305);

            volLabelTxt = UIStyleHelper.CreateText(pCard, "VolTxt", "Volume Audio: 80%", 18, new Color(0.8f, 0.94f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            volLabelTxt.rectTransform.anchoredPosition = new Vector2(0, 62);

            var btnVolDown = UIStyleHelper.CreateButton(pCard, "VolDown", "Audio -", new Color(0.22f, 0.35f, 0.48f), Color.white, () => AdjustVolume(-0.2f), new Vector2(120, 42));
            btnVolDown.GetComponent<RectTransform>().anchoredPosition = new Vector2(-100, 14);

            var btnVolUp = UIStyleHelper.CreateButton(pCard, "VolUp", "Audio +", new Color(0.22f, 0.35f, 0.48f), Color.white, () => AdjustVolume(0.2f), new Vector2(120, 42));
            btnVolUp.GetComponent<RectTransform>().anchoredPosition = new Vector2(100, 14);

            var btnResume = UIStyleHelper.CreateButton(pCard, "BtnResume", "LANJUTKAN", new Color(0.08f, 0.62f, 0.42f), Color.white, TogglePause, new Vector2(320, 46));
            btnResume.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -48);

            var btnHelp = UIStyleHelper.CreateButton(pCard, "BtnHelp", "LIHAT KONTROL", new Color(0.05f, 0.48f, 0.78f), Color.white, () => controlsPanel.SetActive(true), new Vector2(320, 44));
            btnHelp.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -104);

            var btnBackMM = UIStyleHelper.CreateButton(pCard, "BtnMM", "KEMBALI KE MENU UTAMA", new Color(0.60f, 0.25f, 0.18f), Color.white, OpenMainMenu, new Vector2(320, 44));
            btnBackMM.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -158);

            pausePanel.SetActive(false);

            // 3. CONTROLS & TIPS OVERLAY
            var cRt = UIStyleHelper.CreatePanel(menuCanvas.transform, "ControlsPanel", new Color(0.02f, 0.06f, 0.12f, 0.85f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            controlsPanel = cRt.gameObject;

            var cCard = UIStyleHelper.CreatePanel(cRt, "ControlsCard", new Color(0.07f, 0.14f, 0.24f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 440f));

            var cTitle = UIStyleHelper.CreateText(cCard, "Title", "KONTROL & PANDUAN SINGKAT", 24, Color.white, TextAnchor.UpperCenter, FontStyle.Bold);
            cTitle.rectTransform.offsetMin = new Vector2(20, 370);

            var cBody = UIStyleHelper.CreateText(cCard, "Body",
                "• DI DERMAGA: Klik langsung bangunan 3D (TPI hijau, Toko biru, SPBUN, Penginapan, Tong Sampah, atau kapal KM HARAPAN II) atau pakai tombol di bawah layar.\n\n" +
                "• DI LAUT: Kemudikan kapal dengan W/A/S/D atau Panah. Tahan Klik Kanan untuk memutar kamera. Dekati gerombolan ikan yang berenang di air untuk menangkap ikan habitat tersebut!\n\n" +
                "• MINIGAME & SORTIR 3D: Tekan SPASI saat jarum di zona hijau (emas = Grade-A!). Jika tarikan berat lambat (Penyu/Hiu), pakai 'Potong Tali'. Di Meja Sortir 3D, lepaskan (RELEASE) ikan kecil & satwa dilindungi.\n\n" +
                "• JEDA: Tekan ESC kapan saja untuk membuka Menu Jeda & Audio.",
                16, new Color(0.88f, 0.95f, 1f), TextAnchor.UpperLeft);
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
        }

        public void TogglePause()
        {
            pausePanel.SetActive(!pausePanel.activeSelf);
        }

        void ContinueGame()
        {
            mainMenuPanel.SetActive(false);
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
            mainMenuPanel.SetActive(false);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "DockScene")
                GameHUDController.LoadUnityScene("DockScene");
            GameManager.Instance.StartNewGame();
        }

        void AdjustVolume(float delta)
        {
            if (SfxLibrary.Active == null) return;
            SfxLibrary.Active.masterVolume = Mathf.Clamp01(SfxLibrary.Active.masterVolume + delta);
            volLabelTxt.text = $"Volume Audio: {Mathf.RoundToInt(SfxLibrary.Active.masterVolume * 100f)}%";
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
