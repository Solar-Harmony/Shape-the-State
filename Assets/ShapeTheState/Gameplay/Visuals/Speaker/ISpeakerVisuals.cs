using System;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public interface ISpeakerVisuals : IDisposable
{
    void Initialize(Transform parent, SpeakerSO speaker);
    void OnWalkStart(bool flip);
    void OnWalkEnd();
}