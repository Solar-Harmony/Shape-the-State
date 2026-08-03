using System;
using CleanLocalizedStringInspector;
using ShapeTheState.Gameplay.Dialogue.Sequence;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Gameplay.Factions;

[CreateAssetMenu(menuName = "Shape the State/Faction")]
public class FactionSO : ScriptableObject
{
    [CleanLocalizedString]
    public LocalizedString Name;
}