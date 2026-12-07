// Screen layer of the dock explore mode (Docs/13): the "Jelajah" button on the dock, and inside the mode a title plaque,
// the bar of views and tools, the name tag at the pointer and the info card of the model being looked at.
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public sealed class DockExploreUI
    {
        const float CardWidth = 440f, CardChrome = 64f + 22f + 40f; // header strip + paddings of CreateModalCard
        const int MaxParts = 7; // six tools on deck plus the way back to the whole boat
        const string Hint = "Seret untuk memutar, gulir untuk zoom, klik model untuk melihatnya";

        readonly DockExploreController _owner;
        readonly Canvas _canvas;
        readonly RectTransform _canvasRt;
        readonly GameObject _entry, _mode, _hoverTag;
        readonly RectTransform _hoverRt;
        readonly TextMeshProUGUI _title, _hoverText, _tourLabel, _timeLabel;

        readonly UIStyleHelper.ModalCard _card;
        readonly TextMeshProUGUI _desc, _tip, _count, _actionText;
        readonly GameObject _partsGrid, _actionRow;
        readonly Button[] _parts = new Button[MaxParts];
        readonly TextMeshProUGUI[] _partText = new TextMeshProUGUI[MaxParts];

        string _hoverName;

        public DockExploreUI(DockExploreController owner)
        {
            _owner = owner;
            _canvas = UIStyleHelper.CreateOverlayCanvas("DockExploreCanvas", 12);
            _canvasRt = (RectTransform)_canvas.transform;

            // ---------------------------------------------------------------- on the dock: the way in
            var enter = UIStyleHelper.CreateButton(_canvasRt, "BtnExplore", "Jelajah", Tone.Ocean, owner.Enter, new Vector2(180f, 52f), Color.white, "ico_compass");
            var enterRt = (RectTransform)enter.transform;
            enterRt.anchorMin = enterRt.anchorMax = enterRt.pivot = new Vector2(1f, 1f);
            enterRt.anchoredPosition = new Vector2(-18f, -84f);
            UIStyleHelper.AddTooltip(enter.gameObject, "Lihat dermaga dari dekat (C)");
            _entry = enter.gameObject;
            _entry.SetActive(false);

            var mode = new GameObject("ExploreMode").AddComponent<RectTransform>();
            mode.SetParent(_canvasRt, false);
            mode.anchorMin = Vector2.zero; mode.anchorMax = Vector2.one;
            mode.offsetMin = mode.offsetMax = Vector2.zero;
            _mode = mode.gameObject;

            // ---------------------------------------------------------------- title plaque
            var plaque = UIStyleHelper.CreatePanel(mode, "ExplorePlaque", Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(680f, 80f));
            plaque.pivot = new Vector2(0.5f, 1f);
            UIStyleHelper.ApplySprite(plaque.GetComponent<Image>(), UIStyleHelper.HeaderSprite);
            UIStyleHelper.AddFasteners(plaque, UIStyleHelper.PlateKind.Modal, 10f, 13f);
            plaque.GetComponent<Image>().raycastTarget = false;
            UIStyleHelper.AddSoftShadow(plaque);
            _title = UIStyleHelper.CreateText(plaque, "Title", "Jelajah dermaga", UIStyleHelper.TextRole.H2, UIStyleHelper.Parchment, TextAnchor.MiddleCenter);
            _title.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 32f);
            _title.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -8f);
            var hint = UIStyleHelper.CreateCaptionText(plaque, "Hint", Hint, TextAnchor.MiddleCenter, UIStyleHelper.GoldBrass);
            hint.rectTransform.offsetMin = new Vector2(UIStyleHelper.StripPad, 10f);
            hint.rectTransform.offsetMax = new Vector2(-UIStyleHelper.StripPad, -48f);
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            hint.enableAutoSizing = true; hint.fontSizeMin = UIStyleHelper.MinFontFit; hint.fontSizeMax = UIStyleHelper.CaptionSize;

            // ---------------------------------------------------------------- views and tools
            int views = DockExploreController.ViewCount;
            var tile = new Vector2(108f, 66f); // "Kampung" needs 84 px between the round ends
            float width = 80f + (views + 4) * tile.x + (views + 4) * 6f + 8f; // end paddings, tiles, spacings, gap
            var bar = UIStyleHelper.CreatePanel(mode, "ExploreBar", Color.white,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(width, 84f));
            bar.pivot = new Vector2(0.5f, 0f);
            UIStyleHelper.ApplySprite(bar.GetComponent<Image>(), UIStyleHelper.BarSprite);
            UIStyleHelper.AddFasteners(bar, UIStyleHelper.PlateKind.Modal, 11f, 14f);
            var hl = UIStyleHelper.AddHorizontalLayout(bar.gameObject, 6, 10);
            hl.padding = new RectOffset(40, 40, 8, 8);
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childForceExpandWidth = false;

            for (int i = 0; i < views; i++)
            {
                int index = i;
                var b = UIStyleHelper.CreateIconTileButton(bar, "BtnView" + i, DockExploreController.ViewIcon(i),
                    DockExploreController.ViewName(i), Tone.Ocean, () => owner.GoView(index), tile);
                UIStyleHelper.AddTooltip(b.gameObject, "Sudut " + DockExploreController.ViewName(i).ToLowerInvariant() + " (" + (i + 1) + ")");
                NoNavigation(b);
            }
            var gap = new GameObject("Gap").AddComponent<RectTransform>(); // views | tools
            gap.SetParent(bar, false);
            gap.sizeDelta = new Vector2(8f, tile.y);

            var tour = UIStyleHelper.CreateIconTileButton(bar, "BtnTour", "ico_play", "Tur", Tone.Amber, owner.ToggleTour, tile);
            UIStyleHelper.AddTooltip(tour.gameObject, "Tur otomatis keliling dermaga (Spasi)");
            _tourLabel = tour.GetComponentInChildren<TextMeshProUGUI>();
            var time = UIStyleHelper.CreateIconTileButton(bar, "BtnTime", "ico_clock", "Waktu", Tone.Amber, owner.CycleTime, tile);
            UIStyleHelper.AddTooltip(time.gameObject, "Lihat pagi, siang, sore, senja (T)");
            _timeLabel = time.GetComponentInChildren<TextMeshProUGUI>();
            var photo = UIStyleHelper.CreateIconTileButton(bar, "BtnPhoto", "ico_star", "Foto", Tone.Slate, owner.TogglePhoto, tile);
            UIStyleHelper.AddTooltip(photo.gameObject, "Sembunyikan menu (H)");
            var exit = UIStyleHelper.CreateIconTileButton(bar, "BtnExploreExit", "ico_close", "Selesai", Tone.Crimson, owner.Exit, tile);
            UIStyleHelper.AddTooltip(exit.gameObject, "Kembali ke dermaga (Esc)");
            NoNavigation(tour); NoNavigation(time); NoNavigation(photo); NoNavigation(exit);

            // ---------------------------------------------------------------- name tag at the pointer
            _hoverRt = UIStyleHelper.CreatePanel(mode, "HoverTag", UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(160f, 40f));
            _hoverRt.pivot = new Vector2(0f, 0f);
            var tagImg = _hoverRt.GetComponent<Image>();
            UIStyleHelper.ApplySprite(tagImg, UIStyleHelper.PillSprite);
            tagImg.raycastTarget = false;
            _hoverText = UIStyleHelper.CreateText(_hoverRt, "Label", "", UIStyleHelper.TextRole.H3, Color.white, TextAnchor.MiddleCenter);
            _hoverText.textWrappingMode = TextWrappingModes.NoWrap;
            _hoverTag = _hoverRt.gameObject;
            _hoverTag.SetActive(false);

            // ---------------------------------------------------------------- info card (standard card, no dimming)
            _card = UIStyleHelper.CreateModalCard(mode, "ExploreCard", new Vector2(CardWidth, 420f), "", () => owner.GoView(0), false, 64f, "ico_book");
            var back = _card.backdrop.GetComponent<Image>();
            back.color = Color.clear; back.raycastTarget = false;
            _card.card.anchorMin = _card.card.anchorMax = _card.card.pivot = new Vector2(1f, 0.5f);
            _card.card.anchoredPosition = new Vector2(-24f, 8f);
            NoNavigation(_card.close);

            var column = UIStyleHelper.AddVerticalLayout(_card.body.gameObject, 12, 0);
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true; column.childControlHeight = true;
            column.childForceExpandWidth = true; column.childForceExpandHeight = false;

            _desc = UIStyleHelper.CreateBodyText(_card.body, "Desc", "", TextAnchor.UpperLeft, UIStyleHelper.TextBody);
            _desc.lineSpacing = 6f;
            _tip = UIStyleHelper.CreateCaptionText(_card.body, "Tip", "", TextAnchor.UpperLeft, UIStyleHelper.GoldBrass);
            _tip.textWrappingMode = TextWrappingModes.Normal;

            var grid = new GameObject("Parts").AddComponent<GridLayoutGroup>();
            grid.transform.SetParent(_card.body, false);
            grid.cellSize = new Vector2(168f, 44f);
            grid.spacing = new Vector2(8f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            _partsGrid = grid.gameObject;
            for (int i = 0; i < MaxParts; i++)
            {
                int index = i;
                _parts[i] = UIStyleHelper.CreateButton(grid.transform, "BtnPart" + i, "Alat", Tone.Slate, () => owner.FocusPart(index), grid.cellSize);
                _partText[i] = _parts[i].GetComponentInChildren<TextMeshProUGUI>();
                NoNavigation(_parts[i]);
            }

            var actionRow = Row(_card.body, "ActionRow", 56f);
            var action = UIStyleHelper.CreateButton(actionRow, "BtnExploreAction", "Buka", Tone.Emerald, owner.DoCardAction, new Vector2(264f, 52f));
            _actionText = action.GetComponentInChildren<TextMeshProUGUI>();
            _actionRow = actionRow.gameObject;
            NoNavigation(action);

            var nav = Row(_card.body, "NavRow", 52f);
            var prev = UIStyleHelper.CreateCircleButton(nav, "BtnPrev", "ico_arrow_left", Tone.Slate, () => owner.Step(-1), 46f);
            ((RectTransform)prev.transform).anchoredPosition = new Vector2(-110f, 2f);
            var next = UIStyleHelper.CreateCircleButton(nav, "BtnNext", "ico_arrow_right", Tone.Slate, () => owner.Step(1), 46f);
            ((RectTransform)next.transform).anchoredPosition = new Vector2(110f, 2f);
            _count = UIStyleHelper.CreateCaptionText(nav, "Count", "", TextAnchor.MiddleCenter);
            NoNavigation(prev); NoNavigation(next);

            _card.backdrop.gameObject.SetActive(false);
            _mode.SetActive(false);
        }

        static RectTransform Row(Transform parent, string name, float height)
        {
            var rt = new GameObject(name).AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;
            return rt;
        }

        // space and the arrows move the camera: a clicked button must not keep the keyboard
        static void NoNavigation(Selectable s)
        {
            if (s != null) s.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        public void Destroy()
        {
            if (_canvas != null) Object.Destroy(_canvas.gameObject);
        }

        public void SetEntry(bool visible)
        {
            if (_entry != null && _entry.activeSelf != visible) _entry.SetActive(visible);
        }

        public void SetExploring(bool on)
        {
            if (_mode == null) return; // the scene is being torn down
            _mode.SetActive(on);
            _entry.SetActive(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (!on) return;
            SetTour(false);
            _timeLabel.text = "Waktu";
        }

        public void SetPhoto(bool photo)
        {
            _canvas.enabled = !photo;
        }

        public void SetTitle(string title) => _title.text = title;
        public void SetTour(bool on) => _tourLabel.text = on ? "Henti" : "Tur";
        public void SetTimeLabel(string label) => _timeLabel.text = label;

        public void SetHoverName(string name, Vector2 screen)
        {
            if (name != _hoverName)
            {
                _hoverName = name;
                _hoverTag.SetActive(name != null);
                if (name != null)
                {
                    _hoverText.text = name;
                    _hoverRt.sizeDelta = new Vector2(_hoverText.GetPreferredValues(name, 999f, 0f).x + 36f, 40f);
                }
            }
            if (name == null) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, screen, null, out var lp);
            var size = _canvasRt.rect.size;
            var p = lp + size * 0.5f + new Vector2(18f, 14f);
            p.x = Mathf.Min(p.x, size.x - _hoverRt.sizeDelta.x - 16f);
            p.y = Mathf.Min(p.y, size.y - 56f);
            _hoverRt.anchoredPosition = p;
        }

        /// <summary>The card of a model (or of one of the boat's tools); null hides it.</summary>
        public void ShowCard(Exhibit e, int number, int total)
        {
            _card.backdrop.gameObject.SetActive(e != null);
            if (e == null) return;
            var main = e.owner ?? e;
            UIStyleHelper.SetModalTitle(_card, e.title, e.icon);
            _desc.text = e.text;
            _tip.text = e.tip;
            _tip.gameObject.SetActive(!string.IsNullOrEmpty(e.tip));
            _count.text = number + " dari " + total;

            int parts = 0;
            for (int i = 0; i < MaxParts; i++)
            {
                // the button of the tool being shown is greyed out
                Exhibit p = i < main.parts.Count ? main.parts[i] : null;
                bool whole = i == main.parts.Count && e.owner != null;
                bool on = p != null || whole;
                _parts[i].gameObject.SetActive(on);
                if (!on) continue;
                _partText[i].text = whole ? "Kapal utuh" : p.title;
                _parts[i].interactable = whole || p != e;
                parts++;
            }
            _partsGrid.SetActive(parts > 0);

            _actionRow.SetActive(main.action != ExhibitAction.None);
            if (main.action != ExhibitAction.None) _actionText.text = main.actionLabel;

            LayoutRebuilder.ForceRebuildLayoutImmediate(_card.body);
            _card.card.sizeDelta = new Vector2(CardWidth, LayoutUtility.GetPreferredHeight(_card.body) + CardChrome);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_card.body);
        }
    }
}
