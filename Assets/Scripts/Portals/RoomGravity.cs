using UnityEngine;

namespace ImpossibleSpaces.Portals
{
    /// <summary>"Up" for whatever arrives at this doorway. Without it a body keeps the up it brought.</summary>
    public sealed class RoomGravity : MonoBehaviour
    {
        [SerializeField] private Vector3 up = Vector3.up;

        internal Vector3 Up
        {
            get => up.normalized;
            set => up = value;
        }
    }
}
