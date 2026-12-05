using UnityEngine;

public class PlayerStealth : MonoBehaviour
{
    [Header("Точка отката (необязательно)")]
    public Transform respawnPoint; // Если оставить пустым, вернёт туда, где персонаж стоял на старте

    private CharacterController controller;
    private Vector3 startPos;
    private Quaternion startRot;
    private int safeZoneCount = 0;

    public bool IsHidden => safeZoneCount > 0;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }

    private void Start()
    {
        startPos = transform.position;
        startRot = transform.rotation;
    }

    public void RespawnToStart()
    {
        Vector3 targetPos = respawnPoint != null ? respawnPoint.position : startPos;
        Quaternion targetRot = respawnPoint != null ? respawnPoint.rotation : startRot;

        // CharacterController нужно на кадр выключить, иначе он не даст телепортировать объект
        if (controller != null) controller.enabled = false;
        transform.SetPositionAndRotation(targetPos, targetRot);
        if (controller != null) controller.enabled = true;

        safeZoneCount = 0;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("SafeZone"))
        {
            safeZoneCount++;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("SafeZone"))
        {
            safeZoneCount = Mathf.Max(0, safeZoneCount - 1);
        }
    }
}