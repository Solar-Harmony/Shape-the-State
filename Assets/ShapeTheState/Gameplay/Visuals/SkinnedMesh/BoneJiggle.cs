using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

[DisallowMultipleComponent]
public class BoneJiggle : MonoBehaviour
{
    [Tooltip("Spring stiffness pulling the bone toward its rest pose.")]
    [SerializeField] 
    private float _stiffness = 90f;

    [Tooltip("Higher = less overshoot. Values around 0.7 keep a soft, readable bounce.")]
    [SerializeField, Range(0f, 0.98f)] 
    private float _damping = 0.7f;

    [Tooltip("How strongly vertical acceleration of the parent bone pushes this one (bounce).")]
    [SerializeField] 
    private float _bounceStrength = 6f;

    [Tooltip("+1 or -1: which local Z direction gravity sags this bone.")]
    [SerializeField] 
    private float _sagDirection = 1f;

    [Tooltip("Permanent droop in degrees, added to the rest pose (e.g. a heavy belly).")]
    [SerializeField] 
    private float _sagDegrees = 0f;

    [SerializeField] 
    private Transform _parent;
    
    private float _restAngle;
    private float _currentAngle;
    private float _velocity;
    private Vector3 _lastParentPosition;
    private Vector3 _parentVelocity;
    private bool _hasPrevious;

    private void Start()
    {
        _restAngle = transform.localRotation.eulerAngles.z;
        _currentAngle = _restAngle;
        _lastParentPosition = _parent.position;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        Vector3 parentPosition = _parent.position;
        Vector3 velocity = (parentPosition - _lastParentPosition) / dt;
        Vector3 acceleration = _hasPrevious ? (velocity - _parentVelocity) / dt : Vector3.zero;
        _parentVelocity = velocity;
        _lastParentPosition = parentPosition;
        _hasPrevious = true;

        float target = _restAngle + _sagDegrees;

        _velocity += (target - _currentAngle) * _stiffness * dt;
        _velocity += _sagDirection * (-acceleration.x) * _bounceStrength * dt;
        _velocity += _sagDirection * (-acceleration.y) * _bounceStrength * dt;
        _velocity *= Mathf.Clamp01(1f - (1f - _damping) * dt * 60f);

        _currentAngle += _velocity * dt;

        transform.localRotation = Quaternion.Euler(0f, 0f, _currentAngle);
    }
}
