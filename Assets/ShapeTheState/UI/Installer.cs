using ShapeTheState.UI.Dialogue;
using Zenject;

namespace ShapeTheState.UI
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
