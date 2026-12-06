using ImpossibleSpaces.Audio;
using ImpossibleSpaces.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>One plate, one prop, one door: The Closet and The Turning House.</summary>
    public sealed class ClosetPuzzle : MonoBehaviour
    {
        [SerializeField] private ClosetCubeCarry carry;
        [SerializeField] private Collider cube;
        [SerializeField] private TurningSphere requiredThrow;
        [SerializeField] private BoxCollider plateSensor;
        [SerializeField] private MeshRenderer plateDisplay;
        [SerializeField] private Material idlePlate;
        [SerializeField] private Material activePlate;
        [SerializeField] private BoxCollider door;
        [SerializeField] private InputActionAsset inputActions;

        private PuzzleExit _exit;
        private InputAction _reset;
        private bool _pressed;
        // The prop is on the plate but did not get there the required way.
        private bool _rejected;

        public bool IsSolved => _exit.IsSolved;
        public bool PlatePressed => _pressed;
        public bool DoorOpen => _exit.IsOpen;

        private void Awake()
        {
            _exit = new PuzzleExit(door, carry.GetComponent<CapsuleCollider>());
            _reset = inputActions.FindAction("Player/ResetPuzzle", true);
        }

        private void OnEnable() => _reset.Enable();
        private void OnDisable() => _reset.Disable();

        private void FixedUpdate()
        {
            bool resting = carry.Held != cube && PuzzleExit.Overlaps(plateSensor, plateSensor.transform.position, cube);
            bool pressed = resting && (requiredThrow == null || requiredThrow.CompletedRoute);
            _rejected = resting && !pressed;
            if (pressed != _pressed)
            {
                _pressed = pressed;
                plateDisplay.sharedMaterial = pressed ? activePlate : idlePlate;
                if (pressed)
                    AudioDirector.Play(Sfx.Plate, plateSensor.transform.position);
            }

            _exit.SetPower(pressed, cube);
            _exit.Tick(Time.fixedDeltaTime);
        }

        private void OnTriggerEnter(Collider other) => _exit.Enter(other, gameObject.scene);

        private void Update()
        {
            if (_reset.WasPressedThisFrame() && !GameMenu.IsPaused)
            {
                _exit.Reload(gameObject.scene);
                return;
            }

            bool throwChamber = requiredThrow != null;
            string title = throwChamber ? "02  THE TURNING HOUSE" : "01  THE CLOSET";
            string prop = throwChamber ? "sphere" : "cube";
            string objective = IsSolved ? "Chamber complete"
                : DoorOpen ? "The exit is open."
                : _rejected ? "Not counted. Throw it from the first room, through both doorways."
                : throwChamber ? "The plate only accepts a sphere that flew there."
                : carry.IsHolding ? "Something this size should not fit. Take it outside."
                : "The door needs weight. The closet is bigger than it looks.";
            string hint = IsSolved ? ""
                : carry.IsHolding
                    ? carry.DropBlocked ? "Step back to release it."
                    : throwChamber ? "[G] Throw     [E] Drop" : "[E] Drop     [Q / F] Rotate"
                    : carry.CanPickUp ? "[E] Pick up " + prop : "";

            Hud hud = Hud.Current;
            hud.Show(title, objective, hint);
            hud.Reticle(carry.CanPickUp);
        }
    }
}
