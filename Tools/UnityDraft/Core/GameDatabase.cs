// Static game data (balance numbers, maps, species, shop). Single source of truth.
// Ported from dermaga_lestari_revised.html (GAME_CONFIG / MAP_DATA / FISH_DATA / EQUIPMENT_DATA)
// plus story & dilemma extensions. Tuning guide: Docs/03_GAME_DESIGN.md
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public enum Rarity { Common, Medium, High, Protected }
    public enum PullStyle { Jittery, Heavy, HeavyJerk, Dash, Protected }
    public enum FishStatus { Legal, TooSmall, Protected }
    public enum ToastType { Info, Success, Warn, Danger }

    public static class Cfg
    {
        public const int StartingMoney = 50000;
        public const int StartingEnergy = 10;
        public const int MaxEnergy = 10;
        public const int MaxEnergyWithMeal = 12;
        public const int StartingFuel = 10;
        public const int MaxFuel = 20;
        public const int FuelPrice = 1000;
        public const int NormalSleepCost = 5000;
        public const int EmergencyRestEnergy = 5;
        public const int HarborHelperThreshold = 10000;
        public const int HarborHelperReward = 12000;
        public const int UndersizedFine = 3000;
        public const int ProtectedFine = 10000;
        public const int ViolationClosureThreshold = 3;
        public const int TrashPenaltyThreshold = 3;
        public const int TrashRecoveryPenalty = 2;
        public const int BaseStorage = 10;
        public const int LargeCoolerStorage = 15;

        // --- Story / dilemma extensions ---
        public const int CampaignDays = 12;          // ending evaluated after sleeping on this day
        public const int StartingDebt = 200000;      // hutang kapal ke Juragan Bonar
        public const int DailyLivingCost = 8000;     // nafkah keluarga, paid at sleep
        public const int StartingReputation = 30;    // kepercayaan warga 0..100
        public const int EvidenceNeeded = 3;         // bukti kapal pukat for the village meeting
        public const int TrawlerReefDamage = 5;      // population lost per un-stopped trawler day
        public const int TrawlerTrash = 2;
        public const int ProtectedKeepPopulationHit = 3;
        public const int StormDay = 9;
        public const int MeetingDay = 10;
        public const int EcolabelReputation = 70;    // +10% TPI price
        public const float BlackMarketLegalRate = 0.8f;
        public const float BlackMarketUndersizedRate = 0.6f;
        public const int BlackMarketProtectedPrice = 25000;
        public const int BlackMarketCatchFine = 20000;
        public const int ConservationRecoveryBonus = 3;

        // clock: day starts 06:00; each energy point spent = +1h (visual time-of-day)
        public const float DayStartHour = 6f;
        public const float HoursPerEnergy = 1.1f;
    }

    public class MapDef
    {
        public string id, name, localName, scene, description;
        public int fuelCostBase, fuelCostUpgraded, maxPopulation, sustainableLimit, baseRecovery;
        public int wCommon, wMedium, wHigh, wProtected;
        public float minigameDifficulty; // 1 = normal
    }

    public class SpeciesDef
    {
        public string id, name, mapId, modelId, fact;
        public int price, minSize, sizeMin, sizeMax;
        public Rarity rarity;
        public bool isProtected;
        public PullStyle pull;
        public Color tint = Color.white;
        public Vector3 modelScale = Vector3.one;  // non-uniform tweak for shared meshes
    }

    public class ItemDef
    {
        public string id, name, description;
        public int price;
        public bool permanent;
    }

    public static class DB
    {
        public static readonly Dictionary<string, MapDef> Maps = new Dictionary<string, MapDef>
        {
            ["coral_reef"] = new MapDef {
                id = "coral_reef", name = "Terumbu Karang", localName = "Coral Reef", scene = "ReefScene",
                description = "Perairan dangkal berkarang. Ikan umum, ongkos BBM rendah. Rumah bagi Penyu Sisik.",
                fuelCostBase = 5, fuelCostUpgraded = 5, maxPopulation = 20, sustainableLimit = 5, baseRecovery = 5,
                wCommon = 50, wMedium = 30, wHigh = 18, wProtected = 2, minigameDifficulty = 1f },
            ["open_sea"] = new MapDef {
                id = "open_sea", name = "Laut Lepas", localName = "Open Sea", scene = "OpenSeaScene",
                description = "Laut dalam dengan ikan pelagis bernilai tinggi. BBM mahal, batas tangkap ketat.",
                fuelCostBase = 12, fuelCostUpgraded = 10, maxPopulation = 15, sustainableLimit = 3, baseRecovery = 3,
                wCommon = 45, wMedium = 30, wHigh = 22, wProtected = 3, minigameDifficulty = 1.3f },
        };

        public static readonly List<SpeciesDef> Species = new List<SpeciesDef>
        {
            new SpeciesDef { id = "kembung", name = "Ikan Kembung", mapId = "coral_reef", modelId = "kembung", price = 8000, minSize = 20,
                sizeMin = 15, sizeMax = 28, rarity = Rarity.Common, pull = PullStyle.Jittery,
                fact = "Kembung bertelur saat ±20 cm. Menangkap yang lebih kecil memutus regenerasi." },
            new SpeciesDef { id = "kakap_merah", name = "Kakap Merah", mapId = "coral_reef", modelId = "kakap", price = 14000, minSize = 30,
                sizeMin = 22, sizeMax = 42, rarity = Rarity.Medium, pull = PullStyle.Heavy,
                fact = "Kakap hidup di karang sehat. Karang rusak = kakap hilang." },
            new SpeciesDef { id = "kerapu_macan", name = "Kerapu Macan", mapId = "coral_reef", modelId = "kakap", price = 18000, minSize = 30,
                sizeMin = 23, sizeMax = 45, rarity = Rarity.High, pull = PullStyle.HeavyJerk,
                tint = new Color(0.78f, 0.62f, 0.38f), modelScale = new Vector3(1.15f, 1f, 1f),
                fact = "Kerapu berganti kelamin seiring umur; kerapu besar sangat penting untuk populasi." },
            new SpeciesDef { id = "penyu_sisik", name = "Penyu Sisik", mapId = "coral_reef", modelId = "penyu", price = 0, minSize = 0,
                sizeMin = 45, sizeMax = 70, rarity = Rarity.Protected, isProtected = true, pull = PullStyle.Protected,
                fact = "Penyu Sisik terancam punah (CITES App. I) dan dilindungi UU. Lepaskan!" },

            new SpeciesDef { id = "tongkol", name = "Ikan Tongkol", mapId = "open_sea", modelId = "tuna", price = 15000, minSize = 25,
                sizeMin = 18, sizeMax = 40, rarity = Rarity.Common, pull = PullStyle.Jittery,
                tint = new Color(0.7f, 0.78f, 0.9f), fact = "Tongkol bergerombol besar; tetap ada batas ukuran agar sempat memijah." },
            new SpeciesDef { id = "tenggiri", name = "Tenggiri", mapId = "open_sea", modelId = "kembung", price = 26000, minSize = 40,
                sizeMin = 30, sizeMax = 58, rarity = Rarity.Medium, pull = PullStyle.Dash,
                tint = new Color(0.75f, 0.85f, 0.95f), modelScale = new Vector3(0.85f, 1.25f, 0.85f),
                fact = "Tenggiri adalah predator cepat — tarikannya menyentak jauh." },
            new SpeciesDef { id = "tuna_sirip_kuning", name = "Tuna Sirip Kuning", mapId = "open_sea", modelId = "tuna", price = 35000, minSize = 50,
                sizeMin = 38, sizeMax = 72, rarity = Rarity.High, pull = PullStyle.Dash,
                fact = "Tuna sirip kuning dikelola kuota (PIT). Tuna muda < 50 cm wajib dilepas." },
            new SpeciesDef { id = "hiu_martil", name = "Hiu Martil", mapId = "open_sea", modelId = "hiu", price = 0, minSize = 0,
                sizeMin = 65, sizeMax = 95, rarity = Rarity.Protected, isProtected = true, pull = PullStyle.Protected,
                fact = "Hiu Martil dilindungi (Permen KP). Tanpa hiu, rantai makanan laut runtuh." },
        };

        public static readonly List<ItemDef> Items = new List<ItemDef>
        {
            new ItemDef { id = "pro_rod", name = "Joran Karbon Pro", price = 40000, permanent = true,
                description = "Zona tarik lebih lebar & tali lebih kuat. Tidak menaikkan batas tangkap." },
            new ItemDef { id = "large_cooler", name = "Kotak Pendingin Besar", price = 30000, permanent = true,
                description = "Kapasitas palka ikan 10 → 15." },
            new ItemDef { id = "efficient_engine", name = "Mesin Hemat BBM", price = 80000, permanent = true,
                description = "Membuka Laut Lepas & BBM pulang-pergi 12 → 10." },
            new ItemDef { id = "pocket_guide", name = "Buku Saku KKP", price = 5000, permanent = true,
                description = "Menandai batas ukuran legal di penggaris sortir." },
            new ItemDef { id = "premium_bait", name = "Umpan Premium (1)", price = 3000, permanent = false,
                description = "Peluang ikan bernilai tinggi naik untuk 1 lemparan." },
            new ItemDef { id = "meal_pack", name = "Nasi Bungkus (1)", price = 3000, permanent = false,
                description = "+2 Energi (maks 12). Menyisakan 1 bungkus plastik." },
        };

        public static MapDef Map(string id) => Maps.TryGetValue(id, out var m) ? m : null;
        public static SpeciesDef SpeciesById(string id) => Species.Find(s => s.id == id);
        public static ItemDef Item(string id) => Items.Find(i => i.id == id);

        public static SpeciesDef SpeciesFor(string mapId, Rarity r)
        {
            var s = Species.Find(x => x.mapId == mapId && x.rarity == r);
            return s ?? Species.Find(x => x.mapId == mapId);
        }

        // Trawler (kapal pukat harimau) schedule: day -> map
        public static readonly Dictionary<int, string> TrawlerDays = new Dictionary<int, string>
        {
            [3] = "coral_reef", [5] = "open_sea", [6] = "coral_reef", [8] = "coral_reef", [9] = "open_sea"
        };

        // Indonesian thousands separator without relying on culture data (safe for IL2CPP / WebGL)
        public static string FormatMoney(int v) =>
            "Rp" + Mathf.Max(0, v).ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
        public static string FormatSigned(int v) => (v >= 0 ? "+" : "-") + FormatMoney(Mathf.Abs(v));
    }
}
