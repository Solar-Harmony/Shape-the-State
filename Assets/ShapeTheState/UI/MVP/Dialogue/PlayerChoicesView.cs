using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.UI.Dialogue;

public class PlayerChoicesView : MonoUI<string[]>
{
    private VisualElement _choices;
    private const int MaxChoices = 3;
    private static readonly string[] ChoiceIDs = ["choiceA", "choiceB", "choiceC"];

    protected override void BindElements(VisualElement root)
    {
        _choices = root.Q<VisualElement>("choices");
        Debug.Assert(_choices != null);

        Content = _choices;
        _choices.AddToClassList("hidden");
    }

    protected override void ShowImpl()
    {
        if (Data.Length > MaxChoices)
            throw new NotSupportedException($"Only {MaxChoices} choices supported at the moment.");

        for (int i = 0; i < MaxChoices; i++)
        {
            VisualElement elem = _choices.Q(ChoiceIDs[i]);

            if (i < Data.Length)
            {
                elem.style.display = DisplayStyle.Flex;
                elem.Q<Label>("number").text = $"{i + 1}";
                Label label = elem.Q<Label>("text");
                label.text = Data[i];
            }
            else
            {
                elem.style.display = DisplayStyle.None;
            }
        }
    }
}
