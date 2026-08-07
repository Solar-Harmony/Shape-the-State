using System;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.GameplayLoop;
using UnityEngine.Localization;
using Zenject;

namespace ShapeTheState.UI.World;

public class GameOutcomePopupPresenter(
    GameOutcomeManager gameOutcomeManager,
    DayNightCycleController dayCycleController,
    IView<GameOutcomeViewData> view
) : IInitializable, IDisposable, IPresenter
{
    private static readonly LocalizedString Victory = new("GeneralGameplay", "UI.GameOver.Victory");
    private static readonly LocalizedString Defeat = new("GeneralGameplay", "UI.GameOver.Defeat");
    private static readonly LocalizedString DaysSurvived = new("GeneralGameplay", "UI.GameOver.DaysSurvived");

    public void Initialize()
    {
        gameOutcomeManager.OnGameOver += HandleGameOver;
    }

    public void Dispose()
    {
        gameOutcomeManager.OnGameOver -= HandleGameOver;
    }

    private void HandleGameOver(GameOutcome outcome, string reason)
    {
        ShowAsync(outcome, reason).Forget();
    }

    private async UniTask ShowAsync(GameOutcome outcome, string reason)
    {
        LocalizedString outcomeKey = outcome == GameOutcome.Victory ? Victory : Defeat;
        string outcomeText = await outcomeKey.GetLocalizedStringAsync();
        string daysSurvived = await DaysSurvived.GetLocalizedStringAsync(dayCycleController.CurrentDay);

        view.Show(new GameOutcomeViewData(outcomeText, reason, daysSurvived));
    }
}
