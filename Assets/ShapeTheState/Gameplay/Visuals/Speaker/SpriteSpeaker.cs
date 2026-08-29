using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public class SpriteSpeaker : ISpeakerVisual
{
    private SpriteRenderer _renderer;
    
    public void Create(Transform parent, SpeakerSO speaker)
    {
        var rr = parent.GetComponentsInChildren<SpriteRenderer>();
        _renderer = rr[0];
        _renderer.sprite = speaker.Avatar;
    }

    public void Dispose()
    {
        
    }

    public void OnWalkStart()
    {
    }

    public void OnWalkEnd()
    {
    }
}