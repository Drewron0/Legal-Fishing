// Pure JSON Save/Load utility for GameState.
using System;
using System.IO;
using UnityEngine;

namespace DermagaLestari
{
    public static class SaveManager
    {
        static readonly string[] LaunchArgs = System.Environment.GetCommandLineArgs();
        public static readonly bool IsQaSession = System.Array.IndexOf(LaunchArgs, "-qa") >= 0
            || System.Array.IndexOf(LaunchArgs, "-uiclicktest") >= 0;
        static string SavePath => Path.Combine(Application.persistentDataPath,
            IsQaSession ? "dermaga_lestari_qa_v4.json" : "dermaga_lestari_save_v4.json");

        public static bool HasSave => File.Exists(SavePath);

        public static GameState LoadOrCreate()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    var loaded = JsonUtility.FromJson<GameState>(json);
                    if (loaded != null && loaded.version == new GameState().version)
                    {
                        // seas added after the save was made (Padang Lamun, Palung Dalam) join with a full population
                        foreach (var def in GameDatabase.Maps.Values)
                            if (loaded.GetMap(def.id) == null)
                                loaded.maps.Add(new MapState { id = def.id, unlocked = false, population = def.maxPopulation });
                        return loaded;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] Failed to load save, creating fresh state: " + e.Message);
            }
            return GameState.CreateNew();
        }

        public static void Save(GameState state)
        {
            if (state == null) return;
            state.money = Mathf.Max(0, state.money);
            state.energy = Mathf.Max(0, state.energy);
            state.fuel = Mathf.Clamp(state.fuel, 0, GameConfig.MaxFuel);
            state.reputation = Mathf.Clamp(state.reputation, GameConfig.MinReputation, GameConfig.MaxReputation);
            state.suspicion = Mathf.Clamp(state.suspicion, GameConfig.MinSuspicion, GameConfig.MaxSuspicion);

            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(state, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] Failed to write save: " + e.Message);
            }
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[SaveManager] Failed to delete save: " + e.Message);
            }
        }
    }
}
