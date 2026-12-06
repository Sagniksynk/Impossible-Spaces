using System.Collections.Generic;
using ImpossibleSpaces.Portals;
using UnityEngine;

namespace ImpossibleSpaces.Puzzles
{
    /// <summary>Integrates a throw the way PhysX will, bending it through portals and per-room gravity.</summary>
    internal static class TrajectoryPredictor
    {
        private const float Gravity = 9.81f;

        /// <summary>Fills one point list per leg (a new leg starts at every portal) and returns the legs used.</summary>
        internal static int Predict(Vector3 position, Vector3 velocity, Transform room, PortalTraversal[] portals,
            float radius, float step, int maxSteps, List<Vector3>[] legs)
        {
            int leg = 0;
            legs[0].Clear();
            legs[0].Add(position);
            for (int i = 0; i < maxSteps; i++)
            {
                velocity += -room.up * (Gravity * step);
                Vector3 delta = velocity * step;
                float length = delta.magnitude;
                if (length < 1e-5f)
                    break;

                var ray = new Ray(position, delta / length);
                PortalTraversal entry = null;
                float distance = length;
                foreach (PortalTraversal portal in portals)
                {
                    if (portal.Destination != null && portal.TryIntersectRay(ray, out float aperture) && aperture <= distance)
                    {
                        distance = aperture;
                        entry = portal;
                    }
                }

                if (Physics.SphereCast(ray, radius, out RaycastHit hit, distance, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                {
                    legs[leg].Add(ray.GetPoint(hit.distance));
                    break;
                }

                if (entry == null)
                {
                    position += delta;
                    legs[leg].Add(position);
                    continue;
                }

                legs[leg].Add(ray.GetPoint(distance));
                if (leg + 1 >= legs.Length)
                    break;

                Transform source = entry.transform;
                Transform destination = entry.Destination.transform;
                Vector3 exit = PortalTransformUtility.MapPose(source, destination,
                    new Pose(ray.GetPoint(distance), Quaternion.identity)).position;
                position = PortalTransformUtility.MapPose(source, destination,
                    new Pose(position + delta, Quaternion.identity)).position;
                velocity = PortalTransformUtility.GetRotationDelta(source, destination) * velocity;
                room = entry.Destination.Room;
                legs[++leg].Clear();
                legs[leg].Add(exit);
                legs[leg].Add(position);
            }

            return leg + 1;
        }
    }
}
