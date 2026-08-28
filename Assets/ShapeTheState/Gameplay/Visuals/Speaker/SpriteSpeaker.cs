using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public class SpriteSpeaker : ISpeakerVisual
{
    private SpriteRenderer _renderer;
    private SpriteRenderer _reflectionRenderer;
    
    public void Create(Transform parent, SpeakerSO speaker)
    {
        var rr = parent.GetComponentsInChildren<SpriteRenderer>();
        _renderer = rr[0];
        _reflectionRenderer = rr[1];
        _renderer.sprite = speaker.Avatar;
        _reflectionRenderer.sprite = speaker.Avatar;
    }

    public void Destroy()
    {
        
    }
}