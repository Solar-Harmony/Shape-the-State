using BoleteHell.Utils.Advisor;
using Zenject;

namespace ShapeTheState.Gameplay
{
    public class UIInstaller : Installer<UIInstaller>
    {
        public override void InstallBindings()
        {
            Container.BindInitializableExecutionOrder<SpeechBubbleVM>(-100);
            Container.BindInterfacesAndSelfTo<SpeechBubble>().FromComponentsInHierarchy().AsSingle();
            Container.BindInterfacesAndSelfTo<SpeechBubbleVM>().AsSingle().NonLazy();
        }
    }
}
