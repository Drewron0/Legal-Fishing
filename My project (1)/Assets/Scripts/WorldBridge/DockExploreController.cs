// "Jelajah" at the dock: the camera leaves its fixed spot so the player can look at the models. Preset views, free
// orbit / zoom / pan with limits, click a model for a close-up with its info card, an automatic tour, a look at other
// times of day. Visual only: nothing in the game state changes. Added at runtime by DockInteractionController.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using DermagaLestari.World;

namespace DermagaLestari
{
    public sealed class DockExploreController : MonoBehaviour
    {
        public static DockExploreController Instance { get; private set; }
        public static bool IsActive => Instance != null && Instance._active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null; // Enter Play Mode without domain reload

        struct View
        {
            public string name, icon;
            public OrbitPose pose;
            public bool home, boat;
        }

        static readonly View[] Views =
        {
            new View { name = "Dermaga", icon = "ico_anchor", home = true },
            new View { name = "Kapal", icon = "ico_sail", boat = true },
            new View { name = "Air", icon = "ico_fish", pose = new OrbitPose(new Vector3(5f, 1.6f, 9f), 196f, 1f, 26f, 46f) },
            new View { name = "Kampung", icon = "ico_inn", pose = new OrbitPose(new Vector3(-6f, 2.6f, -15f), 180f, 13f, 29f, 48f) },
            new View { name = "Pantai", icon = "ico_leaf", pose = new OrbitPose(new Vector3(15f, 2f, -11f), 218f, 14f, 21f, 48f) },
            new View { name = "Atas", icon = "ico_compass", pose = new OrbitPose(new Vector3(0f, 1f, 0f), 182f, 52f, 56f, 48f) },
        };

        public static int ViewCount => Views.Length;
        public static string ViewName(int i) => Views[i].name;
        public static string ViewIcon(int i) => Views[i].icon;

        // dusk instead of full night: the lamps are on and the models can still be seen
        static readonly float[] Hours = { -1f, 8f, 12f, 17.4f, 18.6f };
        static readonly string[] HourNames = { "", "Pagi", "Siang", "Sore", "Senja" };

        const float CloseUpFov = 40f, CardShift = 0.28f, TourStay = 7f, IdleBeforeSpin = 5f;

        DockExploreUI _ui;
        Camera _cam;
        bool _active, _returning;
        Vector3 _homePos; Quaternion _homeRot; float _homeFov;

        OrbitPose _pose, _goal, _from;
        float _flyT = 1f, _flyTime = 1f, _lift;
        float _minDistance = 2.5f, _shift, _floorLift, _pulled;

        List<Exhibit> _exhibits;
        Exhibit _focus, _hover;
        Vector3 _panOffset;
        float _pulse, _idle, _tourTimer;
        bool _tour, _photo;
        int _hourIndex, _tourIndex;

        bool _pressed, _dragging;
        Vector2 _pressAt, _last;

        Collider _shore, _pier;
        readonly HashSet<Collider> _occluders = new HashSet<Collider>();
        static readonly RaycastHit[] Hits = new RaycastHit[24];

        Material _highlight;
        MaterialPropertyBlock _highlightBlock;
        static readonly int StrengthId = Shader.PropertyToID("_Strength");

        Transform _person; Quaternion _personHome; bool _personFacing;
        DockInteractionController _dock;

        void Awake()
        {
            Instance = this;
            _dock = GetComponent<DockInteractionController>();
            var shader = Resources.Load<Shader>("Shaders/DL_Highlight");
            if (shader != null) _highlight = new Material(shader);
            _highlightBlock = new MaterialPropertyBlock();
            _ui = new DockExploreUI(this);
        }

