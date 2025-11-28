using UnityEngine;
using Fusion;
using UnityEngine.Serialization;

public class HeroStats : NetworkBehaviour
{
    [Header("Base Stats")]
    [FormerlySerializedAs("maxHealth")] public int startMaxHealth = 100;
    [Networked, OnChangedRender(nameof(OnMaxHealthChanged))]
    public int maxHealth { get; set; }

    [Networked, OnChangedRender(nameof(OnHealthChanged))]
    public int currentHealth { get; set; }
    
    [Header("Mana System")]
    public int maxMana = 100;
    [Networked, OnChangedRender(nameof(OnManaChanged))]
    public int currentMana { get; set; }
    
    [FormerlySerializedAs("attackDamage")] public int startAttackDamage = 10;
    [Networked] public int attackDamage { get; set; }

    [FormerlySerializedAs("defense")] public int startDefense = 0;
    [Networked] public int defense { get; set; }

    [FormerlySerializedAs("attackSpeed")] public float startAttackSpeed = 1.0f;
    [Networked] public float attackSpeed { get; set; }

    [Header("Special Stats")]
    [FormerlySerializedAs("lifeSteal")] public int startLifeSteal = 0;
    [Networked] public int lifeSteal { get; set; }

    [FormerlySerializedAs("thorns")] public int startThorns = 0;
    [Networked] public int thorns { get; set; }

    [FormerlySerializedAs("dodgeChance")] public int startDodgeChance = 0;
    [Networked] public int dodgeChance { get; set; }

    [Header("Critical Stats")]
    [Networked] public int criticalChance { get; set; }
    [Networked] public float criticalMultiplier { get; set; } = 1.5f;
    [Networked] public NetworkBool firstAttackCritical { get; set; } // Garante critico no primeiro hit

    [Header("Competitive Stats")]
    [Networked] public int damageDealtInRound { get; set; }

    [Header("Temporary Stats Tracking")]
    [Networked] public int tempMaxHealth { get; set; }
    [Networked] public int tempAttackDamage { get; set; }
    [Networked] public int tempDefense { get; set; }
    [Networked] public float tempAttackSpeedMult { get; set; } = 1.0f; // Multiplicador acumulado
    [Networked] public int tempLifeSteal { get; set; }
    [Networked] public int tempThorns { get; set; }
    [Networked] public int tempDodgeChance { get; set; }
    [Networked] public int tempCriticalChance { get; set; }
    [Networked] public NetworkBool tempFirstAttackCritical { get; set; } // Rastreia se foi adicionado temporariamente

    [Header("UI")]
    public HealthBar healthBar;
    public HealthBar manaBar; 
    public GameObject damagePopupPrefab; 
    
    [Header("Audio Class Specific")]
    public AudioClip damageSFX;
    public AudioClip deathSFX;

    // Referência para Passiva
    private BasePassive myPassive;

