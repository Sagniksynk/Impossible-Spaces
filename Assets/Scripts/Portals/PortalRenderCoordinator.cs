using System.Collections.Generic;
using ImpossibleSpaces.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ImpossibleSpaces.Portals
{
    /// <summary>
    /// Renders portal views deepest-first. Level N of a chain is drawn into scratch[N-1] while it samples scratch[N],
    /// so a portal can appear inside itself without ever reading the texture it is writing.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class PortalRenderCoordinator : MonoBehaviour
    {
        internal const int DepthLimit = 8;
        private const int SideDoorDepth = 3;
        // A deeper view is skipped once its doorway covers less than this fraction of the screen.
        private const float MinNestedArea = 0.0025f;

        [SerializeField] private Camera playerCamera;
        [SerializeField] private PortalView[] portals;
        [SerializeField, Range(1, DepthLimit)] private int depth = 2;
        [SerializeField] private Color fallbackColor = Color.black;

        private static readonly int FeedId = Shader.PropertyToID("_BaseMap");
        private readonly Plane[] _playerFrustum = new Plane[6];
        private readonly Plane[] _portalFrustum = new Plane[6];
        private readonly UniversalRenderPipeline.SingleCameraRequest _request = new UniversalRenderPipeline.SingleCameraRequest();
        private readonly PortalView[] _chain = new PortalView[DepthLimit];
        private readonly Pose[] _viewers = new Pose[DepthLimit];
        private readonly RenderTexture[] _scratch = new RenderTexture[DepthLimit - 1];
        private MaterialPropertyBlock _properties;
        private Texture2D _fallback;
        private bool _hasMainLoop;

        internal PortalView[] Portals => portals;
        internal int? DepthOverride { get; set; }
        internal int RenderDepth => Mathf.Clamp(DepthOverride ?? Mathf.Min(depth, GameSettings.PortalDepthCap), 0, DepthLimit);
        internal int LastPassCount { get; private set; }
        internal int LastDeepest { get; private set; }

        private void Awake()
        {
            foreach (PortalView portal in portals)
                _hasMainLoop |= portal.NestPriority > 0;
            _properties = new MaterialPropertyBlock();
            _fallback = new Texture2D(1, 1, TextureFormat.RGBAHalf, false, true) { name = "Portal Fallback" };
            _fallback.SetPixel(0, 0, fallbackColor.linear);
            _fallback.Apply();
        }

        internal HashSet<RenderTexture> AllocatedTargets()
        {
            var targets = new HashSet<RenderTexture>();
            foreach (PortalView portal in portals)
            {
                RenderTexture target = portal.ViewCamera.targetTexture;
                if (target != null && target.IsCreated())
                    targets.Add(target);
            }
            foreach (RenderTexture target in _scratch)
            {
                if (target != null && target.IsCreated())
                    targets.Add(target);
            }
            return targets;
        }

        private RenderTexture Scratch(int index)
        {
            if (_scratch[index] != null)
                return _scratch[index];

            RenderTextureDescriptor descriptor = portals[0].ViewCamera.targetTexture.descriptor;
            // The third level and beyond cover few pixels, so half resolution is enough.
            if (index >= 2)
            {
                descriptor.width /= 2;
                descriptor.height /= 2;
            }

            return _scratch[index] = new RenderTexture(descriptor)
            {
                name = "Nested Portal View " + (index + 1),
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
        }

        private void OnDisable()
        {
            for (int i = 0; i < _scratch.Length; i++)
            {
                if (_scratch[i] == null)
                    continue;

                _scratch[i].Release();
                Destroy(_scratch[i]);
                _scratch[i] = null;
            }
        }

        private void OnDestroy()
        {
            if (_fallback != null)
                Destroy(_fallback);
        }

        private void LateUpdate()
        {
            foreach (PortalView portal in portals)
                Bind(portal, _fallback);

            LastPassCount = 0;
            LastDeepest = 0;
            int limit = RenderDepth;
            if (limit == 0)
                return;

            var viewer = playerCamera.transform;
            Pose playerPose = new Pose(viewer.position, viewer.rotation);
            Matrix4x4 projection = playerCamera.projectionMatrix;
            GeometryUtility.CalculateFrustumPlanes(playerCamera, _playerFrustum);

            try
            {
                foreach (PortalView outer in portals)
                {
                    if (!CanSee(outer, viewer.position, _playerFrustum))
                        continue;

                    RenderChain(outer, playerPose, projection, limit);
                }
            }
            finally
            {
                // Restore each main view after the scratch textures have been consumed by their parents.
                foreach (PortalView portal in portals)
                {
                    portal.PositionCamera(playerPose, projection);
                    Bind(portal, portal.ViewCamera.targetTexture);
                }
            }
        }

        private void RenderChain(PortalView outer, Pose playerPose, Matrix4x4 projection, int limit)
        {
            _chain[0] = outer;
            _viewers[0] = playerPose;
            outer.PositionCamera(playerPose, projection);

            // Where some doorways are marked as the main loop, the others recurse less.
            if (outer.NestPriority == 0 && _hasMainLoop)
                limit = Mathf.Min(limit, SideDoorDepth);

            int length = 1;
            while (length < limit)
            {
                PortalView next = FindInner(_chain[length - 1]);
                if (next == null || ScreenArea(_chain[length - 1].ViewCamera, next) < MinNestedArea)
                    break;

                Transform eye = _chain[length - 1].ViewCamera.transform;
                _viewers[length] = new Pose(eye.position, eye.rotation);
                next.PositionCamera(_viewers[length], projection);
                _chain[length++] = next;
            }

            LastDeepest = Mathf.Max(LastDeepest, length);
            for (int level = length - 1; level >= 0; level--)
            {
                PortalView portal = _chain[level];
                // The same portal can appear at several levels, so its camera is placed again for each one.
                portal.PositionCamera(_viewers[level], projection);
                PortalView child = level + 1 < length ? _chain[level + 1] : null;
                if (child != null)
                    Bind(child, Scratch(level));

                Render(portal, level == 0 ? portal.ViewCamera.targetTexture : Scratch(level - 1));
                if (child != null)
                    Bind(child, _fallback);
            }
        }

        /// <summary>Fraction of the camera's view covered by a doorway's bounding rectangle.</summary>
        private static float ScreenArea(Camera camera, PortalView portal)
        {
            Matrix4x4 toClip = camera.projectionMatrix * camera.worldToCameraMatrix
                * portal.Surface.transform.localToWorldMatrix;
            Vector2 min = Vector2.one, max = -Vector2.one;
            for (int corner = 0; corner < 4; corner++)
            {
                Vector4 clip = toClip * new Vector4((corner & 1) - 0.5f, (corner >> 1) - 0.5f, 0f, 1f);
                // A corner behind the eye means the doorway is right on top of the camera.
                if (clip.w <= 0.01f)
                    return 1f;

                var point = new Vector2(clip.x / clip.w, clip.y / clip.w);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            float width = Mathf.Min(max.x, 1f) - Mathf.Max(min.x, -1f);
            float height = Mathf.Min(max.y, 1f) - Mathf.Max(min.y, -1f);
            return Mathf.Max(width, 0f) * Mathf.Max(height, 0f) * 0.25f;
        }

        private PortalView FindInner(PortalView outer)
        {
            Camera camera = outer.ViewCamera;
            Vector3 eye = camera.transform.position;
            GeometryUtility.CalculateFrustumPlanes(camera, _portalFrustum);
            PortalView nearest = null;
            float closest = float.PositiveInfinity;
            foreach (PortalView candidate in portals)
            {
                if (candidate == outer.LinkedPortal
                    || candidate.transform.parent != outer.LinkedPortal.transform.parent
                    || !CanSee(candidate, eye, _portalFrustum))
                    continue;

                float distance = (candidate.Surface.bounds.center - eye).sqrMagnitude;
                if (nearest == null || candidate.NestPriority > nearest.NestPriority
                    || (candidate.NestPriority == nearest.NestPriority && distance < closest))
                {
                    nearest = candidate;
                    closest = distance;
                }
            }

            return nearest;
        }

        private static bool CanSee(PortalView portal, Vector3 eye, Plane[] frustum)
        {
            return portal.isActiveAndEnabled && portal.LinkedPortal.isActiveAndEnabled
                && Vector3.Dot(portal.transform.forward, eye - portal.Surface.transform.position) > 0f
                && GeometryUtility.TestPlanesAABB(frustum, portal.Surface.bounds);
        }

        private void Render(PortalView portal, RenderTexture target)
        {
            _request.destination = target;
            RenderPipeline.SubmitRenderRequest(portal.ViewCamera, _request);
            LastPassCount++;
        }

        private void Bind(PortalView portal, Texture texture)
        {
            portal.Surface.GetPropertyBlock(_properties);
            _properties.SetTexture(FeedId, texture);
            portal.Surface.SetPropertyBlock(_properties);
        }
    }
}
