using System;
using System.Collections;
using UnityEngine;

public class Beer : MonoBehaviour
{
    private const float ZeroDuration = 0f;

    [Header("Награда")]
    [SerializeField] private int _scoreValue = 10;
    [SerializeField] private bool _grantsSpeedBoost;
    [SerializeField] private float _speedBoostMultiplier = 1.6f;
    [SerializeField] private float _speedBoostDuration = 5f;

    [Header("Анимация и время жизни")]
    [SerializeField] private float _growDuration = 0.5f;
    [SerializeField] private float _rotationSpeed = 90f;
    [SerializeField] private float _lifetime = 8f;
    [SerializeField] private float _blinkWarningDuration = 2f;
    [SerializeField] private float _blinkInterval = 0.15f;

    private Renderer[] _renderers;
    private Vector3 _targetScale;
    private Coroutine _lifecycleCoroutine;
    private bool _isDisappeared;

    public event Action<Beer> Disappeared;

    public int ScoreValue => _scoreValue;
    public bool GrantsSpeedBoost => _grantsSpeedBoost;
    public float SpeedBoostMultiplier => _speedBoostMultiplier;
    public float SpeedBoostDuration => _speedBoostDuration;

    private void Awake()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _targetScale = transform.localScale;
        transform.localScale = Vector3.zero;
    }

    private void Start()
    {
        _lifecycleCoroutine = StartCoroutine(RunLifecycle());
    }

    private void OnDisable()
    {
        if (_lifecycleCoroutine != null)
        {
            StopCoroutine(_lifecycleCoroutine);
            _lifecycleCoroutine = null;
        }
    }

    private void Update()
    {
        transform.Rotate(Vector3.up, _rotationSpeed * Time.deltaTime, Space.World);
    }

    public bool TryCollect()
    {
        if (_isDisappeared)
        {
            return false;
        }

        if (_lifecycleCoroutine != null)
        {
            StopCoroutine(_lifecycleCoroutine);
            _lifecycleCoroutine = null;
        }

        Disappear();
        return true;
    }

    private IEnumerator RunLifecycle()
    {
        yield return GrowToTargetScale();

        float idleDuration = Mathf.Max(ZeroDuration, _lifetime - _growDuration - _blinkWarningDuration);

        if (idleDuration > ZeroDuration)
        {
            yield return new WaitForSeconds(idleDuration);
        }

        yield return BlinkBeforeDisappearing();

        _lifecycleCoroutine = null;
        Disappear();
    }

    private IEnumerator GrowToTargetScale()
    {
        float elapsedTime = ZeroDuration;

        while (elapsedTime < _growDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsedTime / _growDuration);
            transform.localScale = Vector3.Lerp(Vector3.zero, _targetScale, progress);
            yield return null;
        }

        transform.localScale = _targetScale;
    }

    private IEnumerator BlinkBeforeDisappearing()
    {
        float elapsedTime = ZeroDuration;
        bool isVisible = true;
        WaitForSeconds blinkWait = new WaitForSeconds(_blinkInterval);

        while (elapsedTime < _blinkWarningDuration)
        {
            isVisible = !isVisible;
            SetRenderersVisible(isVisible);
            yield return blinkWait;
            elapsedTime += _blinkInterval;
        }
    }

    private void SetRenderersVisible(bool isVisible)
    {
        for (int index = 0; index < _renderers.Length; index++)
        {
            _renderers[index].enabled = isVisible;
        }
    }

    private void Disappear()
    {
        if (_isDisappeared)
        {
            return;
        }

        _isDisappeared = true;
        Disappeared?.Invoke(this);
        Destroy(gameObject);
    }
}