// GameManager: persistent singleton owning GameState. Split into partial files by domain:
//   GameManager.cs          core, save/load, helpers, scene flow
//   GameManager.Travel.cs   departure / return / inspection
//   GameManager.Fishing.cs  cast, species pre-roll, keep/release
//   GameManager.Economy.cs  TPI market, shop, fuel, harbor helper, debt, black market
//   GameManager.Ecology.cs  violations, closures, trash, population recovery
//   GameManager.Day.cs      sleep, daily report, market roll
// Architecture: Docs/02_ARCHITECTURE.md
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DermagaLestari
{
    [DefaultExecutionOrder(-100)]
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        public GameState S { get; private set; }
        public StoryDirector Story { get; private set; }
        public bool IsLoadingScene { get; private set; }

        static string SavePath => Path.Combine(Application.persistentDataPath, "dermaga_lestari_save.json");
        readonly System.Random rng = new System.Random();

        // ------------------------------------------------------------------ lifecycle
        public static GameManager Ensure()
        {
            if (I) return I;
            var go = new GameObject("[GameManager]");
            DontDestroyOnLoad(go);
            return go.AddComponent<GameManager>();
        }

        void Awake()
        {
            if (I && I != this) { Destroy(gameObject); return; }
            I = this;
            Load();
            Story = new StoryDirector(this);
        }

        public void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    var st = JsonUtility.FromJson<GameState>(File.ReadAllText(SavePath));
                    if (st != null && st.version == new GameState().version && st.maps.Count == DB.Maps.Count) { S = st; return; }
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[DL] Save unreadable, starting fresh: " + e.Message); }
            S = GameState.CreateNew();
            RollMarket();
        }

        public void Save()
        {
            S.money = Mathf.Max(0, S.money);
            S.energy = Mathf.Max(0, S.energy);
            S.fuel = Mathf.Clamp(S.fuel, 0, Cfg.MaxFuel);
            S.reputation = Mathf.Clamp(S.reputation, 0, 100);
            try { File.WriteAllText(SavePath, JsonUtility.ToJson(S)); }
            catch (System.Exception e) { Debug.LogWarning("[DL] Save failed: " + e.Message); }
        }

        public bool HasSave => File.Exists(SavePath);

        public void NewGame()
        {
            S = GameState.CreateNew();
            RollMarket();
            Save();
            Story = new StoryDirector(this);
            LoadSceneFor("dock");
            Changed();
        }

        /// <summary>Call after any state mutation: persists + notifies listeners.</summary>
        void Changed()
        {
            Save();
            GameEvents.RaiseState();
        }

        // ------------------------------------------------------------------ helpers
        public int MaxStorage => S.largeCooler ? Cfg.LargeCoolerStorage : Cfg.BaseStorage;
        public float Rand01() => (float)rng.NextDouble();
        public int RandRange(int minInclusive, int maxInclusive) => rng.Next(minInclusive, maxInclusive + 1);
        public float ClockHour => Cfg.DayStartHour + S.energyUsedToday * Cfg.HoursPerEnergy;
        public bool IsStormToday => S.day == Cfg.StormDay && !S.story.freePlay;
        public string TrawlerMapToday => !S.story.trawlerBanned && DB.TrawlerDays.TryGetValue(S.day, out var m) ? m : null;

        public int FuelCost(string mapId)
        {
            var m = DB.Map(mapId);
            return (mapId == "open_sea" && S.efficientEngine) ? m.fuelCostUpgraded : m.fuelCostBase;
        }

        public bool IsMapClosed(string mapId) => S.day < S.Map(mapId).closedUntilDay;

        /// <summary>Average population ratio over all maps in %, the headline "ecosystem health".</summary>
        public int EcoPercent
        {
            get
            {
                float sum = 0;
                foreach (var m in S.maps) sum += m.population / (float)DB.Map(m.id).maxPopulation;
                return Mathf.RoundToInt(100f * sum / S.maps.Count);
            }
        }

        public float PopulationRatio(string mapId) => S.Map(mapId).population / (float)DB.Map(mapId).maxPopulation;

        void AddReputation(int delta)
        {
            S.reputation = Mathf.Clamp(S.reputation + delta, 0, 100);
        }

        static void Toast(string msg, ToastType t = ToastType.Info) => GameEvents.RaiseToast(msg, t);
        static void Play(Sfx s) => GameEvents.RaiseSfx(s);

        // ------------------------------------------------------------------ scene flow
        public static string SceneFor(string location) => location == "dock" ? "DockScene" : DB.Map(location).scene;

        public void LoadSceneFor(string location)
        {
            if (IsLoadingScene) return;
            StartCoroutine(LoadRoutine(SceneFor(location), location));
        }

        IEnumerator LoadRoutine(string scene, string location)
        {
            IsLoadingScene = true;
            yield return ScreenFader.FadeOut(0.45f);
            if (SceneManager.GetActiveScene().name != scene)
            {
                var op = SceneManager.LoadSceneAsync(scene);
                if (op == null) { Debug.LogError("[DL] Scene not in Build Settings: " + scene); IsLoadingScene = false; yield break; }
                while (!op.isDone) yield return null;
            }
            GameEvents.RaiseLocation(location);
            GameEvents.RaiseState();
            yield return ScreenFader.FadeIn(0.5f);
            IsLoadingScene = false;
            Story.OnLocationEntered(location);
        }

        /// <summary>When a scene is played directly in the editor, align the state's location with it.</summary>
        public void SyncLocationWithScene(string sceneName)
        {
            string loc = sceneName == "ReefScene" ? "coral_reef" : sceneName == "OpenSeaScene" ? "open_sea" : "dock";
            if (S.location != loc) { S.location = loc; Save(); }
        }

        public void ResetSave()
        {
            try { if (File.Exists(SavePath)) File.Delete(SavePath); } catch { }
            NewGame();
            Toast("Permainan diulang dari Hari 1.", ToastType.Info);
        }
    }
}
