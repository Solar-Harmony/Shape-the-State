using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Events;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.Kingdom;
using Zenject;
using Object = UnityEngine.Object;

namespace ShapeTheState.Gameplay;

public class GameplayInstaller : Installer<GameplayInstaller>
{
    // ReSharper disable Unity.PerformanceAnalysis
    public override void InstallBindings()
    {
        var speakerMovement = Object.FindFirstObjectByType<SpeakerMovement>();
        Container.BindInstance(speakerMovement).AsSingle().NonLazy();
            
        Container.BindInitializableExecutionOrder<GameDayCycleController>(100);
        Container.BindInterfacesAndSelfTo<GameDayCycleController>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<DialogueHistoryService>().AsSingle();
        Container.BindInterfacesAndSelfTo<DialogueService>().AsSingle();
        Container.BindInterfacesAndSelfTo<GameOutcomeManager>().AsSingle();
        Container.BindInterfacesAndSelfTo<DialogueInputController>().AsSingle();
        Container.BindInterfacesAndSelfTo<SideEffectsService>().AsSingle();
        Container.BindInterfacesAndSelfTo<DialogueConditionService>().AsSingle();
        Container.BindInterfacesAndSelfTo<InputRouter>().FromNewComponentOnRoot().AsSingle();
        Container.BindInterfacesAndSelfTo<KingdomAspectsService>().AsSingle().NonLazy();

        Container.BindInterfacesAndSelfTo<AspectConditionEvaluator>().AsSingle();
        Container.BindInterfacesAndSelfTo<EventCountConditionEvaluator>().AsSingle();

        Container.BindInterfacesAndSelfTo<ChangeKingdomStateHandler>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldTagsService>().AsSingle();
    }
}
