using GameInput;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WarehouseStealth
{
    /// <summary>
    /// Controls player turning (A/D or Left Stick X), forward/backward movement (W/S or Left Stick Y)
    /// along the facing direction, crouching (C or Gamepad East, locking movement while crouched),
    /// and drives Idle/Walk/Crouch Animator states.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
        private static readonly int IsCrouchingHash = Animator.StringToHash("IsCrouching");

        [Header("Movement Balance")]
        [Tooltip("Forward/backward movement speed in meters per second.")]
        [Min(0f)]
        [SerializeField] private float moveSpeed = 5f;

        [Tooltip("Turning speed in degrees per second.")]
        [Min(0f)]
        [SerializeField] private float rotationSpeed = 160f;

        [Tooltip("Gravity acceleration applied when airborne.")]
        [SerializeField] private float gravity = -19.62f;

        [Header("Crouch Balance")]
        [Tooltip("If true, pressing Crouch toggles crouch on/off. If false, crouch is held.")]
        [SerializeField] private bool toggleCrouch = true;

        [Min(0.5f)]
        [SerializeField] private float standingHeight = 2.7f;
        [SerializeField] private float standingCenterY = 1.35f;

        [Min(0.5f)]
        [SerializeField] private float crouchHeight = 1.4f;
        [SerializeField] private float crouchCenterY = 0.7f;

        [Header("Animation")]
        [SerializeField] private Animator animator;

        [Header("Input")]
        [Tooltip("Optional InputActionReference for Vector2 Move input. Falls back to InputSystem_Actions.Player.Move.")]
        [SerializeField] private InputActionReference moveActionReference;

        [Tooltip("Optional InputActionReference for Crouch input (C key / Gamepad East). Falls back to InputSystem_Actions.Player.Crouch.")]
        [SerializeField] private InputActionReference crouchActionReference;

        private CharacterController _characterController;
        private InputSystem_Actions _fallbackActions;
        private InputAction _moveAction;
        private InputAction _crouchAction;
        private float _verticalVelocity;
        private bool _isCrouching;

        public bool IsCrouching => _isCrouching;

        public Vector3 DetectionWorldPosition =>
            transform.position + Vector3.up * (_isCrouching ? crouchCenterY : standingCenterY);

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (moveActionReference != null && moveActionReference.action != null)
            {
                _moveAction = moveActionReference.action;
            }

            if (crouchActionReference != null && crouchActionReference.action != null)
            {
                _crouchAction = crouchActionReference.action;
            }

            if (_moveAction == null || _crouchAction == null)
            {
                _fallbackActions = new InputSystem_Actions();
                _moveAction ??= _fallbackActions.Player.Move;
                _crouchAction ??= _fallbackActions.Player.Crouch;
            }

            ApplyCharacterHeight();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            if (_crouchAction != null)
            {
                _crouchAction.performed += HandleCrouchPerformed;
                _crouchAction.canceled += HandleCrouchCanceled;
                _crouchAction.Enable();
            }
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            if (_crouchAction != null)
            {
                _crouchAction.performed -= HandleCrouchPerformed;
                _crouchAction.canceled -= HandleCrouchCanceled;
                _crouchAction.Disable();
            }
        }

        private void OnDestroy()
        {
            _fallbackActions?.Dispose();
        }

        private void Update()
        {
            float turnInput = 0f;
            float forwardInput = 0f;

            // Movement and turning are locked while crouched
            if (!_isCrouching && _moveAction != null)
            {
                Vector2 moveInput = _moveAction.ReadValue<Vector2>();
                turnInput = moveInput.x;
                forwardInput = moveInput.y;

                if (!Mathf.Approximately(turnInput, 0f))
                {
                    transform.Rotate(0f, turnInput * rotationSpeed * Time.deltaTime, 0f, Space.Self);
                }
            }

            if (_characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
            }

            Vector3 moveVelocity = transform.forward * (forwardInput * moveSpeed);
            moveVelocity.y = _verticalVelocity;
            _characterController.Move(moveVelocity * Time.deltaTime);

            UpdateAnimator(turnInput, forwardInput);
        }

        public void SetCrouching(bool crouching)
        {
            if (_isCrouching == crouching)
            {
                return;
            }

            _isCrouching = crouching;
            ApplyCharacterHeight();
        }

        private void HandleCrouchPerformed(InputAction.CallbackContext context)
        {
            SetCrouching(toggleCrouch ? !_isCrouching : true);
        }

        private void HandleCrouchCanceled(InputAction.CallbackContext context)
        {
            if (!toggleCrouch)
            {
                SetCrouching(false);
            }
        }

        private void ApplyCharacterHeight()
        {
            if (_characterController == null)
            {
                return;
            }

            _characterController.height = _isCrouching ? crouchHeight : standingHeight;
            Vector3 center = _characterController.center;
            center.y = _isCrouching ? crouchCenterY : standingCenterY;
            _characterController.center = center;
        }

        private void UpdateAnimator(float turnInput, float forwardInput)
        {
            if (animator == null)
            {
                return;
            }

            bool isWalking = !_isCrouching && (Mathf.Abs(forwardInput) > 0.05f || Mathf.Abs(turnInput) > 0.05f);
            animator.SetBool(IsCrouchingHash, _isCrouching);
            animator.SetBool(IsWalkingHash, isWalking);
        }
    }
}
