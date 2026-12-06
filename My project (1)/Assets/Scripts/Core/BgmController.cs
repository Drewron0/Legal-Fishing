// Smoothly loops Nusantara acoustic BGM (Dock calm vs Sea adventure) loaded from Resources/Audio/.
// Respects SfxLibrary.masterVolume & AudioListener.volume.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DermagaLestari
{
    public class BgmController : MonoBehaviour
    {
        public static BgmController Instance { get; private set; }

        [Range(0f, 1f)] public float bgmVolume = 0.28f;

        AudioSource srcA, srcB;
        AudioClip dockClip, seaClip;
        bool usingA = true;
        bool playingSea;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            dockClip = Resources.Load<AudioClip>("Audio/bgm_dock_calm");
            seaClip  = Resources.Load<AudioClip>("Audio/bgm_sea_adventure");

            srcA = CreateSource("BGM_A");
            srcB = CreateSource("BGM_B");
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start() => ApplySceneTrack(SceneManager.GetActiveScene().name, true);

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplySceneTrack(scene.name, false);

        AudioSource CreateSource(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        void ApplySceneTrack(string sceneName, bool immediate)
        {
            bool atSea = sceneName == "CoralReefScene" || sceneName == "OpenSeaScene" || sceneName == "SeagrassBayScene" || sceneName == "DeepTrenchScene";
            if (!immediate && atSea == playingSea && (usingA ? srcA.isPlaying : srcB.isPlaying)) return;

            playingSea = atSea;
            var clip = atSea ? (seaClip ?? dockClip) : dockClip;
            if (clip == null) return;

            var active = usingA ? srcA : srcB;
            if (active.clip == clip && active.isPlaying) return;

            usingA = !usingA;
            var next = usingA ? srcA : srcB;
            next.clip = clip;
            next.volume = immediate ? bgmVolume : 0f;
            next.Play();
            if (immediate) active.Stop();
        }

        void Update()
        {
            float master = DermagaLestari.World.SfxLibrary.Active != null ? DermagaLestari.World.SfxLibrary.Active.masterVolume : 1f;
            float target = bgmVolume * master;
            var cur = usingA ? srcA : srcB;
            var prev = usingA ? srcB : srcA;

            if (cur.isPlaying && !Mathf.Approximately(cur.volume, target))
                cur.volume = Mathf.MoveTowards(cur.volume, target, Time.unscaledDeltaTime * 0.45f);
            if (prev.isPlaying)
            {
                prev.volume = Mathf.MoveTowards(prev.volume, 0f, Time.unscaledDeltaTime * 0.55f);
                if (prev.volume <= 0.002f) prev.Stop();
            }
        }
    }
}
