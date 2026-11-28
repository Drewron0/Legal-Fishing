// Allows clicking 3D buildings/boats/bins directly in DockScene to open TPI, Shop, Inn, Boat, or Trash.
using UnityEngine;

namespace DermagaLestari
{
    public class DockInteractionController : MonoBehaviour
    {
        void Update()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
                return;

            var cam = Camera.main;
            var hud = GameHUDController.Instance;
            var gm = GameManager.Instance;
            if (cam == null || hud == null || hud.modals == null || gm == null || gm.State.IsAtSea) return;

            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, 250f)) return;

            string rootName = hit.collider.transform.root.name;
            string hitName = hit.collider.gameObject.name;

            // Check hierarchy upward for prefab root name
            Transform t = hit.collider.transform;
            string matched = "";
            while (t != null)
            {
                if (t.name.StartsWith("Bldg_") || t.name == "KM_HARAPAN_II" || t.name == "Boat_Penadah_Darma" || t.name.Contains("TrashBin"))
                {
                    matched = t.name;
                    break;
                }
                t = t.parent;
            }

            if (string.IsNullOrEmpty(matched)) matched = hitName;

            if (matched.Contains("Bldg_TPI")) hud.modals.OpenMarket(false);
            else if (matched.Contains("Bldg_Shop") || matched.Contains("Bldg_FuelStation")) hud.modals.OpenShop();
            else if (matched.Contains("Bldg_Inn")) hud.modals.OpenSleep();
            else if (matched.Contains("KM_HARAPAN_II")) hud.modals.OpenMapSelect();
            else if (matched.Contains("Boat_Penadah_Darma") && gm.State.story.blackMarketUnlocked) hud.modals.OpenMarket(true);
            else if (matched.Contains("TrashBin")) EcoPopulationManager.DisposeWrappersAtDock(gm.State);
        }
    }
}