        void OnDestroy()
        {
            if (_active) RestoreWorld();
            _ui?.Destroy();
            if (_highlight != null) Destroy(_highlight);
            foreach (var mesh in _posed.Values) Destroy(mesh);
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ enter / leave

        static bool OverlayOpen()
        {
            var hud = GameHUDController.Instance;
            return (hud != null && hud.modals != null && (hud.modals.IsPanelOpen || hud.modals.IsDialogueOpen))
                   || (MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen);
        }

        static bool CanExplore() => !OverlayOpen() && AtQuietDock;

        /// <summary>At the dock with nothing going on in the world (the pause card may be open: it offers the way in).</summary>
        public static bool AtQuietDock
        {
            get
            {
                var gm = GameManager.Instance;
                var hud = GameHUDController.Instance;
                return Instance != null && gm != null && gm.State != null && !gm.State.IsAtSea && !StoryDirector.IsBusy
                       && !CutscenePlayer.IsActive && (gm.ActiveFishing == null || !gm.ActiveFishing.IsActive)
                       && (hud == null || hud.modals == null || (!hud.modals.IsPanelOpen && !hud.modals.IsDialogueOpen));
            }
        }

        public void Enter()
        {
            if (_active || !CanExplore()) return;
            _cam = Camera.main;
            if (_cam == null) return;
            if (!_returning) { _homePos = _cam.transform.position; _homeRot = _cam.transform.rotation; _homeFov = _cam.fieldOfView; }
            _returning = false;
            _active = true;

            _exhibits = DockExhibits.Build();
            FindColliders();
            _pose = CurrentPose();
            _goal = _pose;
            _minDistance = 3f;
            _flyT = 1f;
            _focus = null; _hover = null; _tour = false; _photo = false; _hourIndex = 0; _idle = 0f;
            _pressed = _dragging = false;
            _floorLift = 0f; _pulled = _pose.distance;

            SetHud(false);
            _ui.SetExploring(true);
            _ui.SetPhoto(false);
            _ui.ShowCard(null, 0, 0);
            GoView(0);
        }

        public void Exit() => Leave(ExhibitAction.None);

        /// <summary>Another camera move starts while this one is still flying home: be home at once.</summary>
        public void CancelReturn()
        {
            if (!_returning || _cam == null) return;
            _returning = false;
            _flyT = 1f;
            _shift = 0f;
            _cam.ResetProjectionMatrix();
            _cam.transform.SetPositionAndRotation(_homePos, _homeRot);
            _cam.fieldOfView = _homeFov;
        }

        void Leave(ExhibitAction after)
        {
            if (!_active) return;
            RestoreWorld();
            _active = false;
            // fly home behind the HUD (and behind the window the action opens)
            _from = _pose;
            _goal = OrbitPose.LookingAt(_homePos, _homePos + _homeRot * Vector3.forward * Vector3.Distance(_homePos, new Vector3(1f, 2.2f, -6f)), _homeFov);
            StartFlight(0.8f);
            _returning = true;
            RunAction(after);
        }

        void RestoreWorld()
        {
            _tour = false;
            SnapPerson();
            _focus = null; _hover = null;
            if (_hourIndex != 0)
            {
                _hourIndex = 0;
                var gm = GameManager.Instance;
                if (DayNightLighting.Active != null && gm != null && gm.State != null) DayNightLighting.Active.SetTime(gm.State.ClockHour);
            }
            SetHud(true);
            _ui?.SetExploring(false);
        }

        static void SetHud(bool visible)
        {
            var hud = GameHUDController.Instance;
            var canvas = hud != null ? hud.transform.Find("GameHUDCanvas") : null;
            if (canvas != null) canvas.gameObject.SetActive(visible);
        }

        static void RunAction(ExhibitAction action)
        {
            var hud = GameHUDController.Instance;
            if (hud == null || hud.modals == null) return;
            switch (action)
            {
                case ExhibitAction.Sail: hud.modals.OpenMapSelect(); break;
                case ExhibitAction.Market: hud.modals.OpenMarket(false); break;
                case ExhibitAction.Shop: hud.modals.OpenShop(); break;
                case ExhibitAction.Sleep: hud.modals.OpenSleep(); break;
                case ExhibitAction.Book: hud.modals.OpenReference(); break;
            }
        }

        // ------------------------------------------------------------------ commands (UI and keys)

        /// <summary>Esc: out of photo mode, then out of the close-up, then out of the mode.</summary>
        public void Back()
        {
            if (_photo) TogglePhoto();
            else if (_focus != null) GoView(0);
            else Exit();
        }

        public void GoView(int i)
        {
            if (!_active || i < 0 || i >= Views.Length) return;
            StopTour();
            var v = Views[i];
            if (v.boat)
            {
                var boat = _exhibits.Count > 0 && _exhibits[0].Alive ? _exhibits[0] : null;
                if (boat != null) Focus(boat);
                return;
            }
            ReleasePerson();
            _focus = null;
            _minDistance = 3f;
            var pose = v.home ? OrbitPose.LookingAt(_homePos, new Vector3(1f, 2.2f, -6f), _homeFov) : v.pose;
            FlyTo(pose);
            _ui.ShowCard(null, 0, 0);
            _ui.SetTitle(v.home ? "Jelajah dermaga" : v.name);
        }

        public void Focus(Exhibit e)
        {
            if (!_active || e == null || !e.Alive) return;
            if (!e.isPerson) ReleasePerson();
            _focus = e;
            _panOffset = Vector3.zero;
            _pulse = 1.4f;
            _idle = 0f;

            var b = e.WorldBounds();
            float radius = Mathf.Max(b.extents.magnitude, 0.35f);
            _minDistance = Mathf.Max(radius * 0.8f, 0.9f);
            var pose = new OrbitPose(b.center, e.CameraYaw, e.pitch, OrbitPose.FitDistance(radius * e.zoom, CloseUpFov), CloseUpFov);
            FlyTo(pose.Clamped(_minDistance, true));

            if (e.isPerson)
            {
                if (_person != e.root) { SnapPerson(); _person = e.root; _personHome = e.root.rotation; }
                _personFacing = true;
            }

            var main = e.owner ?? e;
            _ui.ShowCard(e, _exhibits.IndexOf(main) + 1, _exhibits.Count);
            _ui.SetTitle(e.owner != null ? e.owner.title : "Jelajah dermaga");
            GameEvents.RaiseSfx(SfxType.Click);
        }

        public void FocusPart(int i)
        {
            if (_focus == null) return;
            var owner = _focus.owner ?? _focus;
            if (i < 0 || i > owner.parts.Count) return;
            StopTour();
            Focus(i < owner.parts.Count ? owner.parts[i] : owner); // the last button leads back to the whole boat
        }

        public void Step(int dir)
        {
            if (!_active || _exhibits.Count == 0) return;
            StopTour();
            var main = _focus != null ? _focus.owner ?? _focus : null;
            int at = main != null ? _exhibits.IndexOf(main) : (dir > 0 ? -1 : 0);
            for (int k = 0; k < _exhibits.Count; k++)
            {
                at = (at + dir + _exhibits.Count) % _exhibits.Count;
                if (_exhibits[at].Alive) { Focus(_exhibits[at]); return; }
            }
        }

        public void DoCardAction()
        {
            if (_focus == null) return;
            var main = _focus.owner ?? _focus;
            if (main.action != ExhibitAction.None) Leave(main.action);
        }

        public void ToggleTour()
        {
            if (!_active) return;
            _tour = !_tour;
            _ui.SetTour(_tour);
            if (!_tour) return;
            _tourIndex = _focus != null ? _exhibits.IndexOf(_focus.owner ?? _focus) - 1 : -1;
            _tourTimer = 0f;
        }

        void StopTour()
        {
            if (!_tour) return;
            _tour = false;
            _ui.SetTour(false);
        }

        public void CycleTime()
        {
            if (!_active || DayNightLighting.Active == null) return;
            _hourIndex = (_hourIndex + 1) % Hours.Length;
            var gm = GameManager.Instance;
            float hour = _hourIndex == 0 && gm != null && gm.State != null ? gm.State.ClockHour : Hours[_hourIndex];
            DayNightLighting.Active.SetTime(hour);
            _ui.SetTimeLabel(_hourIndex == 0 ? "Waktu" : HourNames[_hourIndex]);
        }

        public void TogglePhoto()
        {
            if (!_active) return;
            _photo = !_photo;
            _ui.SetPhoto(_photo);
        }

        // ------------------------------------------------------------------ per frame

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            var kb = Keyboard.current;
            if (!_active)
            {
                bool can = CanExplore();
                if (can && kb != null && kb.cKey.wasPressedThisFrame) { Enter(); return; }
                if (can && _dock != null) DrawDockHover(); // the same glow on the places the dock can already click
                return;
            }

            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || gm.State.IsAtSea || OverlayOpen()) { Leave(ExhibitAction.None); return; }

