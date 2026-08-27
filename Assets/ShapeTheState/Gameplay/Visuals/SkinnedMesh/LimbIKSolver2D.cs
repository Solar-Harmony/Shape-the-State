using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

[DisallowMultipleComponent]
[ExecuteAlways]
public class LimbIKSolver2D : MonoBehaviour
{
    [Tooltip("Proximal bone of the two-bone chain (thigh / upper arm).")]
    [SerializeField] private Transform _upperBone;

    [Tooltip("Distal bone of the two-bone chain (calf / forearm).")]
    [SerializeField] private Transform _lowerBone;

    [Tooltip("Control point at the tip of the lower bone that is pulled onto the target.")]
    [SerializeField] private Transform _effector;

    [Tooltip("Goal the effector is pulled to.")]
    [SerializeField] private Transform _target;

    [Tooltip("Bend side of the middle joint. 0 (default) derives it from the bone's default pose; +1/-1 pins the bend to one side (pole control).")]
    [SerializeField] private float _bendSide;

    [Tooltip("Blend weight (0..1).")]
    [SerializeField, Range(0f, 1f)] private float _weight = 1f;

    private float _upperLength;
    private float _lowerLength;
    private float _defaultBendSide;

    private void Awake()
    {
        if (_upperBone == null || _lowerBone == null || _effector == null || _target == null)
        {
            Debug.LogError($"{name} requires all 3 bones and target to be set.");
            enabled = false;
            return;
        }
        
        CaptureGeometry();
        _defaultBendSide = DetectBendSide();
    }

    private void OnValidate()
    {
        CaptureGeometry();
        if (_upperBone != null && _lowerBone != null && _effector != null && _defaultBendSide == 0f)
            _defaultBendSide = DetectBendSide();
    }

    private void LateUpdate()
    {
        if (_upperLength <= 0f || _lowerLength <= 0f)
            CaptureGeometry();
        
        if (_defaultBendSide == 0f)
            _defaultBendSide = DetectBendSide();
        
        Solve();
    }

    private void CaptureGeometry()
    {
        _upperLength = Vector3.Distance(_upperBone.position, _lowerBone.position);
        _lowerLength = Vector3.Distance(_lowerBone.position, _effector.position);
    }

    private float DetectBendSide()
    {
        Vector2 a = _upperBone.position;
        Vector2 b = _lowerBone.position;
        Vector2 e = _effector.position;
        float cross = (b.x - a.x) * (e.y - b.y) - (b.y - a.y) * (e.x - b.x);
        if (Mathf.Abs(cross) < 1e-6f)
            return 1f;
        return Mathf.Sign(cross);
    }

    private float EffectiveBendSide()
    {
        float bend = _bendSide == 0f ? _defaultBendSide : Mathf.Sign(_bendSide);
        if (_upperBone != null)
        {
            Vector3 ls = _upperBone.lossyScale;
            if (ls.x * ls.y * ls.z < 0f)
                bend = -bend;
        }
        return bend;
    }

    public void Solve()
    {
        if (_upperBone == null || _lowerBone == null || _effector == null || _target == null)
            return;
        
        if (_upperLength <= 0f || _lowerLength <= 0f)
            CaptureGeometry();
        
        if (_defaultBendSide == 0f)
            _defaultBendSide = DetectBendSide();

        Vector2 a = _upperBone.position;
        Vector2 t = _target.position;

        float d = Vector2.Distance(a, t);
        float maxReach = _upperLength + _lowerLength;
        float minReach = Mathf.Abs(_upperLength - _lowerLength);
        d = Mathf.Clamp(d, Mathf.Max(minReach, 1e-4f), Mathf.Max(maxReach, 1e-4f));

        float cosA = (_upperLength * _upperLength + d * d - _lowerLength * _lowerLength) / (2f * _upperLength * d);
        float angleA = Mathf.Acos(Mathf.Clamp(cosA, -1f, 1f));

        float bend = EffectiveBendSide();
        Vector2 dir = (t - a) / d;
        float baseAngle = Mathf.Atan2(dir.y, dir.x);

        float midAngle = baseAngle + bend * angleA;
        Vector2 upperDir = new Vector2(Mathf.Cos(midAngle), Mathf.Sin(midAngle));
        Vector2 b = a + upperDir * _upperLength;
        Vector2 toTarget = t - b;
        Vector2 lowerDir = toTarget.sqrMagnitude < 1e-8f ? -upperDir : toTarget.normalized;

        Quaternion upperRotation = RotationToward(_upperBone, upperDir);
        _upperBone.localRotation = _weight >= 1f ? upperRotation : Quaternion.Slerp(_upperBone.localRotation, upperRotation, _weight);

        Quaternion lowerRotation = RotationToward(_lowerBone, lowerDir);
        _lowerBone.localRotation = _weight >= 1f ? lowerRotation : Quaternion.Slerp(_lowerBone.localRotation, lowerRotation, _weight);
    }

    private static Quaternion RotationToward(Transform bone, Vector2 worldDir)
    {
        Vector3 dir = worldDir;
        if (bone.parent != null)
            dir = bone.parent.InverseTransformVector(dir).normalized;
        return Quaternion.FromToRotation(Vector3.right, dir);
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (_effector == null || _target == null)
            return;

        Gizmos.color = new Color(1f, 0.7f, 0f, 0.9f);
        Gizmos.DrawWireSphere(_effector.position, 0.18f);

        Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.9f);
        Gizmos.DrawWireCube(_target.position, Vector3.one * 0.4f);
    }
#endif
}
