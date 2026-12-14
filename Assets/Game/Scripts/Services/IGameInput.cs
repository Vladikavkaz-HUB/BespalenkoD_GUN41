using UnityEngine;

public interface IGameInput
{
    Vector2 Move { get; }
    Vector2 Look { get; }
    bool IsAiming { get; }
    bool CaptureCursorPressed { get; }
    bool ReleaseCursorPressed { get; }
}