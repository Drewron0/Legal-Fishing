// The film look of a story dialogue: no flat portrait (the speaker is there in 3D), black bars slide in, the HUD
// fades out of the way (toasts stay), the line types itself out and the choices stand at the right so the speaker's
// hands stay in view. Tutorials keep the plain dialogue box.
// Lives on the dialogue overlay; DockModalsController tells it what it is showing.
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DermagaLestari
{
    public sealed class DialogueCinema : MonoBehaviour
    {
        const float BarHeight = 80f, BarSeconds = 0.5f, CharsPerSecond = 45f;
        const float PlainDim = 0.36f, FilmDim = 0.08f, PortraitLeft = 252f, FilmLeft = 52f;

        /// <summary>Width of one choice button.</summary>
        public static float ChoiceWidth(bool film) => film ? 560f : 660f;

        Image _dim;
        RectTransform _choices;
        GameObject _portrait;
        TextMeshProUGUI _line;
        RectTransform _top, _bottom;
        CanvasGroup _hud;
        bool _film;
        float _in, _typed;
        int _closedFrame = -10;

        public bool IsTyping => _line != null && _film && _typed < _line.text.Length;

        public void Init(Image dim, GameObject portrait, TextMeshProUGUI line, RectTransform choices)
        {
            _dim = dim;
            _choices = choices;
            _portrait = portrait;
            _line = line;
            _top = Bar("FilmBarTop", 1f);
            _bottom = Bar("FilmBarBottom", 0f);
        }

        RectTransform Bar(string name, float edge)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(transform, false);
            rt.SetAsFirstSibling(); // behind the speech box and the choices
            rt.anchorMin = new Vector2(0f, edge);
            rt.anchorMax = new Vector2(1f, edge);
            rt.pivot = new Vector2(0.5f, edge);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.black;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>A line is being put on screen; call after its text is set.</summary>
        public void Show(bool film)
        {
            _film = film;
            _portrait.SetActive(!film);
            var left = _line.rectTransform.offsetMin;
            _line.rectTransform.offsetMin = new Vector2(film ? FilmLeft : PortraitLeft, left.y);
            var dim = _dim.color;
            dim.a = film ? FilmDim : PlainDim;
            _dim.color = dim;
            _choices.anchorMin = _choices.anchorMax = _choices.pivot = new Vector2(film ? 1f : 0.5f, 0f);
            _choices.anchoredPosition = new Vector2(film ? -24f : 0f, _choices.anchoredPosition.y);
            _choices.sizeDelta = new Vector2(ChoiceWidth(film) + 40f, _choices.sizeDelta.y);
            _top.gameObject.SetActive(film);
            _bottom.gameObject.SetActive(film);
            _typed = 0f;
            _line.maxVisibleCharacters = film ? 0 : int.MaxValue;
            Apply();
        }

        /// <summary>Shows the rest of the line at once. False when there was nothing left to type.</summary>
        public bool FinishTyping()
        {
            if (!IsTyping) return false;
            _typed = _line.text.Length;
            _line.maxVisibleCharacters = int.MaxValue;
            return true;
        }

        void OnEnable()
        {
            // a reply that follows a choice closes and reopens the box in one frame: the bars stay where they are
            if (Time.frameCount - _closedFrame > 1) _in = 0f;
        }

        void OnDisable()
        {
            _closedFrame = Time.frameCount;
            if (_hud != null) { _hud.alpha = 1f; _hud.blocksRaycasts = true; }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _in = Mathf.MoveTowards(_in, 1f, dt / BarSeconds);
            if (IsTyping)
            {
                _typed += CharsPerSecond * dt;
                _line.maxVisibleCharacters = IsTyping ? (int)_typed : int.MaxValue;
            }
            Apply();
        }

        void Apply()
        {
            float s = _in * _in * (3f - 2f * _in);
            if (_film)
            {
                _top.sizeDelta = new Vector2(0f, BarHeight * s);
                _bottom.sizeDelta = new Vector2(0f, BarHeight * s);
            }
            var hud = Hud();
            if (hud == null) return;
            hud.alpha = _film ? 1f - s : 1f;
            hud.blocksRaycasts = !_film;
        }

        CanvasGroup Hud()
        {
            if (_hud != null) return _hud;
            var controller = GameHUDController.Instance;
            var canvas = controller != null ? controller.transform.Find("GameHUDCanvas") : null;
            if (canvas == null) return null;
            _hud = canvas.GetComponent<CanvasGroup>();
            if (_hud == null) _hud = canvas.gameObject.AddComponent<CanvasGroup>();
            var toast = canvas.Find("ToastBanner");
            if (toast != null) // news such as a fine at the dock must still be read during the scene
            {
                var own = toast.GetComponent<CanvasGroup>();
                if (own == null) own = toast.gameObject.AddComponent<CanvasGroup>();
                own.ignoreParentGroups = true;
            }
            return _hud;
        }
    }
}
