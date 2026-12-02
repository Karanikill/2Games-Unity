using UnityEngine;

namespace WarehouseStealth
{
    /// <summary>
    /// Signal lamp that subscribes to a SecurityCamera's PlayerDetected event.
    /// Blinks red for a configurable duration on detection, cleanly restarting if re-triggered,
    /// and returns to a calm color afterward.
    /// </summary>
    public class AlarmLamp : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Alarm Source")]
        [Tooltip("SecurityCamera whose PlayerDetected event this lamp subscribes to.")]
        [SerializeField] private SecurityCamera securityCamera;

        [Header("Alarm Balance")]
        [Tooltip("Total duration of the blinking alarm state in seconds.")]
        [Min(0.1f)]
        [SerializeField] private float alarmDuration = 4f;

        [Tooltip("Blink frequency in cycles per second (Hz).")]
        [Min(0.2f)]
        [SerializeField] private float blinkFrequency = 3f;

        [Header("Appearance")]
        [Tooltip("Lamp color when no alarm is active.")]
        [SerializeField] private Color calmColor = new(0.15f, 0.85f, 0.3f, 1f);

        [Tooltip("Lamp color during the bright phase of an alarm.")]
        [SerializeField] private Color alarmColor = Color.red;

        [Tooltip("Lamp color during the dim phase of an alarm blink.")]
        [SerializeField] private Color alarmDimColor = new(0.2f, 0.02f, 0.02f, 1f);

        [Tooltip("Emission intensity multiplier in calm state.")]
        [Min(0f)]
        [SerializeField] private float calmEmissionIntensity = 0.6f;

        [Tooltip("Emission intensity multiplier in bright alarm state.")]
        [Min(0f)]
        [SerializeField] private float alarmEmissionIntensity = 3.5f;

        [Header("Components")]
        [Tooltip("MeshRenderer of the lamp bulb.")]
        [SerializeField] private Renderer lampRenderer;

        [Tooltip("Optional Unity PointLight for casting colored light on nearby surfaces.")]
        [SerializeField] private Light pointLight;

        [SerializeField] private float calmLightIntensity = 0.4f;
        [SerializeField] private float alarmLightIntensity = 6f;

        private MaterialPropertyBlock _propertyBlock;
        private bool _isAlarmActive;
        private bool _isBlinkLit;
        private float _alarmRemaining;
        private float _blinkTimer;

        public bool IsAlarmActive => _isAlarmActive;
        public float AlarmTimeRemaining => _alarmRemaining;

        private void Awake()
        {
            if (securityCamera == null)
            {
                securityCamera = GetComponentInParent<SecurityCamera>();
            }

            if (lampRenderer == null)
            {
                lampRenderer = GetComponent<Renderer>();
            }

            if (pointLight == null)
            {
                pointLight = GetComponentInChildren<Light>();
            }

            _propertyBlock = new MaterialPropertyBlock();

            if (lampRenderer != null && lampRenderer.sharedMaterial != null)
            {
                lampRenderer.material.EnableKeyword("_EMISSION");
            }

            ApplyCalmState();
        }

        private void OnEnable()
        {
            if (securityCamera != null)
            {
                securityCamera.PlayerDetected += HandlePlayerDetected;
            }
        }

        private void OnDisable()
        {
            if (securityCamera != null)
            {
                securityCamera.PlayerDetected -= HandlePlayerDetected;
            }
        }

        private void Update()
        {
            if (!_isAlarmActive)
            {
                return;
            }

            _alarmRemaining -= Time.deltaTime;
            if (_alarmRemaining <= 0f)
            {
                ApplyCalmState();
                return;
            }

            float halfPeriod = 0.5f / Mathf.Max(0.2f, blinkFrequency);
            _blinkTimer += Time.deltaTime;
            if (_blinkTimer >= halfPeriod)
            {
                _blinkTimer -= halfPeriod;
                _isBlinkLit = !_isBlinkLit;
                ApplyBlinkPhase(_isBlinkLit);
            }
        }

        private void HandlePlayerDetected()
        {
            _alarmRemaining = alarmDuration;
            _blinkTimer = 0f;
            _isAlarmActive = true;
            _isBlinkLit = true;
            ApplyBlinkPhase(true);
        }

        private void ApplyCalmState()
        {
            _isAlarmActive = false;
            _alarmRemaining = 0f;
            _blinkTimer = 0f;
            _isBlinkLit = false;
            ApplyVisualState(calmColor, calmEmissionIntensity, calmLightIntensity);
        }

        private void ApplyBlinkPhase(bool lit)
        {
            if (lit)
            {
                ApplyVisualState(alarmColor, alarmEmissionIntensity, alarmLightIntensity);
            }
            else
            {
                ApplyVisualState(alarmDimColor, 0f, 0f);
            }
        }

        private void ApplyVisualState(Color baseColor, float emissionIntensity, float lightIntensity)
        {
            if (lampRenderer != null)
            {
                lampRenderer.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, baseColor);
                _propertyBlock.SetColor(ColorId, baseColor);
                _propertyBlock.SetColor(EmissionColorId, baseColor * emissionIntensity);
                lampRenderer.SetPropertyBlock(_propertyBlock);
            }

            if (pointLight != null)
            {
                pointLight.color = baseColor;
                pointLight.intensity = lightIntensity;
                pointLight.enabled = lightIntensity > 0f;
            }
        }
    }
}
