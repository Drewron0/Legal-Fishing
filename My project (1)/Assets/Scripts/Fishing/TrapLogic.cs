// Bubu lipat (folding trap) rules from Docs/08 bagian 5.7 (versi 2): hidden fish groups, daily current carrying
// the bait scent downstream, soak time, seabed (sand vs coral), snagging, escape gap and owner-tagged buoys.
// Pure C# (no scene access) so it can be unit tested; GameManager wraps it and the HUD/3D read it.
using System;
using System.Collections.Generic;
using UnityEngine;
using DermagaLestari.World;

namespace DermagaLestari
{
    public enum TrapHaulMode { Normal, GentleShake, ForcePull }

    public class TrapSchool
    {
        public Vector2 pos;          // true centre (hidden from the player)
        public string label;         // "karang", "pasir", "lamun"
        public string[] speciesIds;
        public Vector2[] signs;      // where bubbles / shadows show (offset from the centre)
        public float phase;          // where this group is in its tide cycle (radians)
    }

    /// <summary>Another fisherman's bubu on the reef for one day (same spots RivalTraps draws as buoys).</summary>
    public class RivalSpot
    {
        public Vector2 pos;
        public string owner;
        public string key;           // "day:index", same key GameState.damagedRivalTraps stores
    }

    public class TrapHaulResult
    {
        public readonly List<FishItem> fish = new List<FishItem>();
        public int escapedSmall;     // left through the escape gap
        public int diedInside;       // soaked too long
        public bool seized;          // untagged buoy confiscated
        public bool lineBroke;       // forced pull snapped the rope: trap lost (ghost trap)
        public bool lostAsGhost;     // drifted away after > 24 h
        public bool coralBroken;     // forced pull broke coral
        public bool stolenAtNight;   // thieves emptied the trap while the player slept (the trap itself stays)
        public int winchLost;        // fish that slipped out while the heavy bubu was winched up too roughly
        public float soakHours;
        public readonly List<string> notes = new List<string>();
    }

    public static class TrapLogic
    {
        public const string GearId = "gear_bubu_fold";
        public const string MapId = "coral_reef";
        public const int MaxTraps = 2;
        public const int TagCost = 1000;
        public const int PlaceEnergy = 1;
        public const int HaulEnergy = 1;
        public const int ShakeEnergy = 1;
        public const float Petak = 3f;                 // 1 prototype grid cell = 3 m in the 3D reef
        public const float ScentLength = 6f * Petak;   // scent reaches 6 cells downstream
        public const float ScentHalfWidth = 0.9f * Petak;
        public const float SchoolRadius = 1.5f * Petak;
        public const float HaulReach = 7f;             // boat must be this close to its buoy to haul
        public const float SnagChance = 0.40f;
        public const float ForceCoralBreakChance = 0.50f;
        public const float ForceLineBreakChance = 0.20f;
        public const float UntaggedSeizeChance = 0.30f;
        public const float EscapeGapRatio = 0.85f;     // fish below 85% of Lm swim out
        public const float SchoolYield = 3.0f;         // expected fish per group the scent reaches (was 2.4)
        public const float StrayYield = 1.2f;          // expected fish when the scent missed every group (was 0.55)
        public const float MinSoakForSureCatch = 4f;   // from this soak on a bubu that is not stolen or lost gets at least one try
        public const float SureCatchChance = 0.75f;
        public const float FarFromDock = 20f;          // beyond this distance from the dock (scene origin) a trap is easy prey at night
        public const float SleepStartHour = 0f;        // thieves work while the player sleeps: midnight to dawn
        public const float SleepEndHour = GameConfig.DayStartHour;
        public const float NightTheftPerHour = 0.08f;  // chance per hour left alone in the dark
        public const float NightTheftMax = 0.5f;
        public const float TaggedTheftFactor = 0.6f;   // a named buoy makes thieves think twice

        public const float DriftAmplitude = 2f * Petak;   // groups follow the tide this far up and down the current
        public const float DriftPeriodHours = 12f;        // one tide cycle
        public const int MaxSoakSamples = 12;             // the soak is checked hour by hour, at most this many times
        public const float RivalShare = 0.3f;             // each rival bubu in the same scent takes this share of a group
        public const int HeavyFishCount = 3;              // a bubu with this many fish or more is too heavy to pull by hand: derek minigame
        public const float WinchMaxDrop = 0.5f;           // chance per fish to slip out after the roughest possible winching
        public static readonly string[] RivalOwners = { "Pak Usman", "Bu Ani", "Pak Yusuf", "Pak Made", "Bu Rina" };

