// Allows clicking 3D buildings/boats/bins in DockScene AND GhostNet/Trash in sea scenes (Input System).
// At the dock every clickable place also gets a small floating marker (icon + name) over it, which lights up when the
// mouse is over the building (tester 2026-11-30: "it is not clear what can be clicked besides the UI buttons").
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class DockInteractionController : MonoBehaviour
    {
        sealed class Marker
        {
            public Transform target;
            public float height;
            public RectTransform ui;
            public Image bg;
            public string key;
        }

        readonly List<Marker> markers = new List<Marker>();
        RectTransform markerRoot;
        string hoverKey = "";

        static readonly (string key, string label, string icon)[] DockTargets =
        {
            ("Bldg_TPI", "TPI", "ico_anchor"),
            ("Bldg_Shop", "Toko", "ico_shop"),
            ("Bldg_FuelStation", "SPBUN", "ico_fuel"),
            ("Bldg_Inn", "Penginapan", "ico_inn"),
            ("KM_HARAPAN_II", "Melaut", "ico_sail"),
            ("Prop_NoticeBoard", "Papan KKP", "ico_book"),
        };

        bool built;

        /// <summary>Builds the markers the first time the game is at the dock in this scene (a new game can start
        /// while this scene is already loaded, so this is not done in Start).</summary>
        void EnsureMarkers()
        {
            if (built) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.State == null || gm.State.IsAtSea) return;
            var hud = GameHUDController.Instance;
            var canvas = hud != null ? hud.transform.Find("GameHUDCanvas") : null;
            if (canvas == null) return;
            built = true;

            markerRoot = new GameObject("DockMarkers").AddComponent<RectTransform>();
            markerRoot.SetParent(canvas, false);
            markerRoot.anchorMin = Vector2.zero; markerRoot.anchorMax = Vector2.one;
            markerRoot.offsetMin = markerRoot.offsetMax = Vector2.zero;
            markerRoot.SetAsFirstSibling(); // under the HUD bars and panels

            var all = FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
            foreach (var d in DockTargets)
            {
                Transform target = null;
                foreach (var t in all) if (t.name.StartsWith(d.key) && t.gameObject.activeInHierarchy) { target = t; break; }
                if (target == null) continue;
                var rends = target.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) continue;
                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);
                FitHitbox(target, b);

                var pill = UIStyleHelper.CreatePanel(markerRoot, "Marker_" + d.key, UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                    Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(132f, 36f));
                UIStyleHelper.ApplySprite(pill.GetComponent<Image>(), UIStyleHelper.PillSprite);
                var key = d.key; // the floating marker is a button too
                var mb = pill.gameObject.AddComponent<Button>();
                mb.targetGraphic = pill.GetComponent<Image>();
                mb.transition = Selectable.Transition.None;
                mb.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); Activate(key, default); });
                var ic = UIStyleHelper.CreateIcon(pill, "Ico", d.icon, 22f, UIStyleHelper.GoldBrass);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                ic.rectTransform.anchoredPosition = new Vector2(14f, 0f);
                var t2 = UIStyleHelper.CreateText(pill, "Lbl", d.label, 14, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                t2.rectTransform.offsetMin = new Vector2(38f, 0f);
                t2.rectTransform.offsetMax = new Vector2(-12f, 0f);
                t2.textWrappingMode = TextWrappingModes.NoWrap;
                // GetPreferredValues can come back too small on the first frame (font not set up yet), which made the icon
                // sit on the first letter and long labels spill out of the pill (audit 2026-12-01): never go below a
                // per-letter estimate for 14 px bold
                t2.ForceMeshUpdate();
                float textW = Mathf.Max(t2.GetPreferredValues(d.label, 999f, 0f).x, d.label.Length * 9.2f);
                pill.sizeDelta = new Vector2(textW + 64f, 34f);

                markers.Add(new Marker { target = target, height = b.max.y - target.position.y + 0.8f, ui = pill, bg = pill.GetComponent<Image>(), key = d.key });
            }
        }

        void OnDestroy()
        {
            if (markerRoot != null) Destroy(markerRoot.gameObject);
        }

        bool OverlayOpen()
        {
            var hud = GameHUDController.Instance;
            return (hud != null && hud.modals != null && (hud.modals.IsPanelOpen || hud.modals.IsDialogueOpen))
                   || (MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen);
        }

        /// <summary>Replaces whatever colliders a clickable place had with one box that fits its visible body (tester
        /// 2026-12-01: the click area of the houses did not match where the house is drawn).</summary>
        static void FitHitbox(Transform target, Bounds world)
        {
            foreach (var c in target.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var bc = target.gameObject.AddComponent<BoxCollider>();
            bc.center = target.InverseTransformPoint(world.center);
            Vector3 size = target.InverseTransformVector(world.size);
            bc.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        }

        static string Clickable(Transform t)
        {
            while (t != null)
            {
                if (t.name.StartsWith("Bldg_") || t.name == "KM_HARAPAN_II" || t.name == "Boat_Penadah_Darma"
                    || t.name.Contains("TrashBin") || t.name.StartsWith("Prop_NoticeBoard")
                    || t.name.StartsWith("GhostNet_") || t.name.StartsWith("Trash_"))
                    return t.name;
                t = t.parent;
            }
            return "";
        }

        static readonly RaycastHit[] _hits = new RaycastHit[16];

        /// <summary>Nearest clickable thing along the mouse ray; the walkable beach and pier never block it.</summary>
        string MatchUnderMouse(Camera cam, Vector2 screen, out RaycastHit hit)
        {
            hit = default;
            Ray ray = cam.ScreenPointToRay(screen);
            int n = Physics.RaycastNonAlloc(ray, _hits, 250f);
            float best = float.MaxValue;
            string match = "";
            for (int i = 0; i < n; i++)
            {
                string m = Clickable(_hits[i].collider.transform);
                if (m.Length == 0 || _hits[i].distance >= best) continue;
                best = _hits[i].distance; match = m; hit = _hits[i];
            }
            return match;
        }

        void LateUpdate()
        {
            EnsureMarkers();
            if (markerRoot == null) return;
            var cam = Camera.main;
            var gmL = GameManager.Instance;
            bool show = cam != null && !OverlayOpen() && gmL != null && gmL.State != null && !gmL.State.IsAtSea;
            markerRoot.gameObject.SetActive(show);
            if (!show) return;
            var canvasRt = (RectTransform)markerRoot.parent;
            foreach (var m in markers)
            {
                if (m.target == null) { m.ui.gameObject.SetActive(false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(m.target.position + Vector3.up * m.height);
                bool visible = sp.z > 0f;
                m.ui.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out var lp);
                m.ui.anchoredPosition = lp + canvasRt.rect.size * 0.5f;
                bool hot = !string.IsNullOrEmpty(hoverKey) && hoverKey.StartsWith(m.key);
                m.bg.color = hot ? UIStyleHelper.Opaque(UIStyleHelper.ToneDark(UIStyleHelper.Tone.Emerald)) : UIStyleHelper.Opaque(UIStyleHelper.InkDark);
                m.ui.localScale = Vector3.one * (hot ? 1.12f : 1f);
            }
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var cam = Camera.main;
            var hud = GameHUDController.Instance;
            var gm = GameManager.Instance;
            if (cam == null || hud == null || hud.modals == null || gm == null) return;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (markerRoot != null)
                hoverKey = overUi || OverlayOpen() ? "" : MatchUnderMouse(cam, mouse.position.ReadValue(), out _);

            if (!mouse.leftButton.wasPressedThisFrame || overUi) return;
            string matched = MatchUnderMouse(cam, mouse.position.ReadValue(), out RaycastHit hit);
            if (string.IsNullOrEmpty(matched)) return;

            Activate(matched, hit);
        }

        void Activate(string matched, RaycastHit hit)
        {
            var hud = GameHUDController.Instance;
            var gm = GameManager.Instance;
            if (hud == null || gm == null) return;
            if (!gm.State.IsAtSea)
            {
                if (matched.Contains("Bldg_TPI")) hud.modals.OpenMarket(false);
                else if (matched.Contains("Bldg_Shop") || matched.Contains("Bldg_FuelStation")) hud.modals.OpenShop();
                else if (matched.Contains("Bldg_Inn")) hud.modals.OpenSleep();
                else if (matched.Contains("KM_HARAPAN_II")) hud.modals.OpenMapSelect();
                else if (matched.Contains("Boat_Penadah_Darma") && gm.State.story.blackMarketUnlocked) hud.modals.OpenMarket(true);
                else if (matched.Contains("TrashBin")) EcoPopulationManager.DisposeWrappersAtDock(gm.State);
                else if (matched.Contains("Prop_NoticeBoard")) hud.modals.OpenReference();
            }
            else
            {
                if (matched.StartsWith("GhostNet_"))
                {
                    if (gm.State.energy < 1) { GameEvents.RaiseToast("Energi habis untuk memotong jaring hantu!", ToastType.Warn); return; }
                    gm.State.energy -= 1;
                    gm.State.money += 10000;
                    gm.State.reputation = Mathf.Clamp(gm.State.reputation + 6, 0, 100);
                    EcoPopulationManager.ApplyDirectEcoDelta(gm.State, 4);
                    VfxLibrary.Play(VfxId.Sparkle, hit.point);
                    SfxLibrary.Play(SfxId.Coin);
                    hit.collider.gameObject.SetActive(false);
                    GameEvents.RaiseToast("Jaring hantu dibersihkan! (+Rp10.000, +6 Reputasi, +4 Eco)", ToastType.Success);
                    SaveManager.Save(gm.State);
                    GameEvents.RaiseStateChanged();
                }
                else if (matched.StartsWith("Trash_"))
                {
                    EcoPopulationManager.CollectOceanTrash(gm.State, gm.State.currentLocation);
                    VfxLibrary.Play(VfxId.Splash, hit.point);
                }
            }
        }
    }
}
