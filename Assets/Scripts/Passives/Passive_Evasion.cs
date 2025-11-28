using UnityEngine;
using Fusion;

public class Passive_Evasion : BasePassive
{
    [Header("Evasion Settings")]
    [Tooltip("Chance extra de desviar de ataques (0-100). Soma com o stat base.")]
    public int bonusDodgeChance = 25;

    public override void Spawned()
    {
        base.Spawned();
        passiveName = "Evasão Sombria";
        description = "Tem alta chance de desviar completamente de ataques inimigos.";

        // Aplica o bônus de evasão aos stats base
        if (stats != null && Object.HasStateAuthority)
        {
            stats.dodgeChance += bonusDodgeChance;
            Debug.Log($"[PASSIVA EVASION] {name} ganhou +{bonusDodgeChance}% de Dodge. Total: {stats.dodgeChance}%");
        }
    }

    public override int ModifyIncomingDamage(int damageAmount, HeroStats attacker)
    {
        if (stats == null) return damageAmount;

        // Calcula chance total (Base + Bônus)
        // Nota: O bonus já foi somado no Spawned, mas usamos o valor atual do stat
        int currentDodge = stats.dodgeChance;

        // Sorteia a evasão
        if (Random.Range(0, 100) < currentDodge)
        {
            Debug.Log($"[PASSIVA EVASION] {name} DESVIOU do ataque!");
            
            // Feedback visual
            stats.RPC_ShowFloatingText("DODGE!", Color.cyan);
            
            // Retorna 0 de dano (anula o ataque)
            return 0;
        }

        return damageAmount;
    }
}
