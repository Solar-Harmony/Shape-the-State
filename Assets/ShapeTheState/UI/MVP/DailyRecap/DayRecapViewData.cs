using System.Collections.Generic;
using UnityEngine;

namespace ShapeTheState.UI.World;

public record AspectDeltaViewData(Texture2D Icon, string Name, int Delta);

public record DayRecapViewData(string Title, string Summary, IReadOnlyList<AspectDeltaViewData> Deltas, string BonusLines);
