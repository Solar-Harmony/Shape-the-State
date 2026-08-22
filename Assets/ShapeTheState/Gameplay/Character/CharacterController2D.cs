using UnityEngine;
using UnityEngine.InputSystem;

namespace ShapeTheState.Gameplay.Character;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Animator))]
public class CharacterController2D : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _jumpForce = 11f;
    [SerializeField] private float _crouchSpeedFactor = 0.5f;
    [SerializeField] private float _groundCheckRadius = 0.15f;
    [SerializeField] private Vector2 _groundCheckLocalOffset = new(0.6f, 0.8f);
    [SerializeField] private LayerMask _groundMask = 1;

    private Rigidbody2D _rb;
    private Animator _animator;
    private Transform _groundCheck;
    private float _moveInput;
    private bool _crouchInput;
    private bool _grounded;

    private static readonly int SpeedParam = Animator.StringToHash("Speed");
    private static readonly int GroundedParam = Animator.StringToHash("Grounded");
    private static readonly int CrouchParam = Animator.StringToHash("Crouch");

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _animator = GetComponent<Animator>();
        _groundCheck = new GameObject("GroundCheck").transform;
        _groundCheck.SetParent(transform, false);
        _groundCheck.localPosition = _groundCheckLocalOffset;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        _moveInput = 0f;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed) _moveInput -= 1f;
            if (keyboard.dKey.isPressed) _moveInput += 1f;
            _crouchInput = keyboard.sKey.isPressed;

            if (keyboard.wKey.wasPressedThisFrame && _grounded)
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _jumpForce);
        }

        if (_animator != null)
        {
            _animator.SetFloat(SpeedParam, Mathf.Abs(_moveInput));
            _animator.SetBool(GroundedParam, _grounded);
            _animator.SetBool(CrouchParam, _crouchInput);
        }
    }

    private void FixedUpdate()
    {
        float speed = _crouchInput ? _moveSpeed * _crouchSpeedFactor : _moveSpeed;
        _rb.linearVelocity = new Vector2(_moveInput * speed, _rb.linearVelocity.y);

        _grounded = Physics2D.OverlapCircle(_groundCheck.position, _groundCheckRadius, _groundMask) != null;
    }

    private void OnDrawGizmosSelected()
    {
        if (_groundCheck == null) return;
        Gizmos.color = _grounded ? Color.green : Color.red;
        Gizmos.DrawWireSphere(_groundCheck.position, _groundCheckRadius);
    }
}
