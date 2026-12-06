using ImpossibleSpaces.Audio;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ImpossibleSpaces.Puzzles
{
    internal sealed class PuzzleExit
    {
        private const float Lift = 2.5f;
        private const float DoorSpeed = 4f;

        private readonly BoxCollider _door;
        private readonly CapsuleCollider _player;
        private readonly Vector3 _closedPosition;
        private bool _reloading;

        internal bool IsOpen { get; private set; }
        internal bool IsSolved { get; private set; }

        internal PuzzleExit(BoxCollider door, CapsuleCollider player)
        {
            _door = door;
            _player = player;
            _closedPosition = door.transform.position;
        }

        internal void SetPower(bool powered, params Collider[] occupants)
        {
            if (powered == IsOpen || (!powered && Occupied(occupants)))
                return;

            IsOpen = powered;
            AudioDirector.Play(Sfx.Door, _closedPosition);
        }

        /// <summary>Slides the door. The raised collider stays queryable so the closed pose can be tested for occupancy.</summary>
        internal void Tick(float deltaTime)
        {
            Vector3 target = _closedPosition + (IsOpen ? Lift * _door.transform.up : Vector3.zero);
            _door.transform.position = Vector3.MoveTowards(_door.transform.position, target, DoorSpeed * deltaTime);
        }

        private bool Occupied(Collider[] occupants)
        {
            if (Overlaps(_door, _closedPosition, _player))
                return true;

            foreach (Collider occupant in occupants)
            {
                if (occupant != null && Overlaps(_door, _closedPosition, occupant))
                    return true;
            }

            return false;
        }

        internal void Enter(Collider other, Scene scene)
        {
            if (!IsOpen || other != _player || IsSolved || _reloading)
                return;

            IsSolved = true;
            string next = Chambers.Next(scene.name);
            if (next != null)
                Load(next);
        }

        internal void Reload(Scene scene) => Load(scene.name);

        private void Load(string name)
        {
            if (_reloading)
                return;

            _reloading = true;
            SceneManager.LoadScene(name);
        }

        internal static bool Overlaps(Collider volume, Vector3 position, Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            return Physics.ComputePenetration(volume, position, volume.transform.rotation,
                other, body.position, body.rotation, out _, out _);
        }
    }

    /// <summary>The order of play. The last chamber has no next scene and shows the completion screen.</summary>
    internal static class Chambers
    {
        internal const string Title = "TitleScreen";

        internal static readonly string[] Order = { "TheCloset", "TheTurningHouse", "TheInfiniteChamber", "TheEndlessHall" };

        internal static string Next(string current)
        {
            int index = System.Array.IndexOf(Order, current);
            return index >= 0 && index + 1 < Order.Length ? Order[index + 1] : null;
        }
    }
}
