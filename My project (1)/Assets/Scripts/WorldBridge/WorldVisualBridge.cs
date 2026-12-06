// Connects pure gameplay (GameManager & GameEvents) to Claude Code's DermagaLestari.World services
// and ASSET_CONTRACT.md boat/dock child objects.
using System.Linq;
using UnityEngine;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class WorldVisualBridge : MonoBehaviour
    {
        public static WorldVisualBridge Instance { get; private set; }

        [Header("Scene References (Auto-found by name if left empty)")]
        public GameObject playerBoatRoot;   // Boat_Jukung (KM HARAPAN II)
        public GameObject penadahBoatRoot;  // Boat_Penadah (Juragan Darma)
        public GameObject trawlerBoatRoot;  // Trawler_Pukat (Day 3 / Day 6)
        public PatrolBoatMover patrolBoat;

        Transform rodBasic;
        Transform rodPro;
        Transform rodTip;
        Transform navLight;
        Transform lifeJacket;
        LineRenderer fishingLine;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnEnable()
        {
            GameEvents.StateChanged += SyncVisuals;
            GameEvents.DayAdvanced += OnDayChanged;
            GameEvents.PlaySfx += OnPlaySfx;
            GameEvents.PlayVfx += OnPlayVfx;
            GameEvents.CameraShake += OnCameraShake;
            GameEvents.LocationChanged += OnLocationChanged;
            GameEvents.FishCaught += OnFishCaughtVfx;
        }

        void OnDisable()
        {
            GameEvents.StateChanged -= SyncVisuals;
            GameEvents.DayAdvanced -= OnDayChanged;
            GameEvents.PlaySfx -= OnPlaySfx;
            GameEvents.PlayVfx -= OnPlayVfx;
            GameEvents.CameraShake -= OnCameraShake;
            GameEvents.LocationChanged -= OnLocationChanged;
            GameEvents.FishCaught -= OnFishCaughtVfx;
        }

        void Start()
        {
            AutoBindSceneObjects();
            SyncVisuals();
        }

        public void AutoBindSceneObjects()
        {
            var boatsRoot = GameObject.Find("World/Boats")?.transform;
            if (boatsRoot != null)
            {
                playerBoatRoot = boatsRoot.Find("KM_HARAPAN_II")?.gameObject;
                penadahBoatRoot = boatsRoot.Find("Boat_Penadah_Darma")?.gameObject;
                trawlerBoatRoot = boatsRoot.Find("Trawler_Pukat")?.gameObject;
            }
            else
            {
                if (playerBoatRoot == null) playerBoatRoot = GameObject.Find("KM_HARAPAN_II");
                if (playerBoatRoot == null) playerBoatRoot = GameObject.Find("Boat_Jukung");
                if (penadahBoatRoot == null) penadahBoatRoot = GameObject.Find("Boat_Penadah_Darma");
                if (trawlerBoatRoot == null) trawlerBoatRoot = GameObject.Find("Trawler_Pukat");
            }
            if (patrolBoat == null) patrolBoat = FindAnyObjectByType<PatrolBoatMover>();

            if (playerBoatRoot != null)
            {
                var children = playerBoatRoot.GetComponentsInChildren<Transform>(true);
                rodBasic = children.FirstOrDefault(t => t.name.EndsWith("Boat_RodBasic"));
                rodPro = children.FirstOrDefault(t => t.name.EndsWith("Boat_RodPro"));
                rodTip = children.FirstOrDefault(t => t.name.EndsWith("Boat_RodTip"));
                navLight = children.FirstOrDefault(t => t.name.EndsWith("Boat_NavLight"));
                lifeJacket = children.FirstOrDefault(t => t.name.EndsWith("Boat_LifeJacket"));

                if (fishingLine == null)
                {
                    fishingLine = gameObject.GetComponent<LineRenderer>();
                    if (fishingLine == null) fishingLine = gameObject.AddComponent<LineRenderer>();
                    fishingLine.positionCount = 2;
                    fishingLine.startWidth = 0.025f;
                    fishingLine.endWidth = 0.02f;
                    fishingLine.material = new Material(Shader.Find("Sprites/Default"));
                    fishingLine.startColor = Color.white;
                    fishingLine.endColor = new Color(0.8f, 0.95f, 1f, 0.8f);
                    fishingLine.enabled = false;
                }

                // Attach sea steering + camera follow on KM_HARAPAN_II when at sea
                if (GameManager.Instance != null && GameManager.Instance.State.IsAtSea)
                {
                    if (playerBoatRoot.GetComponent<BoatMovementAndScouting>() == null)
                        playerBoatRoot.AddComponent<BoatMovementAndScouting>();
                    if (Camera.main != null && Camera.main.GetComponent<BoatCameraFollow>() == null)
                    {
                        var follow = Camera.main.gameObject.AddComponent<BoatCameraFollow>();
                        follow.target = playerBoatRoot.transform;
                    }
                }
            }

            // Attach 3D click interaction in both Dock (buildings/boats) and Sea (GhostNet/Trash)
            var envRoot = GameObject.Find("World/Environment");
            if (envRoot != null && envRoot.GetComponent<DockInteractionController>() == null)
                envRoot.AddComponent<DockInteractionController>();
        }

        public void SyncVisuals()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;

            if (SfxLibrary.Active != null)
                SfxLibrary.Active.masterVolume = s.masterVolume;
            PatrolBoatMover.SetPressure01(s.suspicion / 100f);   // more suspicion = patrol visits more often
            FishermenTraffic.SetHour(s.ClockHour);

            // 1. Eco health -> ReefHealthVisual (bleaching, murk, fish schools, dolphins > 75%)
            if (ReefHealthVisual.Active != null)
            {
                float eco01 = EcoPopulationManager.CalculateEcoPercent(s) / 100f;
                ReefHealthVisual.Active.SetHealth01(eco01);
            }

            // 2. Time of day & weather -> DayNightLighting
            if (DayNightLighting.Active != null)
            {
                float hour = s.ClockHour;
                DayNightLighting.Active.SetTime(hour);
                Weather w = Weather.Calm;
                if (s.day == 6) w = Weather.Storm;
                else if (s.day == 4) w = Weather.Windy;
                DayNightLighting.Active.SetWeather(w);
            }

            // 3. Player boat equipment visuals per 03_ASSET_CONTRACT
            bool usePro = s.equippedGearId == "gear_rod_carbon_pro" || s.equippedGearId == "gear_circle_hook_rig" || s.equippedGearId == "gear_rod_fiber" || s.equippedGearId == "gear_troll_jig";
            if (rodBasic != null) rodBasic.gameObject.SetActive(!usePro);
            if (rodPro != null) rodPro.gameObject.SetActive(usePro);
            if (navLight != null) navLight.gameObject.SetActive(s.HasDecoration("dec_nav_lights"));
            if (lifeJacket != null) lifeJacket.gameObject.SetActive(s.HasDecoration("dec_lifejacket_kit"));
            SyncUpgradeDecor(s);

            // 4. Story boats visibility
            if (penadahBoatRoot != null)
                penadahBoatRoot.SetActive(s.story.blackMarketUnlocked);   // QA PAT-04: never on the legal route
            if (trawlerBoatRoot != null)
                trawlerBoatRoot.SetActive(!s.story.darmaArrested && (s.day == 3 || s.day == 6));

            // 5. Sync FloatingTrash visibility in sea scenes with MapState.trashCount
            var trashRoot = GameObject.Find("World/Props/FloatingTrash")?.transform;
            if (trashRoot != null && s.IsAtSea)
            {
                var map = s.GetMap(s.currentLocation);
                int targetTrash = map != null ? map.trashCount : 0;
                for (int i = 0; i < trashRoot.childCount; i++)
                    trashRoot.GetChild(i).gameObject.SetActive(i < targetTrash);
            }
        }

        // ------------------------------------------------------------------ Visible upgrades (tester 2026-11-30: "upgrade kapal
        // tidak terlihat efeknya"): grey hull paint, a VMS dome + antenna on the cabin roof, a second big cooler on deck.
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _paintBlock;
        GameObject _vmsDecor, _coolerDecor;

        void SyncUpgradeDecor(GameState s)
        {
            if (playerBoatRoot == null) return;
            var hull = playerBoatRoot.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name.StartsWith("Boat_Hull"));
            if (hull != null)
            {
                var mats = hull.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("M_Hull")) continue;
                    if (s.HasDecoration("dec_paint_stealth"))
                    {
                        if (_paintBlock == null) _paintBlock = new MaterialPropertyBlock();
                        _paintBlock.SetColor(BaseColorId, new Color(0.42f, 0.45f, 0.48f, 1f));
                        hull.SetPropertyBlock(_paintBlock, i);
                    }
                    else hull.SetPropertyBlock(null, i);
                }
            }

            if (navLight != null && s.HasUpgrade("upg_vms_transponder") && _vmsDecor == null)
            {
                _vmsDecor = new GameObject("Boat_VMS");
                _vmsDecor.transform.SetParent(navLight.parent, false);
                _vmsDecor.transform.localPosition = navLight.localPosition + new Vector3(-0.55f, 0f, 0.25f);
                _vmsDecor.transform.localRotation = navLight.localRotation;
                MakePart(_vmsDecor.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.07f, 0f), new Vector3(0.24f, 0.07f, 0.24f), new Color(0.92f, 0.93f, 0.95f));
                MakePart(_vmsDecor.transform, PrimitiveType.Sphere, new Vector3(0f, 0.15f, 0f), new Vector3(0.22f, 0.12f, 0.22f), new Color(0.92f, 0.93f, 0.95f));
                MakePart(_vmsDecor.transform, PrimitiveType.Cylinder, new Vector3(0.1f, 0.55f, 0f), new Vector3(0.02f, 0.45f, 0.02f), new Color(0.15f, 0.15f, 0.17f));
            }
            if (_vmsDecor != null) _vmsDecor.SetActive(s.HasUpgrade("upg_vms_transponder"));

            var sortPoint = playerBoatRoot.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("Boat_SortPoint"));
            if (sortPoint != null && s.HasUpgrade("upg_cooler_large") && _coolerDecor == null)
            {
                _coolerDecor = new GameObject("Boat_CoolerLarge");
                _coolerDecor.transform.SetParent(sortPoint.parent, false);
                _coolerDecor.transform.localPosition = sortPoint.localPosition;
                _coolerDecor.transform.localRotation = sortPoint.localRotation;
                MakePart(_coolerDecor.transform, PrimitiveType.Cube, new Vector3(0f, 0.24f, 0f), new Vector3(0.62f, 0.46f, 0.5f), new Color(0.16f, 0.45f, 0.82f));
                MakePart(_coolerDecor.transform, PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.66f, 0.07f, 0.54f), new Color(0.95f, 0.95f, 0.95f));
            }
            if (_coolerDecor != null) _coolerDecor.SetActive(s.HasUpgrade("upg_cooler_large"));
        }

        static Material _decorMat;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetDecorStatics() => _decorMat = null; // Enter Play Mode without domain reload
        static void MakePart(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color col)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            if (_decorMat == null) _decorMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            r.sharedMaterial = _decorMat;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor(BaseColorId, col);
            r.SetPropertyBlock(mpb);
        }

        void OnFishCaughtVfx(FishItem fish)
        {
            _rigCaught = true;
            Vector3 pos = FishingRig.Active != null && FishingRig.Active.IsBusy ? FishingRig.Active.HookPoint
                        : playerBoatRoot != null ? playerBoatRoot.transform.position + playerBoatRoot.transform.forward * 4f : Vector3.zero;
            VfxLibrary.Play(VfxId.FishJump, pos);
            // Big fish land with a big splash (no camera shake: testers found the fishing camera too jumpy, 2026-11-29)
            if (fish != null && fish.sizeCm >= BigFishCm)
                VfxLibrary.Play(VfxId.Splash, pos);
        }

        const int BigFishCm = 60;

        /// <summary>0 = patrol far, 1 = inside detection radius; fades in from 2.5× radius (drives the radar vignette).</summary>
        public float GetPatrolAlert01()
        {
            if (patrolBoat == null || playerBoatRoot == null) return 0f;
            float r = patrolBoat.detectionRadius;
            var gm = GameManager.Instance;
            if (gm != null && gm.State != null && gm.State.HasDecoration("dec_paint_stealth")) r *= GameConfig.StealthPaintRadarMultiplier;
            return Mathf.Clamp01(1f - (GetPatrolDistance() - r) / (r * 1.5f));
        }

        /// <summary>Checks whether the player boat is currently inside the PSDKP patrol detection zone.</summary>
        public bool IsPlayerDetectedByPatrol(bool isBombUsed)
        {
            if (patrolBoat == null || playerBoatRoot == null) return false;
            var gm = GameManager.Instance;
            float effectiveRadius = patrolBoat.detectionRadius;
            if (isBombUsed) effectiveRadius *= GameConfig.BombRadarMultiplier;
            if (gm != null && gm.State != null && gm.State.HasDecoration("dec_paint_stealth"))
                effectiveRadius *= GameConfig.StealthPaintRadarMultiplier;

            Vector3 d = playerBoatRoot.transform.position - patrolBoat.Position;
            d.y = 0f;
            return d.sqrMagnitude <= effectiveRadius * effectiveRadius;
        }

        public float GetPatrolDistance()
        {
            if (patrolBoat == null || playerBoatRoot == null) return 999f;
            Vector3 d = playerBoatRoot.transform.position - patrolBoat.Position;
            d.y = 0f;
            return d.magnitude;
        }

        void OnDayChanged(int newDay) => SyncVisuals();

        void OnLocationChanged(string loc)
        {
            AutoBindSceneObjects();
            SyncVisuals();
        }

        void OnPlaySfx(SfxType sfx)
        {
            switch (sfx)
            {
                case SfxType.Click: SfxLibrary.Play(SfxId.Click); break;
                case SfxType.Splash: SfxLibrary.Play(SfxId.Splash); break;
                case SfxType.Cast:
                case SfxType.ReelTick: SfxLibrary.Play(SfxId.Reel); break;
                case SfxType.Coin:
                case SfxType.Purchase: SfxLibrary.Play(SfxId.Coin); break;
                case SfxType.Alarm: SfxLibrary.Play(SfxId.Alarm); break;
                case SfxType.Explosion:
                    SfxLibrary.Play(SfxId.Blast);
                    ScreenFx.Flash(new Color(1f, 0.62f, 0.25f), 0.35f, 0.9f);
                    // a blast is heard far away: the PSDKP patrol comes to look (it is not always around)
                    if (patrolBoat != null && playerBoatRoot != null) patrolBoat.Summon(playerBoatRoot.transform.position);
                    break;
                case SfxType.Success: SfxLibrary.Play(SfxId.Coin, 0.6f); break;
                case SfxType.TrashPickup: SfxLibrary.Play(SfxId.Splash, 0.6f); break;
                case SfxType.LineSnap: _rigSnapped = true; SfxLibrary.Play(SfxId.Splash, 0.5f); break;
                case SfxType.Fail: SfxLibrary.Play(SfxId.Splash, 0.5f); break;
            }
        }

        void OnPlayVfx(VfxType vfx, Vector3 pos)
        {
            switch (vfx)
            {
                case VfxType.Splash: VfxLibrary.Play(VfxId.Splash, pos); break;
                case VfxType.FishJump: VfxLibrary.Play(VfxId.FishJump, pos); break;
                case VfxType.CoinBurst: VfxLibrary.Play(VfxId.Coin, pos); break;
                case VfxType.Sparkle: VfxLibrary.Play(VfxId.Sparkle, pos); break;
                case VfxType.Bubbles: VfxLibrary.Play(VfxId.Bubbles, pos); break;
                case VfxType.Explosion: VfxLibrary.Play(VfxId.BombBlast, pos); break;
            }
        }

        // World CameraShake offsets only during rendering, so it never fights BoatCameraFollow. amp is in metres (~0.1–0.5).
        void OnCameraShake(float amp, float dur) => CameraShake.Shake(Mathf.Clamp01(amp * 1.6f), dur + 0.2f);

        // ------------------------------------------------------------------ 3D fishing rig (Docs/03 FishingRig)
        // The minigame state drives the world: bobber, bending rod, taut line, the real species model under water,
        // surfacing, landing on deck or swimming off. The straight debug line below is only a fallback without a rig.
        bool _rigFighting, _rigCaught, _rigSnapped;
        SpeciesPrefabRegistry _registry;

        void UpdateFishingRig(FishingRig rig, FishingSession f)
        {
            if (f.IsActive)
            {
                if (!_rigFighting)
                {
                    _rigFighting = true; _rigCaught = false; _rigSnapped = false;
                    var st = GameManager.Instance.State;
                    string gId = f.ActiveGearId ?? (st != null ? st.equippedGearId : "gear_rod_bamboo");
                    bool pro = gId == "gear_rod_carbon_pro" || gId == "gear_troll_jig";
                    bool handline = GameDatabase.GetGear(gId)?.method == FishingMethod.Handline;
                    rig.SetGear(handline ? RigGear.Handline : RigGear.Rod, pro);

                    BitePattern bite = f.CurrentPullStyle switch
                    {
                        PullStyle.Darting => BitePattern.Lari,
                        PullStyle.HeavyBottom => BitePattern.TarikDiam,
                        PullStyle.ThrashingGiant => BitePattern.Lari,
                        PullStyle.SlowSteadyProtected => BitePattern.Berat,
                        _ => BitePattern.Getar
                    };
                    rig.PlayBite(bite);

                    GameObject prefab = null;
                    var fish = f.PendingFish;
                    if (fish != null)
                    {
                        if (_registry == null) _registry = Resources.Load<SpeciesPrefabRegistry>("Data/SpeciesPrefabRegistry");
                        var sp = GameDatabase.GetSpecies(fish.speciesId);
                        if (_registry != null && sp != null) prefab = _registry.GetSpeciesPrefab(sp.modelId);
                    }
                    rig.BeginFight(prefab, fish != null ? fish.sizeCm : 30f);
                }
                bool inZone = f.PointerPos >= f.GreenZoneStart && f.PointerPos <= f.GreenZoneStart + f.GreenZoneWidth;
                float strain = Mathf.Clamp01(f.Tension01);
                rig.SetFight(strain, inZone ? 0.65f : 0.35f, f.PointerPos, inZone ? 0.25f : 0.6f);
            }
            else if (_rigFighting)
            {
                _rigFighting = false;
                if (_rigCaught) rig.Land(); else rig.Lose(_rigSnapped);
            }
        }

        void Update()
        {
            var gmR = GameManager.Instance;
            if (FishingRig.Active != null && gmR != null && gmR.ActiveFishing != null)
            {
                UpdateFishingRig(FishingRig.Active, gmR.ActiveFishing);
                if (fishingLine != null) fishingLine.enabled = false;
                return;
            }
            // Draw 3D fishing line from Boat_RodTip into water while fishing minigame is active
            if (fishingLine != null)
            {
                bool activeLine = GameManager.Instance != null && GameManager.Instance.ActiveFishing != null && GameManager.Instance.ActiveFishing.IsActive && !GameManager.Instance.ActiveFishing.Practice && playerBoatRoot != null;
                fishingLine.enabled = activeLine;
                if (activeLine)
                {
                    Vector3 start = rodTip != null ? rodTip.position : (playerBoatRoot.transform.position + Vector3.up * 2.2f + playerBoatRoot.transform.forward * 1.6f);
                    Vector3 end = playerBoatRoot.transform.position + playerBoatRoot.transform.forward * 4.5f;
                    end.y = WaterSurface.Active != null ? WaterSurface.Active.WaterLevel : 0f;
                    fishingLine.SetPosition(0, start);
                    fishingLine.SetPosition(1, end);
                }
            }
        }
    }
}
