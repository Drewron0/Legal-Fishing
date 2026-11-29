// Auto-spawns persistent GameManager, WorldVisualBridge, and GameHUDController in Play Mode.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DermagaLestari
{
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var gm = GameManager.Ensure();

            if (WorldVisualBridge.Instance == null)
            {
                var bridgeGo = new GameObject("[WorldVisualBridge]");
                Object.DontDestroyOnLoad(bridgeGo);
                bridgeGo.AddComponent<WorldVisualBridge>();
            }

            if (GameHUDController.Instance == null)
            {
                var hudGo = new GameObject("[GameHUD]");
                Object.DontDestroyOnLoad(hudGo);
                hudGo.AddComponent<GameHUDController>();
            }

            if (MainMenuAndPauseUI.Instance == null)
            {
                var menuGo = new GameObject("[MainMenuAndPause]");
                Object.DontDestroyOnLoad(menuGo);
                menuGo.AddComponent<MainMenuAndPauseUI>();
            }

            if (BgmController.Instance == null)
            {
                var bgmGo = new GameObject("[BgmController]");
                Object.DontDestroyOnLoad(bgmGo);
                bgmGo.AddComponent<BgmController>();
            }

            // named handler so a second Play session (no domain reload) does not add it twice
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (WorldVisualBridge.Instance != null)
            {
                WorldVisualBridge.Instance.AutoBindSceneObjects();
                WorldVisualBridge.Instance.SyncVisuals();
            }
            if (GameHUDController.Instance != null)
                GameHUDController.Instance.RefreshHUD();
        }
    }
}
