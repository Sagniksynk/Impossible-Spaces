using System.Collections.Generic;
using ImpossibleSpaces.Portals;
using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    [RequireComponent(typeof(Rigidbody), typeof(PortalTraveller), typeof(LineRenderer))]
    public sealed class PortalSphereTrail : MonoBehaviour
    {
        private const float Lifetime = 0.14f;
        private const float MinSampleSpacing = 0.035f;
        private readonly Queue<(Vector3 point, float time)> _points = new Queue<(Vector3, float)>();
        private PortalTraveller _traveller;
        private Rigidbody _body;
        private LineRenderer _trail;
        private Vector3 _lastPoint;

        private void Awake()
        {
            _traveller = GetComponent<PortalTraveller>();
            _body = GetComponent<Rigidbody>();
            _trail = GetComponent<LineRenderer>();
            _trail.positionCount = 0;
        }

        private void OnEnable() => _traveller.Transferred += OnTransferred;

        private void OnDisable()
        {
            _traveller.Transferred -= OnTransferred;
            Clear();
        }

        private void LateUpdate()
        {
            Vector3 point = transform.position;
            while (_points.Count > 0 && Time.time - _points.Peek().time > Lifetime)
                _points.Dequeue();

            // Wait for interpolation to publish the exit pose before adding the first point there.
            bool moving = !_body.isKinematic && _body.linearVelocity.sqrMagnitude > 1f
                && (point - _body.position).sqrMagnitude < 1f;
            if (moving && (_points.Count == 0 || (point - _lastPoint).sqrMagnitude >= MinSampleSpacing * MinSampleSpacing))
            {
                _points.Enqueue((point, Time.time));
                _lastPoint = point;
            }

            _trail.positionCount = _points.Count;
            int index = 0;
            foreach (var sample in _points)
                _trail.SetPosition(index++, sample.point);
        }

        private void OnTransferred(PortalTraversal source, PortalTraversal destination) => Clear();

        private void Clear()
        {
            _points.Clear();
            _trail.positionCount = 0;
        }
    }
}
