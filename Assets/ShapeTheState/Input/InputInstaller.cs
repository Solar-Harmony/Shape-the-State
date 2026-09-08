using ShapeTheState.Gameplay.Input;
using Zenject;

namespace ShapeTheState.Duels
{
    public class InputInstaller : MonoInstaller
    {
        public override void InstallBindings()
        {
            Container.BindInterfacesAndSelfTo<InputRouter>().FromNewComponentOnRoot().AsSingle();
        }
    }
}