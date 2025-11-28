/*
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using System.Linq;
using Unity.Networking.Transport.Relay; // Necessário para RelayServerData

public class RelayManager : MonoBehaviour
{
    public static RelayManager Instance { get; private set; }

    public string JoinCode { get; private set; }

    private void Awake()
    {
        // Garante Singleton
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        
        // Blindagem Awake REMOVIDA: ApplyWebGLFix estava causando conflito.
        // ApplyWebGLFix();
    }
    
    private void OnEnable()
    {
        // ApplyWebGLFix();
    }

    // MÉTODO REMOVIDO: O "Fix" de forçar 0.0.0.0 no Awake estava sobrescrevendo a configuração do Relay
    // ...
    // ...

    private async void Start()
    {
        // ApplyWebGLFix();
        
        // LIMPEZA DE NETWORK MANAGERS FANTASMAS
        // Se houver mais de um NetworkManager, isso causa o bug de 127.0.0.1
        var netManagers = FindObjectsByType<NetworkManager>(FindObjectsSortMode.None);
        if (netManagers.Length > 1)
        {
            Debug.LogWarning($"[RelayManager] Encontrados {netManagers.Length} NetworkManagers! Destruindo duplicatas...");
            foreach(var nm in netManagers)
            {
                // Mantém apenas o Singleton atual ou o que está nesta cena
                if (nm != NetworkManager.Singleton)
                {
                     Debug.LogWarning($"[RelayManager] Destruindo NetworkManager fantasma: {nm.name}");
                     Destroy(nm.gameObject);
                }
            }
        }

        try 
        {
            // CRITICAL FIX FOR LOCAL TESTING:
            // Initialize with a random profile so each browser tab gets a unique Player ID.
            // This prevents "Allocation ID not found" errors caused by ID conflicts when testing locally.
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                var options = new InitializationOptions();
                // Use a random profile to ensure unique identity for local testing
                options.SetProfile("Player_" + Random.Range(0, 100000));
                await UnityServices.InitializeAsync(options);
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                AuthenticationService.Instance.SignedIn += () =>
                {
                    Debug.Log("Signed in " + AuthenticationService.Instance.PlayerId);
                };
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Aviso na inicialização do RelayManager: {e.Message}");
        }
    }

    private void Update()
    {
        // Monitoramento de conexão do Relay
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.IsListening)
        {
             // Apenas um log a cada 5 segundos para saber se o Host ainda acha que está vivo
             if (Time.frameCount % 300 == 0) 
             {
                 // Debug.Log($"[RelayManager] Host ainda ativo. Clientes conectados: {NetworkManager.Singleton.ConnectedClients.Count}");
             }
        }
    }

    public async System.Threading.Tasks.Task CreateRelay(int maxConnections = 1)
    {
        try
        {
            if (NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
            
            // Cria alocação no Relay
            // Voltando para seleção automática de região (null) pois região fixa pode falhar se não habilitada
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxConnections);

            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            JoinCode = joinCode;
            
            Debug.Log($"Sala Criada! Código: {joinCode}");

            // FORÇAR WSS PARA TODOS (WebGL, Android, PC)
            string connectionType = "wss"; 
            
            Debug.Log($"[RelayManager] Host Configurando Relay com tipo: {connectionType}");

            // Busca manual do endpoint WSS na lista de endpoints alocados
            RelayServerEndpoint targetEndpoint = null;
            foreach(var ep in allocation.ServerEndpoints)
            {
                 Debug.Log($"[Endpoint] {ep.ConnectionType} -> {ep.Host}:{ep.Port} (Secure: {ep.Secure})");
                 if (ep.ConnectionType == connectionType)
                 {
                     targetEndpoint = ep;
                     break;
                 }
            }

            if (targetEndpoint == null)
            {
                 Debug.LogError($"[RelayManager] Endpoint {connectionType} não encontrado! O Relay não alocou WSS.");
                 // Tenta dtls apenas como fallback para não crashar, mas WebGL vai falhar.
                 targetEndpoint = allocation.ServerEndpoints.FirstOrDefault(e => e.ConnectionType == "dtls");
            }

            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            
            // Configura Host usando RelayServerData (Abordagem correta para Unity 2022+/Netcode 1.0+)
            // Isso resolve o problema de "Mismatched Relay configuration"
            
            // Criação do objeto RelayServerData focado no endpoint WSS
            RelayServerData relayServerData = new RelayServerData(allocation, "wss");
            
            // Aplica ao transporte
            transport.SetRelayServerData(relayServerData);

            // SOLUÇÃO DEFINITIVA (VERSÃO 3): REMOÇÃO BRUTA DO BIND
            // O erro persiste mesmo setando UseWebSockets = false.
            // Isso indica que o UnityTransport está tentando fazer bind baseado em alguma configuração residual ou padrão.
            
            // Se limpar o ServerListenAddress não funcionou (ainda tenta bind), vamos tentar setar para um IP inválido/nulo que bypassa a verificação de bind.
            // Mas o problema real é o método CreateDriver chamando Bind().
            
            // Vamos tentar setar explicitamente ConnectionData.ServerListenAddress = "0.0.0.0" NOVAMENTE,
            // mas dessa vez GARANTINDO que UseWebSockets é FALSE.
            // Se for 0.0.0.0, o UnityTransport (em algumas versões) ignora o erro de WebGL não suportado se não for "WebSocket Server".
            
            transport.UseWebSockets = false; 
            transport.ConnectionData.ServerListenAddress = "0.0.0.0";

            // CRITICAL HACK: 
            // Se o protocolo for 'wss', o Unity Transport pode forçar o bind se achar que é Server.
            // Vamos enganar o transporte. O RelayServerData já tem tudo que precisa.
            // Não há muito mais o que fazer via script se isso falhar, exceto garantir que o NetworkManager
            // no Editor não tenha "Use WebSockets" marcado por padrão.
            
            Debug.Log($"[RelayManager] Host Configurado via RelayServerData (WSS). UseWebSockets=FALSE, Address=0.0.0.0");
        }
        catch (RelayServiceException e)
        {
            Debug.LogError(e);
        }
    }

    public async System.Threading.Tasks.Task<bool> JoinRelay(string joinCode)
    {
        try
        {
            string cleanCode = joinCode.Trim();

            if (NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
                await System.Threading.Tasks.Task.Delay(100);
            }
            
            Debug.Log($"Tentando entrar com código: {cleanCode}");

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(cleanCode);

            // FORÇAR WSS PARA TODOS
            string connectionType = "wss";

            Debug.Log($"[RelayManager] Configurando CLIENT com: {connectionType}");
            
            RelayServerEndpoint targetEndpoint = null;
            foreach(var ep in joinAllocation.ServerEndpoints)
            {
                 if (ep.ConnectionType == connectionType)
                 {
                     targetEndpoint = ep;
                     break;
                 }
            }
            
            if (targetEndpoint == null)
            {
                Debug.LogError($"[RelayManager] CRÍTICO: Endpoint {connectionType} não encontrado!");
                return false;
            }

            // CONFIGURAÇÃO MANUAL DO CLIENTE (USANDO RELAYSERVERDATA)
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            
            // Configura WebSockets ANTES de aplicar os dados do Relay
            transport.UseWebSockets = true;

            // Loga todos os endpoints para debug
            Debug.Log("[RelayManager] Listando endpoints disponíveis na alocação (Join):");
            foreach(var ep in joinAllocation.ServerEndpoints)
            {
                 Debug.Log($"- {ep.ConnectionType}: {ep.Host}:{ep.Port} (Secure: {ep.Secure})");
            }

            // Cria os dados de conexão do Client focados em WSS
            // Nota: Isso deve preencher internamente o transporte com o IP/Porta do servidor Relay
            RelayServerData relayServerData = new RelayServerData(joinAllocation, "wss");
            
            // Aplica ao transporte
            transport.SetRelayServerData(relayServerData);
            
            // Garante que o Client também não tente usar WS direto (embora menos crítico)
            transport.UseWebSockets = false;
            transport.ConnectionData.ServerListenAddress = ""; // Limpeza

            // FORÇA BRUTA: Garante que o endereço e porta foram atualizados corretamente
            // Se SetRelayServerData falhou silenciosamente (comum em algumas versões WebGL), fazemos manual.
            if (transport.ConnectionData.Address == "0.0.0.0" || string.IsNullOrEmpty(transport.ConnectionData.Address))
            {
                 Debug.LogWarning("[RelayManager] SetRelayServerData não atualizou o endereço! Aplicando Correção Manual (Hardcoded do Allocation)...");
                 
                 // Busca o endpoint WSS novamente
                 var wssEndpoint = joinAllocation.ServerEndpoints.FirstOrDefault(e => e.ConnectionType == "wss");
                 if (wssEndpoint != null)
                 {
                     transport.ConnectionData.Address = wssEndpoint.Host;
                     transport.ConnectionData.Port = (ushort)wssEndpoint.Port;
                     // transport.ConnectionData.ServerListenAddress = "0.0.0.0"; // Removido para evitar conflito
                     Debug.Log($"[RelayManager] Correção Manual Aplicada: {transport.ConnectionData.Address}:{transport.ConnectionData.Port}");
                 }
            }
            
            Debug.Log($"[RelayManager] Client Configurado via RelayServerData (WSS). Conectando a: {transport.ConnectionData.Address}:{transport.ConnectionData.Port}");
            
            return true;
        }
        catch (RelayServiceException e)
        {
            Debug.LogError($"Erro Relay: {e.Message}");
            return false;
        }
    }
}
*/
using UnityEngine;

public class RelayManager : MonoBehaviour
{
    // Classe desativada para migração Photon Fusion
    // Descomente o código acima se precisar voltar para Unity Relay
}

