using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public sealed class GameInputService : IGameInput, IInitializable, IDisposable
{
    private readonly InputActionMap _playerMap;
    private readonly InputAction _jump;
    private readonly InputAction _sprint;
    private readonly InputAction _crouch;
    private readonly InputAction _map;
    private readonly InputAction _move;
    private readonly InputAction _look;
    private readonly InputAction _aim;
    private readonly InputAction _fire;
    private readonly InputAction _reload;
    private readonly InputAction _melee;
    private readonly InputAction[] _slots = new InputAction[5];
    private readonly InputAction _captureCursor;
    private readonly InputAction _releaseCursor;

    public GameInputService(InputActionAsset actions)
    {
        _playerMap = actions.FindActionMap("Player", throwIfNotFound: true);
        _jump = _playerMap.FindAction("Jump", throwIfNotFound: true);
        _sprint = _playerMap.FindAction("Sprint", throwIfNotFound: true);
        _crouch = _playerMap.FindAction("Crouch", throwIfNotFound: true);
        _map = _playerMap.FindAction("Map", throwIfNotFound: true);
        _move = _playerMap.FindAction("Move", throwIfNotFound: true);
        _look = _playerMap.FindAction("Look", throwIfNotFound: true);
        _aim = _playerMap.FindAction("Aim", throwIfNotFound: true);
        _fire = _playerMap.FindAction("Fire", throwIfNotFound: true);
        _melee = _playerMap.FindAction("Melee", throwIfNotFound: true);
        for (int i = 0; i < _slots.Length; i++)
            _slots[i] = _playerMap.FindAction($"Weapon{i + 1}", throwIfNotFound: true);
        _reload = _playerMap.FindAction("Reload", throwIfNotFound: true);
        _captureCursor = _playerMap.FindAction("CaptureCursor", throwIfNotFound: true);
        _releaseCursor = _playerMap.FindAction("ReleaseCursor", throwIfNotFound: true);
    }

    public bool JumpPressed => _jump.WasPressedThisFrame();
    public bool SprintHeld => _sprint.IsPressed();
    public bool CrouchHeld => _crouch.IsPressed();
    public bool MapPressed => _map.WasPressedThisFrame();
    public Vector2 Move => _move.ReadValue<Vector2>();
    public Vector2 Look => _look.ReadValue<Vector2>();
    public bool MeleePressed => _melee.WasPressedThisFrame();
    public int WeaponSlot => Array.FindIndex(_slots, SlotPressed);

    private static bool SlotPressed(InputAction action) => action.WasPressedThisFrame();

    public bool FirePressed => _fire.WasPressedThisFrame();
    public bool ReloadPressed => _reload.WasPressedThisFrame();
    public bool IsAiming => Cursor.lockState == CursorLockMode.Locked && _aim.IsPressed();
    public bool CaptureCursorPressed => _captureCursor.WasPressedThisFrame();
    public bool ReleaseCursorPressed => _releaseCursor.WasPressedThisFrame();

    public void Initialize() => _playerMap.Enable();

    public void Dispose() => _playerMap.Disable();
}