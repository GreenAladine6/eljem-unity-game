using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElJem.Characters.NPC
{
    /// <summary>
    /// Centralized global controller for all autonomous NPC movement (circular/elliptical walkers,
    /// waypoint patrols, etc.). Press [O] to pause or resume all NPC movement without affecting
    /// the main player, skins, or dialogue.
    /// </summary>
    public class NPCMovementManager : MonoBehaviour
    {
        private static NPCMovementManager _instance;

        [SerializeField] private bool movementEnabled = true;
        [SerializeField] private bool listenForOKey = true;

        public static NPCMovementManager Instance
        {
            get
            {
                if (_instance == null)
                    _instance = FindAnyObjectByType<NPCMovementManager>();
                return _instance;
            }
        }

        public bool IsMovementEnabled => movementEnabled;

        public event Action<bool> OnMovementToggled;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        private void Update()
        {
            if (listenForOKey && Keyboard.current != null && Keyboard.current.oKey.wasPressedThisFrame)
                ToggleMovement();
        }

        public void ToggleMovement()
        {
            SetMovementEnabled(!movementEnabled);
        }

        public void SetMovementEnabled(bool enabled)
        {
            if (movementEnabled == enabled)
                return;

            movementEnabled = enabled;
            OnMovementToggled?.Invoke(movementEnabled);
        }
    }
}
