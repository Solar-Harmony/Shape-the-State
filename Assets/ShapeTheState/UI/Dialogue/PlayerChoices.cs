using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShapeTheState.UI.Dialogue;
 
public class PlayerChoices : MonoBehaviour
{
    [SerializeField]
    private UIDocument _ui;

    private VisualElement _root;
    private VisualElement _choices;
    private const int MaxChoices = 3;
    private static readonly string[] ChoiceIDs = ["choiceA", "choiceB", "choiceC"];

    private void Start()
    {
        Init();
    }

    private void Init()
    {
        Debug.Assert(_ui);

        if (_root != null)
            return;

        _root = _ui.rootVisualElement;
        _choices = _root.Q<VisualElement>("choices");
        Debug.Assert(_choices != null);

        _choices.AddToClassList("hidden");
        
        VisualElement choiceA = _choices.Q(ChoiceIDs[0])[0];
        VisualElement choiceB = _choices.Q(ChoiceIDs[1])[0];
        VisualElement choiceC = _choices.Q(ChoiceIDs[2])[0];
        
        choiceA.style.backgroundColor = new StyleColor(new Color(0.38f, 0.8f, 0.41f));
        choiceB.style.backgroundColor = new StyleColor(new Color(1f, 0.38f, 0.38f));
        choiceC.style.backgroundColor = new StyleColor(new Color(0.38f, 0.38f, 1f));
    }

    public void ShowChoices(string[] choices)
    {
        Init();

        if (choices.Length > MaxChoices)
            throw new NotSupportedException($"Only {MaxChoices} choices supported at the moment.");

        bool isHidden = _choices.ClassListContains("hidden");

        for (int i = 0; i < MaxChoices; i++)
        {
            VisualElement elem = _choices.Q(ChoiceIDs[i]);

            if (i < choices.Length)
            {
                elem.style.display = DisplayStyle.Flex;
                elem.Q<Label>("number").text = $"{i + 1}";
                Label label = elem.Q<Label>("text");
                label.text = choices[i];
            }
            else
            {
                elem.style.display = DisplayStyle.None;
            }
        }

        if (isHidden)
            _choices.RemoveFromClassList("hidden");
    }

    public void HideChoices()
    {
        if (_choices == null)
            return;

        _choices.AddToClassList("hidden");
    }
}
