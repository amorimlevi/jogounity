using UnityEngine;
using UnityEngine.AI;
using Fusion; // Substitui Unity.Netcode

public enum UltimateTriggerType
{
    Mana,        // Padrão: 100 de Mana
    Cooldown,    // Tempo: A cada X segundos
    HitCount,    // Passiva: A cada X ataques básicos
    LowHealth,   // Crítico: Uma vez por luta quando HP < X%
    ChancePerHit // RNG: X% de chance a cada ataque
}

public enum MovementType
{
    Normal,     // Anda pelo NavMesh
    BlinkStrike, // Teleporta para o inimigo quando estiver no alcance de ataque (ou longe)
    Kiting      // Mantém distância segura e ataca de longe
}

public class AutoBattlerAI : NetworkBehaviour // Agora herda de Fusion.NetworkBehaviour
{
    [Header("Settings")]
    public bool isAI = false; // Se verdadeiro, é um bot/inimigo e não deve assumir controles de Player
    public bool canMove = true; // Se falso, o personagem fica parado (torreta/dummy)
    public MovementType movementType = MovementType.Normal;
    public string enemyTag = "Enemy"; 
    public float attackRange = 1.5f;
    public float attackCooldown = 1.0f;
    public float kiteSafeDistance = 3.0f; // Distância segura para começar a fugir (Kiting)

    [Header("Ultimate System (Legacy/Migration)")]
    public UltimateTriggerType ultTrigger = UltimateTriggerType.Mana;

    [Tooltip("Tempo em segundos para recarregar a Ultimate (Modo Cooldown).")]
    public float ultCooldownDuration = 8.0f;

    [Tooltip("Quantos ataques básicos precisa dar para carregar a Ultimate (Modo HitCount).")]
    public int ultHitCountRequired = 3; 

    [Tooltip("Porcentagem de vida (0.0 a 1.0) para ativar a Ultimate (Modo LowHealth).")]
    public float ultLowHealthThreshold = 0.3f; 

    [Tooltip("Chance percentual (0 a 100) de ativar a Ultimate a cada ataque (Modo Chance).")]
    public float ultRngChance = 20f; 

    private BaseUltimate myUltimate;

    // Variáveis de Controle Sincronizadas
    [Networked] private float lastUltTime { get; set; }
    [Networked] private int currentHitCount { get; set; }
    [Networked] private bool lowHealthUltUsed { get; set; } // Para garantir que LowHealth só ulte uma vez por luta

    [Header("Ranged Settings")]
    public GameObject projectilePrefab;
    public Transform projectileFirePoint;
    public float projectileSpeed = 15f;
    [Tooltip("Tempo (em segundos) do início da animação até o momento do disparo/dano. Ajuste isso para sincronizar com o movimento da mão.")]
    public float attackCastTime = 0.3f; 
    
    [Header("Animation Settings")]
    [Tooltip("Ajuste fino para sincronizar passos com o chão. Se estiver patinando (muito rápido), diminua para 0.8 ou 0.9.")]
    public float animationRunSpeedMultiplier = 1.0f;

    [Tooltip("Altura visual do personagem em relação ao NavMesh. Aumente se estiver afundado no chão.")]
    public float navMeshBaseOffset = 0.675f;

    [Header("Audio Class Specific")]
    public AudioClip attackSFX;
    public AudioClip ultimateSFX;

    private NavMeshAgent agent;
    private HeroStats myStats;
    private BasePassive myPassive;
    private Transform target;
    
    // Sincroniza o tempo do último ataque para animação
    [Networked] private float lastAttackTime { get; set; }
    // Sincroniza o tempo do último pulo/blink para não ficar teleportando toda hora
    [Networked] private float lastBlinkTime { get; set; } 
    
    // Sincroniza se está batalhando
    [Networked] public bool isBattling { get; set; }

    private Animator anim;

    private Vector3 startPosition;
    private Quaternion startRotation;
    
