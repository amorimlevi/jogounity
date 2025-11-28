using UnityEngine;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro; // Adicionado para TextMeshPro
using Fusion;

public class GameManager : NetworkBehaviour
{
    public enum GameState { WaitingForPlayers, Preparation, Battle, End }
    
    [Networked, OnChangedRender(nameof(OnStateChanged))]
    public GameState State { get; set; } = GameState.WaitingForPlayers;

    [Networked, OnChangedRender(nameof(OnRoundChanged))]
    public int currentRound { get; set; } = 1;

    public static GameManager Instance;

    [Header("Teams")]
    public List<AutoBattlerAI> teamPlayer = new List<AutoBattlerAI>();
    public List<AutoBattlerAI> teamEnemy = new List<AutoBattlerAI>();
    
    [Header("UI - Waiting")]
    public TMP_Text waitingText; 
    public Text waitingTextLegacy; // Suporte a Legacy Text

    [Header("Configuração da Partida")]
    public int maxRounds = 5;
    public float preparationTime = 10f; // Tempo para escolher cartas
    
    [Networked]
    private float preparationTimer { get; set; }

    [Header("Placar")]
    [Networked] public int playerWins { get; set; }
    [Networked] public int enemyWins { get; set; }

    [Header("UI")]
    public GameObject playButton; 
    public Button ultimateButton; // Botão de Ultimate
    public GameObject gameOverPanel;
    
    public TMP_Text winnerText;
    public Text winnerTextLegacy; // Suporte a Legacy Text
    
    public TMP_Text ultimateAnnouncementText; // Texto de aviso de Ultimate
    public Text ultimateAnnouncementTextLegacy; // Legacy

    public TMP_Text preparationTimerText; 
    public Text preparationTimerTextLegacy; // Suporte a Legacy Text

    public GameObject nextRoundButton; 
    public GameObject restartButton;   

    [Header("Debug")]
    public bool debugDrawCards = false;
    
    private bool processingRoundEnd = false;

    void Awake()
    {
        Instance = this;
        Application.runInBackground = true;
    }

    void Start()
    {
        // Tenta encontrar referências de UI automaticamente se estiverem nulas
        CreateFallbackUIIfNeeded();
        
        // ESCONDE HUD de batalha no menu (só aparece quando a partida iniciar)
        HideBattleHUD();
        
        // Configura o ambiente visual (chão, etc)
        SetupEnvironment();
    }
    
    void HideBattleHUD()
    {
        // Esconde timer
        if (preparationTimerText != null) preparationTimerText.gameObject.SetActive(false);
        if (preparationTimerTextLegacy != null) preparationTimerTextLegacy.gameObject.SetActive(false);
        
        // Esconde texto de aguardando
        if (waitingText != null) waitingText.gameObject.SetActive(false);
        if (waitingTextLegacy != null) waitingTextLegacy.gameObject.SetActive(false);
    }
    
    void ShowBattleHUD()
    {
        // Mostra timer (será controlado pelo UpdateUIState conforme o estado)
        if (preparationTimerText != null) preparationTimerText.gameObject.SetActive(true);
        if (preparationTimerTextLegacy != null) preparationTimerTextLegacy.gameObject.SetActive(true);
        
        // Mostra texto de aguardando
        if (waitingText != null) waitingText.gameObject.SetActive(true);
        if (waitingTextLegacy != null) waitingTextLegacy.gameObject.SetActive(true);
    }

    void SetupEnvironment()
    {
        if (FindFirstObjectByType<EnvironmentManager>() == null)
        {
            GameObject envObj = new GameObject("Auto_EnvironmentManager");
            envObj.AddComponent<EnvironmentManager>();
        }
    }

    public override void Spawned()
    {
        // Reinicia a referência para garantir
        Instance = this;
        
        CreateFallbackUIIfNeeded(); // Garante que a UI exista ao spawnar
        
        // AGORA SIM mostra o HUD de batalha (partida iniciou na rede)
        ShowBattleHUD();
        
        // Se for o servidor/autoridade, inicializa os valores
        if (Object.HasStateAuthority)
        {
            preparationTimer = preparationTime;
            currentRound = 1;
            
            // FORÇA SEMPRE WAITING FOR PLAYERS
            // Removemos a lógica de debug do Editor que forçava o início imediato
            State = GameState.WaitingForPlayers;
        }

        RefreshTeams();
        UpdateUIState();
        
        // Se entramos e já está em preparação, garante que a mão seja comprada
        if (State == GameState.Preparation && HandManager.Instance != null)
        {
            HandManager.Instance.DrawNewHand(currentRound);
        }
    }

