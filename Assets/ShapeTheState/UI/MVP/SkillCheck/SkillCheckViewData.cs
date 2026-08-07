using UnityEngine;

namespace ShapeTheState.UI.Dialogue;

public record SkillCheckOptionViewData(Sprite Icon, string Name);

public record SkillCheckViewData(SkillCheckOptionViewData[] Options);
