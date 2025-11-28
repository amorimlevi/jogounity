using UnityEngine;

[CreateAssetMenu(fileName = "NewCard", menuName = "Card Game/New Card")]
public class Card : ScriptableObject
{
    [Header("Card Info")]
    public string cardName;
    [TextArea]
    public string description;
    public Sprite artwork;
    public int energyCost = 1; // Custo para jogar a carta na mesa
    
    public enum CardType
    {
        Permanent,
        Temporary
    }
    public CardType cardType = CardType.Permanent;

    [Header("Stats Bonus")]
    public int healthBonus = 0;
    public int damageBonus = 0;
    public int defenseBonus = 0;

    [Header("Special Abilities")]
    [Tooltip("Porcentagem de dano convertido em cura (0-100)")]
    public int lifeSteal = 0;
    [Tooltip("Porcentagem de dano devolvido ao atacante (0-100)")]
    public int thorns = 0;
    [Tooltip("Chance de evitar ataque (0-100)")]
    public int dodgeChance = 0;
    [Tooltip("Aumento de velocidade de ataque em % (ex: 10 = +10% mais rápido)")]
    public int attackSpeedBonus = 0;

    [Header("Critical Hit")]
    [Tooltip("Chance de acerto crítico (0-100)")]
    public int criticalChance = 0;
    [Tooltip("Multiplicador de dano crítico (ex: 1.5 = +50% dano, 2.0 = dobro)")]
    public float criticalMultiplier = 1.5f;
    [Tooltip("Se verdadeiro, o primeiro ataque do round será garantido como Crítico")]
    public bool firstAttackGuaranteedCritical = false;
}
