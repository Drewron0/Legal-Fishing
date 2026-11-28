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
        Transform navLight;
        Transform lifeJacket;
        Transform camTransform;
        Vector3 camBaseLocalPos;
        float shakeTimer;
        float shakeAmp;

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
        }

        void OnDisable()
        {
            GameEvents.StateChanged -= SyncVisuals;
            GameEvents.DayAdvanced -= OnDayChanged;
            GameEvents.PlaySfx -= OnPlaySfx;
            GameEvents.PlayVfx -= OnPlayVfx;
            GameEvents.CameraShake -= OnCameraShake;
            GameEvents.LocationChanged -= OnLocationChanged;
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
                if (playerBoatRoot == null) playerBoatRoot = GameObject.Find("KM_HARAPAN_II") ?? GameObject.Find("Boat_Jukung");
                if (penadahBoatRoot == null) penadahBoatRoot = GameObject.Find("Boat_Penadah_Darma");
                if (trawlerBoatRoot == null) trawlerBoatRoot = GameObject.Find("Trawler_Pukat");
            }
            if (patrolBoat == null) patrolBoat = FindFirstObjectByType<PatrolBoatMover>();

            if (playerBoatRoot != null)
            {
                var children = playerBoatRoot.GetComponentsInChildren<Transform>(true);
                rodBasic = children.FirstOrDefault(t => t.name.EndsWith("Boat_RodBasic"));
                rodPro = children.FirstOrDefault(t => t.name.EndsWith("Boat_RodPro"));
                navLight = children.FirstOrDefault(t => t.name.EndsWith("Boat_NavLight"));
                lifeJacket = children.FirstOrDefault(t => t.name.EndsWith("Boat_LifeJacket"));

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

            if (GameManager.Instance != null && !GameManager.Instance.State.IsAtSea)
            {
                var envRoot = GameObject.Find("World/Environment");
                if (envRoot != null && envRoot.GetComponent<DockInteractionController>() == null)
                    envRoot.AddComponent<DockInteractionController>();
            }

            if (Camera.main != null)
            {
                camTransform = Camera.main.transform;
                camBaseLocalPos = camTransform.localPosition;
            }
        }

        public void SyncVisuals()
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return;
            var s = gm.State;

            // 1. Eco health -> ReefHealthVisual (bleaching, murk, fish schools, dolphins > 75%)
            if (ReefHealthVisual.Active != null)
            {
                float eco01 = EcoPopulationManager.CalculateEcoPercent(s) / 100f;
                ReefHealthVisual.Active.SetHealth01(eco01);
            }

            // 2. Time of day & weather -> DayNightLighting
            if (DayNightLighting.Active != null)
            {
                float hour = GameConfig.DayStartHour + s.energyUsedToday * GameConfig.HoursPerEnergy;
                DayNightLighting.Active.SetTime(hour);
                Weather w = Weather.Calm;
                if (s.day == 6) w = Weather.Storm;
                else if (s.day == 4) w = Weather.Windy;
                DayNightLighting.Active.SetWeather(w);
            }

            // 3. Player boat equipment visuals per 03_ASSET_CONTRACT
            bool usePro = s.equippedGearId == "gear_rod_carbon_pro" || s.equippedGearId == "gear_circle_hook_rig";
            if (rodBasic != null) rodBasic.gameObject.SetActive(!usePro);
            if (rodPro != null) rodPro.gameObject.SetActive(usePro);
            if (navLight != null) navLight.gameObject.SetActive(s.HasDecoration("dec_nav_lights"));
            if (lifeJacket != null) lifeJacket.gameObject.SetActive(s.HasDecoration("dec_lifejacket_kit"));

            // 4. Story boats visibility
            if (penadahBoatRoot != null)
                penadahBoatRoot.SetActive(s.story.blackMarketUnlocked || s.day >= 2);
            if (trawlerBoatRoot != null)
                trawlerBoatRoot.SetActive(!s.story.darmaArrested && (s.day == 3 || s.day == 6));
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
                case SfxType.Explosion: SfxLibrary.Play(SfxId.Blast); break;
                case SfxType.Success: SfxLibrary.Play(SfxId.Coin, 0.6f); break;
                case SfxType.LineSnap:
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

        void OnCameraShake(float amp, float dur)
        {
            shakeAmp = amp;
            shakeTimer = dur;
        }

        void Update()
        {
            if (shakeTimer > 0f && camTransform != null)
            {
                shakeTimer -= Time.deltaTime;
                Vector2 rnd = Random.insideUnitCircle * shakeAmp;
                camTransform.localPosition = camBaseLocalPos + new Vector3(rnd.x, rnd.y, 0f);
                if (shakeTimer <= 0f) camTransform.localPosition = camBaseLocalPos;
            }
        }
    }
}
