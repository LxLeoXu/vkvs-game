using UnityEngine;

namespace BreakwaterKit
{
    // Optional script for viewing your imported assets in Play mode.
    // Attach to Main Camera, set Target to an empty GameObject in your scene.
    public class BreakwaterShowcaseCamera : MonoBehaviour
    {
        public Transform Target;
        public float Distance = 65f;
        public float Sensitivity = 120f;
        public float ZoomSpeed = 18f;
        public float MinDistance = 8f;
        public float MaxDistance = 140f;
        private float yaw = 35f;
        private float pitch = 48f;

        void LateUpdate()
        {
            if (Target == null) return;
            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * Sensitivity * Time.deltaTime;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * Sensitivity * Time.deltaTime, 16f, 78f);
            }
            Distance = Mathf.Clamp(Distance - Input.mouseScrollDelta.y * ZoomSpeed * Time.deltaTime * 10f, MinDistance, MaxDistance);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.position = Target.position + rotation * new Vector3(0, 0, -Distance);
            transform.LookAt(Target.position);
        }
    }
}
