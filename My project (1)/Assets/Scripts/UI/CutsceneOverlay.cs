// What is drawn over an acted story scene: the black fade between places, film bars and the skip button.
// Owned and driven by CutscenePlayer.
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public sealed class CutsceneOverlay
    {
        const float BarHeight = 84f;

        readonly GameObject _root;
        readonly Image _block, _fade;
        readonly RectTransform _top, _bottom;
        readonly Button _skip;
        float _bars, _shownBars = -1f, _shownFade = -1f;

        public CutsceneOverlay(Transform owner, UnityAction onSkip)
        {
            var canvas = UIStyleHelper.CreateOverlayCanvas("CutsceneCanvas", 50); // over modals and toasts
            canvas.transform.SetParent(owner, false);
            _root = canvas.gameObject;

            // while a scene runs nothing underneath may be clicked
            _block = Full(canvas.transform, "Block", Color.clear);
            _top = Bar(canvas.transform, "BarTop", 1f);
            _bottom = Bar(canvas.transform, "BarBottom", 0f);
            _fade = Full(canvas.transform, "Fade", Color.clear);
            _fade.raycastTarget = false;

            _skip = UIStyleHelper.CreateButton(canvas.transform, "BtnSkip", "Lewati", Tone.Slate, onSkip,
                new Vector2(200f, 52f), Color.white, "ico_play");
            var rt = (RectTransform)_skip.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-32f, 16f);
            _root.SetActive(false);
        }

        static Image Full(Transform parent, string name, Color color)
            => UIStyleHelper.CreatePanel(parent, name, color, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
                .GetComponent<Image>();

        static RectTransform Bar(Transform parent, string name, float edge)
        {
            var bar = UIStyleHelper.CreatePanel(parent, name, Color.black, new Vector2(0f, edge), new Vector2(1f, edge),
                Vector2.zero, Vector2.zero);
            bar.pivot = new Vector2(0.5f, edge);
            bar.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().raycastTarget = false;
            return bar;
        }

        /// <param name="running">A scene is playing: bars, skip button and click blocker.</param>
        /// <param name="fade">0 clear, 1 black.</param>
        public void Show(bool running, float fade, float dt)
        {
            _bars = Mathf.MoveTowards(_bars, running ? 1f : 0f, dt * 2.5f);
            bool on = running || fade > 0.001f || _bars > 0.001f;
            if (_root.activeSelf != on) _root.SetActive(on);
            if (!on) return;

            if (_block.raycastTarget != running) _block.raycastTarget = running;
            if (_skip.gameObject.activeSelf != running) _skip.gameObject.SetActive(running);
            if (_bars != _shownBars)
            {
                _shownBars = _bars;
                _top.sizeDelta = _bottom.sizeDelta = new Vector2(0f, BarHeight * _bars);
            }
            if (fade != _shownFade)
            {
                _shownFade = fade;
                _fade.color = new Color(0f, 0f, 0f, fade);
            }
        }

        /// <summary>Taken off the screen at once (pause menu on top).</summary>
        public void Hide()
        {
            if (_root.activeSelf) _root.SetActive(false);
        }
    }
}