        static readonly Vector2 AreaMin = new Vector2(-30f, -12f), AreaMax = new Vector2(30f, 44f);

        /// <summary>In-game clock hour (same formula as the HUD clock).</summary>
        public static float ClockHour(GameState s) => s.ClockHour;

        public static float SoakHours(GameState s, TrapState t) =>
            Mathf.Max(0f, (s.day - t.placedDay) * 24f + ClockHour(s) - t.placedHour);

        /// <summary>4 h x0.6, 8-10 h x1.0, 24 h x0.9 (bait used up); nothing before the first hour. Raised 2026-12-07
        /// (tester: bubu almost always came back empty).</summary>
        public static float SoakFactor(float hours)
        {
            if (hours < 1f) return 0f;
            if (hours < 4f) return Mathf.Lerp(0.2f, 0.6f, (hours - 1f) / 3f);
            if (hours < 8f) return Mathf.Lerp(0.6f, 1f, (hours - 4f) / 4f);
            if (hours <= 10f) return 1f;
            if (hours <= 24f) return Mathf.Lerp(1f, 0.9f, (hours - 10f) / 14f);
            return 0.9f;
        }

        /// <summary>Hours of the soak that fell between midnight and dawn, i.e. while the player was asleep.</summary>
        public static float SleepHoursExposed(float fromAbs, float toAbs)
        {
            float total = 0f;
            for (int d = Mathf.FloorToInt(fromAbs / 24f); d <= Mathf.FloorToInt(toAbs / 24f); d++)
            {
                float a = Mathf.Max(fromAbs, d * 24f + SleepStartHour);
                float b = Mathf.Min(toAbs, d * 24f + SleepEndHour);
                if (b > a) total += b - a;
            }
            return total;
        }

        public static bool IsFarFromDock(float x, float z) => new Vector2(x, z).magnitude > FarFromDock;

        /// <summary>Chance that thieves emptied the trap: only traps left far from the dock through the night.</summary>
        public static float NightTheftChance(GameState s, TrapState t)
        {
            if (!IsFarFromDock(t.x, t.z)) return 0f;
            float from = t.placedDay * 24f + t.placedHour;
            float to = s.day * 24f + ClockHour(s);
            float chance = Mathf.Min(NightTheftMax, SleepHoursExposed(from, to) * NightTheftPerHour);
            return t.tagged ? chance * TaggedTheftFactor : chance;
        }

        static int Seed(int day, string mapId) => day * 7919 + (mapId == MapId ? 17 : 91);