            ReadKeys(kb, dt);
            if (!_active) return;
            ReadMouse(dt);
            if (!_active) return;
            Tick(dt);
        }

        void Tick(float dt)
        {
            if (_tour)
            {
                _tourTimer -= dt;
                if (_tourTimer <= 0f)
                {
                    _tourTimer = TourStay;
                    for (int k = 0; k < _exhibits.Count; k++)
                    {
                        _tourIndex = (_tourIndex + 1) % _exhibits.Count;
                        if (_exhibits[_tourIndex].Alive) { Focus(_exhibits[_tourIndex]); break; }
                    }
                }
            }

            _idle += dt;
            if (_focus != null && !_focus.Alive) GoView(0);
            if (_focus != null && (_tour || _idle > IdleBeforeSpin) && !_focus.isPerson)
                _goal.yaw += (_tour ? 7f : 3.5f) * dt; // slow turntable shows the model from all sides

            if (_pulse > 0f) _pulse -= dt;
            if (_focus != null)
            {
                float glow = Mathf.Max(Mathf.Clamp01(_pulse) * 0.8f, _focus.keepGlow && !_photo ? 0.65f : 0f);
                if (glow > 0f) Draw(_focus, glow);
            }
            // no glow over the whole boat while one of its tools is being looked at
            if (_hover != null && _hover != _focus && (_focus == null || _hover != _focus.owner) && _hover.Alive) Draw(_hover, 1f);

            if (_person != null)
            {
                Quaternion want = _personHome;
                if (_personFacing && _cam != null)
                {
                    var to = _cam.transform.position - _person.position; to.y = 0f;
                    if (to.sqrMagnitude > 0.01f) want = Quaternion.LookRotation(to);
                }
                _person.rotation = Quaternion.RotateTowards(_person.rotation, want, 140f * dt);
                if (!_personFacing && Quaternion.Angle(_person.rotation, _personHome) < 0.5f) { _person.rotation = _personHome; _person = null; }
            }
        }

