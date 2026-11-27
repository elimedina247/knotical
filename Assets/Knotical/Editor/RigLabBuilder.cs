using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Knotical.Editor
{
    public static class RigLabBuilder
    {
        public const string ScenePath = "Assets/Knotical/Scenes/RigLab.unity";

        private const string MaterialFolder = "Assets/Knotical/Rig/Materials";
        private const string OceanSettingsPath = "Assets/Knotical/Ocean/OceanSettings.asset";
        private const string WindSettingsPath = "Assets/Knotical/Wind/WindSettings.asset";
        private const string OceanMaterialPath = "Assets/Knotical/Shaders/OceanSurface.mat";
        private const string ProbePath = "Assets/Knotical/Shaders/OceanProbe.compute";
        private const string SkyMaterialPath = "Assets/Knotical/World/Sky.mat";
        private const string VolumePath = "Assets/Knotical/World/MainVolume.asset";

        private const float Length = 12f;
        private const float Width = 4.2f;
        private const float Draft = 1f;
        private const float Freeboard = 1f;
        private const float BlockCoefficient = 0.55f;
        private const float WaterDensity = 1025f;
        private const float PontoonRadius = 1.2f;
        private const float ForeMastZ = 2.2f;
        private const float MainMastZ = -1.2f;

        private static readonly Vector2[] PontoonLayout =
        {
            new Vector2(0.55f, -0.70f), new Vector2(0.68f, -0.18f), new Vector2(0.68f, 0.30f), new Vector2(0.35f, 0.82f),
        };

        [MenuItem("Knotical/Build Rig Lab")]
        public static void Build()
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();

            Material hullMaterial = Tinted("RigHull", new Color(0.5f, 0.52f, 0.55f));
            Material deckMaterial = Tinted("RigDeck", new Color(0.74f, 0.62f, 0.44f));
            Material sparMaterial = Tinted("RigSpar", new Color(0.42f, 0.3f, 0.19f));
            Material canvasMaterial = Tinted("RigCanvas", new Color(0.96f, 0.93f, 0.85f));
            Material ropeMaterial = Tinted("RigRope", new Color(0.33f, 0.27f, 0.2f));
            Material flagMaterial = Tinted("RigFlag", new Color(0.86f, 0.2f, 0.18f));
            Material buoyMaterial = Tinted("RigBuoy", new Color(0.95f, 0.55f, 0.1f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var clock = new GameObject("WorldClock").AddComponent<WorldClock>();
            SetReference(clock, "ocean", AssetDatabase.LoadAssetAtPath<OceanSettings>(OceanSettingsPath));
            SetReference(clock, "wind", AssetDatabase.LoadAssetAtPath<WindSettings>(WindSettingsPath));

            var surfaceObject = new GameObject("OceanSurface");
            surfaceObject.AddComponent<MeshFilter>();
            var surfaceRenderer = surfaceObject.AddComponent<MeshRenderer>();
            surfaceRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(OceanMaterialPath);
            surfaceRenderer.shadowCastingMode = ShadowCastingMode.Off;
            surfaceRenderer.receiveShadows = false;
            var surface = surfaceObject.AddComponent<OceanSurface>();
            SetReference(surface, "probeShader", AssetDatabase.LoadAssetAtPath<ComputeShader>(ProbePath));
            surfaceObject.AddComponent<PlanarReflection>();
            if (surfaceRenderer.sharedMaterial == null) Debug.LogError($"RigLabBuilder: missing {OceanMaterialPath}; run Knotical/Build Main Scene once first");

            new GameObject("FoamCapture").AddComponent<FoamCapture>();
            SceneBuilder.BuildClouds();

            GameObject boat = BuildBoat(hullMaterial, deckMaterial, sparMaterial, canvasMaterial, ropeMaterial, flagMaterial);
            BuildBuoys(buoyMaterial);

            var view = Object.FindAnyObjectByType<Camera>();
            if (view != null)
            {
                view.farClipPlane = 6000f;
                var orbit = view.gameObject.AddComponent<OrbitCamera>();
                orbit.Target = boat.transform;
            }

            var light = Object.FindAnyObjectByType<Light>();
            if (light != null)
            {
                light.transform.rotation = Quaternion.Euler(16f, 160f, 0f);
                RenderSettings.sun = light;
                SceneBuilder.BuildDayNight(light);
            }

            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0005f;
            RenderSettings.fogColor = new Color(0.74f, 0.85f, 0.94f);

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile != null)
            {
                var volume = new GameObject("Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = profile;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterScene();
            AssetDatabase.SaveAssets();
            Debug.Log($"RigLabBuilder: wrote {ScenePath}");
        }

        private static GameObject BuildBoat(Material hull, Material deck, Material spar, Material canvas, Material rope, Material flag)
        {
            var root = new GameObject("RigBoat");
            root.transform.position = new Vector3(0f, 0.3f, 0f);

            float mass = Length * Width * Draft * BlockCoefficient * WaterDensity;
            var body = root.AddComponent<Rigidbody>();
            body.mass = mass;
            body.centerOfMass = new Vector3(0f, -0.5f, -0.2f);
            body.linearDamping = 0f;
            body.angularDamping = 0f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;

            float mid = (Freeboard - Draft) * 0.5f;
            float depth = Freeboard + Draft;
            Box(root.transform, "Hull_Mid", new Vector3(0f, mid, -1f), new Vector3(Width, depth, 8f), hull, true);
            Box(root.transform, "Hull_Bow1", new Vector3(0f, mid, 4f), new Vector3(Width * 0.76f, depth, 2f), hull, true);
            Box(root.transform, "Hull_Bow2", new Vector3(0f, mid, 5.5f), new Vector3(Width * 0.42f, depth, 1f), hull, true);
            Box(root.transform, "Deck", new Vector3(0f, Freeboard + 0.03f, -1f), new Vector3(Width - 0.3f, 0.06f, 7.7f), deck, false);
            Box(root.transform, "WheelPost", new Vector3(0f, Freeboard + 0.6f, -4.2f), new Vector3(0.3f, 1.2f, 0.3f), spar, false);

            BuildPontoons(root, mass);

            var motor = root.AddComponent<BoatMotor>();
            motor.RudderLocalPosition = new Vector3(0f, -0.6f, -Length * 0.5f);

            var keel = root.AddComponent<Hull>();
            keel.Draft = Draft;
            keel.SideDrag = 3f;
            keel.SideDragQuadratic = 2.5f;
            keel.BowKeel = new Vector3(0f, -Draft, Length * 0.35f);
            keel.SternKeel = new Vector3(0f, -Draft, -Length * 0.35f);

            Transform stern = Anchor(root.transform, "Stern", new Vector3(0f, 0f, -Length * 0.5f));
            var foam = root.AddComponent<FoamEmitter>();
            foam.Points = 32;
            foam.Size = 1f;
            foam.RingRate = 0.6f;
            foam.WakeRate = 14f;
            foam.Life = 3f;
            foam.Strength = 0.6f;
            foam.WakeWidth = 0.7f;
            foam.Stern = stern;

            SquareSail fore = BuildSquare(root.transform, spar, canvas, rope);
            BoomSail main = BuildBoom(root.transform, spar, canvas, rope, flag);

            var controls = new GameObject("RigLabControls").AddComponent<RigLabControls>();
            controls.Body = body;
            controls.Motor = motor;
            controls.Keel = keel;
            controls.Main = main;
            controls.Fore = fore;

            return root;
        }

        private static SquareSail BuildSquare(Transform root, Material spar, Material canvas, Material rope)
        {
            Mast mast = BuildMast(root, "ForeMast", ForeMastZ, 10f, spar);

            var sailObject = new GameObject("SquareSail");
            sailObject.transform.SetParent(mast.transform, false);
            var sail = sailObject.AddComponent<SquareSail>();
            sail.Cloth = BuildCloth(sailObject.transform, canvas);

            Transform yard = Anchor(sailObject.transform, "Yard", new Vector3(0f, sail.YardHeight, 0f));
            Spar(yard, "YardPole", Vector3.zero, Quaternion.Euler(0f, 0f, 90f), sail.Width + 0.5f, 0.14f, spar);
            Transform endLeft = Anchor(yard, "EndLeft", new Vector3(-sail.Width * 0.5f, 0f, 0f));
            Transform endRight = Anchor(yard, "EndRight", new Vector3(sail.Width * 0.5f, 0f, 0f));
            sail.Yard = yard;

            float deckZ = ForeMastZ - 5f;
            Transform deckLeft = Anchor(root, "BraceDeckLeft", new Vector3(-Width * 0.5f + 0.2f, Freeboard + 0.1f, deckZ));
            Transform deckRight = Anchor(root, "BraceDeckRight", new Vector3(Width * 0.5f - 0.2f, Freeboard + 0.1f, deckZ));
            sail.BraceLeft = BuildRope(root, "BraceLeft", endLeft, deckLeft, rope);
            sail.BraceRight = BuildRope(root, "BraceRight", endRight, deckRight, rope);
            return sail;
        }

        private static BoomSail BuildBoom(Transform root, Material spar, Material canvas, Material rope, Material flag)
        {
            Mast mast = BuildMast(root, "MainMast", MainMastZ, 11f, spar);

            var sailObject = new GameObject("BoomSail");
            sailObject.transform.SetParent(mast.transform, false);
            var sail = sailObject.AddComponent<BoomSail>();
            sail.Cloth = BuildCloth(sailObject.transform, canvas);

            Transform boom = Anchor(sailObject.transform, "Boom", new Vector3(0f, sail.TackHeight, 0f));
            Spar(boom, "BoomPole", new Vector3(0f, 0f, -sail.Foot * 0.5f), Quaternion.Euler(90f, 0f, 0f), sail.Foot + 0.3f, 0.14f, spar);
            Transform boomEnd = Anchor(boom, "BoomEnd", new Vector3(0f, 0f, -sail.Foot * 0.85f));
            sail.Boom = boom;

            Transform deckPoint = Anchor(root, "SheetDeck", new Vector3(0f, Freeboard + 0.1f, MainMastZ - sail.Foot * 0.8f));
            sail.SheetLine = BuildRope(root, "Sheet", boomEnd, deckPoint, rope);

            var pennantObject = new GameObject("Pennant");
            pennantObject.transform.SetParent(mast.transform, false);
            pennantObject.transform.localPosition = new Vector3(0f, mast.Height, 0f);
            pennantObject.AddComponent<MeshFilter>();
            Dress(pennantObject.AddComponent<MeshRenderer>(), flag);
            pennantObject.AddComponent<Pennant>().Mast = mast;
            return sail;
        }

        private static Mast BuildMast(Transform root, string name, float z, float height, Material spar)
        {
            var mastObject = new GameObject(name);
            mastObject.transform.SetParent(root, false);
            mastObject.transform.localPosition = new Vector3(0f, Freeboard, z);
            mastObject.AddComponent<MeshFilter>();
            Dress(mastObject.AddComponent<MeshRenderer>(), spar);
            var mast = mastObject.AddComponent<Mast>();
            mast.Height = height;
            return mast;
        }

        private static MeshFilter BuildCloth(Transform parent, Material canvas)
        {
            var cloth = new GameObject("Cloth");
            cloth.transform.SetParent(parent, false);
            var filter = cloth.AddComponent<MeshFilter>();
            Dress(cloth.AddComponent<MeshRenderer>(), canvas);
            return filter;
        }

        private static RopeLine BuildRope(Transform root, string name, Transform from, Transform to, Material material)
        {
            var ropeObject = new GameObject(name);
            ropeObject.transform.SetParent(root, false);
            var line = ropeObject.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.widthMultiplier = 0.06f;
            line.useWorldSpace = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.numCapVertices = 2;
            var rope = ropeObject.AddComponent<RopeLine>();
            rope.From = from;
            rope.To = to;
            return rope;
        }

        private static void BuildPontoons(GameObject root, float mass)
        {
            int count = PontoonLayout.Length * 2;
            float volume = 4f / 3f * Mathf.PI * PontoonRadius * PontoonRadius * PontoonRadius;

            var buoyancy = root.AddComponent<Buoyancy>();
            buoyancy.Radius = PontoonRadius;
            buoyancy.Coefficient = 2f * mass / (WaterDensity * count * volume);
            buoyancy.DampingFactor1 = 1f;
            buoyancy.DampingFactor2 = 0.4f;
            buoyancy.DragCoefficient = 0.05f;
            buoyancy.DragCoefficient2 = 0f;
            buoyancy.MaxDragSpeed = 12f;
            buoyancy.AngularDrag = 1f;
            buoyancy.TiltResponse = 0.45f;
            buoyancy.ShortWaveFilter = 1f;
            buoyancy.SnapToWaterOnActivation = true;

            var group = new GameObject("Pontoons");
            group.transform.SetParent(root.transform, false);
            for (int i = 0; i < PontoonLayout.Length; i++)
            {
                Vector2 f = PontoonLayout[i];
                foreach (float side in new[] { -1f, 1f })
                {
                    var p = new GameObject($"Pontoon{i}{(side < 0 ? "L" : "R")}");
                    p.transform.SetParent(group.transform, false);
                    p.transform.localPosition = new Vector3(side * f.x * Width * 0.5f, 0f, f.y * Length * 0.5f);
                    p.AddComponent<Pontoon>();
                }
            }
        }

        private static void BuildBuoys(Material material)
        {
            for (int x = -2; x <= 2; x++)
            {
                for (int z = -1; z <= 4; z++)
                {
                    if (x == 0 && z == 0) continue;
                    GameObject buoy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    buoy.name = $"Buoy_{x}_{z}";
                    buoy.transform.position = new Vector3(x * 45f, 0.5f, z * 45f);
                    buoy.transform.localScale = new Vector3(0.9f, 1.6f, 0.9f);
                    buoy.GetComponent<MeshRenderer>().sharedMaterial = material;
                    var body = buoy.AddComponent<Rigidbody>();
                    body.mass = 350f;
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    var buoyancy = buoy.AddComponent<Buoyancy>();
                    buoyancy.Radius = 0.6f;
                }
            }
        }

        private static void Box(Transform parent, string name, Vector3 centre, Vector3 size, Material material, bool solid)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = centre;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
        }

        private static void Spar(Transform parent, string name, Vector3 centre, Quaternion rotation, float length, float thickness, Material material)
        {
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = name;
            Object.DestroyImmediate(pole.GetComponent<Collider>());
            pole.transform.SetParent(parent, false);
            pole.transform.localPosition = centre;
            pole.transform.localRotation = rotation;
            pole.transform.localScale = new Vector3(thickness, length * 0.5f, thickness);
            pole.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        private static Transform Anchor(Transform parent, string name, Vector3 localPosition)
        {
            var anchor = new GameObject(name);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = localPosition;
            return anchor.transform;
        }

        private static void Dress(MeshRenderer renderer, Material material)
        {
            renderer.sharedMaterial = material;
        }

        private static Material Tinted(string name, Color tint)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Knotical/VertexColorLit"));
            material.SetColor("_Tint", tint);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void RegisterScene()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene entry in scenes)
            {
                if (entry.path == ScenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
