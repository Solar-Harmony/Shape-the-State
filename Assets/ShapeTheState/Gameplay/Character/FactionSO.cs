using CleanLocalizedStringInspector;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay;

[CreateAssetMenu(menuName = "Shape the State/Faction")]
public class FactionSO : ScriptableObject
{
    [CleanLocalizedString]
    public LocalizedString Name;
}