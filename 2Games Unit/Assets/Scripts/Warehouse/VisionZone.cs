using System;
using System.Collections.Generic;
using UnityEngine;

namespace WarehouseStealth
{
    /// <summary>
    /// Trigger-based vision cone attached to the rotating camera pivot.
    /// Verifies unobstructed line of sight via raycast so crates, pallets, dumpsters, and walls hide the player.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class VisionZone : MonoBehaviour
    {
        [Header("Zone Balance")]
        [Tooltip("Detection cone length in meters.")]
        [Min(0.5f)]
        [SerializeField] private float visionRange = 9.5f;

        [Tooltip("Horizontal half-angle of the vision cone in degrees.")]
        [Range(5f, 60f)]
        [SerializeField] private float horizontalHalfAngle = 22f;

        [Tooltip("Vertical half-angle of the vision cone in degrees.")]
        [Range(5f, 60f)]
        [SerializeField] private float verticalHalfAngle = 20f;

        [Header("Line of Sight")]
        [Tooltip("Transform used as the raycast origin (defaults to parent camera head).")]
        [SerializeField] private Transform lineOfSightOrigin;

        [Tooltip("Layers considered solid cover/obstacles that block camera vision.")]
        [SerializeField] private LayerMask obstacleLayerMask = ~0;

        [Tooltip("World-space Y height for cover raycasts so waist/chest-high pallets and dumpsters block vision cleanly.")]
        [Min(0.1f)]
        [SerializeField] private float coverRaycastHeight = 0.9f;

        [Tooltip("If enabled, casts 3D rays from the elevated camera lens instead of cover height.")]
        [SerializeField] private bool use3DCameraOrigin;

        [SerializeField] private bool drawDebugRays = true;

        [Header("Visuals")]
        [Tooltip("MeshRenderer visualizing the camera's view cone.")]
        [SerializeField] private MeshRenderer coneRenderer;

        [Tooltip("Optional SpotLight illuminating the viewed area.")]
        [SerializeField] private Light visionSpotLight;

        private readonly HashSet<PlayerController> _playersInside = new();
        private readonly HashSet<PlayerController> _visiblePlayers = new();
        private readonly List<PlayerController> _pruneBuffer = new();
        private readonly RaycastHit[] _raycastHits = new RaycastHit[16];

        private Transform _ownerRoot;
        private bool _isVisionActive = true;

        /// <summary>
        /// Fired when a player inside the zone becomes visible while the camera is active.
        /// </summary>
        public event Action PlayerDetected;

        public bool IsVisionActive => _isVisionActive;
        public bool HasPlayerInside => _playersInside.Count > 0;
        public bool HasVisiblePlayer => _visiblePlayers.Count > 0;

        private void Awake()
        {
            Collider triggerCollider = GetComponent<Collider>();
            triggerCollider.isTrigger = true;

            Rigidbody rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            if (coneRenderer == null)
            {
                coneRenderer = GetComponent<MeshRenderer>();
            }

            if (lineOfSightOrigin == null)
            {
                lineOfSightOrigin = transform.parent != null ? transform.parent : transform;
            }

            SecurityCamera ownerCamera = GetComponentInParent<SecurityCamera>();
            _ownerRoot = ownerCamera != null ? ownerCamera.transform : transform.root;

            ApplyZoneDimensions();
        }

        private void OnValidate()
        {
            ApplyZoneDimensions();
        }

        private void Update()
        {
            if (!_isVisionActive)
            {
                return;
            }

            EvaluateVisibility();
        }

        /// <summary>
        /// Enables or disables detection and cone visuals without destroying the camera.
        /// </summary>
        public void SetVisionActive(bool isActive)
        {
            if (_isVisionActive == isActive)
            {
                return;
            }

            _isVisionActive = isActive;
            UpdateVisuals();

            if (!_isVisionActive)
            {
                _visiblePlayers.Clear();
                return;
            }

            EvaluateVisibility();
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                return;
            }

            if (_playersInside.Add(player) && _isVisionActive)
            {
                CheckPlayerVisibility(player);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if (player == null)
            {
                return;
            }

            _playersInside.Remove(player);
            _visiblePlayers.Remove(player);
        }

        private void EvaluateVisibility()
        {
            PruneInvalidPlayers();
            foreach (PlayerController player in _playersInside)
            {
                CheckPlayerVisibility(player);
            }
        }

        private void CheckPlayerVisibility(PlayerController player)
        {
            if (HasClearLineOfSight(player))
            {
                if (_visiblePlayers.Add(player))
                {
                    PlayerDetected?.Invoke();
                }
            }
            else
            {
                _visiblePlayers.Remove(player);
            }
        }

        private bool HasClearLineOfSight(PlayerController player)
        {
            Vector3 lensPos = lineOfSightOrigin != null ? lineOfSightOrigin.position : transform.position;
            Vector3 origin = use3DCameraOrigin
                ? lensPos
                : new Vector3(lensPos.x, coverRaycastHeight, lensPos.z);

            Vector3 target = use3DCameraOrigin
                ? player.DetectionWorldPosition
                : new Vector3(player.transform.position.x, coverRaycastHeight, player.transform.position.z);

            Vector3 delta = target - origin;
            float distance = delta.magnitude;
            if (distance <= 0.01f)
            {
                return true;
            }

            Vector3 direction = delta / distance;
            float hitDistance = distance;
            bool blocked = TryFindBlockingHit(origin, direction, distance, player, ref hitDistance);
            if (!blocked)
            {
                float reverseHitDistance = distance;
                blocked = TryFindBlockingHit(target, -direction, distance, player, ref reverseHitDistance);
            }

            if (drawDebugRays)
            {
                Color rayColor = blocked ? Color.green : Color.red;
                Debug.DrawLine(origin, origin + direction * hitDistance, rayColor);
            }

            return !blocked;
        }

        private bool TryFindBlockingHit(Vector3 rayOrigin, Vector3 rayDir, float maxDist, PlayerController player, ref float closestHitDist)
        {
            int hitCount = Physics.RaycastNonAlloc(rayOrigin, rayDir, _raycastHits, maxDist, obstacleLayerMask, QueryTriggerInteraction.Ignore);
            bool blocked = false;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _raycastHits[i].collider;
                if (IsIgnoredCollider(col, player))
                {
                    continue;
                }

                if (_raycastHits[i].distance < closestHitDist)
                {
                    closestHitDist = _raycastHits[i].distance;
                    blocked = true;
                }
            }

            return blocked;
        }

