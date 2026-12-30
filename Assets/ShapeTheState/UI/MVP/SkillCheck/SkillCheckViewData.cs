using UnityEngine;

namespace ShapeTheState.UI;

public record SkillCheckOptionViewData(Sprite Icon, string Name);

public record SkillCheckViewData(SkillCheckOptionViewData[] Options);
