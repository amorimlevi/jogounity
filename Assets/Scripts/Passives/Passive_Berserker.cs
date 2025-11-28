using UnityEngine;
using Fusion;

public class Passive_Berserker : BasePassive
{
    [Header("Berserker Settings")]
    [Tooltip("Quanto % de Attack Speed ganha para cada 1% de vida perdida.")]
    public float attackSpeedPerMissingHealth = 0.01f; // 1% por 1%
    
    public override void Spawned()
    {
        base.Spawned();
        passiveName = "Berserker";
        description = "Ganha velocidade de ataque conforme perde vida.";
    }

    public override void OnTakeDamage(HeroStats attacker, int amountTaken)
    {
        // Só roda no servidor/dono
        if (!Object.HasStateAuthority) return;

        RecalculateSpeed();
    }

    public override void OnBattleEnd()
    {
        if (!Object.HasStateAuthority) return;
        // Reseta para o valor base se quiser, ou o HeroStats já faz reset?
        // O HeroStats.ResetHealth() não reseta AttackSpeed, então devemos resetar aqui.
        if (stats != null)
        {
            stats.attackSpeed = stats.startAttackSpeed;
        }
    }

    void RecalculateSpeed()
    {
        if (stats == null) return;

        float missingHealthPercent = 1.0f - ((float)stats.currentHealth / stats.maxHealth);
        // Garante que não seja negativo
        if (missingHealthPercent < 0) missingHealthPercent = 0;

        float speedBonus = 1.0f + (missingHealthPercent * attackSpeedPerMissingHealth * 100f);
        
        // Exemplo: 50% vida faltando -> 0.5 * 1% * 100 = 0.5 (50% bonus) -> Speed * 1.5
        
        stats.attackSpeed = stats.startAttackSpeed * speedBonus;
        
        Debug.Log($"[PASSIVA BERSERKER] {name} perdeu vida! HP: {stats.currentHealth}/{stats.maxHealth}. Nova Speed: {stats.attackSpeed:F2} (Bônus: {(speedBonus-1)*100:F0}%)");
    }
}
