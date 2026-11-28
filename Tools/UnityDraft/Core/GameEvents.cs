// Global event bus. Gameplay (GameManager) raises; UI / Audio / VFX / World listen.
// Keeps systems decoupled: nothing in gameplay references UI types.
using System;
using UnityEngine;

namespace DermagaLestari
{
    public enum Sfx
    {
        Click, Splash, Cast, ReelTick, LineTension, LineSnap, Coin, Alarm, Success, Fail,
        TrashPickup, Purchase, Sleep, Whistle, Engine, Camera, Page
    }

    public enum Vfx { Splash, CoinBurst, Sparkle, FishJump, Bubbles, Smoke }

    public static class GameEvents
    {
        public static event Action StateChanged;
        public static event Action<string, ToastType> Toast;
        public static event Action<Sfx> PlaySfx;
        public static event Action<Vfx, Vector3> PlayVfx;
        public static event Action<float, float> CameraShake;     // amplitude, duration
        public static event Action<FishItem> FishCaught;          // before keep/release decision
        public static event Action<string> LocationChanged;       // "dock" | map id
        public static event Action<int> DayAdvanced;              // new day
        public static event Action<DialogueRequest> Dialogue;
        public static event Action<string> OpenPanel;             // panel id (UI router)
        public static event Action<EndingResult> Ending;

        public static void RaiseState() => StateChanged?.Invoke();
        public static void RaiseToast(string m, ToastType t = ToastType.Info) => Toast?.Invoke(m, t);
        public static void RaiseSfx(Sfx s) => PlaySfx?.Invoke(s);
        public static void RaiseVfx(Vfx v, Vector3 p) => PlayVfx?.Invoke(v, p);
        public static void RaiseShake(float amp, float dur) => CameraShake?.Invoke(amp, dur);
        public static void RaiseFishCaught(FishItem f) => FishCaught?.Invoke(f);
        public static void RaiseLocation(string l) => LocationChanged?.Invoke(l);
        public static void RaiseDay(int d) => DayAdvanced?.Invoke(d);
        public static void RaiseDialogue(DialogueRequest r) => Dialogue?.Invoke(r);
        public static void RaiseOpenPanel(string id) => OpenPanel?.Invoke(id);
        public static void RaiseEnding(EndingResult e) => Ending?.Invoke(e);
    }

    public class DialogueLine
    {
        public string speaker;      // display name
        public string npcId;        // darto | sari | rina | bonar | narator
        public string text;
        public DialogueLine(string npc, string spk, string txt) { npcId = npc; speaker = spk; text = txt; }
    }

    public class DialogueChoice
    {
        public string label;
        public Action onPick;
        public DialogueChoice(string l, Action a) { label = l; onPick = a; }
    }

    public class DialogueRequest
    {
        public DialogueLine[] lines;
        public DialogueChoice[] choices;   // shown after the last line (optional)
        public Action onComplete;
    }

    public class EndingResult
    {
        public string id, title, body, callToAction;
        public int ecoPercent, reputation, debt, evidence, violations;
        public bool good;
    }
}
