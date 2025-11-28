using UnityEngine;

public class Melee : MonoBehaviour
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
            stats.maxHealth = 120;    // HP Balanceado
            stats.defense = 2;        // Leve defesa
            stats.attackDamage = 15;  // Bom dano
            stats.attackSpeed = 1.2f; // Rápido
            
            // Stats especiais
            stats.lifeSteal = 10;     // Recupera um pouco de vida
        }

        if (ai != null)
        {
            ai.attackRange = 1.5f;    // Curto alcance
            ai.attackCooldown = 0.8f; // Bate rápido
        }
        */
    }
}
