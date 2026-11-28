using UnityEngine;

namespace DermagaLestari.World
{
    /// <summary>
    /// Makes a boat/buoy/trash ride the waves: samples WaterSurface at 4 hull points and eases
    /// position.y, pitch and roll toward them. Does not touch X/Z or yaw, so gameplay can steer freely.
    /// No physics, no allocations.
    /// </summary>
    public class WaveFloater : MonoBehaviour
    {
        [Tooltip("Half length (bow/stern sample offset) in metres, local Z.")]
        public float halfLength = 3f;
        [Tooltip("Half beam (port/starboard sample offset) in metres, local X.")]
        public float halfWidth = 1f;
        [Tooltip("How far the pivot sits below the surface (positive = deeper).")]
        public float draft = 0.05f;
        [Range(0f, 1f)] public float tiltAmount = 0.8f;
        public float followSpeed = 4f;
        [Tooltip("Extra slow idle bob on top of the waves (m).")]
        public float idleBob = 0.03f;

        float _phase;
        float _pitch, _roll;

        void Awake() { _phase = Random.value * 10f; }

        void LateUpdate()
        {
            if (WaterSurface.Active == null) return;
            var t = transform;
            float yaw = t.eulerAngles.y;
            Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 fwd = yawRot * Vector3.forward, right = yawRot * Vector3.right;
            Vector3 p = t.position;

            float hF = WaterSurface.SampleHeight(p + fwd * halfLength);
            float hB = WaterSurface.SampleHeight(p - fwd * halfLength);
            float hR = WaterSurface.SampleHeight(p + right * halfWidth);
            float hL = WaterSurface.SampleHeight(p - right * halfWidth);

            float h = (hF + hB + hR + hL) * 0.25f - draft + Mathf.Sin(Time.time * 1.3f + _phase) * idleBob;
            float targetPitch = -Mathf.Atan2(hF - hB, halfLength * 2f) * Mathf.Rad2Deg * tiltAmount;
            float targetRoll = Mathf.Atan2(hR - hL, halfWidth * 2f) * Mathf.Rad2Deg * tiltAmount;

            float k = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
            _pitch = Mathf.Lerp(_pitch, targetPitch, k);
            _roll = Mathf.Lerp(_roll, targetRoll, k);
            p.y = Mathf.Lerp(p.y, h, k);
            t.SetPositionAndRotation(p, Quaternion.Euler(_pitch, yaw, _roll));
        }
    }
}
