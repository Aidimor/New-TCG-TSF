using UnityEngine;

namespace Combatants
{
    [CreateAssetMenu(
        fileName = "NewBuffCard",
        menuName = "Combatants/Cards/Buff Card",
        order = 1)]
    public class BuffCardSO : ScriptableObject
    {
        public string cardName = "New Buff";
     

        [TextArea(2, 3)]
        public string description;

        [Header("Stat & Vitality Boosts")]
        public int flatAttackBonus = 0;
        [Range(0, 100)]
        public float attackBonusPercent = 0f; // ej. 0.25f = +25%

   
        public int healHP = 0;
        [Range(0, 100)]
        public float healPercentage = 0f; // ej. 0.25f = +25%

        public float _sparkCharge;


    }
}