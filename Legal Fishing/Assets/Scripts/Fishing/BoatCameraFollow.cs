// Smooth third-person follow camera for KM HARAPAN II at sea (New Input System right-drag orbit).
using UnityEngine;
using UnityEngine.InputSystem;

namespace DermagaLestari
{
    public class BoatCameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 7.5f, -15f);
        public float followSmooth = 5f;
        public float lookHeightOffset = 1.2f;

        float yawOrbit;

        void LateUpdate()
        {
            if (target == null) return;

            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                yawOrbit += mouse.delta.x.ReadValue() * 0.25f;

            Quaternion rot = Quaternion.Euler(0f, target.eulerAngles.y + yawOrbit, 0f);
            Vector3 desiredPos = target.position + rot * offset;
            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * followSmooth);
            transform.LookAt(target.position + Vector3.up * lookHeightOffset);
        }
    }
}
