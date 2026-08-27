using System.Collections.Generic;
using UnityEngine;

namespace ShapeTheState.Gameplay.Visuals;

[DisallowMultipleComponent]
public class ProceduralTail : MonoBehaviour
{
    [Tooltip("Tail segments, root-most first. When left empty, bones named 'tail1'..'tailN' are found automatically under this transform.")]
    [SerializeField] private Transform[] _segments;

    [SerializeField] private float _stiffness = 90f;
    [SerializeField, Range(0f, 0.98f)] private float _damping = 0.72f;
    [SerializeField] private float _wagSpeed = 3.2f;
    [SerializeField] private float _wagAmplitude = 10f;
    [SerializeField] private float _followAmount = 0.55f;
    [SerializeField] private float _momentum = 0.02f;

    private float[] _restAngles;
    private float[] _angles;
    private float[] _velocities;
    private Vector3 _lastRootPosition;

    private void Start()
    {
        if (_segments == null || _segments.Length == 0)
        {
            var found = new List<Transform>();
            var pending = new Queue<Transform>();
            pending.Enqueue(transform);
            int index = 1;
            while (pending.Count > 0)
            {
                var current = pending.Dequeue();
                for (int i = 0; i < current.childCount; i++)
                {
                    var child = current.GetChild(i);
                    if (child.name == "tail" + index)
                    {
                        found.Add(child);
                        pending.Enqueue(child);
                        index++;
                    }
                    else
                    {
                        pending.Enqueue(child);
                    }
                }
            }
            if (found.Count > 0)
                _segments = found.ToArray();
        }

        if (_segments == null || _segments.Length == 0)
        {
            enabled = false;
            return;
        }

        int count = _segments.Length;
        _restAngles = new float[count];
        _angles = new float[count];
        _velocities = new float[count];
        for (int i = 0; i < count; i++)
        {
            _restAngles[i] = _segments[i].localRotation.eulerAngles.z;
            _angles[i] = _restAngles[i];
        }
        _lastRootPosition = transform.position;
    }

    private void LateUpdate()
    {
        if (_angles == null)
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;

        int count = _segments.Length;
        Vector3 rootPosition = transform.position;
        Vector3 rootVelocity = (rootPosition - _lastRootPosition) / dt;
        _lastRootPosition = rootPosition;

        float momentum = (-rootVelocity.x - rootVelocity.y * 0.5f) * _momentum;
        float time = Time.time;

        for (int i = 0; i < count; i++)
        {
            float tipFactor = count > 1 ? i / (float)(count - 1) : 0f;
            float parentDeviation = i == 0 ? 0f : _angles[i - 1] - _restAngles[i - 1];

            float wag = _wagAmplitude * (0.3f + 0.7f * tipFactor)
                        * Mathf.Sin(time * _wagSpeed * Mathf.PI * 2f + i * 0.85f);

            float target = _restAngles[i]
                           + parentDeviation * _followAmount
                           + wag
                           + momentum * (0.2f + 0.8f * tipFactor);

            _velocities[i] += (target - _angles[i]) * _stiffness * dt;
            _velocities[i] *= Mathf.Clamp01(1f - (1f - _damping) * dt * 60f);
            _angles[i] += _velocities[i] * dt;

            _segments[i].localRotation = Quaternion.Euler(0f, 0f, _angles[i]);
        }
    }
}
