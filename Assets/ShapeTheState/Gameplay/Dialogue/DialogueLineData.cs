using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Dialogue;

public record DialogueLineData(LocalizedString SpeakerName, LocalizedString Message, LocalizedString[] Choices);
