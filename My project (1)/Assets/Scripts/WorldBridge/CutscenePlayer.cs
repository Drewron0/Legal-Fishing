// Plays an acted story scene exported from Blender (Cutscene): drives the camera, places the actors and lamps every
// frame, then puts the world back as it was. Visual only: nothing in the game state changes. A scene may continue in
// another place as <id>_2, <id>_3. The scenes are edited in Blender/Cerita_Adegan.blend. Spawned by GameBootstrap.
using System;
using System.Collections.Generic;
using DermagaLestari.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DermagaLestari
{
    [DefaultExecutionOrder(600)] // after the story director and the floaters: while a scene is staged we have the last word
    public sealed class CutscenePlayer : MonoBehaviour
    {
        enum Phase { Idle, Out, Load, Run, Held, Leave }

        struct Actor
        {
            public CutsceneActor data;
            public Transform body;
            public Quaternion baseRotation;
            public Vector3 baseScale;
            public NpcGesture gesture;
        }

        public static CutscenePlayer Instance { get; private set; }

        /// <summary>A scene is running or its last frame is still on screen: other camera and click handling stay out.</summary>
        public static bool IsActive => Instance != null && Instance._phase != Phase.Idle;

        /// <summary>The scene is still running (Skip works).</summary>
        public static bool IsPlaying => Instance != null
            && (Instance._phase == Phase.Out || Instance._phase == Phase.Load || Instance._phase == Phase.Run);

        /// <summary>The last frame stays staged behind whatever the caller shows, until Release.</summary>
        public static bool IsHolding => Instance != null && Instance._phase == Phase.Held && Instance._scene != null;

        /// <summary>Leaving for the main menu now would reload the place we came from, which closes that menu again.</summary>
        public static bool BlocksMainMenu => IsPlaying || (IsActive && Instance._switched);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null; // Enter Play Mode without domain reload

        const float FadeSeconds = 0.45f, SceneWaitSeconds = 6f;

        Phase _phase = Phase.Idle;
        List<Cutscene> _parts;
        Cutscene _scene;          // the part standing on stage
        int _part, _cue, _framesThere;
        float _time, _fade, _wait;
        bool _hold, _skipping, _switched, _under;
        string _origin, _loading, _returningTo;
        Action _onDone, _onReleased;
        CutsceneOverlay _overlay;
        StageRegistry _registry;

        Camera _camera;
        Pose _cameraHome;
        float _fovHome;
        CameraClearFlags _clearHome;
        Color _backgroundHome;
        BoatCameraFollow _follow;
        DayNightLighting _sky;
        float _hourBefore;
        Weather _weatherBefore, _weather;
        GameObject _hud;
        bool _hudWasShown;

        readonly List<Actor> _actors = new List<Actor>();
        readonly List<Light> _lights = new List<Light>();
        readonly List<GameObject> _spawned = new List<GameObject>();
        readonly List<GameObject> _hidden = new List<GameObject>();
        readonly List<Action> _undo = new List<Action>();

        /// <summary>Seconds into the part on stage, for tests and debugging.</summary>
        public float Clock => _time;
        public string CurrentScene => _scene != null ? _scene.id : "";

        void Awake()
        {
            Instance = this;
            _registry = StageRegistry.Load();
            _overlay = new CutsceneOverlay(transform, Skip);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ API

        /// <summary>Is there an acted scene of this name?</summary>
        public static bool Has(string id) => !string.IsNullOrEmpty(id) && Resources.Load<TextAsset>(Cutscene.Folder + id) != null;

        /// <summary>The scene and its continuations; empty when there is no such scene.</summary>
        public static List<Cutscene> Parts(string id)
        {
            var parts = new List<Cutscene>();
            var first = Cutscene.Load(id);
            if (first == null) return parts;
            parts.Add(first);
            for (int i = 2; ; i++)
            {
                var next = Cutscene.Load(id + "_" + i);
                if (next == null) return parts;
                parts.Add(next);
            }
        }

        /// <summary>False when there is nothing to play: the caller then carries on as before.</summary>
        /// <param name="onDone">Called once, when the scene ends or is skipped.</param>
        /// <param name="hold">Keep the last frame staged until <see cref="Release"/>.</param>
        /// <param name="onReleased">Called when the world has been put back.</param>
        public static bool Play(string id, Action onDone = null, bool hold = false, Action onReleased = null)
        {
            if (Instance == null) return false;
            var parts = Parts(id);
            if (parts.Count == 0)
            {
                Debug.LogWarning($"[Adegan] tidak ada adegan '{id}'.");
                return false;
            }
            Release();
            Instance.Begin(parts, onDone, hold, onReleased);
            return true;
        }

        /// <summary>Jump to the end: a held scene shows its last frame, any other one finishes.</summary>
        public static void Skip()
        {
            if (IsPlaying) Instance.SkipNow();
        }

        /// <summary>Put the world back. Safe to call at any time.</summary>
        public static void Release()
        {
            if (IsActive) Instance.End();
        }

        // ------------------------------------------------------------------ flow

        void Begin(List<Cutscene> parts, Action onDone, bool hold, Action onReleased)
        {
            _parts = parts;
            _part = 0;
            _onDone = onDone;
            _onReleased = onReleased;
            _hold = hold;
            _skipping = _switched = false;
            // right after a Release the scene we came from may still be loading
            _origin = _returningTo ?? SceneManager.GetActiveScene().name;
            _phase = Phase.Out;

            var hud = GameHUDController.Instance;
            var canvas = hud != null ? hud.transform.Find("GameHUDCanvas") : null;
            _hud = canvas != null ? canvas.gameObject : null;
            _hudWasShown = _hud != null && _hud.activeSelf;
        }

        void LateUpdate()
        {
            var menu = MainMenuAndPauseUI.Instance;
            if (_phase != Phase.Idle && menu != null && menu.IsMainMenuOpen) End();

            bool paused = menu != null && menu.IsOverlayOpen && !menu.IsMainMenuOpen;
            float dt = paused ? 0f : Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a hitch must not jump the scene
            var keyboard = Keyboard.current;
            if (!paused && IsPlaying && keyboard != null && keyboard.spaceKey.wasPressedThisFrame) SkipNow();

            switch (_phase)
            {
                case Phase.Out:
                    if (_returningTo != null && SceneManager.GetActiveScene().name != _returningTo) break;
                    _returningTo = null;
                    if (_scene != null) Apply();
                    _fade = Mathf.MoveTowards(_fade, 1f, dt / FadeSeconds);
                    if (_fade >= 1f) EnterPart();
                    break;
                case Phase.Load:
                    _wait += Time.unscaledDeltaTime;
                    if (SceneManager.GetActiveScene().name == _loading)
                    {
                        if (++_framesThere >= 3) EnterPart(); // let the new scene run its Start first
                    }
                    else if (_wait > SceneWaitSeconds) Finish();
                    break;
                case Phase.Run:
                    _fade = Mathf.MoveTowards(_fade, 0f, dt / FadeSeconds);
                    _time = Mathf.Min(_time + dt, _scene.durasi);
                    Apply();
                    if (_time < _scene.durasi) break;
                    if (_part < _parts.Count - 1)
                    {
                        _part++;
                        _phase = Phase.Out;
                    }
                    else Finish();
                    break;
                case Phase.Held:
                    _fade = Mathf.MoveTowards(_fade, 0f, dt / FadeSeconds);
                    if (_scene != null) Apply();
                    break;
                case Phase.Leave:
                    if (_scene != null) Apply();
                    _fade = Mathf.MoveTowards(_fade, 1f, dt / FadeSeconds);
                    if (_fade >= 1f) End();
                    break;
                default:
                    _fade = Mathf.MoveTowards(_fade, 0f, dt / FadeSeconds);
                    if (_returningTo != null && SceneManager.GetActiveScene().name == _returningTo) _returningTo = null;
                    break;
            }

            bool running = IsPlaying || _phase == Phase.Leave;
            if (running && _hud != null && _hud.activeSelf) _hud.SetActive(false);
            if (paused) _overlay.Hide();
            else _overlay.Show(running, _fade, dt);
        }

        /// <summary>The screen is black: bring up the place of the next part, then the part itself.</summary>
        void EnterPart()
        {
            Unstage();
            var next = _parts[_part];
            string here = SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(next.lokasi) && here != next.lokasi)
            {
                if (!Application.CanStreamedLevelBeLoaded(next.lokasi))
                {
                    Debug.LogWarning($"[Adegan] '{next.id}': scene '{next.lokasi}' tidak ada di build.");
                    Finish();
                    return;
                }
                _loading = next.lokasi;
                _switched = next.lokasi != _origin;
                _wait = 0f;
                _framesThere = 0;
                _phase = Phase.Load;
                SceneManager.LoadScene(next.lokasi);
                return;
            }

            if (!Stage(next))
            {
                Finish();
                return;
            }
            _time = _skipping ? next.durasi : 0f;
            _phase = Phase.Run;
        }

        void SkipNow()
        {
            if (!_hold)
            {
                Finish();
                return;
            }
            _skipping = true;
            _part = _parts.Count - 1;
            if (_phase != Phase.Run) return;
            if (_scene == _parts[_part]) _time = _scene.durasi;
            else _phase = Phase.Out;
        }

        void Finish()
        {
            _phase = _hold ? Phase.Held : Phase.Leave;
            var done = _onDone;
            _onDone = null;
            done?.Invoke();
        }

        void End()
        {
            Unstage();
            _phase = Phase.Idle;
            _parts = null;
            _onDone = null;
            var released = _onReleased;
            _onReleased = null;

            var menu = MainMenuAndPauseUI.Instance;
            if (_hud != null && _hudWasShown && (menu == null || !menu.IsMainMenuOpen)) _hud.SetActive(true);
            _hud = null;

            if (_switched)
            {
                _switched = false;
                _returningTo = _origin;
                SceneManager.LoadScene(_origin); // the bootstrap syncs the world with the save again
            }
            else if (WorldVisualBridge.Instance != null) WorldVisualBridge.Instance.SyncVisuals();
            released?.Invoke();
        }

        // ------------------------------------------------------------------ stage

        bool Stage(Cutscene part)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            _scene = part;
            _cue = 0;
            _camera = cam;
            _cameraHome = new Pose(cam.transform.position, cam.transform.rotation);
            _fovHome = cam.fieldOfView;
            _clearHome = cam.clearFlags;
            _backgroundHome = cam.backgroundColor;
            if (DockExploreController.Instance != null) DockExploreController.Instance.CancelReturn();
            _follow = cam.GetComponent<BoatCameraFollow>();
            if (_follow != null && _follow.enabled) _follow.enabled = false;
            else _follow = null;
            CameraShake.SetFraming(Vector3.zero, Vector3.zero, 0f);
            part.tanda.Sort((a, b) => a.detik.CompareTo(b.detik));

            foreach (var name in part.sembunyikan)
            {
                var found = Find(name);
                if (found == null || !found.gameObject.activeSelf) continue;
                found.gameObject.SetActive(false);
                _hidden.Add(found.gameObject);
            }
            SetSky(part);
            SetReef(part.suasana);
            foreach (var actor in part.peran) AddActor(actor);
            foreach (var light in part.lampu) _lights.Add(AddLight(light));
            return true;
        }

        void SetSky(Cutscene part)
        {
            _sky = DayNightLighting.Active;
            if (_sky == null) return;
            _hourBefore = _sky.CurrentHour;
            _weatherBefore = _sky.CurrentWeather;
            _weather = part.cuaca == "badai" ? Weather.Storm : part.cuaca == "angin" ? Weather.Windy
                : part.cuaca == "cerah" ? Weather.Calm : _weatherBefore;
            ApplySky();
        }

        void ApplySky()
        {
            _sky.hour = _scene.jam;
            _sky.weather = _weather;
            _sky.ApplyNow();     // no slow blend into a storm: the scene starts in it
            _sky.SetWeather(_weather);
        }

        static void SetReef(string mood)
        {
            var reef = ReefHealthVisual.Active;
            if (reef == null || string.IsNullOrEmpty(mood)) return;
            float blend = reef.blendTime;
            reef.blendTime = 0f;
            reef.SetHealth01(mood == "karang_mati" ? 0f : 1f);
            reef.blendTime = blend;
        }

        static Transform Find(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) return go.transform;
            var world = GameObject.Find("World"); // the thing may be switched off at this point of the story
            if (world == null) return null;
            foreach (var t in world.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        void AddActor(CutsceneActor data)
        {
            if (data.jalur.Count == 0) return;
            var actor = new Actor { data = data };
            if (!string.IsNullOrEmpty(data.objek))
            {
                var found = Find(data.objek);
                if (found == null)
                {
                    Debug.LogWarning($"[Adegan] '{_scene.id}': '{data.objek}' tidak ada di scene.");
                    return;
                }
                Borrow(found);
                actor.body = found;
                actor.baseRotation = Quaternion.identity;
                actor.baseScale = found.localScale;
            }
            else
            {
                var prefab = _registry != null ? _registry.Find(data.model) : null;
                if (prefab == null)
                {
                    Debug.LogWarning($"[Adegan] '{_scene.id}': model '{data.model}' tidak ada di StageRegistry.");
                    return;
                }
                var go = Instantiate(prefab);
                go.name = "Adegan_" + data.nama;
                _spawned.Add(go);
                actor.body = go.transform;
                actor.baseRotation = prefab.transform.localRotation;
                actor.baseScale = prefab.transform.localScale;
            }
            actor.gesture = actor.body.GetComponent<NpcGesture>();
            _actors.Add(actor);
        }

        /// <summary>Remember how a scene object stood and stop whatever would move it.</summary>
        void Borrow(Transform body)
        {
            var position = body.position;
            var rotation = body.rotation;
            var scale = body.localScale;
            bool active = body.gameObject.activeSelf;
            _undo.Add(() =>
            {
                if (body == null) return;
                body.SetPositionAndRotation(position, rotation);
                body.localScale = scale;
                body.gameObject.SetActive(active);
            });

            var floater = body.GetComponent<WaveFloater>();
            if (floater != null && floater.enabled)
            {
                floater.enabled = false;
                _undo.Add(() => { if (floater != null) floater.enabled = true; });
            }

            var patrol = body.GetComponent<PatrolBoatMover>();
            if (patrol == null) return;
            // it stays where the scene puts it and keeps blinking; no detection ring
            bool patrolling = patrol.patrolling, visits = patrol.periodicVisits, ring = patrol.showRadius;
            var off = new List<Renderer>();
            foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                if (!r.enabled) { r.enabled = true; off.Add(r); }
            patrol.patrolling = patrol.periodicVisits = false;
            patrol.ShowRadius(false);
            _undo.Add(() =>
            {
                if (patrol == null) return;
                patrol.patrolling = patrolling;
                patrol.periodicVisits = visits;
                foreach (var r in off) if (r != null) r.enabled = false;
                patrol.ShowRadius(ring);
            });
        }

        Light AddLight(CutsceneLight data)
        {
            var go = new GameObject("Adegan_" + data.nama);
            _spawned.Add(go);
            var light = go.AddComponent<Light>();
            light.type = data.jenis == "spot" ? LightType.Spot : LightType.Point;
            light.range = data.jarak;
            light.spotAngle = data.sudut;
            light.shadows = LightShadows.None;
            return light;
        }

        void Apply()
        {
            if (_camera != null)
            {
                var pose = _scene.CameraAt(_time, out float fov);
                _camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
                _camera.fieldOfView = fov;
            }
            if (_sky != null && (_sky.CurrentHour != _scene.jam || _sky.CurrentWeather != _weather)) ApplySky();
            Dive();
            // a boat on stage stands still, so the sea is kept low enough not to wash through it
            if (_scene.ombak > 0f && _sky != null && WaterSurface.Active != null)
                WaterSurface.Active.SetAmplitude(_scene.ombak, true);

            for (int i = 0; i < _actors.Count; i++)
            {
                var actor = _actors[i];
                if (actor.body == null) continue;
                var pose = _scene.ActorAt(actor.data, _time, out Vector3 scale, out bool visible);
                if (actor.body.gameObject.activeSelf != visible) actor.body.gameObject.SetActive(visible);
                if (!visible) continue;
                actor.body.SetPositionAndRotation(pose.position, pose.rotation * actor.baseRotation);
                actor.body.localScale = Vector3.Scale(actor.baseScale, scale);
            }

            for (int i = 0; i < _lights.Count; i++)
            {
                var data = _scene.lampu[i];
                if (_lights[i] == null || data.jalur.Count == 0) continue;
                var at = _scene.LightAt(data, _time);
                _lights[i].transform.SetPositionAndRotation(at.p, Quaternion.LookRotation(at.f));
                _lights[i].color = at.warna;
                _lights[i].intensity = at.daya;
            }

            for (int i = 0; i < _hidden.Count; i++)
                if (_hidden[i] != null && _hidden[i].activeSelf) _hidden[i].SetActive(false);

            while (_cue < _scene.tanda.Count && _scene.tanda[_cue].detik <= _time) Fire(_scene.tanda[_cue++]);
        }

        /// <summary>A camera below the surface sees water, not air: coloured haze, greener and thicker over a dead reef.</summary>
        void Dive()
        {
            if (_camera == null || _sky == null) return;
            if (_camera.transform.position.y > -0.3f)
            {
                if (!_under) return;
                _under = false;
                _camera.clearFlags = _clearHome;
                ApplySky();
                return;
            }
            _under = true;
            bool dead = _scene.suasana == "karang_mati";
            var water = dead ? new Color(0.17f, 0.25f, 0.19f) : new Color(0.05f, 0.34f, 0.46f);
            _camera.clearFlags = CameraClearFlags.SolidColor; // no sky below the horizon
            _camera.backgroundColor = water;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = water;
            RenderSettings.fogDensity = dead ? 0.07f : 0.045f;
            RenderSettings.ambientSkyColor = dead ? new Color(0.5f, 0.55f, 0.42f) : new Color(0.45f, 0.75f, 0.85f);
            RenderSettings.ambientEquatorColor = water * 1.4f;
            RenderSettings.ambientGroundColor = water * 0.6f;
        }

        void Fire(CutsceneCue cue)
        {
            if (cue.jenis == "suara")
            {
                if (!_skipping && Enum.TryParse(cue.nilai, true, out SfxType sfx)) GameEvents.RaiseSfx(sfx);
                return;
            }
            for (int i = 0; i < _actors.Count; i++)
            {
                var actor = _actors[i];
                if (actor.data.nama != cue.peran || actor.body == null) continue;
                if (cue.jenis == "gerak")
                {
                    if (actor.gesture != null) actor.gesture.Play(cue.nilai);
                }
                else if (cue.jenis == "efek" && !_skipping && Enum.TryParse(cue.nilai, true, out VfxType vfx))
                    GameEvents.RaiseVfx(vfx, _scene.ActorAt(actor.data, cue.detik, out _, out _).position); // may be a hidden marker
            }
        }

        void Unstage()
        {
            if (_scene == null) return;
            for (int i = 0; i < _actors.Count; i++)
                if (_actors[i].gesture != null && _actors[i].gesture.isActiveAndEnabled) _actors[i].gesture.Rest();
            for (int i = _undo.Count - 1; i >= 0; i--) _undo[i]();
            foreach (var go in _spawned) if (go != null) Destroy(go);
            foreach (var go in _hidden) if (go != null) go.SetActive(true);
            _undo.Clear();
            _spawned.Clear();
            _hidden.Clear();
            _actors.Clear();
            _lights.Clear();

            if (_sky != null)
            {
                _sky.hour = _hourBefore;
                _sky.weather = _weatherBefore;
                _sky.ApplyNow();
                _sky.SetWeather(_weatherBefore);
                _sky = null;
                _under = false;
            }
            if (_camera != null)
            {
                _camera.transform.SetPositionAndRotation(_cameraHome.position, _cameraHome.rotation);
                _camera.fieldOfView = _fovHome;
                _camera.clearFlags = _clearHome;
                _camera.backgroundColor = _backgroundHome;
                _camera = null;
            }
            if (_follow != null) _follow.enabled = true;
            _follow = null;
            _scene = null;
        }
    }
}
