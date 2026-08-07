using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.World.Attributes;
using Zenject;

namespace ShapeTheState.UI.World;

public class WorldAttributesPanelPresenter(WorldAttributesService service, WorldAttributesPanelView view)
    : IInitializable, IDisposable, IPresenter
{
    public void Initialize()
    {
        service.OnAttributeModified += OnAttributeModified;
        PopulateAsync().Forget();
    }

    public void Dispose()
    {
        service.OnAttributeModified -= OnAttributeModified;
    }

    private async UniTaskVoid PopulateAsync()
    {
        await service.AttributesLoaded.Task;

        var aspects = new List<AspectViewData>(service.Attributes.Count);
        foreach (var pair in service.Attributes)
        {
            aspects.Add(new AspectViewData(pair.Key.Icon, pair.Key.Name, pair.Value.Value));
        }

        view.Render(aspects);
    }

    private void OnAttributeModified(WorldAttributeSO aspect, int newValue)
    {
        view.UpdateValue(aspect.Name, newValue);
    }
}
