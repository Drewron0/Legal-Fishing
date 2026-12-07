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
            if (GameObject.Find("World") != null) return; // a game scene is already open
            LoadSceneForSavedLocation(gm);
        }

        /// <summary>Scene that belongs to the saved location: DockScene, or the sea map's own scene.</summary>
        public static string SceneForLocation(GameState s)
        {
            string loc = s != null ? s.currentLocation : "dock";
            var map = loc == "dock" ? null : GameDatabase.GetMap(loc);
            return map != null && !string.IsNullOrEmpty(map.sceneName) ? map.sceneName : "DockScene";
        }

        /// <summary>Loads the saved location's scene when another one is open. The game saves at sea too (trap, catch), so
        /// "Lanjutkan" after quitting at sea showed the sea HUD over the dock. Returns true when a load was started.</summary>
        public static bool LoadSceneForSavedLocation(GameManager gm)
        {
            string target = SceneForLocation(gm != null ? gm.State : null);
            var active = SceneManager.GetActiveScene();
            if (active.name == target || !Application.CanStreamedLevelBeLoaded(target)) return false;
            Debug.Log($"[Bootstrap] Scene '{active.name}' bukan scene lokasi tersimpan, memuat {target}.");
            SceneManager.LoadScene(target);
            return true;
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
