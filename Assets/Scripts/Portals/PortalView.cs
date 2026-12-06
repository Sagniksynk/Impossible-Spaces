using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    public sealed class PortalView : MonoBehaviour
    {
        [SerializeField] private PortalView linkedPortal;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private bool clipExitPlane;
        [SerializeField] private MeshRenderer surface;
        // When several doorways are visible inside a view, the highest priority one gets the recursion.
        [SerializeField] private int nestPriority;

        internal PortalView LinkedPortal => linkedPortal;
        internal Camera ViewCamera => viewCamera;
        internal MeshRenderer Surface => surface;
        internal int NestPriority => nestPriority;

        private void LateUpdate()
        {
            if (linkedPortal == null || playerCamera == null || viewCamera == null || !viewCamera.enabled)
                return;

            Transform viewer = playerCamera.transform;
            PositionCamera(new Pose(viewer.position, viewer.rotation), playerCamera.projectionMatrix);
        }

        /// <summary>
        /// While culling, Unity unprojects each screen corner at depth 0.95 and logs "Screen position out of view
        /// frustum" if that point lands at infinity. An oblique projection tilts the far plane enough for that to
        /// happen now and then, deep in recursion. A tilted far plane is otherwise normal and must be kept:
        /// without the oblique clip, whatever stands behind the exit doorway is drawn over the view.
        /// </summary>
        internal static bool IsSound(Matrix4x4 projection)
        {
            Matrix4x4 inverse = projection.inverse;
            for (int corner = 0; corner < 4; corner++)
            {
                float w = (inverse * new Vector4((corner & 1) * 2 - 1, (corner & 2) - 1, 0.95f, 1f)).w;
                if (!(Mathf.Abs(w) > 3e-7f))
                    return false;
            }

            return true;
        }

        // The fallback: an ordinary projection whose near plane starts at the closest corner of the exit.
        private Matrix4x4 ClipAtDepth(Matrix4x4 projection, Matrix4x4 cameraSpace, Transform exit)
        {
            var box = exit.GetComponent<BoxCollider>();
            if (box == null)
                return projection;

            float near = float.PositiveInfinity;
            for (int corner = 0; corner < 4; corner++)
            {
                var local = new Vector3(box.center.x + ((corner & 1) - 0.5f) * box.size.x,
                    box.center.y + ((corner >> 1) - 0.5f) * box.size.y, 0f);
                near = Mathf.Min(near, -cameraSpace.MultiplyPoint3x4(exit.TransformPoint(local)).z);
            }

            float far = viewCamera.farClipPlane;
            near = Mathf.Clamp(near, viewCamera.nearClipPlane, far * 0.5f);
            projection.m22 = -(far + near) / (far - near);
            projection.m23 = -2f * far * near / (far - near);
            return projection;
        }

        internal void PositionCamera(Pose viewer, Matrix4x4 projection)
        {
            Pose pose = PortalTransformUtility.MapPose(transform, linkedPortal.transform,
                viewer);
            viewCamera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            viewCamera.projectionMatrix = projection;

            Transform exit = linkedPortal.transform;
            // Close to the seam the interpolated eye can reach the retained side before the transfer.
            if (!clipExitPlane || Vector3.Dot(exit.forward, pose.position - exit.position) >= -0.02f)
                return;

            Matrix4x4 cameraSpace = viewCamera.worldToCameraMatrix;
            Vector3 point = cameraSpace.MultiplyPoint3x4(exit.position);
            Vector3 normal = cameraSpace.MultiplyVector(exit.forward).normalized;
            var plane = new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal));
            Matrix4x4 oblique = viewCamera.CalculateObliqueMatrix(plane);
            viewCamera.projectionMatrix = IsSound(oblique) ? oblique : ClipAtDepth(projection, cameraSpace, exit);
        }
    }
}
