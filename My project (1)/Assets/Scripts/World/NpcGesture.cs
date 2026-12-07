// Plays the gesture clips made in Blender (Blender/Characters_NPC.blend) on a story NPC: "diam" loops, every other
// clip plays once and settles back into it. Added to the NPC_ prefabs by DLPrefabBuilder. No allocations per frame.
using UnityEngine;

namespace DermagaLestari.World
{
    public sealed class NpcGesture : MonoBehaviour
    {
        public const string Idle = "diam";
        const float Fade = 0.35f;

        Animation _anim;
        AnimationState _state; // the gesture being played, null while idle
        string _current = Idle;
        bool _warned;

        /// <summary>Clip being played, for tests and debugging.</summary>
        public string Current => _current;

        void Awake()
        {
            _anim = GetComponentInChildren<Animation>();
            if (_anim == null || _anim.GetClip(Idle) == null) { enabled = false; return; }
            _anim.playAutomatically = false;
            foreach (AnimationState s in _anim) s.wrapMode = WrapMode.ClampForever;
            var idle = _anim[Idle];
            idle.wrapMode = WrapMode.Loop;
            // neighbours do not breathe in step
            idle.time = Mathf.Abs(transform.position.x * 1.7f + transform.position.z * 0.9f) % idle.length;
        }

        void OnEnable()
        {
            if (_anim == null) return;
            _current = Idle;
            _state = null;
            _anim.Play(Idle);
        }

        public void Play(string clip)
        {
            if (!isActiveAndEnabled) return;
            if (string.IsNullOrEmpty(clip) || clip == Idle) { Rest(); return; }
            if (_anim.GetClip(clip) == null)
            {
                if (!_warned) Debug.LogWarning($"[DL] {name}: tidak ada klip gerak '{clip}', cek properti gerak di Cerita_Adegan.blend");
                _warned = true;
                Rest();
                return;
            }
            if (clip == _current) return; // still going from the previous line
            _current = clip;
            _state = _anim[clip];
            _state.time = 0f;
            _anim.CrossFade(clip, Fade);
        }

        public void Rest()
        {
            if (!isActiveAndEnabled || _current == Idle) return;
            _current = Idle;
            _state = null;
            _anim.CrossFade(Idle, Fade);
        }

        void Update()
        {
            if (_state != null && _state.time >= _state.length - Fade) Rest();
        }
    }
}
