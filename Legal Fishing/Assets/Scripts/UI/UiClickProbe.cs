// QA probe for real mouse input in a player build: start the game with "-uiclicktest". It queues genuine Input
// System mouse events (move, press, release) over main-menu and HUD buttons, so clicks travel the same path as a
// physical mouse (InputSystemUIInputModule -> EventSystem -> GraphicRaycaster -> Button) - unlike Button.onClick.Invoke,
// which skipped that path and hid the missing EventSystem (2026-11-29). Writes "[UITEST]" lines to Player.log, then quits.
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace DermagaLestari
{
    public class UiClickProbe : MonoBehaviour
    {
        int _passed, _failed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-uiclicktest") < 0) return;
            var go = new GameObject("[UiClickProbe]");
            DontDestroyOnLoad(go);
            go.AddComponent<UiClickProbe>();
        }

        static void Log(string msg) => Debug.Log("[UITEST] " + msg);

        void Check(string what, bool ok)
        {
            if (ok) _passed++; else _failed++;
            Log((ok ? "PASS " : "FAIL ") + what);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(4f);
            Check("EventSystem ada", EventSystem.current != null);
            Check("menu utama tampil", MainMenuAndPauseUI.Instance != null && MainMenuAndPauseUI.Instance.IsOverlayOpen);

            yield return Click(GameObject.Find("BtnNew") != null ? "BtnNew" : "BtnContinue");
            yield return new WaitForSecondsRealtime(1.5f);
            Check("klik menu: menu tertutup", MainMenuAndPauseUI.Instance != null && !MainMenuAndPauseUI.Instance.IsOverlayOpen);

            var modals = GameHUDController.Instance != null ? GameHUDController.Instance.modals : null;
            for (int i = 0; i < 10 && modals != null && modals.IsDialogueOpen; i++)
            {
                var next = GameObject.Find("Next") ?? GameObject.Find("Done") ?? GameObject.Find("Choice");
                if (next == null) break;
                yield return Click(next.name);
                yield return new WaitForSecondsRealtime(0.7f);
            }
            Check("klik dialog: dialog tertutup", modals != null && !modals.IsDialogueOpen);

            yield return Click("BtnShop");
            yield return new WaitForSecondsRealtime(1f);
            Check("klik HUD Toko: toko terbuka", modals != null && modals.IsPanelOpen);

            var close = FindClose();
            if (close != null) yield return Click(close);
            yield return new WaitForSecondsRealtime(0.8f);
            Check("klik tombol tutup: toko tertutup", modals != null && !modals.IsPanelOpen);

            Log($"SELESAI pass={_passed} fail={_failed}");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        static string FindClose()
        {
            foreach (var b in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude))
                if (b.name.Contains("Close")) return b.name;
            return null;
        }

        IEnumerator Click(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) { Log("tombol tidak ditemukan: " + name); yield break; }
            var rt = (RectTransform)go.transform;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 pos = (corners[0] + corners[2]) * 0.5f; // overlay canvas: world corners are screen pixels

            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pos });
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pos }.WithButton(MouseButton.Left, true));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pos }.WithButton(MouseButton.Left, false));
            yield return null; yield return null;
            Log($"klik {name} di {pos}");
        }
    }
}
