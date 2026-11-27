using UnityEngine;

namespace Knotical
{
    public abstract class RigSail : MonoBehaviour
    {
        public MeshFilter Cloth;
        [Range(0f, 8f)] public float Drive = 2.5f;
        [Min(0.1f)] public float ReferenceWind = 9f;
        [Range(1f, 6f)] public float LiftSlope = 2.6f;
        [Range(0f, 30f)] public float LuffStart = 4f;
        [Range(1f, 45f)] public float LuffEnd = 14f;
        [Range(0f, 1f)] public float HeelLever = 0.18f;
        [Range(0f, 1f)] public float Set = 1f;
        [Range(0.05f, 2f)] public float HoistRate = 0.35f;
        [Range(1f, 30f)] public float FillRate = 6f;
        [Range(0f, 0.3f)] public float Flutter = 0.07f;
        [Range(0f, 20f)] public float FlutterSpeed = 9f;
        [Range(2, 32)] public int Columns = 10;
        [Range(2, 32)] public int Rows = 12;

        public float Deployment { get; private set; }
        public float Fill { get; private set; }
        public float Pressure { get; private set; }
        public float Incidence { get; private set; }
        public float WindBearing { get; private set; } = 180f;
        public float Side { get; private set; } = 1f;
        public float Belly { get; private set; }
        public float PushAcceleration { get; private set; }
        public Vector3 LocalWind { get; private set; }
        public Vector3 LocalPush { get; private set; }

        public abstract float ChordAngle { get; }

        protected Mast mast;
        protected Rigidbody body;

        private Mesh mesh;
        private MeshRenderer clothRenderer;
        private Vector3[] vertices;
        private int builtColumns;
        private int builtRows;

        protected abstract Vector3 Effort { get; }
        protected abstract void Swing(float dt);
        protected abstract Vector3 ClothPoint(float u, float v);

        protected virtual void Awake()
        {
            mast = GetComponentInParent<Mast>();
            body = GetComponentInParent<Rigidbody>();
            Deployment = Set;
            if (Cloth != null)
            {
                clothRenderer = Cloth.GetComponent<MeshRenderer>();
                mesh = new Mesh { name = "SailCloth" };
                mesh.MarkDynamic();
                Cloth.sharedMesh = mesh;
            }
        }

        protected virtual void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Deployment = Mathf.MoveTowards(Deployment, Set, HoistRate * dt);
            Swing(dt);

            float wanted = Side * Fill * Mathf.Lerp(0.3f, 1f, Pressure);
            Belly = Mathf.Lerp(Belly, wanted, 1f - Mathf.Exp(-FillRate * dt));
        }

        protected virtual void FixedUpdate()
        {
            Vector2 breeze = Wind.Velocity;
            var apparent = new Vector3(breeze.x, 0f, breeze.y);
            Vector3 effort = Effort;
            effort.y *= HeelLever;
            Vector3 point = transform.TransformPoint(effort);
            if (body != null) apparent -= body.GetPointVelocity(point);

            Vector3 local = transform.InverseTransformDirection(apparent);
            local.y = 0f;
            LocalWind = local;

            float speed = local.magnitude;
            if (speed > 0.01f) WindBearing = SailAero.Bearing(local);
            float ratio = Mathf.Min(speed / ReferenceWind, 2f);
            Pressure = Mathf.Clamp01(ratio);

            float chord = ChordAngle;
            Incidence = SailAero.Incidence(chord, WindBearing);
            Fill = SailAero.Fill(Incidence, LuffStart, LuffEnd);

            Vector3 across = SailAero.Direction(chord + 90f);
            float through = Vector3.Dot(local, across);
            if (Mathf.Abs(through) > 0.05f * speed) Side = Mathf.Sign(through);

            PushAcceleration = Drive * Deployment * ratio * ratio * SailAero.Coefficient(Incidence, LiftSlope) * Fill;
            LocalPush = across * (Side * PushAcceleration);

            if (body == null || PushAcceleration <= 0f) return;
            body.AddForceAtPosition(transform.TransformDirection(LocalPush) * body.mass, point, ForceMode.Force);
        }

        protected virtual void LateUpdate()
        {
            if (mesh == null) return;

            bool visible = Deployment > 0.02f;
            if (clothRenderer != null) clothRenderer.enabled = visible;
            if (!visible) return;

            if (vertices == null || builtColumns != Columns || builtRows != Rows) BuildTopology();

            int cols = Columns + 1;
            int rows = Rows + 1;
            int count = cols * rows;
            for (int r = 0; r < rows; r++)
            {
                float v = (float)r / Rows;
                for (int c = 0; c < cols; c++)
                {
                    float u = (float)c / Columns;
                    Vector3 p = ClothPoint(u, v);
                    int i = r * cols + c;
                    vertices[i] = p;
                    vertices[i + count] = p;
                }
            }

            mesh.vertices = vertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        protected Vector3 MastPoint(float height)
        {
            return mast != null ? mast.PointAt(height) : new Vector3(0f, height, 0f);
        }

        protected float Ripple(float along, float v, float freedom)
        {
            float slack = 1f - Fill;
            float t = Time.time * FlutterSpeed * Mathf.Lerp(0.5f, 1.3f, Pressure);
            float flap = Mathf.Sin(along * 2.2f - t + v * 3.1f) + 0.5f * Mathf.Sin(along * 4.7f - t * 1.7f + v * 5.3f);
            float tremble = Mathf.Sin(along * 6.1f - t * 2.3f + v * 2.0f);
            return Flutter * freedom * Pressure * (slack * flap + 0.12f * tremble);
        }

        private void BuildTopology()
        {
            builtColumns = Columns;
            builtRows = Rows;
            int cols = Columns + 1;
            int rows = Rows + 1;
            int count = cols * rows;
            vertices = new Vector3[count * 2];
            var colors = new Color[count * 2];
            var triangles = new int[Columns * Rows * 12];

            int t = 0;
            for (int side = 0; side < 2; side++)
            {
                int offset = side * count;
                for (int r = 0; r < Rows; r++)
                {
                    for (int c = 0; c < Columns; c++)
                    {
                        int a = offset + r * cols + c;
                        int b = a + 1;
                        int d = a + cols;
                        int e = d + 1;
                        if (side == 0)
                        {
                            triangles[t++] = a; triangles[t++] = b; triangles[t++] = d;
                            triangles[t++] = b; triangles[t++] = e; triangles[t++] = d;
                        }
                        else
                        {
                            triangles[t++] = a; triangles[t++] = d; triangles[t++] = b;
                            triangles[t++] = b; triangles[t++] = d; triangles[t++] = e;
                        }
                    }
                }
            }

            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
        }
    }
}