    public override void Spawned()
    {
        myPassive = GetComponent<BasePassive>();

        // Garante que objetos de debug (cilindros, capsulas) sejam ocultados imediatamente ao nascer
        HideDebugVisuals();

        // Inicializa UI
        if (healthBar != null) healthBar.SetMaxHealth(maxHealth > 0 ? maxHealth : startMaxHealth);
        else Debug.LogWarning($"{gameObject.name}: HealthBar está NULA no Spawned!");

        if (manaBar != null) manaBar.SetMaxHealth(maxMana);

        // Se eu tenho autoridade sobre este objeto (sou quem spawnou ou sou o Host dono dele),
        // então este é o MEU personagem local.
        if (Object.HasStateAuthority)
        {
        // REMOVIDO: O registro no HandManager agora é feito EXPLICITAMENTE no FusionLauncher.
        // Isso evita que inimigos spawnados pelo Host roubem o controle das cartas.
        /*
        if (HandManager.Instance != null)
        {
            HandManager.Instance.SetLocalPlayer(this);
        }
        */

        maxHealth = startMaxHealth;
            attackDamage = startAttackDamage;
            defense = startDefense;
            attackSpeed = startAttackSpeed;
            lifeSteal = startLifeSteal;
            thorns = startThorns;
            dodgeChance = startDodgeChance;
            criticalChance = 0;
            criticalMultiplier = 1.5f;
            firstAttackCritical = false;
            
            // Inicializa stats temporários
            tempMaxHealth = 0;
            tempAttackDamage = 0;
            tempDefense = 0;
            tempAttackSpeedMult = 1.0f;
            tempLifeSteal = 0;
            tempThorns = 0;
            tempDodgeChance = 0;
            tempCriticalChance = 0;
            tempFirstAttackCritical = false;

            currentHealth = maxHealth;
            currentMana = 0;
        }
        else
        {
            // Se for cliente, atualiza a barra com o valor atual que veio da rede
            // Força atualização imediata da UI
            OnMaxHealthChanged();
            OnHealthChanged();
            OnManaChanged();
        }
    }

    void Start()
    {
        // Tenta encontrar as referências automaticamente se não estiverem setadas
        if (healthBar == null) healthBar = GetComponentInChildren<HealthBar>();
        
        if (manaBar == null)
        {
            Transform t = transform.Find("HealthCanvas/ManaBar");
            if (t != null) manaBar = t.GetComponent<HealthBar>();
            if (manaBar == null)
            {
                HealthBar[] bars = GetComponentsInChildren<HealthBar>();
                foreach(var bar in bars)
                {
                    if (bar.gameObject.name == "ManaBar")
                    {
                        manaBar = bar;
                        break;
                    }
                }
            }
        }
    }

    // Callback do Fusion: PRECISA ser static e receber Changed<T>
    public void OnHealthChanged()
    {
        UpdateHealthUI();
    }

    public void OnMaxHealthChanged()
    {
        if (healthBar != null) healthBar.SetMaxHealth(maxHealth);
    }

    public void OnManaChanged()
    {
        UpdateManaUI();
    }

    void UpdateHealthUI()
    {
        if (healthBar != null) healthBar.SetHealth(currentHealth);
    }

    void UpdateManaUI()
    {
        if (manaBar != null) manaBar.SetHealth(currentMana);
    }

    public void AddMana(int amount)
    {
        if (!Object.HasStateAuthority) return;
        
        int newValue = currentMana + amount;
        currentMana = Mathf.Min(newValue, maxMana);
    }

    public void UseMana(int amount)
    {
        if (!Object.HasStateAuthority) return;
        
        int newValue = currentMana - amount;
        currentMana = Mathf.Max(0, newValue);
    }

