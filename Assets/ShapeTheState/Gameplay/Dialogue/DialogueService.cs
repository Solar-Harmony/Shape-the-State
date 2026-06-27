using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BoleteHell.Utils.Advisor;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue;
using ShapeTheState.Gameplay.Input;
using UnityEngine;

namespace ShapeTheState.Gameplay.Events;

public class DialogueService(
    DialogueInputController dialogueInput,
    SideEffectsService sideEffects,
    DialogueHistoryService historyService
) 
{
    public delegate UniTask SpeakDialogueDelegate(MessageInfo info, CancellationToken skipAnimationToken);
    public event SpeakDialogueDelegate OnShowMessageRequested;
    public event Action OnInvalidChoice;
    public event Action OnHideRequested;
        
    public async UniTask RunDialogueAsync(DialogueSequenceSO sequence)
    {
        Debug.Assert(sequence is { SpeakerSO: not null, Lines.Count: > 0 }, "Dialogue sequence is invalid.");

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

    private async UniTask SpeakDialogueLineAsync(SpeakerSO speaker, DialogueLine line)
    {
        using var skipAnimationCts = new CancellationTokenSource();
        dialogueInput.WaitForConfirmAndCancelAsync(skipAnimationCts).Forget();
        if (OnShowMessageRequested != null)
        {
            MessageInfo info = new(speaker.Name, line.Prompt, GetChoiceNames(line));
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