using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    [RequireComponent(typeof(Rigidbody))]
    [DefaultExecutionOrder(50)]
    public sealed class PortalTraveller : MonoBehaviour
    {
        private readonly HashSet<PortalTraversal> _nearby = new HashSet<PortalTraversal>();
        private Rigidbody _body;
        private Vector3 _previousCenter;

        internal IEnumerable<PortalTraversal> NearbyPortals => _nearby;
        internal event Action<PortalTraversal, PortalTraversal> Transferred;

        /// <summary>Every transfer in the game: audio, effects, carry bookkeeping and the debug overlay listen here.</summary>
        internal static event Action<PortalTraveller, PortalTraversal, PortalTraversal> AnyTransferred;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
        }

        private void OnEnable() => Rebase();

        /// <summary>Forget the previous position, so a scripted relocation never reads as a crossing.</summary>
        internal void Rebase() => _previousCenter = _body.worldCenterOfMass;

        internal void Enter(PortalTraversal portal) => _nearby.Add(portal);

        internal void Exit(PortalTraversal portal) => _nearby.Remove(portal);

        private void FixedUpdate()
        {
            Vector3 center = _body.worldCenterOfMass;
            foreach (PortalTraversal source in _nearby)
            {
                if (source == null || !source.isActiveAndEnabled || source.Destination == null
                    || !source.Destination.isActiveAndEnabled || !source.CrossedOpening(_previousCenter, center))
                    continue;

                Transfer(source, source.Destination);
                return;
            }

            _previousCenter = center;
        }

        private void Transfer(PortalTraversal source, PortalTraversal destination)
        {
            Quaternion delta = PortalTransformUtility.GetRotationDelta(source.transform, destination.transform);
            Pose pose = PortalTransformUtility.MapPose(source.transform, destination.transform,
                new Pose(_body.position, _body.rotation));

            _body.position = pose.position;
            _body.rotation = pose.rotation;
            if (!_body.isKinematic)
            {
                _body.linearVelocity = delta * _body.linearVelocity;
                _body.angularVelocity = delta * _body.angularVelocity;
            }

            // Rebase at the exit so the transfer itself never counts as another crossing.
            _previousCenter = _body.worldCenterOfMass;
            _nearby.Clear();
            _nearby.Add(destination);
            Transferred?.Invoke(source, destination);
            AnyTransferred?.Invoke(this, source, destination);
        }
    }
}
