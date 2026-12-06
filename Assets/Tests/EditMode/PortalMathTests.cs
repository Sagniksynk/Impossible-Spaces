using ImpossibleSpaces.Portals;
using ImpossibleSpaces.Puzzles;
using NUnit.Framework;
using UnityEngine;

namespace ImpossibleSpaces.Tests
{
    public sealed class PortalMathTests
    {
        private Transform _a;
        private Transform _b;

        private static Transform Frame(Vector3 position, Quaternion rotation)
        {
            var transform = new GameObject("Frame").transform;
            transform.SetPositionAndRotation(position, rotation);
            return transform;
        }

        [SetUp]
        public void SetUp()
        {
            _a = Frame(new Vector3(0f, 0f, 4f), Quaternion.Euler(0f, 180f, 0f));
            _b = Frame(new Vector3(30f, 0f, -8f), Quaternion.Euler(0f, 90f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_a.gameObject);
            Object.DestroyImmediate(_b.gameObject);
        }

        private static void AssertClose(Vector3 expected, Vector3 actual, float tolerance = 1e-3f)
        {
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(tolerance), $"expected {expected} got {actual}");
        }

        [Test]
        public void MappingThereAndBackReturnsTheSamePose()
        {
            var pose = new Pose(new Vector3(0.7f, 1.2f, 3.1f), Quaternion.Euler(10f, 25f, 5f));
            Pose back = PortalTransformUtility.MapPose(_b, _a, PortalTransformUtility.MapPose(_a, _b, pose));
            AssertClose(pose.position, back.position);
            Assert.That(Quaternion.Angle(pose.rotation, back.rotation), Is.LessThan(0.1f));
        }

        [Test]
        public void MomentumIntoOnePortalLeavesTheOtherAlongItsForward()
        {
            Quaternion delta = PortalTransformUtility.GetRotationDelta(_a, _b);
            Vector3 into = -_a.forward * 18f;
            AssertClose(_b.forward * 18f, delta * into);
        }

        [Test]
        public void TwoQuarterTurnsAddUp()
        {
            Transform c = Frame(new Vector3(5f, 0f, 0f), Quaternion.identity);
            Transform d = Frame(new Vector3(9f, 0f, 0f), Quaternion.Euler(0f, -90f, 0f));
            Vector3 velocity = -_a.forward * 10f;
            velocity = PortalTransformUtility.GetRotationDelta(_a, _b) * velocity; // leaves B along +X
            AssertClose(new Vector3(10f, 0f, 0f), velocity);
            c.rotation = Quaternion.LookRotation(-velocity);
            velocity = PortalTransformUtility.GetRotationDelta(c, d) * velocity;
            AssertClose(d.forward * 10f, velocity);
            Object.DestroyImmediate(c.gameObject);
            Object.DestroyImmediate(d.gameObject);
        }

        [Test]
        public void RolledExitTurnsGravityOver()
        {
            Transform floor = Frame(new Vector3(-3.75f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));
            Transform ceiling = Frame(new Vector3(3.75f, 5f, 0f), Quaternion.LookRotation(Vector3.left, Vector3.down));
            AssertClose(Vector3.down, PortalTransformUtility.GetRotationDelta(floor, ceiling) * Vector3.up);
            Pose feet = PortalTransformUtility.MapPose(floor, ceiling, new Pose(new Vector3(-3.75f, 1f, 0f), Quaternion.identity));
            AssertClose(new Vector3(3.75f, 4f, 0f), feet.position);
            Object.DestroyImmediate(floor.gameObject);
            Object.DestroyImmediate(ceiling.gameObject);
        }

        [Test]
        public void PrismTurnsTheBeamByARightAngle()
        {
            Vector3 normal = Quaternion.identity * BeamReflector.LocalNormal;
            var ray = new Ray(new Vector3(-3f, 0.45f, -1f), Vector3.right);
            Assert.IsTrue(BeamReflector.Reflect(ray, new Vector3(-0.5f, 0.35f, -1f), normal, 0.5f,
                out Vector3 point, out Vector3 direction));
            AssertClose(new Vector3(-0.5f, 0.45f, -1f), point);
            AssertClose(Vector3.forward, direction);
        }

        [Test]
        public void PrismMissesWhenTheRayPassesOutsideTheMirror()
        {
            var ray = new Ray(new Vector3(-3f, 2f, -1f), Vector3.right);
            Assert.IsFalse(BeamReflector.Reflect(ray, new Vector3(0f, 0.35f, -1f), BeamReflector.LocalNormal, 0.5f, out _, out _));
        }

        [Test]
        public void DroppedPrismSnapsToGridAndHeading()
        {
            var snap = new GameObject().AddComponent<SnapOnDrop>();
            Pose pose = snap.Snap(new Pose(new Vector3(-0.62f, 1.2f, -0.9f), Quaternion.Euler(3f, 191f, 2f)));
            AssertClose(new Vector3(-0.5f, 1.2f, -1f), pose.position);
            Assert.That(Quaternion.Angle(pose.rotation, Quaternion.Euler(0f, 180f, 0f)), Is.LessThan(0.1f));
            Object.DestroyImmediate(snap.gameObject);
        }

        // A tilted far plane is normal for an oblique projection. Rejecting it left angled doorways unclipped.
        [TestCase(0f, 0f, -1f, -1.5f, TestName = "Oblique clip seen head on is usable")]
        [TestCase(0.87f, 0f, -0.5f, -0.75f, TestName = "Oblique clip seen at 60 degrees is usable")]
        [TestCase(0.98f, 0.1f, -0.17f, -3f, TestName = "Oblique clip seen almost side on is usable")]
        public void AngledDoorwaysKeepTheObliqueClip(float x, float y, float z, float distance)
        {
            var camera = new GameObject().AddComponent<Camera>();
            camera.fieldOfView = 72f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 1000f;
            Vector3 normal = new Vector3(x, y, z).normalized;
            Matrix4x4 oblique = camera.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, distance));
            Assert.IsTrue(PortalView.IsSound(oblique));
            Object.DestroyImmediate(camera.gameObject);
        }

        [Test]
        public void ProjectionWhoseCornerUnprojectsToInfinityIsRejected()
        {
            Matrix4x4 inverse = Matrix4x4.identity;
            inverse.SetRow(3, new Vector4(0f, 0f, 1f, -0.95f));
            Assert.IsFalse(PortalView.IsSound(inverse.inverse));
        }

        [Test]
        public void ChambersPlayInOrderAndTheLastHasNoSuccessor()
        {
            Assert.AreEqual("TheTurningHouse", Chambers.Next("TheCloset"));
            Assert.AreEqual("TheEndlessHall", Chambers.Next("TheInfiniteChamber"));
            Assert.IsNull(Chambers.Next("TheEndlessHall"));
            Assert.IsNull(Chambers.Next("PortalSandbox"));
        }
    }
}
