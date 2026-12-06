using ImpossibleSpaces.Audio;
using ImpossibleSpaces.Core;
using ImpossibleSpaces.Portals;
using ImpossibleSpaces.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ImpossibleSpaces.Player
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class FirstPersonController : MonoBehaviour
    {
        private const float StrideLength = 2.1f;
        private const float BobHeight = 0.025f;
        private const float BlurIntensity = 0.22f;

        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float acceleration = 45f;
        [SerializeField] private float gravity = 20f;
        [SerializeField] private float maxFallSpeed = 30f;
        [SerializeField] private float maxPitch = 85f;
        [SerializeField] private LayerMask groundMask = ~0;

        public bool IsGrounded { get; private set; }
        /// <summary>Walking and falling pause while gravity rolls the body; looking around stays live.</summary>
        internal bool Suspended { get; set; }
        internal float Shake { get; set; }

        private Rigidbody _rb;
        private CapsuleCollider _capsule;
        private Camera _camera;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private readonly Collider[] _groundHits = new Collider[8];
        private Vector3 _pivotHome;
        private float _pitch;
        private float _yaw;
        private Transform _suit;
        private MotionBlur _blur;
        private int _blurHold;
        private float _stride;
        private float _bob;

        /// <summary>
        /// Where the player is facing. The rigidbody only carries the room's "up" and portal turns; mouse yaw
        /// lives on the camera so it updates every rendered frame, not at the physics rate.
        /// </summary>
        internal Quaternion Heading => _rb.rotation * Quaternion.Euler(0f, _yaw, 0f);

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _suit = transform.Find("Dressing");
            _capsule = GetComponent<CapsuleCollider>();

            // Portal traversal sets the Rigidbody's up axis for each room.
            _rb.useGravity = false;
            _rb.constraints = RigidbodyConstraints.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            if (cameraPivot != null)
            {
                _pivotHome = cameraPivot.localPosition;
                _camera = cameraPivot.GetComponentInChildren<Camera>();
            }

            if (inputActions != null)
            {
                _moveAction = inputActions.FindAction("Player/Move");
                _lookAction = inputActions.FindAction("Player/Look");
            }
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _lookAction?.Enable();
            GameSettings.Changed += ApplySettings;
            if (TryGetComponent(out PortalTraveller traveller))
                traveller.Transferred += OnTransferred;
            ApplySettings();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _lookAction?.Disable();
            GameSettings.Changed -= ApplySettings;
            if (TryGetComponent(out PortalTraveller traveller))
                traveller.Transferred -= OnTransferred;
            SetCursorLocked(false);
        }

        private void Start()
        {
            SetCursorLocked(true);
            foreach (Volume volume in FindObjectsByType<Volume>(FindObjectsInactive.Exclude))
            {
                // volume.profile is a runtime copy, so the shared asset is never edited by play.
                if (volume.isGlobal && volume.profile.TryGet(out _blur))
                    break;
            }
            ApplySettings();
        }

        // A teleport would smear the whole frame, so blur sits out until the new view has history.
        private void OnTransferred(PortalTraversal source, PortalTraversal destination)
        {
            _blurHold = 4;
            if (_camera != null)
                _camera.GetUniversalAdditionalCameraData().resetHistory = true;
            ApplyBlur();
        }

        private void ApplyBlur()
        {
            if (_blur != null)
                _blur.intensity.Override(GameSettings.MotionBlur && _blurHold == 0 ? BlurIntensity : 0f);
        }

        private void LateUpdate()
        {
            if (_blurHold > 0 && --_blurHold == 0)
                ApplyBlur();
        }

        private void ApplySettings()
        {
            if (_camera != null)
                _camera.fieldOfView = GameSettings.FieldOfView;
            ApplyBlur();
        }

        private void Update()
        {
            // Escape belongs to the pause menu; a click only recaptures a lost cursor.
            if (!GameMenu.IsPaused && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                && Cursor.lockState != CursorLockMode.Locked)
                SetCursorLocked(true);

            UpdateHeadBob();

            if (Cursor.lockState != CursorLockMode.Locked || _lookAction == null || GameMenu.IsPaused)
                return;

            Look(_lookAction.ReadValue<Vector2>() * GameSettings.Sensitivity);
        }

        internal void Look(Vector2 degrees)
        {
            _yaw = Mathf.Repeat(_yaw + degrees.x, 360f);
            _pitch = Mathf.Clamp(_pitch - degrees.y, -maxPitch, maxPitch);
            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
            if (_suit != null)
                _suit.localRotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        private void UpdateHeadBob()
        {
            Vector3 up = _rb.rotation * Vector3.up;
            float speed = IsGrounded ? Vector3.ProjectOnPlane(_rb.linearVelocity, up).magnitude : 0f;
            float previous = _stride;
            if (speed > 0.5f)
                _stride += speed * Time.deltaTime / StrideLength;

            // One footfall at the bottom of each stride.
            if (Mathf.FloorToInt(_stride) != Mathf.FloorToInt(previous))
                AudioDirector.Play(Sfx.Footstep, transform.position - up, 0.4f);

            if (cameraPivot == null)
                return;

            float target = GameSettings.HeadBob && speed > 0.5f ? Mathf.Sin(_stride * Mathf.PI * 2f) * BobHeight : 0f;
            _bob = Mathf.MoveTowards(_bob, target, Time.deltaTime * 0.6f);
            cameraPivot.localPosition = _pivotHome + Vector3.up * _bob + Random.insideUnitSphere * Shake;
        }

        private void FixedUpdate()
        {
            if (Suspended)
                return;

            Quaternion rotation = _rb.rotation;
            Vector3 up = rotation * Vector3.up;
            IsGrounded = CheckGrounded(up);

            Vector3 vel = _rb.linearVelocity;
            float verticalSpeed = Vector3.Dot(vel, up);
            Vector3 lateralVel = vel - up * verticalSpeed;

            Vector2 move = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
            Vector3 wishDir = Heading * new Vector3(move.x, 0f, move.y);
            if (wishDir.sqrMagnitude > 1f)
                wishDir.Normalize();

            if (IsGrounded)
                lateralVel = Vector3.MoveTowards(lateralVel, wishDir * moveSpeed, acceleration * Time.fixedDeltaTime);

            if (IsGrounded && verticalSpeed < 0f)
                verticalSpeed = -0.5f;
            else
                verticalSpeed = Mathf.Max(verticalSpeed - gravity * Time.fixedDeltaTime, -maxFallSpeed);

            _rb.linearVelocity = lateralVel + up * verticalSpeed;
        }

        private bool CheckGrounded(Vector3 up)
        {
            Vector3 center = _rb.position + _rb.rotation * Vector3.Scale(_capsule.center, transform.lossyScale);
            float halfHeight = _capsule.height * 0.5f;
            float probeRadius = Mathf.Max(0.05f, _capsule.radius * 0.9f);
            Vector3 probePos = center - up * (halfHeight - probeRadius + 0.06f);

            int count = Physics.OverlapSphereNonAlloc(
                probePos,
                probeRadius,
                _groundHits,
                groundMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = _groundHits[i];
                if (hit != null && hit != _capsule && !hit.isTrigger)
                    return true;
            }

            return false;
        }

        internal static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
