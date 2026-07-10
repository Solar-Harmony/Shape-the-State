using UnityEngine;

namespace ShapeTheState.Gameplay.Character;

public class KingdomGuard : MonoBehaviour
{
    [SerializeField] private Transform _outsidePosition;
    [SerializeField] private float _delay;

    private Vector2 _thronePosition;
    private Vector2 _cachedOutsidePosition;

    public Vector2 ThronePosition => _thronePosition;
    public Vector2 OutsidePosition => _cachedOutsidePosition;
    public float Delay => _delay;

    private void Awake()
    {
        _thronePosition = transform.position;
        _cachedOutsidePosition = _outsidePosition.position;
    }

    public void SetPosition(Vector2 position)
    {
        Vector3 current = transform.position;
        transform.position = new Vector3(position.x, position.y, current.z);
    }
}
