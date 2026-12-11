using UnityEngine;
using ElJem.Characters.Player;

namespace ElJem.Audio
{
    /// <summary>
    /// Subtle stone/sand footstep audio driven by player locomotion cadence.
    /// </summary>
    [RequireComponent(typeof(ThirdPersonCharacterController))]
    public sealed class ElJemFootsteps : MonoBehaviour
    {
        private ThirdPersonCharacterController controller;
        private CharacterController charController;
        private float stepAccumulator;
        private bool onArenaSand;

        public void SetArenaSandMode(bool sand)
        {
            onArenaSand = sand;
        }

        private void Awake()
        {
            controller = GetComponent<ThirdPersonCharacterController>();
            charController = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (controller == null || charController == null || !charController.isGrounded || controller.IsMovementLocked)
                return;

            float speed = controller.CurrentSpeed;
            if (speed < 0.6f)
            {
                stepAccumulator = 0.45f;
                return;
            }

            float stepInterval = speed > 3.5f ? 0.34f : 0.50f;
            stepAccumulator += Time.deltaTime;
            if (stepAccumulator >= stepInterval)
            {
                stepAccumulator = 0f;
                bool sand = onArenaSand || (Mathf.Abs(transform.position.x) < 31f && Mathf.Abs(transform.position.z) < 19f && transform.position.y < 0.5f && transform.position.y > -0.8f);
                ElJemAudioManager.Instance?.PlayFootstep(sand);
            }
        }
    }
}
