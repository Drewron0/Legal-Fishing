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

            SceneManager.sceneLoaded += (_, __) =>
            {
                if (WorldVisualBridge.Instance != null)
                {
                    WorldVisualBridge.Instance.AutoBindSceneObjects();
                    WorldVisualBridge.Instance.SyncVisuals();
                }
                if (GameHUDController.Instance != null)
                    GameHUDController.Instance.RefreshHUD();
            };

            // Trigger Day 1 intro if starting fresh at Dock
            if (gm.State.day == 1 && gm.State.currentLocation == "dock")
                gm.Story.TryTriggerStory(gm.State, "OnMorningDock");
        }
    }
}
