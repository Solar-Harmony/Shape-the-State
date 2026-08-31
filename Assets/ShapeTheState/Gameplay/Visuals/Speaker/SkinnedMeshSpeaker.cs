using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ShapeTheState.Gameplay.Visuals.Speaker;

public class SkinnedMeshSpeaker : ISpeakerVisuals
{
    private const int IdlePort = 0;
    private const int MovementPort = 1;
    private const float CrossfadeTime = 0.25f;

    private GameObject _instance;
    private List<GameObject> _hiddenSprites;
    private Animator _animator;
    private AnimationClip _idleClip;
    private AnimationClip _movementClip;

    private PlayableGraph _graph;
    private AnimationMixerPlayable _mixer;
    private float _currentWeight;
    private CancellationTokenSource _cts;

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

        Transform animatorRoot = ResolveAnimatorRoot(_instance.transform);
        _animator = animatorRoot.GetComponent<Animator>();
        if (_animator == null)
            _animator = animatorRoot.gameObject.AddComponent<Animator>();

        var renderers = _instance.GetComponentsInChildren<SpriteRenderer>();
        foreach (var renderer in renderers)
        {
            renderer.sortingLayerName = "Throne Room";
        }

        BuildPlayableGraph();
    }

    private static Transform ResolveAnimatorRoot(Transform instanceRoot)
    {
        var renderers = instanceRoot.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers.Length == 0)
            return instanceRoot;

        Transform root = renderers[0].transform;
        for (int i = 1; i < renderers.Length; i++)
            root = LowestCommonAncestor(root, renderers[i].transform);
        return root;
    }

    private static Transform LowestCommonAncestor(Transform a, Transform b)
    {
        var seen = new HashSet<Transform>();
        for (var t = a; t != null; t = t.parent)
            seen.Add(t);
        for (var t = b; t != null; t = t.parent)
            if (seen.Contains(t))
                return t;
        return a;
    }

    private void BuildPlayableGraph()
    {
        _graph = PlayableGraph.Create("SkinnedMeshSpeaker");
        AnimationPlayableOutput.Create(_graph, "Animation", _animator);

        _mixer = AnimationMixerPlayable.Create(_graph, 2);
        _graph.GetOutput(0).SetSourcePlayable(_mixer);

        if (_idleClip != null)
        {
            var idle = AnimationClipPlayable.Create(_graph, _idleClip);
            _graph.Connect(idle, 0, _mixer, IdlePort);
        }

        if (_movementClip != null)
        {
            var movement = AnimationClipPlayable.Create(_graph, _movementClip);
            _graph.Connect(movement, 0, _mixer, MovementPort);
        }

        _currentWeight = IdlePort;
        ApplyWeights();

        _graph.Play();
    }

    private void CrossfadeTo(int port)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        _ = CrossfadeAsync(port, _cts.Token);
    }

    private async UniTask CrossfadeAsync(int target, CancellationToken ct)
    {
        float start = _currentWeight;
        float end = target;
        float elapsed = 0f;

        try
        {
            while (elapsed < CrossfadeTime)
            {
                await UniTask.Yield(PlayerLoopTiming.Update, ct);
                elapsed += Time.deltaTime;
                float t = CrossfadeTime > 0f ? Mathf.Clamp01(elapsed / CrossfadeTime) : 1f;
                _currentWeight = Mathf.Lerp(start, end, t);
                ApplyWeights();
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }

        _currentWeight = end;
        ApplyWeights();
    }

    private void ApplyWeights()
    {
        _mixer.SetInputWeight(IdlePort, 1.0f - _currentWeight);
        _mixer.SetInputWeight(MovementPort, _currentWeight);
    }

    public void OnWalkStart(bool flip)
    {
        Vector3 scale = _instance.transform.localScale;
        scale.x = flip ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
        _instance.transform.localScale = scale;
        CrossfadeTo(MovementPort);
    }

    public void OnWalkEnd()
    {
        CrossfadeTo(IdlePort);
    }

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;

        if (_graph.IsValid())
            _graph.Destroy();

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
