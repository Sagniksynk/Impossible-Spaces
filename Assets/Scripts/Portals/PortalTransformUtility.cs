using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    public static class PortalTransformUtility
    {
        private static readonly Quaternion HalfTurn = Quaternion.Euler(0f, 180f, 0f);

        public static Pose MapPose(Transform source, Transform destination, Pose worldPose)
        {
            Quaternion delta = GetRotationDelta(source, destination);
            Vector3 offset = worldPose.position - source.position;
            return new Pose(destination.position + delta * offset, delta * worldPose.rotation);
        }

        internal static Quaternion GetRotationDelta(Transform source, Transform destination)
        {
            return destination.rotation * HalfTurn * Quaternion.Inverse(source.rotation);
        }
    }
}
