using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ShapeTheState.Duels
{
    public class DuelAnimationController : MonoBehaviour
    {
        [Header("Base Animations")]
        [SerializeField] private AnimationClip _idleClip;
        [SerializeField] private AnimationClip _walkClip;
        [SerializeField] private AnimationClip _jumpClip;
        [SerializeField] private AnimationClip _crouchClip;
        
        private Animator _animator;
        private PlayableGraph _graph;
        private AnimationPlayableOutput _output;
        private AnimationMixerPlayable _mixer;

        private void Start()
        {
            _animator = GetComponent<Animator>();
            _output = AnimationPlayableOutput.Create(_graph, "DuelAnimation", _animator);
            _mixer = AnimationMixerPlayable.Create(_graph, 2);
            _output.SetSourcePlayable(_mixer);
            
            
        }
    }
}