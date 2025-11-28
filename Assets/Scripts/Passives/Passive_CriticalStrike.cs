using UnityEngine;
using Fusion;

public class Passive_CriticalStrike : BasePassive
{
    [Header("Critical Settings")]
    public int critChance = 20; // 20%
    public float critMultiplier = 2.0f; // 2x Dano

    public override void Spawned()
    {
        base.Spawned();
        passiveName = "Critical Strike";
        description = "Tem chance de causar dano duplo nos ataques.";
    }

    public override int ModifyOutgoingDamage(int originalDamage, HeroStats target)
    {
        // Sorteia o crítico
        if (Random.Range(0, 100) < critChance)
        {
            int newDamage = Mathf.RoundToInt(originalDamage * critMultiplier);
            
            Debug.Log($"[PASSIVA CRITICAL] {name} causou CRÍTICO! Dano Base: {originalDamage} -> Dano Final: {newDamage}");

            // Feedback visual (opcional - precisaria expor o método de texto flutuante no HeroStats)
            if (stats != null)
            {
                stats.RPC_ShowFloatingText("CRIT!", Color.yellow);
            }
            
            return newDamage;
        }
        
        return originalDamage;
    }
}
