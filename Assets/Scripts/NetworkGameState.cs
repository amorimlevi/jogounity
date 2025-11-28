/*
using Unity.Netcode;
using UnityEngine;

public class NetworkGameState : NetworkBehaviour
{
    public NetworkVariable<int> currentRoundNet = new NetworkVariable<int>(1);
    public NetworkVariable<GameManager.GameState> currentStateNet = new NetworkVariable<GameManager.GameState>(GameManager.GameState.WaitingForPlayers);

    public static NetworkGameState Instance;

    void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        currentRoundNet.OnValueChanged += OnRoundChanged;
        currentStateNet.OnValueChanged += OnStateChanged;
        
        // Sincronia inicial
        if (!IsServer)
        {
            GameManager.Instance.currentRound = currentRoundNet.Value;
            // Se já estiver em preparação, força a mão
            if (currentStateNet.Value == GameManager.GameState.Preparation)
            {
                GameManager.Instance.StartPreparationPhase(); // Isso vai chamar DrawHand
            }
        }
    }

    // Chamado no Host para avançar o round
    public void NextRound()
    {
        if (IsServer)
        {
            currentRoundNet.Value++;
            currentStateNet.Value = GameManager.GameState.Preparation;
        }
    }

    // Chamado no Host para iniciar batalha
    public void SetBattleState()
    {
        if (IsServer)
        {
            currentStateNet.Value = GameManager.GameState.Battle;
        }
    }

    void OnRoundChanged(int oldVal, int newVal)
    {
        Debug.Log($"[NetworkGameState] Novo Round: {newVal}");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentRound = newVal;
        }
    }

    void OnStateChanged(GameManager.GameState oldVal, GameManager.GameState newVal)
    {
        Debug.Log($"[NetworkGameState] Novo Estado: {newVal}");
        if (GameManager.Instance != null)
        {
            if (newVal == GameManager.GameState.Preparation)
            {
                GameManager.Instance.StartPreparationPhase();
            }
            else if (newVal == GameManager.GameState.Battle)
            {
                GameManager.Instance.OnPlayButton(); // Inicia batalha localmente
            }
        }
    }
}
*/
using UnityEngine;

public class NetworkGameState : MonoBehaviour
{
    // Script desativado para migração Fusion
}

