using ImpossibleSpaces.Audio;
using ImpossibleSpaces.Player;
using ImpossibleSpaces.Portals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImpossibleSpaces.Puzzles
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider), typeof(PortalTraveller))]
    [DefaultExecutionOrder(100)]
    public sealed class ClosetCubeCarry : MonoBehaviour
    {
        [SerializeField] private Camera lookCamera;
        [SerializeField] private Collider[] props;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private PortalTraversal playerStartRoom;

        private Rigidbody _player;
        private FirstPersonController _controller;
        private CapsuleCollider _playerCollider;
        private PortalTraveller _playerTraveller;
        private PortalTraversal _playerRoom;
        private PortalTraversal _bridge;
        private Collider _held;
        private Collider _looked;
        private Rigidbody _body;
        private PortalTraveller _heldTraveller;
        private InputAction _interact;
        private InputAction _rotateLeft;
        private InputAction _rotateRight;
        private InputAction _throw;
        private Quaternion _heldRotation;
        private readonly RaycastHit[] _sweepHits = new RaycastHit[16];
        private readonly Collider[] _overlaps = new Collider[16];

        public bool IsHolding => _held != null;
        public bool CanPickUp => _looked != null;
        public bool DropBlocked { get; private set; }

        // Facing includes the mouse yaw held by the camera, not just the body.
        private Quaternion Facing => _controller != null ? _controller.Heading : _player.rotation;

        internal Collider Held => _held;
        internal Collider Looked => _looked;
        internal TurningSphere HeldSphere { get; private set; }

        /// <summary>Aim direction expressed in the held object's room, which may be across a portal from the eye.</summary>
        internal Vector3 AimDirection => _bridge == null
            ? lookCamera.transform.forward
            : PortalTransformUtility.GetRotationDelta(_bridge.transform, _bridge.Destination.transform) * lookCamera.transform.forward;

        private void Awake()
        {
            _player = GetComponent<Rigidbody>();
            _controller = GetComponent<FirstPersonController>();
            _playerCollider = GetComponent<CapsuleCollider>();
            _playerTraveller = GetComponent<PortalTraveller>();
            _playerRoom = playerStartRoom;
            _interact = inputActions.FindAction("Player/Interact", true);
            _rotateLeft = inputActions.FindAction("Player/RotateCubeLeft", true);
            _rotateRight = inputActions.FindAction("Player/RotateCubeRight", true);
            _throw = inputActions.FindAction("Player/ThrowSphere", true);
        }

        private void OnEnable()
        {
            PortalTraveller.AnyTransferred += OnTransferred;
            _interact.Enable();
            _rotateLeft.Enable();
            _rotateRight.Enable();
            _throw.Enable();
        }

        private void OnDisable()
        {
            PortalTraveller.AnyTransferred -= OnTransferred;
            _interact.Disable();
            _rotateLeft.Disable();
            _rotateRight.Disable();
            _throw.Disable();
            if (IsHolding && _body != null)
                Drop();
        }

        private void Update()
        {
            _looked = null;
            Transform eye = lookCamera.transform;
            if (!IsHolding && Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 2.5f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && System.Array.IndexOf(props, hit.collider) >= 0)
                _looked = hit.collider;

            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            bool throwing = HeldSphere != null && _throw.WasPressedThisFrame();
            if (throwing)
                ThrowHeld();
            else if (_interact.WasPressedThisFrame())
            {
                if (IsHolding)
                    TryDrop();
                else if (CanPickUp)
                    PickUp(_looked);
            }

            if (!IsHolding || HeldSphere != null)
                return;

            Turn((_rotateRight.WasPressedThisFrame() ? 1 : 0) - (_rotateLeft.WasPressedThisFrame() ? 1 : 0));
        }

        internal void Turn(int steps)
        {
            if (steps != 0)
                _heldRotation = Quaternion.Euler(0f, steps * 15f, 0f) * _heldRotation;
        }

        internal void ThrowHeld()
        {
            if (HeldSphere == null)
                return;

            TurningSphere sphere = HeldSphere;
            Vector3 direction = AimDirection;
            bool fromStartRoom = _playerRoom.Room == playerStartRoom.Room;
            if (!TryDrop())
                return;

            sphere.Throw(direction, fromStartRoom);
            AudioDirector.Play(Sfx.Throw, sphere.transform.position);
        }

        internal void PickUp(Collider prop)
        {
            _held = prop;
            _looked = null;
            _body = prop.attachedRigidbody;
            _heldTraveller = _body.GetComponent<PortalTraveller>();
            HeldSphere = _body.GetComponent<TurningSphere>();
            if (HeldSphere != null)
                HeldSphere.CancelAttempt();
            _bridge = null;
            _heldRotation = Quaternion.Inverse(Facing) * _body.rotation;
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            _body.isKinematic = true;
            Physics.IgnoreCollision(_playerCollider, _held);
            AudioDirector.Play(Sfx.PickUp, _body.position);
        }

        internal bool TryDrop()
        {
            if (!IsHolding)
                return false;

            DropBlocked = Physics.ComputePenetration(_playerCollider, _player.position, _player.rotation,
                _held, _body.position, _body.rotation, out _, out _);
            if (DropBlocked)
                return false;

            Drop();
            return true;
        }

        private void Drop()
        {
            Collider prop = _held;
            _held = null;
            HeldSphere = null;
            DropBlocked = false;
            _bridge = null;
            if (prop == null)
                return;

            Physics.IgnoreCollision(_playerCollider, prop, false);
            if (_body.TryGetComponent(out SnapOnDrop snap))
                snap.Apply(_body, prop);
            _body.isKinematic = false;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            AudioDirector.Play(Sfx.Drop, _body.position);
        }

        private void FixedUpdate()
        {
            if (!IsHolding)
                return;

            // The throwable rides low and to the side, otherwise it hides its own trajectory preview.
            Vector3 hold = HeldSphere != null ? new Vector3(0.45f, 0f, 1.2f) : new Vector3(0f, 0.2f, 1.2f);
            Quaternion facing = Facing;
            Pose target = new Pose(_player.position + facing * hold, facing * _heldRotation);
            if (_bridge != null)
                target = PortalTransformUtility.MapPose(_bridge.transform, _bridge.Destination.transform, target);

            const float skin = 0.01f;
            // Fast enough that a held object keeps up with a quick turn; the sweep stops it tunnelling.
            Vector3 step = Vector3.ClampMagnitude(target.position - _body.position, 20f * Time.fixedDeltaTime);
            int hits = Sweep(step, skin);
            float travel = step.magnitude;
            for (int i = 0; i < hits; i++)
            {
                if (IsObstruction(_sweepHits[i].collider))
                    travel = Mathf.Min(travel, Mathf.Max(0f, _sweepHits[i].distance - skin));
            }

            Vector3 next = _body.position + step.normalized * travel;
            _body.MovePosition(next);

            if (!(_held is BoxCollider box))
                return;

            Quaternion nextRotation = Quaternion.RotateTowards(_body.rotation, target.rotation, 540f * Time.fixedDeltaTime);
            int overlaps = Physics.OverlapBoxNonAlloc(next, BoxExtents(box, skin), _overlaps,
                nextRotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps; i++)
            {
                if (IsObstruction(_overlaps[i]))
                    return;
            }

            _body.MoveRotation(nextRotation);
        }

        private int Sweep(Vector3 step, float skin)
        {
            if (_held is SphereCollider ball)
            {
                Vector3 scale = ball.transform.lossyScale;
                float radius = ball.radius * Mathf.Max(scale.x, scale.y, scale.z) - skin;
                return Physics.SphereCastNonAlloc(_body.position, radius, step.normalized, _sweepHits,
                    step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }

            var box = (BoxCollider)_held;
            return Physics.BoxCastNonAlloc(_body.position, BoxExtents(box, skin), step.normalized, _sweepHits,
                _body.rotation, step.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        internal static Vector3 BoxExtents(BoxCollider box, float skin)
        {
            return Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f - Vector3.one * skin;
        }

        private bool IsObstruction(Collider other) => other != _held && other != _playerCollider;

        /// <summary>The bridge is the portal on the player's side that separates the player from the held object.</summary>
        private void OnTransferred(PortalTraveller traveller, PortalTraversal source, PortalTraversal destination)
        {
            if (traveller == _playerTraveller)
            {
                _playerRoom = destination;
                if (!IsHolding)
                    return;

                if (_bridge == null)
                    _bridge = destination;
                else if (source == _bridge)
                    _bridge = null;
                else
                    Drop();
            }
            else if (IsHolding && traveller == _heldTraveller)
            {
                if (_bridge == null)
                    _bridge = source;
                else if (source == _bridge.Destination)
                    _bridge = null;
                else
                    Drop();
            }
        }
    }
}
