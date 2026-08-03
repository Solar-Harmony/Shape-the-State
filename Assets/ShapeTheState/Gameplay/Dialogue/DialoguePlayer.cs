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

public class DialoguePlayer(
    PlayerChoiceInputController dialogueInput,
    WorldSideEffectsService sideEffects,
    DialogueHistory history,
    WorldConditionsService conditionService,
    IDialoguePresenter presenter,
    PlayerSkillsService skills
) 
{
    public event Action<int> OnChoiceMade;
    public DialogueSequenceSO CurrentSequence { get; private set; }
        
    public async UniTask PlayDialogueAsync(DialogueSequenceSO sequence)
    {
        Debug.Assert(sequence is { SpeakerSO: not null, Lines.Count: > 0 }, "Dialogue sequence is invalid.");
        
        CurrentSequence = sequence;
        try
        {
            await ProcessLinesAsync(sequence.SpeakerSO, sequence.Lines);
        }
        finally
        {
            CurrentSequence = null;
        }
            
        history.RecordPlayed(sequence);
        presenter.HideMessage();
    }

    private async UniTask ProcessLinesAsync(SpeakerSO speaker, List<DialogueLine> lines)
    {
        foreach (var line in lines)
        {
            if (line.Conditions != null && !conditionService.Evaluate(line.Conditions))
                continue;
            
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

            if (choice.RequireSkillCheck)
            {
                bool passes = await skills.RequestPlayerSkillCheckAsync(choice.SkillCheckConfig);
                if (!passes)
                {
                    // todo: UI notify
                    continue;
                }
            }
            
            DialogueOutcome outcome = PickRandomChoiceOutcome(choice);
            
            foreach (var sideEffect in outcome.SideEffects)
            {
                sideEffects.Execute(sideEffect);
            }
            
            await ProcessLinesAsync(speaker, outcome.FollowUpLines);
        }
    }

    private static DialogueOutcome PickRandomChoiceOutcome(DialogueChoice choice)
    {
        int totalWeights = choice.Outcomes.Sum(o => o.Weight);
        float randomWeight = UnityEngine.Random.Range(0f, totalWeights);
        int cumulative = 0;
        
        foreach (var outcome in choice.Outcomes)
        {
            cumulative += outcome.Weight;
            if (cumulative >= randomWeight)
            {
                return outcome;
            }
        }
        
        throw new Exception("Should not happen");
    }

    private async UniTask<int> RequestPlayerChoiceAsync(DialogueLine line)
    {
        while (true)
        {
            int choice = await dialogueInput.WaitForChooseAsync();
            if (choice >= 0 && choice < line.Choices.Count)
            {
                OnChoiceMade?.Invoke(choice);
                return choice;
            }
        }
    }

    private async UniTask<string> SelectPrompt(DialogueLine line)
    {
        var specialCandiate = line.SpecialPrompts
            .FirstOrDefault(p => conditionService.Evaluate(p.ConditionSet));

        return specialCandiate == null
            ? await line.Prompt.GetLocalizedStringAsync()
            : await specialCandiate.Prompt.GetLocalizedStringAsync();
    }

    private async UniTask SpeakDialogueLineAsync(SpeakerSO speaker, DialogueLine line)
    {
        using var skipAnimationCts = new CancellationTokenSource();
        dialogueInput.WaitForConfirmAndCancelAsync(skipAnimationCts).Forget();
        
        string prompt = await SelectPrompt(line);
        string speakerName = await speaker.Name.GetLocalizedStringAsync();
        var choiceNames = new string[line.Choices.Count];
        for (int i = 0; i < choiceNames.Length; i++)
            choiceNames[i] = await line.Choices[i].Prompt.GetLocalizedStringAsync();
        DialogueLineVM vm = new(speakerName, prompt, choiceNames);
        
        await presenter.ShowMessageAsync(vm, skipAnimationCts.Token);
        skipAnimationCts.Cancel();
    }
}