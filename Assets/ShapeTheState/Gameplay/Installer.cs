using System;
using System.Collections.Generic;
using System.Linq;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.SideEffects;
using ShapeTheState.Gameplay.World.Utils;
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
            
        Container.BindInitializableExecutionOrder<SequencePoolService>(50);
        Container.BindInterfacesAndSelfTo<SequencePoolService>().AsSingle();

        Container.BindInitializableExecutionOrder<GameplayLoopController>(100);
        Container.BindInterfacesAndSelfTo<GameplayLoopController>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<GameOutcomeManager>().AsSingle();
        Container.BindInterfacesAndSelfTo<DayNightCycleController>().AsSingle();
        
        Container.BindInterfacesAndSelfTo<DialogueService>().AsSingle();
        Container.BindInterfacesAndSelfTo<DialogueHistoryService>().AsSingle();
        Container.BindInterfacesAndSelfTo<SequenceScheduler>().AsSingle();
        
        Container.BindInterfacesAndSelfTo<InputRouter>().FromNewComponentOnRoot().AsSingle();
        Container.BindInterfacesAndSelfTo<DialogueInputController>().AsSingle();
        
        Container.BindInterfacesAndSelfTo<WorldAttributesService>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<WorldAttributesTrendBonusService>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldConditionsService>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldSideEffectsService>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldTagsService>().AsSingle();

        Container.Bind<Comparator>().AsSingle();
        Container.Bind<ArithmeticService>().AsSingle();
        
        PolymorphicBind<IWorldCondition>();
        PolymorphicBind<ISideEffect>();
    }

    private void PolymorphicBind<T>()
    {
        IEnumerable<Type> typesToBind = AppDomain.CurrentDomain
            .GetAssemblies()
            .SelectMany(asm => asm.GetTypes())
            .Where(t => typeof(T).IsAssignableFrom(t) && !t.IsAbstract);

        foreach (var type in typesToBind)
        {
            Container.Bind<T>().To(type).AsSingle();
        }
    }
}