    void CreateFallbackUIIfNeeded()
    {
        // Tenta recuperar referências automaticamente da cena (busca por nome)
        TryFindUIReferences();

        // Se, mesmo após buscar, ainda faltarem referências CRÍTICAS, cria fallback
        // Consideramos crítico se não tiver nem TMP nem Legacy
        bool hasWaiting = waitingText != null || waitingTextLegacy != null;
        bool hasTimer = preparationTimerText != null || preparationTimerTextLegacy != null;
        bool hasWinner = winnerText != null || winnerTextLegacy != null;

        if (hasWaiting && hasTimer && hasWinner && gameOverPanel != null && ultimateButton != null && (ultimateAnnouncementText != null || ultimateAnnouncementTextLegacy != null)) return;

        Debug.LogWarning("[GameManager] Criando UI de Fallback pois não encontrei na cena.");
        
        // ... (Restante da criação do Canvas Fallback - só cria o que falta)
        
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Auto_GameUI_Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100; // Garante que fique na frente de tudo
            
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            
            canvasObj.AddComponent<GraphicRaycaster>();
        }

        if (!hasWaiting)
        {
            waitingText = CreateText(canvas.transform, "Auto_WaitingText", "Aguardando Jogadores...", new Vector2(0, 100), 40, Color.yellow);
        }

        if (!hasTimer)
        {
            preparationTimerText = CreateText(canvas.transform, "Auto_TimerText", "10", new Vector2(0, 300), 80, Color.white);
        }

        if (ultimateAnnouncementText == null && ultimateAnnouncementTextLegacy == null)
        {
             ultimateAnnouncementText = CreateText(canvas.transform, "Auto_UltimateText", "", new Vector2(0, 150), 50, Color.yellow);
             ultimateAnnouncementText.gameObject.SetActive(false);
        }

        if (ultimateButton == null)
        {
             // Cria botão de Ultimate
             GameObject btnObj = new GameObject("Auto_UltimateButton");
             btnObj.transform.SetParent(canvas.transform, false);
             
             Image img = btnObj.AddComponent<Image>();
             img.color = new Color(0.8f, 0.2f, 0.2f); // Vermelho
             
             ultimateButton = btnObj.AddComponent<Button>();
             
             RectTransform rect = btnObj.GetComponent<RectTransform>();
             rect.anchorMin = new Vector2(0.5f, 0);
             rect.anchorMax = new Vector2(0.5f, 0);
             rect.anchoredPosition = new Vector2(0, 100); // Acima da barra inferior
             rect.sizeDelta = new Vector2(200, 80);
             
             // Texto do botão
             CreateText(btnObj.transform, "Text", "ULTIMATE", Vector2.zero, 30, Color.white);
             
             // Adiciona listener
             ultimateButton.onClick.AddListener(OnUltimateButtonClicked);
             
             // Desativa inicialmente
             btnObj.SetActive(false);
        }

        if (gameOverPanel == null)
        {
            // ... Cria painel ...
            GameObject panel = new GameObject("Auto_GameOverPanel");
            panel.transform.SetParent(canvas.transform, false);
            Image bg = panel.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.8f);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero; 
            gameOverPanel = panel;
            gameOverPanel.SetActive(false);
            
