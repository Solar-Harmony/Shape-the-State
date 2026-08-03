using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Character;
using ShapeTheState.Gameplay.Input;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

namespace ShapeTheState.UI.Dialogue;

public class SkillCheckView : MonoBehaviour, ISkillCheckPresenter
{
    [SerializeField] private UIDocument _ui;

    [Inject] private PlayerChoiceInputController _input;
    [Inject] private PlayerChoices _playerChoices;

    private const int MaxSkills = 3;

    private VisualElement _card;
    private VisualElement _entries;
    private bool _initialized;

    private void Init()
    {
        if (_initialized)
            return;

        Debug.Assert(_ui, "SkillCheckView requires a UIDocument.");

        VisualElement root = _ui.rootVisualElement;
        _card = root.Q<VisualElement>("card");
        _entries = root.Q<VisualElement>("entries");

        _card.AddToClassList("hidden");
        _initialized = true;
    }

    public async UniTask<SkillSO> ShowSkillCheckAsync(SkillCheckVM vm, CancellationToken ct)
    {
        Init();

        if (vm.Options.Length == 0)
            throw new InvalidOperationException("Skill check received no eligible skills.");

        if (vm.Options.Length > MaxSkills)
            throw new NotSupportedException($"Skill check supports at most {MaxSkills} skills, got {vm.Options.Length}.");

        _playerChoices.HideChoices();
        BuildEntries(vm.Options);
        _card.RemoveFromClassList("hidden");

        int choice = await _input.WaitForChooseAsync(ct);
        choice = Mathf.Clamp(choice, 0, vm.Options.Length - 1);

        _card.AddToClassList("hidden");
        return vm.Options[choice].Skill;
    }

    private void BuildEntries(SkillCheckOption[] options)
    {
        _entries.Clear();

        for (int i = 0; i < options.Length; i++)
        {
            SkillCheckOption option = options[i];

            VisualElement row = new() { name = $"skill{i}" };
            row.AddToClassList("skill-row");

            Image icon = new();
            icon.AddToClassList("skill-icon");
            if (option.Skill.Icon != null)
                icon.sprite = option.Skill.Icon;
            row.Add(icon);

            Label name = new(option.Name);
            name.AddToClassList("skill-name");
            row.Add(name);

            _entries.Add(row);
        }
    }
}
