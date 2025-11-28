/*
using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;

public class CharacterSpawner : NetworkBehaviour
{
    [Header("Prefabs dos Personagens")]
    public GameObject prefabTanque; // Index 0
    public GameObject prefabMelee;  // Index 1
    public GameObject prefabRange;  // Index 2
    public GameObject prefabAssassin; // Index 3

    private Dictionary<ulong, int> clientSelections = new Dictionary<ulong, int>();

    public static CharacterSpawner Instance; // Singleton para acesso fácil

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        SubscribeToEvents();
    }

    void SubscribeToEvents()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.ConnectionApprovalCallback -= ApprovalCheck;
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            
            NetworkManager.Singleton.ConnectionApprovalCallback += ApprovalCheck;
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            
            Debug.Log("CharacterSpawner: Inscrito nos eventos do NetworkManager.");
        }
        else
        {
            Debug.LogWarning("CharacterSpawner: NetworkManager.Singleton é NULL no Start! Tentando novamente em breve...");
            Invoke(nameof(SubscribeToEvents), 0.1f); 
        }
    }
    
    public override void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
             NetworkManager.Singleton.ConnectionApprovalCallback -= ApprovalCheck;
             NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
        base.OnDestroy();
    }

    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        int selectedIndex = 1; 
        
        if (request.Payload != null && request.Payload.Length >= 4)
        {
            selectedIndex = System.BitConverter.ToInt32(request.Payload, 0);
            Debug.Log($"CharacterSpawner: Client {request.ClientNetworkId} enviou payload com escolha: {selectedIndex}");
        }
        else
        {
            Debug.LogWarning($"CharacterSpawner: Client {request.ClientNetworkId} conectou SEM payload ou payload inválido. Usando padrão (Melee).");
        }

        if (clientSelections.ContainsKey(request.ClientNetworkId))
            clientSelections[request.ClientNetworkId] = selectedIndex;
        else
            clientSelections.Add(request.ClientNetworkId, selectedIndex);

        response.Approved = true;
        response.CreatePlayerObject = false; 
        response.Pending = false;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!IsServer) return;

        int index = 1; 
        if (clientSelections.ContainsKey(clientId))
        {
            index = clientSelections[clientId];
        }

        GameObject prefabToSpawn = prefabMelee; 
        
        if (index == 0) prefabToSpawn = prefabTanque;
        else if (index == 2) prefabToSpawn = prefabRange;
        else if (index == 3) prefabToSpawn = prefabAssassin;

        if (prefabToSpawn == null)
        {
            Debug.LogError($"CharacterSpawner: Prefab para index {index} não foi atribuído no Inspector!");
            return;
        }

        GameObject newPlayer = Instantiate(prefabToSpawn);
        newPlayer.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, true);
        
        Debug.Log($"CharacterSpawner: Spawnou {newPlayer.name} para ClientID {clientId}");
    }

    // NOVO: Sincroniza o Round com todos os clientes
    [ClientRpc]
    public void StartRoundClientRpc(int round)
    {
        Debug.Log($"[ClientRpc] Iniciando Round {round} no Client");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentRound = round;
            GameManager.Instance.StartPreparationPhase();
        }
    }
}
*/
using UnityEngine;

public class CharacterSpawner : MonoBehaviour
{
    public static CharacterSpawner Instance;
    void Awake() { Instance = this; }
    public void StartRoundClientRpc(int round) { } // Stub
}

