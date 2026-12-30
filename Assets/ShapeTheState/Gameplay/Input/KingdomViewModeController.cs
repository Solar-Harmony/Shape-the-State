using System;
using ShapeTheState.Gameplay.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

namespace ShapeTheState.Gameplay;

public class KingdomViewModeController : IInitializable, IDisposable
{
    [Inject] private InputRouter _input;
    [Inject] private KingdomViewModeService _service;

    public void Initialize()
    {
        _input.Actions.Player.ToggleKingdomView.performed += OnToggleKingdomView;
    }

    public void Dispose()
    {
        _input.Actions.Player.ToggleKingdomView.performed -= OnToggleKingdomView;
    }

    private void OnToggleKingdomView(InputAction.CallbackContext ctx)
    {
        _service.HandleScrollInput(ctx.ReadValue<Vector2>());
    }
}
