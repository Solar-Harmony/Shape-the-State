using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public interface ISpeakerVisual
{
    void Create(Transform parent, SpeakerSO speaker);
    void Destroy();
}