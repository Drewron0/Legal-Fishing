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

            if (StoryDirector.Instance == null)
            {
                var directorGo = new GameObject("[StoryDirector]");
                Object.DontDestroyOnLoad(directorGo);
                directorGo.AddComponent<StoryDirector>();
            }

            if (CutscenePlayer.Instance == null)
            {
                var cutsceneGo = new GameObject("[CutscenePlayer]");
                Object.DontDestroyOnLoad(cutsceneGo);
                cutsceneGo.AddComponent<CutscenePlayer>();
            }

            // named handler so a second Play session (no domain reload) does not add it twice
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            LoadGameSceneIfMissing(gm);
        }

        /// <summary>Play pressed in an empty or unrelated scene (a fresh clone opens Unity on "Untitled"): the HUD came up over a
        /// grey sky with no world until the player sailed somewhere. Load the scene of the saved location instead.</summary>
        static void LoadGameSceneIfMissing(GameManager gm)
        {
            var active = SceneManager.GetActiveScene();
            if (GameObject.Find("World") != null) return; // a game scene is already open
            string loc = gm != null && gm.State != null ? gm.State.currentLocation : "dock";
            var map = loc == "dock" ? null : GameDatabase.GetMap(loc);
            string target = map != null && !string.IsNullOrEmpty(map.sceneName) ? map.sceneName : "DockScene";
            if (active.name == target || !Application.CanStreamedLevelBeLoaded(target)) return;
            Debug.Log($"[Bootstrap] Scene '{active.name}' bukan scene game, memuat {target}.");
            SceneManager.LoadScene(target);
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
