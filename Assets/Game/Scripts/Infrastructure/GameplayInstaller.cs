using UnityEngine;
using Zenject;

public sealed class GameplayInstaller : MonoInstaller
{
    public const string CameraId = "GameplayCamera";

    [SerializeField] private Transform _cameraTransform;

    public override void InstallBindings()
    {
        Container.Bind<Transform>()
            .WithId(CameraId)
            .FromInstance(_cameraTransform);
    }
}