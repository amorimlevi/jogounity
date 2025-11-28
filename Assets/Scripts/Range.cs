using UnityEngine;

public class Range : MonoBehaviour
{
    void Awake()
    {
        // Configurações agora são definidas no PREFAB (Inspector)
        // para permitir edição visual.

        /*
        // CÓDIGO ANTIGO (Hardcoded)
        // Mantido comentado para referência dos valores originais

        HeroStats stats = GetComponent<HeroStats>();
        AutoBattlerAI ai = GetComponent<AutoBattlerAI>();

        if (stats != null)
        {
            stats.maxHealth = 70;     // Pouco HP (Glass Cannon)
            stats.defense = 0;        // Sem defesa
            stats.attackDamage = 12;  // Dano decente
            stats.attackSpeed = 1.5f; // Muito rápido
            
            // Stats especiais
            stats.dodgeChance = 15;   // Chance de esquiva
        }

        if (ai != null)
        {
            ai.attackRange = 6.0f;    // Longo alcance!
            ai.attackCooldown = 0.6f; // Dispara rápido
        }
        */
    }
}
