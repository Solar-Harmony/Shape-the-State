using System;
using UnityEngine.UIElements;

namespace ShapeTheState.UI.Dialogue;

public class SkillCheckView : MonoUI<SkillCheckViewData>
{
    private const int MaxSkills = 3;

    private VisualElement _card;
    private VisualElement _entries;

    protected override void BindElements(VisualElement root)
    {
        Bind(ref _card, "card");
        Bind(ref _entries, "entries");

        Content = _card;
        _card.AddToClassList("hidden");
    }

    protected override void ShowImpl()
    {
        if (Data.Options.Length == 0)
            throw new InvalidOperationException("Skill check received no eligible skills.");

        if (Data.Options.Length > MaxSkills)
            throw new NotSupportedException($"Skill check supports at most {MaxSkills} skills, got {Data.Options.Length}.");

        BuildEntries(Data.Options);
    }

    private void BuildEntries(SkillCheckOptionViewData[] options)
    {
        _entries.Clear();

        for (int i = 0; i < options.Length; i++)
        {
            SkillCheckOptionViewData option = options[i];

            VisualElement row = new() { name = $"skill{i}" };
            row.AddToClassList("skill-row");

            Image icon = new();
            icon.AddToClassList("skill-icon");
            if (option.Icon != null)
                icon.sprite = option.Icon;
            row.Add(icon);

            Label name = new(option.Name);
            name.AddToClassList("skill-name");
            row.Add(name);

            _entries.Add(row);
        }
    }
}
