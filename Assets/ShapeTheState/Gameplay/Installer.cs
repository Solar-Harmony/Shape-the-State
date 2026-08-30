using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using SolarHarmony.Crowd2D;
using SolarHarmony.CQS;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.GameplayLoop.Scheduler;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.Milestone;
using ShapeTheState.Gameplay.Visuals;
using ShapeTheState.Gameplay.World;
using ShapeTheState.Gameplay.World.Attributes;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.Crowd;
using ShapeTheState.Gameplay.World.SideEffects;
using ShapeTheState.Utils.Maths;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

namespace ShapeTheState.Gameplay;


public class GameplayInstaller : Installer<GameplayInstaller>
{
    // ReSharper disable Unity.PerformanceAnalysis
    public override void InstallBindings()
    {
        Container.Bind<SpeakerPuppetController>().FromComponentInHierarchy().AsSingle().NonLazy();
        Container.Bind<SpeakerPuppetHoverService>().AsSingle();
        Container.Bind<ViewportAnchorService>().AsSingle();
        Container.Bind<UIDocumentBoundsProvider>().AsSingle();
        Container.Bind<RenderBoundsProvider>().AsSingle();
        Container.Bind<Camera>().FromComponentInHierarchy().AsSingle();
             
        Container.BindInitializableExecutionOrder<DialogueSequencePool>(50);
        Container.BindInterfacesAndSelfTo<DialogueSequencePool>().AsSingle();

        Container.BindInitializableExecutionOrder<GameplayLoopController>(100);
        Container.BindInterfacesAndSelfTo<GameplayLoopController>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<GameOutcomeManager>().AsSingle();
        Container.BindInterfacesAndSelfTo<DayNightCycleController>().AsSingle();
        Container.BindInterfacesAndSelfTo<TimeOfDayService>().AsSingle();
        Container.BindInterfacesAndSelfTo<TimeOfDayTweenService>().AsSingle();
        
        Container.BindInterfacesAndSelfTo<DialoguePlayer>().AsSingle();
        Container.BindInterfacesAndSelfTo<DialogueHistory>().AsSingle();
        Container.BindInterfacesAndSelfTo<PlayerSkillsService>().AsSingle();
        
        Container.Bind<SequenceDayScheduler>().AsCached();
        Container.Bind<SequenceRepeatCooldownScheduler>().AsCached();
        Container.Bind<MilestoneScheduler>().AsCached();
        
        Container.Bind<MilestoneService>().AsSingle();
        
        Container.BindInterfacesAndSelfTo<InputRouter>().FromNewComponentOnRoot().AsSingle();
        Container.BindInterfacesAndSelfTo<PlayerChoiceInputController>().AsSingle();
        Container.Bind<KingdomViewModeService>().FromComponentInHierarchy().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<KingdomViewModeController>().AsSingle().NonLazy();

        Container.BindInterfacesAndSelfTo<WorldAttributesService>().AsSingle().NonLazy();
        Container.BindInterfacesAndSelfTo<AttributeTrendService>().AsSingle();
        Container.BindInterfacesAndSelfTo<DailyAttributeBonusService>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldConditionsService>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldSideEffectsService>().AsSingle();
        Container.BindInterfacesAndSelfTo<WorldTagsService>().AsSingle();

        Container.Bind<SerializedComparator>().AsSingle();
        Container.Bind<SerializedArithmeticService>().AsSingle();
        
        Container.BindInterfacesAndSelfTo<DepthScaleService>().AsSingle();
        
        Container.Bind<IRandom>().To<UnityRandom>().AsSingle();

        PolymorphicBind<IQuery>();
        PolymorphicBind<ICommand>();
        PolymorphicBind<ICrowdModuleService>();
        PolymorphicBind<ICrowdBehaviorService>();
    }

    private void PolymorphicBind<T>()
    {
        IEnumerable<Type> typesToBind = GetType().Assembly
            .GetTypes()
            .Where(t => typeof(T).IsAssignableFrom(t) && !t.IsAbstract);

        foreach (var type in typesToBind)
        {
            Container.Bind<T>().To(type).AsSingle();
        }
    }
}