        private bool IsIgnoredCollider(Collider col, PlayerController player)
        {
            if (col == null)
            {
                return true;
            }

            // Ignore the camera's own bracket/box colliders and the player's own collider
            if (_ownerRoot != null && col.transform.IsChildOf(_ownerRoot))
            {
                return true;
            }

            return col.GetComponentInParent<PlayerController>() == player;
        }

        private void ApplyZoneDimensions()
        {
            float halfWidth = Mathf.Tan(horizontalHalfAngle * Mathf.Deg2Rad) * visionRange;
            float halfHeight = Mathf.Tan(verticalHalfAngle * Mathf.Deg2Rad) * visionRange;
            transform.localScale = new Vector3(halfWidth, halfHeight, visionRange);

            if (visionSpotLight != null)
            {
                visionSpotLight.range = visionRange * 1.15f;
                visionSpotLight.spotAngle = Mathf.Max(horizontalHalfAngle, verticalHalfAngle) * 2f;
            }
        }

        private void UpdateVisuals()
        {
            if (coneRenderer != null)
            {
                coneRenderer.enabled = _isVisionActive;
            }

            if (visionSpotLight != null)
            {
                visionSpotLight.enabled = _isVisionActive;
            }
        }

        private void PruneInvalidPlayers()
        {
            _pruneBuffer.Clear();
            foreach (PlayerController player in _playersInside)
            {
                if (player == null || !player.gameObject.activeInHierarchy)
                {
                    _pruneBuffer.Add(player);
                }
            }

            for (int i = 0; i < _pruneBuffer.Count; i++)
            {
                _playersInside.Remove(_pruneBuffer[i]);
                _visiblePlayers.Remove(_pruneBuffer[i]);
            }
        }
    }
}
