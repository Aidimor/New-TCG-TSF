using UnityEngine;

namespace BuffCard
{
    public enum ComboCondition
    {
        // --- Condiciones basadas en TUS cartas y estado en este choque ---
        SelfPlayedBuffThisTurn,           // Jugaste al menos 1 carta Buff este turno
        SelfPlayedCounterTrapThisTurn,    // Colocaste al menos 1 Counter Trap este turno
        SelfPlayedTwoSpecialEffects,      // Jugaste 2 cartas Special Effect este turno
        SelfHPBelowHalf,                  // El HP de tu Girl está por debajo del 50%
        //SelfHPBelowQuarter,               // El HP de tu Girl está por debajo del 25%
        //SelfHPAbove75Percent,             // El HP de tu Girl está por encima del 75%
        //SelfHasElementAdvantage,          // Tu Girl tiene ventaja elemental (1.25x) este choque
        SelfHasElementDisadvantage,       // Tu Girl tiene desventaja elemental (0.75x) este choq*/ue
        SelfSkillBarTier1OrHigher,        // Tu Girl alcanzó al menos el Nivel 1 de su barra de 3 habilidades
        //SelfSkillBarTier2OrHigher,        // Tu Girl alcanzó al menos el Nivel 2 de su barra de 3 habilidades
        //SelfSkillBarTier3Ready,           // Tu Girl alcanzó el Nivel 3 de su barra de 3 habilidades
        //SelfDeckReshuffledThisTurn,       // Tu mazo de 8 cartas se barajó este turno

        // --- Condiciones basadas en la Girl o cartas del ENEMIGO ---
        EnemyPlayedAnyCardThisTurn,       // El enemigo jugó al menos 1 carta este turno
        EnemyPlayedBuffThisTurn,          // El enemigo jugó al menos 1 carta Buff este turno
        EnemyPlayedSpecialEffectThisTurn, // El enemigo jugó al menos 1 carta Special Effect este turno
        EnemyPlayedCounterTrapThisTurn,   // El enemigo colocó al menos 1 Counter Trap este turno
        EnemySkillBarTier1OrHigher,        // Tu Girl alcanzó al menos el Nivel 1 de su barra de 3 habilidades
        //EnemyHPBelowHalf,                 // El HP de la Girl enemiga está por debajo del 50%
        //EnemyHPAboveHalf,                 // El HP de la Girl enemiga está por encima del 50%
        //MutualVolatilityClash,            // Choque elemental de alta volatilidad mutua
        SameElementMirrorClash            // Ambas Girls comparten el mismo elemento
    }

    public enum OwnSpecialEffectType
    {
        None,
        ElementalSurgeStrike,     // Dispara daño extra de su elemento tras el choque automático
        SkillGaugeBoost,          // Suma carga a la barra de 3 habilidades de tu Girl
        VitalityHealAndShield,    // Restaura HP y/o otorga escudo temporal a tu Girl
        EnemySkillChargeDrain,    // Drena carga de la barra de 3 habilidades del enemigo
        EnemyAttackSuppression,   // Reduce el ataque de la Girl enemiga en este choque
        CenterMarketTokenBonus,   // Otorga Tokens extra para el Center Market del final del turno
        LockEnemyMarketPurchase,  // Impide al enemigo comprar en el Center Market este turno
        RecycleDiscardToDeck      // Devuelve una carta descartada boca abajo al mazo de 8 cartas
    }

    [CreateAssetMenu(
        fileName = "NewSpecialEffectCard",
        menuName = "Combatants/Cards/Special Effect Card",
        order = 2)]
    public class SpecialEffectCardSO : ScriptableObject
    {
        [Header("Card Identity")]
        public string cardName = "New Special Effect";
        public Texture2D cardTexture;
        public Sprite _iconSprite;
        public int _cost;
        [TextArea(2, 4)]
        public string description;

        [Header("1. Combo Condition")]
        public ComboCondition comboCondition = ComboCondition.SelfPlayedBuffThisTurn;

        [Tooltip("Si es true, el efecto propio solo ocurre cuando se cumple la condición; si es false, ocurre base y se potencia al cumplirse")]
        public bool requireConditionToTrigger = true;

        [Header("2. Own Special Effect")]
        public OwnSpecialEffectType ownEffect = OwnSpecialEffectType.ElementalSurgeStrike;

        [Range(0, 100)]
        public int effectValue = 20;

        [Range(0, 6)]
        public int skillChargeValue = 1;

        [Range(1f, 3f)]
        [Tooltip("Multiplicador aplicado al efecto propio si se cumple la condición")]
        public float comboMultiplier = 1.5f;
    }
}