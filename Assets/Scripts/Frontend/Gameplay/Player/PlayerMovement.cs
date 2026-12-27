using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : NetworkBehaviour
    {
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private Transform cameraTransform;

        private CharacterController characterController;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (NetworkClient.active && !isLocalPlayer)
                return;

            if (characterController == null)
                characterController = GetComponent<CharacterController>();
            if (characterController == null || !characterController.enabled)
                return;

            var activeCamera = cameraTransform != null
                ? cameraTransform
                : Camera.main != null
                    ? Camera.main.transform
                    : null;
            var input = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical"));

            if (input.sqrMagnitude > 1f)
                input.Normalize();

            var forward = activeCamera != null
                ? Vector3.ProjectOnPlane(activeCamera.forward, Vector3.up).normalized
                : Vector3.forward;
            var right = activeCamera != null
                ? Vector3.ProjectOnPlane(activeCamera.right, Vector3.up).normalized
                : Vector3.right;
            var moveDirection = forward * input.y + right * input.x;

            var robot = GetComponent<PlayerRobotNetworkBehaviour>();
            var speed = robot != null && robot.MoveSpeed > 0.1f
                ? robot.MoveSpeed
                : moveSpeed;
            characterController.SimpleMove(moveDirection * speed);
        }

        public override void OnStartLocalPlayer()
        {
            var cameraController = FindFirstObjectByType<ThirdPersonCameraController>();
            if (cameraController != null)
                cameraController.SetTarget(transform);

            var playerRenderer = GetComponent<Renderer>();
            if (playerRenderer != null)
                playerRenderer.enabled = false;
        }
    }
}
