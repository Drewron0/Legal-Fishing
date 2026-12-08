// Global event bus keeping pure logic decoupled from UI, Audio, VFX, and Scene controllers.
using System;
using UnityEngine;

namespace DermagaLestari
{
    public enum ToastType { Info, Success, Warn, Danger }

    public enum SfxType
    {
        Click, Splash, Cast, ReelTick, LineTension, LineSnap, Coin,
        Alarm, Success, Fail, TrashPickup, Purchase, Sleep, Engine, Explosion
    }

    public enum VfxType { Splash, CoinBurst, Sparkle, FishJump, Bubbles, Smoke, Explosion }

    public class DialogueLine
    {
        public string npcId;
        public string speaker;
        public string text;
        public DialogueLine(string npcId, string speaker, string text)
        {
            this.npcId = npcId;
            this.speaker = speaker;
            this.text = text;
        }
    }

    public class DialogueChoice
    {
        public string label;
        public Action onPick;
        public string scene; // acted scene shown after this choice (Resources/Story/Cutscenes/<scene>), may be empty
        public DialogueChoice(string label, Action onPick)
        {
            this.label = label;
            this.onPick = onPick;
        }
    }

    public class DialogueRequest
    {
        public string nodeId;
        public DialogueLine[] lines;
        public DialogueChoice[] choices;
        public Action onComplete;
        public bool isStory; // a story scene from StoryData: shown cinematically (camera shots, film bars)
    }

    public class EndingResult
    {
        public string id;
        public string title;
        public string subtitle;
        public string body;
        public string callToAction;
        public bool isGood;
        public int ecoPercent;
        public int reputation;
        public int debtRemaining;
        public int totalViolations;
    }

    public static class GameEvents
    {
        public static event Action StateChanged;
        public static event Action<string, ToastType> Toast;
        public static event Action<SfxType> PlaySfx;
        public static event Action<VfxType, Vector3> PlayVfx;
        public static event Action<float, float> CameraShake;
        public static event Action<FishItem> FishCaught;
        public static event Action<string> LocationChanged;
        public static event Action<int> DayAdvanced;
        public static event Action<DialogueRequest> DialogueRequested;
        public static event Action<RandomEventData> RandomEventRequested;
        public static event Action<EndingResult> EndingTriggered;

        // Enter Play Mode runs without domain reload (ProjectSettings/EditorSettings): reset static state each Play.
        // Drops listeners left behind by objects of the previous Play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            StateChanged = null; Toast = null; PlaySfx = null; PlayVfx = null; CameraShake = null; FishCaught = null;
            LocationChanged = null; DayAdvanced = null; DialogueRequested = null; RandomEventRequested = null; EndingTriggered = null;
        }

        public static void RaiseStateChanged() => StateChanged?.Invoke();
        public static void RaiseToast(string msg, ToastType type = ToastType.Info) => Toast?.Invoke(msg, type);
        public static void RaiseSfx(SfxType sfx) => PlaySfx?.Invoke(sfx);
        public static void RaiseVfx(VfxType vfx, Vector3 pos) => PlayVfx?.Invoke(vfx, pos);
        public static void RaiseCameraShake(float amp, float dur) => CameraShake?.Invoke(amp, dur);
        public static void RaiseFishCaught(FishItem fish) => FishCaught?.Invoke(fish);
        public static void RaiseLocationChanged(string loc) => LocationChanged?.Invoke(loc);
        public static void RaiseDayAdvanced(int day) => DayAdvanced?.Invoke(day);
        public static void RaiseDialogue(DialogueRequest req) => DialogueRequested?.Invoke(req);
        public static void RaiseRandomEvent(RandomEventData evt) => RandomEventRequested?.Invoke(evt);
        public static void RaiseEnding(EndingResult ending) => EndingTriggered?.Invoke(ending);
    }
}
