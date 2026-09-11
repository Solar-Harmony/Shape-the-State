using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ShapeTheState.Duels;

public enum DuelAnimState
{
    Idle = 0,
    Walk = 1,
    Jump = 2,
    Crouch = 3
}

/// <summary>
/// Plays the rig's animation clips through a PlayableGraph on the Animator that lives on the
/// Visual Root (nested T_FurryAtlas instance), with simple one-hot crossfading between states.
/// </summary>
[DisallowMultipleComponent]
public class DuelAnimationController : MonoBehaviour
{
    [Header("Base Animations")]
    [SerializeField] private AnimationClip _idleClip;
    [SerializeField] private AnimationClip _walkClip;
    [SerializeField] private AnimationClip _jumpClip;
    [SerializeField] private AnimationClip _crouchClip;

    [Header("Blending")]
    [SerializeField, Min(0f)] private float _crossfadeTime = 0.25f;

    private Animator _animator;
    private PlayableGraph _graph;
    private AnimationMixerPlayable _mixer;
    private readonly AnimationClipPlayable[] _clipPlayables = new AnimationClipPlayable[4];
    private DuelAnimState _current;
    private DuelAnimState _requested;
    private float[] _weights;
    private bool _frozen;
    private bool _jumpActive;

    public event Action<DuelAnimState> StateChanged;

    public DuelAnimState CurrentState => _current;

    private void Awake()
    {
        _animator = GetComponentInChildren<Animator>(true);
        if (_animator == null)
            throw new InvalidOperationException($"{name}: DuelAnimationController requires an Animator under this transform.");
        _weights = new float[4];
    }

    private void OnEnable()
    {
        BuildGraph();
        SetStateImmediate(DuelAnimState.Idle);
    }

    private void OnDisable()
    {
        DestroyGraph();
    }

    private void OnDestroy()
    {
        DestroyGraph();
    }

    private void Update()
    {
        if (_frozen || !_mixer.IsValid())
            return;

        WrapLoopingClips();

        if (_jumpActive && JumpFinished())
            _jumpActive = false;

        BlendTowards(_requested, Time.deltaTime / Mathf.Max(_crossfadeTime, 0.001f));

        if (_current == _requested)
            return;

        bool done = true;
        for (int i = 0; i < _weights.Length; i++)
        {
            float target = i == (int)_requested ? 1f : 0f;
            if (!Mathf.Approximately(_weights[i], target))
            {
                done = false;
                break;
            }
        }

        if (done)
        {
            _current = _requested;
            StateChanged?.Invoke(_current);
        }
    }

    public bool HasClip(DuelAnimState state)
    {
        return ClipFor(state) != null;
    }

    public void SetState(DuelAnimState state)
    {
        if (!_mixer.IsValid())
            return;

        if (_frozen)
            return;

        // A jump is a one-shot: it owns the state until its clip has finished playing.
        if (_jumpActive)
            return;

        if (ClipFor(state) == null)
        {
            _requested = _current;
            return;
        }

        _requested = state;

        if (state == DuelAnimState.Jump)
        {
            _jumpActive = true;
            var jumpPlayable = _clipPlayables[(int)DuelAnimState.Jump];
            if (jumpPlayable.IsValid())
                jumpPlayable.SetTime(0.0);
        }
    }

    public void SetStateImmediate(DuelAnimState state)
    {
        if (!_mixer.IsValid())
            return;

        DuelAnimState effective = ClipFor(state) == null ? DuelAnimState.Idle : state;
        _current = effective;
        _requested = effective;
        _jumpActive = false;
        for (int i = 0; i < _weights.Length; i++)
            _weights[i] = i == (int)effective ? 1f : 0f;
        ApplyWeights();
        StateChanged?.Invoke(_current);
    }

    /// <summary>Stops sampling so every driven bone keeps its current pose (used to hand bones to the puppet rig).</summary>
    public void Freeze()
    {
        if (_frozen)
            return;
        _frozen = true;
        if (_graph.IsValid())
            _graph.Stop();
    }

    public void Unfreeze()
    {
        if (!_frozen)
            return;
        _frozen = false;
        if (_graph.IsValid())
            _graph.Play();
    }

    private void BlendTowards(DuelAnimState state, float t)
    {
        t = Mathf.Clamp01(t);
        for (int i = 0; i < _weights.Length; i++)
        {
            float target = i == (int)state ? 1f : 0f;
            _weights[i] = Mathf.MoveTowards(_weights[i], target, t);
        }
        ApplyWeights();
    }

    private void ApplyWeights()
    {
        for (int i = 0; i < _weights.Length; i++)
            _mixer.SetInputWeight(i, _weights[i]);
    }

    /// <summary>AnimationClipPlayable does not loop on its own, so wrap looping clips by hand.</summary>
    private void WrapLoopingClips()
    {
        for (int i = 0; i < _clipPlayables.Length; i++)
        {
            if (!IsLooping((DuelAnimState)i))
                continue;

            var playable = _clipPlayables[i];
            if (!playable.IsValid())
                continue;

            double duration = playable.GetDuration();
            if (duration <= 0.0)
                continue;

            double time = playable.GetTime();
            if (time >= duration)
                playable.SetTime(time % duration);
        }
    }

    private bool JumpFinished()
    {
        var playable = _clipPlayables[(int)DuelAnimState.Jump];
        if (!playable.IsValid())
            return true;

        double duration = playable.GetDuration();
        return duration > 0.0 && playable.GetTime() >= duration;
    }

    private static bool IsLooping(DuelAnimState state)
    {
        return state == DuelAnimState.Idle || state == DuelAnimState.Walk || state == DuelAnimState.Crouch;
    }

    private void BuildGraph()
    {
        DestroyGraph();

        for (int i = 0; i < _clipPlayables.Length; i++)
            _clipPlayables[i] = default;
        _jumpActive = false;

        _graph = PlayableGraph.Create($"{name}-DuelAnimation");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        var output = AnimationPlayableOutput.Create(_graph, "DuelAnimation", _animator);
        _mixer = AnimationMixerPlayable.Create(_graph, 4);
        output.SetSourcePlayable(_mixer);

        ConnectClip(DuelAnimState.Idle, _idleClip);
        ConnectClip(DuelAnimState.Walk, _walkClip);
        ConnectClip(DuelAnimState.Jump, _jumpClip);
        ConnectClip(DuelAnimState.Crouch, _crouchClip);

        for (int i = 0; i < _weights.Length; i++)
            _weights[i] = 0f;

        _current = DuelAnimState.Idle;
        _requested = DuelAnimState.Idle;
        _graph.Play();
    }

    private void ConnectClip(DuelAnimState state, AnimationClip clip)
    {
        if (clip == null)
            return;

        var clipPlayable = AnimationClipPlayable.Create(_graph, clip);
        clipPlayable.SetDuration(clip.length);
        _clipPlayables[(int)state] = clipPlayable;
        _graph.Connect(clipPlayable, 0, _mixer, (int)state);
    }

    private void DestroyGraph()
    {
        if (_graph.IsValid())
        {
            _graph.Stop();
            _graph.Destroy();
        }
        _mixer = default;
    }

    private AnimationClip ClipFor(DuelAnimState state)
    {
        switch (state)
        {
            case DuelAnimState.Walk: return _walkClip;
            case DuelAnimState.Jump: return _jumpClip;
            case DuelAnimState.Crouch: return _crouchClip;
            default: return _idleClip;
        }
    }
}
