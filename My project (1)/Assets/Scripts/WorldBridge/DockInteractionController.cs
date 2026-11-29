// Allows clicking 3D buildings/boats/bins in DockScene AND GhostNet/Trash in sea scenes (Input System).
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using DermagaLestari.World;

namespace DermagaLestari
{
    public class DockInteractionController : MonoBehaviour
    {
        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            var cam = Camera.main;
            var hud = GameHUDController.Instance;
            var gm = GameManager.Instance;
            if (cam == null || hud == null || hud.modals == null || gm == null) return;

            Ray ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f)) return;

            Transform t = hit.collider.transform;
            string matched = "";
            while (t != null)
            {
                if (t.name.StartsWith("Bldg_") || t.name == "KM_HARAPAN_II" || t.name == "Boat_Penadah_Darma"
                    || t.name.Contains("TrashBin") || t.name.StartsWith("Prop_NoticeBoard")
                    || t.name.StartsWith("GhostNet_") || t.name.StartsWith("Trash_"))
                {
                    matched = t.name;
                    break;
                }
                t = t.parent;
            }

            if (string.IsNullOrEmpty(matched)) matched = hit.collider.gameObject.name;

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
