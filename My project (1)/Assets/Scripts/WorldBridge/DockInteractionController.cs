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
            public Vector2 pos;
            public BoxCollider box;
            public Rect stem; // screen px: the strip between the label and the body; counts as the place (zero size = none)
        }

        static readonly List<Marker> _shown = new List<Marker>();

        /// <summary>Pushes markers that would overlap on screen apart, upward, lowest first, so every label stays readable and
        /// clickable whatever the camera sees in line (the shop, inn and notice board used to stack on each other).</summary>
        static void Declutter(List<Marker> list)
        {
            list.Sort((a, b) => a.pos.y.CompareTo(b.pos.y));
            for (int pass = 0; pass < 4; pass++)
                for (int i = 0; i < list.Count; i++)
                    for (int j = i + 1; j < list.Count; j++)
                    {
                        var a = list[i]; var b = list[j];
                        float gapX = (a.ui.sizeDelta.x + b.ui.sizeDelta.x) * 0.5f + 8f;
                        float gapY = (a.ui.sizeDelta.y + b.ui.sizeDelta.y) * 0.5f + 6f;
                        if (Mathf.Abs(a.pos.x - b.pos.x) >= gapX || Mathf.Abs(a.pos.y - b.pos.y) >= gapY) continue;
                        b.pos.y = a.pos.y + gapY;
                    }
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

        /// <summary>Name of the clickable place under the pointer ("" for none); the explore mode makes it glow.</summary>
        public string HoverKey => hoverKey;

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
            if (GetComponent<DockExploreController>() == null) gameObject.AddComponent<DockExploreController>();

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
                Bounds b = default; bool haveB = false;
                foreach (var r in target.GetComponentsInChildren<Renderer>(true))
                {
                    if (!IsSolid(r)) continue;
                    if (!haveB) { b = r.bounds; haveB = true; } else b.Encapsulate(r.bounds);
                }
                if (!haveB) continue;
                var box = FitHitbox(target, b);

                var pill = UIStyleHelper.CreatePanel(markerRoot, "Marker_" + d.key, UIStyleHelper.Opaque(UIStyleHelper.InkDark),
                    Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(140f, 40f));
                UIStyleHelper.ApplySprite(pill.GetComponent<Image>(), UIStyleHelper.PillSprite);
                var key = d.key; // the floating marker is a button too
                var mb = pill.gameObject.AddComponent<Button>();
                mb.targetGraphic = pill.GetComponent<Image>();
                mb.transition = Selectable.Transition.None;
                mb.onClick.AddListener(() => { GameEvents.RaiseSfx(SfxType.Click); Activate(key, default); });
                var ic = UIStyleHelper.CreateIcon(pill, "Ico", d.icon, 22f, UIStyleHelper.GoldBrass);
                ic.rectTransform.anchorMin = ic.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                ic.rectTransform.pivot = new Vector2(0f, 0.5f);
                ic.rectTransform.anchoredPosition = new Vector2(16f, 0f);
                var t2 = UIStyleHelper.CreateText(pill, "Lbl", d.label, UIStyleHelper.TextRole.H3, Color.white, TextAnchor.MiddleCenter);
                t2.rectTransform.offsetMin = new Vector2(44f, 0f);
                t2.rectTransform.offsetMax = new Vector2(-18f, 0f);
                t2.textWrappingMode = TextWrappingModes.NoWrap;
                t2.ForceMeshUpdate();
                float textW = Mathf.Max(t2.GetPreferredValues(d.label, 999f, 0f).x, d.label.Length * 11f);
                pill.sizeDelta = new Vector2(textW + 78f, 40f);

                markers.Add(new Marker { target = target, height = b.max.y - target.position.y + 0.8f, ui = pill, bg = pill.GetComponent<Image>(), key = d.key, box = box });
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
        /// <summary>Only meshes count for a hitbox: the boat's fishing line (a LineRenderer lying along the pier) used to stretch the
        /// boat's click area over the whole pier and the notice board.</summary>
        static bool IsSolid(Renderer r) => r is MeshRenderer || r is SkinnedMeshRenderer;

        static BoxCollider FitHitbox(Transform target, Bounds world)
        {
            foreach (var c in target.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var bc = target.gameObject.AddComponent<BoxCollider>();
            // Box in the target's own space, from each mesh's local bounds. A world-axis box turned into local space is far too
            // big for a house that is rotated (the fuel station's click area was 30% wider than the building; user 2026-12-06).
            bool any = false;
            Bounds lb = new Bounds();
            foreach (var r in target.GetComponentsInChildren<Renderer>(false))
            {
                if (!IsSolid(r)) continue;
                Bounds rb; Matrix4x4 m = target.worldToLocalMatrix * r.transform.localToWorldMatrix;
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) rb = mf.sharedMesh.bounds;
                else if (r is SkinnedMeshRenderer smr) rb = smr.localBounds;
                else { rb = r.bounds; m = target.worldToLocalMatrix; }
                for (int i = 0; i < 8; i++)
                {
                    var corner = rb.center + Vector3.Scale(rb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = m.MultiplyPoint3x4(corner);
                    if (!any) { lb = new Bounds(p, Vector3.zero); any = true; } else lb.Encapsulate(p);
                }
            }
            if (!any) { bc.center = target.InverseTransformPoint(world.center); bc.size = Vector3.one; return bc; }
            bc.center = lb.center; bc.size = lb.size;
            return bc;
        }

        /// <summary>Screen rectangle (pixels) a world box covers.</summary>
        static Rect ScreenRect(Camera cam, Bounds b)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                var p = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                var s = cam.WorldToScreenPoint(p);
                x0 = Mathf.Min(x0, s.x); x1 = Mathf.Max(x1, s.x); y0 = Mathf.Min(y0, s.y); y1 = Mathf.Max(y1, s.y);
            }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }

        static PointerEventData _ped;
        static EventSystem _pedEs;
        static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

        /// <summary>The marker label under the pointer: its key, "" for any other UI, null when no UI is under the pointer.</summary>
        string LabelUnderMouse(Vector2 screen)
        {
            var es = EventSystem.current;
            if (es == null) return null;
            if (_ped == null || _pedEs != es) { _ped = new PointerEventData(es); _pedEs = es; }
            _ped.position = screen;
            _uiHits.Clear();
            es.RaycastAll(_ped, _uiHits);
            if (_uiHits.Count == 0) return null;
            var t = _uiHits[0].gameObject.transform;
            foreach (var m in markers) if (m.ui != null && t.IsChildOf(m.ui)) return m.key;
            return "";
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
            // The strip between a label and its place belongs to that place, so a far house whose box reaches behind a
            // nearer label (the inn behind the notice board) cannot take the pointer. The nearer place wins.
            if (markerRoot != null && markerRoot.gameObject.activeSelf)
                foreach (var m in _shown)
                {
                    if (m.target == null || m.stem.width <= 0f || !m.stem.Contains(screen)) continue;
                    float d = Vector3.Distance(cam.transform.position, m.target.position);
                    if (d >= best) continue;
                    best = d; match = m.key; hit = default;
                }
            return match;
        }

        static readonly Vector3[] _corners = new Vector3[4];

        void LateUpdate()
        {
            EnsureMarkers();
            if (markerRoot == null) return;
            var cam = Camera.main;
            var gmL = GameManager.Instance;
            bool show = cam != null && !OverlayOpen() && !DockExploreController.IsActive && gmL != null && gmL.State != null && !gmL.State.IsAtSea;
            markerRoot.gameObject.SetActive(show);
            if (!show) return;
            var canvasRt = (RectTransform)markerRoot.parent;
            _shown.Clear();
            foreach (var m in markers)
            {
                if (m.target == null) { m.ui.gameObject.SetActive(false); continue; }
                Vector3 sp = cam.WorldToScreenPoint(m.target.position + Vector3.up * m.height);
                bool visible = sp.z > 0f;
                m.ui.gameObject.SetActive(visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, sp, null, out var lp);
                m.pos = lp + canvasRt.rect.size * 0.5f;
                _shown.Add(m);
            }
            Declutter(_shown);
            foreach (var m in _shown)
            {
                m.ui.anchoredPosition = m.pos;
                m.stem = Rect.zero;
                if (m.box != null)
                {
                    m.ui.GetWorldCorners(_corners); // overlay canvas: world corners are screen pixels
                    Rect label = Rect.MinMaxRect(_corners[0].x, _corners[0].y, _corners[2].x, _corners[2].y);
                    Rect body = ScreenRect(cam, m.box.bounds);
                    if (label.yMin > body.yMax)
                    {
                        float w = Mathf.Min(body.width, label.width);
                        m.stem = new Rect(label.center.x - w * 0.5f, body.yMax - 6f, w, label.yMin - body.yMax + 12f);
                    }
                }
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
            if (DockExploreController.IsActive) { hoverKey = ""; return; } // the explore mode owns the pointer
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (markerRoot != null)
            {
                Vector2 mp = mouse.position.ReadValue();
                if (OverlayOpen()) hoverKey = "";
                else if (overUi) hoverKey = LabelUnderMouse(mp) ?? ""; // pointer on a label lights that label's place
                else hoverKey = MatchUnderMouse(cam, mp, out _);
            }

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
