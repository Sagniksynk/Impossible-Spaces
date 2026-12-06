using ImpossibleSpaces.Portals;
using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    [DefaultExecutionOrder(150)]
    public sealed class BeamEmitter : MonoBehaviour
    {
        private const float Range = 80f;
        private const float ExitOffset = 0.01f;

        [SerializeField] private PortalTraversal[] portals;
        [SerializeField] private BeamReceiver receiver;
        [SerializeField] private PortalTraversal[] requiredEntries;
        [SerializeField] private LineRenderer[] cores;
        [SerializeField] private LineRenderer[] halos;
        [SerializeField] private Transform[] contacts;

        public int LastHopCount { get; private set; }
        public int SegmentCount { get; private set; }
        public int ReflectionCount { get; private set; }
        public float TracedDistance { get; private set; }

        private void LateUpdate() => Trace();

        internal void Trace()
        {
            var ray = new Ray(transform.position, transform.forward);
            float remaining = Range;
            LastHopCount = 0;
            SegmentCount = 0;
            ReflectionCount = 0;
            bool sequenceMatches = true;
            bool received = false;
            int required = requiredEntries != null ? requiredEntries.Length : 0;

            // One line segment per leg, so the renderer count is also the bounce budget.
            while (remaining > 0f && SegmentCount < cores.Length)
            {
                bool hitSolid = Physics.Raycast(ray, out RaycastHit hit, remaining,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float distance = hitSolid ? hit.distance : remaining;
                PortalTraversal entry = null;
                foreach (PortalTraversal portal in portals)
                {
                    if (portal == null || !portal.isActiveAndEnabled || portal.Destination == null
                        || !portal.Destination.isActiveAndEnabled || !portal.TryIntersectRay(ray, out float aperture)
                        || aperture >= distance - 0.0001f)
                        continue;

                    distance = aperture;
                    entry = portal;
                }

                if (entry == null && hitSolid && hit.collider.TryGetComponent(out BeamReflector reflector)
                    && reflector.TryReflect(ray, out Vector3 mirrorPoint, out Vector3 bounced))
                {
                    SetSegment(SegmentCount++, ray.origin, mirrorPoint);
                    remaining -= Vector3.Distance(ray.origin, mirrorPoint) + ExitOffset;
                    ray = new Ray(mirrorPoint + bounced * ExitOffset, bounced);
                    ReflectionCount++;
                    continue;
                }

                Vector3 point = ray.GetPoint(distance);
                SetSegment(SegmentCount++, ray.origin, point);
                remaining -= distance;
                if (entry == null)
                {
                    received = hitSolid && receiver != null && hit.collider == receiver.Target
                        && (required == 0 || (sequenceMatches && LastHopCount == required));
                    break;
                }

                if (remaining <= ExitOffset)
                    break;

                if (required > 0)
                    sequenceMatches &= LastHopCount < required && entry == requiredEntries[LastHopCount];

                if (LastHopCount < contacts.Length)
                {
                    Transform contact = contacts[LastHopCount];
                    contact.position = point + entry.transform.forward * 0.04f;
                    if (!contact.gameObject.activeSelf)
                        contact.gameObject.SetActive(true);
                }

                var mapped = PortalTransformUtility.MapPose(entry.transform, entry.Destination.transform,
                    new Pose(point, Quaternion.LookRotation(ray.direction)));
                Vector3 outgoing = mapped.forward;
                ray = new Ray(mapped.position + outgoing * ExitOffset, outgoing);
                remaining -= ExitOffset;
                LastHopCount++;
            }

            TracedDistance = Range - remaining;
            HideUnused();
            if (receiver != null)
                receiver.SetLit(received);
        }

        private void SetSegment(int index, Vector3 start, Vector3 end)
        {
            SetLine(cores[index], start, end);
            SetLine(halos[index], start, end);
        }

        private static void SetLine(LineRenderer line, Vector3 start, Vector3 end)
        {
            line.enabled = true;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }

        private void HideUnused()
        {
            for (int i = SegmentCount; i < cores.Length; i++)
            {
                if (cores[i] != null)
                    cores[i].enabled = false;
                if (halos[i] != null)
                    halos[i].enabled = false;
            }

            for (int i = LastHopCount; i < contacts.Length; i++)
            {
                if (contacts[i] != null)
                    contacts[i].gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            SegmentCount = 0;
            LastHopCount = 0;
            HideUnused();
            if (receiver != null)
                receiver.SetLit(false);
        }
    }
}
