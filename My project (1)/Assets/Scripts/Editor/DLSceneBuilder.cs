using System.Collections.Generic;
using DermagaLestari.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DermagaLestari.EditorTools
{
    /// <summary>
    /// Rebuilds DockScene, CoralReefScene and OpenSeaScene from code (Docs/04_UNITY_SCENES.md).
    /// Re-running overwrites the scenes — hand edits to these three scenes are lost, change this file instead.
    /// Gameplay objects (player controller, UI, managers) belong to Antigravity: add them in their own
    /// prefabs/scenes or load additively; markers under "Markers" give them positions to use.
    /// Unity axes: +Z = toward the sea, shore at -Z (verified on Dock_Pier/Dock_Shore import).
    /// </summary>
    public static class DLSceneBuilder
    {
        const string ScenesRoot = "Assets/Scenes";
        const string EnvRoot = "Assets/Materials/Env";
        const string GenRoot = "Assets/Models/Generated";
        const string SettingsRoot = "Assets/Settings";

        // ------------------------------------------------------------------ menu

        [MenuItem("Dermaga Lestari/3 Build All Scenes", priority = 3)]
        public static void BuildAllMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildAll();
        }

        [MenuItem("Dermaga Lestari/0 Full Rebuild (materials, prefabs, scenes)", priority = 0)]
        public static void FullRebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            DLMaterialBuilder.BuildAndRemap();
            DLPrefabBuilder.BuildAll();
            BuildAll();
        }

        public static void BuildAll()
        {
            ConfigurePipeline();
            BuildDock();
            BuildReef();
            BuildOpenSea();
            BuildSeagrass();
            BuildDeepTrench();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesRoot}/DockScene.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/CoralReefScene.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/OpenSeaScene.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/SeagrassBayScene.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/DeepTrenchScene.unity", true),
            };
            EditorSceneManager.OpenScene($"{ScenesRoot}/DockScene.unity");
            Debug.Log("[DL] Scenes built: DockScene, CoralReefScene, OpenSeaScene, SeagrassBayScene, DeepTrenchScene (added to Build Settings)");
        }

        [MenuItem("Dermaga Lestari/Build Scene/Dock", priority = 20)] static void MenuDock() { ConfigurePipeline(); BuildDock(); }
        /// <summary>For batch mode: Unity -batchmode -executeMethod DermagaLestari.EditorTools.DLSceneBuilder.BatchBuildDock -quit</summary>
        public static void BatchBuildDock() { ConfigurePipeline(); BuildDock(); AssetDatabase.SaveAssets(); }
        [MenuItem("Dermaga Lestari/Build Scene/Coral Reef", priority = 21)] static void MenuReef() { ConfigurePipeline(); BuildReef(); }
        [MenuItem("Dermaga Lestari/Build Scene/Open Sea", priority = 22)] static void MenuSea() { ConfigurePipeline(); BuildOpenSea(); }
        [MenuItem("Dermaga Lestari/Build Scene/Seagrass Bay", priority = 23)] static void MenuSeagrass() { ConfigurePipeline(); BuildSeagrass(); }
        [MenuItem("Dermaga Lestari/Build Scene/Deep Trench", priority = 24)] static void MenuTrench() { ConfigurePipeline(); BuildDeepTrench(); }

        static void ConfigurePipeline()
        {
            // static batching ON for the desktop target (perf budget, Docs/04). Public setter is not exposed on every
            // Unity version, so go through the internal SetBatchingForPlatform(target, static, dynamic).
            var setBatching = typeof(PlayerSettings).GetMethod("SetBatchingForPlatform",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            foreach (var target in new[] { BuildTarget.StandaloneWindows64, BuildTarget.StandaloneWindows, BuildTarget.StandaloneOSX, BuildTarget.StandaloneLinux64 })
                setBatching?.Invoke(null, new object[] { target, 1, 0 });

            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { SettingsRoot }))
            {
                var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                if (rp == null) continue;
                rp.supportsCameraDepthTexture = true;
                rp.supportsCameraOpaqueTexture = true;
                if (rp.name.StartsWith("PC")) { rp.msaaSampleCount = 4; rp.shadowDistance = 120f; rp.shadowCascadeCount = 4; } // the dock camera sits ~50 m from the village: 45 m left the buildings without shadows (tester 2026-12-01)
                EditorUtility.SetDirty(rp);
            }

            // SSAO forces a DepthNormals prepass over every opaque (≈2x draws). The bright stylised look doesn't need it.
            // REMOVE the feature, don't just deactivate it: in player builds URP strips the SSAO resources when the
            // feature is inactive, then ScreenSpaceAmbientOcclusion.Create() throws a NullReference, the pipeline is
            // never created and every frame logs "Blitter is already initialized" (found 2026-11-28, 117 MB Player.log).
            PlayerSettings.runInBackground = true;
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { SettingsRoot }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null) continue;
                var so = new SerializedObject(data);
                var feats = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                var removed = new List<ScriptableRendererFeature>();
                for (int i = feats.arraySize - 1; i >= 0; i--)
                {
                    var el = feats.GetArrayElementAtIndex(i);
                    var f = el.objectReferenceValue as ScriptableRendererFeature;
                    if (f == null || !f.name.Contains("AmbientOcclusion")) continue;
                    el.objectReferenceValue = null;
                    feats.DeleteArrayElementAtIndex(i);
                    if (map != null && i < map.arraySize) map.DeleteArrayElementAtIndex(i);
                    removed.Add(f);
                }
                if (removed.Count == 0) continue;
                so.ApplyModifiedPropertiesWithoutUndo();
                foreach (var f in removed) { AssetDatabase.RemoveObjectFromAsset(f); Object.DestroyImmediate(f, true); }
                EditorUtility.SetDirty(data);
                Debug.Log($"[DL] {data.name}: removed {removed.Count} SSAO renderer feature(s)");
            }
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ shared scene scaffolding

        class Ctx
        {
            public string name;
            public Transform env, props, boats, npcs, fauna, markers, services;
            public WaterSurface water;
            public DayNightLighting lighting;
            public Camera cam;
            public readonly List<FishSchool> schools = new List<FishSchool>();
            public readonly List<GameObject> dolphins = new List<GameObject>();
            public readonly List<Light> lamps = new List<Light>();
        }

        class SceneLook
        {
            public Color shallow, deep; public float tint = 0.6f, shallowFade = 1.5f; public float clarity, amp, fadeStart, foamDepth, refraction;
            public float hour; public Weather weather; public float fogMul;
            public float saturation, contrast, exposure, bloom; public Color colorFilter;
        }

        static Ctx NewScene(string name, SceneLook look)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var c = new Ctx { name = name };

            // lighting settings: realtime only, nothing to bake
            var ls = LoadOrCreate($"{SettingsRoot}/DL_LightingSettings.lighting", () => new LightingSettings());
            ls.bakedGI = false; ls.realtimeGI = false;
            Lightmapping.lightingSettings = ls;

            var world = new GameObject("World").transform;
            c.env = Child(world, "Environment");
            c.props = Child(world, "Props");
            c.boats = Child(world, "Boats");
            c.npcs = Child(world, "NPCs");
            c.fauna = Child(world, "Fauna");
            c.markers = Child(world, "Markers");
            c.services = Child(world, "Services");

            // sun + day/night
            var sunGo = new GameObject("Sun");
            sunGo.transform.SetParent(world, false);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.shadowNormalBias = 0.4f;
            var sky = SkyMaterial();
            RenderSettings.skybox = sky;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.sun = sun;

            var lightingGo = new GameObject("DayNightLighting");
            lightingGo.transform.SetParent(c.services, false);
            c.lighting = lightingGo.AddComponent<DayNightLighting>();
            c.lighting.sun = sun;
            c.lighting.skyMaterial = sky;
            c.lighting.sunYaw = 180f;     // light travels toward -Z: lights the sea-facing fronts
            c.lighting.hour = look.hour;
            c.lighting.weather = look.weather;
            c.lighting.fogMultiplier = look.fogMul;
            c.lighting.ApplyNow();

            // sky-only realtime reflection probe so water/metals reflect the sky in every scene
            var probeGo = new GameObject("SkyReflectionProbe");
            probeGo.transform.SetParent(c.env, false);
            probeGo.transform.position = new Vector3(0, 5, 0);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
            probe.cullingMask = 0;
            probe.size = new Vector3(3000, 600, 3000);
            probe.resolution = 128;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.importance = 0;

            // water
            var waterMat = WaterMaterial(name, look);
            var waterGo = new GameObject("Water");
            waterGo.transform.SetParent(c.env, false);
            waterGo.AddComponent<MeshFilter>();
            var wmr = waterGo.AddComponent<MeshRenderer>();
            wmr.sharedMaterial = waterMat;
            wmr.receiveShadows = true;
            wmr.lightProbeUsage = LightProbeUsage.Off;
            c.water = waterGo.AddComponent<WaterSurface>();

            // camera
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(world, false);
            c.cam = camGo.AddComponent<Camera>();
            c.cam.nearClipPlane = 0.1f; c.cam.farClipPlane = 1500f; c.cam.fieldOfView = 55f;
            c.cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraShake>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.None;
            camData.renderShadows = true;

            // post-processing
            var volGo = new GameObject("PostProcessVolume");
            volGo.transform.SetParent(c.env, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = VolumeProfileFor(name, look);

            // services
            var vfx = new GameObject("VfxLibrary").AddComponent<VfxLibrary>();
            vfx.transform.SetParent(c.services, false);
            vfx.particleMaterial = ParticleMaterial("DL_Particle", SoftDotTexture());
            var sfx = new GameObject("SfxLibrary").AddComponent<SfxLibrary>();
            sfx.transform.SetParent(c.services, false);
            var screenFx = new GameObject("ScreenFx").AddComponent<ScreenFx>();
            screenFx.transform.SetParent(c.services, false);
            var weather = new GameObject("WeatherFx").AddComponent<WeatherFx>();
            weather.transform.SetParent(c.services, false);
            weather.rainMaterial = vfx.particleMaterial;

            SceneManager_Save(scene, name, false);
            return c;
        }

        static void Finish(Ctx c, float startHealth)
        {
            var reefGo = new GameObject("ReefHealthVisual");
            reefGo.transform.SetParent(c.services, false);
            var reef = reefGo.AddComponent<ReefHealthVisual>();
            reef.schools = c.schools.ToArray();
            reef.dolphins = c.dolphins.ToArray();
            reef.startHealth = startHealth;
            c.lighting.lampLights = c.lamps.ToArray();
            int combined = DLStaticCombiner.Combine(c.env, c.name);
            Debug.Log($"[DL] {c.name}: static environment merged into {combined} renderers");
            reef.coralRoots = new[] { c.env }; // corals live in the combined meshes now

            c.lighting.ApplyNow();
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            SceneManager_Save(scene, c.name, true);
        }

        static void SceneManager_Save(UnityEngine.SceneManagement.Scene scene, string name, bool final)
        {
            DLMaterialBuilder.EnsureFolder(ScenesRoot);
            EditorSceneManager.MarkSceneDirty(scene);
            if (final) EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/{name}.unity");
        }

        // ------------------------------------------------------------------ DockScene

        static void BuildDock()
        {
            var c = NewScene("DockScene", new SceneLook
            {
                shallow = new Color(0.32f, 0.93f, 0.86f), deep = new Color(0.02f, 0.26f, 0.42f), clarity = 2.4f, amp = 0.38f,
                fadeStart = 90f, foamDepth = 0.35f, refraction = 0.02f,
                hour = 7.8f, weather = Weather.Calm, fogMul = 1f,
                saturation = 14f, contrast = 8f, exposure = 0.25f, bloom = 0.45f, colorFilter = new Color(1f, 0.98f, 0.94f)
            });

            NoShadowCast(Place("Dock_Shore", c.env, Vector3.zero));
            Seabed(c, "Seabed_Dock", new Vector3(0, -4.4f, 150f), 600f, 600f, 0.3f, 21);   // reaches under the shore apron: no straight edge
            Place("Dock_Pier", c.env, Vector3.zero);
            var hillRng = new System.Random(3);
            Island(c, "Hinterland_Dock", new Vector3(0, 0, -112), 80f, 15f, 9, hillRng, true, canopy: 130);
            // mainland behind the village: without it the harbour read as a tiny island floating in the sea (user 2026-12-05)
            Island(c, "Mainland_Dock_Mid", new Vector3(30, 0, -330), 240f, 62f, 0, hillRng, green: 0.93f, canopy: 420);
            Island(c, "Mainland_Dock_West", new Vector3(-240, 0, -200), 160f, 36f, 0, hillRng, green: 0.9f, canopy: 260);
            Island(c, "Mainland_Dock_East", new Vector3(250, 0, -215), 150f, 30f, 0, hillRng, green: 0.9f, canopy: 240);
            Island(c, "Island_Dock_East", new Vector3(260, 0, 260), 45f, 12f, 0, hillRng, canopy: 70);
            Island(c, "Island_Dock_West", new Vector3(-320, 0, 180), 60f, 16f, 0, hillRng, canopy: 100);

            // village row on the flat shore (fronts face the sea, +Z). Seen from the sea: TPI left (+X), shop, inn right.
            Place("Bldg_TPI", c.env, new Vector3(11f, 1.02f, -17f));
            Place("Bldg_Shop", c.env, new Vector3(-7.5f, 1.02f, -16f));
            Place("Bldg_Inn", c.env, new Vector3(-18.5f, 1.02f, -18.5f));
            Place("Bldg_FuelStation", c.env, new Vector3(24f, 1.02f, -12.5f), -15f);

            var rng = new System.Random(7);
            // Everything below is set on the real ground (tester 2026-12-01: palms, mangroves and rocks stood in the sea).
            // The village beach is only about 56 m wide (|x| <= 28); the hill starts behind it at z -42.
            var probe = new GroundProbe(c.env, "Dock_Shore", "Hinterland_Dock");
            Vector3 Dry(Vector3 p, float minY = 0.6f)
            {
                while (probe.Y(p.x, p.z) < minY && Mathf.Abs(p.x) > 1f) p.x -= Mathf.Sign(p.x); // walk inland
                return new Vector3(p.x, probe.Y(p.x, p.z), p.z);
            }
            Vector3[] palms = { new Vector3(-27, 1, -14), new Vector3(-26, 1, -25), new Vector3(-12, 1, -27), new Vector3(3.5f, 1, -24),
                                new Vector3(20, 1, -24), new Vector3(26, 1, -20), new Vector3(-24, 1, -6), new Vector3(16, 1, -8),
                                new Vector3(27, 1, -12), new Vector3(-27, 1, -17), new Vector3(-21, 1, -34), new Vector3(25, 1, -33),
                                new Vector3(-4, 1, -37), new Vector3(13, 1, -38) };
            foreach (var p in palms) Place("Palm", c.env, Dry(p) - new Vector3(0f, 0.05f, 0f), (float)rng.NextDouble() * 360f, 0.85f + (float)rng.NextDouble() * 0.35f);

            // mangroves belong in the shallow water at the edge of the beach, roots wet, not out in the open sea
            for (int side = -1; side <= 1; side += 2)
                for (float z = -38f; z <= -4f; z += 4.2f + (float)rng.NextDouble() * 1.6f)
                {
                    float x = 22f * side;
                    while (probe.Y(x, z) > -0.15f && Mathf.Abs(x) < 50f) x += side * 0.5f;   // first wet spot
                    x += side * (0.6f + (float)rng.NextDouble() * 1.2f);
                    float zz = z + (float)rng.NextDouble() - 0.5f;
                    float bed = probe.Y(x, zz);
                    if (bed < -1.2f) continue;   // too deep here
                    // the prop's origin is where the stilt roots end: stand it on the sea bed, not on the water surface
                    // (tester 2026-12-06: "pohon melayang di air")
                    Place("Prop_Mangrove", c.env, new Vector3(x, Mathf.Min(bed, 0.05f) - 0.04f, zz), (float)rng.NextDouble() * 360f, 0.75f + (float)rng.NextDouble() * 0.4f);
                }

            // beach detail (tester 2026-12-01: "kurang detail"): rock clusters at the waterline and at the foot of the hill,
            // beach grass between the houses
            var detail = new System.Random(19);
            Vector3[] rockSpots = { new Vector3(-30, 0, -31), new Vector3(-24, 0, -39), new Vector3(29, 0, -33), new Vector3(31, 0, -24),
                                    new Vector3(-14, 0, -39), new Vector3(8, 0, -40), new Vector3(19, 0, -39), new Vector3(-31, 0, -8),
                                    new Vector3(30, 0, -5), new Vector3(-29, 0, -2) };
            foreach (var p in rockSpots)
                for (int k = 0; k < 3; k++)
                {
                    var q = p + new Vector3((float)detail.NextDouble() * 2.4f - 1.2f, 0f, (float)detail.NextDouble() * 2.4f - 1.2f);
                    q.y = Mathf.Max(probe.Y(q.x, q.z), -0.8f) - 0.12f;   // sits on the sand or just breaks the surface
                    Place("Reef_Rock", c.env, q, (float)detail.NextDouble() * 360f, 0.35f + (float)detail.NextDouble() * 0.45f);
                }
            for (int k = 0; k < 34; k++)
            {
                float x = -27f + (float)detail.NextDouble() * 54f;
                float z = k < 20 ? -30f - (float)detail.NextDouble() * 10f : -4f - (float)detail.NextDouble() * 22f;
                if (Mathf.Abs(x - 11f) < 6f && z > -24f || Mathf.Abs(x + 7.5f) < 5f && z > -22f || Mathf.Abs(x + 18.5f) < 5f && z > -25f || Mathf.Abs(x) < 3f)
                    continue; // keep the house fronts and the pier path clear
                if (probe.Y(x, z) < 0.6f) continue;
                Place("Seaweed", c.env, new Vector3(x, probe.Y(x, z) + 0.03f, z), (float)detail.NextDouble() * 360f, 0.5f + (float)detail.NextDouble() * 0.4f);
            }

            DockVillageLife(c, probe, detail);
            probe.Dispose();

            // NPCs (Raka is the player avatar -> Antigravity's controller; not placed here)
            // facing the sea: the player sees their faces, and the story camera has room in front of them
            Place("NPC_PakSabar", c.npcs, new Vector3(8.5f, 1.05f, -10.5f), 20f);
            Place("NPC_MbakSari", c.npcs, new Vector3(-7.5f, 1.05f, -11.8f), 0f);
            Place("NPC_Larasati", c.npcs, new Vector3(0.9f, 1.03f, 9.5f), 90f);
            Place("NPC_Darma", c.npcs, new Vector3(-2.8f, 1.03f, 24.5f), 250f);

            // boats
            var jukung = Boat(c, "Boat_Jukung", new Vector3(0f, 0f, 31.6f), 90f, 3.4f, 2.2f);
            jukung.name = "KM_HARAPAN_II";
            FishingRigSetup(jukung);
            NavLight(c, jukung);
            PierLamps(c);
            var penadah = Boat(c, "Boat_Penadah", new Vector3(-5.6f, 0f, 23.5f), 0f, 4.2f, 1.1f);
            penadah.name = "Boat_Penadah_Darma";
            // illegal gear stowed on Darma's boat: visible only when the boat is enabled (black-market branch)
            var cargo = new GameObject("IllegalGear_Cargo").transform;
            cargo.SetParent(penadah.transform, false);
            var net = Place("Gear_JaringMataRapat", cargo, Vector3.zero, 0f);
            net.transform.localScale = Vector3.one * 0.6f;
            DropOnto(penadah, net.transform, new Vector3(0.05f, 0f, 1.1f), 90f);   // on top of the tarp cargo
            var bomb = Place("Gear_BomPotasium", cargo, Vector3.zero, 0f);
            DropOnto(penadah, bomb.transform, new Vector3(0.1f, 0f, 0.2f), 100f);
            penadah.SetActive(false); // night / illegal branch only — Antigravity toggles it
            var patrol = Boat(c, "PatrolBoat_PSDKP", new Vector3(3.55f, 0f, 9f), 180f, 3.8f, 1.2f);
            var mover = patrol.AddComponent<PatrolBoatMover>();
            mover.patrolling = false; mover.showRadius = false; mover.lightsOn = false; // docked
            PatrolLights(mover);
            Place("Prop_SignalFlare", c.props, new Vector3(1.6f, 1.03f, 9.2f), 0f).name = "Prop_SignalFlare_Larasati";
            // clear of the pier railing; its piles are Dock_BoardPiles in the pier model (move both together)
            var nb = Place("Prop_NoticeBoard", c.props, new Vector3(-2.8f, 1.03f, 6.2f), 162f);
            nb.name = "Prop_NoticeBoard_KKP";
            mover.ringMaterial = RingMaterial();
            mover.waypoints = new[] { new Vector3(3.55f, 0, 9f), new Vector3(40, 0, 60), new Vector3(-40, 0, 70) };
            patrol.SetActive(false);   // user 2026-11-29: no police boat waiting when you arrive; gameplay can enable it (Day 7 audit)
            Traffic(c, new[] { new Vector3(22, 0, 48), new Vector3(-24, 0, 56), new Vector3(36, 0, 72), new Vector3(-12, 0, 84), new Vector3(8, 0, 66) },
                new Vector3(0, 0, 170), 5, 0.9f);   // busy harbour

            // seagulls over the harbour (model Fauna_Camar from Blender; HarborLife flies them)
            var gulls = Child(c.fauna, "Seagulls");
            for (int i = 0; i < 7; i++)
                foreach (var r in Place("Fauna_Camar", gulls, new Vector3(i * 4f - 12f, 9f, 22f), 0f, 0.9f + (i % 3) * 0.12f)
                             .GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            gulls.gameObject.AddComponent<DermagaLestari.World.HarborLife>();

            // legal gear on display in front of Toko Pancing
            Place("Gear_BubuLipat", c.props, new Vector3(-9.7f, 1.05f, -12.3f), 20f).name = "Display_BubuLipat";
            Place("Gear_BubuLipat", c.props, new Vector3(-5.3f, 1.05f, -12.5f), -10f, 0.9f).name = "Display_BubuLipat_2";

            // floating trash near the shore for the beach clean-up
            Trash(c, new[] { new Vector3(-9, 0, 4), new Vector3(7, 0, 6), new Vector3(-16, 0, 9) }, rng);

            // a few fish under the pier, visible through the clear water
            School(c, "Fish_Kembung", new Vector3(-5f, -1.6f, 14f), new Vector3(5, 0.6f, 4), 10, new Vector2(0.22f, 0.3f));
            School(c, "Fish_EkorKuning", new Vector3(6f, -2f, 17f), new Vector3(4, 0.6f, 3), 8, new Vector2(0.2f, 0.28f));

            // markers for gameplay
            Marker(c, "Spawn_Player_Pier", new Vector3(0, 1.03f, 18f), 180f);
            Marker(c, "Mooring_KM_HARAPAN_II", jukung.transform.position, 90f);
            // main-menu backdrop (Docs/10): low 3/4 view of KM HARAPAN II at the pier with the sea behind
            var menuCam = Marker(c, "Camera_MainMenu", new Vector3(9.5f, 2.6f, 24.5f), 0f);
            menuCam.transform.rotation = Quaternion.LookRotation(jukung.transform.position + new Vector3(0f, 1.2f, 3f) - menuCam.transform.position);
            Marker(c, "Door_TPI", new Vector3(11f, 1.05f, -11.5f), 0f);
            Marker(c, "Door_Shop", new Vector3(-7.5f, 1.05f, -12.5f), 0f);
            Marker(c, "Door_Inn", new Vector3(-18.5f, 1.05f, -13f), 0f);
            Marker(c, "Pump_SPBUN", new Vector3(24f, 1.05f, -9.5f), 0f);
            Marker(c, "Exit_ToSea", new Vector3(0, 0, 60f), 0f);

            Cam(c, new Vector3(23f, 8.5f, 44f), new Vector3(1f, 2.2f, -6f));
            Finish(c, 0.8f);
        }

        // ------------------------------------------------------------------ CoralReefScene

        const float ReefFloorY = -6f;
        static readonly Vector2 ReefIslet = new Vector2(-70f, 55f);

        /// <summary>Reef floor (user 2026-12-05: the water looked ankle deep): a lagoon about 6 m deep, every coral cluster
        /// on its own mound, a drop-off to open water around it (which also hides the square edge of the mesh) and a
        /// bank under the islet.</summary>
        static float ReefShape(float x, float z, float h)
        {
            float mound = 0f;
            foreach (var cl in ReefLayout.CoralClusters)
            {
                float d = new Vector2(x - cl.x, z - cl.z).magnitude;
                mound = Mathf.Max(mound, 2.6f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(3.5f, 10f, d)));
            }
            float away = new Vector2(x, z - 16f).magnitude + (Mathf.PerlinNoise(x * 0.04f + 40f, z * 0.04f) - 0.5f) * 22f;
            h += mound - 13f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(42f, 105f, away));
            float isle = new Vector2(x - ReefIslet.x, z - ReefIslet.y).magnitude;
            return Mathf.Lerp(h, -3.4f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(30f, 55f, isle)));
        }

        static void BuildReef()
        {
            var c = NewScene("CoralReefScene", new SceneLook
            {
                shallow = new Color(0.3f, 0.95f, 0.9f), deep = new Color(0.0f, 0.36f, 0.52f), clarity = 8.5f, amp = 0.5f, tint = 0.42f, shallowFade = 4f,
                fadeStart = 110f, foamDepth = 0.28f, refraction = 0.03f,
                hour = 11f, weather = Weather.Calm, fogMul = 0.9f,
                saturation = 18f, contrast = 8f, exposure = 0.2f, bloom = 0.45f, colorFilter = new Color(0.97f, 1f, 1f)
            });
            var rng = new System.Random(11);

            Seabed(c, "Seabed_Reef", new Vector3(0, ReefFloorY, 0), 280f, 280f, 0.7f, 5, ReefShape);
            var reef = Child(c.env, "Reef");

            // coral clusters around a central lagoon (keep the boat lane at x≈0 clear)
            string[] corals = { "Coral_Branching", "Coral_Brain", "Coral_Fan", "Coral_Table" };
            Vector3[] clusters = ReefLayout.CoralClusters; // shared with gameplay (bubu on/near coral)
            foreach (var cl in clusters)
            {
                int n = 11;
                for (int i = 0; i < n; i++)
                {
                    var off = new Vector3((float)(rng.NextDouble() * 2 - 1) * 4.5f, 0, (float)(rng.NextDouble() * 2 - 1) * 4.5f);
                    var p = cl + off; p.y = SeabedY(c, p);
                    Place(corals[rng.Next(corals.Length)], reef, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.9f);
                }
                for (int i = 0; i < 2; i++)
                {
                    var p = cl + new Vector3((float)(rng.NextDouble() * 2 - 1) * 5f, 0, (float)(rng.NextDouble() * 2 - 1) * 5f); p.y = SeabedY(c, p) - 0.2f;
                    Place("Reef_Rock", reef, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.8f);
                }
                for (int i = 0; i < 4; i++)
                {
                    var p = cl + new Vector3((float)(rng.NextDouble() * 2 - 1) * 6f, 0, (float)(rng.NextDouble() * 2 - 1) * 6f); p.y = SeabedY(c, p);
                    Place("Seaweed", reef, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.7f);
                }
            }
            // rubble and weed between the mounds so the lagoon floor is not a bare sheet (no live coral outside the clusters:
            // the bubu rules read ReefLayout)
            var rubble = new System.Random(31);
            for (int i = 0; i < 90; i++)
            {
                var p = new Vector3(-36f + (float)rubble.NextDouble() * 72f, 0, -24f + (float)rubble.NextDouble() * 80f);
                if (Mathf.Abs(p.x) < 4f && p.z < 4f) continue;
                p.y = SeabedY(c, p) - 0.12f;
                bool rock = i % 3 == 0;
                Place(rock ? "Reef_Rock" : "Seaweed", reef, p, (float)rubble.NextDouble() * 360f,
                      (rock ? 0.3f : 0.6f) + (float)rubble.NextDouble() * 0.6f);
            }
            var bio1 = new Vector3(2, 0, 20); bio1.y = SeabedY(c, bio1);
            var bio2 = new Vector3(-7, 0, 31); bio2.y = SeabedY(c, bio2);
            Place("Prop_Bioreeftek", c.props, bio1, 20f);
            Place("Prop_Bioreeftek", c.props, bio2, -35f);
            var net1 = new Vector3(18, 0, 22); net1.y = SeabedY(c, net1) + 0.05f;
            var net2 = new Vector3(-20, 0, 18); net2.y = SeabedY(c, net2) + 0.05f;
            Place("Prop_GhostNet", c.props, net1, 40f, 1.4f).name = "GhostNet_A";
            Place("Prop_GhostNet", c.props, net2, -70f, 1.2f).name = "GhostNet_B";

            // conservation zone buoys (square)
            foreach (var b in new[] { new Vector3(-24, 0, -10), new Vector3(24, 0, -10), new Vector3(24, 0, 42), new Vector3(-24, 0, 42) })
            {
                var buoy = Place("Buoy_Marker", c.props, b);
                var f = buoy.AddComponent<WaveFloater>(); f.halfLength = 0.3f; f.halfWidth = 0.3f; f.draft = 0.35f; f.tiltAmount = 1f;
            }
            Trash(c, new[] { new Vector3(-6, 0, 3), new Vector3(10, 0, 8), new Vector3(-12, 0, 20), new Vector3(15, 0, 30), new Vector3(0, 0, 40) }, rng);

            // the islet beside the reef and two islands on the horizon
            Island(c, "Islet_Reef", new Vector3(ReefIslet.x, 0, ReefIslet.y), 26f, 5f, 7, rng, palmScale: 1.1f, green: 0.62f, canopy: 40);
            Island(c, "Island_Reef_North", new Vector3(120, 0, 380), 90f, 20f, 0, rng, canopy: 150);
            Island(c, "Island_Reef_West", new Vector3(-360, 0, 140), 110f, 26f, 0, rng, canopy: 170);

            // fauna: 40 swimmers budget covering all 12 Coral Reef species in their micro-habitats
            School(c, "Fish_Kembung", new Vector3(-9, -1.5f, 12), new Vector3(7, 0.6f, 6), 6, new Vector2(0.2f, 0.28f));
            School(c, "Fish_EkorKuning", new Vector3(9, -1.6f, 16), new Vector3(6, 0.6f, 6), 6, new Vector2(0.2f, 0.3f));
            School(c, "Fish_Kakap", new Vector3(-3, -1.8f, 26), new Vector3(6, 0.5f, 5), 4, new Vector2(0.35f, 0.55f));
            Vector3 Floor(float x, float z, float above) => new Vector3(x, SeabedY(c, new Vector3(x, 0, z)) + above, z);
            School(c, "Fish_Kerapu", Floor(13, 0, 1.4f), new Vector3(4, 0.4f, 4), 3, new Vector2(0.4f, 0.6f), speed: new Vector2(0.5f, 0.8f));
            School(c, "Fish_Napoleon", Floor(-14, -2, 1.6f), new Vector3(5, 0.4f, 5), 2, new Vector2(0.8f, 1.0f), speed: new Vector2(0.4f, 0.6f));
            School(c, "Fish_Cumi", new Vector3(4, -1.2f, 33), new Vector3(4, 0.4f, 3), 3, new Vector2(0.25f, 0.35f));
            School(c, "Fish_Baronang", new Vector3(-20, -1.2f, 18), new Vector3(5, 0.4f, 5), 3, new Vector2(0.24f, 0.34f));
            School(c, "Fish_Kakatua", new Vector3(20, -1.4f, 10), new Vector3(5, 0.4f, 5), 3, new Vector2(0.30f, 0.42f));
            School(c, "Fish_Kuwe", new Vector3(16, -1.3f, 28), new Vector3(6, 0.5f, 5), 2, new Vector2(0.55f, 0.78f), speed: new Vector2(1.4f, 1.9f));
            School(c, "Fish_Rajungan", Floor(-12, 8, 0.7f), new Vector3(4, 0.2f, 4), 3, new Vector2(0.28f, 0.38f), speed: new Vector2(0.35f, 0.55f));
            School(c, "Fish_LobsterPasir", Floor(8, 24, 0.7f), new Vector3(4, 0.2f, 4), 3, new Vector2(0.32f, 0.44f), speed: new Vector2(0.30f, 0.50f));
            Solo(c, "Fish_Penyu", new Vector3(0, -1.4f, 18), 0.7f, new Vector3(12, 0.5f, 12), 0.6f, 25f);
            Solo(c, "Fish_Penyu", new Vector3(-16, -1.6f, 30), 0.6f, new Vector3(10, 0.5f, 10), 0.5f, 25f);

            // boats & patrol
            var jukung = Boat(c, "Boat_Jukung", new Vector3(0, 0, -4), 10f, 3.4f, 2.2f);
            jukung.name = "KM_HARAPAN_II";
            FishingRigSetup(jukung);
            var patrol = Boat(c, "PatrolBoat_PSDKP", new Vector3(45, 0, 10), 0f, 3.8f, 1.2f);
            var mover = patrol.AddComponent<PatrolBoatMover>();
            mover.ringMaterial = RingMaterial();
            PatrolLights(mover);
            NavLight(c, jukung);
            mover.detectionRadius = 25f;
            mover.waypoints = Circle(new Vector3(0, 0, 16), 48f, 8);
            mover.periodicVisits = true; mover.offstagePoint = new Vector3(0, 0, 190);
            Traffic(c, new[] { new Vector3(26, 0, 22), new Vector3(-30, 0, 30), new Vector3(16, 0, 46), new Vector3(-18, 0, 50) },
                new Vector3(-160, 0, 90), 3, 0.6f);   // medium: reef fishing grounds
            var trawler = Boat(c, "Trawler_Pukat", new Vector3(70, 0, 60), -120f, 6.5f, 3f);
            trawler.SetActive(false); // Day-3 event — Antigravity activates it

            Marker(c, "Spawn_Boat", jukung.transform.position, 10f);
            Marker(c, "EventSpot_Trawler", new Vector3(70, 0, 60), -120f);
            Marker(c, "FishingSpot_Reef_A", new Vector3(-9, 0, 12), 0f);
            Marker(c, "FishingSpot_Reef_B", new Vector3(9, 0, 16), 0f);
            Marker(c, "ConservationZone_Center", new Vector3(0, 0, 16), 0f).transform.localScale = new Vector3(48, 1, 52);
            Marker(c, "Exit_ToDock", new Vector3(0, 0, -40f), 0f);

            Cam(c, new Vector3(-3f, 9f, -20f), new Vector3(0f, -2.5f, 14f));
            Finish(c, 0.8f);
        }

        // ------------------------------------------------------------------ OpenSeaScene

        static void BuildOpenSea()
        {
            var c = NewScene("OpenSeaScene", new SceneLook
            {
                shallow = new Color(0.12f, 0.55f, 0.78f), deep = new Color(0.01f, 0.13f, 0.32f), clarity = 2.2f, amp = 1.15f,
                fadeStart = 160f, foamDepth = 0.22f, refraction = 0.03f,
                hour = 14.5f, weather = Weather.Windy, fogMul = 0.45f,
                saturation = 12f, contrast = 10f, exposure = 0.2f, bloom = 0.4f, colorFilter = new Color(0.97f, 0.99f, 1f)
            });
            var rng = new System.Random(23);

            // distant islands on the horizon
            Island(c, "Island_A", new Vector3(-260, 0, 320), 55f, 14f, 0, rng, canopy: 90);
            Island(c, "Island_B", new Vector3(180, 0, 420), 80f, 22f, 0, rng, canopy: 150);
            Island(c, "Island_C", new Vector3(380, 0, 160), 40f, 11f, 0, rng, canopy: 60);

            School(c, "Fish_Tuna", new Vector3(12, -1.4f, 22), new Vector3(10, 0.5f, 8), 6, new Vector2(0.9f, 1.3f), speed: new Vector2(2f, 2.8f), minDepth: 0.6f);
            School(c, "Fish_Tongkol", new Vector3(-14, -1.0f, 16), new Vector3(9, 0.4f, 7), 8, new Vector2(0.4f, 0.55f), speed: new Vector2(1.8f, 2.4f), minDepth: 0.5f);
            School(c, "Fish_Cakalang", new Vector3(4, -1.1f, -6), new Vector3(8, 0.4f, 6), 6, new Vector2(0.45f, 0.65f), speed: new Vector2(1.9f, 2.5f), minDepth: 0.5f);
            School(c, "Fish_Tenggiri", new Vector3(0, -1.3f, 40), new Vector3(9, 0.4f, 7), 5, new Vector2(0.6f, 0.9f), speed: new Vector2(1.6f, 2.2f), minDepth: 0.5f);
            var dolph = School(c, "Fauna_LumbaLumba", new Vector3(-6, -0.6f, 34), new Vector3(16, 0.3f, 10), 4, new Vector2(2.0f, 2.4f), speed: new Vector2(3f, 3.6f), minDepth: 0.05f, porpoise: 0.45f, spread: 3.5f);
            dolph.anchorSpeed = 3f;
            c.dolphins.Add(dolph.gameObject);
            c.schools.Remove(dolph); // dolphins are toggled, not thinned
            Solo(c, "Fauna_PariManta", new Vector3(20, -1.2f, 8), 2.2f, new Vector3(14, 0.4f, 14), 0.9f, 22f);
            Solo(c, "Fish_HiuMartil", new Vector3(-20, -2.5f, 45), 2.4f, new Vector3(16, 0.5f, 14), 1.0f, 14f);

            var jukung = Boat(c, "Boat_Jukung", new Vector3(0, 0, 0), 5f, 3.4f, 2.2f);
            jukung.name = "KM_HARAPAN_II";
            FishingRigSetup(jukung);
            var patrol = Boat(c, "PatrolBoat_PSDKP", new Vector3(-60, 0, 30), 90f, 3.8f, 1.2f);
            var mover = patrol.AddComponent<PatrolBoatMover>();
            mover.ringMaterial = RingMaterial();
            PatrolLights(mover);
            NavLight(c, jukung);
            mover.detectionRadius = 35f;
            mover.speed = 6f;
            mover.waypoints = Circle(new Vector3(0, 0, 30), 85f, 10);
            mover.periodicVisits = true; mover.offstagePoint = new Vector3(220, 0, 160);
            Traffic(c, new[] { new Vector3(42, 0, 44), new Vector3(-48, 0, 28), new Vector3(30, 0, -42) },
                new Vector3(-200, 0, 180), 2, 0.4f);   // quiet open sea
            var trawler = Boat(c, "Trawler_Pukat", new Vector3(-110, 0, 140), 150f, 6.5f, 3f);
            trawler.SetActive(false);

            Marker(c, "Spawn_Boat", jukung.transform.position, 5f);
            Marker(c, "EventSpot_Trawler", new Vector3(-110, 0, 140), 150f);
            Marker(c, "FishingSpot_Tuna", new Vector3(12, 0, 22), 0f);
            Marker(c, "FishingSpot_Tongkol", new Vector3(-14, 0, 16), 0f);
            Marker(c, "Exit_ToDock", new Vector3(0, 0, -60f), 0f);

            Cam(c, new Vector3(-7f, 6.5f, -17f), new Vector3(2f, 0f, 22f));
            Finish(c, 0.8f);
        }


        // ------------------------------------------------------------------ SeagrassBayScene (Padang Lamun)

        const float BayFloorY = -3.4f;
        static readonly Vector2 BayIslet = new Vector2(60f, 70f);

        static float BayShape(float x, float z, float h)
        {
            float away = new Vector2(x, z - 20f).magnitude + (Mathf.PerlinNoise(x * 0.05f + 12f, z * 0.05f) - 0.5f) * 18f;
            h -= 8f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(55f, 110f, away));
            float isle = new Vector2(x - BayIslet.x, z - BayIslet.y).magnitude;
            return Mathf.Lerp(h, -2.2f, Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(26f, 48f, isle)));
        }

        static void BuildSeagrass()
        {
            var c = NewScene("SeagrassBayScene", new SceneLook
            {
                shallow = new Color(0.45f, 0.92f, 0.62f), deep = new Color(0.02f, 0.38f, 0.40f), clarity = 6.5f, amp = 0.28f, tint = 0.5f, shallowFade = 5f,
                fadeStart = 120f, foamDepth = 0.30f, refraction = 0.03f,
                hour = 8.5f, weather = Weather.Calm, fogMul = 1.0f,
                saturation = 16f, contrast = 6f, exposure = 0.25f, bloom = 0.4f, colorFilter = new Color(1f, 1f, 0.97f)
            });
            var rng = new System.Random(41);

            Seabed(c, "Seabed_Bay", new Vector3(0, BayFloorY, 0), 280f, 280f, 0.45f, 8, BayShape);
            var meadow = Child(c.env, "SeagrassMeadow");
            // a meadow of weed with a few rocks; the boat lane (x near 0, z < 4) stays clear
            for (int i = 0; i < 230; i++)
            {
                var p = new Vector3(-55f + (float)rng.NextDouble() * 110f, 0, -14f + (float)rng.NextDouble() * 95f);
                if (Mathf.Abs(p.x) < 4f && p.z < 4f) continue;
                p.y = SeabedY(c, p) - 0.05f;
                bool rock = i % 11 == 0;
                Place(rock ? "Reef_Rock" : "Seaweed", meadow, p, (float)rng.NextDouble() * 360f,
                      rock ? 0.4f + (float)rng.NextDouble() * 0.7f : 0.8f + (float)rng.NextDouble() * 0.9f);
            }
            Island(c, "Islet_Bay", new Vector3(BayIslet.x, 0, BayIslet.y), 30f, 5.5f, 9, rng, palmScale: 1.2f, green: 0.7f, canopy: 55);
            Island(c, "Island_Bay_North", new Vector3(-90, 0, 360), 100f, 22f, 0, rng, canopy: 160);
            Island(c, "Island_Bay_East", new Vector3(340, 0, 200), 80f, 17f, 0, rng, canopy: 120);
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(BayIslet.x - 28f + i * 9f, 0, BayIslet.y - 32f + (i % 2) * 5f); p.y = Mathf.Min(SeabedY(c, p), 0.05f) - 0.04f;
                Place("Prop_Mangrove", c.env, p, (float)rng.NextDouble() * 360f, 0.8f + (float)rng.NextDouble() * 0.4f);
            }
            Trash(c, new[] { new Vector3(-8, 0, 8), new Vector3(12, 0, 20), new Vector3(-16, 0, 30) }, rng);

            School(c, "Fish_Baronang", new Vector3(-12, -1.2f, 14), new Vector3(7, 0.4f, 6), 8, new Vector2(0.24f, 0.34f));
            School(c, "Fish_Kembung", new Vector3(10, -1.3f, 20), new Vector3(7, 0.5f, 6), 7, new Vector2(0.2f, 0.28f));
            School(c, "Fish_EkorKuning", new Vector3(-4, -1.5f, 30), new Vector3(6, 0.5f, 5), 5, new Vector2(0.2f, 0.3f));
            School(c, "Fish_Cumi", new Vector3(14, -1.1f, 32), new Vector3(4, 0.4f, 3), 3, new Vector2(0.25f, 0.35f));
            School(c, "Fish_Kakap", new Vector3(-16, -1.6f, 26), new Vector3(5, 0.5f, 5), 3, new Vector2(0.35f, 0.5f));
            Vector3 Floor(float x, float z, float above) => new Vector3(x, SeabedY(c, new Vector3(x, 0, z)) + above, z);
            School(c, "Fish_Kerapu", Floor(8, 10, 1.0f), new Vector3(4, 0.3f, 4), 2, new Vector2(0.4f, 0.55f), speed: new Vector2(0.5f, 0.8f));
            School(c, "Fish_Rajungan", Floor(-8, 6, 0.5f), new Vector3(4, 0.2f, 4), 3, new Vector2(0.28f, 0.38f), speed: new Vector2(0.35f, 0.55f));
            Solo(c, "Fish_Penyu", new Vector3(-2, -1.3f, 24), 0.7f, new Vector3(12, 0.5f, 12), 0.6f, 25f);

            var jukung = Boat(c, "Boat_Jukung", new Vector3(0, 0, -4), 10f, 3.4f, 2.2f);
            jukung.name = "KM_HARAPAN_II";
            FishingRigSetup(jukung);
            var patrol = Boat(c, "PatrolBoat_PSDKP", new Vector3(-48, 0, 24), 90f, 3.8f, 1.2f);
            var mover = patrol.AddComponent<PatrolBoatMover>();
            mover.ringMaterial = RingMaterial();
            PatrolLights(mover);
            NavLight(c, jukung);
            mover.detectionRadius = 22f;
            mover.waypoints = Circle(new Vector3(0, 0, 22), 42f, 8);
            mover.periodicVisits = true; mover.offstagePoint = new Vector3(0, 0, 190);
            Traffic(c, new[] { new Vector3(30, 0, 26), new Vector3(-30, 0, 38) }, new Vector3(-160, 0, 90), 2, 0.4f);
            var trawler = Boat(c, "Trawler_Pukat", new Vector3(80, 0, 40), -120f, 6.5f, 3f);
            trawler.SetActive(false);

            Marker(c, "Spawn_Boat", jukung.transform.position, 10f);
            Marker(c, "EventSpot_Trawler", new Vector3(80, 0, 40), -120f);
            Marker(c, "FishingSpot_Bay_A", new Vector3(-12, 0, 14), 0f);
            Marker(c, "FishingSpot_Bay_B", new Vector3(10, 0, 20), 0f);
            Marker(c, "Exit_ToDock", new Vector3(0, 0, -40f), 0f);

            Cam(c, new Vector3(-4f, 8f, -18f), new Vector3(0f, -2f, 16f));
            Finish(c, 0.8f);
        }

        // ------------------------------------------------------------------ DeepTrenchScene (Palung Dalam)

        static void BuildDeepTrench()
        {
            var c = NewScene("DeepTrenchScene", new SceneLook
            {
                shallow = new Color(0.08f, 0.46f, 0.74f), deep = new Color(0.0f, 0.10f, 0.28f), clarity = 1.8f, amp = 1.45f,
                fadeStart = 190f, foamDepth = 0.2f, refraction = 0.03f,
                hour = 17.0f, weather = Weather.Windy, fogMul = 0.4f,
                saturation = 18f, contrast = 10f, exposure = 0.55f, bloom = 0.5f, colorFilter = new Color(1f, 0.97f, 0.93f)
            });
            var rng = new System.Random(57);

            Island(c, "Island_Trench_A", new Vector3(300, 0, 300), 70f, 20f, 0, rng, canopy: 110);
            Island(c, "Island_Trench_B", new Vector3(-320, 0, 220), 60f, 16f, 0, rng, canopy: 90);
            Island(c, "Spire_Trench_A", new Vector3(70, 0, 120), 16f, 22f, 0, rng, canopy: 0);   // sea stacks: the trench is marked by rock spires
            Island(c, "Spire_Trench_B", new Vector3(-85, 0, 150), 12f, 18f, 0, rng, canopy: 0);

            School(c, "Fish_Tuna", new Vector3(10, -2.4f, 26), new Vector3(10, 0.8f, 8), 6, new Vector2(1.0f, 1.4f), speed: new Vector2(2.2f, 3.0f), minDepth: 0.8f);
            School(c, "Fish_Tenggiri", new Vector3(-12, -1.8f, 20), new Vector3(9, 0.6f, 7), 5, new Vector2(0.65f, 0.95f), speed: new Vector2(1.8f, 2.4f), minDepth: 0.6f);
            School(c, "Fish_Cakalang", new Vector3(6, -1.6f, 8), new Vector3(8, 0.5f, 6), 6, new Vector2(0.45f, 0.65f), speed: new Vector2(1.9f, 2.5f), minDepth: 0.5f);
            School(c, "Fish_Tongkol", new Vector3(-16, -1.4f, 36), new Vector3(9, 0.5f, 7), 6, new Vector2(0.4f, 0.55f), speed: new Vector2(1.8f, 2.4f), minDepth: 0.5f);
            School(c, "Fish_Kuwe", new Vector3(20, -1.8f, 40), new Vector3(7, 0.6f, 6), 3, new Vector2(0.6f, 0.85f), speed: new Vector2(1.5f, 2.1f), minDepth: 0.6f);
            Solo(c, "Fauna_PariManta", new Vector3(24, -2.2f, 14), 2.4f, new Vector3(16, 0.6f, 16), 0.9f, 22f);
            Solo(c, "Fish_HiuMartil", new Vector3(-22, -4.0f, 50), 2.6f, new Vector3(18, 0.8f, 16), 1.0f, 14f);

            var jukung = Boat(c, "Boat_Jukung", new Vector3(0, 0, 0), 5f, 3.4f, 2.2f);
            jukung.name = "KM_HARAPAN_II";
            FishingRigSetup(jukung);
            var patrol = Boat(c, "PatrolBoat_PSDKP", new Vector3(-70, 0, 40), 90f, 3.8f, 1.2f);
            var mover = patrol.AddComponent<PatrolBoatMover>();
            mover.ringMaterial = RingMaterial();
            PatrolLights(mover);
            NavLight(c, jukung);
            mover.detectionRadius = 38f;
            mover.speed = 6.5f;
            mover.waypoints = Circle(new Vector3(0, 0, 36), 95f, 10);
            mover.periodicVisits = true; mover.offstagePoint = new Vector3(240, 0, 170);
            var trawler = Boat(c, "Trawler_Pukat", new Vector3(-120, 0, 150), 150f, 6.5f, 3f);
            trawler.SetActive(false);

            Marker(c, "Spawn_Boat", jukung.transform.position, 5f);
            Marker(c, "EventSpot_Trawler", new Vector3(-120, 0, 150), 150f);
            Marker(c, "FishingSpot_Trench_A", new Vector3(10, 0, 26), 0f);
            Marker(c, "FishingSpot_Trench_B", new Vector3(-12, 0, 20), 0f);
            Marker(c, "Exit_ToDock", new Vector3(0, 0, -60f), 0f);

            Cam(c, new Vector3(-7f, 6.5f, -17f), new Vector3(2f, 0f, 22f));
            Finish(c, 0.8f);
        }

        // ------------------------------------------------------------------ placement helpers

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static GameObject Place(string prefab, Transform parent, Vector3 pos, float yaw = 0f, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{DLPrefabBuilder.PrefabsRoot}/{prefab}.prefab");
            if (asset == null) throw new System.Exception($"Prefab missing: {prefab} (run 'Dermaga Lestari/2 Build Prefabs')");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        static Light PointLight(string name, Transform parent, Vector3 worldPos, Color color, float range, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = worldPos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color; l.range = range; l.intensity = intensity;
            l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>Night light on the jukung's mandatory nav-light mast (driven by DayNightLighting).</summary>
        static void NavLight(Ctx c, GameObject boat)
        {
            foreach (var t in boat.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Boat_NavLight") continue;
                var r = t.GetComponent<Renderer>();
                Vector3 p = r != null ? r.bounds.center + Vector3.up * (r.bounds.extents.y + 0.1f) : t.position + Vector3.up * 0.2f;
                var l = PointLight("NavLight_Point", t, p, new Color(1f, 0.92f, 0.75f), 7f, 0f);
                l.enabled = false;
                c.lamps.Add(l);
                return;
            }
        }

        /// <summary>Warm point lights at every lamp head of Dock_Pier (clusters of the M_LampGlow sub-mesh).</summary>
        static void PierLamps(Ctx c)
        {
            var root = Child(c.env, "PierLampLights");
            foreach (var mf in c.env.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.name != "Dock_Lamps") continue;
                var mr = mf.GetComponent<MeshRenderer>();
                var mesh = mf.sharedMesh;
                int sub = System.Array.FindIndex(mr.sharedMaterials, m => m != null && m.name == "M_LampGlow");
                if (sub < 0 || mesh == null) continue;
                var verts = mesh.vertices; var idx = mesh.GetIndices(sub);
                var sums = new List<Vector3>(); var counts = new List<int>();
                foreach (int i in idx)
                {
                    var w = mf.transform.TransformPoint(verts[i]);
                    int k = -1;
                    for (int j = 0; j < sums.Count; j++) if ((sums[j] / counts[j] - w).sqrMagnitude < 0.64f) { k = j; break; }
                    if (k < 0) { sums.Add(w); counts.Add(1); } else { sums[k] += w; counts[k]++; }
                }
                for (int i = 0; i < sums.Count; i++)
                {
                    var l = PointLight("PierLamp_" + i, root, sums[i] / counts[i] - Vector3.up * 0.2f, new Color(1f, 0.78f, 0.48f), 9f, 0f);
                    l.enabled = false;
                    c.lamps.Add(l);
                }
            }
        }

        /// <summary>Red/blue point lights on the PSDKP light bar (blinked by PatrolBoatMover).</summary>
        static void PatrolLights(PatrolBoatMover m)
        {
            var b = new Bounds(); bool init = false;
            foreach (var r in m.GetComponentsInChildren<Renderer>()) { if (!init) { b = r.bounds; init = true; } else b.Encapsulate(r.bounds); }
            Vector3 top = new Vector3(b.center.x, b.max.y + 0.1f, b.center.z);
            m.redLight = PointLight("LightBar_Red", m.transform, top - m.transform.right * 0.35f, new Color(1f, 0.1f, 0.08f), 14f, 3f);
            m.blueLight = PointLight("LightBar_Blue", m.transform, top + m.transform.right * 0.35f, new Color(0.15f, 0.3f, 1f), 14f, 3f);
            if (!m.lightsOn) { m.redLight.enabled = false; m.blueLight.enabled = false; }
        }

        /// <summary>Put <paramref name="item"/> at a boat-local XZ spot, resting on whatever surface of <paramref name="boat"/> is there.</summary>
        static void DropOnto(GameObject boat, Transform item, Vector3 localXZ, float localYaw)
        {
            var temp = new List<MeshCollider>();
            foreach (var mf in boat.GetComponentsInChildren<MeshFilter>(true))
                if (!mf.transform.IsChildOf(item)) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc); }
            Physics.SyncTransforms();
            Vector3 top = boat.transform.TransformPoint(new Vector3(localXZ.x, 10f, localXZ.z));
            float y = boat.transform.position.y;
            float best = float.NegativeInfinity;
            foreach (var mc in temp)
                if (mc.Raycast(new Ray(top, Vector3.down), out var hit, 30f) && hit.point.y > best) best = hit.point.y;
            if (!float.IsNegativeInfinity(best)) y = best;
            foreach (var mc in temp) Object.DestroyImmediate(mc);
            item.position = new Vector3(top.x, y, top.z);
            item.rotation = boat.transform.rotation * Quaternion.Euler(0f, localYaw, 0f);
        }

        static void NoShadowCast(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        static GameObject Boat(Ctx c, string prefab, Vector3 pos, float yaw, float halfLength, float halfWidth)
        {
            var go = Place(prefab, c.boats, pos, yaw);
            var f = go.AddComponent<WaveFloater>();
            f.halfLength = halfLength; f.halfWidth = halfWidth; f.draft = 0.05f;
            return go;
        }

        static void Trash(Ctx c, Vector3[] pts, System.Random rng)
        {
            var root = Child(c.props, "FloatingTrash");
            for (int i = 0; i < pts.Length; i++)
            {
                var t = Place("Trash", root, pts[i], (float)rng.NextDouble() * 360f, 1.6f);
                t.name = "Trash_" + i;
                var f = t.AddComponent<WaveFloater>(); f.halfLength = 0.2f; f.halfWidth = 0.2f; f.draft = 0.1f; f.tiltAmount = 1f;
            }
        }

        static FishSchool School(Ctx c, string prefab, Vector3 center, Vector3 extents, int count, Vector2 size,
                                 Vector2? speed = null, float minDepth = 0.4f, float porpoise = 0f, float spread = 2.2f)
        {
            var go = new GameObject("School_" + prefab.Replace("Fish_", "").Replace("Fauna_", ""));
            go.transform.SetParent(c.fauna, false);
            go.transform.position = center;
            var s = go.AddComponent<FishSchool>();
            s.fishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DLPrefabBuilder.PrefabsRoot}/{prefab}.prefab");
            s.maxCount = count; s.extents = extents; s.sizeRange = size; s.spread = spread;
            s.speedRange = speed ?? new Vector2(0.9f, 1.5f);
            s.minDepth = minDepth; s.porpoise = porpoise;

            // pre-place the fish so the scene reads correctly in edit mode too
            var rng = new System.Random(prefab.GetHashCode() ^ count);
            float yaw0 = (float)rng.NextDouble() * 360f;
            for (int i = 0; i < count; i++)
            {
                var lp = new Vector3((float)(rng.NextDouble() * 2 - 1) * Mathf.Min(spread * 1.3f, extents.x),
                                     (float)(rng.NextDouble() * 2 - 1) * extents.y * 0.6f,
                                     (float)(rng.NextDouble() * 2 - 1) * Mathf.Min(spread * 1.3f, extents.z));
                float sc = Mathf.Lerp(size.x, size.y, (float)rng.NextDouble());
                var fish = Place(prefab, go.transform, center + lp, yaw0 + (float)(rng.NextDouble() * 30 - 15), sc);
                fish.name = prefab + "_" + i;
                if (!c.name.StartsWith("CoralReef")) NoShadowCast(fish); // only the clear reef shows fish shadows on sand
                var sw = fish.AddComponent<FishSwimmer>();
                sw.speed = Mathf.Lerp(s.speedRange.x, s.speedRange.y, (float)rng.NextDouble());
                sw.porpoise = porpoise; sw.minDepth = minDepth;
                if (prefab.Contains("Lumba")) sw.swingDegrees = 14f;
            }
            c.schools.Add(s);
            return s;
        }

        static void Solo(Ctx c, string prefab, Vector3 pos, float scale, Vector3 home, float speed, float swing)
        {
            var go = Place(prefab, c.fauna, pos, 0f, scale);
            var sw = go.AddComponent<FishSwimmer>();
            sw.homeExtents = home; sw.speed = speed; sw.swingDegrees = swing; sw.turnRate = 1.2f; sw.beatsPerMetre = 0.6f;
        }

        static GameObject Marker(Ctx c, string name, Vector3 pos, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(c.markers, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            return go;
        }

        static void Cam(Ctx c, Vector3 pos, Vector3 lookAt)
        {
            c.cam.transform.position = pos;
            c.cam.transform.rotation = Quaternion.LookRotation(lookAt - pos, Vector3.up);
        }

        static Vector3[] Circle(Vector3 center, float r, int n)
        {
            var pts = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                pts[i] = center + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            }
            return pts;
        }

        // ------------------------------------------------------------------ generated terrain

        static readonly Dictionary<string, MeshCollider> _seabeds = new Dictionary<string, MeshCollider>();

        /// <summary>Sand seabed heightfield. shape(worldX, worldZ, height) may reshape it (coral mounds, drop-off).</summary>
        static void Seabed(Ctx c, string name, Vector3 center, float sizeX, float sizeZ, float bumps, int seed,
                           System.Func<float, float, float, float> shape = null)
        {
            int res = 96;
            var path = $"{GenRoot}/{name}.asset";
            DLMaterialBuilder.EnsureFolder(GenRoot);
            var mesh = new Mesh { name = name };
            var v = new Vector3[(res + 1) * (res + 1)];
            var uv = new Vector2[v.Length];
            float ox = seed * 17.3f, oz = seed * 9.1f;
            for (int z = 0; z <= res; z++)
            for (int x = 0; x <= res; x++)
            {
                float px = (x / (float)res - 0.5f) * sizeX, pz = (z / (float)res - 0.5f) * sizeZ;
                float h = (Mathf.PerlinNoise((px + ox) * 0.035f, (pz + oz) * 0.035f) - 0.5f) * 2f * bumps
                        + (Mathf.PerlinNoise((px + ox) * 0.15f, (pz + oz) * 0.15f) - 0.5f) * 0.35f;
                if (shape != null) h = shape(px + center.x, pz + center.z, h + center.y) - center.y;
                // edges fall away so the plane never shows a lip
                float ex = Mathf.Abs(x / (float)res - 0.5f) * 2f, ez = Mathf.Abs(z / (float)res - 0.5f) * 2f;
                h -= Mathf.Pow(Mathf.Max(ex, ez), 6f) * 6f;
                v[z * (res + 1) + x] = new Vector3(px, h, pz);
                uv[z * (res + 1) + x] = new Vector2(px / 6f, pz / 6f);
            }
            var tris = new int[res * res * 6]; int ti = 0;
            for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                int i = z * (res + 1) + x;
                tris[ti++] = i; tris[ti++] = i + res + 1; tris[ti++] = i + 1;
                tris[ti++] = i + 1; tris[ti++] = i + res + 1; tris[ti++] = i + res + 2;
            }
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tris;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(c.env, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_Sand.mat");
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            _seabeds[c.name] = mc;
        }

        static float SeabedY(Ctx c, Vector3 p)
        {
            Physics.SyncTransforms();
            if (_seabeds.TryGetValue(c.name, out var mc) && mc != null &&
                mc.Raycast(new Ray(new Vector3(p.x, 100f, p.z), Vector3.down), out var hit, 300f))
                return hit.point.y;
            return -3f;
        }

        /// <summary>Sand dome with a green cap, forest clumps and palms. green = share of the radius that is vegetated.</summary>
        static void Island(Ctx c, string name, Vector3 center, float radius, float height, int palms, System.Random rng,
                           bool beachSkirt = false, float palmScale = 2.2f, float green = 0.72f, int canopy = 0)
        {
            int rings = 20, segs = 40;
            var path = $"{GenRoot}/{name}.asset";
            DLMaterialBuilder.EnsureFolder(GenRoot);
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            verts.Add(new Vector3(0, height, 0)); uvs.Add(Vector2.zero);
            float seed = (float)rng.NextDouble() * 100f;
            for (int r = 1; r <= rings; r++)
            {
                float t = r / (float)rings;
                for (int s = 0; s < segs; s++)
                {
                    float a = s / (float)segs * Mathf.PI * 2f;
                    float wobble = 1f + 0.25f * (Mathf.PerlinNoise(Mathf.Cos(a) * 1.5f + seed, Mathf.Sin(a) * 1.5f + seed) - 0.5f);
                    float rr = t * radius * wobble;
                    float h = height * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(t * Mathf.PI * 0.5f)), 1.6f) - t * t * 4f
                              + (Mathf.PerlinNoise(Mathf.Cos(a) * rr * 0.1f + seed, Mathf.Sin(a) * rr * 0.1f) - 0.5f) * height * 0.2f * (1 - t);
                    // beach skirt: the foot of the hill stays dry sand (y 0.9) and only the outer 10% slopes into the sea.
                    // Without it the sea ran in a channel between the village beach and the hill (tester 2026-11-30).
                    if (beachSkirt) h = Mathf.Max(h, Mathf.Lerp(0.9f, -1.5f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.96f, 1f, t))));
                    verts.Add(new Vector3(Mathf.Cos(a) * rr, h, Mathf.Sin(a) * rr));
                    uvs.Add(new Vector2(Mathf.Cos(a) * rr / 6f, Mathf.Sin(a) * rr / 6f));
                }
            }
            for (int s = 0; s < segs; s++) { tris.Add(0); tris.Add(1 + (s + 1) % segs); tris.Add(1 + s); }
            for (int r = 1; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a0 = 1 + (r - 1) * segs + s, a1 = 1 + (r - 1) * segs + (s + 1) % segs;
                int b0 = 1 + r * segs + s, b1 = 1 + r * segs + (s + 1) % segs;
                tris.Add(a0); tris.Add(a1); tris.Add(b0);
                tris.Add(a1); tris.Add(b1); tris.Add(b0);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            mesh = SaveMesh(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(c.env, false);
            go.transform.position = center;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var imr = go.AddComponent<MeshRenderer>();
            imr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_Sand.mat");
            imr.shadowCastingMode = ShadowCastingMode.Off;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);

            // green cap, forest clumps and palms so the islands read as tropical at distance
            var cap = Object.Instantiate(mesh); cap.name = name + "_Cap";
            var cv = cap.vertices;
            // Same footprint as the sand; the inner part sits 0.25 m above it and the rim sinks under the sand, so the green
            // patch ends in a ragged natural line. (It used to be shrunk to 72%, which buried it: bare hills, 2026-12-01.)
            for (int i = 0; i < cv.Length; i++)
            {
                float tt = i == 0 ? 0f : ((i - 1) / segs + 1) / (float)rings;
                float edge = tt + 0.08f * (Mathf.PerlinNoise(cv[i].x * 0.08f + seed, cv[i].z * 0.08f) - 0.5f);
                cv[i].y += Mathf.Lerp(0.25f, -1.2f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(green - 0.05f, green + 0.05f, edge)));
            }
            cap.vertices = cv; cap.RecalculateNormals(); cap.RecalculateBounds();
            cap = SaveMesh(cap, $"{GenRoot}/{name}_Cap.asset");
            var capGo = new GameObject(name + "_Vegetation");
            capGo.transform.SetParent(go.transform, false);
            capGo.AddComponent<MeshFilter>().sharedMesh = cap;
            capGo.AddComponent<MeshRenderer>().sharedMaterial = ForestMaterial("DL_ForestFloor", new Color(0.27f, 0.47f, 0.2f));
            GameObjectUtility.SetStaticEditorFlags(capGo, StaticEditorFlags.BatchingStatic);

            // plant everything on the real surface (a formula ignored the noise, so palms floated above the hills)
            var sandCol = go.AddComponent<MeshCollider>(); sandCol.sharedMesh = mesh;
            var capCol = capGo.AddComponent<MeshCollider>(); capCol.sharedMesh = cap;
            Physics.SyncTransforms();
            float Ground(float x, float z)
            {
                var ray = new Ray(new Vector3(x, 300f, z), Vector3.down);
                float y = float.MinValue;
                if (sandCol.Raycast(ray, out var hit, 600f)) y = hit.point.y;
                if (capCol.Raycast(ray, out var hit2, 600f)) y = Mathf.Max(y, hit2.point.y);
                return y;
            }

            var leafDark = ForestMaterial("DL_ForestDark", new Color(0.13f, 0.34f, 0.16f));
            var leafLight = ForestMaterial("DL_ForestLight", new Color(0.24f, 0.46f, 0.18f));
            var clump = CanopyMesh();
            float clumpSize = Mathf.Clamp(radius * 0.075f, 2.2f, 9f);
            for (int i = 0; i < canopy; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float rr = radius * (green - 0.04f) * Mathf.Sqrt((float)rng.NextDouble());
                float x = center.x + Mathf.Cos(a) * rr, z = center.z + Mathf.Sin(a) * rr;
                float y = Ground(x, z);
                if (y < 0.5f) continue;
                float s = clumpSize * (0.6f + 0.8f * (float)rng.NextDouble());
                var tree = new GameObject("Canopy");
                tree.transform.SetParent(go.transform, false);
                tree.transform.SetPositionAndRotation(new Vector3(x, y + s * 0.1f, z), Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f));
                tree.transform.localScale = new Vector3(s, s * (0.65f + 0.3f * (float)rng.NextDouble()), s);
                tree.AddComponent<MeshFilter>().sharedMesh = clump;
                var tr = tree.AddComponent<MeshRenderer>();
                tr.sharedMaterial = i % 3 == 0 ? leafLight : leafDark;
                tr.shadowCastingMode = ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(tree, StaticEditorFlags.BatchingStatic);
            }
            for (int i = 0, placed = 0; i < palms * 8 && placed < palms; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, rr = radius * (0.35f + 0.4f * (float)rng.NextDouble());
                float x = center.x + Mathf.Cos(a) * rr, z = center.z + Mathf.Sin(a) * rr;
                float y = Ground(x, z);
                if (y < 0.4f) continue;
                Place("Palm", go.transform, new Vector3(x, y - 0.2f, z), (float)rng.NextDouble() * 360f, palmScale);
                placed++;
            }
            Object.DestroyImmediate(sandCol);
            Object.DestroyImmediate(capCol);
        }

        static Material ForestMaterial(string name, Color color)
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_Bush.mat");
            var m = LoadOrCreate($"{EnvRoot}/{name}.mat", () => new Material(source));
            m.SetColor("_BaseColor", color);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Lumpy 42-vertex blob for distant tree crowns (hundreds are merged, so it stays tiny).</summary>
        static Mesh CanopyMesh()
        {
            float p = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1)
            };
            for (int i = 0; i < v.Count; i++) v[i] = v[i].normalized;
            int[] faces =
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
            };
            var mids = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? a * 1000L + b : b * 1000L + a;
                if (mids.TryGetValue(key, out int m)) return m;
                v.Add(((v[a] + v[b]) * 0.5f).normalized);
                return mids[key] = v.Count - 1;
            }
            var tris = new List<int>();
            for (int i = 0; i < faces.Length; i += 3)
            {
                int a = faces[i], b = faces[i + 1], cc = faces[i + 2];
                int ab = Mid(a, b), bc = Mid(b, cc), ca = Mid(cc, a);
                tris.AddRange(new[] { a, ab, ca, b, bc, ab, cc, ca, bc, ab, bc, ca });
            }
            var r = new System.Random(9);
            var uv = new Vector2[v.Count];
            for (int i = 0; i < v.Count; i++) { v[i] *= 0.5f * (0.75f + 0.5f * (float)r.NextDouble()); uv[i] = new Vector2(v[i].x, v[i].z); }
            var mesh = new Mesh { name = "Canopy_Blob" };
            mesh.SetVertices(v); mesh.SetTriangles(tris, 0); mesh.uv = uv;
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return SaveMesh(mesh, $"{GenRoot}/Canopy_Blob.asset");
        }

        /// <summary>Height of the generated ground at (x, z), through temporary mesh colliders removed again by Dispose.</summary>
        sealed class GroundProbe : System.IDisposable
        {
            readonly List<MeshCollider> cols = new List<MeshCollider>();
            readonly RaycastHit[] hits = new RaycastHit[16];
            public GroundProbe(Transform root, params string[] prefixes)
            {
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null || mf.name.EndsWith("_Vegetation")) continue;
                    bool match = false;
                    for (var t = mf.transform; t != null && t != root; t = t.parent)
                        foreach (var pre in prefixes) if (t.name.StartsWith(pre)) match = true;
                    if (!match) continue;
                    var mc = mf.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    cols.Add(mc);
                }
                Physics.SyncTransforms();
            }
            public float Y(float x, float z)
            {
                float best = -50f;
                int n = Physics.RaycastNonAlloc(new Vector3(x, 60f, z), Vector3.down, hits, 120f);
                for (int i = 0; i < n; i++)
                    if (hits[i].collider is MeshCollider mc && cols.Contains(mc) && hits[i].point.y > best) best = hits[i].point.y;
                return best;
            }
            public void Dispose() { foreach (var mc in cols) if (mc != null) Object.DestroyImmediate(mc); cols.Clear(); }
        }

        /// <summary>Fishing-village life on the dock beach (tester 2026-12-01: "background dermaga agak kosong"): boats pulled
        /// up on the sand, salted-fish drying racks, gear piles, bushes along the foot of the hill, palms up the green slope.</summary>
        static void DockVillageLife(Ctx c, GroundProbe probe, System.Random rng)
        {
            var root = Child(c.env, "VillageLife");
            Vector3 On(float x, float z, float sink = 0f) => new Vector3(x, probe.Y(x, z) - sink, z);

            // boats pulled up on the beach, bow toward land, resting a little tilted
            void Beached(string prefab, float x, float z, float yaw, float roll)
            {
                // rest on the highest sand under the hull (bow, middle, stern), sunk a hand's width
                var fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 1.8f;
                float y = Mathf.Max(probe.Y(x, z), Mathf.Max(probe.Y(x + fwd.x, z + fwd.z), probe.Y(x - fwd.x, z - fwd.z)));
                var b = Place(prefab, root, new Vector3(x, y - 0.12f, z), yaw);
                b.transform.rotation = Quaternion.Euler(0f, yaw, roll);
                b.name = prefab + "_Beached";
            }
            Beached("Boat_PerahuPancing", 20.5f, -6.5f, 128f, 5f);
            Beached("Boat_PerahuJaring", -22.5f, -3.0f, 58f, -6f);
            Beached("Boat_PerahuPancing", -26f, -10f, 82f, 4f);

            // salted-fish drying racks (jemuran ikan asin), a common sight in Indonesian fishing villages
            DryingRack(root, On(19.5f, -21f), 8f, rng);
            DryingRack(root, On(-13f, -8.5f), 4f, rng);
            DryingRack(root, On(5.5f, -28f), -6f, rng);
            DryingRack(root, On(-26f, -27f), 80f, rng);

            // gear piles next to the TPI and by the beached boats
            for (int i = 0; i < 3; i++)
                Place("Gear_BubuLipat", root, On(15.8f, -12.4f) + new Vector3(0f, i * 0.42f, 0f), 15f + i * 25f, 0.9f).name = "Pile_BubuLipat_" + i;
            Place("Gear_BubuLipat", root, On(-24.5f, -6.5f), 70f, 0.85f).name = "Pile_BubuLipat_3";
            Place("Buoy_Marker", root, On(17.2f, -5.2f, 0.25f), 0f, 0.8f).transform.rotation = Quaternion.Euler(80f, 30f, 0f);
            Place("Buoy_Marker", root, On(18.1f, -5.9f, 0.25f), 0f, 0.8f).transform.rotation = Quaternion.Euler(85f, 140f, 0f);
            Place("Buoy_Marker", root, On(-21.3f, -6.4f, 0.25f), 0f, 0.8f).transform.rotation = Quaternion.Euler(80f, 260f, 0f);
            Place("Prop_SortingTable", root, On(16.85f, -16.5f), 90f).name = "Village_SortingTable";

            // bushes: a band along the foot of the hill and small clumps beside the houses
            // nothing green may grow through a house, a drying rack or a boat (user 2026-12-07, seen with the free camera)
            var solid = new List<Bounds>();
            void Solid(Transform t)
            {
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return;
                var box = rs[0].bounds;
                foreach (var r in rs) box.Encapsulate(r.bounds);
                solid.Add(box);
            }
            foreach (Transform t in c.env) if (t.name.StartsWith("Bldg_")) Solid(t);
            foreach (Transform t in root) Solid(t);

            var bush = BushMesh();
            var bushMat = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_Bush.mat");
            void Bush(float x, float z, float size)
            {
                float y = probe.Y(x, z);
                if (y < 0.6f) return;
                var turn = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                var scale = new Vector3(size * (0.9f + (float)rng.NextDouble() * 0.4f), size * (0.55f + (float)rng.NextDouble() * 0.3f), size);
                float reach = 1.16f * Mathf.Max(scale.x, scale.z);   // horizontal radius of the blob mesh
                for (int step = 0; step < 60; step++)
                {
                    int hit = solid.FindIndex(b => x + reach > b.min.x && x - reach < b.max.x && z + reach > b.min.z && z - reach < b.max.z);
                    if (hit < 0) break;
                    var away = new Vector2(x - solid[hit].center.x, z - solid[hit].center.z);
                    away = away.sqrMagnitude < 0.01f ? Vector2.down : away.normalized;
                    x += away.x * 0.25f; z += away.y * 0.25f;
                }
                y = probe.Y(x, z);
                var go = new GameObject("Bush");
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(new Vector3(x, y - 0.1f * size, z), turn);
                go.transform.localScale = scale;
                go.AddComponent<MeshFilter>().sharedMesh = bush;
                go.AddComponent<MeshRenderer>().sharedMaterial = bushMat;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }
            for (int i = 0; i < 46; i++) Bush(-30f + (float)rng.NextDouble() * 60f, -38f - (float)rng.NextDouble() * 9f, 1.2f + (float)rng.NextDouble() * 1.4f);
            float[,] clumps = { { 4.5f, -20f }, { 19f, -21f }, { -1.5f, -19.5f }, { -13.5f, -21f }, { -25f, -21f }, { 27f, -27f },
                                { -24f, -30f }, { 7f, -27.5f }, { -9f, -33f } };
            for (int i = 0; i < clumps.GetLength(0); i++)
                for (int k = 0; k < 3; k++)
                    Bush(clumps[i, 0] + (float)rng.NextDouble() * 2f - 1f, clumps[i, 1] + (float)rng.NextDouble() * 2f - 1f, 0.6f + (float)rng.NextDouble() * 0.6f);

            // palms up the hill in the part the dock camera sees (the hill showed only a few)
            for (int i = 0, placed = 0; i < 200 && placed < 26; i++)
            {
                float x = -58f + (float)rng.NextDouble() * 116f, z = -44f - (float)rng.NextDouble() * 50f;
                float y = probe.Y(x, z);
                if (y < 1.6f) continue;
                Place("Palm", root, new Vector3(x, y - 0.1f, z), (float)rng.NextDouble() * 360f, 1.0f + (float)rng.NextDouble() * 0.5f);
                placed++;
            }
        }

        /// <summary>Bamboo rack on four legs with rows of split fish drying in the sun.</summary>
        static void DryingRack(Transform parent, Vector3 pos, float yaw, System.Random rng)
        {
            var rack = new GameObject("DryingRack");
            rack.transform.SetParent(parent, false);
            rack.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var bamboo = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_Bamboo.mat");
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_Straw.mat");
            var fish = AssetDatabase.LoadAssetAtPath<Material>($"{DLMaterialBuilder.MaterialsRoot}/M_FishKembung.mat");
            void Box(string n, Vector3 lp, Vector3 size, Material m, float rotY = 0f)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                b.name = n;
                b.transform.SetParent(rack.transform, false);
                b.transform.localPosition = lp; b.transform.localRotation = Quaternion.Euler(0f, rotY, 0f); b.transform.localScale = size;
                b.GetComponent<MeshRenderer>().sharedMaterial = m;
                GameObjectUtility.SetStaticEditorFlags(b, StaticEditorFlags.BatchingStatic);
            }
            const float w = 2.6f, d = 1.1f, h = 0.85f;
            for (int i = 0; i < 4; i++)
                Box("Leg", new Vector3((i % 2 == 0 ? -1 : 1) * w * 0.46f, h * 0.5f, (i < 2 ? -1 : 1) * d * 0.42f), new Vector3(0.07f, h, 0.07f), bamboo);
            Box("Rail_A", new Vector3(0f, h, -d * 0.42f), new Vector3(w, 0.06f, 0.06f), bamboo);
            Box("Rail_B", new Vector3(0f, h, d * 0.42f), new Vector3(w, 0.06f, 0.06f), bamboo);
            Box("Mat", new Vector3(0f, h + 0.035f, 0f), new Vector3(w * 0.96f, 0.02f, d * 0.9f), mat);
            for (int r = 0; r < 3; r++)
                for (int k = 0; k < 7; k++)
                {
                    if (rng.NextDouble() < 0.15) continue;
                    Box("Fish", new Vector3(-w * 0.4f + k * w * 0.8f / 6f, h + 0.06f, -d * 0.3f + r * d * 0.3f),
                        new Vector3(0.14f, 0.02f, 0.26f), fish, (float)rng.NextDouble() * 30f - 15f);
                }
        }

        /// <summary>Low-poly bush blob (one shared mesh asset for every bush).</summary>
        static Mesh BushMesh()
        {
            var path = $"{GenRoot}/Bush_Blob.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old != null) return old;
            var src = Resources.GetBuiltinResource<Mesh>("Sphere.fbx");
            var v = src.vertices;
            var r = new System.Random(5);
            var cache = new Dictionary<Vector3Int, float>();
            for (int i = 0; i < v.Length; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(v[i].x * 1000f), Mathf.RoundToInt(v[i].y * 1000f), Mathf.RoundToInt(v[i].z * 1000f));
                if (!cache.TryGetValue(key, out float k)) cache[key] = k = 0.85f + (float)r.NextDouble() * 0.3f;   // seams stay closed
                v[i] *= k;
                if (v[i].y < -0.1f) v[i].y = -0.1f;   // flat bottom
            }
            var mesh = new Mesh { name = "Bush_Blob" };
            mesh.SetVertices(v); mesh.SetTriangles(src.triangles, 0); mesh.uv = src.uv;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return SaveMesh(mesh, path);
        }

        static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ------------------------------------------------------------------ generated materials / profiles

        static T LoadOrCreate<T>(string path, System.Func<T> make) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            DLMaterialBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            a = make();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static Material SkyMaterial()
        {
            var m = LoadOrCreate($"{EnvRoot}/DL_Sky.mat", () => new Material(Shader.Find("Skybox/Procedural")));
            m.SetFloat("_SunDisk", 2f);
            m.SetFloat("_SunSize", 0.035f);
            m.SetFloat("_SunSizeConvergence", 6f);
            m.SetFloat("_AtmosphereThickness", 0.85f);
            m.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.65f));
            m.SetColor("_GroundColor", new Color(0.32f, 0.42f, 0.5f));
            m.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material WaterMaterial(string scene, SceneLook l)
        {
            var shader = Shader.Find("DermagaLestari/DL_Water");
            var m = LoadOrCreate($"{EnvRoot}/DL_Water_{scene.Replace("Scene", "")}.mat", () => new Material(shader));
            m.shader = shader;
            m.SetColor("_ShallowColor", l.shallow);
            m.SetColor("_DeepColor", l.deep);
            m.SetFloat("_Clarity", l.clarity);
            m.SetFloat("_WaveAmp", l.amp);
            m.SetFloat("_WaveFadeStart", l.fadeStart);
            m.SetFloat("_WaveFadeEnd", l.fadeStart * 3.5f);
            m.SetFloat("_FoamDepth", l.foamDepth);
            m.SetFloat("_Refraction", l.refraction);
            m.SetFloat("_RippleStrength", 0.18f);
            m.SetFloat("_TintStrength", l.tint);
            m.SetFloat("_ShallowFade", l.shallowFade);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static VolumeProfile VolumeProfileFor(string scene, SceneLook l)
        {
            string path = $"{SettingsRoot}/DL_Volume_{scene.Replace("Scene", "")}.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p == null)
            {
                p = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(p, path);
            }
            T Get<T>() where T : VolumeComponent
            {
                if (!p.TryGet<T>(out var comp)) { comp = p.Add<T>(true); AssetDatabase.AddObjectToAsset(comp, p); }
                comp.active = true;
                return comp;
            }
            var tm = Get<Tonemapping>(); tm.mode.Override(TonemappingMode.ACES);
            var bloom = Get<Bloom>(); bloom.threshold.Override(1.0f); bloom.intensity.Override(l.bloom); bloom.scatter.Override(0.65f);
            var ca = Get<ColorAdjustments>();
            ca.postExposure.Override(l.exposure); ca.saturation.Override(l.saturation); ca.contrast.Override(l.contrast);
            ca.colorFilter.Override(l.colorFilter);
            var vig = Get<Vignette>(); vig.intensity.Override(0.2f); vig.smoothness.Override(0.45f);
            var wb = Get<WhiteBalance>(); wb.temperature.Override(scene.StartsWith("Dock") ? 6f : 0f);
            EditorUtility.SetDirty(p);
            return p;
        }

        static Texture2D SoftDotTexture()
        {
            string path = $"{EnvRoot}/T_SoftDot.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex != null) return tex;
            DLMaterialBuilder.EnsureFolder(EnvRoot);
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.alphaIsTransparency = true; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material ParticleMaterial(string name, Texture2D tex)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = LoadOrCreate($"{EnvRoot}/{name}.mat", () => new Material(shader));
            m.shader = shader;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>3D fishing presentation on the player's boat (FishingRig, see 03 hook table) + handheld gear on deck.</summary>
        static void FishingRigSetup(GameObject boat)
        {
            Transform sort = null;
            foreach (var t in boat.GetComponentsInChildren<Transform>(true)) if (t.name == "Boat_SortPoint") sort = t;
            var rig = boat.AddComponent<FishingRig>();
            rig.bobberPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DLPrefabBuilder.PrefabsRoot}/Gear_Bobber.prefab");
            rig.defaultFishPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DLPrefabBuilder.PrefabsRoot}/Fish_Kembung.prefab");
            rig.lineMaterial = LineMaterial();
            Vector3 deck = sort != null ? sort.position : boat.transform.position + Vector3.up * 0.4f;
            Vector3 r = boat.transform.right, f = boat.transform.forward;
            float yaw = boat.transform.eulerAngles.y;
            var spool = DeckProp("Gear_PancingUlur", boat.transform, deck + r * 0.45f + f * 0.25f + Vector3.up * 0.02f, yaw + 30f);
            spool.name = "Boat_HandlineSpool";
            rig.handlineSpool = spool.transform;
            DeckProp("Gear_Serok", boat.transform, deck - r * 0.55f - f * 0.9f + Vector3.up * 0.03f, yaw + 8f).name = "Boat_Serok";
            DeckProp("Gear_Ganco", boat.transform, deck - r * 0.35f - f * 1.1f + Vector3.up * 0.05f, yaw - 6f).name = "Boat_Ganco";
        }

        /// <summary>Decor on a moving boat: no collider and no Interactable tag (clicks still hit the boat itself).</summary>
        static GameObject DeckProp(string prefab, Transform boat, Vector3 pos, float yaw)
        {
            var go = Place(prefab, boat, pos, yaw);
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.tag = "Untagged";
            return go;
        }

        /// <summary>Other fishermen's boats (ambient life). crowd 0..1 = how busy this place is; FishermenTraffic adds the hour.</summary>
        static void Traffic(Ctx c, Vector3[] spots, Vector3 offstage, int maxBoats, float crowd)
        {
            var go = new GameObject("FishermenTraffic");
            go.transform.SetParent(c.boats, false);
            var tr = go.AddComponent<FishermenTraffic>();
            tr.boatPrefabs = new[]
            {
                AssetDatabase.LoadAssetAtPath<GameObject>($"{DLPrefabBuilder.PrefabsRoot}/Boat_PerahuPancing.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>($"{DLPrefabBuilder.PrefabsRoot}/Boat_PerahuJaring.prefab"),
            };
            tr.lineMaterial = LineMaterial();
            tr.spots = spots; tr.offstagePoint = offstage; tr.maxBoats = maxBoats; tr.crowd = crowd;
        }

        static Material LineMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            var m = LoadOrCreate($"{EnvRoot}/DL_FishingLine.mat", () => new Material(shader));
            m.shader = shader;
            m.SetColor("_BaseColor", Color.white);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material RingMaterial() => ParticleMaterial("DL_PatrolRing", null);
    }
}
