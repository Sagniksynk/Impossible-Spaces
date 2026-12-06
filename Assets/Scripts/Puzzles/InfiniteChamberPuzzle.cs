using ImpossibleSpaces.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>The emitter is fixed. A reflector carried out of the relay hall has to turn the beam into the portal chain.</summary>
    [DefaultExecutionOrder(175)]
    public sealed class InfiniteChamberPuzzle : MonoBehaviour
    {
        [SerializeField] private ClosetCubeCarry carry;
        [SerializeField] private Collider reflector;
        [SerializeField] private BeamEmitter emitter;
        [SerializeField] private BeamReceiver receiver;
        [SerializeField] private BoxCollider door;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Transform solution;

        private PuzzleExit _exit;
        private InputAction _reset;

        public bool DoorOpen => _exit.IsOpen;
        public bool IsSolved => _exit.IsSolved;

        /// <summary>A known-good reflector pose, used by the tests and the render benchmark.</summary>
        internal Transform Solution => solution;
        internal Collider Reflector => reflector;

        private void Awake()
        {
            _exit = new PuzzleExit(door, carry.GetComponent<CapsuleCollider>());
            _reset = inputActions.FindAction("Player/ResetPuzzle", true);
        }

        private void OnEnable() => _reset.Enable();
        private void OnDisable() => _reset.Disable();

        private void Update()
        {
            if (_reset.WasPressedThisFrame() && !GameMenu.IsPaused)
                _exit.Reload(gameObject.scene);
        }

        private void FixedUpdate() => _exit.Tick(Time.fixedDeltaTime);

        private void LateUpdate()
        {
            _exit.SetPower(receiver.IsLit, reflector);

            string objective = IsSolved ? "Chamber complete"
                : DoorOpen ? "Receiver locked. Follow the light."
                : emitter.ReflectionCount == 0 ? "The light is going nowhere. Something in the hall can turn it."
                : emitter.LastHopCount < 2 ? "Send the light through both doorways."
                : "It reaches the far room. Find the receiver's line.";
            string hint = IsSolved ? ""
                : carry.IsHolding
                    ? carry.DropBlocked ? "Step back to release it." : "[E] Place     [Q / F] Rotate"
                    : carry.CanPickUp ? "[E] Pick up prism" : "";

            Hud hud = Hud.Current;
            hud.Show("03  THE INFINITE CHAMBER", objective, hint);
            hud.Reticle(carry.CanPickUp);
        }

        private void OnTriggerEnter(Collider other) => _exit.Enter(other, gameObject.scene);
    }
}