    private Vector3 lastPosition; // Para calcular velocidade visual no Client
    private float currentAnimationSpeed; // Para suavização (Damp)
    private float animationVelocityRef; // Variável auxiliar para o SmoothDamp

    public override void Spawned()
    {
        // Substitui o Awake/Start para inicialização de rede
        startPosition = transform.position;
        startRotation = transform.rotation;
        lastPosition = transform.position;

        agent = GetComponent<NavMeshAgent>();
        myStats = GetComponent<HeroStats>();
        myPassive = GetComponent<BasePassive>();
        anim = GetComponentInChildren<Animator>();

        if (agent != null) agent.enabled = false;

        if (anim == null) Debug.LogError($"{gameObject.name}: Animator não encontrado nos filhos!");
        if (agent == null) Debug.LogError($"{gameObject.name}: NavMeshAgent não encontrado!");

        // CONFIGURAÇÃO AUTOMÁTICA DE TAGS (Correção para Multiplayer)
        // Se eu tenho autoridade (sou o dono), eu sou Player.
        // Se eu não tenho autoridade (sou proxy/remoto), eu sou Inimigo.
        
        if (isAI)
        {
            gameObject.tag = "Enemy";
            enemyTag = "Player";
            Debug.Log($"[AutoBattlerAI] {gameObject.name} é AI (Spawnado). Tag definida: Enemy. Alvo: Player");
        }
        else if (Object.HasStateAuthority)
        {
            gameObject.tag = "Player";
            enemyTag = "Enemy"; 
            
            // SETUP DE CAMERA MIRRORED (Para o Jogador 2/Client que nasce em Z > 0)
            // Se eu nasci no lado de "cima" (Z=2), preciso ver o jogo de cima para baixo
            if (transform.position.z > 1f)
            {
                 if (Camera.main != null)
                 {
                     // Tenta usar o Adapter para garantir consistência com o Host
                     var adapter = Camera.main.GetComponent<CameraAspectAdapter>();
                     if (adapter != null)
                     {
                         adapter.RotateForPlayer2();
                     }
                     else
                     {
                         // Fallback caso não tenha o script (valor hardcoded legado removido, agora loga aviso)
                         Debug.LogWarning("[AutoBattlerAI] CameraAspectAdapter não encontrado na Main Camera!");
                     }
                     
                     Debug.Log($"[AutoBattlerAI] Solicitado ajuste de câmera para Client (P2) em {transform.position}");
                 }
            }
        }
        else
        {
            gameObject.tag = "Enemy";
            enemyTag = "Player";
        }
        
        Debug.Log($"[AutoBattlerAI] {gameObject.name} Spawned. Auth: {Object.HasStateAuthority}. Tag definida: {gameObject.tag}. Alvo: {enemyTag}");

        // Auto-registro no GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterFighter(this);
        }

        // SETUP ULTIMATE (Migration Logic)
        myUltimate = GetComponent<BaseUltimate>();
        if (myUltimate == null)
        {
             // Se não tiver componente, cria um Genérico e migra os dados
             // Isso garante que prefabs antigos continuem funcionando sem quebrar
             var genUlt = gameObject.AddComponent<GenericUltimate>();
             genUlt.triggerType = ultTrigger;
             genUlt.cooldownDuration = ultCooldownDuration;
             genUlt.hitCountRequired = ultHitCountRequired;
             genUlt.lowHealthThreshold = ultLowHealthThreshold;
             genUlt.rngChance = ultRngChance;
             myUltimate = genUlt;
        }
        
