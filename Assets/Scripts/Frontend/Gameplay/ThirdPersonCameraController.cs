using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Min(0.1f)] private float eyeHeight = 1.4f;
        [SerializeField] private float mouseSensitivity = 3f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        private float yaw;
        private float pitch;

        public void SetTarget(Transform playerTarget)
        {
            if (playerTarget == null)
                return;

            target = playerTarget;
            yaw = target.eulerAngles.y;
            pitch = 0f;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            var isPaused = Time.timeScale <= 0f;
            Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isPaused;

            if (!isPaused)
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                target.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            transform.SetPositionAndRotation(
                target.position + Vector3.up * eyeHeight,
                Quaternion.Euler(pitch, yaw, 0f));
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
