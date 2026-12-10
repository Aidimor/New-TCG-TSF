using UnityEngine;

namespace Combatants
{
    public enum CounterCondition
    {
        // --- Basadas en las 2 cartas que jugó el enemigo ---
        EnemyPlayedBuff,              // El enemigo jugó al menos 1 carta Buff
        EnemyPlayedTwoBuffs,          // El enemigo jugó 2 cartas Buff en el mismo turno
        EnemyPlayedSpecialEffect,     // El enemigo jugó al menos 1 carta Special Effect
        EnemyPlayedTwoSpecialEffects, // El enemigo jugó 2 cartas Special Effect
        EnemyPlayedCounterTrap,       // El enemigo también colocó una Counter Trap (contra-trampa)
        EnemyPlayedMatchingPair,      // Las 2 cartas del enemigo son del mismo tipo
        EnemyPlayedMixedPair,         // Las 2 cartas del enemigo son de distinto tipo

        // --- Basadas en los 4 Elementos (Thermal, Cryo, Voltaic, Kinetic) ---
        EnemyHasElementAdvantage,     // La Girl enemiga ataca con ventaja elemental (1.25x)
        SelfHasElementDisadvantage,   // Tu Girl está en desventaja elemental (0.75x)
        MutualVolatilityClash,        // Choque volátil mutuo (Thermal vs Cryo o Voltaic vs Kinetic)
        SameElementMirrorClash,       // Ambas Girls tienen exactamente el mismo elemento
        EnemyIsThermal,               // La Girl enemiga es Thermal
        EnemyIsCryo,                  // La Girl enemiga es Cryo
        EnemyIsVoltaic,               // La Girl enemiga es Voltaic
        EnemyIsKinetic,               // La Girl enemiga es Kinetic

        // --- Basadas en HP y Daño del Choque ---
        IncomingDamageAboveThreshold, // El daño entrante supera el umbral indicado
        SelfHPBelow50Percent,         // Tu Girl tiene menos del 50% de HP
        SelfHPBelow25Percent,         // Tu Girl está en estado crítico (<25% HP)
        EnemyHPAbove75Percent,        // La Girl enemiga tiene más del 75% de HP
        LethalBlowPrevention,         // El ataque enemigo dejaría a tu Girl en 0 HP

        // --- Basadas en la Barra de 3 Habilidades y el Ciclo de 8 Cartas ---
        EnemyActivatedSkill1,         // La Girl enemiga activó su Skill 1 este turno
        EnemyActivatedSkill2,         // La Girl enemiga activó su Skill 2 este turno
        EnemyActivatedSkill3,         // La Girl enemiga activó su Skill 3 (definitiva) este turno
        EnemySkillBarFull,            // El enemigo tiene su barra de habilidades al máximo
        EnemyDeckReshuffledThisTurn,  // El mazo de 8 cartas del enemigo se barajó este turno
        EnemyWonPreviousClash         // El enemigo ganó el intercambio de daño del turno anterior
    }

    public enum CounterPunishmentType
    {
        None,
        NegateEnemyCards,             // Cancela la(s) carta(s) del enemigo este turno
        ReflectDamage,                // Devuelve daño fijo o porcentual al enemigo
        AbsorbDamageAsHeal,           // Convierte el daño recibido en curación de HP
        AbsorbDamageAsShield,         // Convierte el daño recibido en escudo temporal
        StealEnemyBuff,               // Roba el Buff del enemigo y se lo aplica a tu Girl
        DrainEnemySkillCharge,        // Vacía carga de la barra de 3 habilidades del enemigo
        ChargeOwnSkillBar,            // Llena puntos en la barra de 3 habilidades de tu Girl
        CancelEnemySkillActivation,   // Interrumpe y cancela la Skill que iba a lanzar la Girl enemiga
        InvertElementalAdvantage,     // Invierte la ventaja elemental durante este choque
        ForceStrikeFirst,             // Tu Girl golpea primero (si mata al enemigo, anula su golpe)
        RevealEnemyFaceDownDiscard,   // Revela las 2 cartas que el enemigo descartó boca abajo
        LockEnemyCenterMarket         // Bloquea al enemigo de comprar en el Center Market al final del turno
    }

    [CreateAssetMenu(
        fileName = "NewCounterTrapCard",
        menuName = "Combatants/Cards/Counter Trap Card",
        order = 3)]
    public class CounterTrapCardSO : ScriptableObject
    {
        [Header("Card Identity")]
        public string cardName = "New Counter Trap";
        public Texture2D cardTexture;

        [TextArea(2, 4)]
        public string description;

        [Header("1. Activation Condition (When It Flips)")]
        public CounterCondition triggerCondition = CounterCondition.EnemyPlayedBuff;

        [Tooltip("Usado si la condición es IncomingDamageAboveThreshold")]
        [Range(0, 100)]
        public int damageThreshold = 20;

        [Header("2. Primary & Secondary Punishment")]
        public CounterPunishmentType primaryPunishment = CounterPunishmentType.NegateEnemyCards;
        public CounterPunishmentType secondaryPunishment = CounterPunishmentType.None;

        [Header("3. Effect Values")]
        public bool negateEnemyFirstCard = true;
        public bool negateAllEnemyCards = false;

        [Range(0, 100)]
        public int flatReflectOrBonusDamage = 0;

        [Range(0f, 2f)]
        [Tooltip("0.5 = refleja 50% del daño entrante; 1.0 = 100%; 1.5 = 150%")]
        public float reflectDamagePercent = 0f;

        [Range(0f, 1f)]
        [Tooltip("Porcentaje del daño entrante reducido o absorbido (0.5 = 50%)")]
        public float damageReductionPercent = 0f;

        [Range(0, 100)]
        public int healOrShieldAmount = 0;

        [Range(0, 6)]
        public int skillChargeDelta = 0;
    }
}