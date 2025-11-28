using UnityEngine;
using Fusion;

public abstract class BasePassive : NetworkBehaviour
{
    [Header("Passive Info")]
    public string passiveName;
    [TextArea] public string description;

    protected HeroStats stats;
    protected AutoBattlerAI ai;

    public override void Spawned()
    {
        stats = GetComponent<HeroStats>();
        ai = GetComponent<AutoBattlerAI>();
    }

    // --- HOOKS DE COMBATE ---

    /// <summary>
    /// Chamado no início da batalha (StartBattle)
    /// </summary>
    public virtual void OnBattleStart() { }

    /// <summary>
    /// Chamado no fim da batalha ou Reset
    /// </summary>
    public virtual void OnBattleEnd() { }

    /// <summary>
    /// Permite modificar o dano que este personagem vai CAUSAR antes de ser aplicado.
    /// </summary>
    public virtual int ModifyOutgoingDamage(int originalDamage, HeroStats target) 
    { 
        return originalDamage; 
    }

    /// <summary>
    /// Permite modificar o dano que este personagem vai RECEBER antes de ser descontado da vida.
    /// </summary>
    public virtual int ModifyIncomingDamage(int damage, HeroStats attacker) 
    { 
        return damage; 
    }

    /// <summary>
    /// Chamado APÓS realizar um ataque básico (Hit ou Miss, mas aqui assumimos hit processado)
    /// </summary>
    public virtual void OnAttack(HeroStats target, int damage, bool isCritical) { }

    /// <summary>
    /// Chamado APÓS causar dano em alguém (OnHit)
    /// </summary>
    public virtual void OnDealDamage(HeroStats target, int amountDealt) { }

    /// <summary>
    /// Chamado APÓS receber dano (OnGetHit)
    /// </summary>
    public virtual void OnTakeDamage(HeroStats attacker, int amountTaken) { }

    /// <summary>
    /// Chamado quando este personagem morre
    /// </summary>
    public virtual void OnDeath() { }
}
