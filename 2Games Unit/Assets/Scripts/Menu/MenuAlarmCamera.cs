using UnityEngine;

/// <summary>
/// Decorative security camera behavior for the Main Menu background:
/// gently sweeps toward the characters and flashes its alarm bulb and lights red.
/// </summary>
public class MenuAlarmCamera : MonoBehaviour
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Parts")]
    [SerializeField] private Transform _cameraHead;
    [SerializeField] private Renderer _indicatorRenderer;
    [SerializeField] private Light _bulbPointLight;
    [SerializeField] private Light _alarmSpotLight;

    [Header("Sweep")]
    [Min(0f)]
    [SerializeField] private float _sweepAngle = 10f;
    [Min(0f)]
    [SerializeField] private float _sweepSpeed = 0.9f;

    [Header("Red Alarm Blink")]
    [SerializeField] private Color _alarmColor = Color.red;
    [Min(0.1f)]
    [SerializeField] private float _blinkSpeed = 4f;
    [Min(0f)]
    [SerializeField] private float _emissionIntensity = 3.5f;
    [SerializeField] private float _phaseOffset;

    private Quaternion _startHeadRotation;
    private Material _indicatorMaterial;
    private float _basePointIntensity;
    private float _baseSpotIntensity;

    private void Awake()
    {
        if (_cameraHead == null)
        {
            _cameraHead = transform;
        }

        _startHeadRotation = _cameraHead.localRotation;

        if (_indicatorRenderer != null)
        {
            _indicatorMaterial = _indicatorRenderer.material;
            _indicatorMaterial.EnableKeyword("_EMISSION");
        }

        if (_bulbPointLight != null)
        {
            _basePointIntensity = _bulbPointLight.intensity;
            _bulbPointLight.color = _alarmColor;
        }

        if (_alarmSpotLight != null)
        {
            _baseSpotIntensity = _alarmSpotLight.intensity;
            _alarmSpotLight.color = _alarmColor;
        }
    }

    private void Update()
    {
        if (_sweepAngle > 0f && _cameraHead != null)
        {
            float angle = Mathf.Sin(Time.time * _sweepSpeed + _phaseOffset) * _sweepAngle;
            _cameraHead.localRotation = Quaternion.AngleAxis(angle, Vector3.up) * _startHeadRotation;
        }

        bool isLit = Mathf.Sin((Time.time + _phaseOffset) * _blinkSpeed * Mathf.PI) > 0f;
        ApplyBlinkState(isLit);
    }

    private void ApplyBlinkState(bool isLit)
    {
        if (_indicatorMaterial != null)
        {
            Color color = isLit ? _alarmColor : new Color(0.18f, 0.02f, 0.02f, 1f);
            _indicatorMaterial.SetColor(BaseColorId, color);
            _indicatorMaterial.SetColor(EmissionColorId, isLit ? _alarmColor * _emissionIntensity : Color.black);
        }

        if (_bulbPointLight != null)
        {
            _bulbPointLight.enabled = isLit;
            _bulbPointLight.intensity = isLit ? _basePointIntensity : 0f;
        }

        if (_alarmSpotLight != null)
        {
            _alarmSpotLight.enabled = isLit;
            _alarmSpotLight.intensity = isLit ? _baseSpotIntensity : 0f;
        }
    }
}
