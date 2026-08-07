using System.Linq;
using ShapeTheState.UI.Dialogue;
using ShapeTheState.UI.World;
using Zenject;

namespace ShapeTheState.UI
{
    public class UIInstaller : Installer<UIInstaller>
    {
        public override void InstallBindings()
        {
            Container.Bind<SpeechBubbleView>().FromComponentsInHierarchy().AsSingle();
            Container.Bind<WorldAttributesPanelView>().FromComponentsInHierarchy().AsSingle();

            BindViews();
            BindPresenters();
        }

        private void BindViews()
        {
            var viewTypes = typeof(MonoUI).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(MonoUI).IsAssignableFrom(t));

            foreach (var viewType in viewTypes)
            {
                var viewInterfaces = viewType.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IView<>));

                foreach (var viewInterface in viewInterfaces)
                {
                    Container.Bind(viewInterface).To(viewType).FromComponentsInHierarchy().AsSingle();
                }
            }
        }

        private void BindPresenters()
        {
            var presenterTypes = typeof(IPresenter).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(IPresenter).IsAssignableFrom(t));

            foreach (var presenterType in presenterTypes)
            {
                Container.BindInterfacesAndSelfTo(presenterType).AsSingle();
            }
        }
    }
}
