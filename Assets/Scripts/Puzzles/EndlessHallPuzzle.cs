using ImpossibleSpaces.Player;
using ImpossibleSpaces.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>Finale: a hall that loops, a doorway that turns gravity over, and two plates that must both hold weight.</summary>
    public sealed class EndlessHallPuzzle : MonoBehaviour
    {
        [SerializeField] private ClosetCubeCarry carry;
        [SerializeField] private PressurePlate[] plates;
        [SerializeField] private Collider[] cubes;
        [SerializeField] private BoxCollider door;
        [SerializeField] private InputActionAsset inputActions;

        private PuzzleExit _exit;
        private InputAction _reset;
        private bool _completed;

        public bool DoorOpen => _exit.IsOpen;
        public bool IsSolved => _exit.IsSolved;
        public int PressedPlates { get; private set; }

        private void Awake()
        {
            _exit = new PuzzleExit(door, carry.GetComponent<CapsuleCollider>());
            _reset = inputActions.FindAction("Player/ResetPuzzle", true);
        }

        private void OnEnable() => _reset.Enable();
        private void OnDisable() => _reset.Disable();

        private void FixedUpdate()
        {
            int pressed = 0;
            foreach (PressurePlate plate in plates)
            {
                if (plate.Evaluate(carry))
                    pressed++;
            }

            PressedPlates = pressed;
            _exit.SetPower(pressed == plates.Length, cubes);
            _exit.Tick(Time.fixedDeltaTime);
        }

        private void Update()
        {
            if (_reset.WasPressedThisFrame() && !GameMenu.IsPaused)
            {
                // After the finale, R starts the run over.
                if (_completed)
                    GameMenu.Load(Chambers.Order[0]);
                else
                    _exit.Reload(gameObject.scene);
                return;
            }

            if (_completed)
                return;

            string objective = DoorOpen ? "Both plates hold. Leave the hall."
                : $"The exit needs weight below and above.   {PressedPlates} / {plates.Length}";
            string hint = carry.IsHolding
                ? carry.DropBlocked ? "Step back to release it." : "[E] Drop     [Q / F] Rotate"
                : carry.CanPickUp ? "[E] Pick up cube" : "";

            Hud hud = Hud.Current;
            hud.Show("04  THE ENDLESS HALL", objective, hint);
            hud.Reticle(carry.CanPickUp);
        }

        private void OnTriggerEnter(Collider other)
        {
            _exit.Enter(other, gameObject.scene);
            if (!IsSolved || _completed)
                return;

            _completed = true;
            var player = carry.GetComponent<FirstPersonController>();
            player.enabled = false;
            player.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
            Hud.Current.ShowCompletion();
        }
    }
}
