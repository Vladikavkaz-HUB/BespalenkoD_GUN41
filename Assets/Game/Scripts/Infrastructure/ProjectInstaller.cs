using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public sealed class ProjectInstaller : MonoInstaller
{
    [SerializeField] private InputActionAsset _gameplayInput;

    public override void InstallBindings()
    {
        Container.Bind<InputActionAsset>().FromInstance(_gameplayInput);
        Container.BindInterfacesTo<GameInputService>().AsSingle();
    }
}