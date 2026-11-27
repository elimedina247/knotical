using UnityEngine;

namespace Knotical
{
    public class BoomSail : RigSail
    {
        public Transform Boom;
        public RopeLine SheetLine;
        [Min(0.5f)] public float Foot = 4.5f;
        [Min(0.5f)] public float Luff = 8f;
        [Min(0f)] public float TackHeight = 1.6f;
        [Range(0f, 1f)] public float HeadWidth = 0.35f;
        [Range(0f, 30f)] public float MinAngle = 6f;
        [Range(30f, 90f)] public float MaxAngle = 85f;
        [Range(0f, 1f)] public float Sheet = 0.5f;
        [Range(0.05f, 2f)] public float SheetRate = 0.4f;
        [Range(0.5f, 20f)] public float SwingRate = 5f;
        [Range(0f, 2f)] public float SwingDamping = 0.55f;
        [Range(0f, 45f)] public float GybeMargin = 12f;
        [Range(0f, 0.4f)] public float Camber = 0.13f;
        [Range(0f, 45f)] public float Twist = 16f;
        [Range(0f, 10f)] public float LuffShake = 3f;

        public float Angle { get; private set; }
        public float SwingSpeed { get; private set; }
        public float Limit => Mathf.Lerp(MinAngle, MaxAngle, Sheet);
        public float Slack => 1f - Mathf.Clamp01(Mathf.Abs(Angle) / Mathf.Max(Limit, 0.01f));

        public override float ChordAngle => Angle;

        protected override Vector3 Effort
        {
            get
            {
                Vector3 along = SailAero.Direction(Angle) * (Foot * 0.35f);
                return new Vector3(along.x, TackHeight + Luff * Deployment * 0.4f, along.z);
            }
        }

        private float shownAngle;

        public void Haul(float amount)
        {
            Sheet = Mathf.Clamp01(Sheet + amount * SheetRate);
        }

        protected override void Swing(float dt)
        {
            float limit = Limit;
            float target = SailAero.BoomTarget(WindBearing, Angle, limit, GybeMargin);
            float rate = SwingRate * Mathf.Max(Pressure, 0.15f) * Mathf.Lerp(0.3f, 1f, Deployment);

            float accel = rate * rate * (target - Angle) - 2f * SwingDamping * rate * SwingSpeed;
            SwingSpeed += accel * dt;
            Angle += SwingSpeed * dt;

            if (Mathf.Abs(Angle) > limit)
            {
                float side = Mathf.Sign(Angle);
                Angle = side * limit;
                if (SwingSpeed * side > 0f) SwingSpeed = -SwingSpeed * 0.15f;
            }

            float shake = (1f - Fill) * Pressure * Deployment * LuffShake;
            shownAngle = Angle + shake * Mathf.Sin(Time.time * FlutterSpeed * 0.8f);

            if (Boom != null) Boom.localRotation = Quaternion.AngleAxis(shownAngle, Vector3.up);
            if (SheetLine != null) SheetLine.Slack = Mathf.Lerp(0.04f, 0.5f, Slack);
        }

        protected override Vector3 ClothPoint(float u, float v)
        {
            float height = TackHeight + v * Luff * Deployment;
            float chord = Foot * Mathf.Lerp(1f, HeadWidth / Mathf.Max(Foot, 0.01f), v);

            float toWind = Mathf.DeltaAngle(shownAngle, WindBearing);
            float twist = Mathf.Sign(toWind) * Mathf.Min(Twist * Pressure, Mathf.Abs(toWind) * 0.6f);
            float angle = shownAngle + twist * v * v;

            Vector3 along = SailAero.Direction(angle);
            Vector3 across = SailAero.Direction(angle + 90f);

            float curve = Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.8f));
            float fullness = Mathf.Lerp(0.35f, 1f, Mathf.Sin(Mathf.PI * v));
            float belly = Belly * Camber * chord * curve * fullness;
            float ripple = Ripple(u * chord, v, u) * chord;

            return MastPoint(height) + along * (u * chord) + across * (belly + ripple);
        }
    }
}