        /// <summary>The person greeted last turns back to what they were doing.</summary>
        void ReleasePerson() => _personFacing = false;

        void SnapPerson()
        {
            if (_person == null) return;
            _person.rotation = _personHome;
            _person = null;
        }

        void ReadKeys(Keyboard kb, float dt)
        {
            if (kb == null) return;
            if (kb.cKey.wasPressedThisFrame) { Exit(); return; }
            if (kb.digit1Key.wasPressedThisFrame) GoView(0);
            if (kb.digit2Key.wasPressedThisFrame) GoView(1);
            if (kb.digit3Key.wasPressedThisFrame) GoView(2);
            if (kb.digit4Key.wasPressedThisFrame) GoView(3);
            if (kb.digit5Key.wasPressedThisFrame) GoView(4);
            if (kb.digit6Key.wasPressedThisFrame) GoView(5);
            if (kb.spaceKey.wasPressedThisFrame) ToggleTour();
            if (kb.tKey.wasPressedThisFrame) CycleTime();
            if (kb.hKey.wasPressedThisFrame) TogglePhoto();
            if (kb.tabKey.wasPressedThisFrame) Step(kb.shiftKey.isPressed ? -1 : 1);

            float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float z = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            float y = (kb.eKey.isPressed ? 1f : 0f) - (kb.qKey.isPressed ? 1f : 0f);
            if (x == 0f && z == 0f && y == 0f) return;
            Interrupt();
            var yawRot = Quaternion.Euler(0f, _goal.yaw, 0f);
            Pan((yawRot * new Vector3(x, 0f, z) + Vector3.up * y) * (Mathf.Max(_goal.distance, 5f) * 0.6f * dt));
        }

