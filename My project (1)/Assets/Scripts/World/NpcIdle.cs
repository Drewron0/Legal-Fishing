// Small standing idle for the story NPCs (they have no rig): breathing on the body and slow head turns.
// Added to the NPC_ prefabs by DLPrefabBuilder. No allocations per frame.
using UnityEngine;

namespace DermagaLestari.World
{
    public sealed class NpcIdle : MonoBehaviour
    {
        const float Breath = 0.006f;      // body height change
        const float TurnDeg = 3.2f;       // kept small: the hijab drape is part of the head object
        const float NodDeg = 1.2f;

        Transform head, body;
        Vector3 bodyScale, headPos, breathStep, upInParent, rightInParent;
        Quaternion headRot;
        int upAxis;
        float phase;

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("_Head")) head = t;
                else if (t.name.EndsWith("_Body")) body = t;
            }
            if (head == null || body == null || head.parent == null) { enabled = false; return; }

            bodyScale = body.localScale;
            var up = body.InverseTransformDirection(transform.up);
            upAxis = Mathf.Abs(up.x) > Mathf.Abs(up.y) ? (Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : 2)
                   : (Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2);

            headPos = head.localPosition;
            headRot = head.localRotation;
            upInParent = head.parent.InverseTransformDirection(transform.up);
            rightInParent = head.parent.InverseTransformDirection(transform.right);
            float neckHeight = Vector3.Dot(head.position - body.position, transform.up);
            breathStep = head.parent.InverseTransformVector(transform.up * neckHeight * Breath);
            phase = Mathf.Abs(transform.position.x * 1.7f + transform.position.z * 0.9f) % (2f * Mathf.PI);
        }

        void Update()
        {
            float t = Time.time + phase;
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 1.7f);
            var s = bodyScale;
            s[upAxis] *= 1f + Breath * breath;
            body.localScale = s;
            head.localPosition = headPos + breathStep * breath;

            float turn = TurnDeg * Mathf.Sin(t * 0.43f) * Mathf.Sin(t * 0.17f + 1.3f) * 1.4f;
            float nod = NodDeg * Mathf.Sin(t * 0.61f + 0.8f);
            head.localRotation = Quaternion.AngleAxis(turn, upInParent) * Quaternion.AngleAxis(nod, rightInParent) * headRot;
        }
    }
}
