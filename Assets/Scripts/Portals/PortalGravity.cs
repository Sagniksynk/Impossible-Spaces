using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    /// <summary>Gravity that belongs to the body, not the world: every portal rotates it with the body.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(PortalTraveller))]
    public sealed class PortalGravity : MonoBehaviour
    {
        private const float Strength = 9.81f;
        private Rigidbody _body;
        private PortalTraveller _traveller;

        internal Vector3 Up { get; private set; } = Vector3.up;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _traveller = GetComponent<PortalTraveller>();
            _body.useGravity = false;
        }

        private void OnEnable() => _traveller.Transferred += OnTransferred;
        private void OnDisable() => _traveller.Transferred -= OnTransferred;

        private void FixedUpdate()
        {
            if (!_body.isKinematic)
                _body.AddForce(-Up * Strength, ForceMode.Acceleration);
        }

        private void OnTransferred(PortalTraversal source, PortalTraversal destination)
        {
            Up = destination.TryGetComponent(out RoomGravity room)
                ? room.Up
                : PortalTransformUtility.GetRotationDelta(source.transform, destination.transform) * Up;
        }
    }
}
