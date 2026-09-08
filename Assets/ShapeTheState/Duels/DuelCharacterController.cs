using ShapeTheState.Gameplay.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace ShapeTheState.Duels;

/// <summary>
/// Locomotion + combat impulse driver for the hybrid puppet.
/// The main body Rigidbody2D (Physics Root) is always the locomotion body while alive. The
/// animation controller plays clips, and the puppet rig releases limb chains into physics on
/// knockdown / collapse. Impulses are additive: they push the body while the clip keeps playing.
/// </summary>
[DisallowMultipleComponent]
public class DuelCharacterController : MonoBehaviour
{
    [SerializeField] private Rigidbody2D _rigidbody;
    [SerializeField] private DuelAnimationController _animationController;
    [SerializeField] private DuelPuppetRig _puppetRig;

    [SerializeField, Range(0f, 10f)] private float _groundCheckDistance = 0.15f;
    [SerializeField] private LayerMask _groundMask = 1;

    [Inject] private InputRouter _input;
    [Inject] private CombatControllerConfig _config;

    private bool _grounded;

    private void OnEnable()
    {
        if (_input == null)
            return;

        _input.Actions.Player.Disable();
        _input.Actions.Combat.Enable();
    }

    private void OnDisable()
    {
        if (_input == null)
            return;

        _input.Actions.Combat.Disable();
    }

    private void FixedUpdate()
    {
        if (_rigidbody == null || _puppetRig.IsCollapsed)
            return;

        _grounded = CheckGrounded();

        float directionX = _input.Actions.Combat.Move.ReadValue<float>();
        _rigidbody.linearVelocityX = directionX * _config.MovementSpeedBase;

        bool jumpPressed = _input.Actions.Combat.Jump.WasPressedThisFrame();
        if (jumpPressed && _grounded)
        {
            _rigidbody.linearVelocityY = _config.JumpForce;
        }

        UpdateAnimation(directionX, jumpPressed);
    }

    /// <summary>Additive impulse on the whole body (knockback / hit while the clip keeps playing).</summary>
    public void ApplyImpulse(Vector2 impulse)
    {
        if (_rigidbody == null)
            return;

        _rigidbody.AddForce(impulse, ForceMode2D.Impulse);
    }

    public void ApplyImpulse(Vector2 impulse, Vector2 worldPoint)
    {
        if (_rigidbody == null)
            return;

        _rigidbody.AddForceAtPosition(impulse, worldPoint, ForceMode2D.Impulse);
    }

    private void UpdateAnimation(float directionX, bool jumpPressed)
    {
        if (_animationController == null)
            return;

        if (jumpPressed)
        {
            _animationController.SetState(DuelAnimState.Jump);
            return;
        }

        if (Mathf.Abs(directionX) > 0.01f)
        {
            _animationController.SetState(DuelAnimState.Walk);
            return;
        }

        _animationController.SetState(DuelAnimState.Idle);
    }

    private bool CheckGrounded()
    {
        if (_rigidbody == null)
            return false;

        Vector2 origin = _rigidbody.position + Vector2.down * 0.02f;
        RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, _groundCheckDistance, _groundMask);
        return hit.collider != null;
    }
}
