using System.Collections.Generic;
using ShapeTheState.Gameplay.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShapeTheState.Duels;

/// <summary>
/// Toggles the player puppet between its animated pose and a fully simulated 2D ragdoll.
/// While ragdolling, every bone (any transform carrying a <see cref="CapsuleCollider2D"/>) gets
/// a <see cref="Rigidbody2D"/> and a <see cref="HingeJoint2D"/> chained to its nearest bone
/// ancestor; the root bone hinges to the Physics Root body. The bodies are removed again when
/// leaving ragdoll so the bone colliders stay compound colliders of the locomotion body (that is
/// what lets the puppet stand on the floor). Toggled with the hard-coded R key.
/// </summary>
[DisallowMultipleComponent]
public class DuelRagdoll : MonoBehaviour
{
    [SerializeField] private DuelAnimationController _animationController;
    [SerializeField] private DuelCharacterController _characterController;
    [SerializeField] private Rigidbody2D _rootBody;

    private readonly List<Bone> _bones = new();
    private readonly List<MonoBehaviour> _boneDrivers = new();
    private bool _isRagdoll;

    public bool IsRagdoll => _isRagdoll;

    private sealed class Bone
    {
        public Transform Transform;
        public CapsuleCollider2D Collider;
        public Rigidbody2D Body;
        public HingeJoint2D Joint;
        public int ParentIndex = -1;
    }

    private void Awake()
    {
        if (_animationController == null)
            throw new System.InvalidOperationException($"{name}: DuelRagdoll requires a DuelAnimationController.");
        if (_characterController == null)
            throw new System.InvalidOperationException($"{name}: DuelRagdoll requires a DuelCharacterController.");
        if (_rootBody == null)
            throw new System.InvalidOperationException($"{name}: DuelRagdoll requires the Physics Root Rigidbody2D.");

        foreach (var collider in GetComponentsInChildren<CapsuleCollider2D>(true))
            _bones.Add(new Bone { Transform = collider.transform, Collider = collider });

        foreach (var driver in GetComponentsInChildren<BoneJiggle>(true))
            _boneDrivers.Add(driver);
        foreach (var driver in GetComponentsInChildren<ProceduralTail>(true))
            _boneDrivers.Add(driver);

        for (int i = 0; i < _bones.Count; i++)
        {
            var parent = _bones[i].Transform.parent;
            while (parent != null)
            {
                int index = IndexOf(parent);
                if (index >= 0)
                {
                    _bones[i].ParentIndex = index;
                    break;
                }
                parent = parent.parent;
            }
        }
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            SetRagdoll(!_isRagdoll);
    }

    public void SetRagdoll(bool ragdoll)
    {
        if (_isRagdoll == ragdoll)
            return;

        _isRagdoll = ragdoll;

        if (ragdoll)
            EnterRagdoll();
        else
            ExitRagdoll();
    }

    private void EnterRagdoll()
    {
        _animationController.Freeze();
        _characterController.enabled = false;

        // Rest pose is still intact here, so decide self-collision now: hinged and already
        // overlapping pairs stay disabled, everything else may collide.
        for (int i = 0; i < _bones.Count; i++)
        {
            for (int j = i + 1; j < _bones.Count; j++)
            {
                bool hinged = _bones[i].ParentIndex == j || _bones[j].ParentIndex == i;
                bool overlapping = _bones[i].Collider.Distance(_bones[j].Collider).isOverlapped;
                Physics2D.IgnoreCollision(_bones[i].Collider, _bones[j].Collider, hinged || overlapping);
            }
        }

        var velocity = _rootBody.linearVelocity;
        float angularVelocity = _rootBody.angularVelocity;

        for (int i = 0; i < _bones.Count; i++)
        {
            var bone = _bones[i];
            var size = bone.Collider.bounds.size;

            var body = bone.Collider.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 1f;
            body.mass = Mathf.Clamp(size.x * size.y * 0.5f, 0.2f, 5f);
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.linearVelocity = velocity;
            body.angularVelocity = angularVelocity;
            bone.Body = body;
        }

        for (int i = 0; i < _bones.Count; i++)
        {
            var bone = _bones[i];
            var connectedBody = bone.ParentIndex >= 0 ? _bones[bone.ParentIndex].Body : _rootBody;

            var joint = bone.Collider.gameObject.AddComponent<HingeJoint2D>();
            joint.connectedBody = connectedBody;
            joint.autoConfigureConnectedAnchor = false;
            joint.anchor = Vector2.zero;
            joint.connectedAnchor = connectedBody.transform.InverseTransformPoint(bone.Transform.position);
            joint.enableCollision = false;
            joint.useLimits = true;

            var limits = joint.limits;
            float range = LimitRange(bone.Transform.name);
            limits.min = -range;
            limits.max = range;
            joint.limits = limits;

            bone.Joint = joint;
        }

        for (int i = 0; i < _boneDrivers.Count; i++)
            _boneDrivers[i].enabled = false;
    }

    private void ExitRagdoll()
    {
        for (int i = 0; i < _bones.Count; i++)
        {
            if (_bones[i].Joint != null)
            {
                Destroy(_bones[i].Joint);
                _bones[i].Joint = null;
            }
        }

        for (int i = 0; i < _bones.Count; i++)
        {
            if (_bones[i].Body != null)
            {
                Destroy(_bones[i].Body);
                _bones[i].Body = null;
            }
        }

        for (int i = 0; i < _boneDrivers.Count; i++)
            _boneDrivers[i].enabled = true;

        _characterController.enabled = true;
        _animationController.Unfreeze();
    }

    private int IndexOf(Transform transform)
    {
        for (int i = 0; i < _bones.Count; i++)
            if (_bones[i].Transform == transform)
                return i;
        return -1;
    }

    private static float LimitRange(string boneName)
    {
        if (boneName.StartsWith("upperarm")) return 100f;
        if (boneName.StartsWith("forearm")) return 90f;
        if (boneName.StartsWith("hand")) return 60f;
        if (boneName.StartsWith("thigh")) return 80f;
        if (boneName.StartsWith("calf")) return 90f;
        if (boneName.StartsWith("pastern")) return 55f;
        if (boneName.StartsWith("toes")) return 45f;
        if (boneName.StartsWith("tail")) return 40f;
        if (boneName.StartsWith("ear")) return 50f;
        if (boneName == "head") return 35f;
        if (boneName == "neck") return 30f;
        return 30f;
    }
}
