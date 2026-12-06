using ImpossibleSpaces.Audio;
using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>Pressed while any listed prop rests on it. A held prop does not count.</summary>
    public sealed class PressurePlate : MonoBehaviour
    {
        [SerializeField] private BoxCollider sensor;
        [SerializeField] private MeshRenderer display;
        [SerializeField] private Material idleMaterial;
        [SerializeField] private Material activeMaterial;
        [SerializeField] private Collider[] props;

        internal bool IsPressed { get; private set; }

        internal bool Evaluate(ClosetCubeCarry carry)
        {
            bool pressed = false;
            foreach (Collider prop in props)
                pressed |= prop != carry.Held && PuzzleExit.Overlaps(sensor, sensor.transform.position, prop);

            if (pressed != IsPressed)
            {
                IsPressed = pressed;
                display.sharedMaterial = pressed ? activeMaterial : idleMaterial;
                if (pressed)
                    AudioDirector.Play(Sfx.Plate, transform.position);
            }

            return pressed;
        }
    }
}
