using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    [RequireComponent(typeof(BoxCollider), typeof(PortalView))]
    public sealed class PortalTraversal : MonoBehaviour
    {
        private BoxCollider _trigger;

        internal PortalTraversal Destination { get; private set; }
        internal Transform Room => transform.parent;

        private void Awake()
        {
            _trigger = GetComponent<BoxCollider>();
            PortalView linked = GetComponent<PortalView>().LinkedPortal;
            if (linked != null)
                Destination = linked.GetComponent<PortalTraversal>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.isTrigger && other.attachedRigidbody != null
                && other.attachedRigidbody.TryGetComponent(out PortalTraveller traveller))
                traveller.Enter(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.isTrigger && other.attachedRigidbody != null
                && other.attachedRigidbody.TryGetComponent(out PortalTraveller traveller))
                traveller.Exit(this);
        }

        internal bool IntersectsOpening(Bounds bounds, out float distance)
        {
            Vector3 normal = transform.forward;
            Vector3 center = transform.InverseTransformPoint(bounds.center);
            Vector3 halfSize = _trigger.size * 0.5f;
            distance = Mathf.Abs(center.z);
            return distance <= ExtentAlong(bounds.extents, normal)
                && Mathf.Abs(center.x - _trigger.center.x) <= halfSize.x + ExtentAlong(bounds.extents, transform.right)
                && Mathf.Abs(center.y - _trigger.center.y) <= halfSize.y + ExtentAlong(bounds.extents, transform.up);
        }

        private static float ExtentAlong(Vector3 extents, Vector3 axis)
        {
            return Mathf.Abs(axis.x) * extents.x + Mathf.Abs(axis.y) * extents.y + Mathf.Abs(axis.z) * extents.z;
        }

        internal bool CrossedOpening(Vector3 previousCenter, Vector3 currentCenter)
        {
            Vector3 from = transform.InverseTransformPoint(previousCenter);
            Vector3 to = transform.InverseTransformPoint(currentCenter);
            if (from.z < 0f || to.z >= 0f)
                return false;

            Vector3 crossing = Vector3.Lerp(from, to, from.z / (from.z - to.z));
            return ContainsOpening(crossing);
        }

        internal bool TryIntersectRay(Ray ray, out float distance)
        {
            distance = 0f;
            Vector3 origin = transform.InverseTransformPoint(ray.origin);
            Vector3 direction = transform.InverseTransformDirection(ray.direction);
            if (origin.z <= 0f || direction.z >= -0.0001f)
                return false;

            distance = -origin.z / direction.z;
            return ContainsOpening(origin + direction * distance);
        }

        private bool ContainsOpening(Vector3 localPoint)
        {
            Vector3 offset = localPoint - _trigger.center;
            Vector3 halfSize = _trigger.size * 0.5f;
            return Mathf.Abs(offset.x) <= halfSize.x && Mathf.Abs(offset.y) <= halfSize.y;
        }
    }
}
