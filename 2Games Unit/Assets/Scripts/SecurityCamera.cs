using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class SecurityCamera : MonoBehaviour
{
    [Header("Части объекта")]
    public Transform cameraHead;          // Дочерний объект Camera (который крутится)
    public Transform switchPoint;         // Щиток или объект Light, к которому подходим нажать F
    public Renderer coneRenderer;         // Полупрозрачный 3D-конус света (с Is Trigger)
    public Light spotLight;               // Прожектор Spot Light (необязательно)

    [Header("Лампочка на щитке")]
    public Renderer indicatorRenderer;    // Объект Light (меш лампочки)
    public Light indicatorPointLight;     // Небольшой Point Light у лампочки (необязательно)

    [Header("Вращение камеры")]
    public float sweepAngle = 45f;
    public float sweepSpeed = 1.2f;
    public Vector3 sweepAxis = Vector3.up; // Если крутится не туда — поменяй ось (например, X или Z)
    public Vector3 disabledTilt = new Vector3(35f, 0f, 0f); // Наклон «выключенной» камеры

    [Header("Тревога и откат")]
    public float alarmDuration = 5f;      // Сколько секунд мигает и орёт сигнализация
    public float resetDelay = 0.35f;      // Короткая пауза перед телепортом, чтобы игрок увидел вспышку
    public float blinkSpeed = 8f;

    [Header("Отключение по F")]
    public float interactDistance = 2.5f;
    public GameObject interactPrompt;     // Необязательно: UI-подсказка «[F] Отключить»

    [Header("Цвета")]
    public Color normalConeColor = new Color(1f, 0.95f, 0.7f, 0.2f);
    public Color alertConeColor = new Color(1f, 0.1f, 0.1f, 0.45f);
    public Color normalBulbColor = Color.green;
    public Color alertBulbColor = Color.red;

    [Header("Звуки (добавишь позже)")]
    public AudioClip alarmClip;
    public AudioClip wireCutClip;

    private AudioSource audioSource;
    private PlayerStealth player;
    private PlayerStealth playerInCone;
    private Material indicatorMat;

    private Quaternion startHeadRot;
    private Quaternion disabledHeadRot;

    private float alarmTimer;
    private bool isDisabled;
    private bool isResetting;

    private void Awake()
    {
        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    private void Start()
    {
        player = FindFirstObjectByType<PlayerStealth>();

        if (cameraHead == null) cameraHead = transform;
        if (switchPoint == null) switchPoint = transform;

        startHeadRot = cameraHead.localRotation;
        disabledHeadRot = startHeadRot * Quaternion.Euler(disabledTilt);

        if (indicatorRenderer != null)
        {
            indicatorMat = indicatorRenderer.material;
            indicatorMat.EnableKeyword("_EMISSION");
        }

        if (interactPrompt != null) interactPrompt.SetActive(false);

        ApplyNormalVisuals();
    }

    private void Update()
    {
        // Если камера отключена — просто плавно опускаем её вниз
        if (isDisabled)
        {
            cameraHead.localRotation = Quaternion.Slerp(
                cameraHead.localRotation,
                disabledHeadRot,
                Time.deltaTime * 5f
            );
            return;
        }

        // 1. Вращение камеры
        if (sweepAngle > 0f)
        {
            float angle = Mathf.Sin(Time.time * sweepSpeed) * sweepAngle;
            cameraHead.localRotation = Quaternion.AngleAxis(angle, sweepAxis) * startHeadRot;
        }

        // 2. Проверка, попался ли игрок в свет вне укрытия
        if (!isResetting && playerInCone != null && !playerInCone.IsHidden)
        {
            TriggerAlarm(playerInCone);
        }

        // 3. Таймер 5-секундной сигнализации и мигание лампочки
        if (alarmTimer > 0f)
        {
            alarmTimer -= Time.deltaTime;
            bool blinkOn = Mathf.Sin(Time.time * blinkSpeed * Mathf.PI) > 0f;
            SetBulbState(blinkOn ? alertBulbColor : Color.black, blinkOn ? 2.5f : 0f);

            if (alarmTimer <= 0f)
            {
                StopAlarm();
            }
        }

        // 4. Отключение камеры у щитка по кнопке F (или X на геймпаде)
        HandleDisableInput();
    }

    private void HandleDisableInput()
    {
        if (player == null) return;

        float dist = Vector3.Distance(player.transform.position, switchPoint.position);
        bool canInteract = dist <= interactDistance;

        if (interactPrompt != null && interactPrompt.activeSelf != canInteract)
        {
            interactPrompt.SetActive(canInteract);
        }

        bool fPressed = Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
        bool gamepadPressed = Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame;

        if (canInteract && (fPressed || gamepadPressed))
        {
            DisableCamera();
        }
    }

    private void TriggerAlarm(PlayerStealth caughtPlayer)
    {
        alarmTimer = alarmDuration;
        playerInCone = null;

        if (coneRenderer != null) coneRenderer.material.color = alertConeColor;
        if (spotLight != null) spotLight.color = alertBulbColor;

        if (alarmClip != null && !audioSource.isPlaying)
        {
            audioSource.clip = alarmClip;
            audioSource.loop = true;
            audioSource.Play();
        }

        StartCoroutine(ResetPlayerRoutine(caughtPlayer));
    }

    private IEnumerator ResetPlayerRoutine(PlayerStealth caughtPlayer)
    {
        isResetting = true;
        yield return new WaitForSeconds(resetDelay);
        caughtPlayer.RespawnToStart();
        isResetting = false;
    }

    private void StopAlarm()
    {
        if (audioSource.isPlaying && audioSource.clip == alarmClip)
        {
            audioSource.Stop();
        }

        if (!isDisabled)
        {
            ApplyNormalVisuals();
        }
    }

    private void DisableCamera()
    {
        isDisabled = true;
        alarmTimer = 0f;
        playerInCone = null;

        if (audioSource.isPlaying) audioSource.Stop();
        if (wireCutClip != null) audioSource.PlayOneShot(wireCutClip);

        if (coneRenderer != null) coneRenderer.gameObject.SetActive(false);
        if (spotLight != null) spotLight.enabled = false;
        if (interactPrompt != null) interactPrompt.SetActive(false);

        SetBulbState(new Color(0.15f, 0.15f, 0.15f), 0f);
    }

    private void ApplyNormalVisuals()
    {
        if (coneRenderer != null) coneRenderer.material.color = normalConeColor;
        if (spotLight != null) spotLight.color = normalConeColor;
        SetBulbState(normalBulbColor, 1.2f);
    }

    private void SetBulbState(Color color, float emissionIntensity)
    {
        if (indicatorMat != null)
        {
            indicatorMat.SetColor("_BaseColor", color);
            indicatorMat.SetColor("_EmissionColor", color * emissionIntensity);
        }

        if (indicatorPointLight != null)
        {
            indicatorPointLight.enabled = emissionIntensity > 0f;
            indicatorPointLight.color = color;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isDisabled) return;
        if (other.TryGetComponent(out PlayerStealth stealth))
        {
            playerInCone = stealth;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out PlayerStealth stealth) && stealth == playerInCone)
        {
            playerInCone = null;
        }
    }
}