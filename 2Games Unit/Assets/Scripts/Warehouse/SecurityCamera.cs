using System;
using System.Collections.Generic;
using GameInput;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace WarehouseStealth
{
    /// <summary>
    /// Security camera that patrols back and forth with pauses at extreme angles,
    /// supports proximity-restricted debug power toggling via Input System (F key),
    /// and notifies listeners when a player is visible in its vision zone without knowing about specific alarm consumers.
    /// </summary>
    public class SecurityCamera : MonoBehaviour
    {
        private static readonly List<SecurityCamera> ActiveCameras = new();

        [Header("Patrol Balance")]
        [Tooltip("Maximum patrol swing angle in degrees to each side from the starting orientation.")]
        [Range(0f, 170f)]
        [SerializeField] private float patrolAngle = 55f;

        [Tooltip("Camera rotation speed in degrees per second (frame-rate independent).")]
        [Min(0f)]
        [SerializeField] private float rotationSpeed = 45f;

        [Tooltip("Pause duration in seconds at each end of the patrol sweep.")]
        [Min(0f)]
        [SerializeField] private float pauseDuration = 1f;

        [Tooltip("Whether the camera starts powered on.")]
        [SerializeField] private bool startsOperational = true;

        [Header("Power Switch Interaction")]
        [Tooltip("Horizontal radius (meters) around the electrical box within which the player can press F to toggle this camera.")]
        [Min(0.5f)]
        [SerializeField] private float interactionRadius = 3.8f;

        [Tooltip("Optional anchor for distance checks (defaults to this camera box Transform).")]
        [SerializeField] private Transform switchAnchor;

        [Tooltip("Optional player Transform for proximity checks (auto-finds PlayerController if unassigned).")]
        [SerializeField] private Transform playerTransform;

        [Header("References")]
        [Tooltip("Transform of the rotating camera head.")]
        [SerializeField] private Transform cameraPivot;

        [Tooltip("Vision zone attached to the rotating camera head.")]
        [SerializeField] private VisionZone visionZone;

        [Header("Input")]
        [Tooltip("Optional InputActionReference for toggling camera power (F key). Falls back to InputSystem_Actions.Player.ToggleCamera.")]
        [SerializeField] private InputActionReference toggleActionReference;

        [Header("Events")]
        [Tooltip("Optional Inspector event invoked when the player is spotted.")]
        [SerializeField] private UnityEvent onPlayerDetected;

        private InputSystem_Actions _fallbackActions;
        private InputAction _toggleAction;

        private Quaternion _initialLocalRotation;
        private float _currentYaw;
        private float _pauseTimer;
        private bool _movingPositive = true;
        private bool _isOperational;

        /// <summary>
        /// Fired whenever the camera detects the player while operational.
        /// Consumers (alarm lamps, sirens, doors, guards) subscribe independently.
        /// </summary>
        public event Action PlayerDetected;

        public bool IsOperational => _isOperational;
        public float CurrentYaw => _currentYaw;

        private void Awake()
        {
            if (cameraPivot == null)
            {
                cameraPivot = transform;
            }

            if (switchAnchor == null)
            {
                switchAnchor = transform;
            }

            _initialLocalRotation = cameraPivot.localRotation;
            _isOperational = startsOperational;

            if (toggleActionReference != null && toggleActionReference.action != null)
            {
                _toggleAction = toggleActionReference.action;
            }
            else
            {
                _fallbackActions = new InputSystem_Actions();
                _toggleAction = _fallbackActions.Player.ToggleCamera;
            }
        }

        private void OnEnable()
        {
            if (!ActiveCameras.Contains(this))
            {
                ActiveCameras.Add(this);
            }

            if (_toggleAction != null)
            {
                _toggleAction.performed += HandleTogglePerformed;
                _toggleAction.Enable();
            }

            if (visionZone != null)
            {
                visionZone.PlayerDetected += HandleVisionTriggered;
                visionZone.SetVisionActive(_isOperational);
            }
        }

        private void OnDisable()
        {
            ActiveCameras.Remove(this);

            if (_toggleAction != null)
            {
                _toggleAction.performed -= HandleTogglePerformed;
                _toggleAction.Disable();
            }

            if (visionZone != null)
            {
                visionZone.PlayerDetected -= HandleVisionTriggered;
            }
        }

        private void OnDestroy()
        {
            _fallbackActions?.Dispose();
        }

        private void Update()
        {
            if (!_isOperational || cameraPivot == null)
            {
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= Time.deltaTime;
                return;
            }

            float targetYaw = _movingPositive ? patrolAngle : -patrolAngle;
            _currentYaw = Mathf.MoveTowards(_currentYaw, targetYaw, rotationSpeed * Time.deltaTime);
            cameraPivot.localRotation = Quaternion.AngleAxis(_currentYaw, Vector3.up) * _initialLocalRotation;

            if (Mathf.Approximately(_currentYaw, targetYaw))
            {
                _movingPositive = !_movingPositive;
                _pauseTimer = pauseDuration;
            }
        }

        /// <summary>
        /// Toggles camera operation on or off while keeping the camera visible in the scene.
        /// </summary>
        public void ToggleOperational()
        {
            SetOperational(!_isOperational);
        }

        /// <summary>
        /// Sets whether the camera patrols and detects the player.
        /// </summary>
        public void SetOperational(bool operational)
        {
            _isOperational = operational;
            if (visionZone != null)
            {
                visionZone.SetVisionActive(_isOperational);
            }
        }

        public bool IsPlayerWithinSwitchRange()
        {
            Transform player = ResolvePlayerTransform();
            if (player == null)
            {
                return false;
            }

            float distSq = GetHorizontalDistanceSq(player.position);
            if (distSq > interactionRadius * interactionRadius)
            {
                return false;
            }

            // Ensure pressing F only toggles the single closest camera to the player
            for (int i = 0; i < ActiveCameras.Count; i++)
            {
                SecurityCamera other = ActiveCameras[i];
                if (other == null || other == this)
                {
                    continue;
                }

                float otherDistSq = other.GetHorizontalDistanceSq(player.position);
                if (otherDistSq < distSq)
                {
                    return false;
                }
            }

            return true;
        }

        private void HandleTogglePerformed(InputAction.CallbackContext context)
        {
            if (IsPlayerWithinSwitchRange())
            {
                ToggleOperational();
            }
        }

        private void HandleVisionTriggered()
        {
            if (!_isOperational)
            {
                return;
            }

            PlayerDetected?.Invoke();
            onPlayerDetected?.Invoke();
        }

        private Transform ResolvePlayerTransform()
        {
            if (playerTransform == null)
            {
                PlayerController player = FindFirstObjectByType<PlayerController>();
                if (player != null)
                {
                    playerTransform = player.transform;
                }
            }

            return playerTransform;
        }

        private float GetHorizontalDistanceSq(Vector3 worldPos)
        {
            Vector3 anchorPos = switchAnchor != null ? switchAnchor.position : transform.position;
            float dx = worldPos.x - anchorPos.x;
            float dz = worldPos.z - anchorPos.z;
            return dx * dx + dz * dz;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 anchorPos = switchAnchor != null ? switchAnchor.position : transform.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(new Vector3(anchorPos.x, 0.1f, anchorPos.z), interactionRadius);
        }
    }
}
