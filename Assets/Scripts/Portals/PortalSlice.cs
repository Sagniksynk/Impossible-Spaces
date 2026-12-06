using UnityEngine;
using UnityEngine.Rendering;

namespace ImpossibleSpaces.Portals
{
    [RequireComponent(typeof(PortalTraveller), typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PortalSlice : MonoBehaviour
    {
        private static readonly int PlaneId = Shader.PropertyToID("_PortalSlicePlane");
        private static readonly int EnabledId = Shader.PropertyToID("_PortalSliceEnabled");
        private MaterialPropertyBlock _properties;
        private PortalTraveller _traveller;
        private MeshRenderer _original;
        private MeshRenderer _copy;
        private bool _sliced;

        private void Awake()
        {
            _traveller = GetComponent<PortalTraveller>();
            _original = GetComponent<MeshRenderer>();
            _properties = new MaterialPropertyBlock();

            var proxy = new GameObject(name + " Portal Slice");
            proxy.layer = gameObject.layer;
            proxy.AddComponent<MeshFilter>().sharedMesh = GetComponent<MeshFilter>().sharedMesh;
            _copy = proxy.AddComponent<MeshRenderer>();
            _copy.sharedMaterials = _original.sharedMaterials;
            _copy.shadowCastingMode = ShadowCastingMode.Off;
            _copy.enabled = false;
        }

        private void LateUpdate()
        {
            var nearest = FindIntersectingPortal();
            if (nearest == null)
            {
                ClearSlice();
                return;
            }

            Transform entry = nearest.transform;
            Transform exit = nearest.Destination.transform;
            Pose pose = PortalTransformUtility.MapPose(entry, exit, new Pose(transform.position, transform.rotation));
            _copy.transform.SetPositionAndRotation(pose.position, pose.rotation);
            _copy.transform.localScale = transform.lossyScale;
            // Let the direct mesh cover the filtered edge of the lower-resolution portal feed.
            ApplyPlane(_original, entry, 0.008f);
            ApplyPlane(_copy, exit, 0f);
            _sliced = true;
            _copy.enabled = _original.enabled;
        }

        private PortalTraversal FindIntersectingPortal()
        {
            PortalTraversal nearest = null;
            float closest = float.PositiveInfinity;
            Bounds bounds = _original.bounds;
            foreach (PortalTraversal portal in _traveller.NearbyPortals)
            {
                if (portal == null || portal.Destination == null || !portal.isActiveAndEnabled
                    || !portal.Destination.isActiveAndEnabled || !portal.IntersectsOpening(bounds, out float distance)
                    || distance >= closest)
                    continue;

                nearest = portal;
                closest = distance;
            }

            return nearest;
        }

        private void ApplyPlane(Renderer target, Transform frame, float overlap)
        {
            Vector3 normal = frame.forward;
            target.GetPropertyBlock(_properties);
            _properties.SetVector(PlaneId, new Vector4(normal.x, normal.y, normal.z, overlap - Vector3.Dot(normal, frame.position)));
            _properties.SetFloat(EnabledId, 1f);
            target.SetPropertyBlock(_properties);
        }

        private void OnDisable() => ClearSlice();

        private void ClearSlice()
        {
            if (!_sliced)
                return;

            _sliced = false;
            _copy.enabled = false;
            _original.GetPropertyBlock(_properties);
            _properties.SetFloat(EnabledId, 0f);
            _original.SetPropertyBlock(_properties);
        }

        private void OnDestroy()
        {
            if (_copy != null)
                Destroy(_copy.gameObject);
        }
    }
}
