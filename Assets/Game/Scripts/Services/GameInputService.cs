using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public sealed class GameInputService : IGameInput, IInitializable, IDisposable
{
    private readonly InputActionMap _playerMap;
    private readonly InputAction _move;

    public GameInputService(InputActionAsset actions)
    {
        _playerMap = actions.FindActionMap("Player", throwIfNotFound: true);
        _move = _playerMap.FindAction("Move", throwIfNotFound: true);
    }

    public Vector2 Move => _move.ReadValue<Vector2>();

    public void Initialize() => _playerMap.Enable();

    public void Dispose() => _playerMap.Disable();
}