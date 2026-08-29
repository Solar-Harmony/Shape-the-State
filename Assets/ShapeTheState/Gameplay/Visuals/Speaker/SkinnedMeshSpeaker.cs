using System;
using System.Collections.Generic;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public class SkinnedMeshSpeaker : ISpeakerVisuals
{
    private GameObject _instance;
    private List<GameObject> _hiddenSprites;
    private Animator _animator;
    private AnimationClip _idleClip;
    private AnimationClip _movementClip;

    public void Initialize(Transform parent, SpeakerSO speaker)
    {
        if (speaker.SkinnedMeshPrefab == null)
            throw new InvalidOperationException($"{speaker.name}: UseSkinnedMesh is on but SkinnedMeshPrefab is not assigned.");
        
        if (speaker.SkinnedMeshAnimation == null)
            throw new InvalidOperationException($"{speaker.name}: UseSkinnedMesh is on but SkinnedMeshAnimation is not assigned.");
        
        if (speaker.SkinnedMeshIdleAnimation == null)
            throw new InvalidOperationException($"{speaker.name}: UseSkinnedMesh is on but SkinnedMeshIdleAnimation is not assigned.");

        _movementClip = speaker.SkinnedMeshAnimation;
        _idleClip = speaker.SkinnedMeshIdleAnimation;

        _hiddenSprites = [];
        foreach (var renderer in parent.GetComponentsInChildren<SpriteRenderer>())
        {
            renderer.gameObject.SetActive(false);
            _hiddenSprites.Add(renderer.gameObject);
        }

        _instance = UnityEngine.Object.Instantiate(speaker.SkinnedMeshPrefab, parent);
        _animator = _instance.GetComponentInChildren<Animator>();

        if (_animator == null)
        {
            _animator = _instance.AddComponent<Animator>();
        }    
        
        var renderers = _instance.GetComponentsInChildren<SpriteRenderer>();
        foreach (var renderer in renderers)
        {
            renderer.sortingLayerName = "Throne Room";
        }

        PlayClip(_idleClip);
    }

    public void OnWalkStart(bool flip)
    {
        PlayClip(_movementClip);
    }

    public void OnWalkEnd()
    {
        PlayClip(_idleClip);
    }

    public void PlayClip(AnimationClip clip)
    {
        
    }

    public void Dispose()
    {
        _animator = null;

        if (_instance != null)
        {
            _instance.SetActive(false);
            UnityEngine.Object.Destroy(_instance);
        }

        if (_hiddenSprites == null)
            return;

        foreach (var sprite in _hiddenSprites)
            sprite.SetActive(true);
    }
}
