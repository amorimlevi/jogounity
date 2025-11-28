using UnityEngine;
using UnityEngine.AI;
using Fusion;

public class AssassinUltimate : BaseUltimate
{
    [Header("Assassin Settings")]
    public float damageMultiplier = 4.0f;
    public bool resetBlinkCooldown = true;

    public override void ExecuteUltimate(Transform target)
    {
        if (ownerStats == null || target == null) return;

        // Lógica do Assassino: Teleporta para as costas antes de bater
        Vector3 behindPos = target.position - (target.forward * 1.0f);
        
        // Tenta achar posição válida no NavMesh
        if (NavMesh.SamplePosition(behindPos, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
        {
            // Teleporta visual e logicamente
            ownerAI.transform.position = hit.position;
            ownerAI.transform.LookAt(target.position);
            
            // Se tiver NavMeshAgent, reseta ele
            var agent = ownerAI.GetComponent<NavMeshAgent>();
            if (agent != null) agent.Warp(hit.position);
        }

        // Causa Dano Crítico Garantido
        HeroStats targetStats = target.GetComponent<HeroStats>();
        if (targetStats != null)
        {
            int damage = Mathf.CeilToInt(ownerStats.attackDamage * damageMultiplier);
            
            // Mostra texto específico
            ownerStats.RPC_ShowFloatingText("ASSASSINATE!", Color.red);
            
            targetStats.TakeDamage(damage, ownerStats);
        }

        // Reseta o cooldown do Blink do AutoBattlerAI (se eu tivesse acesso fácil a ele)
        // Como blinkTime é privado no AutoBattlerAI, não consigo resetar diretamente sem mudar o AI.
        // Mas o teleport já posicionou ele, então ele vai bater.
        
        Debug.Log($"{gameObject.name} EXECUTOU ASSASSINATO em {target.name}!");
    }
}
