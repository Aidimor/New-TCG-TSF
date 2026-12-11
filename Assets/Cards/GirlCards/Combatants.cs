using UnityEngine;

namespace Combatants
{
    public enum ReactorElement
    {
        Thermal, // Fire / Heat
        Cryo,    // Ice / Coolant
        Voltaic, // Lightning
        Kinetic  // Metal / Force
    }

    [CreateAssetMenu(
        fileName = "NewCardGirl",
        menuName = "Combatants/Card Girl",
        order = 1)]
    public class CardGirlSO : ScriptableObject
    {
        public string girlName = "New Girl";
        public ReactorElement element = ReactorElement.Kinetic;

        [Min(1)]
        public int hp = 100;

        [Min(0)]
        public int attack = 15;

        public Texture2D portraitTexture;

        [System.Serializable]
        public class Skills
        {
            public string _description;
        }
        public Skills[] _skills;
    }
}