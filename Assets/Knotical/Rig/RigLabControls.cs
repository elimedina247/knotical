using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Knotical
{
    public class RigLabControls : MonoBehaviour
    {
        public Rigidbody Body;
        public BoatMotor Motor;
        public Hull Keel;
        public BoomSail Main;
        public SquareSail Fore;
        [Range(0.1f, 3f)] public float RudderRate = 0.9f;
        [Range(5f, 120f)] public float WindTurnRate = 40f;
        [Range(0.5f, 10f)] public float WindSpeedRate = 3f;
        public bool ShowReadout = true;

        private readonly StringBuilder text = new StringBuilder(512);
        private GUIStyle style;
        private float rudder;

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            float dt = Time.deltaTime;

            float steer = Axis(k.dKey, k.aKey);
            if (steer != 0f) rudder = Mathf.Clamp(rudder + steer * RudderRate * dt, -1f, 1f);
            if (k.xKey.isPressed) rudder = Mathf.MoveTowards(rudder, 0f, RudderRate * 3f * dt);
            if (Motor != null) Motor.SetRudder(rudder);

            if (Main != null)
            {
                Main.Haul(Axis(k.eKey, k.qKey) * dt);
                Main.Set = Mathf.Clamp01(Main.Set + Axis(k.rKey, k.fKey) * Main.HoistRate * dt);
            }

            if (Fore != null)
            {
                Fore.Haul(Axis(k.cKey, k.zKey) * dt);
                Fore.Set = Mathf.Clamp01(Fore.Set + Axis(k.tKey, k.gKey) * Fore.HoistRate * dt);
            }

            Wind.HeadingBiasDeg += Axis(k.rightArrowKey, k.leftArrowKey) * WindTurnRate * dt;
            Wind.SpeedBias += Axis(k.upArrowKey, k.downArrowKey) * WindSpeedRate * dt;

            if (k.hKey.wasPressedThisFrame) ShowReadout = !ShowReadout;
        }

        private void OnDestroy()
        {
            Wind.ResetOverrides();
        }

        private static float Axis(UnityEngine.InputSystem.Controls.KeyControl positive, UnityEngine.InputSystem.Controls.KeyControl negative)
        {
            return (positive.isPressed ? 1f : 0f) - (negative.isPressed ? 1f : 0f);
        }

        private void OnGUI()
        {
            if (!ShowReadout) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = false };
                style.normal.textColor = Color.white;
            }

            text.Clear();
            text.AppendLine("RIG LAB   (H hides this)");
            text.AppendLine("A / D  steer      X  centre the wheel");
            text.AppendLine("Q / E  main sail rope: pull in / let out");
            text.AppendLine("Z / C  square sail: swing crossbar left / right");
            text.AppendLine("R / F  main sail up / down      T / G  square sail up / down");
            text.AppendLine("Arrows  left/right turn the wind, up/down change its strength");
            text.AppendLine("Mouse drag  orbit      Scroll  zoom");
            text.AppendLine();

            if (Body != null)
            {
                Vector3 ahead = Body.transform.forward;
                float speed = Vector3.Dot(Body.linearVelocity, ahead);
                float heel = Mathf.Asin(Mathf.Clamp(Body.transform.right.y, -1f, 1f)) * Mathf.Rad2Deg;
                Vector2 breeze = Wind.Velocity;
                var wind = new Vector3(breeze.x, 0f, breeze.y);
                float off = wind.sqrMagnitude > 0.01f ? Vector3.SignedAngle(ahead, -wind, Vector3.up) : 0f;
                string from = Mathf.Abs(off) < 8f ? "dead ahead" : Mathf.Abs(off) > 172f ? "dead behind" : off > 0f ? "from the right" : "from the left";

                text.AppendLine($"Speed    {speed,5:F1} m/s  ({speed * 1.944f:F1} knots)");
                text.AppendLine($"Wind     {Wind.Speed,5:F1} m/s  {Mathf.Abs(off):F0} deg off the bow, {from}");
                text.AppendLine($"Lean     {Mathf.Abs(heel),5:F1} deg");
                if (Keel != null) text.AppendLine($"Sideslip {Mathf.Abs(Keel.Slip),5:F1} m/s");
                text.AppendLine($"Wheel    {rudder * 100f,5:F0} %");
            }

            if (Main != null)
            {
                text.AppendLine($"Main     rope out {Main.Sheet * 100f:F0} %   pole at {Mathf.Abs(Main.Angle):F0} deg   {State(Main)}");
            }

            if (Fore != null)
            {
                string state = Fore.Aback ? "BLOWN BACKWARDS" : State(Fore);
                text.AppendLine($"Square   crossbar {Fore.Angle:F0} deg   {state}");
            }

            var area = new Rect(14f, 10f, 620f, 420f);
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.Label(new Rect(area.x + 1f, area.y + 1f, area.width, area.height), text.ToString(), style);
            GUI.color = Color.white;
            GUI.Label(area, text.ToString(), style);
        }

        private static string State(RigSail sail)
        {
            if (sail.Deployment < 0.05f) return "down";
            if (sail.Fill < 0.35f) return "FLAPPING";
            if (sail.Fill < 0.9f) return "half full";
            return $"full, pushing {sail.PushAcceleration:F1}";
        }
    }
}
