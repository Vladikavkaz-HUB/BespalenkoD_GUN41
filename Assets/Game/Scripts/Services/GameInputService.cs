using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public sealed class GameInputService : IGameInput, IInitializable, IDisposable
{
    private readonly InputActionMap _playerMap;
    private readonly InputAction _move;
    private readonly InputAction _look;
    private readonly InputAction _aim;
    private readonly InputAction _fire;
    private readonly InputAction _reload;
    private readonly InputAction _captureCursor;
    private readonly InputAction _releaseCursor;

    public GameInputService(InputActionAsset actions)
    {
        _playerMap = actions.FindActionMap("Player", throwIfNotFound: true);
        _move = _playerMap.FindAction("Move", throwIfNotFound: true);
        _look = _playerMap.FindAction("Look", throwIfNotFound: true);
        _aim = _playerMap.FindAction("Aim", throwIfNotFound: true);
        _fire = _playerMap.FindAction("Fire", throwIfNotFound: true);
        _reload = _playerMap.FindAction("Reload", throwIfNotFound: true);
        _captureCursor = _playerMap.FindAction("CaptureCursor", throwIfNotFound: true);
        _releaseCursor = _playerMap.FindAction("ReleaseCursor", throwIfNotFound: true);
    }

    public Vector2 Move => _move.ReadValue<Vector2>();
    public Vector2 Look => _look.ReadValue<Vector2>();
    public bool FirePressed => _fire.WasPressedThisFrame();
    public bool ReloadPressed => _reload.WasPressedThisFrame();
    public bool IsAiming => Cursor.lockState == CursorLockMode.Locked && _aim.IsPressed();
    public bool CaptureCursorPressed => _captureCursor.WasPressedThisFrame();
    public bool ReleaseCursorPressed => _releaseCursor.WasPressedThisFrame();

    public void Initialize() => _playerMap.Enable();

    public void Dispose() => _playerMap.Disable();
}