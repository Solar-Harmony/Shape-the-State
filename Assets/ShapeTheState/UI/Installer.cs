using ShapeTheState.UI.Dialogue;
using Zenject;

namespace ShapeTheState.UI
{
    public class UIInstaller : Installer<UIInstaller>
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<SpeechBubble>().FromComponentsInHierarchy().AsSingle();
            Container.BindInterfacesAndSelfTo<PlayerChoices>().FromComponentsInHierarchy().AsSingle();
        }
    }
}
