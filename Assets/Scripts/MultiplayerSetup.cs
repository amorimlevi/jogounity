/*
using Unity.Netcode;
using UnityEngine;

public class MultiplayerSetup : NetworkBehaviour
{
    public bool isAI = false;

    void Awake()
    {
        Debug.Log($"[MultiplayerSetup] Awake no objeto {gameObject.name} (InstanceID: {GetInstanceID()})");
    }

    public override void OnNetworkSpawn()
    {
        Debug.Log($"[MultiplayerSetup] INICIO SPAWN. Objeto: {gameObject.name}, ID: {OwnerClientId}, SouServer: {IsServer}, SouDono: {IsOwner}");

        // LÓGICA DO SERVIDOR: Posicionar os jogadores corretamente
        if (IsServer)
        {
            Debug.Log($"[MultiplayerSetup] Posicionando no Servidor...");
            if (IsOwner) // É o Host
            {
                transform.position = new Vector3(0, 0, -8); // Host em -8
                transform.rotation = Quaternion.identity;
                Debug.Log($"[MultiplayerSetup] Host posicionado em -8");
            }
            else // É o Client (Visitante)
            {
                transform.position = new Vector3(0, 0, 2); // Client em 2
                transform.rotation = Quaternion.Euler(0, 180, 0);
                Debug.Log($"[MultiplayerSetup] Client posicionado em 2");
            }
            
            // IMPORTANTE: Atualiza a posição inicial salva no AutoBattlerAI para o reset funcionar
            var ai = GetComponent<AutoBattlerAI>();
            if (ai != null) ai.UpdateStartPosition();
            
            // CONFIGURAÇÃO DE TAGS DE BATALHA (SERVER-SIDE)
            // Isso garante que o servidor saiba quem ataca quem
            if (ai != null)
            {
                if (IsOwner) // É o Host (Player 1)
                {
                    gameObject.tag = "Player";
                    ai.enemyTag = "Enemy";
                    Debug.Log($"[MultiplayerSetup SERVER] Configurando {gameObject.name} (Host) para caçar 'Enemy'");
                }
                else // É o Client (Player 2)
                {
                    gameObject.tag = "Enemy";
                    ai.enemyTag = "Player";
                    Debug.Log($"[MultiplayerSetup SERVER] Configurando {gameObject.name} (Client) para caçar 'Player'");
                }
            }
        }
        else
        {
             Debug.Log($"[MultiplayerSetup] Sou Cliente (não server), aguardando sincronia de posição...");
        }

        // Se for um inimigo AI (Debug/SinglePlayer)
        if (isAI)
        {
            tag = "Enemy";
            var ai = GetComponent<AutoBattlerAI>();
            if (ai != null) 
            {
                ai.enemyTag = "Player";
                transform.position = new Vector3(0, 0, 3); 
                transform.rotation = Quaternion.Euler(0, 180, 0);
                ai.UpdateStartPosition(); // Atualiza para AI também
            }
            GameManager.Instance.RegisterFighter(ai);
            return;
        }

        // LÓGICA LOCAL (Para quem está controlando ou vendo)
        if (IsOwner)
        {
            // SE ESSE BONECO SOU EU
            tag = "Player";
            
            // Configura Câmera Inicial
            SetupCameraClient();
            
            // FORÇA POSIÇÃO LOCALMENTE (CLIENT PREDICTION)
            // Se eu sou Client, eu sei que devo estar na posição Z=2 (ou 4).
            // O servidor vai confirmar isso depois, mas já me coloco lá para não ficar invisível.
            if (!IsServer)
            {
                transform.position = new Vector3(0, 0, 2);
                transform.rotation = Quaternion.Euler(0, 180, 0);
                Debug.Log("[MultiplayerSetup] Forçando posição inicial do Client localmente (0,0,2)");
            }

            // Conecta com o HandManager para receber cartas
            if (HandManager.Instance != null)
            {
                HandManager.Instance.playerStats = GetComponent<HeroStats>();
                Debug.Log("MultiplayerSetup: Player conectado ao HandManager!");
            }

            // Avisa o GameManager que estamos prontos
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLocalPlayerReady();
            }

            // Eu procuro inimigos
            var ai = GetComponent<AutoBattlerAI>();
            if (ai != null) ai.enemyTag = "Enemy";
        }
        else
        {
            // SE ESSE BONECO É O OUTRO JOGADOR (INIMIGO PARA MIM)
            tag = "Enemy";
            // Ele procura por mim (Player)
            var ai = GetComponent<AutoBattlerAI>();
            if (ai != null) ai.enemyTag = "Player";
        }

        // Registra no GameManager (Todo mundo registra todo mundo)
        GameManager.Instance.RegisterFighter(GetComponent<AutoBattlerAI>());
    }

    void SetupCameraClient()
    {
        // Se eu sou o Client, preciso girar minha câmera para ver de cima
        if (!IsServer && IsOwner) 
        {
            if (Camera.main != null)
            {
                // Posição fixa para Client ver o tabuleiro invertido
                Camera.main.transform.position = new Vector3(0, 15, 10); 
                Camera.main.transform.rotation = Quaternion.Euler(60, 180, 0);
                Debug.Log("[MultiplayerSetup] Câmera posicionada para Client (Invertida)");
            }
        }
    }

    void Update()
    {
        // DEBUG DE POSIÇÃO E CAMERA CONSTANTE
        if (IsOwner && !IsServer)
        {
             // Força a câmera a ficar na posição certa TODO FRAME (correção bruta)
             if (Camera.main != null)
             {
                 // Se a câmera sair do lugar, puxa ela de volta
                 if (Vector3.Distance(Camera.main.transform.position, new Vector3(0, 15, 10)) > 0.1f)
                 {
                     Camera.main.transform.position = new Vector3(0, 15, 10);
                     Camera.main.transform.rotation = Quaternion.Euler(60, 180, 0);
                 }
             }
        }

        // DEBUG: Apenas para entender onde o boneco está se perdendo
        if (IsOwner && Input.GetKeyDown(KeyCode.P))
        {
            Debug.Log($"[POSIÇÃO ATUAL] {name}: {transform.position} | Câmera: {(Camera.main != null ? Camera.main.transform.position.ToString() : "NULL")}");
        }

        // GARANTIA DE POSIÇÃO NO CLIENT
        // Às vezes o NetworkTransform demora para sincronizar a posição inicial dada pelo Host.
        // Se eu sou Client e ainda estou no 0,0,0, tento assumir minha posição correta localmente se passar muito tempo?
        // Melhor não forçar posição localmente para não desincronizar, mas vamos garantir a câmera.
        
        if (IsOwner && !IsServer)
        {
             // Garante que a câmera não perdeu a posição (hack de segurança)
             if (Camera.main != null && Vector3.Distance(Camera.main.transform.position, new Vector3(0, 15, 10)) > 1f)
             {
                 SetupCameraClient();
             }
        }
    }
}
*/
using UnityEngine;

public class MultiplayerSetup : MonoBehaviour
{
    // Script desativado para migração Fusion
}

