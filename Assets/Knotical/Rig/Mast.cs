using UnityEngine;

namespace Knotical
{
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Mast : MonoBehaviour
    {
        [Min(1f)] public float Height = 10f;
        [Range(0.02f, 0.6f)] public float BaseRadius = 0.18f;
        [Range(0.02f, 0.6f)] public float TopRadius = 0.09f;
        [Range(0f, 0.3f)] public float Flex = 0.07f;
        [Range(0f, 2f)] public float MaxBend = 0.6f;
        [Range(0.5f, 20f)] public float Stiffness = 7f;
        [Range(0f, 2f)] public float Damping = 0.35f;
        [Range(3, 16)] public int Sides = 8;
        [Range(2, 24)] public int Segments = 10;

        public Vector3 Bend { get; private set; }

        private RigSail[] sails;
        private Mesh mesh;
        private Vector3[] vertices;
        private Vector3 bendVelocity;

        private void Awake()
        {
            sails = GetComponentsInChildren<RigSail>();
            mesh = new Mesh { name = "Mast" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            Build();
        }

        public Vector3 Offset(float height)
        {
            float t = Mathf.Clamp01(height / Height);
            return Bend * (t * t);
        }

        public Vector3 PointAt(float height)
        {
            return new Vector3(0f, height, 0f) + Offset(height);
        }

        private void LateUpdate()
        {
            Vector3 load = Vector3.zero;
            for (int i = 0; i < sails.Length; i++) load += sails[i].LocalPush;
            Vector3 target = Vector3.ClampMagnitude(load * Flex, MaxBend);

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Vector3 accel = (target - Bend) * (Stiffness * Stiffness) - bendVelocity * (2f * Damping * Stiffness);
            bendVelocity += accel * dt;
            Bend += bendVelocity * dt;
            Bend = Vector3.ClampMagnitude(Bend, MaxBend * 1.5f);

            Shape();
        }

        private void Build()
        {
            int ring = Sides + 1;
            int rings = Segments + 1;
            vertices = new Vector3[ring * rings];
            var colors = new Color[vertices.Length];
            var triangles = new int[Sides * Segments * 6];

            int t = 0;
            for (int i = 0; i < Segments; i++)
            {
                for (int j = 0; j < Sides; j++)
                {
                    int lowLeft = i * ring + j;
                    int lowRight = lowLeft + 1;
                    int upLeft = lowLeft + ring;
                    int upRight = upLeft + 1;
                    triangles[t++] = lowLeft; triangles[t++] = upLeft; triangles[t++] = upRight;
                    triangles[t++] = lowLeft; triangles[t++] = upRight; triangles[t++] = lowRight;
                }
            }

            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;

            Fill();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void Shape()
        {
            Fill();
            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        private void Fill()
        {
            int ring = Sides + 1;
            for (int i = 0; i <= Segments; i++)
            {
                float v = (float)i / Segments;
                float y = v * Height;
                float radius = Mathf.Lerp(BaseRadius, TopRadius, v);
                Vector3 centre = PointAt(y);
                for (int j = 0; j <= Sides; j++)
                {
                    float a = 2f * Mathf.PI * j / Sides;
                    vertices[i * ring + j] = centre + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                }
            }
        }
    }
}
