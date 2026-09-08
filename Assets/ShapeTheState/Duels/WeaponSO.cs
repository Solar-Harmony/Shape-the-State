using System.Collections.Generic;
using CleanLocalizedStringInspector;
using UnityEngine;
using UnityEngine.Localization;

namespace ShapeTheState.Duels
{
    [CreateAssetMenu(fileName = "New Weapon", menuName = "Solar Harmony/Combat/Weapon")]
    public class WeaponSO : ScriptableObject
    {
        [CleanLocalizedString]
        public LocalizedString Name;
        public List<Attack> Attacks;
    }
}