        void ReadMouse(float dt)
        {
            var mouse = Mouse.current;
            _hover = null;
            if (mouse == null || _cam == null) { _ui.SetHoverName(null, default); return; }
            Vector2 at = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool left = mouse.leftButton.isPressed;
            bool pan = mouse.rightButton.isPressed || mouse.middleButton.isPressed;

            if (!_pressed && !overUi && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame))
            {
                _pressed = true; _dragging = false; _pressAt = _last = at;
            }
            if (_pressed)
            {
                if (!_dragging && (at - _pressAt).sqrMagnitude > 36f) { _dragging = true; Interrupt(); }
                if (_dragging)
                {
                    var d = (at - _last) * (900f / Mathf.Max(Screen.height, 1)); // same feel at any resolution
                    if (pan)
                    {
                        var rot = _goal.Rotation;
                        Pan((rot * Vector3.right * -d.x + rot * Vector3.up * -d.y) * (_goal.distance * 0.0012f));
                    }
                    else if (left)
                    {
                        _goal.yaw += d.x * 0.28f;
                        _goal.pitch -= d.y * 0.2f;
                    }
                }
                _last = at;
                if (!left && !pan)
                {
                    _pressed = false;
                    if (!_dragging && mouse.leftButton.wasReleasedThisFrame && !overUi)
                    {
                        if (_photo) TogglePhoto();
                        else
                        {
                            var pick = Pick(at);
                            if (pick != null) { StopTour(); Focus(pick); }
                        }
                    }
                    _dragging = false;
                }
            }