        /// <summary>Direction the water flows today (unit XZ). +Z = utara (laut lepas), +X = timur.</summary>
        public static Vector2 CurrentDir(int day, string mapId)
        {
            var rng = new System.Random(Seed(day, mapId) + 3);
            float a = (float)(rng.NextDouble() * Math.PI * 2.0);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        public static string CompassName(Vector2 dir)
        {
            string[] names = { "timur", "timur laut", "utara", "barat laut", "barat", "barat daya", "selatan", "tenggara" };
            float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            int idx = Mathf.RoundToInt(Mathf.Repeat(deg, 360f) / 45f) % 8;
            return names[idx];
        }

        /// <summary>The 3 hidden groups of the day: one at a coral edge, one on open sand, one on seagrass.</summary>
        public static List<TrapSchool> Schools(int day, string mapId)
        {
            var list = new List<TrapSchool>();
            if (mapId != MapId) return list;
            var rng = new System.Random(Seed(day, mapId));

            // 1) coral edge: kerapu, lobster (outside the live coral but close enough to snag)
            var c = ReefLayout.CoralClusters[rng.Next(ReefLayout.CoralClusters.Length)];
            float a = (float)(rng.NextDouble() * Math.PI * 2.0);
            var edge = new Vector2(c.x, c.z) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 7f;
            list.Add(MakeSchool(rng, edge, "karang", "fish_kerapu_macan", "crus_lobster_pasir", "fish_kakap_merah"));
            // 2) open sand: kakap, rajungan
            list.Add(MakeSchool(rng, OpenSandPoint(rng, list), "pasir", "fish_kakap_merah", "crus_rajungan"));
            // 3) seagrass: baronang and small reef fish
            list.Add(MakeSchool(rng, OpenSandPoint(rng, list), "lamun", "fish_baronang", "fish_ekor_kuning", "fish_kembung"));
            return list;
        }

        /// <summary>A full bubu (3+ fish) is winched up with the derek minigame instead of pulled by hand.</summary>
        public static bool IsHeavy(TrapHaulResult res) => res != null && res.fish.Count >= HeavyFishCount;

        /// <summary>Chance that one fish slips out of a heavy bubu: 0 after a clean winch (quality 1), up to <see cref="WinchMaxDrop"/>.</summary>
        public static float WinchDropChance(float quality) => (1f - Mathf.Clamp01(quality)) * WinchMaxDrop;

        /// <summary>Where a group is at an absolute hour (day*24 + clock hour): it slides up and down the current with the tide.</summary>
        public static Vector2 SchoolPosAt(TrapSchool sc, Vector2 currentDir, float absHour)
        {
            float wave = Mathf.Sin(absHour / DriftPeriodHours * Mathf.PI * 2f + sc.phase);
            return sc.pos + currentDir * (DriftAmplitude * wave);
        }

        /// <summary>The 4-5 bubu of other fishermen on a day. Positions are the same every time for the same day.</summary>
        public static List<RivalSpot> RivalSpots(int day)
        {
            var list = new List<RivalSpot>();
            var rng = new System.Random(day * 4421 + 7);
            int n = 4 + rng.Next(0, 2);
            for (int i = 0; i < n; i++)
            {
                // sand patches of the reef between the drop-off and the open water, away from the spawn point
                var p = new Vector2(-26f + (float)rng.NextDouble() * 52f, -2f + (float)rng.NextDouble() * 40f);
                if (p.sqrMagnitude < 64f) p += p.normalized * 9f;
                list.Add(new RivalSpot { pos = p, owner = RivalOwners[(i + day) % RivalOwners.Length], key = day + ":" + i });
            }
            return list;
        }

        static TrapSchool MakeSchool(System.Random rng, Vector2 pos, string label, params string[] species)
        {
            var signs = new Vector2[2];
            for (int i = 0; i < signs.Length; i++)
            {
                float a = (float)(rng.NextDouble() * Math.PI * 2.0);
                float r = 2f + (float)rng.NextDouble() * 2.5f; // signs show around the group, not on top of it
                signs[i] = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            }
            float phase = Mathf.Repeat(pos.x * 0.37f + pos.y * 0.71f, Mathf.PI * 2f); // from the position, so the rng order stays as it was
            return new TrapSchool { pos = pos, label = label, speciesIds = species, signs = signs, phase = phase };
        }

        static Vector2 OpenSandPoint(System.Random rng, List<TrapSchool> others)
        {
            Vector2 p = Vector2.zero;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                p = new Vector2(Mathf.Lerp(AreaMin.x, AreaMax.x, (float)rng.NextDouble()),
                                Mathf.Lerp(AreaMin.y, AreaMax.y, (float)rng.NextDouble()));
                bool ok = ReefLayout.DistanceToCoral(new Vector3(p.x, 0f, p.y)) > ReefLayout.NearCoralRadius + 1f;
                foreach (var o in others) if (Vector2.Distance(o.pos, p) < 12f) ok = false;
                if (ok) break;
            }
            return p;
        }

        /// <summary>How strongly the bait scent from a trap reaches a group (0 = not at all).</summary>
        public static float ScentStrength(Vector2 trap, Vector2 school, Vector2 currentDir)
        {
            Vector2 d = school - trap;
            if (d.magnitude <= SchoolRadius) return 1f; // trap right inside the group
            float along = Vector2.Dot(d, currentDir);
            float lateral = Mathf.Abs(d.x * currentDir.y - d.y * currentDir.x);
            if (along < 0f || along > ScentLength + SchoolRadius) return 0f;
            if (lateral > ScentHalfWidth + SchoolRadius) return 0f;
            return 1f - 0.4f * Mathf.Clamp01(along / ScentLength);
        }

