// Derek minigame card for a heavy bubu (rules in TrapWinchLogic). Opened by the HUD when GameManager.TrapWinchHandler fires.
// Hold the crank button (or SPACE) to wind: keep the needle in the green zone. When the bubu is on deck the card closes and
// reports the quality (1 = clean winch) back to GameManager. Style: Docs/13_PRINSIP_DESAIN_UI.md (modal card, header/body/caption only).
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Tone = DermagaLestari.UIStyleHelper.Tone;

namespace DermagaLestari
{
    public class TrapWinchUI : MonoBehaviour
    {
        const float BarW = 520f;

        TrapWinchLogic logic;
        Action<float> done;
        RectTransform needle, progFill, backdrop;
        Image needleImg;
        TextMeshProUGUI status;
        HoldButton crank;
        bool finished;

        /// <summary>Opens the card under <paramref name="canvasRoot"/>; <paramref name="onDone"/> gets the winch quality 0..1.</summary>
        public static void Open(Transform canvasRoot, int fishInside, Action<float> onDone)
        {
            var mc = UIStyleHelper.CreateModalCard(canvasRoot, "DerekBubuPanel", new Vector2(640f, 430f), "Derek Bubu", null, false, 64f, "ico_anchor");
            var ui = mc.backdrop.gameObject.AddComponent<TrapWinchUI>();
            ui.Build(mc, fishInside, onDone);
        }

        void Build(UIStyleHelper.ModalCard mc, int fishInside, Action<float> onDone)
        {
            logic = new TrapWinchLogic(fishInside);
            done = onDone;
            backdrop = mc.backdrop;

            var intro = UIStyleHelper.CreateBodyText(mc.body, "Intro",
                $"Bubu berat, {fishInside} ikan di dalam. Tahan tombol Putar untuk menarik derek. Jaga jarum di zona hijau: merah membuat tali tegang dan ikan lepas.",
                TextAnchor.UpperCenter);
            intro.rectTransform.anchorMin = new Vector2(0f, 0.62f); intro.rectTransform.anchorMax = Vector2.one;
            intro.rectTransform.offsetMin = intro.rectTransform.offsetMax = Vector2.zero;

            // tension bar: slack (dark) | green zone | amber | red above DangerAt, with the needle on top
            var bar = UIStyleHelper.CreatePanel(mc.body, "TensiBar", new Color(0.05f, 0.08f, 0.12f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(BarW, 34f));
            Zone(bar, "Hijau", TrapWinchLogic.ZoneLo, TrapWinchLogic.ZoneHi, new Color(0.20f, 0.72f, 0.40f, 0.95f));
            Zone(bar, "Merah", TrapWinchLogic.DangerAt, 1f, new Color(0.85f, 0.25f, 0.22f, 0.95f));
            needle = UIStyleHelper.CreatePanel(bar, "Jarum", UIStyleHelper.GoldBrass, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, new Vector2(8f, 8f));
            needle.pivot = new Vector2(0.5f, 0.5f);
            needle.offsetMin = new Vector2(-4f, -6f); needle.offsetMax = new Vector2(4f, 6f);
            needleImg = needle.GetComponent<Image>();
            var tl = UIStyleHelper.CreateCaptionText(mc.body, "TensiLabel", "Tegangan tali", TextAnchor.MiddleCenter);
            Place(tl.rectTransform, new Vector2(0f, 52f), new Vector2(BarW, 22f));

            // progress bar: how far the bubu has risen
            var prog = UIStyleHelper.CreatePanel(mc.body, "NaikBar", new Color(0.05f, 0.08f, 0.12f, 0.95f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(BarW, 20f));
            progFill = UIStyleHelper.CreatePanel(prog, "NaikIsi", UIStyleHelper.GoldBrass, Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            progFill.offsetMin = progFill.offsetMax = Vector2.zero;
            var pl = UIStyleHelper.CreateCaptionText(mc.body, "NaikLabel", "Bubu naik", TextAnchor.MiddleCenter);
            Place(pl.rectTransform, new Vector2(0f, -8f), new Vector2(BarW, 22f));

            var btn = UIStyleHelper.CreateButton(mc.body, "Putar", "Putar derek (Spasi)", Tone.Amber, () => { }, new Vector2(300f, 56f), Color.white, "ico_anchor");
            var br = (RectTransform)btn.transform;
            br.anchorMin = br.anchorMax = new Vector2(0.5f, 0f); br.anchoredPosition = new Vector2(0f, 38f);
            crank = btn.gameObject.AddComponent<HoldButton>();

            status = UIStyleHelper.CreateCaptionText(mc.body, "Status", "", TextAnchor.MiddleCenter);
            Place(status.rectTransform, new Vector2(0f, 84f), new Vector2(BarW, 22f), new Vector2(0.5f, 0f));
        }

        static void Zone(RectTransform bar, string name, float lo, float hi, Color c)
        {
            var z = UIStyleHelper.CreatePanel(bar, name, c, new Vector2(lo, 0f), new Vector2(hi, 1f), Vector2.zero, Vector2.zero);
            z.offsetMin = z.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 pos, Vector2 size, Vector2? anchor = null)
        {
            var a = anchor ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = rt.anchorMax = a;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        void Update()
        {
            if (finished || logic == null) return;
            var kb = Keyboard.current;
            bool crankNow = (crank != null && crank.Held) || (kb != null && kb.spaceKey.isPressed);
            logic.Tick(Mathf.Min(Time.deltaTime, 0.05f), crankNow);

            float x = logic.Tension01 * BarW;
            needle.anchoredPosition = new Vector2(x, 0f);
            progFill.anchorMax = new Vector2(Mathf.Clamp01(logic.Progress01), 1f);
            bool inZone = logic.Tension01 >= TrapWinchLogic.ZoneLo && logic.Tension01 <= TrapWinchLogic.ZoneHi;
            bool danger = logic.Tension01 > TrapWinchLogic.DangerAt;
            needleImg.color = danger ? new Color(1f, 0.35f, 0.30f) : UIStyleHelper.GoldBrass;
            status.text = danger ? "Tali tegang! Lepas tombolnya sebentar." : inZone ? "Bagus, terus putar." : logic.Tension01 < TrapWinchLogic.ZoneLo ? "Tali kendur, putar lebih kuat." : "Agak tegang, lepas sedikit.";

            if (logic.Done) Finish();
        }

        void Finish()
        {
            finished = true;
            var cb = done; done = null;
            float q = logic.Quality01;
            Destroy(backdrop.gameObject);
            cb?.Invoke(q);
        }
    }

    /// <summary>Button that reports whether it is held down (pointer pressed on it).</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Held { get; private set; }
        public void OnPointerDown(PointerEventData e) { Held = true; }
        public void OnPointerUp(PointerEventData e) { Held = false; }
        public void OnPointerExit(PointerEventData e) { Held = false; }
        void OnDisable() { Held = false; }
    }
}
