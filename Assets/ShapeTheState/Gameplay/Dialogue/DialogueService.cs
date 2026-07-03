using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using ShapeTheState.Gameplay.Input;
using ShapeTheState.Gameplay.World.Conditions;
using ShapeTheState.Gameplay.World.SideEffects;
using UnityEngine;

namespace ShapeTheState.Gameplay.Dialogue;

public class DialogueService(
    DialogueInputController dialogueInput,
    WorldSideEffectsService sideEffects,
    DialogueHistoryService historyService,
    WorldConditionsService conditionService,
    SpeakerMovement movement
) 
{
    public delegate UniTask SpeakDialogueDelegate(MessageInfo info, CancellationToken skipAnimationToken);
    public event SpeakDialogueDelegate OnShowMessageRequested;
    public event Action OnInvalidChoice;
    public event Action OnHideRequested;
        
    public async UniTask PlayDialogueAsync(DialogueSequenceSO sequence)
    {
        Debug.Assert(sequence is { SpeakerSO: not null, Lines.Count: > 0 }, "Dialogue sequence is invalid.");
        
        movement.SetSprite(sequence.SpeakerSO.Avatar);
        await ProcessLinesAsync(sequence.SpeakerSO, sequence.Lines);
            
        historyService.RecordPlayed(sequence);
        OnHideRequested?.Invoke();
    }

    private async UniTask ProcessLinesAsync(SpeakerSO speaker, List<DialogueLine> lines)
    {
        foreach (var line in lines)
        {
            await SpeakDialogueLineAsync(speaker, line);

            foreach (var sideEffect in line.SideEffects)
            {
                sideEffects.Execute(sideEffect);
            }

            if (line.Choices.Count == 0)
            {
                await dialogueInput.WaitForConfirmAsync();
                continue;
            }
            
            int choiceIdx = await RequestPlayerChoiceAsync(line);
            DialogueChoice choice = line.Choices[choiceIdx];
            
            foreach (var sideEffect in choice.SideEffects)
            {
                sideEffects.Execute(sideEffect);
            }
            
            if (choice.FollowUpLines is { Count: > 0 })
            {
                await ProcessLinesAsync(speaker, choice.FollowUpLines);
                return;
            }
        }
    }

    private async UniTask<int> RequestPlayerChoiceAsync(DialogueLine line)
    {
        while (true)
        {
            int choice = await dialogueInput.WaitForChooseAsync();
            if (choice >= 0 && choice < line.Choices.Count)
                return choice;
                        
            OnInvalidChoice?.Invoke();
        }
    }

    private string SelectPrompt(DialogueLine line)
    {
        var specialPrompt = line.SpecialPrompts
            .FirstOrDefault(p => conditionService.Evaluate(p.ConditionSet))
            ?.Prompt;
        
        return specialPrompt ?? line.Prompt;
    }

    private async UniTask SpeakDialogueLineAsync(SpeakerSO speaker, DialogueLine line)
    {
        using var skipAnimationCts = new CancellationTokenSource();
        dialogueInput.WaitForConfirmAndCancelAsync(skipAnimationCts).Forget();
        if (OnShowMessageRequested != null)
        {
            MessageInfo info = new(speaker.Name, SelectPrompt(line), GetChoiceNames(line));
            await OnShowMessageRequested.Invoke(info, skipAnimationCts.Token);
        }
        skipAnimationCts.Cancel();
    }

    private static string[] GetChoiceNames(DialogueLine line)
    {
        return line.Choices.Count == 0 
            ? ["ENTER to continue"]
            : line.Choices.Select(x => x.Prompt).ToArray();
    }
}