        public static void ClassifySeabed(Vector2 pos, out bool onCoral, out bool nearCoral)
        {
            float d = ReefLayout.DistanceToCoral(new Vector3(pos.x, 0f, pos.y));
            onCoral = d < ReefLayout.OnCoralRadius;
            nearCoral = d < ReefLayout.NearCoralRadius;
        }

        public static float BaitFactor(string baitId)
        {
            var def = GameDatabase.IsBait(baitId) ? GameDatabase.GetShopItem(baitId) : null;
            return def != null ? def.trapAttract : 0.5f;
        }

        static float BaitWeight(string baitId, string speciesId)
        {
            var def = GameDatabase.IsBait(baitId) ? GameDatabase.GetShopItem(baitId) : null;
            if (def != null && System.Array.IndexOf(def.favSpecies, speciesId) >= 0) return 2f;
            if (baitId == "cons_bait_udang" && (speciesId == "fish_kerapu_macan" || speciesId == "crus_lobster_pasir")) return 2f;
            if (baitId == "cons_bait_cumi" && (speciesId == "fish_kakap_merah" || speciesId == "crus_rajungan")) return 2f;
            return 1f;
        }

        /// <summary>Snag is decided when hauling starts. Only traps near/on coral can snag.</summary>
        public static bool RollSnag(TrapState t, System.Random rng) => (t.nearCoral || t.onCoral) && rng.NextDouble() < SnagChance;

