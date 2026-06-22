using ShapeTheState.Config;
using ShapeTheState.Gameplay;
using Zenject;

namespace ShapeTheState
{
    public class GameInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<TestService>().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<TestService2>().AsSingle().NonLazy();
            GameplayInstaller.Install(Container);
        }
    }
}