using UnityEngine;

public class Tanque : MonoBehaviour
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
            stats.maxHealth = 200;    // Muito HP
            stats.defense = 5;        // Defesa natural
            stats.attackDamage = 8;   // Dano baixo
            stats.attackSpeed = 0.8f; // Lento
            
            // Stats especiais
            stats.thorns = 20;        // Devolve 20% do dano
        }

        if (ai != null)
        {
            ai.attackRange = 1.5f;    // Curto alcance
            ai.attackCooldown = 1.5f; // Demora mais para bater
        }
        */
    }
}
