using ImpossibleSpaces.Portals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImpossibleSpaces.Puzzles
{
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(PortalTraveller))]
    [DefaultExecutionOrder(75)]
    public sealed class TurningSphere : MonoBehaviour
    {
        [SerializeField] private PortalTraversal firstPortal;
        [SerializeField] private PortalTraversal secondPortal;
        [SerializeField] private bool sandboxLaunch;
        [SerializeField] private InputActionAsset inputActions;

        internal const float LaunchSpeed = 18f;
        private Rigidbody _body;
        private PortalTraveller _traveller;
        private PortalTraversal _room;
        private InputAction _launch;
        private bool _launched;
        private int _crossings;

        public bool CompletedRoute => _crossings == 2;
        internal Transform Room => _room.Room;

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _traveller = GetComponent<PortalTraveller>();
            _room = firstPortal;
            _body.useGravity = false;
            if (sandboxLaunch)
            {
                _launch = inputActions.FindAction("Player/ThrowSphere", true);
                _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                _body.isKinematic = true;
                _body.detectCollisions = false;
            }
        }

        private void OnEnable()
        {
            _traveller.Transferred += OnTransfer;
            _launch?.Enable();
        }

        private void OnDisable()
        {
            _traveller.Transferred -= OnTransfer;
            _launch?.Disable();
        }

        private void Update()
        {
            if (_launch == null || !_body.isKinematic || !_launch.WasPressedThisFrame())
                return;

            _body.isKinematic = false;
            _body.detectCollisions = true;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Throw(Quaternion.Euler(-17f, 0f, 0f) * Vector3.forward);
        }

        private void FixedUpdate()
        {
            if (!_body.isKinematic)
                _body.AddForce(-_room.Room.up * 9.81f, ForceMode.Acceleration);
        }

        internal void CancelAttempt()
        {
            _launched = false;
            _crossings = 0;
        }

        internal void Throw(Vector3 direction, bool fromStartRoom = true)
        {
            // A held sphere reaches through the first doorway before its thrower does: that leg already counts.
            _crossings = _room == firstPortal.Destination ? 1 : 0;
            _launched = fromStartRoom && (_crossings == 1 || _room.Room == firstPortal.Room);
            _body.linearVelocity = direction * LaunchSpeed;
        }

        private void OnTransfer(PortalTraversal source, PortalTraversal destination)
        {
            _room = destination;
            if (!_launched)
                return;

            if ((_crossings == 0 && source == firstPortal) || (_crossings == 1 && source == secondPortal))
                _crossings++;
            else
                CancelAttempt();
        }
    }
}
