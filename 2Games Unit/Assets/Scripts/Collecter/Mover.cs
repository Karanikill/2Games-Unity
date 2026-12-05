using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Mover : MonoBehaviour
{
    private const float MinimumInputSqrMagnitude = 0.01f;
    private const float DefaultSpeedMultiplier = 1f;
    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");

    [Header("Связи")]
    [SerializeField] private Round _round;
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _dashAction;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private Animator _animator;

    [Header("Баланс движения")]
    [SerializeField] private float _moveSpeed = 6f;
    [SerializeField] private float _rotationSpeed = 720f;

    [Header("Баланс рывка")]
    [SerializeField] private float _dashSpeed = 18f;
    [SerializeField] private float _dashDuration = 0.15f;
    [SerializeField] private float _dashCooldown = 2f;

    private Rigidbody _rigidbody;
    private Vector2 _moveInput;
    private Vector3 _dashDirection;
    private float _speedMultiplier = DefaultSpeedMultiplier;
    private float _dashCooldownRemaining;
    private float _speedBoostRemaining;
    private bool _isControlEnabled = true;
    private bool _isDashing;
    private bool _canDash = true;
    private Coroutine _dashCoroutine;
    private Coroutine _speedBoostCoroutine;

    public bool IsControlEnabled => _isControlEnabled;
    public bool CanDash => _canDash;
    public bool IsDashing => _isDashing;
    public float CurrentSpeedMultiplier => _speedMultiplier;
    public float DashCooldownDuration => _dashCooldown;
    public float DashCooldownRemaining => _dashCooldownRemaining;
    public float SpeedBoostRemaining => _speedBoostRemaining;

    public float CurrentHorizontalSpeed
    {
        get
        {
            Vector3 velocity = _rigidbody.linearVelocity;
            return new Vector2(velocity.x, velocity.z).magnitude;
        }
    }

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }
    }

    private void OnEnable()
    {
        if (_moveAction != null && _moveAction.action != null)
        {
            _moveAction.action.Enable();
        }

        if (_dashAction != null && _dashAction.action != null)
        {
            _dashAction.action.Enable();
            _dashAction.action.performed += HandleDashInput;
        }

        if (_round != null)
        {
            _round.RoundEnded += DisableControl;
        }
    }

    private void OnDisable()
    {
        if (_moveAction != null && _moveAction.action != null)
        {
            _moveAction.action.Disable();
        }

        if (_dashAction != null && _dashAction.action != null)
        {
            _dashAction.action.performed -= HandleDashInput;
            _dashAction.action.Disable();
        }

        if (_round != null)
        {
            _round.RoundEnded -= DisableControl;
        }

        StopActiveCoroutines();
    }

    private void Update()
    {
        if (!_isControlEnabled)
        {
            UpdateAnimator(false);
            return;
        }

        _moveInput = _moveAction != null && _moveAction.action != null
            ? _moveAction.action.ReadValue<Vector2>()
            : Vector2.zero;

        bool isMoving = _isDashing || _moveInput.sqrMagnitude > MinimumInputSqrMagnitude;
        UpdateAnimator(isMoving);
    }

    private void FixedUpdate()
    {
        if (!_isControlEnabled)
        {
            return;
        }

        if (_isDashing)
        {
            RotateTowards(_dashDirection);
            ApplyHorizontalVelocity(_dashDirection * _dashSpeed);
            return;
        }

        Vector3 movementDirection = GetCameraRelativeDirection(_moveInput);

        if (movementDirection.sqrMagnitude > MinimumInputSqrMagnitude)
        {
            RotateTowards(movementDirection);
            ApplyHorizontalVelocity(movementDirection * (_moveSpeed * _speedMultiplier));
        }
        else
        {
            ApplyHorizontalVelocity(Vector3.zero);
        }
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        if (!_isControlEnabled)
        {
            return;
        }

        if (_speedBoostCoroutine != null)
        {
            StopCoroutine(_speedBoostCoroutine);
            _speedBoostCoroutine = null;
        }

        _speedBoostCoroutine = StartCoroutine(RunSpeedBoost(multiplier, duration));
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude <= MinimumInputSqrMagnitude)
        {
            return Vector3.zero;
        }

        Transform cam = _cameraTransform != null
            ? _cameraTransform
            : (Camera.main != null ? Camera.main.transform : null);

        if (cam == null)
        {
            return new Vector3(input.x, 0f, input.y).normalized;
        }

        Vector3 camForward = cam.forward;
        camForward.y = 0f;
        camForward.Normalize();

        Vector3 camRight = cam.right;
        camRight.y = 0f;
        camRight.Normalize();

        Vector3 direction = camForward * input.y + camRight * input.x;
        return direction.sqrMagnitude > MinimumInputSqrMagnitude ? direction.normalized : Vector3.zero;
    }

    private void HandleDashInput(InputAction.CallbackContext context)
    {
        if (!_isControlEnabled || !_canDash)
        {
            return;
        }

        _dashCoroutine = StartCoroutine(PerformDash());
    }

    private void DisableControl()
    {
        _isControlEnabled = false;
        _moveInput = Vector2.zero;
        _isDashing = false;
        StopActiveCoroutines();
        ApplyHorizontalVelocity(Vector3.zero);
        UpdateAnimator(false);
    }

    private void RotateTowards(Vector3 direction)
    {
        if (direction.sqrMagnitude <= MinimumInputSqrMagnitude)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        Quaternion nextRotation = Quaternion.RotateTowards(
            _rigidbody.rotation,
            targetRotation,
            _rotationSpeed * Time.fixedDeltaTime);
        _rigidbody.MoveRotation(nextRotation);
    }

    private void ApplyHorizontalVelocity(Vector3 horizontalVelocity)
    {
        _rigidbody.linearVelocity = new Vector3(
            horizontalVelocity.x,
            _rigidbody.linearVelocity.y,
            horizontalVelocity.z);
    }

    private void UpdateAnimator(bool isWalking)
    {
        if (_animator != null)
        {
            _animator.SetBool(IsWalkingHash, isWalking);
        }
    }

    private IEnumerator PerformDash()
    {
        _canDash = false;
        _isDashing = true;

        Vector3 inputDirection = GetCameraRelativeDirection(_moveInput);
        _dashDirection = inputDirection.sqrMagnitude > MinimumInputSqrMagnitude
            ? inputDirection
            : transform.forward;

        RotateTowards(_dashDirection);
        yield return new WaitForSeconds(_dashDuration);

        _isDashing = false;
        _dashCooldownRemaining = _dashCooldown;
        while (_dashCooldownRemaining > 0f)
        {
            yield return null;
            _dashCooldownRemaining = Mathf.Max(0f, _dashCooldownRemaining - Time.deltaTime);
        }

        _canDash = true;
        _dashCoroutine = null;
    }

    private IEnumerator RunSpeedBoost(float multiplier, float duration)
    {
        _speedMultiplier = multiplier;
        _speedBoostRemaining = duration;
        while (_speedBoostRemaining > 0f)
        {
            yield return null;
            _speedBoostRemaining = Mathf.Max(0f, _speedBoostRemaining - Time.deltaTime);
        }

        _speedMultiplier = DefaultSpeedMultiplier;
        _speedBoostCoroutine = null;
    }

    private void StopActiveCoroutines()
    {
        if (_dashCoroutine != null)
        {
            StopCoroutine(_dashCoroutine);
            _dashCoroutine = null;
        }
        _dashCooldownRemaining = 0f;

        if (_speedBoostCoroutine != null)
        {
            StopCoroutine(_speedBoostCoroutine);
            _speedBoostCoroutine = null;
            _speedMultiplier = DefaultSpeedMultiplier;
        }
        _speedBoostRemaining = 0f;
    }
}