    // Hook para quando ESTE personagem causa dano em alguém
    public void NotifyDealtDamage(HeroStats target, int amount)
    {
        if (amount > 0) damageDealtInRound += amount;

        if (myPassive != null)
        {
            myPassive.OnDealDamage(target, amount);
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_TakeDamage(int damageAmount, NetworkId attackerId)
    {
        HeroStats attacker = null;
        if (Runner.TryFindObject(attackerId, out NetworkObject obj))
        {
            attacker = obj.GetComponent<HeroStats>();
        }
        TakeDamage(damageAmount, attacker);
    }

    public void TakeDamage(int damageAmount, HeroStats attacker = null)
    {
        // Se não tenho autoridade, envio RPC para quem tem
        if (!Object.HasStateAuthority)
        {
            NetworkId attackerId = (attacker != null && attacker.Object != null) ? attacker.Object.Id : default;
            RPC_TakeDamage(damageAmount, attackerId);
            return;
        }

        // Hook Passiva: Antes do cálculo de defesa
        if (myPassive != null)
        {
            damageAmount = myPassive.ModifyIncomingDamage(damageAmount, attacker);
        }

        int damageToTake = Mathf.Max(0, damageAmount - defense);
        
        // Aplica o dano na variável de rede
        currentHealth -= damageToTake;

        // SOM DE DANO - Específico ou Genérico
        if (damageToTake > 0 && AudioManager.Instance != null)
        {
            if (damageSFX != null) AudioManager.Instance.PlayClip(damageSFX);
            else AudioManager.Instance.PlaySFX("Hit");
        }

        // Hook Passiva: Após receber dano
        if (myPassive != null)
        {
            myPassive.OnTakeDamage(attacker, damageToTake);
        }

        Debug.Log($"{gameObject.name} tomou {damageToTake} de dano. Vida atual: {currentHealth}");

        // Tenta mostrar popup (se falhar, ignora e continua)
        if (damagePopupPrefab != null)
        {
            try { RPC_ShowDamagePopup(damageToTake); } catch {}
        }

        // 2. Espinhos (Thorns)
        if (thorns > 0 && attacker != null && damageToTake > 0)
        {
            // attacker.TakeDamage(thornsDamage, null); // Comentado para evitar recursão/erro por enquanto
        }
        
        // AddMana(5); // Removido ganho de mana por dano sofrido

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ShowDamagePopup(int amount)
    {
        if (damagePopupPrefab != null)
        {
            // Adiciona um pequeno offset aleatório para os números não ficarem encavalados
            float randomX = Random.Range(-0.5f, 0.5f);
            Vector3 spawnPos = transform.position + Vector3.up * 2f + new Vector3(randomX, 0, 0);
            
            GameObject popup = Instantiate(damagePopupPrefab, spawnPos, Quaternion.identity);
            if (popup != null)
            {
                DamagePopup dp = popup.GetComponent<DamagePopup>();
                if (dp != null) dp.Setup(amount);
            }
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ShowFloatingText(string text, Color color)
    {
        if (damagePopupPrefab != null)
        {
            // Adiciona um pequeno offset aleatório
            float randomX = Random.Range(-0.5f, 0.5f);
            Vector3 spawnPos = transform.position + Vector3.up * 2.5f + new Vector3(randomX, 0, 0);

            GameObject popup = Instantiate(damagePopupPrefab, spawnPos, Quaternion.identity);
            if (popup != null)
            {
                DamagePopup dp = popup.GetComponent<DamagePopup>();
                if (dp != null) dp.Setup(text, color);
            }
        }
    }

    public void Heal(int amount)
    {
        if (!Object.HasStateAuthority) return;

        int newValue = currentHealth + amount;
        currentHealth = Mathf.Min(newValue, maxHealth);
        
        Debug.Log($"{gameObject.name} curou {amount}. Vida atual: {currentHealth}");
        
        // Mostra o valor da cura em VERDE
        if (amount > 0)
        {
            RPC_ShowFloatingText($"+{amount}", Color.green);
        }
    }

    public void ResetTemporaryStats()
    {
        if (!Object.HasStateAuthority) return;

        // Remove os valores temporários dos atributos atuais
        if (tempMaxHealth > 0) maxHealth = Mathf.Max(startMaxHealth, maxHealth - tempMaxHealth);
        if (tempAttackDamage > 0) attackDamage = Mathf.Max(startAttackDamage, attackDamage - tempAttackDamage);
        if (tempDefense > 0) defense = Mathf.Max(startDefense, defense - tempDefense);
        if (tempLifeSteal > 0) lifeSteal = Mathf.Max(startLifeSteal, lifeSteal - tempLifeSteal);
        if (tempThorns > 0) thorns = Mathf.Max(startThorns, thorns - tempThorns);
        if (tempDodgeChance > 0) dodgeChance = Mathf.Max(startDodgeChance, dodgeChance - tempDodgeChance);
        
        if (tempCriticalChance > 0) criticalChance = Mathf.Max(0, criticalChance - tempCriticalChance);
        if (tempFirstAttackCritical) firstAttackCritical = false;
        // Nota: Multiplicador de crítico não é reduzido aqui pois não acumulamos soma, apenas mantivemos o maior. 
        // Idealmente deveríamos resetar para o padrão 1.5f se não houver outras fontes.
        // Como simplificação, se houve qualquer bonus temporário, resetamos para o padrão.
        if (tempCriticalChance > 0 || tempFirstAttackCritical) criticalMultiplier = 1.5f; 

        if (tempAttackSpeedMult > 1.01f)
        {
            // Evita divisão por zero ou valores estranhos
            attackSpeed /= tempAttackSpeedMult;
            // Garante que não fique menor que o inicial se algo der errado (opcional, mas seguro)
            if (attackSpeed < startAttackSpeed) attackSpeed = startAttackSpeed;
        }

        Debug.Log($"{gameObject.name} Resetou Status Temporários: HP -{tempMaxHealth}, ATK -{tempAttackDamage}, DEF -{tempDefense}, Crit -{tempCriticalChance}");

        // Zera os contadores temporários
        tempMaxHealth = 0;
        tempAttackDamage = 0;
        tempDefense = 0;
        tempAttackSpeedMult = 1.0f;
        tempLifeSteal = 0;
        tempThorns = 0;
        tempDodgeChance = 0;
        tempCriticalChance = 0;
        tempFirstAttackCritical = false;
        
        // Atualiza UI
        if (healthBar != null) healthBar.SetMaxHealth(maxHealth);
    }

    public void ResetHealth()
    {
        if (!Object.HasStateAuthority) return;
        
        // Antes de curar, remove buffs temporários do round anterior
        ResetTemporaryStats();

        currentHealth = maxHealth;
        damageDealtInRound = 0; // Reseta contador de dano do round
        // currentMana = 0; // Mana nao reseta mais entre rounds para acumular

        // Reativa os visuais se estava morto
        // Como SetVisuals não é RPC, precisamos garantir que isso rode em todos.
        // Mas HeroStats é NetworkBehaviour, então podemos usar um RPC ou confiar que ResetHealth é chamado em todos via GameManager->ResetBattle.
        // O GameManager chama ResetBattle localmente em todos os clientes no StartNextRound? 
        // Não, StartNextRound roda no Server. E o ResetBattle roda onde?
        // O ResetBattle só é chamado pelo GameManager no Server. Então precisamos de RPC para mostrar visual.
        
        RPC_SetVisuals(true);
    }
    
    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_SetVisuals(bool active)
    {
        SetVisuals(active);
    }

    // Aplicação de Cartas (Lógica Local ou Server, depende de quem aplica)
    // Idealmente isso roda apenas no Server antes da batalha
    public void ApplyCardStats(Card card)
    {
        RPC_ApplyCardStats(card.healthBonus, card.damageBonus, card.defenseBonus, 
                           card.lifeSteal, card.thorns, card.dodgeChance, card.attackSpeedBonus, (int)card.cardType,
                           card.criticalChance, card.criticalMultiplier, card.firstAttackGuaranteedCritical);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_ApplyCardStats(int health, int damage, int def, int lSteal, int thornsVal, int dodge, int speed, int cardTypeVal,
                                   int critChance, float critMult, bool firstCrit)
    {
        maxHealth += health;
        attackDamage += damage;
        defense += def;
        
        lifeSteal += lSteal;
        thorns += thornsVal;
        dodgeChance += dodge;
        
        // Critical
        criticalChance += critChance;
        if (critMult > criticalMultiplier) criticalMultiplier = critMult; // Mantém o maior multiplicador
        if (firstCrit) firstAttackCritical = true;
        
        float speedMult = 1.0f;
        if (speed > 0)
        {
            speedMult = (1f + speed / 100f);
            attackSpeed *= speedMult;
        }

        // Se for carta temporária, rastreia os valores para remover depois
        if (cardTypeVal == (int)Card.CardType.Temporary)
        {
            tempMaxHealth += health;
            tempAttackDamage += damage;
            tempDefense += def;
            tempLifeSteal += lSteal;
            tempThorns += thornsVal;
            tempDodgeChance += dodge;
            
            tempCriticalChance += critChance;
            if (firstCrit) tempFirstAttackCritical = true;

            if (speed > 0) tempAttackSpeedMult *= speedMult;
        }

        // Reseta a vida para o novo máximo
        currentHealth = maxHealth;
        
        if (healthBar != null) healthBar.SetMaxHealth(maxHealth);
        
        // Feedback Visual
        if (damage > 0) RPC_ShowFloatingText($"+{damage} ATK", Color.red);
        if (health > 0) RPC_ShowFloatingText($"+{health} HP", Color.green);
        if (def > 0) RPC_ShowFloatingText($"+{def} DEF", Color.blue);
        if (critChance > 0 || firstCrit) RPC_ShowFloatingText($"+CRÍTICO", new Color(1f, 0.8f, 0f)); // Ouro
        // ... outros popups se quiser
    }

    public void SetVisuals(bool active)
    {
        // Desativa/Ativa SkinnedMeshRenderers (Corpo do Personagem)
        foreach(var r in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            r.enabled = active;
        }

        // Desativa/Ativa MeshRenderers (Armas, props), filtrando debugs
        foreach(var r in GetComponentsInChildren<MeshRenderer>())
        {
            // Ignora o renderer da raiz se existir (debug)
            if (r.gameObject == gameObject) continue;

            // Filtro mais robusto para evitar mostrar cilindros de debug ou colisão
            string objName = r.gameObject.name;
            if (objName.Contains("Cylinder") || objName.Contains("Capsule") || 
                objName.Contains("Cube") || objName.Contains("Sphere") || 
                objName.Contains("Debug") || objName.Contains("Agent"))
            {
                // Se for um objeto de debug/primitivo, força ocultar sempre
                r.enabled = false;
            }
            else
            {
                r.enabled = active;
            }
        }
        
        // Desativa Canvas (Barra de vida)
        foreach(var c in GetComponentsInChildren<Canvas>())
        {
            c.enabled = active;
        }
        
        // Desativa Colliders
        foreach(var col in GetComponentsInChildren<Collider>())
        {
            col.enabled = active;
        }
    }

    void Die()
    {
        if (myPassive != null) myPassive.OnDeath();
        Debug.Log($"{gameObject.name} Morreu!");
        
        // AUDIO - Morte
        if (AudioManager.Instance != null)
        {
            if (deathSFX != null) AudioManager.Instance.PlayClip(deathSFX);
            else AudioManager.Instance.PlaySFX("Death");
        }

        // Oculta o personagem visualmente via RPC para todos verem sumindo
        RPC_SetVisuals(false);

        // No Fusion, quem tem autoridade detecta a morte.
        // Avisar GameManager via RPC para garantir que o Server saiba
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RPC_NotifyCharacterDied(Object.Id);
        }
        
        var nav = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if(nav != null) nav.enabled = false;
    }

    void HideDebugVisuals()
    {
        // Desativa MeshRenderer no próprio objeto raiz (onde está o script), pois geralmente é debug/prototipo
        var rootRenderer = GetComponent<MeshRenderer>();
        if (rootRenderer != null) 
        {
             rootRenderer.enabled = false;
        }

        foreach(var r in GetComponentsInChildren<MeshRenderer>())
        {
            if (r.gameObject == gameObject) continue;

            string objName = r.gameObject.name;
            // Filtra primitivos que geralmente sao usados para debug/colisao
            if (objName.Contains("Cylinder") || objName.Contains("Capsule") || 
                objName.Contains("Cube") || objName.Contains("Sphere") || 
                objName.Contains("Debug") || objName.Contains("Agent"))
            {
                r.enabled = false;
            }
        }
    }
}