            float wheel = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(wheel) > 0.01f)
            {
                Interrupt();
                _goal.distance *= wheel > 0f ? 0.87f : 1.15f;
            }

            if (!overUi && !_dragging && !_photo) _hover = Pick(at);
            _ui.SetHoverName(_hover != null && _hover != _focus ? _hover.title : null, at);
        }

        /// <summary>The model under the pointer. Parts of the boat win over the boat while it is being looked at; the
        /// pier and the beach hide what is behind them.</summary>
        Exhibit Pick(Vector2 screen)
        {
            var ray = _cam.ScreenPointToRay(screen);
            var owner = _focus != null ? _focus.owner ?? _focus : null;
            if (owner != null && owner.parts.Count > 0)
            {
                Exhibit part = null; float partSize = float.MaxValue;
                foreach (var p in owner.parts)
                {
                    if (!p.Alive || p.Raycast(ray) >= float.MaxValue) continue;
                    float size = p.WorldBounds().size.sqrMagnitude; // the smallest part under the pointer
                    if (size < partSize) { part = p; partSize = size; }
                }
                if (part != null) return part;
            }

            float ground = float.MaxValue;
            if (_shore != null && _shore.Raycast(ray, out var hs, 300f)) ground = hs.distance;
            if (_pier != null && _pier.Raycast(ray, out var hp, 300f)) ground = Mathf.Min(ground, hp.distance);

            Exhibit best = null; float bestDist = ground + 0.6f;
            for (int i = 0; i < _exhibits.Count; i++)
            {
                var e = _exhibits[i];
                if (!e.Alive) continue;
                float d = e.Raycast(ray);
                if (d < bestDist) { best = e; bestDist = d; }
            }
            return best;
        }

        void Pan(Vector3 delta)
        {
            if (_focus != null)
            {
                _panOffset = Vector3.ClampMagnitude(_panOffset + delta, Mathf.Max(_goal.distance * 0.6f, 2f));
            }
            else _goal.pivot += delta;
        }

        /// <summary>Player input takes over from a running camera move or tour.</summary>
        void Interrupt()
        {
            _idle = 0f;
            StopTour();
            if (_flyT >= 1f) return;
            _flyT = 1f;
            _goal = _pose;
        }

        void FlyTo(OrbitPose to)
        {
            _from = _pose;
            _goal = to;
            float travel = Vector3.Distance(_from.Position, to.Position);
            StartFlight(Mathf.Clamp(0.55f + travel * 0.022f, 0.7f, 1.9f));
        }

        void StartFlight(float seconds)
        {
            _flyT = 0f;
            _flyTime = seconds;
            _lift = Mathf.Clamp((Vector3.Distance(_from.pivot, _goal.pivot) - 6f) * 0.18f, 0f, 7f);
            _pulled = float.MaxValue;
        }

        OrbitPose CurrentPose()
        {
            var t = _cam.transform;
            return OrbitPose.LookingAt(t.position, t.position + t.forward * Vector3.Distance(t.position, new Vector3(1f, 2.2f, -6f)), _cam.fieldOfView);
        }

        // ------------------------------------------------------------------ camera

        void LateUpdate()
        {
            if (_cam == null || (!_active && !_returning)) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            if (_active)
            {
                _goal = _goal.Clamped(_focus != null ? _minDistance : 3f, _focus != null);
                if (_focus != null)
                {
                    var centre = _focus.WorldBounds().center + _panOffset; // boats bob and sail: keep them in frame
                    _goal.pivot = _flyT >= 1f ? Vector3.Lerp(_goal.pivot, centre, 1f - Mathf.Exp(-5f * dt)) : centre;
                }
            }

            if (_flyT < 1f)
            {
                _flyT = Mathf.Min(1f, _flyT + dt / _flyTime);
                float s = _flyT * _flyT * _flyT * (_flyT * (_flyT * 6f - 15f) + 10f); // smootherstep
                _pose = OrbitPose.Blend(_from, _goal, s, _lift);
            }
            else
            {
                float k = 1f - Mathf.Exp(-12f * dt);
                _pose = OrbitPose.Blend(_pose, _goal, k, 0f);
            }

            var rot = _pose.Rotation;
            var pos = _pose.Position;

            if (_active && _flyT >= 1f)
            {
                // do not go through a house, the pier or the beach: pull in quickly, ease back out
                float free = FreeDistance(_pose.pivot, pos, _pose.distance);
                _pulled = free < _pulled ? free : Mathf.Lerp(_pulled, free, 1f - Mathf.Exp(-3f * dt));
                pos = _pose.pivot - rot * Vector3.forward * Mathf.Min(_pulled, _pose.distance);
            }

            if (_active)
            {
                float need = Mathf.Max(0f, OrbitPose.FloorY(pos, GroundY(pos)) - pos.y);
                _floorLift = need > _floorLift ? need : Mathf.Lerp(_floorLift, need, 1f - Mathf.Exp(-4f * dt));
                if (_floorLift > 0.001f)
                {
                    pos.y += _floorLift;
                    rot = Quaternion.LookRotation(_pose.pivot - pos);
                }
            }

            _cam.transform.SetPositionAndRotation(pos, rot);
            _cam.fieldOfView = _pose.fov;
            ApplyShift(_active && _focus != null && !_photo ? CardShift : 0f, dt);

            if (_returning && _flyT >= 1f)
            {
                _returning = false;
                _cam.transform.SetPositionAndRotation(_homePos, _homeRot);
                _cam.fieldOfView = _homeFov;
                _shift = 0f;
                _cam.ResetProjectionMatrix();
            }
        }

        /// <summary>Slides the picture left so the model stays clear of the info card, without moving the orbit centre.</summary>
        void ApplyShift(float target, float dt)
        {
            _shift = Mathf.Lerp(_shift, target, 1f - Mathf.Exp(-5f * dt));
            _cam.ResetProjectionMatrix();
            if (_shift < 0.002f) return;
            var m = _cam.projectionMatrix;
            m.m02 = _shift;
            _cam.projectionMatrix = m;
        }

        void FindColliders()
        {
            _occluders.Clear();
            _shore = ColliderOf("World/Environment/Dock_Shore");
            _pier = ColliderOf("World/Environment/Dock_Pier/Dock_Pier");
            if (_shore != null) _occluders.Add(_shore);
            if (_pier != null) _occluders.Add(_pier);
            foreach (var e in _exhibits)
            {
                if (e.isPerson || e.root == null) continue;
                var box = e.root.GetComponent<BoxCollider>();
                if (box != null && box.bounds.size.sqrMagnitude > 6f) _occluders.Add(box); // small things never block
            }
        }

        static Collider ColliderOf(string path)
        {
            var go = GameObject.Find(path);
            return go != null ? go.GetComponent<Collider>() : null;
        }

        float FreeDistance(Vector3 pivot, Vector3 pos, float distance)
        {
            if (distance < 0.5f) return distance;
            var dir = (pos - pivot) / distance;
            int n = Physics.SphereCastNonAlloc(pivot, 0.25f, dir, Hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float free = distance;
            for (int i = 0; i < n; i++)
            {
                // distance 0 = the sphere already starts inside it (the model being looked at)
                if (Hits[i].distance <= 0f || Hits[i].distance >= free || !_occluders.Contains(Hits[i].collider)) continue;
                free = Hits[i].distance;
            }
            return Mathf.Max(free, 1f);
        }

        float GroundY(Vector3 p)
        {
            var down = new Ray(new Vector3(p.x, 30f, p.z), Vector3.down);
            float y = float.MinValue;
            if (_shore != null && _shore.Raycast(down, out var hs, 60f)) y = hs.point.y;
            // under the lamp posts and roofs of the pier only the deck matters
            if (_pier != null && _pier.Raycast(new Ray(new Vector3(p.x, 2.2f, p.z), Vector3.down), out var hp, 4f)) y = Mathf.Max(y, hp.point.y);
            return y;
        }

        // ------------------------------------------------------------------ highlight

        void Draw(Exhibit e, float strength)
        {
            if (_highlight == null || _cam == null) return;
            _highlightBlock.SetFloat(StrengthId, strength);
            var rp = new RenderParams(_highlight) { camera = _cam, matProps = _highlightBlock };
            for (int i = 0; i < e.meshes.Count; i++)
            {
                var r = e.meshes[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                var mesh = r is SkinnedMeshRenderer skin ? Posed(skin) : Exhibit.MeshOf(r);
                var matrix = r.transform.localToWorldMatrix;
                for (int s = 0; s < mesh.subMeshCount; s++) Graphics.RenderMesh(rp, mesh, s, matrix);
            }
        }

        readonly Dictionary<SkinnedMeshRenderer, Mesh> _posed = new Dictionary<SkinnedMeshRenderer, Mesh>();

        /// <summary>The glow has to follow the pose the person is in, so bake it (only while highlighted).</summary>
        Mesh Posed(SkinnedMeshRenderer skin)
        {
            if (!_posed.TryGetValue(skin, out var mesh)) _posed[skin] = mesh = new Mesh();
            skin.BakeMesh(mesh);
            return mesh;
        }

        Exhibit _dockHover;
        string _dockHoverKey = "";

        void DrawDockHover()
        {
            string key = _dock.HoverKey;
            if (string.IsNullOrEmpty(key)) { _dockHoverKey = ""; _dockHover = null; return; }
            if (key != _dockHoverKey)
            {
                _dockHoverKey = key;
                _cam = Camera.main;
                _dockHover = null;
                var go = GameObject.Find(key);
                if (go == null) return;
                _dockHover = new Exhibit { root = go.transform };
                DockExhibits.Collect(go.transform, _dockHover.meshes);
            }
            if (_dockHover != null && _dockHover.Alive) Draw(_dockHover, 0.7f);
        }
    }
}
