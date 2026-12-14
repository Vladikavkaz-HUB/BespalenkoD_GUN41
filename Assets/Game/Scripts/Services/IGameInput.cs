using UnityEngine;

public interface IGameInput
{
    Vector2 Move { get; }
    Vector2 Look { get; }
    bool IsAiming { get; }
    bool FirePressed { get; }
    bool ReloadPressed { get; }
    bool MeleePressed { get; }
    int WeaponSlot { get; }
    bool CaptureCursorPressed { get; }
    bool ReleaseCursorPressed { get; }
    bool JumpPressed { get; }
    bool SprintHeld { get; }
    bool CrouchHeld { get; }
    bool MapPressed { get; }
}