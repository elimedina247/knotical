using UnityEngine;

namespace Knotical
{
    public class SquareSail : RigSail
    {
        public Transform Yard;
        public RopeLine BraceLeft;
        public RopeLine BraceRight;
        [Min(0.5f)] public float Width = 6.5f;
        [Min(0.5f)] public float Drop = 5.5f;
        [Min(0f)] public float YardHeight = 8.5f;
        [Range(0f, 0.3f)] public float FootTaper = 0.08f;
        [Range(10f, 80f)] public float MaxBrace = 55f;
        [Range(-1f, 1f)] public float Brace;
        [Range(0.05f, 2f)] public float BraceRate = 0.5f;
        [Range(1f, 90f)] public float TurnSpeed = 30f;
        [Range(0f, 0.8f)] public float FootLag = 0.3f;
        [Range(0f, 0.4f)] public float Camber = 0.2f;
        [Range(0f, 1f)] public float AbackBelly = 0.35f;
        [Range(0f, 10f)] public float LuffShake = 1.5f;

        public float Angle { get; private set; }
        public bool Aback => Side < 0f && Fill > 0.2f;

        public override float ChordAngle => Angle + 90f;

        protected override Vector3 Effort => new Vector3(0f, YardHeight - Drop * Deployment * 0.5f, 0f);

        private float shownAngle;

        public void Haul(float amount)
        {
            Brace = Mathf.Clamp(Brace + amount * BraceRate, -1f, 1f);
        }

        protected override void Swing(float dt)
        {
            Angle = Mathf.MoveTowards(Angle, Brace * MaxBrace, TurnSpeed * dt);

            float shake = (1f - Fill) * Pressure * Deployment * LuffShake;
            shownAngle = Angle + shake * Mathf.Sin(Time.time * FlutterSpeed * 0.6f);

            if (Yard != null)
            {
                Yard.localPosition = MastPoint(YardHeight);
                Yard.localRotation = Quaternion.AngleAxis(shownAngle, Vector3.up);
            }

            float strain = Mathf.Abs(Angle) / Mathf.Max(MaxBrace, 0.01f);
            if (BraceLeft != null) BraceLeft.Slack = Mathf.Lerp(0.06f, 0.2f, Angle < 0f ? strain : 0f);
            if (BraceRight != null) BraceRight.Slack = Mathf.Lerp(0.06f, 0.2f, Angle > 0f ? strain : 0f);
        }

        protected override Vector3 ClothPoint(float u, float v)
        {
            float height = YardHeight - v * Drop * Deployment;
            float angle = shownAngle * (1f - FootLag * v);

            Vector3 along = SailAero.Direction(angle + 90f);
            Vector3 forward = SailAero.Direction(angle + 180f);

            float span = Width * (1f - FootTaper * v);
            float x = (u - 0.5f) * span;

            float curve = Mathf.Cos(Mathf.PI * (u - 0.5f));
            float fullness = Mathf.Lerp(0.25f, 1f, Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f)));
            float depth = Belly >= 0f ? Belly : Belly * AbackBelly;
            float belly = depth * Camber * Width * curve * fullness * Deployment;
            float ripple = Ripple(v * Drop, u, v) * Width * 0.5f;

            return MastPoint(height) + along * x + forward * (belly + ripple);
        }
    }
}
