using System;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public interface ISpeakerVisual : IDisposable
{
    void Create(Transform parent, SpeakerSO speaker);
    void OnWalkStart();
    void OnWalkEnd();
}