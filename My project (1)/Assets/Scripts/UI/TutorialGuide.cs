// Action-based tutorial (user 2026-12-01: "tutorialnya dibikin action based, bukan cuma teks"). Each step waits for the
// player to actually do it and points at the real button with a pulsing ring and a bouncing arrow, on its own canvas
// above every panel (so it can also point inside the shop, the map or the catch card). It never blocks input.
// Steps: buy bait -> MELAUT -> BERLAYAR -> choose bait -> CAST -> fight -> measure -> check the book -> release/keep ->
// go home -> sell at TPI -> rest. "Lewati" on the board ends it for good (story flag "tutorial_done").
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DermagaLestari
{
    public class TutorialGuide : MonoBehaviour
    {
        public const string DoneFlag = "tutorial_done";
        public static bool BookChecked; // set when the catch card opens the book

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => BookChecked = false;

        Canvas canvas;
        RectTransform ring, arrow, bubble;
        TextMeshProUGUI bubbleTxt;
        float t;

        void Awake()
        {
            canvas = UIStyleHelper.CreateOverlayCanvas("TutorialCanvas", 45);
            canvas.transform.SetParent(transform, false);
            Destroy(canvas.GetComponent<GraphicRaycaster>()); // purely visual: never steals a click

            ring = new GameObject("Ring").AddComponent<RectTransform>();
            ring.SetParent(canvas.transform, false);
            var ri = ring.gameObject.AddComponent<Image>();
            UIStyleHelper.ApplySprite(ri, UIStyleHelper.RingSprite);
            ri.color = new Color(1f, 0.85f, 0.25f, 1f);
            ri.raycastTarget = false;

            var a = UIStyleHelper.CreateIcon(canvas.transform, "Arrow", "ico_arrow_right", 46f, new Color(1f, 0.85f, 0.25f, 1f));
            arrow = a.rectTransform;
            arrow.localEulerAngles = new Vector3(0f, 0f, -90f); // points down

            // short text next to the arrow, so the step is readable even when a panel covers the tutorial board
            bubble = UIStyleHelper.CreatePanel(canvas.transform, "Bubble", UIStyleHelper.Opaque(UIStyleHelper.InkDark), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(320f, 44f));
            UIStyleHelper.ApplySprite(bubble.GetComponent<Image>(), UIStyleHelper.PillSprite);
            bubble.GetComponent<Image>().raycastTarget = false;
            bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
            bubbleTxt = UIStyleHelper.CreateText(bubble, "Txt", "", 15, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            bubbleTxt.rectTransform.offsetMin = new Vector2(24f, 4f);
            bubbleTxt.rectTransform.offsetMax = new Vector2(-24f, -4f);
            Show(false);
        }

        void Show(bool on)
        {
            if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on);
            if (arrow.gameObject.activeSelf != on) arrow.gameObject.SetActive(on);
            if (bubble != null && bubble.gameObject.activeSelf != on) bubble.gameObject.SetActive(on);
        }

        /// <summary>Current step text and the name of the object to point at ("" = nothing to point at).
        /// Returns false when the tutorial is finished or skipped.</summary>
        public static bool Current(GameState s, out string text, out string target)
        {
            text = ""; target = "";
            if (s == null || s.HasFlag(DoneFlag) || s.story.endingShown) return false;
            bool Active(string n) { var g = GameObject.Find(n); return g != null && g.activeInHierarchy; }
            bool caught = s.storage.Count > 0 || s.dailyLedger.fishReleasedCount > 0 || s.dailyLedger.fishKeptCount > 0;
            bool hasBait = s.baitUdangPacks > 0 || s.baitCumiPacks > 0 || !string.IsNullOrEmpty(s.activeBaitId);

            // fight, measuring and sorting come first wherever they happen
            if (Active("MeasurePanel")) { text = "Seret pita kuning sampai <b>ujung ekor</b> saat ikan diam, lalu klik <b>CATAT UKURAN</b>."; target = "BtnRecord"; return true; }
            if (Active("CatchSortPanel"))
            {
                if (!BookChecked) { text = "Belum tahu boleh disimpan? Klik <b>CEK BUKU SAKU</b> dan bandingkan ukurannya."; target = "BtnBook"; return true; }
                text = "Lebih kecil dari batas atau dilindungi? <b>LEPAS</b>. Kalau cukup besar, <b>SIMPAN</b>."; target = "BtnRelease"; return true;
            }

            if (Active("MinigamePanel"))
            {
                text = Active("ReelRing") ? "<b>Tahan SPASI</b> supaya busur hijau terus menutupi ikan."
                                          : "<b>Tekan SPASI</b> saat jarum di hijau (terbaik) atau kuning.";
                target = "BtnReel"; return true;
            }

            if (!s.IsAtSea)
            {
                if (!caught && !hasBait && s.money >= 3000)
                {
                    if (Active("Item_cons_bait_udang")) { text = "Klik <b>Umpan Udang Segar</b> untuk membeli."; target = "Item_cons_bait_udang"; return true; }
                    if (Active("Tab_1")) { text = "Buka tab <b>UMPAN</b>."; target = "Tab_1"; return true; }
                    text = "Umpan membuat ikan cepat menyambar. Klik <b>Toko</b>."; target = "BtnShop"; return true;
                }
                if (!caught)
                {
                    if (Active("Depart_coral_reef")) { text = "Klik <b>BERLAYAR</b> di kartu Terumbu Karang."; target = "Depart_coral_reef"; return true; }
                    text = "Siap melaut. Klik <b>MELAUT</b> (atau klik kapal)."; target = "BtnDepart"; return true;
                }
                if (s.storage.Count > 0)
                {
                    if (Active("SellAllTPI")) { text = "Klik <b>JUAL LEGAL</b>. TPI hanya membeli ikan legal."; target = "SellAllTPI"; return true; }
                    text = "Jual tangkapan: klik <b>Jual</b>."; target = "BtnSell"; return true;
                }
                if (Active("Pick_4")) { text = "Klik <b>Tidur malam</b> untuk mengakhiri hari."; target = "Pick_4"; return true; }
                text = "Hari pertama hampir selesai. Klik <b>Istirahat</b> untuk makan, menunggu atau tidur."; target = "BtnRest"; return true;
            }

            // at sea
            if (caught)
            {
                text = "Bagus! Lanjut memancing, atau klik <b>Pulang</b> untuk menjual di TPI."; target = "BtnReturn"; return true;
            }
            if (hasBait && string.IsNullOrEmpty(s.activeBaitId))
            {
                if (Active("Pick_0")) { text = "Pilih <b>Umpan Udang Segar</b>."; target = "Pick_0"; return true; }
                text = "Pasang umpan: klik <b>Umpan</b>."; target = "BtnBait"; return true;
            }
            text = "Kemudikan <b>W A S D</b> ke gerombolan ikan, lalu klik <b>CAST</b> atau tekan <b>SPASI</b>."; target = "BtnCast"; return true;
        }

        /// <summary>Points at target (by GameObject name) or hides the pointer.</summary>
        public void PointAt(string target, string text = "", bool bubbleOn = false)
        {
            t += Time.unscaledDeltaTime;
            var go = string.IsNullOrEmpty(target) ? null : GameObject.Find(target);
            var rt = go != null ? go.transform as RectTransform : null;
            if (rt == null || !go.activeInHierarchy) { Show(false); return; }
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var srcCanvas = rt.GetComponentInParent<Canvas>();
            Camera cam = srcCanvas != null && srcCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? srcCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            var root = (RectTransform)canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, a, null, out var la);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, b, null, out var lb);
            Vector2 centre = (la + lb) * 0.5f, size = lb - la;
            float pulse = 1f + 0.08f * Mathf.Sin(t * 6f);
            ring.anchoredPosition = centre;
            ring.sizeDelta = new Vector2(Mathf.Abs(size.x) + 22f, Mathf.Abs(size.y) + 22f) * pulse;
            // arrow above the target, or below it when the target is near the top of the screen (would cover titles)
            float halfH = ((RectTransform)canvas.transform).rect.height * 0.5f;
            bool below = centre.y + Mathf.Abs(size.y) * 0.5f + 120f > halfH - 120f;
            float dir = below ? -1f : 1f;
            arrow.localEulerAngles = new Vector3(0f, 0f, below ? 90f : -90f);
            arrow.anchoredPosition = centre + new Vector2(0f, dir * (Mathf.Abs(size.y) * 0.5f + 40f + 8f * Mathf.Sin(t * 5f)));
            string plain = System.Text.RegularExpressions.Regex.Replace(text ?? "", "<.*?>", "");
            if (bubbleTxt.text != plain)
            {
                bubbleTxt.text = plain;
                float w = Mathf.Min(bubbleTxt.GetPreferredValues(plain, 9999f, 0f).x + 52f, 760f);
                bubble.sizeDelta = new Vector2(w, w >= 760f ? 66f : 44f);
            }
            // Inside a window the ring alone marks the button and the step text sits in a fixed bubble on the bottom
            // edge, under every card: an arrow or bubble next to the button covered the card's own text (audit 2026-12-01).
            bubble.anchoredPosition = new Vector2(0f, -halfH + 16f + bubble.sizeDelta.y * 0.5f);
            Show(true);
            if (!bubbleOn) bubble.gameObject.SetActive(false); // only when a panel hides the tutorial board
            else arrow.gameObject.SetActive(false);
        }
    }
}
