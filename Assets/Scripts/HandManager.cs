using UnityEngine;
using System.Collections.Generic;
using TMPro; // Importante para o texto

public class HandManager : MonoBehaviour
{
    public static HandManager Instance;

    [Header("References")]
    public Transform handPanel; // Onde as cartas vão aparecer na UI
    public TMP_Text energyText; // Texto que mostra a Energia
    public GameObject cardPrefab; // O modelo visual da carta PADRÃO
    public GameObject temporaryCardPrefab; // O modelo visual da carta TEMPORÁRIA
    public HeroStats playerStats; // O herói que vai receber os buffs

    [Header("Hand Settings")]
    public int handSize = 5;
    
    [Header("Energy System")]
    public int maxEnergy = 3;
    public int currentEnergy;

    [Header("Starting Deck")]
    public List<Card> deck = new List<Card>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // Tenta encontrar o player inicialmente
        FindLocalPlayer();
        
        // Oculta o painel inicialmente
        SetHandPanelVisible(false);
        
        // Garante que a energia comece oculta até o jogo começar
        if (energyText != null) energyText.gameObject.SetActive(false);
        
        // UpdateEnergyUI(); // REMOVIDO: Não atualiza visual no Start para não ativar o objeto antes da hora
    }

    public void UpdateEnergyUI()
    {
        if (energyText != null)
        {
            // Garante que o objeto esteja ativo para ser visível
            if (!energyText.gameObject.activeSelf) 
            {
                energyText.gameObject.SetActive(true);
            }
            
            energyText.text = $"Energia: {currentEnergy} / {maxEnergy}";
        }
    }

    public void SetHandPanelVisible(bool visible)
    {
        if (handPanel != null)
        {
            handPanel.gameObject.SetActive(visible);
        }
    }

    public void SetLocalPlayer(HeroStats stats)
    {
        playerStats = stats;
        Debug.Log($"HandManager: Player Local definido como {stats.gameObject.name}");
    }

    private void FindLocalPlayer()
    {
        if (playerStats != null) return;

        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null) playerStats = p.GetComponent<HeroStats>();
    }

    public void DrawNewHand(int roundNumber)
    {
        // AJUSTE DE ENERGIA:
        // Base = 1. Round 1 => 1 + 1 = 2 Energia. Round 2 => 3 Energia...
        int baseEnergy = 1;
        maxEnergy = baseEnergy + roundNumber;

        // Reset Energy no começo do round de compras
        currentEnergy = maxEnergy;
        Debug.Log($"HandManager: Round {roundNumber}. Energia Definida para {currentEnergy}/{maxEnergy}");
        UpdateEnergyUI();

        // Garante que tentamos achar o player
        if (playerStats == null) FindLocalPlayer();

        // Mostra o painel
        SetHandPanelVisible(true);

        // LÓGICA DE HOLD (MANTER CARTAS):
        int currentCardsInHand = handPanel.childCount;
        
        // NOVA LÓGICA DE PROGRESSÃO: A mão cresce conforme o round (1->1, 2->2, 3->3...)
        // Limita ao tamanho máximo configurado no Inspector (ex: 5)
        int targetHandSize = Mathf.Min(roundNumber, handSize);
        
        int slotsAvailable = targetHandSize - currentCardsInHand;
        
        if (slotsAvailable <= 0)
        {
             Debug.Log($"HandManager: Mão cheia (Alvo: {targetHandSize})! Nenhuma carta comprada.");
             return;
        }

        Debug.Log($"HandManager: Mão atual: {currentCardsInHand}. Comprando {slotsAvailable} para completar {targetHandSize}.");

        if (deck.Count == 0)
        {
             Debug.LogWarning("HandManager: O Deck está vazio!");
             return;
        }

        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("CardDraw");

        for (int i = 0; i < slotsAvailable; i++)
        {
            // Sorteia carta aleatória
            Card randomCard = deck[Random.Range(0, deck.Count)];
            
            // Escolhe o prefab baseado no tipo
            GameObject prefabToUse = cardPrefab;
            if (randomCard.cardType == Card.CardType.Temporary && temporaryCardPrefab != null)
            {
                prefabToUse = temporaryCardPrefab;
            }

            GameObject newCardObj = Instantiate(prefabToUse, handPanel);
            CardUI cardUI = newCardObj.GetComponent<CardUI>();
            if (cardUI != null)
            {
                cardUI.Setup(randomCard);
            }
        }
    }

    public void ClearHand()
    {
        foreach(Transform child in handPanel)
        {
            Destroy(child.gameObject);
        }
    }

    public bool TryPlayCard(Card card)
    {
        // Tenta garantir que temos o player
        if (playerStats == null) FindLocalPlayer();

        // Verificação extra de segurança
        if (GameManager.Instance != null && GameManager.Instance.State != GameManager.GameState.Preparation)
        {
            Debug.LogWarning("Tentou equipar carta fora da fase de preparação!");
            return false;
        }

        // Verifica Energia
        if (currentEnergy < card.energyCost)
        {
            Debug.Log($"HandManager: Energia insuficiente! Precisa: {card.energyCost}, Tem: {currentEnergy}");
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("Error"); // Som de erro opcional
            return false;
        }

        if (playerStats != null)
        {
            // Consome Energia
            currentEnergy -= card.energyCost;
            UpdateEnergyUI();
            Debug.Log($"HandManager: Carta jogada! Energia restante: {currentEnergy}");

            playerStats.ApplyCardStats(card);
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("CardEquip");
            
            return true;
        }
        else
        {
            Debug.LogError("HandManager: Não foi possível equipar a carta pois playerStats é NULL!");
            return false;
        }
    }
}
