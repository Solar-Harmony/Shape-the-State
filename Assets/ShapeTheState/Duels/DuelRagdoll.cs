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
    private float _rootMass;
    private RigidbodyConstraints2D _rootConstraints;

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
        {
            _bones.Add(new Bone
            {
                Transform = collider.transform,
                Collider = collider
            });
        }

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

        // Ragdoll parts never self-collide: the sprite parallax layers must stay free to overlap,
        // and colliding limbs would brace the body upright instead of letting it go limp.
        for (int i = 0; i < _bones.Count; i++)
        {
            for (int j = i + 1; j < _bones.Count; j++)
                Physics2D.IgnoreCollision(_bones[i].Collider, _bones[j].Collider, true);
        }

        var velocity = _rootBody.linearVelocity;
        _rootMass = _rootBody.mass;
        _rootConstraints = _rootBody.constraints;
        _rootBody.mass = MassFor("pelvis");

        // A limp body balanced on straight legs would just fold into a bridge on its own limbs.
        // Let the trunk rotate and give it a small topple kick so it actually falls over.
        _rootBody.constraints = RigidbodyConstraints2D.None;
        _rootBody.angularVelocity += (Random.value < 0.5f ? -1f : 1f) * Random.Range(60f, 120f);
        float angularVelocity = _rootBody.angularVelocity;

        for (int i = 0; i < _bones.Count; i++)
        {
            var bone = _bones[i];

            var body = bone.Collider.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 1f;
            body.mass = MassFor(bone.Transform.name);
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
            joint.limits = LimitsFor(bone);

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

        _rootBody.mass = _rootMass;
        _rootBody.constraints = _rootConstraints;
        _characterController.enabled = true;
        _animationController.Unfreeze();
    }

    /// <summary>Elbows and knees only bend toward the body; everything else gets a symmetric range.</summary>
    private JointAngleLimits2D LimitsFor(Bone bone)
    {
        string name = bone.Transform.name;

        float flexion, hyperextension;
        if (name.StartsWith("forearm"))
        {
            flexion = 110f;
            hyperextension = 5f;
        }
        else if (name.StartsWith("calf"))
        {
            flexion = 105f;
            hyperextension = 5f;
        }
        else
        {
            float range = SymmetricRange(name);
            return new JointAngleLimits2D { min = -range, max = range };
        }

        Vector2 bonePosition = bone.Transform.position;
        Vector2 tip = bone.Transform.childCount > 0
            ? (Vector2)(bone.Transform.GetChild(0).position - bone.Transform.position)
            : (Vector2)bone.Transform.right;
        Vector2 toParent = bone.ParentIndex >= 0
            ? (Vector2)(_bones[bone.ParentIndex].Transform.position - bone.Transform.position)
            : Vector2.up;

        // HingeJoint2D.jointAngle is negative when the child rotates counter-clockwise, so a
        // counter-clockwise cross (flexion) maps to the negative side of the limit range.
        float cross = tip.x * toParent.y - tip.y * toParent.x;
        return cross >= 0f
            ? new JointAngleLimits2D { min = -flexion, max = hyperextension }
            : new JointAngleLimits2D { min = -hyperextension, max = flexion };
    }

    private static float SymmetricRange(string boneName)
    {
        if (boneName == "pelvis" || boneName.StartsWith("spine")) return 12f;
        if (boneName == "neck") return 15f;
        if (boneName == "head") return 20f;
        if (boneName.StartsWith("upperarm")) return 80f;
        if (boneName.StartsWith("hand")) return 45f;
        if (boneName.StartsWith("thigh")) return 95f;
        if (boneName.StartsWith("pastern")) return 40f;
        if (boneName.StartsWith("toes")) return 35f;
        if (boneName.StartsWith("tail")) return 25f;
        if (boneName.StartsWith("ear")) return 40f;
        return 20f;
    }

    /// <summary>Body-part masses: a heavy trunk and head with light, tapering extremities.</summary>
    private static float MassFor(string boneName)
    {
        if (boneName == "pelvis") return 5f;
        if (boneName == "spine3") return 3.5f;
        if (boneName == "spine2" || boneName == "spine1") return 3f;
        if (boneName == "neck") return 1.2f;
        if (boneName == "head") return 4f;
        if (boneName == "belly") return 2f;
        if (boneName == "butt") return 1.5f;
        if (boneName == "breasts") return 0.8f;
        if (boneName.StartsWith("ear")) return 0.15f;
        if (boneName.StartsWith("upperarm")) return 1.2f;
        if (boneName.StartsWith("forearm")) return 0.8f;
        if (boneName.StartsWith("hand")) return 0.3f;
        if (boneName.StartsWith("thigh")) return 2.5f;
        if (boneName.StartsWith("calf")) return 1.5f;
        if (boneName.StartsWith("pastern")) return 0.5f;
        if (boneName.StartsWith("toes")) return 0.3f;
        if (boneName.StartsWith("tail"))
        {
            int segment = 1;
            int.TryParse(boneName.Substring("tail".Length), out segment);
            return Mathf.Max(0.25f, 0.7f - (segment - 1) * 0.1f);
        }
        return 0.5f;
    }

    private int IndexOf(Transform transform)
    {
        for (int i = 0; i < _bones.Count; i++)
            if (_bones[i].Transform == transform)
                return i;
        return -1;
    }
}
