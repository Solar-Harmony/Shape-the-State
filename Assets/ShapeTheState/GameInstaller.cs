using ShapeTheState.Gameplay;
using Zenject;

namespace ShapeTheState
{
    public class GameInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            GameplayInstaller.Install(Container);
            UIInstaller.Install(Container);
        }
    }
}