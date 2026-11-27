using UnityEngine;
using UnityEngine.InputSystem;

namespace Knotical
{
    [DefaultExecutionOrder(100)]
    public class OrbitCamera : MonoBehaviour
    {
        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 4f, 0f);
        [Range(3f, 120f)] public float Distance = 26f;
        [Range(-10f, 89f)] public float Pitch = 14f;
        public float Yaw = 35f;
        [Range(0.01f, 1f)] public float Sensitivity = 0.2f;
        [Range(0.5f, 20f)] public float FollowRate = 6f;
        [Range(0f, 0.5f)] public float ZoomStep = 0.12f;
        [Min(0f)] public float WaterClearance = 0.6f;

        private Vector3 focus;
        private bool primed;

        private void LateUpdate()
        {
            if (Target == null) return;

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed || mouse.leftButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    Yaw += delta.x * Sensitivity;
                    Pitch = Mathf.Clamp(Pitch - delta.y * Sensitivity, -10f, 89f);
                }

                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f) Distance = Mathf.Clamp(Distance * (1f - Mathf.Sign(scroll) * ZoomStep), 3f, 120f);
            }

            Vector3 wanted = Target.position + Offset;
            if (!primed)
            {
                focus = wanted;
                primed = true;
            }
            focus = Vector3.Lerp(focus, wanted, 1f - Mathf.Exp(-FollowRate * Time.deltaTime));

            Quaternion look = Quaternion.Euler(Pitch, Yaw, 0f);
            Vector3 position = focus - look * Vector3.forward * Distance;
            float floor = Ocean.GetHeight(position) + WaterClearance;
            if (position.y < floor) position.y = floor;

            transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, Vector3.up));
        }
    }
}
