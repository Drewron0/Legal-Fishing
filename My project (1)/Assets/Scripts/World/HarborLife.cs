using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Small signs of life over the harbour: the seagulls under this object circle and flap (model Fauna_Camar, edit it
    /// in Blender/Dock_Buildings_Props.blend) and a fish jumps out of the water now and then. No per-frame allocations.
    /// </summary>
    public sealed class HarborLife : MonoBehaviour
    {
        struct Gull
        {
            public Transform t, left, right;
            public Quaternion leftRest, rightRest;
            public Vector3 centre;
            public float radius, speed, phase, turn;
        }

        // centre x, height, z, radius, speed (rad/s, sign = direction)
        static readonly float[,] Flights =
        {
            { 2f, 8.5f, 30f, 9f, 0.34f }, { -3f, 10f, 24f, 13f, 0.25f }, { 10f, 9f, -9f, 8f, -0.3f }, { 6f, 11.5f, -12f, 11f, -0.24f },
            { -16f, 9.5f, 4f, 10f, 0.27f }, { 18f, 7.5f, 22f, 7f, -0.38f }, { 0f, 13f, 10f, 22f, 0.16f },
        };

        Gull[] _gulls;
        float _nextJump;

        void Start()
        {
            _gulls = new Gull[transform.childCount];
            for (int i = 0; i < _gulls.Length; i++)
            {
                int f = i % Flights.GetLength(0);
                var g = new Gull
                {
                    t = transform.GetChild(i),
                    centre = new Vector3(Flights[f, 0], Flights[f, 1], Flights[f, 2]),
                    radius = Flights[f, 3], speed = Flights[f, 4], phase = i * 1.9f, turn = Mathf.Sign(Flights[f, 4])
                };
                g.left = g.t.Find("Camar_SayapKiri");
                g.right = g.t.Find("Camar_SayapKanan");
                if (g.left != null) g.leftRest = g.left.localRotation;
                if (g.right != null) g.rightRest = g.right.localRotation;
                _gulls[i] = g;
            }
            _nextJump = Time.time + 2f;
        }

        void Update()
        {
            float time = Time.time;
            for (int i = 0; i < _gulls.Length; i++)
            {
                var g = _gulls[i];
                float a = g.phase + time * g.speed;
                var pos = g.centre + new Vector3(Mathf.Cos(a) * g.radius, Mathf.Sin(time * 0.6f + g.phase) * 0.9f, Mathf.Sin(a) * g.radius);
                var ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * g.turn;
                g.t.SetPositionAndRotation(pos, Quaternion.LookRotation(ahead) * Quaternion.Euler(0f, 0f, g.turn * 16f));
                // a few beats, then a glide
                float beats = Mathf.Clamp01(Mathf.Sin(time * 0.55f + g.phase * 2f) * 3f);
                float flap = Mathf.Lerp(7f, Mathf.Sin(time * 8f + g.phase) * 32f, beats);
                if (g.left != null) g.left.localRotation = Quaternion.Euler(0f, 0f, -flap) * g.leftRest;
                if (g.right != null) g.right.localRotation = Quaternion.Euler(0f, 0f, flap) * g.rightRest;
            }

            if (time < _nextJump) return;
            _nextJump = time + Random.Range(3f, 8f);
            var p = new Vector3(Random.Range(-15f, 17f), 0f, Random.Range(9f, 44f));
            if (Mathf.Abs(p.x) < 5f && p.z < 36f) p.x += p.x < 0f ? -6f : 6f; // not through the pier or the boat
            p.y = WaterSurface.Active != null ? WaterSurface.SampleHeight(p) : 0f;
            VfxLibrary.Play(VfxId.FishJump, p);
        }
    }
}
