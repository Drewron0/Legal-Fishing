// Action-based tutorial (user 2026-12-01: "tutorialnya dibikin action based, bukan cuma teks"). Each step waits for the
// player to actually do it and points at the real button with a pulsing ring and a bouncing arrow, on its own canvas
// above every panel (so it can also point inside the shop, the map or the catch card). It never blocks input.
// Steps: buy bait -> MELAUT -> BERLAYAR -> choose bait -> CAST -> fight -> measure -> check the book -> release/keep ->
// go home -> sell at TPI -> rest. "Lewati" on the board ends it for good (story flag "tutorial_done").
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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
        RectTransform ring, arrow, arrowShadow, bubble;
        TextMeshProUGUI bubbleTxt;
        float t;
        string scrolledTo = "";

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

            var rs = ring.gameObject.AddComponent<Shadow>(); // hard lip under the ring, like the day plaque
            rs.effectColor = new Color(0.02f, 0.015f, 0.01f, 0.6f); rs.effectDistance = new Vector2(0f, -4f); rs.useGraphicAlpha = false;

            var asd = UIStyleHelper.CreateIcon(canvas.transform, "ArrowShadow", "ico_arrow_right", 46f, new Color(0.02f, 0.015f, 0.01f, 0.6f));
            arrowShadow = asd.rectTransform;
            var a = UIStyleHelper.CreateIcon(canvas.transform, "Arrow", "ico_arrow_right", 46f, new Color(1f, 0.85f, 0.25f, 1f));
            arrow = a.rectTransform;
            arrow.localEulerAngles = new Vector3(0f, 0f, -90f); // points down

            // short text next to the arrow, so the step is readable even when a panel covers the tutorial board
            bubble = UIStyleHelper.CreatePanel(canvas.transform, "Bubble", UIStyleHelper.Opaque(UIStyleHelper.InkDark), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(360f, 52f));
            UIStyleHelper.ApplySprite(bubble.GetComponent<Image>(), UIStyleHelper.PillSprite);
            bubble.GetComponent<Image>().raycastTarget = false;
            bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f);
            UIStyleHelper.AddSoftShadow(bubble);
            bubbleTxt = UIStyleHelper.CreateBodyText(bubble, "Txt", "", TextAnchor.MiddleCenter, Color.white);
            bubbleTxt.rectTransform.offsetMin = new Vector2(24f, 6f);
            bubbleTxt.rectTransform.offsetMax = new Vector2(-24f, -6f);
            Show(false);
        }

        // the arrow's shadow follows it (position, tilt, visibility) a few pixels lower
        void LateUpdate()
        {
            if (arrowShadow == null || arrow == null) return;
            bool on = arrow.gameObject.activeSelf;
            if (arrowShadow.gameObject.activeSelf != on) arrowShadow.gameObject.SetActive(on);
            if (!on) return;
            arrowShadow.localEulerAngles = arrow.localEulerAngles;
            arrowShadow.anchoredPosition = arrow.anchoredPosition + new Vector2(0f, -5f);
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
            // first day only (user 2026-12-01: "tutorial sampai hari pertama saja, hari kedua jangan")
            if (s == null || s.HasFlag(DoneFlag) || s.story.endingShown || s.day > 1) return false;
            bool Active(string n) { var g = GameObject.Find(n); return g != null && g.activeInHierarchy; }
            bool caught = s.storage.Count > 0 || s.dailyLedger.fishReleasedCount > 0 || s.dailyLedger.fishKeptCount > 0;
            bool hasBait = s.baitUdangPacks > 0 || s.baitCumiPacks > 0 || s.GetStock("cons_bait_teri") > 0 || s.GetStock("cons_bait_cacing") > 0 || s.GetStock("cons_bait_layang") > 0 || !string.IsNullOrEmpty(s.activeBaitId);

            // fight, measuring and sorting come first wherever they happen
            if (Active("MeasurePanel")) { text = "Seret pita kuning sampai ujung ekor, lalu klik Catat ukuran."; target = "BtnRecord"; return true; }
            if (Active("CatchSortPanel"))
            {
                if (!BookChecked) { text = "Cek Buku Saku: bandingkan ukurannya dengan batas Lm."; target = "BtnBook"; return true; }
                // point at the right answer for this fish (user 2026-12-01: a legal fish must not be pointed at "Lepas")
                var f = GameHUDController.Instance != null ? GameHUDController.Instance.SortingFish : null;
                bool keep = f != null && f.status == FishLegalStatus.LegalSize;
                text = keep ? "Ukurannya cukup dan tidak dilindungi. Klik Simpan." : "Terlalu kecil atau dilindungi. Klik Lepas.";
                target = keep ? "BtnKeep" : "BtnRelease"; return true;
            }

            if (Active("MinigamePanel"))
            {
                text = Active("ReelRing") ? "Tahan Spasi supaya busur hijau terus menutupi ikan."
                     : Active("Chase") ? "Geser umpan ke bawah ikan (A D). Saat ikan menyambar, tekan Spasi berkali-kali sampai bar penuh."
                                          : "Hentak (Spasi) saat pelampung masuk zona hijau atau kuning.";
                target = "BtnReel"; return true;
            }

            if (!s.IsAtSea)
            {
                if (!caught && !hasBait && s.money >= 3000)
                {
                    if (Active("Item_cons_bait_udang")) { text = "Klik Umpan Udang Segar untuk membeli."; target = "Item_cons_bait_udang"; return true; }
                    if (Active("Tab_1")) { text = "Buka tab Umpan."; target = "Tab_1"; return true; }
                    text = "Beli umpan dulu supaya ikan cepat menyambar. Klik Toko."; target = "BtnShop"; return true;
                }
                if (!caught)
                {
                    if (Active("Depart_coral_reef")) { text = "Klik Berlayar di kartu Terumbu Karang."; target = "Depart_coral_reef"; return true; }
                    text = "Siap melaut. Klik Melaut atau klik kapalmu."; target = "BtnDepart"; return true;
                }
                if (s.storage.Count > 0)
                {
                    if (Active("SellAllTPI")) { text = "Klik Jual legal. TPI hanya membeli ikan legal."; target = "SellAllTPI"; return true; }
                    text = "Jual tangkapanmu. Klik Jual."; target = "BtnSell"; return true;
                }
                if (Active("Pick_3")) { text = "Klik Tidur Malam untuk mengakhiri hari pertama."; target = "Pick_3"; return true; }
                text = "Terakhir, klik Istirahat lalu tidur untuk menutup hari."; target = "BtnRest"; return true;
            }

            // at sea
            if (caught)
            {
                // keep fishing as long as you like: no pointer, the next step starts when you choose Pulang yourself
                text = "Bagus! Pancing lagi sesukamu. Kalau palka cukup, klik Pulang."; target = ""; return true;
            }
            if (hasBait && string.IsNullOrEmpty(s.activeBaitId))
            {
                if (Active("Pick_0")) { text = "Pilih Umpan Udang Segar."; target = "Pick_0"; return true; }
                text = "Pasang umpan dulu. Klik Umpan."; target = "BtnBait"; return true;
            }
            text = "Kemudikan dengan W A S D ke gerombolan ikan, lalu tekan Spasi."; target = "BtnCast"; return true;
        }

        static readonly List<RaycastResult> hitBuffer = new List<RaycastResult>();

        /// <summary>True when the topmost UI under the target's centre belongs to something else (a window opened over it).
        /// The ring lives on the topmost canvas, so without this test it floated over the Fishdex pointing at buttons
        /// hidden behind it (tester 2026-12-06).</summary>
        static bool IsCovered(RectTransform target, Vector2 screenPoint)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            hitBuffer.Clear();
            es.RaycastAll(new PointerEventData(es) { position = screenPoint }, hitBuffer);
            foreach (var h in hitBuffer)
            {
                if (!(h.module is GraphicRaycaster) || h.gameObject == null) continue;
                var t = h.gameObject.transform;
                return !(t.IsChildOf(target) || target.IsChildOf(t));
            }
            return false;
        }

        /// <summary>Points at target (by GameObject name) or hides the pointer.</summary>
        public void PointAt(string target, string text = "", bool bubbleOn = false)
        {
            t += Time.unscaledDeltaTime;
            var go = string.IsNullOrEmpty(target) ? null : GameObject.Find(target);
            var rt = go != null ? go.transform as RectTransform : null;
            if (rt == null || !go.activeInHierarchy) { Show(false); return; }
            // a target inside a scroll list: scroll it into view once per step, and hide the ring while it is scrolled
            // out of the window, so the ring never floats over empty space (tester 2026-12-05: the yellow box stayed put)
            var scroll = rt.GetComponentInParent<ScrollRect>();
            if (scroll != null && scroll.viewport != null && scroll.content != null && rt != scroll.content)
            {
                var view = scroll.viewport;
                var tb = RectTransformUtility.CalculateRelativeRectTransformBounds(view, rt);
                if (target != scrolledTo)
                {
                    scrolledTo = target;
                    float dy = tb.min.y < view.rect.yMin ? view.rect.yMin - tb.min.y + 8f : (tb.max.y > view.rect.yMax ? view.rect.yMax - tb.max.y - 8f : 0f);
                    if (dy != 0f) { scroll.StopMovement(); scroll.content.anchoredPosition += new Vector2(0f, dy); tb = RectTransformUtility.CalculateRelativeRectTransformBounds(view, rt); }
                }
                if (tb.center.y < view.rect.yMin || tb.center.y > view.rect.yMax) { Show(false); return; }
            }
            else scrolledTo = "";
            var corners = new Vector3[4];
            // 3D buttons keep their lip below the lit face: ring the face, or the ring sits lower than the button (user 2026-12-06)
            var shape = rt.Find("Face") as RectTransform ?? rt;
            shape.GetWorldCorners(corners);
            var srcCanvas = rt.GetComponentInParent<Canvas>();
            Camera cam = srcCanvas != null && srcCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? srcCanvas.worldCamera : null;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            var root = (RectTransform)canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, a, null, out var la);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, b, null, out var lb);
            Vector2 centre = (la + lb) * 0.5f, size = lb - la;
            bool covered = IsCovered(rt, (a + b) * 0.5f);   // another window lies over the target: never ring a hidden button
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
            if (covered) plain += " Tutup jendela ini dulu.";
            if (bubbleTxt.text != plain)
            {
                bubbleTxt.text = plain;
                float w = Mathf.Min(bubbleTxt.GetPreferredValues(plain, 9999f, 0f).x + 60f, 800f);
                bubble.sizeDelta = new Vector2(w, w >= 800f ? 78f : 52f);
            }
            // Inside a window the ring alone marks the button and the step text sits in a fixed bubble on the bottom
            // edge, under every card: an arrow or bubble next to the button covered the card's own text (audit 2026-12-01).
            bubble.anchoredPosition = new Vector2(0f, -halfH + 16f + bubble.sizeDelta.y * 0.5f);
            Show(true);
            if (!bubbleOn) bubble.gameObject.SetActive(false); // only when a panel hides the tutorial board
            else arrow.gameObject.SetActive(false);
            if (covered) { ring.gameObject.SetActive(false); arrow.gameObject.SetActive(false); } // the step text stays
        }
    }
}
