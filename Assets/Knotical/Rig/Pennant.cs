using UnityEngine;

namespace Knotical
{
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Pennant : MonoBehaviour
    {
        public Mast Mast;
        [Min(0.2f)] public float Length = 1.8f;
        [Min(0.05f)] public float Hoist = 0.4f;
        [Min(0.1f)] public float ReferenceWind = 9f;
        [Range(0f, 0.5f)] public float WaveSize = 0.12f;
        [Range(0f, 30f)] public float WaveSpeed = 11f;
        [Range(1f, 20f)] public float TurnRate = 6f;
        [Range(3, 24)] public int Segments = 10;

        private Rigidbody body;
        private Mesh mesh;
        private Vector3[] vertices;
        private Vector3 stream = Vector3.back;
        private float pressure;

        private void Awake()
        {
            body = GetComponentInParent<Rigidbody>();
            if (Mast == null) Mast = GetComponentInParent<Mast>();
            mesh = new Mesh { name = "Pennant" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            Build();
        }

        private void LateUpdate()
        {
            if (Mast != null) transform.localPosition = Mast.PointAt(Mast.Height);

            Vector2 breeze = Wind.Velocity;
            var apparent = new Vector3(breeze.x, 0f, breeze.y);
            if (body != null) apparent -= body.GetPointVelocity(transform.position);
            Vector3 local = transform.InverseTransformDirection(apparent);

            float speed = local.magnitude;
            float blend = 1f - Mathf.Exp(-TurnRate * Time.deltaTime);
            pressure = Mathf.Lerp(pressure, Mathf.Clamp01(speed / ReferenceWind), blend);
            if (speed > 0.05f) stream = Vector3.Slerp(stream, local / speed, blend).normalized;

            Vector3 down = transform.InverseTransformDirection(Vector3.down);
            Vector3 across = Vector3.Cross(Vector3.up, stream);
            if (across.sqrMagnitude < 0.0001f) across = Vector3.right;
            across.Normalize();

            int cols = Segments + 1;
            int count = cols * 2;
            float t = Time.time * WaveSpeed * Mathf.Lerp(0.4f, 1.2f, pressure);
            for (int i = 0; i < cols; i++)
            {
                float s = (float)i / Segments;
                float droop = (1f - pressure) * s * s * Length * 0.8f;
                float wave = WaveSize * s * Mathf.Lerp(0.3f, 1f, pressure) * Mathf.Sin(s * 7f - t);
                Vector3 spine = stream * (s * Length * Mathf.Lerp(0.5f, 1f, pressure)) + down * droop + across * wave;
                float half = Hoist * 0.5f * (1f - s);
                Vector3 top = spine + Vector3.up * half;
                Vector3 bottom = spine - Vector3.up * half;
                vertices[i * 2] = top;
                vertices[i * 2 + 1] = bottom;
                vertices[count + i * 2] = top;
                vertices[count + i * 2 + 1] = bottom;
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void Build()
        {
            int cols = Segments + 1;
            int count = cols * 2;
            vertices = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var triangles = new int[Segments * 12];

            int t = 0;
            for (int i = 0; i < Segments; i++)
            {
                int a = i * 2;
                int b = a + 1;
                int c = a + 2;
                int d = a + 3;
                triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                triangles[t++] = count + a; triangles[t++] = count + b; triangles[t++] = count + c;
                triangles[t++] = count + b; triangles[t++] = count + d; triangles[t++] = count + c;
            }

            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;

            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
        }
    }
}