        /// <summary>Resolve the haul (after a snag decision, if any). Does not touch GameState.</summary>
        public static TrapHaulResult ResolveHaul(GameState s, TrapState t, TrapHaulMode mode, System.Random rng)
        {
            var res = new TrapHaulResult { soakHours = SoakHours(s, t) };

            if (!t.tagged && rng.NextDouble() < UntaggedSeizeChance)
            {
                res.seized = true;
                res.notes.Add("Bubu tanpa tanda pemilik disita petugas.");
                return res;
            }

            if (mode == TrapHaulMode.ForcePull)
            {
                if (rng.NextDouble() < ForceCoralBreakChance) { res.coralBroken = true; res.notes.Add("Tarik paksa mematahkan karang di sebelah bubu."); }
                if (rng.NextDouble() < ForceLineBreakChance)
                {
                    res.lineBroke = true;
                    res.notes.Add("Tali putus! Bubu tertinggal di dasar dan menjadi bubu hantu.");
                    return res;
                }
            }

            if (res.soakHours > 24f && rng.NextDouble() < 0.20)
            {
                res.lostAsGhost = true;
                res.notes.Add("Bubu terlalu lama ditinggal dan hanyut terbawa arus (bubu hantu).");
                return res;
            }

            float theft = NightTheftChance(s, t);
            if (theft > 0f && rng.NextDouble() < theft)
            {
                res.stolenAtNight = true;
                res.notes.Add("Pencuri bubu mengosongkan isi bubu semalam. Bubunya masih ada, tapi tangkapannya hilang.");
                return res;
            }

            var dir = CurrentDir(t.placedDay, t.mapId);
            var trapPos = new Vector2(t.x, t.z);
            float soak = SoakFactor(res.soakHours);
            float place = t.onCoral ? 0.6f : 1f;
            float bait = BaitFactor(t.baitId);

            var pool = new List<KeyValuePair<string, float>>();
            float expected = 0f;
            var schools = Schools(t.placedDay, t.mapId);
            var rivals = RivalSpots(t.placedDay);
            float absStart = t.placedDay * 24f + t.placedHour;
            int samples = Mathf.Clamp(Mathf.CeilToInt(res.soakHours), 1, MaxSoakSamples);
            var sharedWith = new List<string>();
            foreach (var sc in schools)
            {
                // the group drifts with the tide while the bubu soaks: average the scent over the soak, hour by hour
                float str = 0f;
                for (int k = 0; k < samples; k++)
                {
                    Vector2 at = SchoolPosAt(sc, dir, absStart + res.soakHours * (k + 0.5f) / samples);
                    float one = ScentStrength(trapPos, at, dir);
                    if (one <= 0f) continue;
                    int taking = 0;
                    foreach (var rv in rivals)
                    {
                        if (s.damagedRivalTraps != null && s.damagedRivalTraps.Contains(rv.key)) continue; // wrecked, takes nothing
                        if (ScentStrength(rv.pos, at, dir) <= 0f) continue;
                        taking++;
                        if (!sharedWith.Contains(rv.owner)) sharedWith.Add(rv.owner);
                    }
                    str += one / (1f + RivalShare * taking) / samples;
                }
                if (str <= 0f) continue;
                expected += SchoolYield * str;
                foreach (var sid in sc.speciesIds) pool.Add(new KeyValuePair<string, float>(sid, str * BaitWeight(t.baitId, sid)));
            }
            if (pool.Count > 0 && sharedWith.Count > 0)
                res.notes.Add("Bubu " + string.Join(" dan ", sharedWith.GetRange(0, Mathf.Min(2, sharedWith.Count))) + " di dekat gerombolan ikut mengambil sebagian ikan.");
            if (pool.Count == 0)
            {
                // scent missed every group: only a stray small fish now and then
                expected = StrayYield;
                pool.Add(new KeyValuePair<string, float>("fish_kembung", 1f));
                pool.Add(new KeyValuePair<string, float>("fish_baronang", 1f));
                pool.Add(new KeyValuePair<string, float>("crus_rajungan", 0.5f));
            }

            float e = expected * soak * place * bait;
            int count = Mathf.FloorToInt(e) + (rng.NextDouble() < e - Mathf.Floor(e) ? 1 : 0);
            bool sureCatch = false;
            if (count == 0 && res.soakHours >= MinSoakForSureCatch && rng.NextDouble() < SureCatchChance) { count = 1; sureCatch = true; }
            count = Mathf.Min(count, 4);

            for (int i = 0; i < count; i++)
            {
                var sp = GameDatabase.GetSpecies(PickWeighted(pool, rng));
                if (sp == null) continue;
                // the mesh keeps the bigger fish: take the larger of two rolls (the small ones were slipping out and the trap came back empty)
                int size = Mathf.Max(rng.Next(sp.sizeMinCm, sp.sizeMaxCm + 1), rng.Next(sp.sizeMinCm, sp.sizeMaxCm + 1));
                if (sureCatch && sp.minLegalSizeCm > 0) size = Mathf.Min(sp.sizeMaxCm, Mathf.Max(size, Mathf.CeilToInt(sp.minLegalSizeCm * EscapeGapRatio))); // the sure catch does not slip out
                if (sp.minLegalSizeCm > 0 && size < sp.minLegalSizeCm * EscapeGapRatio) { res.escapedSmall++; continue; }
                if (res.soakHours > 24f && rng.NextDouble() < 0.35) { res.diedInside++; continue; }
                res.fish.Add(MakeFish(s, sp, size, rng));
            }

            if (res.escapedSmall > 0) res.notes.Add($"{res.escapedSmall} ikan kecil keluar lewat celah pelolosan.");
            if (res.diedInside > 0) res.notes.Add($"{res.diedInside} ikan mati di dalam bubu karena terlalu lama direndam.");
            return res;
        }

        static string PickWeighted(List<KeyValuePair<string, float>> pool, System.Random rng)
        {
            float total = 0f;
            foreach (var kv in pool) total += kv.Value;
            float r = (float)rng.NextDouble() * total;
            foreach (var kv in pool) { r -= kv.Value; if (r <= 0f) return kv.Key; }
            return pool[pool.Count - 1].Key;
        }

        public static FishItem MakeFish(GameState s, SpeciesDef sp, int sizeCm, System.Random rng)
        {
            var status = FishLegalStatus.LegalSize;
            if (sp.isProtected) status = FishLegalStatus.ProtectedSpecies;
            else if (sp.isCitesRestricted) status = FishLegalStatus.CitesRestricted;
            else if (sp.minLegalSizeCm > 0 && sizeCm < sp.minLegalSizeCm) status = FishLegalStatus.TooSmall;
            return new FishItem
            {
                uid = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + rng.Next(1, 99999),
                speciesId = sp.id,
                speciesName = sp.localName,
                mapId = MapId,
                sizeCm = sizeCm,
                minLegalSizeCm = sp.minLegalSizeCm,
                basePrice = sp.priceTPI,
                isGradeA = s != null && s.iceActiveThisTrip,
                status = status
            };
        }
    }
}
