using UnityEngine;
using Fusion;

public class FusionBattleStarter : NetworkBehaviour
{
    public KeyCode startKey = KeyCode.Space;
    public KeyCode spawnEnemyKey = KeyCode.E;
    public KeyCode spawnStaticEnemyKey = KeyCode.R;
    
    public NetworkPrefabRef enemyPrefab; // Arraste o Prefab Melee aqui

    void Update()
    {
        // Apenas o Host/Dono da sessão pode iniciar a batalha para todos
        if (Input.GetKeyDown(startKey))
        {
            StartAllBattles();
        }
        
        if (Input.GetKeyDown(spawnEnemyKey))
        {
            SpawnEnemy(true);
        }

        if (Input.GetKeyDown(spawnStaticEnemyKey))
        {
            SpawnEnemy(false);
        }
    }

    void SpawnEnemy(bool canMove)
    {
        if (Runner != null && Runner.IsRunning)
        {
            // Se for 'canMove' (Tecla E), é Inimigo
            // Se NÃO for 'canMove' (Tecla R), vamos usar como "Player/Aliado" para Debug
            // (Ou seja, R = Spawna aliado que ataca o Inimigo)

            // Modificamos a lógica:
            // Tecla E -> Inimigo (Time 2)
            // Tecla R -> Player (Time 1 - Aliado)

            bool isPlayerTeam = !canMove; // R spawna aliado
            
            Vector3 pos;
            Quaternion rot;

            if (isPlayerTeam)
            {
                 // R (Aliado): Spawna na base do Player 2 (para invadir/testar)
                 // Proporcional à base do Player 1, mas no lado oposto
                 pos = new Vector3(0, 0, 4.69f); 
                 rot = Quaternion.identity;
            }
            else
            {
                 // E (Inimigo): Spawna na base do Player 2 (Defendendo)
                 // Proporcional à base do Player 1
                 pos = new Vector3(0, 0, 4.69f); 
                 rot = Quaternion.Euler(0,180,0);
            }
            
            // Usamos o callback onBeforeSpawned para definir isAI = true ANTES de AutoBattlerAI.Spawned() rodar
            var obj = Runner.Spawn(enemyPrefab, pos, rot, null, (runner, o) => {
                var ai = o.GetComponent<AutoBattlerAI>();
                if (ai != null) 
                {
                    ai.isAI = true; // Ambos são bots de teste
                    ai.canMove = true; // Ambos podem mover agora (para testar combate real)
                    
                    // TRUQUE: Se spawnou com R (isPlayerTeam), forçamos a tag Player
                    // O AutoBattlerAI no Spawned() vai ver isAI=true e setar Enemy, 
                    // mas se mudarmos a tag DEPOIS, o GameManager vai pegar certo no RefreshTeams.
                    // Porém, AutoBattlerAI.Spawned() sobrescreve tags.
                    
                    // Vamos precisar de um novo booleano no AutoBattlerAI: 'forceAlly'
                    // Ou simplesmente mudamos a tag depois do spawn.
                }
            });
            
            // APÓS SPAWNAR: Ajusta Tag e Time para o Debug
            if (obj != null)
            {
                if (isPlayerTeam)
                {
                    obj.gameObject.tag = "Player";
                    var ai = obj.GetComponent<AutoBattlerAI>();
                    if (ai != null) ai.enemyTag = "Enemy";
                    Debug.Log("Spawnado ALIADO (Player Team) com tecla R");
                }
                else
                {
                    obj.gameObject.tag = "Enemy";
                    var ai = obj.GetComponent<AutoBattlerAI>();
                    if (ai != null) ai.enemyTag = "Player";
                    Debug.Log("Spawnado INIMIGO (Enemy Team) com tecla E");
                }
                
                // Força registro imediato
                if (GameManager.Instance != null) GameManager.Instance.RegisterFighter(obj.GetComponent<AutoBattlerAI>());
            }
        }
    }

    void StartAllBattles()
    {
        // Em vez de iniciar diretamente nos lutadores, usamos o GameManager
        if (GameManager.Instance != null)
        {
            Debug.Log($"[FusionBattleStarter] Solicitando início de batalha ao GameManager...");
            GameManager.Instance.OnPlayButton();
        }
        else
        {
             Debug.LogWarning("[FusionBattleStarter] GameManager não encontrado!");
        }
    }
}
