/*
using UnityEngine;
using Unity.Netcode;

public class DebugEnemySpawner : MonoBehaviour
{
    [Header("Configuração")]
    public GameObject enemyPrefab; // Arraste o prefab do Jogador aqui (o mesmo usado no NetworkManager)
    public KeyCode spawnKey = KeyCode.P;
    public Vector3 spawnPosition = new Vector3(0, 0, 3); // Mais perto do centro para garantir visibilidade

    void Update()
    {
        // Só permite spawnar se for o Servidor (Host) e se o jogo estiver rodando
        if (Input.GetKeyDown(spawnKey))
        {
            if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsHost))
            {
                SpawnEnemy();
            }
            else
            {
                Debug.LogWarning("Você precisa ser o Host/Server para spawnar inimigos!");
            }
        }
    }

    public void SpawnEnemy()
    {
        if (enemyPrefab == null)
        {
            Debug.LogError("DebugEnemySpawner: Prefab do inimigo não definido!");
            return;
        }

        // Instancia JÁ na posição correta e rotacionado
        GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.Euler(0, 180, 0));
        
        // Configura como AI ANTES de spawnar na rede
        MultiplayerSetup mpSetup = enemy.GetComponent<MultiplayerSetup>();
        if (mpSetup != null)
        {
            mpSetup.isAI = true;
        }

        // Spawna na rede
        NetworkObject netObj = enemy.GetComponent<NetworkObject>();
        if (netObj != null)
        {
            netObj.Spawn();
            Debug.Log($"Inimigo spawnado em {enemy.transform.position}!");
        }
        else
        {
            Debug.LogError("Prefab não tem componente NetworkObject!");
        }
    }
}
*/
using UnityEngine;

public class DebugEnemySpawner : MonoBehaviour
{
    // Desativado para migração Fusion
}
