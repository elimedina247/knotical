using UnityEngine;

namespace Knotical
{
    public static class SailAero
    {
        public static float Bearing(Vector3 local)
        {
            return Mathf.Atan2(-local.x, -local.z) * Mathf.Rad2Deg;
        }

        public static Vector3 Direction(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(r), 0f, -Mathf.Cos(r));
        }

        public static float Incidence(float chordAngle, float windBearing)
        {
            float a = Mathf.Abs(Mathf.DeltaAngle(chordAngle, windBearing));
            return a > 90f ? 180f - a : a;
        }

        public static float Coefficient(float incidenceDeg, float liftSlope)
        {
            return Mathf.Min(liftSlope * Mathf.Sin(incidenceDeg * Mathf.Deg2Rad), 1f);
        }

        public static float Fill(float incidenceDeg, float luffStart, float luffEnd)
        {
            return Ocean.SmoothStep01(luffStart, Mathf.Max(luffEnd, luffStart + 0.01f), incidenceDeg);
        }

        public static float BoomTarget(float windBearing, float current, float limit, float gybeMargin)
        {
            float wanted = windBearing;
            bool nearDeadAstern = Mathf.Abs(windBearing) > 180f - gybeMargin;
            if (nearDeadAstern && current != 0f) wanted = Mathf.Sign(current) * Mathf.Abs(windBearing);
            return Mathf.Clamp(wanted, -limit, limit);
        }
    }
}
