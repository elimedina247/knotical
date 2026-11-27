using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Knotical.PlayTests
{
    public class RigLabTests
    {
        private const string ScenePath = "Assets/Knotical/Scenes/RigLab.unity";

        private Rigidbody body;
        private BoatMotor motor;
        private Hull keel;
        private BoomSail main;
        private SquareSail fore;

        [UnityTest]
        public IEnumerator RigSailsOnEveryCourse()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;

            main = Object.FindAnyObjectByType<BoomSail>();
            fore = Object.FindAnyObjectByType<SquareSail>();
            Assert.IsNotNull(main, "no BoomSail in RigLab; run Knotical/Build Rig Lab first");
            Assert.IsNotNull(fore, "no SquareSail in RigLab");
            body = main.GetComponentInParent<Rigidbody>();
            motor = body.GetComponent<BoatMotor>();
            keel = body.GetComponent<Hull>();

            var orbit = Object.FindAnyObjectByType<OrbitCamera>();
            if (orbit != null) orbit.enabled = false;

            Wind.ResetOverrides();
            yield return Hold(3f, 180f, false);
            float restTilt = Vector3.Angle(body.transform.up, Vector3.up);
            Debug.Log($"Rig: at rest y={body.position.y:F2} water={Ocean.GetHeight(body.position):F2} tilt={restTilt:F1} deg wind={Wind.Speed:F1} m/s");

            main.Sheet = 0f;
            fore.Brace = 0f;
            fore.Set = 1f;
            main.Set = 1f;
            yield return Course("head to wind", 0f, 12f, "shot_rig_luff.png");
            float luffFill = main.Fill;
            float luffSpeed = Speed();

            main.Sheet = 0.5f;
            fore.Brace = 0.7f;
            yield return Course("wind from the side", 90f, 30f, "shot_rig_reach.png");
            float reachSpeed = Speed();
            float reachHeel = Heel();

            main.Sheet = 1f;
            fore.Brace = 0f;
            yield return Course("wind from behind", 180f, 30f, "shot_rig_downwind.png");
            float runSpeed = Speed();

            main.Sheet = 0.12f;
            fore.Set = 0f;
            yield return Course("50 deg off the wind, main only", 50f, 35f, "shot_rig_upwind.png");
            float upwindSpeed = Speed();

            fore.Set = 1f;
            main.Sheet = 1f;
            yield return Hold(8f, 172f, true);
            float before = main.Angle;
            float peakSwing = 0f;
            float elapsed = 0f;
            while (elapsed < 10f)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                Steer(-150f);
                peakSwing = Mathf.Max(peakSwing, Mathf.Abs(main.SwingSpeed));
            }
            Debug.Log($"Rig: wind crossed behind the boat: pole went {before:F0} -> {main.Angle:F0} deg, peak swing {peakSwing:F0} deg/s");

            Debug.Log($"Rig: SUMMARY wind {Wind.Speed:F1} m/s | side-on {reachSpeed:F2} m/s lean {reachHeel:F1} deg | behind {runSpeed:F2} m/s | upwind {upwindSpeed:F2} m/s | head to wind {luffSpeed:F2} m/s fill {luffFill:F2}");

            Assert.Less(restTilt, 20f, "boat is not upright at rest");
            Assert.Less(luffFill, 0.4f, "main sail should flap when pointed into the wind");
            Assert.Greater(reachSpeed, 1.5f, "boat did not get going with the wind from the side");
            Assert.Greater(runSpeed, 1.5f, "boat did not get going with the wind behind");
            Assert.Less(reachHeel, 40f, "boat leaned past 40 degrees");
        }

        private IEnumerator Course(string label, float offWind, float seconds, string shot)
        {
            Point(offWind);
            float elapsed = 0f;
            float peakHeel = 0f;
            float peakSpeed = 0f;
            while (elapsed < seconds)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                Steer(offWind);
                peakHeel = Mathf.Max(peakHeel, Heel());
                peakSpeed = Mathf.Max(peakSpeed, Speed());
            }

            Debug.Log($"Rig: {label}: speed {Speed():F2} m/s (peak {peakSpeed:F2}), lean {Heel():F1} deg (peak {peakHeel:F1}), sideslip {(keel != null ? Mathf.Abs(keel.Slip) : 0f):F2} m/s, off wind now {OffWind():F0} deg, wheel {motor.RudderAngle:F2} | main pole {main.Angle:F0} deg fill {main.Fill:F2} push {main.PushAcceleration:F2} | square crossbar {fore.Angle:F0} deg fill {fore.Fill:F2} push {fore.PushAcceleration:F2} aback {fore.Aback}");

            yield return null;
            Capture(shot);
        }

        private IEnumerator Hold(float seconds, float offWind, bool reorient)
        {
            if (reorient) Point(offWind);
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                if (reorient) Steer(offWind);
            }
        }

        private void Point(float offWind)
        {
            body.rotation = Quaternion.LookRotation(Heading(offWind), Vector3.up);
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            motor.SetRudder(0f);
        }

        private void Steer(float offWind)
        {
            Vector3 wanted = Heading(offWind);
            Vector3 ahead = Vector3.ProjectOnPlane(body.transform.forward, Vector3.up);
            float error = Vector3.SignedAngle(ahead, wanted, Vector3.up);
            float yawRate = body.angularVelocity.y * Mathf.Rad2Deg;
            motor.SetRudder(Mathf.Clamp(error / 25f - yawRate / 40f, -1f, 1f));
        }

        private static Vector3 Heading(float offWind)
        {
            Vector2 breeze = Wind.Velocity;
            Vector3 upwind = -new Vector3(breeze.x, 0f, breeze.y).normalized;
            return Quaternion.AngleAxis(offWind, Vector3.up) * upwind;
        }

        private float OffWind()
        {
            Vector2 breeze = Wind.Velocity;
            Vector3 upwind = -new Vector3(breeze.x, 0f, breeze.y);
            return Vector3.Angle(Vector3.ProjectOnPlane(body.transform.forward, Vector3.up), upwind);
        }

        private float Speed() => Vector3.Dot(body.linearVelocity, body.transform.forward);

        private float Heel() => Mathf.Abs(Mathf.Asin(Mathf.Clamp(body.transform.right.y, -1f, 1f)) * Mathf.Rad2Deg);

        private void Capture(string fileName)
        {
            Camera camera = Camera.main;
            Assert.IsNotNull(camera, "no main camera");
            const int width = 1280;
            const int height = 720;

            Transform cam = camera.transform;
            cam.position = body.position + body.transform.TransformDirection(new Vector3(15f, 7f, -17f));
            cam.LookAt(body.position + Vector3.up * 5f);

            var rt = new RenderTexture(width, height, 24);
            RenderTexture previous = camera.targetTexture;
            camera.targetTexture = rt;
            Object.FindAnyObjectByType<PlanarReflection>()?.RenderNow();
            camera.Render();
            camera.targetTexture = previous;

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            string dir = Path.Combine(Application.dataPath, "..", "Logs");
            Directory.CreateDirectory(dir);
            string path = Path.GetFullPath(Path.Combine(dir, fileName));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Debug.Log($"Rig: wrote {path}");

            Object.Destroy(tex);
            rt.Release();
            Object.Destroy(rt);
        }
    }
}
