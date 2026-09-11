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

    [Inject] private InputRouter _input;
    [Inject] private CombatControllerConfig _config;

    private bool _grounded;

    private void OnEnable()
    {
        _input.Actions.Player.Disable();
        _input.Actions.Combat.Enable();
    }

    private void OnDisable()
    {
        _input.Actions.Combat.Disable();
    }

    private void FixedUpdate()
    {
        float directionX = _input.Actions.Combat.Move.ReadValue<float>();
        _rigidbody.linearVelocityX = directionX * _config.MovementSpeedBase;

        bool jumpPressed = _input.Actions.Combat.Jump.WasPressedThisFrame();
        if (jumpPressed)
        {
            _rigidbody.linearVelocityY = _config.JumpForce;
        }

        bool crouchHeld = _input.Actions.Combat.Crouch.IsPressed();
        UpdateAnimation(directionX, jumpPressed, crouchHeld);
    }

    private void UpdateAnimation(float directionX, bool jumpPressed, bool crouchHeld)
    {
        if (jumpPressed)
        {
            _animationController.SetState(DuelAnimState.Jump);
            return;
        }

        if (crouchHeld)
        {
            _animationController.SetState(DuelAnimState.Crouch);
            return;
        }

        if (Mathf.Abs(directionX) > 0.01f)
        {
            _animationController.SetState(DuelAnimState.Walk);
            return;
        }

        _animationController.SetState(DuelAnimState.Idle);
    }
}
