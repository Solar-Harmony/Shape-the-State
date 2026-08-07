using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using ShapeTheState.Gameplay.World.Attributes;
using UnityEngine.Localization;
using Zenject;

namespace ShapeTheState.UI.World;

public class DayRecapPopupPresenter(
    DayNightCycleController dayNightCycle,
    GameplayLoopController gameplayController,
    WorldAttributesService attributesService,
    DailyAttributeBonusService bonusService,
    IView<DayRecapViewData> view
) : IInitializable, IDisposable, IPresenter
{
    private static readonly LocalizedString DayTitle = new("GeneralGameplay", "UI.DayRecap.Day");
    private static readonly LocalizedString NothingHappened = new("GeneralGameplay", "UI.DayRecap.NothingHappened");
    private static readonly LocalizedString TodayRundown = new("GeneralGameplay", "UI.DayRecap.TodayRundown");

    private readonly Dictionary<WorldAttributeSO, int> _dayStartSnapshot = new();

    public void Initialize()
    {
        dayNightCycle.OnDayStart += SnapshotAttributes;
        gameplayController.OnDayEnd += HandleDayEnd;
        gameplayController.OnDayEndAcknowledged += view.Hide;
        InitializeSnapshotAsync().Forget();
    }

    public void Dispose()
    {
        dayNightCycle.OnDayStart -= SnapshotAttributes;
        gameplayController.OnDayEnd -= HandleDayEnd;
        gameplayController.OnDayEndAcknowledged -= view.Hide;
    }

    private async UniTaskVoid InitializeSnapshotAsync()
    {
        await attributesService.AttributesLoaded.Task;
        SnapshotAttributes(dayNightCycle.CurrentDay);
    }

    private void SnapshotAttributes(int day)
    {
        _dayStartSnapshot.Clear();
        foreach (var pair in attributesService.Attributes)
        {
            _dayStartSnapshot[pair.Key] = pair.Value.Value;
        }
    }

    private void HandleDayEnd(int day)
    {
        ShowAsync(day).Forget();
    }

    private async UniTask ShowAsync(int day)
    {
        string title = await DayTitle.GetLocalizedStringAsync(day);

        var deltas = new List<AspectDeltaViewData>();
        foreach (var pair in attributesService.Attributes)
        {
            int delta = pair.Value.Value - _dayStartSnapshot.GetValueOrDefault(pair.Key, pair.Value.Value);
            if (delta == 0)
                continue;

            deltas.Add(new AspectDeltaViewData(pair.Key.Icon, pair.Key.Name, delta));
        }

        string bonusLines = FormatDailyBonuses();
        bool isEmpty = deltas.Count == 0 && bonusLines.Length == 0;
        string summary = isEmpty
            ? await NothingHappened.GetLocalizedStringAsync()
            : await TodayRundown.GetLocalizedStringAsync();

        view.Show(new DayRecapViewData(title, summary, deltas, bonusLines));
    }

    private string FormatDailyBonuses()
    {
        var lines = new List<string>();
        foreach (var bonus in bonusService.LastBonuses)
        {
            if (bonus.Delta == 0 || string.IsNullOrEmpty(bonus.Message))
                continue;

            lines.Add(bonus.Message);
        }

        return string.Join("\n", lines);
    }
}