        // Inicializa referencias do Ultimate
        if (myUltimate != null) myUltimate.Init(this, myStats);
    }

    public void UpdateStartPosition()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        Debug.Log($"{gameObject.name}: Posição inicial atualizada para {startPosition}");
    }

    public void StartBattle()
    {
        // Apenas quem tem autoridade de estado (dono) pode mudar variáveis de rede
        if (Object.HasStateAuthority)
        {
            isBattling = true;
            lastAttackTime = Runner.SimulationTime - attackCooldown;
            if (myPassive != null) myPassive.OnBattleStart();
        }

        if (agent != null) 
        {
            // FIX: NavMeshAgent só deve ser ativado no Dono/Autoridade para evitar conflito com NetworkTransform
            if (Object.HasStateAuthority)
            {
                agent.enabled = true;
                
                // AJUSTE DE ALTURA: Usa o valor configurável no Inspector
                agent.baseOffset = navMeshBaseOffset; 

                if (!agent.isOnNavMesh)
                {
                     NavMeshHit hit;
                     if (NavMesh.SamplePosition(transform.position, out hit, 5.0f, NavMesh.AllAreas))
                     {
                         agent.Warp(hit.position); // Warp é mais seguro que transform.position para NavMesh
                         Debug.Log($"{gameObject.name}: Corrigido para {hit.position}");
                     }
                }
                agent.isStopped = false;
            }
        }
        
        FindNearestEnemy();
    }

    public void StopBattle()
    {
        if (Object.HasStateAuthority)
        {
            isBattling = false;
        }

        if (agent != null && agent.isOnNavMesh) 
        {
            agent.isStopped = true;
            agent.enabled = false;
        }
        UpdateAnimation(0f);
    }

    private bool pendingReset = false;

    public void ResetBattle()
    {
        if (Object.HasStateAuthority)
        {
            isBattling = false;
            pendingReset = true; // Agenda o reset físico para o próximo tick de simulação
            if (myPassive != null) myPassive.OnBattleEnd();
            
            // Reseta Status da Ult
            currentHitCount = 0;
            lowHealthUltUsed = false;
            lastUltTime = Runner.SimulationTime; // Reseta cooldown
        }

        UpdateAnimation(0f);
        
        if (myStats != null)
        {
            myStats.ResetHealth(); 
        }
    }

    // FixedUpdateNetwork substitui o Update para lógica de jogo
    public override void FixedUpdateNetwork()
    {
        // RESET DE POSIÇÃO (Executado no tempo de simulação correto)
        if (pendingReset && Object.HasStateAuthority)
        {
            Debug.Log($"[AutoBattlerAI] Executando Reset Físico de {name} para {startPosition}");
            
            if (agent != null)
            {
                if (agent.isOnNavMesh) agent.ResetPath();
                agent.enabled = false; 
            }

            transform.position = startPosition;
            transform.rotation = startRotation;
            
            pendingReset = false;
            return; // Não faz mais nada neste frame
        }

        // Se não estiver batalhando, não faz nada
        if (!isBattling)
        {
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            return;
        }

        // Lógica de IA roda apenas em quem tem autoridade (quem spawnou o bicho no Shared Mode)
        if (!Object.HasStateAuthority) return;

        // Zumbi Check: Se eu morri, paro de bater
        if (myStats != null && myStats.currentHealth <= 0)
        {
            isBattling = false;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            return;
        }
        
        // Se o jogo acabou (não é mais Battle), para
        if (GameManager.Instance != null && GameManager.Instance.State != GameManager.GameState.Battle)
        {
            // Só loga se estava batalhando antes para não spammar
            if (isBattling) Debug.Log($"[AutoBattlerAI] {name} parou pois GameManager não está em Battle (State: {GameManager.Instance.State})");
            
            isBattling = false;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            return;
        }

        if (target == null || !target.gameObject.activeInHierarchy)
        {
            FindNearestEnemy();
            if (target == null) return; 
        }
        else
        {
            // Verifica se o alvo morreu (HP <= 0)
            var enemyStats = target.GetComponent<HeroStats>();
            if (enemyStats != null && enemyStats.currentHealth <= 0)
            {
                target = null;
                FindNearestEnemy();
                
                // Se nao achou ninguem novo, para tudo
                if (target == null)
                {
                     if (agent.isOnNavMesh) 
                     {
                        agent.isStopped = true;
                        agent.ResetPath();
                     }
                     UpdateAnimation(0f);
                     return; 
                }
            }
        }

        if (target != null)
        {
             Vector3 direction = (target.position - transform.position).normalized;
             // ...
        }

        // Variavel local distance usada abaixo
        float distance = 0f; 
        if (target != null) distance = Vector3.Distance(transform.position, target.position);

        if (target != null)
        {
             // ROTAÇÃO: Se estamos parados (atacando), giramos manualmente para o alvo.
             // Se estamos andando, deixamos o NavMeshAgent girar (para evitar conflito e travadas).
             if (distance <= attackRange) 
             {
                 Vector3 direction = (target.position - transform.position).normalized;
                 direction.y = 0; 
                 if (direction != Vector3.zero)
                 {
                     Quaternion lookRotation = Quaternion.LookRotation(direction);
                     transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Runner.DeltaTime * 10f);
                 }
             }
        }

        // Verifica se precisamos fugir (Kiting)
        bool tryingToKite = false;
        // Só foge se estiver muito perto E a distância de kite estiver configurada corretamente (< attackRange)
        if (movementType == MovementType.Kiting && target != null && distance < kiteSafeDistance)
        {
            tryingToKite = true;
        }

        // Verifica Cooldown antes para decidir se ataca ou corre
        float currentCooldown = (myStats != null && myStats.attackSpeed > 0) ? (1f / myStats.attackSpeed) : attackCooldown;
        bool isAttackReady = (Runner.SimulationTime - lastAttackTime >= currentCooldown);

        // Lógica Ajustada: Permite atacar durante o Kiting se o ataque estiver pronto (Orb Walking/Stutter Step)
        // Se !tryingToKite (Normal), o comportamento mantém: para no range mesmo em cooldown.
        // Se tryingToKite (Kiting), só para no range SE for atacar agora. Caso contrário, continua correndo no else.
        if (distance <= attackRange && (!tryingToKite || isAttackReady))
        {
            if (agent.isOnNavMesh) 
            {
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero; // Garante parada imediata
            }
            
            if (isAttackReady)
            {
                Attack();
            }
        }
        else
        {
            // Lógica de Movimento / Perseguição
            if (tryingToKite)
            {
                KiteMove(target);
            }
            else if (movementType == MovementType.BlinkStrike)
            {
                // Lógica de Assassino: Pula nas costas se estiver longe e o cooldown do pulo permitir
                float blinkCooldown = 4.0f;
                
                // Se não estiver pulando e tiver cooldown
                if (!isJumping && Runner.SimulationTime - lastBlinkTime >= blinkCooldown)
                {
                     // Calcula posição atrás do inimigo
                     Vector3 behindPos = target.position - (target.forward * 1.0f); 
                     
                     // Verifica se é longe o suficiente para justificar um pulo (ex: > 2 metros)
                     if (Vector3.Distance(transform.position, target.position) > 2.0f)
                     {
                         if (NavMesh.SamplePosition(behindPos, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
                         {
                             StartCoroutine(JumpToPosition(hit.position, 0.5f)); // 0.5s de duração do pulo
                             lastBlinkTime = Runner.SimulationTime;
                         }
                         else
                         {
                             // Tenta pular na frente se não der atrás
                             StartCoroutine(JumpToPosition(target.position, 0.5f));
                             lastBlinkTime = Runner.SimulationTime;
                         }
                     }
                     else
                     {
                         MoveNormal(target); // Se já tá perto, anda normal
                     }
                }
                else if (!isJumping)
                {
                    MoveNormal(target);
                }
            }
            else
            {
                // Movimento Padrão
                MoveNormal(target);
            }
        }
    }

    private bool isJumping = false;

    System.Collections.IEnumerator JumpToPosition(Vector3 targetPos, float duration)
    {
        isJumping = true;
        
        // Desativa NavMesh temporariamente para mover livremente
        if (agent != null) 
        {
            agent.isStopped = true;
            agent.enabled = false;
        }

        Vector3 startPos = transform.position;
        float time = 0;
        float jumpHeight = 2.0f; // Altura do arco do pulo

        // Animação (opcional: tocar animação de pulo ou ataque aéreo aqui)
        // if (anim != null) anim.SetTrigger("Jump"); 

        Debug.Log($"{name} PULOU em direção a {targetPos}!");

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = time / duration;
            
            // Interpolação Linear para X e Z
            Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
            
            // Arco Parabólico para Y (Sobe e desce)
            // Fórmula: 4 * altura * t * (1-t) cria uma parábola perfeita de 0 a 1
            currentPos.y += 4 * jumpHeight * t * (1 - t);
            
            transform.position = currentPos;
            
            // Faz olhar para o alvo durante o pulo
            transform.LookAt(new Vector3(targetPos.x, transform.position.y, targetPos.z));

            yield return null;
        }

        // Finaliza o pulo
        transform.position = targetPos;
        isJumping = false;

        // Reativa NavMesh
        if (agent != null)
        {
            agent.enabled = true;
            if (agent.isOnNavMesh) agent.isStopped = false;
        }
        
        // Opcional: Causar dano de impacto ao aterrissar?
    }

    void KiteMove(Transform targetT)
    {
        if (agent.isOnNavMesh)
        {
            if (canMove)
            {
                agent.isStopped = false;
                agent.updateRotation = true;
                
                // Direção OPOSTA ao alvo
                Vector3 dirToEnemy = (targetT.position - transform.position).normalized;
                // Tenta correr 3 metros para trás (ou o suficiente para sair da zona de perigo)
                Vector3 runTo = transform.position - dirToEnemy * 2.0f; 
                
                // Validar NavMesh para não correr para dentro da parede ou fora do mapa
                if (NavMesh.SamplePosition(runTo, out NavMeshHit hit, 5.0f, NavMesh.AllAreas))
                {
                     // Verifica se o ponto encontrado não é muito perto de onde já estamos (preso na parede)
                     if (Vector3.Distance(transform.position, hit.position) > 0.5f)
                     {
                         agent.SetDestination(hit.position);
                     }
                     else
                     {
                         // Se estamos encurralados, talvez tentar correr para o lado (Strafing)
                         Vector3 rightDir = Vector3.Cross(dirToEnemy, Vector3.up);
                         Vector3 strafePos = transform.position + rightDir * 2.0f;
                         
                         if (NavMesh.SamplePosition(strafePos, out NavMeshHit hitStrafe, 3.0f, NavMesh.AllAreas))
                         {
                             agent.SetDestination(hitStrafe.position);
                         }
                     }
                }
            }
        }
    }

    void MoveNormal(Transform targetT)
    {
        if (agent.isOnNavMesh)
        {
            if (canMove)
            {
                agent.isStopped = false; 
                agent.updateRotation = true; 
                
                if (agent.destination == null || Vector3.Distance(agent.destination, targetT.position) > 0.5f)
                {
                    agent.SetDestination(targetT.position);
                }
            }
            else
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }
    }

    // Update Visual (Render)
    public override void Render()
    {
        // Se o jogo não estiver rodando, não anima (evita glitch na tela de vitória)
        if (GameManager.Instance != null && GameManager.Instance.State == GameManager.GameState.End)
        {
             UpdateAnimation(0f);
             return;
        }

        float visualSpeed = 0f;

        // Se temos agente e ele está se movendo e SOMOS A AUTORIDADE (Host/Server), usamos a velocidade real do agente
        // Isso garante que no Host a animação seja perfeitamente sincronizada com a lógica
        if (Object.HasStateAuthority && agent != null && agent.enabled)
        {
            visualSpeed = agent.velocity.magnitude;
        }
        else
        {
            // Para CLientes (Proxies), calculamos a velocidade visual baseada na mudança de posição interpolada pelo Fusion
            // Isso reflete o que o jogador está vendo na tela (o NetworkTransform movendo o boneco)
            float dist = Vector3.Distance(transform.position, lastPosition);
            
            // Evita divisão por zero e ruídos muito pequenos
            if (Time.deltaTime > 0.001f)
            {
                visualSpeed = dist / Time.deltaTime;
            }
        }
        
        lastPosition = transform.position;

        // Suavização visual para evitar "flicks" (micro-movimentos que ativam a animação de andar rapidinho)
        if (visualSpeed < 0.15f) visualSpeed = 0f; // Deadzone aumentada (era 0.1f)
        
        // CLAMP DE SEGURANÇA:
        // Evita que um lag de rede faça o boneco parecer o The Flash
        float maxReasonableSpeed = (agent != null && agent.speed > 0) ? agent.speed * 1.3f : 10f;
        if (visualSpeed > maxReasonableSpeed) visualSpeed = maxReasonableSpeed;

        // Aplica suavização (SmoothDamp)
        // Aumentei o tempo de suavização para 0.25f para ficar mais "pesado" e esconder o lag
        float smoothedSpeed = Mathf.SmoothDamp(currentAnimationSpeed, visualSpeed, ref animationVelocityRef, 0.25f);
        currentAnimationSpeed = smoothedSpeed;

        UpdateAnimation(smoothedSpeed);
    }

    void UpdateAnimation(float speed)
    {
        if (anim == null) return;

        // PROTEÇÃO DE ANIMAÇÃO DE ATAQUE:
        // Se estiver tocando a animação de ataque, NÃO altera a velocidade.
        // A velocidade do ataque é controlada exclusivamente pelo RPC_TriggerAttackAnim baseado nos stats.
        // Se mexermos aqui, o ataque ficaria lento (1.0x) ou na velocidade de corrida, ignorando o AttackSpeed.
        AnimatorStateInfo stateInfo = anim.GetCurrentAnimatorStateInfo(0);
        if (stateInfo.IsName("Attack") || stateInfo.IsTag("Attack"))
        {
             return; 
        }

        float normalizedSpeed = speed;
        // Aumentamos a velocidade base para a animação não parecer "camera lenta"
        float baseAgentSpeed = (agent != null && agent.speed > 0) ? agent.speed : 8.0f; 

        // Normaliza a velocidade da animação
        normalizedSpeed = speed / baseAgentSpeed;

        // Garante que o Blend fique entre 0 e 1 para a Blend Tree
        // Multiplicamos por 2 para fazer a animação de "Correr" tocar mais cedo
        anim.SetFloat("Blend", Mathf.Clamp01(normalizedSpeed * 1.5f));
        
        // Ajusta a velocidade de reprodução da animação
        if (speed > 0.1f)
        {
             // Aplica o multiplicador manual
             anim.speed = animationRunSpeedMultiplier * 1.2f; // Aumentei 20% globalmente
             
             // Se estiver correndo mais que o normal (buff), acelera suavemente
             if (speed > baseAgentSpeed)
             {
                 float speedFactor = speed / baseAgentSpeed;
                 // Limita o fator de aceleração a no máximo 1.5x
                 speedFactor = Mathf.Min(speedFactor, 1.5f);
                 anim.speed *= speedFactor;
             }
        }
        else 
        {
             // ESTADO: PARADO (IDLE)
             // Independente de estar batalhando ou não, se está parado, o Idle deve ser normal (1.0x)
             // A velocidade de ataque só deve afetar a animação de ataque (que é configurada no RPC_TriggerAttack)
             anim.speed = 1.0f;
        }
    }
    
    // ... (resto do arquivo)

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_TriggerAttackAnim()
    {
        if (anim != null) 
        {
            // Força a velocidade baseada nos stats APENAS para o ataque
            float atkSpeed = (myStats != null && myStats.attackSpeed > 0) ? myStats.attackSpeed : 1.0f;
            anim.speed = atkSpeed; 
            
            // Usa CrossFade em vez de Play seco para suavizar o reinício da animação
            // Ajusta o tempo de mistura dinamicamente: Se for muito rápido, mistura mais rápido
            float crossFadeTime = (atkSpeed > 1.5f) ? 0.05f : 0.1f;
            
            anim.CrossFadeInFixedTime("Attack", crossFadeTime);
        }
        
        // AUDIO - Tenta tocar o som específico, senão toca o genérico
        if (AudioManager.Instance != null)
        {
            if (attackSFX != null) AudioManager.Instance.PlayClip(attackSFX);
            else AudioManager.Instance.PlaySFX("Attack");
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_ShowUltimateVisual()
    {
        // Define a cor baseada se é aliado ou inimigo LOCALMENTE
        // Tag "Player" é sempre o time local (ou aliado)
        Color msgColor = Color.red; 
        if (gameObject.CompareTag("Player"))
        {
             msgColor = Color.green; 
        }

        // Usa o prefab do HeroStats para mostrar o popup flutuante (World Space)
        if (myStats != null && myStats.damagePopupPrefab != null)
        {
             // Posição: Um pouco acima da cabeça (mais alto que o dano normal que é 2.0f)
             Vector3 spawnPos = transform.position + Vector3.up * 3.5f; 
             
             GameObject popup = Instantiate(myStats.damagePopupPrefab, spawnPos, Quaternion.identity);
             if (popup != null)
             {
                 DamagePopup dp = popup.GetComponent<DamagePopup>();
                 if (dp != null) 
                 {
                     dp.Setup("ULTIMATE!", msgColor);
                     
                     // Opcional: Deixar o texto um pouco maior para destacar
                     popup.transform.localScale *= 1.2f;
                 }
             }
        }
    }

    void SpawnProjectileLogic(Transform targetT, int dmg, bool isCritical)
    {
        // Ponto de origem: se não tiver firePoint, usa a posição + up
        Vector3 spawnPos = (projectileFirePoint != null) ? projectileFirePoint.position : transform.position + Vector3.up;
        
        GameObject projObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
        Projectile projScript = projObj.GetComponent<Projectile>();
        
        if (projScript != null)
        {
            // isAuthoritative = true -> Este projétil vai causar dano
            projScript.Setup(targetT, dmg, myStats, projectileSpeed, true);
            // Se fosse crítico, poderíamos passar essa info para o projétil mostrar efeito ao impactar
            // Por enquanto, o dano já vai multiplicado.
        }
        
        // Oculta visualmente no Server se for dedicado? Não, Unity roda gráfico.
        // ...
        // Melhor: O Lógico é invisível.
        MeshRenderer[] rends = projObj.GetComponentsInChildren<MeshRenderer>();
        // COMENTADO PARA DEBUG: Permitir ver o projetil lógico caso o visual falhe
        // foreach(var r in rends) r.enabled = false;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_SpawnProjectileVisual(NetworkId targetId, bool isCritical)
    {
        // Se eu sou o Host/StateAuthority, eu já spawnei o Lógico (invisível).
        // Então eu spawn o Visual também para eu ver.
        // O Lógico cuida do dano, o Visual cuida da beleza.
        
        if (Runner.TryFindObject(targetId, out NetworkObject targetObj))
        {
            Vector3 spawnPos = (projectileFirePoint != null) ? projectileFirePoint.position : transform.position + Vector3.up;
            
            GameObject projObj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            Projectile projScript = projObj.GetComponent<Projectile>();
            
            if (projScript != null)
            {
                // isAuthoritative = false -> Apenas visual, não dá dano
                projScript.Setup(targetObj.transform, 0, null, projectileSpeed, false);
            }
            
            // Garante que o renderer esteja ativado (caso o prefab venha desativado)
            MeshRenderer[] rends = projObj.GetComponentsInChildren<MeshRenderer>();
            foreach(var r in rends) r.enabled = true;

            if (isCritical)
            {
                // Aumenta o projétil visualmente se for crítico
                projObj.transform.localScale *= 1.5f;
                // Opcional: Mudar cor ou particula
            }
        }
    }

    public bool IsUltimateReady()
    {
        if (myUltimate == null) return false;
        return myUltimate.CanActivate(lastUltTime, currentHitCount, lowHealthUltUsed);
    }

    public bool TryCastUltimate()
    {
        if (IsUltimateReady())
        {
            // Se precisar de alvo e não tiver, aborta (salvo se for Self-cast, mas assumimos target por enquanto)
            if (target == null && myUltimate.triggerType != UltimateTriggerType.LowHealth) 
            {
                // Tenta buscar alvo se não tiver
                FindNearestEnemy();
                if (target == null) return false;
            }

            myUltimate.ExecuteUltimate(target);
            RPC_ShowUltimateVisual();
            
            // Reset Triggers
            lastUltTime = Runner.SimulationTime;
            currentHitCount = 0;
            if (myUltimate.triggerType == UltimateTriggerType.LowHealth) lowHealthUltUsed = true;
            if (myUltimate.triggerType == UltimateTriggerType.Mana && myStats != null) myStats.UseMana(myStats.maxMana);
            
            return true;
        }
        return false;
    }

    void FindNearestEnemy()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag(enemyTag);
        float minDst = Mathf.Infinity;
        Transform bestT = null;

        foreach (var e in enemies)
        {
             // Check if dead
             var st = e.GetComponent<HeroStats>();
             if (st != null && st.currentHealth <= 0) continue;

             float dst = Vector3.Distance(transform.position, e.transform.position);
             if (dst < minDst)
             {
                 minDst = dst;
                 bestT = e.transform;
             }
        }
        target = bestT;
    }

    void Attack()
    {
        lastAttackTime = Runner.SimulationTime;
        RPC_TriggerAttackAnim();
        
        // Deal Damage with delay to sync with animation
        // Se o target morrer no meio do cast, o DoAttackRoutine trata
        StartCoroutine(DoAttackRoutine(target, attackCastTime));
    }

    System.Collections.IEnumerator DoAttackRoutine(Transform targetT, float delay)
    {
        yield return new WaitForSeconds(delay);

        // Verifica se eu ainda estou vivo (posso ter morrido durante o cast)
        if (myStats != null && myStats.currentHealth <= 0) yield break;

        if (targetT != null && targetT.gameObject.activeInHierarchy)
        {
             // Recalcula stats antes de bater (para pegar buffs frescos)
             int dmg = (myStats != null) ? myStats.attackDamage : 10;
             bool isCrit = false;
             
             if (myStats != null)
             {
                 // Crit Logic
                 int rng = Random.Range(0, 100);
                 if (rng < myStats.criticalChance || myStats.firstAttackCritical || myStats.tempFirstAttackCritical)
                 {
                     isCrit = true;
                     dmg = Mathf.RoundToInt(dmg * myStats.criticalMultiplier);
                     myStats.firstAttackCritical = false; // Consome o critico garantido
                     if (myStats.tempFirstAttackCritical) myStats.tempFirstAttackCritical = false;
                 }
             }

             if (projectilePrefab != null)
             {
                 // Ranged
                 SpawnProjectileLogic(targetT, dmg, isCrit);
             }
             else
             {
                 // Melee
                 var enemyStats = targetT.GetComponent<HeroStats>();
                 if (enemyStats != null)
                 {
                     enemyStats.TakeDamage(dmg, myStats);
                     // Notify passives
                     if (myPassive != null && myStats != null) myPassive.OnAttack(enemyStats, dmg, isCrit);
                 }
             }

             // Mana Generation
             if (myStats != null) myStats.AddMana(15);

             // Ultimate Progress
             if (myUltimate != null)
             {
                 if (myUltimate.triggerType == UltimateTriggerType.HitCount)
                 {
                     currentHitCount++;
                 }
                 else if (myUltimate.triggerType == UltimateTriggerType.ChancePerHit)
                 {
                     int r = Random.Range(0, 100);
                     if (r < myUltimate.rngChance)
                     {
                         TryCastUltimate();
                     }
                 }
             }
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        if (target != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, target.position);
        }
    }
}
