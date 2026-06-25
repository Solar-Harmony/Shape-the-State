using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;

namespace ShapeTheState.Gameplay
{
    public class GameplayInstaller : Installer<GameplayInstaller>
    {
        // ReSharper disable Unity.PerformanceAnalysis
        public override void InstallBindings()
        {
            Container.BindInitializableExecutionOrder<EventController>(100);
            Container.BindInterfacesAndSelfTo<EventController>().AsSingle().NonLazy();
            Container.BindInterfacesAndSelfTo<DialogueService>().AsSingle();
            Container.BindInterfacesAndSelfTo<DialogueInputController>().AsSingle();
            Container.BindInterfacesAndSelfTo<SideEffectsService>().AsSingle();
            Container.BindInterfacesAndSelfTo<InputRouter>().FromNewComponentOnRoot().AsSingle();
            Container.BindInterfacesAndSelfTo<KingdomAspectsService>().AsSingle().NonLazy();
        }
    }
}
