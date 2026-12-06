using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>A glass cube holding one vertical mirror on its diagonal, through the centre.</summary>
    public sealed class BeamReflector : MonoBehaviour
    {
        internal static readonly Vector3 LocalNormal = new Vector3(-1f, 0f, 1f).normalized;

        [SerializeField] private float mirrorRadius = 0.5f;

        internal bool TryReflect(Ray ray, out Vector3 point, out Vector3 direction)
        {
            return Reflect(ray, transform.position, transform.rotation * LocalNormal, mirrorRadius, out point, out direction);
        }

        internal static bool Reflect(Ray ray, Vector3 center, Vector3 normal, float radius,
            out Vector3 point, out Vector3 direction)
        {
            point = default;
            direction = default;
            float facing = Vector3.Dot(ray.direction, normal);
            if (Mathf.Abs(facing) < 0.1f)
                return false;

            float distance = Vector3.Dot(center - ray.origin, normal) / facing;
            if (distance <= 0f)
                return false;

            point = ray.GetPoint(distance);
            direction = Vector3.Reflect(ray.direction, normal).normalized;
            return (point - center).sqrMagnitude <= radius * radius;
        }
    }
}
