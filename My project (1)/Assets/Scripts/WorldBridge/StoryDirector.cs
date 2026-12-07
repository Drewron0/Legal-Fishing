// Plays the Blender story shots while a story dialogue is on screen: glides from the player's view to the shot of the
// line being read, follows its keyframes, and hands the camera back afterwards. The person speaking plays the gesture
// set on the camera. Visual only: nothing in the game state changes. Shots and gestures are edited in
// Blender/Cerita_Adegan.blend, the clips in Blender/Characters_NPC.blend. Spawned by GameBootstrap.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DermagaLestari
{
    [DefaultExecutionOrder(500)] // after the boat follow and explore cameras: the last word on the camera is ours
    public sealed class StoryDirector : MonoBehaviour
    {
        public static StoryDirector Instance { get; private set; }

        /// <summary>The camera is on a story shot, or on its way back.</summary>
        public static bool IsBusy => Instance != null && (Instance._holding || Instance._returning);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null; // Enter Play Mode without domain reload

        const float ReturnSeconds = 0.8f, SceneWaitSeconds = 1f;

        List<StoryShot> _shots;
        Camera _cam;
        BoatCameraFollow _follow;
        Pose _home, _from;
        float _homeFov, _fromFov;
        bool _holding, _returning;

        string _nodeId;
        int _line = -1;
        StoryShot _shot;
        Transform _anchor;
        World.NpcGesture _speaker;
        float _shotTime, _blend, _blendSeconds, _lift, _sceneWait;

        /// <summary>Name of the shot on screen ("" when none), for tests and debugging.</summary>
        public string CurrentShot => _shot != null ? _shot.name : "";

        void Awake()
        {
            Instance = this;
            var asset = Resources.Load<TextAsset>("Story/StoryShots");
            _shots = StoryShots.Parse(asset != null ? asset.text : null);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void LateUpdate()
        {
            // a new scene brings its own camera: whatever we held belonged to the old one
            if ((_holding || _returning) && _cam == null) Forget();

            var menu = MainMenuAndPauseUI.Instance;
            if (menu != null && menu.IsMainMenuOpen) { SnapHome(); return; }

            var hud = GameHUDController.Instance;
            string nodeId = null, npcId = null;
            int line = 0;
            bool story = hud != null && hud.modals != null && hud.modals.TryGetStoryLine(out nodeId, out line, out npcId);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); // a hitch must not jump the camera

            if (!story)
            {
                _sceneWait = 0f;
                if (_holding) StartReturn();
                if (_returning) Return(dt);
                return;
            }

            if (DockExploreController.IsActive) return;
            // the scene is checked only before taking the camera: reading a scene name allocates, and a scene
            // change while holding destroys our camera, which brings us back here
            if (!_holding && (!SceneIsReady(dt) || !Take())) return;

            if (line != _line || nodeId != _nodeId)
            {
                _nodeId = nodeId;
                _line = line;
                Choose(StoryShots.Pick(_shots, nodeId, line, npcId, HasAnchor));
                Act(nodeId, line, npcId);
            }
            if (_shot != null && _anchor != null) Hold(dt);
        }

        /// <summary>Coming back from sea the dialogue arrives before the dock has loaded: wait for the right scene.</summary>
        bool SceneIsReady(float dt)
        {
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null) return false;
            var map = gm.State.IsAtSea ? GameDatabase.GetMap(gm.State.currentLocation) : null;
            string expected = map != null && !string.IsNullOrEmpty(map.sceneName) ? map.sceneName : "DockScene";
            if (SceneManager.GetActiveScene().name == expected) { _sceneWait = 0f; return true; }
            _sceneWait += dt;
            return _sceneWait > SceneWaitSeconds; // a scene opened by hand in the editor: play what is there
        }

        bool Take()
        {
            var cam = Camera.main;
            if (cam == null) return false;
            if (DockExploreController.Instance != null) DockExploreController.Instance.CancelReturn();
            if (!_returning)
            {
                _cam = cam;
                _home = new Pose(cam.transform.position, cam.transform.rotation);
                _homeFov = cam.fieldOfView;
                _follow = cam.GetComponent<BoatCameraFollow>();
                if (_follow != null) _follow.enabled = false;
            }
            _returning = false;
            _holding = true;
            _nodeId = null;
            _line = -1;
            _shot = null;
            return true;
        }

        static bool HasAnchor(string anchor) => FindAnchor(anchor) != null;

        static Transform FindAnchor(string anchor)
        {
            string name = StoryShots.AnchorObjectName(anchor);
            var go = name != null ? GameObject.Find(name) : null;
            return go != null ? go.transform : null;
        }

        void Choose(StoryShot shot)
        {
            if (shot == null || shot == _shot) return; // same speaker, next line: the shot simply carries on
            _shot = shot;
            _anchor = FindAnchor(shot.anchor);
            _shotTime = 0f;
            StartBlend(StoryShots.Sample(shot, 0f, _anchor.position, _anchor.eulerAngles.y, out _).position, shot.masuk);
        }

        /// <summary>Only the person speaking moves; a voice on the radio or the narrator moves nobody.</summary>
        void Act(string nodeId, int line, string npcId)
        {
            var person = FindAnchor(npcId);
            var who = person != null ? person.GetComponent<World.NpcGesture>() : null;
            if (who != _speaker) Quiet();
            _speaker = who;
            if (who != null) who.Play(StoryShots.Gesture(_shots, _shot, nodeId, line, npcId));
        }

        void Quiet()
        {
            if (_speaker != null) _speaker.Rest();
            _speaker = null;
        }

        void StartBlend(Vector3 to, float seconds)
        {
            _from = new Pose(_cam.transform.position, _cam.transform.rotation);
            _fromFov = _cam.fieldOfView;
            float travel = Vector3.Distance(_from.position, to);
            _blend = 0f;
            _blendSeconds = Mathf.Max(seconds, 0.05f) * Mathf.Clamp(travel / 20f, 1f, 1.8f); // far trips take longer
            _lift = Mathf.Clamp((travel - 6f) * 0.12f, 0f, 4f); // arc over the harbour instead of through it
        }

        void Hold(float dt)
        {
            _shotTime += dt;
            var pose = StoryShots.Sample(_shot, _shotTime, _anchor.position, _anchor.eulerAngles.y, out float fov);
            Apply(pose, fov, dt);
        }

        void StartReturn()
        {
            Quiet();
            _holding = false;
            _returning = true;
            StartBlend(_home.position, ReturnSeconds);
        }

        void Return(float dt)
        {
            Apply(_home, _homeFov, dt);
            if (_blend >= 1f) SnapHome();
        }

        void Apply(Pose to, float fov, float dt)
        {
            _blend = Mathf.Min(1f, _blend + dt / _blendSeconds);
            float s = _blend * _blend * _blend * (_blend * (_blend * 6f - 15f) + 10f); // smootherstep
            var at = Vector3.Lerp(_from.position, to.position, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * _lift);
            _cam.transform.SetPositionAndRotation(at, Quaternion.Slerp(_from.rotation, to.rotation, s));
            _cam.fieldOfView = Mathf.Lerp(_fromFov, fov, s);
        }

        void SnapHome()
        {
            if (!_holding && !_returning) return;
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(_home.position, _home.rotation);
                _cam.fieldOfView = _homeFov;
            }
            Forget();
        }

        void Forget()
        {
            Quiet();
            if (_follow != null) _follow.enabled = true;
            _follow = null;
            _holding = _returning = false;
            _shot = null;
            _anchor = null;
            _nodeId = null;
            _line = -1;
        }
    }
}