            winnerText = CreateText(panel.transform, "Auto_WinnerText", "RESULTADO", Vector2.zero, 60, Color.white);
        }
        else if (!hasWinner)
        {
             // Se tem painel mas não tem texto, tenta achar dentro ou cria
             winnerText = gameOverPanel.GetComponentInChildren<TMP_Text>();
             if (winnerText == null) winnerTextLegacy = gameOverPanel.GetComponentInChildren<Text>();
             
             if (winnerText == null && winnerTextLegacy == null)
             {
                 winnerText = CreateText(gameOverPanel.transform, "Auto_WinnerText", "RESULTADO", Vector2.zero, 60, Color.white);
             }
        }
    }

    void TryFindUIReferences()
    {
        // Tenta achar Waiting Text
        if (waitingText == null && waitingTextLegacy == null)
        {
            GameObject obj = GameObject.Find("Aguardando jogadores");
            if (obj != null)
            {
                waitingText = obj.GetComponent<TMP_Text>();
                waitingTextLegacy = obj.GetComponent<Text>();
            }
        }

        // Tenta achar Timer Text
        if (preparationTimerText == null && preparationTimerTextLegacy == null)
        {
            GameObject obj = GameObject.Find("TimerText");
            if (obj != null)
            {
                preparationTimerText = obj.GetComponent<TMP_Text>();
                preparationTimerTextLegacy = obj.GetComponent<Text>();
            }
        }

        // Tenta achar GameOverPanel
        if (gameOverPanel == null)
        {
            // Find não acha inativos, então vamos procurar em todos (pesado, mas é setup)
            // Ou assume que o nome é único
             gameOverPanel = GameObject.Find("GameOverPanel");
             if (gameOverPanel == null)
             {
                 // Tenta achar dentro do HUD se o HUD estiver ativo
                 GameObject hud = GameObject.Find("HUD");
                 if (hud != null)
                 {
                     Transform t = hud.transform.Find("GameOverPanel");
                     if (t != null) gameOverPanel = t.gameObject;
                 }
             }
        }

        // Tenta achar Winner Text (geralmente dentro do GameOverPanel)
        if ((winnerText == null && winnerTextLegacy == null) && gameOverPanel != null)
        {
            winnerText = gameOverPanel.GetComponentInChildren<TMP_Text>(true); // true = include inactive
            winnerTextLegacy = gameOverPanel.GetComponentInChildren<Text>(true);
        }

        // Tenta achar Ultimate Button
        if (ultimateButton == null)
        {
             // Busca global mais robusta (incluindo inativos)
             var allButtons = Resources.FindObjectsOfTypeAll<Button>();
             foreach(var btn in allButtons)
             {
                 // Verifica se está na cena atual e não é um asset de projeto
                 if (btn.gameObject.scene.IsValid() && 
                     btn.name.Equals("UltimateButton", System.StringComparison.OrdinalIgnoreCase))
                 {
                     ultimateButton = btn;
                     break;
                 }
             }
             
             if (ultimateButton != null)
             {
                 Debug.Log($"[GameManager] Botão Ultimate encontrado: {ultimateButton.name}");
                 ultimateButton.onClick.RemoveListener(OnUltimateButtonClicked);
                 ultimateButton.onClick.AddListener(OnUltimateButtonClicked);
             }
        }

        // Tenta achar Ultimate Announcement Text
        if (ultimateAnnouncementText == null && ultimateAnnouncementTextLegacy == null)
        {
            GameObject obj = GameObject.Find("UltimateAnnouncementText"); // Nome sugerido
            if (obj == null) obj = GameObject.Find("Auto_UltimateText");
            
            if (obj != null)
            {
                ultimateAnnouncementText = obj.GetComponent<TMP_Text>();
                ultimateAnnouncementTextLegacy = obj.GetComponent<Text>();
            }
        }
    }

    TMP_Text CreateText(Transform parent, string name, string content, Vector2 anchoredPos, float fontSize, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        
        TMP_Text txt = go.AddComponent<TextMeshProUGUI>();
        txt.text = content;
        txt.fontSize = fontSize;
        txt.color = color;
        txt.alignment = TextAlignmentOptions.Center;
        txt.textWrappingMode = TextWrappingModes.NoWrap;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(600, 100);

        return txt;
    }

    public void OnUltimateButtonClicked()
    {
        // Debug.Log("[GameManager] Botão Ultimate Clicado!");
        if (HandManager.Instance != null && HandManager.Instance.playerStats != null)
        {
            var ai = HandManager.Instance.playerStats.GetComponent<AutoBattlerAI>();
            if (ai != null)
            {
                ai.TryCastUltimate();
            }
            else
            {
                 Debug.LogWarning("[GameManager] PlayerStats não tem AutoBattlerAI!");
            }
        }
        else
        {
             Debug.LogWarning($"[GameManager] Não foi possível usar ult. HandManager: {HandManager.Instance}, PlayerStats: {(HandManager.Instance ? HandManager.Instance.playerStats : "N/A")}");
        }
    }

    public override void FixedUpdateNetwork()
    {
        // Verifica periodicamente se pode começar (se ainda estiver esperando)
        if (State == GameState.WaitingForPlayers && Object.HasStateAuthority)
        {
            if (Runner.Tick % 30 == 0) // A cada meio segundo aprox (se tick 60)
            {
                CheckIfCanStartGame();
            }
        }

        // Lógica do Timer de Preparação (apenas no Servidor)
        if (State == GameState.Preparation)
        {
            if (Object.HasStateAuthority)
            {
                preparationTimer -= Runner.DeltaTime;
                if (preparationTimer <= 0)
                {
                    OnPlayButton(); // Força o início da batalha
                }
            }
        }
    }



    void Update()
    {
        // Se ainda não spawnou na rede, não acessa propriedades [Networked]
        if (Object == null || !Object.IsValid) return;

        // Atualiza estado do botão de Ultimate
        if (ultimateButton != null)
        {
            bool showButton = (State == GameState.Battle);
            if (ultimateButton.gameObject.activeSelf != showButton) ultimateButton.gameObject.SetActive(showButton);

            if (showButton)
            {
                bool canUlt = false;
                if (HandManager.Instance != null && HandManager.Instance.playerStats != null)
                {
                    var ai = HandManager.Instance.playerStats.GetComponent<AutoBattlerAI>();
                    if (ai != null)
                    {
                        canUlt = ai.IsUltimateReady();
                    }
                }
                
                ultimateButton.interactable = canUlt;
                // Feedback visual extra se quiser (ex: cor)
                var img = ultimateButton.GetComponent<Image>();
                if (img != null) img.color = canUlt ? Color.red : Color.gray;
            }
        }
    }

    public void OnStateChanged()
    {
        UpdateUIState();
        
        // Se mudou para Preparation, inicia o round
        if (State == GameState.Preparation)
        {
            if (HandManager.Instance != null) 
                HandManager.Instance.DrawNewHand(currentRound);
            
            // FIX: Garante que o reset de posição ocorra em todos os clientes
            // Cada cliente resetará os objetos sobre os quais tem autoridade
            ResetAllFightersLocal();
        }
    }

    void ResetAllFightersLocal()
    {
        // Garante que as listas estejam atualizadas
        RefreshTeams();
        
        foreach (var fighter in teamPlayer) if(fighter != null) fighter.ResetBattle();
        foreach (var fighter in teamEnemy) if(fighter != null) fighter.ResetBattle();
    }

    public void OnRoundChanged()
    {
        Debug.Log($"[GameManager] Round mudou para: {currentRound}");
        // Quando o round muda, se for preparação, compra cartas
        if (State == GameState.Preparation)
        {
            if (HandManager.Instance != null) 
                HandManager.Instance.DrawNewHand(currentRound);
        }
    }

    void UpdateUIState()
    {
        // AUDIO CONTROL
        if (AudioManager.Instance != null)
        {
            // Toca música de batalha tanto na preparação quanto no combate
            if (State == GameState.Battle || State == GameState.Preparation)
            {
                AudioManager.Instance.PlayMusic("Battle");
            }
            else
            {
                AudioManager.Instance.PlayMusic("Menu");
            }
        }

        // if (gameOverPanel != null) gameOverPanel.SetActive(false); // COMENTADO: Não desativamos automaticamente para poder ver a tela de fim de jogo
        
        // Apenas desativa na preparação e na batalha, mas não no END
        if (State != GameState.End && gameOverPanel != null) 
        {
            gameOverPanel.SetActive(false);
        }
        
        if (nextRoundButton != null) nextRoundButton.SetActive(false);
        if (restartButton != null) restartButton.SetActive(false);

        switch (State)
        {
            case GameState.WaitingForPlayers:
                SetText(waitingText, waitingTextLegacy, "Aguardando Jogadores...");
                if (waitingText != null) waitingText.gameObject.SetActive(true);
                if (waitingTextLegacy != null) waitingTextLegacy.gameObject.SetActive(true);
                
                if (playButton != null) playButton.SetActive(false);
                if (HandManager.Instance != null) HandManager.Instance.SetHandPanelVisible(false);
                break;

            case GameState.Preparation:
                if (waitingText != null) waitingText.gameObject.SetActive(false);
                if (waitingTextLegacy != null) waitingTextLegacy.gameObject.SetActive(false);
                
                if (playButton != null) playButton.SetActive(true);
                
                if (preparationTimerText != null) preparationTimerText.gameObject.SetActive(true);
                if (preparationTimerTextLegacy != null) preparationTimerTextLegacy.gameObject.SetActive(true);
                break;

            case GameState.Battle:
                if (playButton != null) playButton.SetActive(false);
                
                if (preparationTimerText != null) preparationTimerText.gameObject.SetActive(false);
                if (preparationTimerTextLegacy != null) preparationTimerTextLegacy.gameObject.SetActive(false);
                
                if (HandManager.Instance != null) HandManager.Instance.SetHandPanelVisible(false);
                
                // Inicia batalha localmente (animações, navmesh)
                StartBattleLocal();
                break;

            case GameState.End:
                if (gameOverPanel != null) gameOverPanel.SetActive(true);
                break;
        }
    }

    public override void Render()
    {
        // Atualiza UI do Timer (Client e Server)
        if (State == GameState.Preparation)
        {
            string timeStr = Mathf.CeilToInt(preparationTimer).ToString();
            Color col = (preparationTimer <= 3f) ? Color.red : Color.white;
            
            SetText(preparationTimerText, preparationTimerTextLegacy, timeStr, col);
        }

        if (debugDrawCards)
        {
            debugDrawCards = false;
            if (HandManager.Instance != null) HandManager.Instance.DrawNewHand(currentRound);
        }
    }

    void SetText(TMP_Text tmp, Text legacy, string content, Color? color = null)
    {
        if (tmp != null)
        {
            tmp.text = content;
            if (color.HasValue) tmp.color = color.Value;
        }
        
        if (legacy != null)
        {
            legacy.text = content;
            if (color.HasValue) legacy.color = color.Value;
        }
    }

    public void OnLocalPlayerReady()
    {
        Debug.Log("GameManager: Player Local pronto!");
        RefreshTeams();
        CheckIfCanStartGame();
    }

    public void RegisterFighter(AutoBattlerAI fighter)
    {
        if (fighter == null) return;
        if (teamPlayer.Contains(fighter) || teamEnemy.Contains(fighter)) return;

        if (fighter.CompareTag("Player"))
        {
            teamPlayer.Add(fighter);
        }
        else if (fighter.CompareTag("Enemy"))
        {
            teamEnemy.Add(fighter);
        }
        
        // Se o jogo já estiver em batalha, inicia o novo combatente imediatamente
        if (State == GameState.Battle)
        {
            Debug.Log($"[GameManager] Novo combatente {fighter.name} registrado durante batalha. Iniciando combate!");
            fighter.StartBattle();
        }

        CheckIfCanStartGame();
    }

    void CheckIfCanStartGame()
    {
        // Executado apenas no Server para mudar o Estado
        if (!Object.HasStateAuthority) 
        {
            // Debug.Log("CheckIfCanStartGame: Ignorado (Sem Autoridade)");
            return;
        }

        if (State == GameState.WaitingForPlayers)
        {
            // DEBUG: Permite jogar sozinho se já tiver bonecos nos dois times (spawnados por tecla)
            bool debugMode = teamPlayer.Count > 0 && teamEnemy.Count > 0;

            // Verifica se temos pelo menos 2 jogadores na sala OU se estamos em modo Debug
            bool enoughPlayers = Runner.SessionInfo.PlayerCount >= 2 || debugMode;
            
            // #if UNITY_EDITOR
            // enoughPlayers = true; // Permite testar sozinho no Editor (REMOVIDO PARA TESTE REAL)
            // #endif

            // Debug.Log($"[CheckIfCanStartGame] Players na Sessão: {Runner.SessionInfo.PlayerCount}. Enough? {enoughPlayers}. TeamPlayer: {teamPlayer.Count}, TeamEnemy: {teamEnemy.Count}");

            if (enoughPlayers)
            {
                // Verifica se os times já foram populados (ambos spawnaram seus bonecos)
                // Nota: Se o jogo for 1v1, esperamos 1 em cada time.
                if (teamPlayer.Count > 0 && teamEnemy.Count > 0)
                {
                    Debug.Log($"GameManager: Condições atendidas (Players: {Runner.SessionInfo.PlayerCount}, Teams: {teamPlayer.Count}v{teamEnemy.Count}). Iniciando...");
                    StartCoroutine(StartGameRoutine());
                }
                else
                {
                     // Debug.Log($"GameManager: Aguardando spawn dos personagens... (Players: {teamPlayer.Count}, Enemies: {teamEnemy.Count})");
                }
            }
            else
            {
                // Debug.Log($"GameManager: Aguardando segundo jogador... ({Runner.SessionInfo.PlayerCount}/2)");
                if (waitingText != null) waitingText.text = "Aguardando Jogador 2... (Ou use DEBUG)";
            }
        }
    }

    System.Collections.IEnumerator StartGameRoutine()
    {
        yield return new WaitForSeconds(2.0f);
        if (Object.HasStateAuthority)
        {
            State = GameState.Preparation; // Dispara OnStateChanged
            preparationTimer = preparationTime;
            processingRoundEnd = false; // Reseta flag ao iniciar o jogo
        }
    }

    public void RefreshTeams()
    {
        teamPlayer.Clear();
        teamEnemy.Clear();

        AutoBattlerAI[] allFighters = FindObjectsByType<AutoBattlerAI>(FindObjectsSortMode.None);
        foreach(var fighter in allFighters)
        {
           RegisterFighter(fighter);
        }
    }

    // Chamado pelo botão "PLAY" (Client pode chamar, mas precisa ser RPC se for autoritativo)
    // Como o botão é local, o ideal é que ele chame um RPC para o Server
    public void OnPlayButton()
    {
        // Se for Client clicando, precisaria de RPC. Mas aqui assumimos lógica simples por enquanto.
        // Vamos assumir que o PlayButton chama isso localmente e se tiver autoridade muda o estado.
        // Se não tiver autoridade, nada acontece (o Timer vai forçar eventualmente).
        
        if (Object.HasStateAuthority)
        {
            // Permite iniciar se estiver em Preparation OU se forçar (debug)
            if (State == GameState.Preparation)
            {
                Debug.Log("[GameManager] OnPlayButton: Iniciando Batalha!");
                
                // Garante que todos os lutadores spawnados (incluindo inimigos de teste) estejam registrados
                RefreshTeams();
                
                processingRoundEnd = false; // Reseta flag de fim de round
                State = GameState.Battle; // Dispara OnStateChanged -> UpdateUIState -> StartBattleLocal
                
                if (HandManager.Instance != null)
                {
                    HandManager.Instance.ClearHand();
                }

                // FORÇA ATUALIZAÇÃO NO HOST (Caso o callback OnChanged não dispare localmente)
                UpdateUIState();
            }
            else
            {
                Debug.LogWarning($"[GameManager] OnPlayButton ignorado. Estado atual: {State}");
            }
        }
        else
        {
             Debug.LogWarning("[GameManager] OnPlayButton ignorado. Não tenho StateAuthority.");
        }
    }

    void StartBattleLocal()
    {
        Debug.Log($"[GameManager] StartBattleLocal -> Players: {teamPlayer.Count}, Enemies: {teamEnemy.Count}");
        foreach (var fighter in teamPlayer) if(fighter != null) fighter.StartBattle();
        foreach (var fighter in teamEnemy) if(fighter != null) fighter.StartBattle();
    }

    public void OnCharacterDied(GameObject deadCharacter)
    {
        // Apenas o Server processa o resultado da batalha
        if (!Object.HasStateAuthority) return;
        
        // Evita que mortes repetidas (pós fim de round) disparem a lógica novamente
        if (processingRoundEnd) return;

        StartCoroutine(CheckForDrawRoutine(deadCharacter));
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_NotifyCharacterDied(NetworkId deadCharacterId)
    {
        if (Runner.TryFindObject(deadCharacterId, out NetworkObject obj))
        {
            OnCharacterDied(obj.gameObject);
        }
    }

    private System.Collections.IEnumerator CheckForDrawRoutine(GameObject firstDead)
    {
        yield return new WaitForSeconds(0.6f);
        
        if (processingRoundEnd) yield break;

        int playersAlive = 0;
        int enemiesAlive = 0;

        foreach (var p in teamPlayer) 
        {
            if (p != null && p.gameObject != null && p.gameObject.activeSelf && p.GetComponent<HeroStats>().currentHealth > 0) 
                playersAlive++;
        }
        foreach (var e in teamEnemy) 
        {
            if (e != null && e.gameObject != null && e.gameObject.activeSelf && e.GetComponent<HeroStats>().currentHealth > 0) 
                enemiesAlive++;
        }

        if (playersAlive == 0 && enemiesAlive == 0)
        {
            processingRoundEnd = true;
            RPC_ShowRoundResult(0); // Empate
        }
        else if (playersAlive == 0)
        {
            processingRoundEnd = true;
            enemyWins++;
            RPC_ShowRoundResult(2); // Vitória do Inimigo (Time 2)
        }
        else if (enemiesAlive == 0)
        {
            processingRoundEnd = true;
            playerWins++;
            RPC_ShowRoundResult(1); // Vitória do Player (Time 1)
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    void RPC_ShowRoundResult(int winnerTeam)
    {
        // Identifica meu time baseada na autoridade do GameManager (Host é Time 1, Client é Time 2)
        // Nota: Isso assume que o Host sempre tem StateAuthority do GameManager.
        int myTeam = Object.HasStateAuthority ? 1 : 2;
        
        string resultText = "";
        Color resultColor = Color.white;

        if (winnerTeam == 0)
        {
            resultText = "EMPATE!";
            resultColor = Color.yellow;
        }
        else if (winnerTeam == myTeam)
        {
            resultText = "VOCÊ VENCEU O ROUND!";
            resultColor = Color.green;
        }
        else
        {
            resultText = "VOCÊ PERDEU O ROUND!";
            resultColor = Color.red;
        }

        // Verifica se é o FINAL DO JOGO
        bool isGameEnd = (currentRound >= maxRounds);
        
        // --- COMPETITIVO: CALCULA MVP DO ROUND ---
        // Itera sobre todos os lutadores conhecidos para achar o maior dano
        int maxDmg = -1;
        string mvpName = "";
        
        List<AutoBattlerAI> allFighters = new List<AutoBattlerAI>();
        allFighters.AddRange(teamPlayer);
        allFighters.AddRange(teamEnemy);

        foreach(var f in allFighters)
        {
            if (f != null && f.GetComponent<HeroStats>() != null)
            {
                int dmg = f.GetComponent<HeroStats>().damageDealtInRound;
                if (dmg > maxDmg)
                {
                    maxDmg = dmg;
                    mvpName = f.name.Replace("(Clone)", "").Trim();
                }
            }
        }

        if (maxDmg > 0)
        {
            resultText += $"\n\n⭐ MVP: {mvpName}\n⚔️ {maxDmg} Dano";
        }
        // -----------------------------------------

        if (isGameEnd)
        {
            // Calcula vencedor final
            string finalText = "";
            if (playerWins > enemyWins)
            {
                 finalText = (myTeam == 1) ? "VITÓRIA FINAL!" : "DERROTA FINAL!";
                 resultColor = (myTeam == 1) ? Color.green : Color.red;
            }
            else if (enemyWins > playerWins)
            {
                 finalText = (myTeam == 2) ? "VITÓRIA FINAL!" : "DERROTA FINAL!";
                 resultColor = (myTeam == 2) ? Color.green : Color.red;
            }
            else
            {
                finalText = "EMPATE FINAL!";
                resultColor = Color.yellow;
            }
            
            resultText = $"{resultText}\n{finalText}\n(Placar: {playerWins} x {enemyWins})";
            
            // Inicia contagem para voltar ao menu
            StartCoroutine(AutoReturnToMenuRoutine());
        }
        else
        {
             resultText += $"\n(Placar: {playerWins} x {enemyWins})";
        }

        // Mostra UI
        Debug.Log($"[UI] Resultado: {resultText}");
        
        // Garante que a UI exista (caso tenha sido deletada ou não encontrada)
        if (gameOverPanel == null)
        {
            CreateFallbackUIIfNeeded();
        }

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling(); // Traz para frente
            
            // --- FIX: GARANTIA DE VISUALIZAÇÃO ---
            // 1. Garante que o painel ocupe a tela toda
            RectTransform rect = gameOverPanel.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            // 2. Garante que tenha um fundo escuro (se não tiver Image)
            if (gameOverPanel.GetComponent<Image>() == null)
            {
                 Image img = gameOverPanel.AddComponent<Image>();
                 img.color = new Color(0, 0, 0, 0.85f);
            }

            // 3. Garante que temos onde escrever o texto
            if (winnerText == null && winnerTextLegacy == null)
            {
                // Tenta achar de novo
                winnerText = gameOverPanel.GetComponentInChildren<TMP_Text>();
                if (winnerText == null) winnerTextLegacy = gameOverPanel.GetComponentInChildren<Text>();
                
                // Se ainda nulo, CRIA O TEXTO AGORA
                if (winnerText == null && winnerTextLegacy == null)
                {
                    Debug.Log("[UI] Criando texto de vitória dinamicamente...");
                    winnerText = CreateText(gameOverPanel.transform, "Dynamic_WinnerText", resultText, Vector2.zero, 60, Color.white);
                }
            }
            // --------------------------------------

            // Usa o método auxiliar para setar em ambos
            SetText(winnerText, winnerTextLegacy, resultText, resultColor);
        }

        // Se for Server, agenda o próximo round ou finaliza
        if (Object.HasStateAuthority)
        {
            if (!isGameEnd)
            {
                StartCoroutine(AutoStartNextRoundRoutine());
            }
            else
            {
                 State = GameState.End;
                 if (restartButton != null) restartButton.SetActive(true);
            }
        }
    }

    System.Collections.IEnumerator AutoStartNextRoundRoutine()
    {
        yield return new WaitForSeconds(3.0f);
        StartNextRound();
    }

    System.Collections.IEnumerator AutoReturnToMenuRoutine()
    {
        yield return new WaitForSeconds(3.0f);
        Debug.Log("[GameManager] Retornando ao Menu Principal...");
        
        SaveMatchResultToPlayFab();
        
        RestartGame();
    }
    
    void SaveMatchResultToPlayFab()
    {
        if (PlayFabManager.Instance == null) return;
        
        int myTeam = Object.HasStateAuthority ? 1 : 2;
        bool won = (myTeam == 1 && playerWins > enemyWins) || (myTeam == 2 && enemyWins > playerWins);
        
        int mmrChange = won ? 25 : -20;
        if (playerWins == enemyWins) mmrChange = 0;
        
        PlayFabManager.Instance.RecordMatchResult(won, mmrChange);
        
        int coinsEarned = won ? 50 : 10;
        coinsEarned += Mathf.Min(playerWins + enemyWins, 5) * 5;
        PlayFabManager.Instance.AddCoins(coinsEarned, won ? "Vitória" : "Partida");
        
        int totalDamage = 0;
        int totalReceived = 0;
        foreach (var f in teamPlayer)
        {
            if (f != null)
            {
                var stats = f.GetComponent<HeroStats>();
                if (stats != null) totalDamage += stats.damageDealtInRound;
            }
        }
        PlayFabManager.Instance.AddMatchStats(totalDamage, totalReceived);
        
        Debug.Log($"[GameManager] Partida salva: {(won ? "Vitória" : "Derrota")}, MMR {(mmrChange >= 0 ? "+" : "")}{mmrChange}, +{coinsEarned} moedas");
    }

    public void StartNextRound()
    {
        if (!Object.HasStateAuthority) return;
        if (currentRound >= maxRounds) return;

        currentRound++;
        State = GameState.Preparation; // Volta para preparação (dispara OnStateChanged em todos)
        preparationTimer = preparationTime;
        processingRoundEnd = false; // Reseta a flag para o próximo round

        // FORÇA ATUALIZAÇÃO NO HOST
        UpdateUIState();
    }

    public void ShowVictoryByDisconnect()
    {
        Debug.Log("[GameManager] ShowVictoryByDisconnect chamado.");
        
        State = GameState.End;
        
        // Garante que a UI exista
        if (gameOverPanel == null) CreateFallbackUIIfNeeded();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            gameOverPanel.transform.SetAsLastSibling();

             // 1. Garante que o painel ocupe a tela toda
            RectTransform rect = gameOverPanel.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            // 2. Garante que tenha um fundo escuro
            if (gameOverPanel.GetComponent<Image>() == null)
            {
                 Image img = gameOverPanel.AddComponent<Image>();
                 img.color = new Color(0, 0, 0, 0.85f);
            }

            // 3. Garante texto
            if (winnerText == null && winnerTextLegacy == null)
            {
                winnerText = gameOverPanel.GetComponentInChildren<TMP_Text>();
                if (winnerText == null) winnerTextLegacy = gameOverPanel.GetComponentInChildren<Text>();
                
                if (winnerText == null && winnerTextLegacy == null)
                {
                    winnerText = CreateText(gameOverPanel.transform, "Dynamic_WinnerText", "", Vector2.zero, 60, Color.white);
                }
            }

            SetText(winnerText, winnerTextLegacy, "VITÓRIA POR W.O.\n(Oponente Desconectou)", Color.green);
        }
    }

    public void RestartGame()
    {
        // Inicia o desligamento do Fusion.
        // O FusionLauncher escutará o callback OnShutdown e fará o reload da cena lá.
        // Isso evita conflitos e objetos duplicados.
        
        bool shutdownTriggered = false;

        if (Object != null && Object.IsValid)
        {
            Runner.Shutdown();
            shutdownTriggered = true;
        }
        else
        {
            // Se não for válido (já desconectou), tenta achar o Runner na cena e desligar
            var runner = FindFirstObjectByType<NetworkRunner>();
            if (runner != null) 
            {
                runner.Shutdown();
                shutdownTriggered = true;
            }
        }

        // Se não conseguiu desligar (ex: sem runner), recarrega a cena manualmente como fallback
        if (!shutdownTriggered)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void ShowUltimateActivation(string heroName, Color color)
    {
        if (ultimateAnnouncementText == null && ultimateAnnouncementTextLegacy == null)
        {
             CreateFallbackUIIfNeeded();
        }

        // --- FIX DE SEGURANÇA DE UI ---
        // 1. Recupera o Transform do texto que estamos usando
        Transform targetTrans = null;
        if (ultimateAnnouncementText != null) targetTrans = ultimateAnnouncementText.transform;
        else if (ultimateAnnouncementTextLegacy != null) targetTrans = ultimateAnnouncementTextLegacy.transform;

        if (targetTrans != null)
        {
            // 2. Verifica se está dentro de um Canvas (UI precisa de Canvas para aparecer)
            if (targetTrans.GetComponentInParent<Canvas>() == null)
            {
                // Tenta achar um Canvas pai válido (usando o playButton como referência ou buscando global)
                Canvas uiCanvas = null;
                if (playButton != null) uiCanvas = playButton.GetComponentInParent<Canvas>();
                if (uiCanvas == null) uiCanvas = FindFirstObjectByType<Canvas>();

                if (uiCanvas != null)
                {
                    targetTrans.SetParent(uiCanvas.transform, false);
                    Debug.LogWarning("[GameManager] Texto de Ultimate estava fora de um Canvas. Movido automaticamente para dentro do Canvas.");
                }
            }

            // 3. Força posição visível (Centralizado e um pouco acima) se estiver muito longe
            RectTransform rect = targetTrans.GetComponent<RectTransform>();
            if (rect != null)
            {
                // Se a posição Y for muito alta (tipo 1900 como no seu print), reseta para 250
                if (Mathf.Abs(rect.anchoredPosition.y) > 600)
                {
                     rect.anchoredPosition = new Vector2(0, 250); // Posição segura acima do centro
                     rect.anchorMin = new Vector2(0.5f, 0.5f); // Centro
                     rect.anchorMax = new Vector2(0.5f, 0.5f); // Centro
                     rect.pivot = new Vector2(0.5f, 0.5f);     // Centro
                     Debug.LogWarning($"[GameManager] Texto de Ultimate estava fora da tela (Y={rect.anchoredPosition.y}). Posição resetada para (0, 250).");
                }
            }
            
            targetTrans.SetAsLastSibling(); // Garante que fique na frente de outros elementos
        }
        // -----------------------------

        string msg = $"{heroName} USOU A ULTIMATE!";
        SetText(ultimateAnnouncementText, ultimateAnnouncementTextLegacy, msg, color);
        
        if (ultimateAnnouncementText != null) ultimateAnnouncementText.gameObject.SetActive(true);
        if (ultimateAnnouncementTextLegacy != null) ultimateAnnouncementTextLegacy.gameObject.SetActive(true);

        StopCoroutine(nameof(HideUltimateTextRoutine));
        StartCoroutine(nameof(HideUltimateTextRoutine));
    }

    System.Collections.IEnumerator HideUltimateTextRoutine()
    {
        yield return new WaitForSeconds(2.0f);
        if (ultimateAnnouncementText != null) ultimateAnnouncementText.gameObject.SetActive(false);
        if (ultimateAnnouncementTextLegacy != null) ultimateAnnouncementTextLegacy.gameObject.SetActive(false);
    }
}
