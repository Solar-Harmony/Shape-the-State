using System;
using UnityEngine;

namespace ShapeTheState.Gameplay;

public interface ISpeakerVisuals : IDisposable
{
    void Initialize(Transform parent, SpeakerSO speaker);
    void OnWalkStart(bool flip);
    void OnWalkEnd();
}