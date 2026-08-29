using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public class SpriteSpeaker : ISpeakerVisuals
{
    private SpriteRenderer _renderer;
    
    public void Initialize(Transform parent, SpeakerSO speaker)
    {
        var rr = parent.GetComponentsInChildren<SpriteRenderer>();
        _renderer = rr[0];
        _renderer.sprite = speaker.Avatar;
    }
    
    public void OnWalkStart(bool flip)
    {
        _renderer.flipX = flip;
    }

    public void OnWalkEnd()
    {
    }
    
    public void Dispose()
    {
    }
}
