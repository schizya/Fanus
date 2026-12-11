using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Free camera around the tank: orbit, zoom and a limited pan.
    /// The camera stays outside the glass for now; going inside the tank is an open design question.
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        public PlayerInput input;
        public Vector3 focus = TankLayout.Center;

        public float yaw = 0f;
        public float pitch = 12f;
        public float distance = 3.0f;

        public float minPitch = -8f, maxPitch = 65f;
        public float minDistance = 0.9f, maxDistance = 5.0f;
        public float orbitSpeed = 0.25f;
        public float panSpeed = 0.0025f;

        Vector3 panOffset;
        float smoothYaw, smoothPitch, smoothDistance;
        Vector3 smoothPan;

        void Start()
        {
            smoothYaw = yaw;
            smoothPitch = pitch;
            smoothDistance = distance;
        }

        void LateUpdate()
        {
            float dpiScale = Mathf.Max(1f, Screen.dpi / 160f);
            if (input != null)
            {
                yaw += input.OrbitDelta.x * orbitSpeed / dpiScale;
                pitch -= input.OrbitDelta.y * orbitSpeed / dpiScale;
                distance *= 1f - input.ZoomDelta * 0.5f;

                var right = transform.right;
                var up = transform.up;
                panOffset -= (right * input.PanDelta.x + up * input.PanDelta.y) * panSpeed * distance / dpiScale;
            }

            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            // Keep the focus point within the tank.
            panOffset.x = Mathf.Clamp(panOffset.x, -TankLayout.Width * 0.45f, TankLayout.Width * 0.45f);
            panOffset.y = Mathf.Clamp(panOffset.y, -TankLayout.Height * 0.35f, TankLayout.Height * 0.35f);
            panOffset.z = Mathf.Clamp(panOffset.z, -TankLayout.Depth * 0.4f, TankLayout.Depth * 0.4f);

            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f);
            smoothYaw = Mathf.Lerp(smoothYaw, yaw, k);
            smoothPitch = Mathf.Lerp(smoothPitch, pitch, k);
            smoothDistance = Mathf.Lerp(smoothDistance, distance, k);
            smoothPan = Vector3.Lerp(smoothPan, panOffset, k);

            var rot = Quaternion.Euler(smoothPitch, smoothYaw, 0);
            var center = focus + smoothPan;
            transform.position = center - rot * Vector3.forward * smoothDistance;
            transform.rotation = rot;
        }
    }
}
