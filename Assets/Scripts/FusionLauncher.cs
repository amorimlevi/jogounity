using Fusion;
using Fusion.Sockets;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;
using System;

public class FusionLauncher : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner _runner;

    [Header("UI Reference")]
    public GameObject characterSelectionPanel; 
    public CharacterSelectionUI menuUI; // Alterado para usar o script existente na cena

    [Header("Prefabs")]
    public List<NetworkPrefabRef> availablePrefabs = new List<NetworkPrefabRef>(); 
    
    public int selectedCharIndex = 1; // Padrão Melee
    
    private bool _isLookingForMatch = false;
    private bool _isReconnecting = false;

    async void Start()
    {
        // Reseta estado interno
        _isLookingForMatch = false;
        _gameReady = false;
        
        // Garante que a câmera esteja na posição original (Player 1/Menu)
        var camAdapter = Camera.main.GetComponent<CameraAspectAdapter>();
        if (camAdapter != null)
        {
            camAdapter.ResetCamera();
        }

        // Aguarda um frame para garantir inicialização
        await Task.Yield(); 

        // Cria o Runner se não existir
        if (_runner == null)
        {
            _runner = GetComponent<NetworkRunner>();
            if (_runner == null) _runner = gameObject.AddComponent<NetworkRunner>();
        }
    }

    public void SetCharacterIndex(int index)
    {
        selectedCharIndex = index;
    }

    // Inicia o processo de busca
    public async void FindMatch()
    {
        // Se ainda estiver reconectando, aguarda
        if (_isReconnecting)
        {
            Debug.Log("Aguardando limpeza da conexão anterior...");
            if (menuUI != null) menuUI.UpdateStatus("Reconectando...");
            
            // Aguarda até que a reconexão seja finalizada
            while (_isReconnecting)
            {
                await Task.Delay(100);
            }
        }
        
        Debug.Log("Iniciando busca de partida...");
        _isLookingForMatch = true;

        // Garante que o runner existe e está limpo
        if (_runner == null) 
        {
            _runner = gameObject.AddComponent<NetworkRunner>();
        }

        // Entra no Lobby para ver as salas existentes
        var result = await _runner.JoinSessionLobby(SessionLobby.ClientServer);

        if (result.Ok)
        {
             if (menuUI != null) menuUI.UpdateStatus("Procurando salas...");
        }
        else
        {
             Debug.LogError($"Falha ao entrar no Lobby: {result.ShutdownReason}");
             if (menuUI != null) menuUI.UpdateStatus("Erro de Conexão. Tente novamente.");
             _isLookingForMatch = false;
             
             // Reativa os botões para tentar novamente
             if (menuUI != null) menuUI.ResetButtons();
             
             // Limpa o runner com problema para permitir nova tentativa
             if (_runner != null)
             {
                 Destroy(_runner);
                 _runner = null;
             }
        }
    }

    // Chamado automaticamente pelo Fusion quando a lista de salas atualiza
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) 
    {
        if (!_isLookingForMatch) return;

        Debug.Log($"Lista de sessões recebida. Total: {sessionList.Count}");

        SessionInfo availableSession = null;

        // Procura a primeira sala com vaga
        foreach (var session in sessionList)
        {
            if (session.PlayerCount < session.MaxPlayers && session.IsOpen)
            {
                availableSession = session;
                break;
            }
        }

        if (availableSession != null)
        {
            Debug.Log($"Sala encontrada: {availableSession.Name}. Entrando...");
            if (menuUI != null) menuUI.UpdateStatus("Sala encontrada! Entrando...");
            StartGame(GameMode.Shared, availableSession.Name);
        }
        else
        {
            Debug.Log("Nenhuma sala disponível. Criando nova...");
            if (menuUI != null) menuUI.UpdateStatus("Criando nova sala...");
            // Cria uma sala com nome aleatório (GUID)
            StartGame(GameMode.Shared, System.Guid.NewGuid().ToString()); 
        }

        // Para de procurar para não tentar entrar duas vezes
        _isLookingForMatch = false;
    }

    async void StartGame(GameMode mode, string sessionName)
    {
        if (_runner == null) _runner = gameObject.AddComponent<NetworkRunner>();

        _runner.ProvideInput = true;

        // Configurações explícitas para garantir conexão na mesma região e AppID
        var appSettings = new Fusion.Photon.Realtime.FusionAppSettings();
        appSettings.AppIdFusion = "bef2d83d-b24c-4676-9566-1a29fd89e3c1"; // ID do Screenshot
        appSettings.FixedRegion = "sa"; // Força região South America
        appSettings.UseNameServer = true;
        appSettings.AppVersion = "1.0"; // Garante versão igual

        var startGameArgs = new StartGameArgs()
        {
            GameMode = mode,
            SessionName = sessionName, 
            Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
            SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>(),
            CustomPhotonAppSettings = appSettings,
            PlayerCount = 2 // LIMITA A SALA A 2 JOGADORES
        };

        await _runner.StartGame(startGameArgs);
        
        Debug.Log($"Fusion Iniciado na sala: {sessionName}. Conectando na região SA...");
    }

    // Variável para controlar se a partida começou
    private bool _gameReady = false;

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) 
    {
        Debug.Log($"Jogador entrou: {player}");
        
        // Esconde o menu completo
        if (menuUI == null) menuUI = FindFirstObjectByType<CharacterSelectionUI>();
        if (menuUI != null) 
        {
            menuUI.HideMenu();
        }
        else
        {
            Debug.LogWarning("menuUI não encontrado!");
        }

        // Spawna o personagem APENAS se formos o dono da sessão ou se estivermos no modo Shared e formos o jogador local
        if (player == runner.LocalPlayer)
        {
            Vector3 spawnPos = new Vector3(0, 0, -5f); // Player 1 Base
            Quaternion spawnRot = Quaternion.identity;

            if (runner.SessionInfo.PlayerCount > 1)
            {
                spawnPos = new Vector3(0, 0, 4.69f); // Player 2 Base (Espelhado)
                spawnRot = Quaternion.Euler(0, 180, 0);
            }
            
            // Seleciona o prefab...
            NetworkPrefabRef prefabToSpawn = availablePrefabs[1]; 
            if (selectedCharIndex >= 0 && selectedCharIndex < availablePrefabs.Count)
            {
                prefabToSpawn = availablePrefabs[selectedCharIndex];
            }

            NetworkObject networkPlayer = runner.Spawn(prefabToSpawn, spawnPos, spawnRot, player);
            
            // --- REGISTRO NO HANDMANAGER ---
            // O AutoBattlerAI cuidará das Tags e da Câmera automaticamente no método Spawned()
            var heroStats = networkPlayer.GetComponent<HeroStats>();
            if (heroStats != null)
            {
                 if (HandManager.Instance != null) HandManager.Instance.SetLocalPlayer(heroStats);
            }
            }

        // VERIFICA SE TEMOS 2 JOGADORES PARA INICIAR
        CheckGameStart(runner);
    }

    void CheckGameStart(NetworkRunner runner)
    {
        if (runner.SessionInfo.PlayerCount >= 2)
        {
            Debug.Log("2 Jogadores Conectados! Iniciando Jogo...");
            _gameReady = true;
            
            // Aqui você pode chamar um evento ou ativar um objeto de "Batalha Iniciada"
            // Exemplo: FusionBattleStarter.Instance.StartBattle();
            
            if (menuUI != null) menuUI.UpdateStatus(""); // Limpa texto de status
        }
        else
        {
            Debug.Log("Aguardando Oponente...");
            _gameReady = false;
            if (menuUI != null) 
            {
                // Reativa o texto de status para mostrar que está esperando
                menuUI.UpdateStatus("Aguardando Oponente..."); 
            }
        }
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) 
    {
        Debug.Log($"FusionLauncher: Player Left: {player}");
        
        // Se o jogo estava rolando e um jogador saiu (que não sou eu)...
        if (_gameReady && player != runner.LocalPlayer)
        {
            Debug.Log("Oponente saiu! Declarando vitória por W.O.");
            
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ShowVictoryByDisconnect();
            }
            
            // Inicia rotina para voltar ao menu
            StartCoroutine(ReturnToMenuAfterDelay());
        }
    }

    private System.Collections.IEnumerator ReturnToMenuAfterDelay()
    {
        yield return new WaitForSeconds(4.0f);
        if (_runner != null) _runner.Shutdown();
    }

    public void OnInput(NetworkRunner runner, NetworkInput input) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public async void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) 
    {
        Debug.Log($"Fusion Shutdown: {shutdownReason}");
        
        _isLookingForMatch = false;
        _gameReady = false;
        _isReconnecting = true;

        // IMPORTANTE: Destroi o runner antigo para permitir nova conexão
        if (_runner != null)
        {
            Destroy(_runner);
            _runner = null;
        }
        
        // Remove o SceneManager duplicado se existir
        var oldSceneManager = GetComponent<NetworkSceneManagerDefault>();
        if (oldSceneManager != null)
        {
            Destroy(oldSceneManager);
        }

        // Reseta a câmera
        if (Camera.main != null)
        {
            var camAdapter = Camera.main.GetComponent<CameraAspectAdapter>();
            if (camAdapter != null) camAdapter.ResetCamera();
        }

        // REINICIA A CENA COMPLETAMENTE
        // Isso garante que todos os sistemas (UI, GameObjects, State) sejam resetados para o estado inicial (Menu)
        // Também resolve problemas com objetos DontDestroyOnLoad duplicados destruindo este objeto antes de carregar
        
        string currentScene = SceneManager.GetActiveScene().name;
        
        // Se este GameObject for DontDestroyOnLoad (comum no Fusion), precisamos destruí-lo
        // para que ele não seja duplicado quando a cena recarregar.
        Destroy(gameObject);
        
        SceneManager.LoadScene(currentScene);
    }
    public void OnConnectedToServer(NetworkRunner runner) 
    {
        Debug.Log($"Conectado ao Servidor Photon! Região: {runner.SessionInfo.Region} | Sala: {runner.SessionInfo.Name}");
        if(characterSelectionPanel != null) characterSelectionPanel.SetActive(false);
    }
    
    // Callbacks restantes...
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) 
    {
        Debug.LogError($"Falha na conexão: {reason}");
        
        // Se falhou porque a sala estava cheia ou fechou enquanto tentávamos entrar, tenta procurar de novo
        if (reason == NetConnectFailedReason.ServerFull || reason == NetConnectFailedReason.ServerRefused)
        {
            if (menuUI != null) menuUI.UpdateStatus("Sala cheia, procurando outra...");
            
            // Reinicia a busca
            _isLookingForMatch = true;
            runner.JoinSessionLobby(SessionLobby.ClientServer);
        }
        else
        {
            if (menuUI != null) menuUI.UpdateStatus("Erro ao conectar.");
        }
    }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    // public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { } // REMOVIDO: Já implementado acima
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, System.ArraySegment<byte> data) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
}
