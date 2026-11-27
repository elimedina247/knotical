using UnityEngine;

namespace Knotical
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(LineRenderer))]
    public class RopeLine : MonoBehaviour
    {
        public Transform From;
        public Transform To;
        [Range(0f, 1f)] public float Slack = 0.1f;
        [Range(0f, 1f)] public float SagScale = 0.35f;
        [Range(0f, 0.5f)] public float Sway = 0.08f;
        [Range(2, 32)] public int Points = 12;
        [Range(1f, 30f)] public float Settle = 8f;

        private LineRenderer line;
        private float shownSlack;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            shownSlack = Slack;
        }

        private void LateUpdate()
        {
            if (From == null || To == null) return;

            shownSlack = Mathf.Lerp(shownSlack, Slack, 1f - Mathf.Exp(-Settle * Time.deltaTime));

            Vector3 a = From.position;
            Vector3 b = To.position;
            float length = Vector3.Distance(a, b);
            float sag = shownSlack * SagScale * length;

            Vector2 breeze = Wind.Velocity;
            Vector3 push = new Vector3(breeze.x, 0f, breeze.y) * (Sway * shownSlack * 0.1f);
            float wobble = Mathf.Sin(Time.time * 2.3f + length);

            if (line.positionCount != Points) line.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float t = (float)i / (Points - 1);
                float arc = 4f * t * (1f - t);
                Vector3 p = Vector3.Lerp(a, b, t);
                p += Vector3.down * (sag * arc);
                p += push * (arc * (1f + 0.3f * wobble));
                line.SetPosition(i, p);
            }
        }
    }
}
