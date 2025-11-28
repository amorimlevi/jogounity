using UnityEngine;
using Fusion;

public abstract class BaseUltimate : NetworkBehaviour
{
    [Header("Base Settings")]
    public string ultimateName = "Ultimate";
    public UltimateTriggerType triggerType = UltimateTriggerType.Mana;
    
    [Header("Trigger Settings")]
    public float cooldownDuration = 8.0f;
    public int hitCountRequired = 3;
    public float lowHealthThreshold = 0.3f;
    public float rngChance = 20f;

    protected AutoBattlerAI ownerAI;
    protected HeroStats ownerStats;

    public override void Spawned()
    {
        Init(GetComponent<AutoBattlerAI>(), GetComponent<HeroStats>());
    }

    public void Init(AutoBattlerAI ai, HeroStats stats)
    {
        ownerAI = ai;
        ownerStats = stats;
    }

    // Verifica se as condições básicas estão atendidas
    public virtual bool CanActivate(float lastUltTime, int currentHitCount, bool lowHealthUsed)
    {
        // Se stats for nulo, tenta buscar (safety check)
        if (ownerStats == null) ownerStats = GetComponent<HeroStats>();
        if (ownerStats == null) return false;

        // Se AI for nulo, tenta buscar
        if (ownerAI == null) ownerAI = GetComponent<AutoBattlerAI>();
        if (ownerAI == null || ownerAI.Runner == null) return false;
        
        // Regra Global: Ult só libera no Round 2 (exemplo)
        if (GameManager.Instance != null && GameManager.Instance.currentRound < 2) return false;

        switch (triggerType)
        {
            case UltimateTriggerType.Mana:
                // Mana + Cooldown (Híbrido)
                bool manaOk = ownerStats.currentMana >= ownerStats.maxMana;
                bool cooldownOk = (ownerAI.Runner.SimulationTime - lastUltTime) >= cooldownDuration;
                return manaOk && cooldownOk;

            case UltimateTriggerType.Cooldown:
                return (ownerAI.Runner.SimulationTime - lastUltTime) >= cooldownDuration;

            case UltimateTriggerType.HitCount:
                return currentHitCount >= hitCountRequired;

            case UltimateTriggerType.LowHealth:
                if (lowHealthUsed) return false;
                float hpPercent = (float)ownerStats.currentHealth / ownerStats.maxHealth;
                return hpPercent <= lowHealthThreshold;

            case UltimateTriggerType.ChancePerHit:
                return false; // RNG é tratado separadamente no momento do ataque
        }
        return false;
    }

    // Método principal que executa a lógica
    public abstract void ExecuteUltimate(Transform target);
}
