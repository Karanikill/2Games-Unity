using UnityEngine;

public class SideScrollerCamera : MonoBehaviour
{
    [Header("Цель")]
    public Transform target;

    [Header("Плавность")]
    [Range(0.01f, 1f)]
    public float smoothTime = 0.15f;

    [Header("Оси следования")]
    public bool followY = false; // Выключи, чтобы камера не дёргалась при прыжках
    public bool followZ = false; // Выключи для строгого 2D-вида сбоку

    [Header("Границы уровня по X")]
    public bool useBoundsX = false;
    public float minX = -30f;
    public float maxX = 10f;

    private Vector3 offset;
    private Vector3 currentVelocity;
    private float fixedY;
    private float fixedZ;

    private void Start()
    {
        if (target == null) return;

        // Запоминаем точный отступ, который ты выставил в редакторе
        offset = transform.position - target.position;
        fixedY = transform.position.y;
        fixedZ = transform.position.z;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPos = target.position + offset;

        if (!followY) desiredPos.y = fixedY;
        if (!followZ) desiredPos.z = fixedZ;

        if (useBoundsX)
        {
            desiredPos.x = Mathf.Clamp(desiredPos.x, minX, maxX);
        }

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref currentVelocity,
            smoothTime
        );
    }
}