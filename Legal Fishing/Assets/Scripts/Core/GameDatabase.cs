// Tier 1 Core + extensible Tier 2 catalog definitions.
// Synced with DOCS_KATALOG_ITEM_DAN_MEKANIK_DERMAGA_LESTARI.md and MASTER_DESIGN_DOCS_DERMAGA_LESTARI.md.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DermagaLestari
{
    public enum ContentTier { Tier1Core, Tier2Expansion }
    public enum Rarity { Common, Medium, High, Protected }
    public enum PullStyle { Steady, Darting, HeavyBottom, ThrashingGiant, SlowSteadyProtected }
    public enum GearCategory { Rod, Trap, NetIllegal, Destructive }
    /// <summary>How the gear catches fish; it picks the minigame (user 2026-12-01: "minigamenya berganti berdasarkan JENIS
    /// alat pancing"). Rod = reel (Tracking), Handline = strike (Timing), Troll = tonda (Chase: steer the lure after the fish),
    /// Trap = bubu, Net / Bomb = no fight.</summary>
    public enum FishingMethod { Rod, Handline, Troll, Trap, Net, Bomb }
    public enum GearLegalClass { LegalAllZones, LegalZoneRestricted, IllegalDestructive }
    public enum ShopItemCategory { Consumable, Upgrade, Decoration }

    [Serializable]
    public class MapDef
    {
        public string id;
        public string name;
        public string localName;
        public string sceneName;
        public string description;
        public int fuelCostBase;
        public int fuelCostUpgraded;
        public int maxPopulation;
        public int sustainableLimit;
        public int baseRecovery;
        public int wCommon, wMedium, wHigh, wProtected;
        public float minigameDifficulty;
        /// <summary>Species that also live here besides those whose home map this is (the sea rotation: the same fish, other waters).</summary>
        public string[] extraSpeciesIds = new string[0];
        /// <summary>0 = open from the start; 1 = efficient engine, or day 5 with reputation 50 (open sea); 2 = efficient engine and the safety kit.</summary>
        public int lockRule;
        public bool alwaysInEco;   // counted in the Eco percentage even before the first trip there
        public string shortNote;   // one line on the map card
    }

    [Serializable]
    public class SpeciesDef
    {
        public string id;
        public string localName;
        public string scientificName;
        public string mapId;
        public string modelId; // Matches ASSET_CONTRACT.md model key
        public int priceTPI;
        public int blackMarketPrice;
        public int minLegalSizeCm;
        public int sizeMinCm;
        public int sizeMaxCm;
        public Rarity rarity;
        public bool isProtected;       // Full domestic protection (Penyu Sisik)
        public bool isCitesRestricted; // CITES II / Export ban without SAJI (Hiu Martil)
        public PullStyle pullStyle;
        public string favoriteBaitId;
        public string educationalFact;
        public Color tint = Color.white;
        public Vector3 modelScale = Vector3.one;
        public ContentTier tier = ContentTier.Tier1Core;
        // true = batas ukuran tertulis di peraturan (lobster, kepiting, rajungan; Permen KP), dinyatakan "ukuran minimum legal".
        // false = ikan bersirip: batasnya Lm (ukuran pertama kali matang gonad), dinyatakan "ukuran layak tangkap (Lm)".
        public bool sizeIsLegalMinimum;
        public bool trapOnly; // hanya masuk bubu (krustasea), tidak tertangkap joran

        public string SizeRuleName => sizeIsLegalMinimum ? "ukuran minimum legal" : "ukuran layak tangkap (Lm)";
        public string SizeRuleShort => sizeIsLegalMinimum ? "Min. legal" : "Lm";
    }

    [Serializable]
    public class GearDef
    {
        public string id;
        public string name;
        public string description;
        public int price;
        public GearCategory category;
        public FishingMethod method = FishingMethod.Rod;
        public GearLegalClass legalClass;
        public float greenZoneBonus;
        public float needleSpeedMultiplier = 1f;
        public float juvenileAvoidance;      // 0..1 chance to reroll/avoid undersized
        public float protectedBycatchMod = 1f; // <1 reduces protected bycatch
        public int coralEcoDamagePerUse;
        public int minYield = 1;
        public int maxYield = 1;
        public int energyCost = 1;
        public int sentakTaps = 10;          // Kejar: taps of Sentak that fill the bar on one surge (stronger line = fewer)
        public bool requiresBlackMarket;
        public string iconKey = "";
        public ContentTier tier = ContentTier.Tier1Core;
    }

    [Serializable]
    public class ShopItemDef
    {
        public string id;
        public string name;
        public string description;
        public int price;
        public ShopItemCategory category;
        public bool isPermanent;
        public ContentTier tier = ContentTier.Tier1Core;
        // own configuration per consumable (the shop lists every item that has a subtype, so adding one is one entry here)
        public string subtype = "";          // "bait" | "meal" | "ice" | "guide" | ""
        public string iconKey = "";          // Resources/UI/Icons/<iconKey>
        public string pickerNote = "";       // one line under the name in the bait / meal picker
        public int baitShift = 18;           // bait: weight moved from common to high-value fish
        public float baitBonus = 0.04f;      // bait: widens the minigame zone (doubled for a favourite species)
        public float trapAttract = 0.9f;     // bait: how well it works in a bubu (1 = udang, 0.5 = none)
        public string[] favSpecies = new string[0]; // bait: species that bite it best (calmer, bigger zone)
        public int energy;                   // meal: energy restored
        public bool leavesWrapper;           // meal: leaves a plastic wrapper
    }

    public static class GameDatabase
    {
        public static readonly Dictionary<string, MapDef> Maps = new Dictionary<string, MapDef>
        {
            ["coral_reef"] = new MapDef
            {
                id = "coral_reef",
                name = "Terumbu Karang",
                localName = "Coral Reef (Jalur IA)",
                sceneName = "CoralReefScene",
                description = "Perairan karang dangkal (0-2 mil). Biaya BBM rendah, kuota PIT 5 ekor/hari. Habitat Penyu Sisik.",
                fuelCostBase = 5,
                fuelCostUpgraded = 4,
                maxPopulation = 20,
                sustainableLimit = 5,
                baseRecovery = 5,
                wCommon = 50,
                wMedium = 30,
                wHigh = 17,
                wProtected = 3,
                minigameDifficulty = 1.0f,
                alwaysInEco = true,
                shortNote = "Karang dangkal, boleh bubu"
            },
            ["open_sea"] = new MapDef
            {
                id = "open_sea",
                name = "Laut Lepas",
                localName = "Open Sea (Jalur II-III)",
                sceneName = "OpenSeaScene",
                description = "Laut dalam berombak (>4 mil). Butuh Mesin Hemat. Ikan pelagis bernilai tinggi, kuota PIT ketat 3 ekor/hari.",
                fuelCostBase = 12,
                fuelCostUpgraded = 10,
                maxPopulation = 15,
                sustainableLimit = 3,
                baseRecovery = 3,
                wCommon = 44,
                wMedium = 30,
                wHigh = 22,
                wProtected = 4,
                minigameDifficulty = 1.3f,
                lockRule = 1,
                alwaysInEco = true,
                shortNote = "Ikan pelagis, ombak besar"
            },
            ["seagrass_bay"] = new MapDef
            {
                id = "seagrass_bay",
                name = "Padang Lamun",
                localName = "Seagrass Bay (Jalur IA)",
                sceneName = "SeagrassBayScene",
                description = "Teluk dangkal berlamun (0-1 mil). BBM paling murah, kuota PIT 4 ekor/hari. Padang lamun adalah tempat penyu merumput dan ikan muda bertumbuh: jangan diperas.",
                fuelCostBase = 4,
                fuelCostUpgraded = 3,
                maxPopulation = 18,
                sustainableLimit = 4,
                baseRecovery = 4,
                wCommon = 55,
                wMedium = 28,
                wHigh = 14,
                wProtected = 3,
                minigameDifficulty = 0.9f,
                extraSpeciesIds = new[] { "fish_kembung", "fish_ekor_kuning", "fish_baronang", "moll_cumi", "fish_kakap_merah", "fish_kerapu_macan", "fauna_penyu_sisik" },
                shortNote = "Teluk tenang, ikan muda"
            },
            ["deep_trench"] = new MapDef
            {
                id = "deep_trench",
                name = "Palung Dalam",
                localName = "Deep Trench (Jalur III)",
                sceneName = "DeepTrenchScene",
                description = "Perairan dalam di tepi palung (>8 mil), arus dan angin kencang. Butuh Mesin Hemat dan Pelampung & Kotak P3K. Tuna besar bernilai tinggi, kuota PIT hanya 2 ekor/hari.",
                fuelCostBase = 16,
                fuelCostUpgraded = 14,
                maxPopulation = 12,
                sustainableLimit = 2,
                baseRecovery = 2,
                wCommon = 38,
                wMedium = 30,
                wHigh = 26,
                wProtected = 6,
                minigameDifficulty = 1.5f,
                lockRule = 2,
                extraSpeciesIds = new[] { "fish_tongkol", "fish_cakalang", "fish_tenggiri", "fish_tuna_sirip_kuning", "fish_kuwe", "fauna_pari_manta", "fauna_hiu_martil" },
                shortNote = "Tuna besar, angin kencang"
            }
        };

        // 18 catchable species mapped to the 3D models & scene habitats (12 awal + 6 spesies nyata dari Docs/09)
        public static readonly List<SpeciesDef> Species = new List<SpeciesDef>
        {
            // Coral Reef (7) — matches School_Kembung, EkorKuning, Kakap, Kerapu, Napoleon, Cumi, & Solo Penyu
            new SpeciesDef
            {
                id = "fish_kembung", localName = "Ikan Kembung", scientificName = "Rastrelliger kanagurta",
                mapId = "coral_reef", modelId = "Fish_Kembung", priceTPI = 8000, blackMarketPrice = 4000,
                minLegalSizeCm = 21, sizeMinCm = 15, sizeMaxCm = 33, rarity = Rarity.Common,
                pullStyle = PullStyle.Steady, favoriteBaitId = "cons_bait_udang",
                educationalFact = "Kembung mulai bertelur pada sekitar 21 cm (Lm, FishBase). Melepas yang kecil menjaga pasokan besok."
            },
            new SpeciesDef
            {
                id = "fish_ekor_kuning", localName = "Ikan Ekor Kuning", scientificName = "Caesio cuning",
                mapId = "coral_reef", modelId = "Fish_EkorKuning", priceTPI = 11000, blackMarketPrice = 5500,
                minLegalSizeCm = 22, sizeMinCm = 13, sizeMaxCm = 30, rarity = Rarity.Common,
                pullStyle = PullStyle.Darting, favoriteBaitId = "cons_bait_udang",
                educationalFact = "Ikan karang bergerombol; kehadirannya menjadi indikator kesehatan terumbu karang. Lm sekitar 22 cm (studi Kepulauan Kei)."
            },
            new SpeciesDef
            {
                id = "moll_cumi", localName = "Cumi-cumi Karang", scientificName = "Loligo spp.",
                mapId = "coral_reef", modelId = "Fish_Cumi", priceTPI = 22000, blackMarketPrice = 12000,
                minLegalSizeCm = 10, sizeMinCm = 6, sizeMaxCm = 18, rarity = Rarity.Medium,
                pullStyle = PullStyle.Darting, favoriteBaitId = "cons_bait_cumi",
                educationalFact = "Cumi tertarik cahaya dan ditangkap malam hari. Ukurannya diukur dari panjang mantel; Lm sekitar 10 cm (SeaLifeBase)."
            },
            new SpeciesDef
            {
                id = "fish_kakap_merah", localName = "Kakap Merah", scientificName = "Lutjanus malabaricus",
                mapId = "coral_reef", modelId = "Fish_Kakap", priceTPI = 15000, blackMarketPrice = 8000,
                minLegalSizeCm = 58, sizeMinCm = 40, sizeMaxCm = 94, rarity = Rarity.Medium,
                pullStyle = PullStyle.HeavyBottom, favoriteBaitId = "cons_bait_udang",
                educationalFact = "Kakap Merah tumbuh lambat dan baru bertelur sekitar 58 cm (Lm, FishBase). Karang rusak membuat stok kakap menghilang."
            },
            new SpeciesDef
            {
                id = "fish_kerapu_macan", localName = "Kerapu Macan", scientificName = "Epinephelus fuscoguttatus",
                mapId = "coral_reef", modelId = "Fish_Kerapu", priceTPI = 20000, blackMarketPrice = 11000,
                minLegalSizeCm = 48, sizeMinCm = 34, sizeMaxCm = 76, rarity = Rarity.High,
                pullStyle = PullStyle.HeavyBottom, favoriteBaitId = "cons_bait_udang",
                educationalFact = "Kerapu Macan berganti kelamin (betina dulu, jantan saat besar); Lm sekitar 48 cm (FishBase). Bernilai tinggi bila ditangkap hidup dengan Bubu Lipat."
            },
            new SpeciesDef
            {
                id = "fish_napoleon", localName = "Ikan Napoleon", scientificName = "Cheilinus undulatus",
                mapId = "coral_reef", modelId = "Fish_Napoleon", priceTPI = 0, blackMarketPrice = 150000,
                minLegalSizeCm = 0, sizeMinCm = 40, sizeMaxCm = 95, rarity = Rarity.Protected,
                isCitesRestricted = true, pullStyle = PullStyle.SlowSteadyProtected, favoriteBaitId = "",
                educationalFact = "Dilindungi Terbatas (Kepmen KP 37/2013): ukuran 100 g-1 kg dan di atas 3 kg dilindungi; 1-3 kg hanya lewat kuota resmi. CITES II. Nelayan tanpa izin kuota wajib melepasnya!"
            },
            new SpeciesDef
            {
                id = "fauna_penyu_sisik", localName = "Penyu Sisik", scientificName = "Eretmochelys imbricata",
                mapId = "coral_reef", modelId = "Fish_Penyu", priceTPI = 0, blackMarketPrice = 180000,
                minLegalSizeCm = 0, sizeMinCm = 45, sizeMaxCm = 75, rarity = Rarity.Protected,
                isProtected = true, pullStyle = PullStyle.SlowSteadyProtected, favoriteBaitId = "",
                educationalFact = "Dilindungi Penuh (PP 7/1999 & CITES Appendix I). Tarikannya berat konstan, kenali polanya & segera lepaskan!"
            },

            // Coral Reef - spesies nyata tambahan (Docs/09 prioritas A). Lm = perkiraan dari 09, perlu dicek sumbernya.
            new SpeciesDef
            {
                id = "fish_baronang", localName = "Ikan Baronang", scientificName = "Siganus guttatus",
                mapId = "coral_reef", modelId = "Fish_Baronang", priceTPI = 10000, blackMarketPrice = 5000,
                minLegalSizeCm = 18, sizeMinCm = 13, sizeMaxCm = 30, rarity = Rarity.Common,
                pullStyle = PullStyle.Steady, favoriteBaitId = "cons_bait_udang",
                educationalFact = "Pemakan alga yang menjaga karang tetap bersih. Lm sekitar 18 cm (FishBase). Duri siripnya berbisa ringan, pegang dengan hati-hati."
            },
            new SpeciesDef
            {
                id = "fish_kakatua", localName = "Ikan Kakatua", scientificName = "Scarus spp.",
                mapId = "coral_reef", modelId = "Fish_Kakatua", priceTPI = 12000, blackMarketPrice = 6000,
                minLegalSizeCm = 20, sizeMinCm = 15, sizeMaxCm = 42, rarity = Rarity.Medium,
                pullStyle = PullStyle.Steady, favoriteBaitId = "",
                educationalFact = "Mengikis alga dari karang dan menghasilkan pasir putih. Boleh ditangkap, tetapi banyak daerah menganjurkan melepasnya demi kesehatan terumbu."
            },
            new SpeciesDef
            {
                id = "fish_kuwe", localName = "Kuwe Rambe (GT)", scientificName = "Caranx ignobilis",
                mapId = "coral_reef", modelId = "Fish_Kuwe", priceTPI = 24000, blackMarketPrice = 13000,
                minLegalSizeCm = 60, sizeMinCm = 42, sizeMaxCm = 97, rarity = Rarity.High,
                pullStyle = PullStyle.ThrashingGiant, favoriteBaitId = "cons_bait_cumi",
                educationalFact = "Predator tepi karang yang sangat kuat. Lm sekitar 60 cm (FishBase). Pemancing sport sering menangkap lalu melepasnya lagi."
            },
            new SpeciesDef
            {
                id = "crus_rajungan", localName = "Rajungan", scientificName = "Portunus pelagicus",
                mapId = "coral_reef", modelId = "Fish_Rajungan", priceTPI = 14000, blackMarketPrice = 7000,
                minLegalSizeCm = 11, sizeMinCm = 7, sizeMaxCm = 18, rarity = Rarity.Medium,
                pullStyle = PullStyle.Steady, favoriteBaitId = "cons_bait_udang",
                sizeIsLegalMinimum = true, trapOnly = true,
                educationalFact = "Ukuran minimum legal: lebar karapas di atas 10 cm atau berat di atas 60 g (Permen KP 7/2024 jo. 5/2026 Pasal 12). Rajungan bertelur wajib dilepas."
            },
            new SpeciesDef
            {
                id = "crus_lobster_pasir", localName = "Lobster Pasir", scientificName = "Panulirus homarus",
                mapId = "coral_reef", modelId = "Fish_LobsterPasir", priceTPI = 35000, blackMarketPrice = 20000,
                minLegalSizeCm = 18, sizeMinCm = 12, sizeMaxCm = 30, rarity = Rarity.High,
                pullStyle = PullStyle.HeavyBottom, favoriteBaitId = "cons_bait_udang",
                sizeIsLegalMinimum = true, trapOnly = true,
                educationalFact = "Ukuran minimum legal: panjang karapas di atas 6 cm atau berat di atas 150 g (Permen KP 7/2024 jo. 5/2026 Pasal 8). Di game diukur panjang badan, setara sekitar 18 cm. Yang bertelur wajib dilepas."
            },

            // Open Sea (5) — matches School_Tuna, Tongkol, Tenggiri, Solo PariManta, & Solo HiuMartil
            new SpeciesDef
            {
                id = "fish_tongkol", localName = "Tongkol Komo", scientificName = "Euthynnus affinis",
                mapId = "open_sea", modelId = "Fish_Tongkol", priceTPI = 19000, blackMarketPrice = 10000,
                minLegalSizeCm = 42, sizeMinCm = 30, sizeMaxCm = 66, rarity = Rarity.Common,
                pullStyle = PullStyle.Darting, favoriteBaitId = "cons_bait_cumi",
                educationalFact = "Tongkol hidup bergerombol cepat di laut lepas, sering ditandai burung camar. Lm sekitar 42 cm (FishBase)."
            },
            new SpeciesDef
            {
                id = "fish_cakalang", localName = "Cakalang", scientificName = "Katsuwonus pelamis",
                mapId = "open_sea", modelId = "Fish_Cakalang", priceTPI = 17000, blackMarketPrice = 9000,
                minLegalSizeCm = 41, sizeMinCm = 30, sizeMaxCm = 63, rarity = Rarity.Common,
                pullStyle = PullStyle.Darting, favoriteBaitId = "cons_bait_cumi",
                educationalFact = "Tuna yang paling banyak ditangkap di Indonesia. Huhate (pole and line) tradisional sangat selektif. Lm sekitar 41 cm (FishBase)."
            },
            new SpeciesDef
            {
                id = "fish_tenggiri", localName = "Ikan Tenggiri", scientificName = "Scomberomorus commerson",
                mapId = "open_sea", modelId = "Fish_Tenggiri", priceTPI = 28000, blackMarketPrice = 15000,
                minLegalSizeCm = 75, sizeMinCm = 52, sizeMaxCm = 122, rarity = Rarity.Medium,
                pullStyle = PullStyle.Darting, favoriteBaitId = "cons_bait_cumi",
                educationalFact = "Predator pelagis cepat dan bahan pempek. Sering ditangkap terlalu muda; Lm sekitar 75 cm (FishBase)."
            },
            new SpeciesDef
            {
                id = "fish_tuna_sirip_kuning", localName = "Tuna Sirip Kuning", scientificName = "Thunnus albacares",
                mapId = "open_sea", modelId = "Fish_Tuna", priceTPI = 38000, blackMarketPrice = 22000,
                minLegalSizeCm = 103, sizeMinCm = 72, sizeMaxCm = 166, rarity = Rarity.High,
                pullStyle = PullStyle.ThrashingGiant, favoriteBaitId = "cons_bait_cumi",
                educationalFact = "Komoditas utama PIT & ekspor Ekolabel (+25%). Lm sekitar 103 cm (FishBase); tuna muda sebaiknya dikembalikan ke laut."
            },
            new SpeciesDef
            {
                id = "fauna_pari_manta", localName = "Pari Manta", scientificName = "Mobula birostris",
                mapId = "open_sea", modelId = "Fauna_PariManta", priceTPI = 0, blackMarketPrice = 350000,
                minLegalSizeCm = 0, sizeMinCm = 140, sizeMaxCm = 220, rarity = Rarity.Protected,
                isProtected = true, pullStyle = PullStyle.SlowSteadyProtected, favoriteBaitId = "",
                educationalFact = "Dilindungi Penuh (Kepmen KP No. 4/2014). Pari Manta adalah ikon ekowisata laut, wajib dilepas!"
            },
            new SpeciesDef
            {
                id = "fauna_hiu_martil", localName = "Hiu Martil", scientificName = "Sphyrna spp.",
                mapId = "open_sea", modelId = "Fish_HiuMartil", priceTPI = 0, blackMarketPrice = 250000,
                minLegalSizeCm = 0, sizeMinCm = 65, sizeMaxCm = 110, rarity = Rarity.Protected,
                isCitesRestricted = true, pullStyle = PullStyle.SlowSteadyProtected, favoriteBaitId = "",
                educationalFact = "CITES Appendix II & dilarang ekspor (Permen KP 5/2018). Tanpa izin SAJI/SIPJI wajib dilepas."
            }
        };

        // Tier 1: 6 Core Gears (4 Legal + 2 Illegal)
        public static readonly List<GearDef> Gears = new List<GearDef>
        {
            new GearDef
            {
                id = "gear_rod_bamboo", name = "Joran Bambu Tradisional", price = 0,
                category = GearCategory.Rod, legalClass = GearLegalClass.LegalAllZones,
                description = "Joran awal yang selektif: tahan Spasi untuk menggulung. 0 kerusakan karang, 1 ekor per lemparan."
            },
            new GearDef
            {
                id = "gear_handline", name = "Pancing Ulur", price = 0,
                category = GearCategory.Rod, method = FishingMethod.Handline, legalClass = GearLegalClass.LegalAllZones,
                description = "Tali dan gulungan tangan nelayan tradisional: hentak tepat waktu saat ikan menarik. Murah dan selektif."
            },
            new GearDef
            {
                id = "gear_rod_carbon_pro", name = "Joran Carbon Pro", price = 45000,
                category = GearCategory.Rod, legalClass = GearLegalClass.LegalAllZones,
                greenZoneBonus = 0.16f, needleSpeedMultiplier = 0.90f,
                description = "Zona hijau +16% dan gulungan lebih stabil: tangkapan sempurna (Grade-S, +60% harga) jauh lebih mudah diraih."
            },
            new GearDef
            {
                id = "gear_circle_hook_rig", name = "Pancing Ulur Kail Lingkar", price = 50000,
                category = GearCategory.Rod, method = FishingMethod.Handline, legalClass = GearLegalClass.LegalAllZones,
                greenZoneBonus = 0.10f, juvenileAvoidance = 0.15f, protectedBycatchMod = 0.30f,
                description = "Kail melengkung mencegah tertelan satwa dilindungi (-70% bycatch Penyu/Hiu) & +15% ukuran dewasa."
            },
            new GearDef
            {
                id = "gear_rod_fiber", name = "Joran Fiberglass Lentur", price = 22000,
                category = GearCategory.Rod, legalClass = GearLegalClass.LegalAllZones,
                greenZoneBonus = 0.08f, needleSpeedMultiplier = 0.95f, iconKey = "item_rod_fiber",
                description = "Lebih lentur dari bambu: busur hijau +8%. Pilihan tengah sebelum Carbon Pro."
            },
            new GearDef
            {
                id = "gear_handline_nylon", name = "Pancing Ulur Senar Nilon", price = 26000,
                category = GearCategory.Rod, method = FishingMethod.Handline, legalClass = GearLegalClass.LegalAllZones,
                greenZoneBonus = 0.06f, juvenileAvoidance = 0.05f, iconKey = "item_handline_nylon",
                description = "Senar nilon halus di gulungan kayu: zona hentak +6% dan sedikit lebih sering mendapat ikan dewasa."
            },
            new GearDef
            {
                id = "gear_troll_basic", name = "Pancing Tonda", price = 38000,
                category = GearCategory.Rod, method = FishingMethod.Troll, legalClass = GearLegalClass.LegalAllZones,
                greenZoneBonus = 0.04f, iconKey = "item_troll",
                description = "Umpan buatan ditarik di belakang kapal. Minigame Kejar: geser umpan ke kiri dan kanan mengikuti ikan (A D atau panah), Spasi ditekan berulang saat ikan menyambar sampai bar Sentak penuh (10 kali). Cocok untuk pelagis."
            },
            new GearDef
            {
                id = "gear_troll_jig", name = "Tonda Jig Besi Pro", price = 72000,
                category = GearCategory.Rod, method = FishingMethod.Troll, legalClass = GearLegalClass.LegalAllZones,
                greenZoneBonus = 0.12f, needleSpeedMultiplier = 0.90f, juvenileAvoidance = 0.10f, sentakTaps = 7, iconKey = "item_troll_pro",
                description = "Jig besi berat dan senar kuat: zona sejajar lebih lebar, ikan lebih lambat menjauh, bar Sentak penuh hanya dengan 7 tekanan. Sedikit memilih ukuran dewasa."
            },
            new GearDef
            {
                id = "gear_bubu_fold", name = "Bubu Lipat Ramah Karang", price = 40000,
                category = GearCategory.Trap, method = FishingMethod.Trap, legalClass = GearLegalClass.LegalAllZones,
                juvenileAvoidance = 0.25f, protectedBycatchMod = 0.20f, minYield = 1, maxYield = 2,
                description = "2 perangkap untuk dasar pasir Terumbu Karang. Pasang di hulu arus tanda ikan, rendam 8 jam. Satu-satunya cara menangkap lobster & rajungan; jangan di atas karang."
            },
            new GearDef
            {
                id = "gear_net_fine_illegal", name = "Jaring Mata Rapat (Mini Trawl)", price = 20000,
                category = GearCategory.NetIllegal, method = FishingMethod.Net, legalClass = GearLegalClass.IllegalDestructive,
                minYield = 3, maxYield = 5, coralEcoDamagePerUse = 2, requiresBlackMarket = true,
                description = "[ILEGAL - Pasal 85] 3-5 ekor sekali tebar tanpa minigame, tapi 70% masih kecil dan merusak karang."
            },
            new GearDef
            {
                id = "gear_bomb_potas_illegal", name = "Bom Ikan & Potasium (1 Pak)", price = 25000,
                category = GearCategory.Destructive, method = FishingMethod.Bomb, legalClass = GearLegalClass.IllegalDestructive,
                minYield = 5, maxYield = 7, energyCost = 0, coralEcoDamagePerUse = 12, requiresBlackMarket = true,
                description = "[PIDANA - Pasal 84] 5-7 ikan seketika tanpa energi dan waktu, tapi karang hancur dan radar patroli 3x!"
            }
        };

        // Tier 1: Core Consumables, Upgrades, & Functional Decorations
        public static readonly List<ShopItemDef> ShopItems = new List<ShopItemDef>
        {
            // Consumables (every item with a subtype is listed by the shop and the pickers; its own numbers are its config)
            new ShopItemDef { id = "cons_bait_udang", name = "Umpan Udang Segar", price = 3000, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "bait", iconKey = "item_bait_shrimp", pickerNote = "Disukai kakap, kerapu, lobster", baitShift = 18, baitBonus = 0.04f, trapAttract = 1f,
                description = "Ikan lebih cepat menyambar, +25% peluang kakap dan kerapu, zona tarik lebih lebar. Terurai alami." },
            new ShopItemDef { id = "cons_bait_cumi", name = "Umpan Potongan Cumi", price = 4500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "bait", iconKey = "item_bait_squid", pickerNote = "Disukai tuna, tenggiri, rajungan", baitShift = 18, baitBonus = 0.04f, trapAttract = 0.85f,
                description = "Ikan lebih cepat menyambar, +30% peluang tuna dan tenggiri di Laut Lepas. Terurai alami." },
            new ShopItemDef { id = "cons_bait_teri", name = "Umpan Ikan Teri Segar", price = 2500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "bait", iconKey = "item_bait_teri", pickerNote = "Disukai kembung, ekor kuning, cakalang, tongkol", baitShift = 12, baitBonus = 0.04f, trapAttract = 0.8f,
                favSpecies = new[] { "fish_kembung", "fish_ekor_kuning", "fish_cakalang", "fish_tongkol" },
                description = "Murah dan menarik gerombolan pelagis kecil: kembung, ekor kuning, cakalang, tongkol. Daya pikatnya ke ikan bernilai tinggi lebih kecil dari udang. Terurai alami." },
            new ShopItemDef { id = "cons_bait_cacing", name = "Umpan Cacing Laut", price = 3500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "bait", iconKey = "item_bait_cacing", pickerNote = "Disukai baronang, kakap, kerapu", baitShift = 18, baitBonus = 0.04f, trapAttract = 0.95f,
                favSpecies = new[] { "fish_baronang", "fish_kakap_merah", "fish_kerapu_macan" },
                description = "Cacing laut berpasir wangi bagi ikan dasar: baronang, kakap, kerapu. Cocok untuk Padang Lamun dan Terumbu Karang. Terurai alami." },
            new ShopItemDef { id = "cons_bait_layang", name = "Umpan Ikan Layang Utuh", price = 6500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "bait", iconKey = "item_bait_layang", pickerNote = "Disukai tuna, tenggiri, kuwe, kerapu", baitShift = 26, baitBonus = 0.05f, trapAttract = 0.9f,
                favSpecies = new[] { "fish_tuna_sirip_kuning", "fish_tenggiri", "fish_kuwe", "fish_kerapu_macan" },
                description = "Ikan layang utuh untuk pemangsa besar. Peluang ikan bernilai tinggi paling naik, tetapi mahal. Terurai alami." },
            new ShopItemDef { id = "cons_meal_nasi", name = "Nasi Bungkus Plastik", price = 3000, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "meal", iconKey = "item_meal_nasi", pickerNote = "+2 Energi, sisa 1 bungkus plastik", energy = 2, leavesWrapper = true,
                description = "+2 Energi. Menyisakan 1 bungkus plastik: simpan dan buang di tong dermaga, jangan ke laut." },
            new ShopItemDef { id = "cons_meal_kotak_kertas", name = "Bekal Kertas Zero-Waste", price = 4500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "meal", iconKey = "item_meal_paper", pickerNote = "+3 Energi, tanpa sampah", energy = 3,
                description = "+3 Energi tanpa sampah plastik." },
            new ShopItemDef { id = "cons_meal_pisang", name = "Pisang Rebus & Kelapa Muda", price = 3500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "meal", iconKey = "item_meal_pisang", pickerNote = "+2 Energi, tanpa sampah", energy = 2,
                description = "+2 Energi. Kulit pisang dan tempurung kelapa terurai alami, tidak ada sampah plastik." },
            new ShopItemDef { id = "cons_meal_ikan", name = "Nasi Ikan Bakar Daun Pisang", price = 6500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "meal", iconKey = "item_meal_ikan", pickerNote = "+4 Energi, dibungkus daun pisang", energy = 4,
                description = "+4 Energi, bekal paling mengenyangkan. Dibungkus daun pisang, jadi tidak meninggalkan sampah plastik." },
            new ShopItemDef { id = "cons_meal_kopi", name = "Kopi Tubruk & Singkong Goreng", price = 2500, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "meal", iconKey = "item_meal_kopi", pickerNote = "+1 Energi, murah, tanpa sampah", energy = 1,
                description = "+1 Energi, camilan murah untuk menambal sisa tenaga. Gelas bambu dibawa pulang, tanpa sampah." },
            new ShopItemDef { id = "cons_ice_block", name = "Es Batu Balok Palka", price = 4000, category = ShopItemCategory.Consumable, isPermanent = false,
                subtype = "ice", iconKey = "item_ice",
                description = "Dipakai otomatis saat berangkat: seluruh tangkapan trip itu Grade-A (+15% harga TPI)." },
            new ShopItemDef { id = "cons_guide_kkp", name = "Buku Saku & Penggaris KKP", price = 10000, category = ShopItemCategory.Consumable, isPermanent = true,
                subtype = "guide", iconKey = "item_book_kkp",
                description = "Menampilkan garis batas ukuran legal langsung di penggaris kayu Meja Sortir 3D." },

            // Upgrades
            new ShopItemDef { id = "upg_cooler_large", name = "Cool Box Besar (15 Slot)", price = 30000, category = ShopItemCategory.Upgrade, isPermanent = true,
                description = "Palka 10 -> 15 ekor. Kotak pendingin biru besar terlihat di dek kapal." },
            new ShopItemDef { id = "upg_engine_efficient", name = "Mesin Hemat BBM", price = 80000, category = ShopItemCategory.Upgrade, isPermanent = true,
                description = "Membuka Laut Lepas, BBM pulang-pergi 12 -> 10, dan kapal melaju 20% lebih cepat." },
            new ShopItemDef { id = "upg_vms_transponder", name = "Pemancar VMS/AIS & Logbook", price = 45000, category = ShopItemCategory.Upgrade, isPermanent = true,
                description = "Kecurigaan -15 dan naik lebih lambat. Syarat Sertifikat Ekolabel. Antena tampak di atap kabin." },

            // Functional Decorations / Safety Props
            new ShopItemDef { id = "dec_lifejacket_kit", name = "Pelampung & Kotak P3K", price = 15000, category = ShopItemCategory.Decoration, isPermanent = true,
                description = "Wajib mulai Hari 3 agar lolos inspeksi keselamatan PSDKP. Pelampung oranye tampak di kapal." },
            new ShopItemDef { id = "dec_nav_lights", name = "Lampu Navigasi Kapal", price = 18000, category = ShopItemCategory.Decoration, isPermanent = true,
                description = "Wajib untuk memancing setelah pukul 18:00. Lampu merah dan hijau menyala di kapal." },
            new ShopItemDef { id = "dec_paint_stealth", name = "Cat Lambung Abu Malam", price = 30000, category = ShopItemCategory.Decoration, isPermanent = true,
                description = "Radius deteksi patroli PSDKP -20%. Lambung kapal dicat abu gelap." }
        };

        public static string IconOfItem(string id) { var i = GetShopItem(id); return i != null && !string.IsNullOrEmpty(i.iconKey) ? i.iconKey : "ico_crate"; }

        public static MapDef GetMap(string id) => Maps.TryGetValue(id, out var m) ? m : null;
        public static SpeciesDef GetSpecies(string id) => Species.Find(s => s.id == id);
        public static GearDef GetGear(string id) => Gears.Find(g => g.id == id);
        public static ShopItemDef GetShopItem(string id) => ShopItems.Find(i => i.id == id);

        /// <summary>Species that can bite in this sea: its own, plus the ones listed in <see cref="MapDef.extraSpeciesIds"/>.</summary>
        public static bool LivesIn(SpeciesDef sp, string mapId)
        {
            if (sp.mapId == mapId) return true;
            var m = GetMap(mapId);
            return m != null && m.extraSpeciesIds != null && System.Array.IndexOf(m.extraSpeciesIds, sp.id) >= 0;
        }

        public static bool IsBait(string id) => !string.IsNullOrEmpty(id) && GetShopItem(id)?.subtype == "bait";

        public static List<ShopItemDef> ItemsOf(string subtype) => ShopItems.FindAll(i => i.subtype == subtype);

        // trapGear = alat yang dipakai bubu: krustasea (trapOnly) hanya bisa keluar dari bubu, dan bubu condong ke krustasea.
        public static SpeciesDef RollSpeciesFor(string mapId, Rarity rarity, System.Random rng = null, string preferredSpeciesId = "", bool trapGear = false)
        {
            if (!string.IsNullOrEmpty(preferredSpeciesId))
            {
                var pref = Species.Find(s => s.id == preferredSpeciesId && LivesIn(s, mapId) && (trapGear || !s.trapOnly));
                if (pref != null && (!pref.isProtected && !pref.isCitesRestricted) && (rng == null || rng.NextDouble() < 0.60))
                    return pref;
            }

            var matches = Species.FindAll(s => LivesIn(s, mapId) && s.rarity == rarity && (trapGear || !s.trapOnly));
            if (trapGear)
            {
                var crustacea = matches.FindAll(s => s.trapOnly);
                double r = rng != null ? rng.NextDouble() : UnityEngine.Random.value;
                if (crustacea.Count > 0 && r < 0.5) matches = crustacea;
            }
            if (matches.Count > 0)
            {
                int idx = rng != null ? rng.Next(0, matches.Count) : UnityEngine.Random.Range(0, matches.Count);
                return matches[idx];
            }
            return Species.Find(s => LivesIn(s, mapId) && !s.trapOnly);
        }
    }
}
