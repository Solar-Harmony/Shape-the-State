using System.Collections.Generic;
using UnityEngine;

namespace ShapeTheState.Duels
{
    [CreateAssetMenu(fileName = "New Combat Set", menuName = "Shape the State/Combat/Combat Kit")]
    public class CombatKitSO : ScriptableObject
    {
        public List<WeaponSO> Weapons;
    }
}