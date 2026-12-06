using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>Squares a released prop to a floor grid and heading, so beam optics can be set by hand.</summary>
    public sealed class SnapOnDrop : MonoBehaviour
    {
        [SerializeField] private float grid = 0.5f;
        [SerializeField] private float angle = 45f;

        internal Pose Snap(Pose pose)
        {
            Vector3 position = pose.position;
            position.x = Mathf.Round(position.x / grid) * grid;
            position.z = Mathf.Round(position.z / grid) * grid;
            float yaw = Mathf.Round(pose.rotation.eulerAngles.y / angle) * angle;
            return new Pose(position, Quaternion.Euler(0f, yaw, 0f));
        }

        internal void Apply(Rigidbody body, Collider self)
        {
            Pose snapped = Snap(new Pose(body.position, body.rotation));
            body.rotation = snapped.rotation;
            if (self is BoxCollider box)
            {
                // Only move onto the grid point if nothing solid is already there.
                foreach (Collider other in Physics.OverlapBox(snapped.position, ClosetCubeCarry.BoxExtents(box, 0.02f),
                             snapped.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
                {
                    if (other != self)
                    {
                        body.transform.rotation = snapped.rotation;
                        return;
                    }
                }
            }

            body.position = snapped.position;
            body.transform.SetPositionAndRotation(snapped.position, snapped.rotation);
        }
    }
}
