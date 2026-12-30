using UnityEngine.Localization;

namespace ShapeTheState.Gameplay;

public record DialogueLineData(LocalizedString SpeakerName, LocalizedString Message, LocalizedString[] Choices);
