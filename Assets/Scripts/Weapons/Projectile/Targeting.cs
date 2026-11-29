using System.Collections.Generic;
using UnityEngine;

namespace VacuumSurvivor
{
    /// Pure nearest-point selection, isolated from scene state so it is unit-testable.
    public static class Targeting
    {
        /// Estimates a short intercept for moving targets that may turn during flight.
        public static Vector2 Lead(Vector2 offset, Vector2 velocity, float speed)
        {
            float seconds = Mathf.Min(0.35f, offset.magnitude / speed);
            Vector2 estimate = offset + velocity * seconds;
            seconds = Mathf.Min(0.35f, estimate.magnitude / speed);
            return offset + velocity * seconds;
        }

        public static int Nearest(Vector2 origin, IReadOnlyList<Vector2> points)
        {
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                float sq = (points[i] - origin).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }
    }
}
