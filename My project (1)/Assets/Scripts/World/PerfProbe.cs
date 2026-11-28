using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DermagaLestari.World
{
    /// <summary>
    /// Build-only performance logger for QA-PERF. Off unless the player is started with a flag:
    ///   DermagaLestari3D.exe -perflog                 log every 10 s for the scene that is loaded
    ///   DermagaLestari3D.exe -perflog -perfscenes     visit every Build Settings scene for 25 s each, then quit
    /// Lines start with "[PERF]" in Player.log (%USERPROFILE%\AppData\LocalLow\&lt;company&gt;\&lt;product&gt;\Player.log).
    /// No per-frame allocations: frame times go into a fixed buffer.
    /// </summary>
    public sealed class PerfProbe : MonoBehaviour
    {
        const float Window = 10f, SceneTime = 25f, Warmup = 3f;
        readonly float[] _frames = new float[4096];
        int _n; float _t, _sceneT; int _sceneIdx; bool _cycle;
        ProfilerRecorder _draw, _setPass, _tris, _gc;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor) return;
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-perflog") < 0) return;
            var go = new GameObject("PerfProbe");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfProbe>()._cycle = System.Array.IndexOf(args, "-perfscenes") >= 0;
        }

        void OnEnable()
        {
            _draw = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;   // measure headroom, not the monitor
        }

        void Start()   // after Boot() has set _cycle (OnEnable runs inside AddComponent, before that)
        {
            Debug.Log($"[PERF] start {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName} | {SystemInfo.processorType} | cycle={_cycle}");
            if (_cycle && SceneManager.GetActiveScene().buildIndex != 0) SceneManager.LoadScene(0);
        }

        void OnDisable() { _draw.Dispose(); _setPass.Dispose(); _tris.Dispose(); _gc.Dispose(); }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _t += dt; _sceneT += dt;
            if (_sceneT > Warmup && _n < _frames.Length) _frames[_n++] = dt;
            if (_t >= Window) { Report(); _t = 0f; _n = 0; }
            if (_cycle && _sceneT >= SceneTime)
            {
                _sceneT = 0f; _t = 0f; _n = 0;
                if (++_sceneIdx >= SceneManager.sceneCountInBuildSettings) { Debug.Log("[PERF] done"); Application.Quit(); enabled = false; return; }
                SceneManager.LoadScene(_sceneIdx);
            }
        }

        void Report()
        {
            if (_n < 10) return;
            float sum = 0f, worst = 0f;
            for (int i = 0; i < _n; i++) { sum += _frames[i]; if (_frames[i] > worst) worst = _frames[i]; }
            System.Array.Sort(_frames, 0, _n);
            float p99 = _frames[Mathf.Min(_n - 1, (int)(_n * 0.99f))];
            var sb = new StringBuilder(160);
            sb.Append("[PERF] ").Append(SceneManager.GetActiveScene().name)
              .Append(" avgFps=").Append((_n / sum).ToString("F0"))
              .Append(" p99Fps=").Append((1f / p99).ToString("F0"))
              .Append(" worstMs=").Append((worst * 1000f).ToString("F1"));
            if (_draw.Valid) sb.Append(" draw=").Append(_draw.LastValue);
            if (_setPass.Valid) sb.Append(" setPass=").Append(_setPass.LastValue);
            if (_tris.Valid) sb.Append(" tris=").Append(_tris.LastValue);
            if (_gc.Valid) sb.Append(" gcB/frame=").Append(_gc.LastValue);
            Debug.Log(sb.ToString());
        }
    }
}
