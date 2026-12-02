using UnityEngine;

namespace WarehouseStealth
{
    /// <summary>
    /// Smoothly follows the player along the warehouse corridor so the player, obstacles,
    /// security cameras, vision cones, and alarm lamps stay clearly visible.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;

        [Header("Framing")]
        [SerializeField] private Vector3 positionOffset = new(0f, 6.2f, 10.5f);
        [SerializeField] private Vector3 lookAtOffset = new(0f, 1.5f, -1.0f);

        [Header("Smoothing")]
        [Min(0f)]
        [SerializeField] private float smoothTime = 0.15f;

        private Vector3 _velocity;

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = new Vector3(
                target.position.x + positionOffset.x,
                positionOffset.y,
                positionOffset.z);

            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref _velocity, smoothTime);

            Vector3 lookTarget = new Vector3(
                transform.position.x + lookAtOffset.x,
                lookAtOffset.y,
                lookAtOffset.z);

            transform.LookAt(lookTarget);
        }
    }
}
