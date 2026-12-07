// EditMode tests for the dock explore camera limits.
#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace DermagaLestari.Tests
{
    public class DockOrbitTests
    {
        [Test]
        public void Clamped_Keeps_Camera_Inside_The_Harbour()
        {
            var p = new OrbitPose(new Vector3(500f, -20f, -500f), 10f, 120f, 900f, 40f).Clamped(3f);
            Assert.AreEqual(OrbitPose.PivotMax.x, p.pivot.x);
            Assert.AreEqual(OrbitPose.PivotMin.y, p.pivot.y);
            Assert.AreEqual(OrbitPose.PivotMin.z, p.pivot.z);
            Assert.AreEqual(OrbitPose.MaxPitch, p.pitch);
            Assert.AreEqual(OrbitPose.MaxDistance, p.distance);
            Assert.AreEqual(3f, new OrbitPose(Vector3.zero, 0f, 0f, 0.1f, 40f).Clamped(3f).distance);
        }

        [Test]
        public void Anchored_Pivot_Stays_On_The_Model()
        {
            var far = new Vector3(-12f, -1.7f, 84f);
            var p = new OrbitPose(far, 0f, 90f, 5f, 40f).Clamped(1f, true);
            Assert.AreEqual(far, p.pivot);
            Assert.AreEqual(OrbitPose.MaxPitch, p.pitch);
        }

        [Test]
        public void LookingAt_Rebuilds_The_Same_Camera()
        {
            var from = new Vector3(23f, 8.5f, 44f);
            var to = new Vector3(1f, 2.2f, -6f);
            var p = OrbitPose.LookingAt(from, to, 55f);
            Assert.Less(Vector3.Distance(from, p.Position), 0.01f);
            Assert.Less(Vector3.Angle(p.Rotation * Vector3.forward, to - from), 0.1f);
        }

        [Test]
        public void Blend_Turns_The_Short_Way_And_Ends_Exactly()
        {
            var a = new OrbitPose(Vector3.zero, 350f, 10f, 10f, 55f);
            var b = new OrbitPose(new Vector3(10f, 0f, 0f), 10f, 20f, 20f, 40f);
            var mid = OrbitPose.Blend(a, b, 0.5f, 0f);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(0f, mid.yaw)), 0.01f);
            var end = OrbitPose.Blend(a, b, 1f, 6f); // the lift is gone at both ends
            Assert.Less(Vector3.Distance(b.pivot, end.pivot), 0.01f);
            Assert.AreEqual(b.distance, end.distance, 0.01f);
        }

        [Test]
        public void Camera_Never_Goes_Under_Water_Ground_Or_Into_The_Hill()
        {
            Assert.GreaterOrEqual(OrbitPose.FloorY(new Vector3(0f, 0f, 30f), float.MinValue), 0.4f);
            Assert.AreEqual(1.35f, OrbitPose.FloorY(new Vector3(0f, 0f, -10f), 1f), 0.01f);
            Assert.Greater(OrbitPose.FloorY(new Vector3(0f, 0f, -55f), float.MinValue), 10f);
        }

        [Test]
        public void Bigger_Models_Are_Framed_From_Farther()
        {
            Assert.Greater(OrbitPose.FitDistance(5f, 40f), OrbitPose.FitDistance(1f, 40f));
        }
    }
}
#endif
