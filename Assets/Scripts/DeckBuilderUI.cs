using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class DeckBuilderUI : MonoBehaviour
{
    public static DeckBuilderUI Instance;

    [Header("Panels")]
    public GameObject deckBuilderPanel;
    
    [Header("Collection")]
    public Transform collectionContainer;
    public GameObject cardSlotPrefab;
    
    [Header("Current Deck")]
    public Transform deckContainer;
    public TMP_Text deckCountText;
    
    [Header("Settings")]
    public int minDeckSize = 5;
    public int maxDeckSize = 10;
    
    [Header("Buttons")]
    public Button openDeckBuilderButton;
    public Button saveButton;
    public Button closeButton;
    public Button clearDeckButton;
    
    [Header("Feedback")]
    public TMP_Text feedbackText;
    
    [Header("Card Database")]
    public List<Card> allCards = new List<Card>();
    
    private List<string> tempDeck = new List<string>();
    private Dictionary<string, CardSlotUI> collectionSlots = new Dictionary<string, CardSlotUI>();
    private Dictionary<string, CardSlotUI> deckSlots = new Dictionary<string, CardSlotUI>();

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        TryAutoFindReferences();
        
        // Carrega automaticamente todas as cartas da pasta Assets/Cards
        if (allCards.Count == 0)
        {
            LoadAllCardsFromProject();
        }
        
        if (openDeckBuilderButton != null) openDeckBuilderButton.onClick.AddListener(Open);
        if (saveButton != null) saveButton.onClick.AddListener(SaveDeck);
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (clearDeckButton != null) clearDeckButton.onClick.AddListener(ClearDeck);
        
        if (deckBuilderPanel != null) deckBuilderPanel.SetActive(false);
    }
    
    void TryAutoFindReferences()
    {
        if (openDeckBuilderButton == null)
        {
            var allButtons = FindObjectsByType<Button>(FindObjectsSortMode.None);
            foreach (var btn in allButtons)
            {
                string name = btn.name.ToLower();
                if (name.Contains("deck") && !name.Contains("clear"))
                {
                    openDeckBuilderButton = btn;
                    Debug.Log($"[DeckBuilder] Botão 'Deck' encontrado: {btn.name}");
                    break;
                }
            }
        }
        
        if (deckBuilderPanel == null)
        {
            var panels = Resources.FindObjectsOfTypeAll<RectTransform>();
            foreach (var panel in panels)
            {
                if (panel.name.ToLower().Contains("deckbuilderpanel"))
                {
                    deckBuilderPanel = panel.gameObject;
                    Debug.Log($"[DeckBuilder] DeckBuilderPanel encontrado: {panel.name}");
                    break;
                }
            }
        }
        
        // Busca containers se não estiverem definidos
        if (collectionContainer == null && deckBuilderPanel != null)
        {
            var contents = deckBuilderPanel.GetComponentsInChildren<Transform>(true);
            foreach (var t in contents)
            {
                if (t.name == "Content" && t.parent != null && t.parent.name.Contains("Collection"))
                {
                    collectionContainer = t;
                    Debug.Log($"[DeckBuilder] CollectionContainer encontrado");
                    break;
                }
            }
        }
        
        if (deckContainer == null && deckBuilderPanel != null)
        {
            var contents = deckBuilderPanel.GetComponentsInChildren<Transform>(true);
            foreach (var t in contents)
            {
                if (t.name == "Content" && t.parent != null && t.parent.name.Contains("Deck"))
                {
                    deckContainer = t;
                    Debug.Log($"[DeckBuilder] DeckContainer encontrado");
                    break;
                }
            }
        }
    }

    public void Open()
    {
        if (deckBuilderPanel != null) deckBuilderPanel.SetActive(true);
        
        // Garante que as cartas estejam carregadas
        if (allCards.Count == 0)
        {
            LoadAllCardsFromProject();
        }
        
        // Garante que temos o prefab de slot
        if (cardSlotPrefab == null)
        {
            CreateCardSlotPrefab();
        }
        
        Debug.Log($"[DeckBuilder] Abrindo com {allCards.Count} cartas disponíveis");
        
        LoadFromPlayFab();
        PopulateCollection();
        PopulateDeck();
        UpdateDeckCount();
    }
    
    void CreateCardSlotPrefab()
    {
        GameObject slot = new GameObject("RuntimeCardSlot");
        slot.transform.SetParent(transform, false);
        
        RectTransform rect = slot.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(120, 160);
        
        Image bg = slot.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.25f, 0.35f, 1f);
        
        Button btn = slot.AddComponent<Button>();
        
        CardSlotUI slotUI = slot.AddComponent<CardSlotUI>();
        slotUI.backgroundImage = bg;
        slotUI.button = btn;
        
        // Card Image
        GameObject cardImgGO = new GameObject("CardImage");
        cardImgGO.transform.SetParent(slot.transform, false);
        RectTransform cardImgRect = cardImgGO.AddComponent<RectTransform>();
        cardImgRect.anchorMin = new Vector2(0.1f, 0.35f);
        cardImgRect.anchorMax = new Vector2(0.9f, 0.85f);
        cardImgRect.offsetMin = Vector2.zero;
        cardImgRect.offsetMax = Vector2.zero;
        Image cardImg = cardImgGO.AddComponent<Image>();
        cardImg.color = Color.gray;
        slotUI.cardImage = cardImg;
        
        // Card Name
        GameObject nameGO = new GameObject("CardName");
        nameGO.transform.SetParent(slot.transform, false);
        RectTransform nameRect = nameGO.AddComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0, 0.15f);
        nameRect.anchorMax = new Vector2(1, 0.35f);
        nameRect.offsetMin = new Vector2(5, 0);
        nameRect.offsetMax = new Vector2(-5, 0);
        TMPro.TMP_Text nameText = nameGO.AddComponent<TMPro.TextMeshProUGUI>();
        nameText.fontSize = 12;
        nameText.color = Color.white;
        nameText.alignment = TMPro.TextAlignmentOptions.Center;
        slotUI.cardNameText = nameText;
        
        // Cost
        GameObject costGO = new GameObject("Cost");
        costGO.transform.SetParent(slot.transform, false);
        RectTransform costRect = costGO.AddComponent<RectTransform>();
        costRect.anchorMin = new Vector2(0, 0.85f);
        costRect.anchorMax = new Vector2(0.3f, 1);
        costRect.offsetMin = Vector2.zero;
        costRect.offsetMax = Vector2.zero;
        Image costBg = costGO.AddComponent<Image>();
        costBg.color = new Color(0.2f, 0.4f, 0.8f, 1f);
        TMPro.TMP_Text costText = new GameObject("CostText").AddComponent<TMPro.TextMeshProUGUI>();
        costText.transform.SetParent(costGO.transform, false);
        costText.GetComponent<RectTransform>().anchorMin = Vector2.zero;
        costText.GetComponent<RectTransform>().anchorMax = Vector2.one;
        costText.GetComponent<RectTransform>().offsetMin = Vector2.zero;
        costText.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        costText.fontSize = 16;
        costText.color = Color.white;
        costText.alignment = TMPro.TextAlignmentOptions.Center;
        slotUI.cardCostText = costText;
        
        slot.SetActive(false);
        cardSlotPrefab = slot;
        
        Debug.Log("[DeckBuilder] CardSlotPrefab criado em runtime");
    }

    public void Close()
    {
        if (deckBuilderPanel != null) deckBuilderPanel.SetActive(false);
    }

    void LoadFromPlayFab()
    {
        if (PlayFabManager.Instance != null && PlayFabManager.Instance.Data != null)
        {
            tempDeck = new List<string>(PlayFabManager.Instance.Data.currentDeck);
        }
        else
        {
            tempDeck = new List<string>();
        }
    }

    void PopulateCollection()
    {
        if (collectionContainer == null)
        {
            Debug.LogError("[DeckBuilder] CollectionContainer é null!");
            return;
        }
        
        if (cardSlotPrefab == null)
        {
            Debug.LogError("[DeckBuilder] CardSlotPrefab é null!");
            return;
        }
        
        foreach (Transform child in collectionContainer)
        {
            Destroy(child.gameObject);
        }
        collectionSlots.Clear();

        List<string> ownedCards = new List<string>();
        if (PlayFabManager.Instance != null && PlayFabManager.Instance.Data != null)
        {
            ownedCards = PlayFabManager.Instance.Data.ownedCards;
        }
        else
        {
            // Se não tem PlayFab, mostra todas como owned para teste
            foreach (var c in allCards)
            {
                if (c != null) ownedCards.Add(c.name);
            }
        }

        Debug.Log($"[DeckBuilder] Populando coleção: {allCards.Count} cartas, {ownedCards.Count} possuídas");

        foreach (Card card in allCards)
        {
            if (card == null) continue;
            
            bool owned = ownedCards.Contains(card.name);
            
            GameObject slotGO = Instantiate(cardSlotPrefab, collectionContainer);
            slotGO.SetActive(true);
            CardSlotUI slot = slotGO.GetComponent<CardSlotUI>();
            
            if (slot != null)
            {
                slot.Setup(card, owned, false);
                slot.OnClick = () => AddCardToDeck(card.name);
                collectionSlots[card.name] = slot;
            }
        }
    }

    void PopulateDeck()
    {
        foreach (Transform child in deckContainer)
        {
            Destroy(child.gameObject);
        }
        deckSlots.Clear();

        foreach (string cardName in tempDeck)
        {
            Card card = allCards.Find(c => c != null && c.name == cardName);
            if (card == null) continue;
            
            GameObject slotGO = Instantiate(cardSlotPrefab, deckContainer);
            CardSlotUI slot = slotGO.GetComponent<CardSlotUI>();
            
            if (slot != null)
            {
                slot.Setup(card, true, true);
                slot.OnClick = () => RemoveCardFromDeck(cardName);
                deckSlots[cardName] = slot;
            }
        }
    }

    public void AddCardToDeck(string cardName)
    {
        if (tempDeck.Count >= maxDeckSize)
        {
            ShowFeedback($"Deck cheio! Máximo: {maxDeckSize} cartas");
            return;
        }

        List<string> ownedCards = PlayFabManager.Instance?.Data?.ownedCards ?? new List<string>();
        if (!ownedCards.Contains(cardName))
        {
            ShowFeedback("Você não possui esta carta!");
            return;
        }

        tempDeck.Add(cardName);
        
        Card card = allCards.Find(c => c != null && c.name == cardName);
        if (card != null && cardSlotPrefab != null)
        {
            GameObject slotGO = Instantiate(cardSlotPrefab, deckContainer);
            CardSlotUI slot = slotGO.GetComponent<CardSlotUI>();
            
            if (slot != null)
            {
                slot.Setup(card, true, true);
                slot.OnClick = () => RemoveCardFromDeck(cardName);
            }
        }
        
        UpdateDeckCount();
        ShowFeedback($"'{cardName}' adicionada ao deck!");
        
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("CardEquip");
    }

    public void RemoveCardFromDeck(string cardName)
    {
        int index = tempDeck.IndexOf(cardName);
        if (index >= 0)
        {
            tempDeck.RemoveAt(index);
            
            if (deckContainer.childCount > index)
            {
                Destroy(deckContainer.GetChild(index).gameObject);
            }
            
            UpdateDeckCount();
            ShowFeedback($"'{cardName}' removida do deck!");
            
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("CardDraw");
        }
    }

    public void ClearDeck()
    {
        tempDeck.Clear();
        
        foreach (Transform child in deckContainer)
        {
            Destroy(child.gameObject);
        }
        deckSlots.Clear();
        
        UpdateDeckCount();
        ShowFeedback("Deck limpo!");
    }

    void UpdateDeckCount()
    {
        if (deckCountText != null)
        {
            deckCountText.text = $"{tempDeck.Count} / {maxDeckSize}";
            
            if (tempDeck.Count < minDeckSize)
                deckCountText.color = Color.red;
            else if (tempDeck.Count >= maxDeckSize)
                deckCountText.color = Color.yellow;
            else
                deckCountText.color = Color.green;
        }
    }

    public void SaveDeck()
    {
        if (tempDeck.Count < minDeckSize)
        {
            ShowFeedback($"Deck precisa de pelo menos {minDeckSize} cartas!");
            return;
        }

        if (PlayFabManager.Instance != null)
        {
            PlayFabManager.Instance.SetDeck(tempDeck);
            PlayFabManager.Instance.SavePlayerData(() =>
            {
                ShowFeedback("Deck salvo com sucesso!");
                SyncWithHandManager();
            });
        }
        else
        {
            ShowFeedback("Erro: PlayFab não conectado!");
        }
    }

    void SyncWithHandManager()
    {
        if (HandManager.Instance != null)
        {
            HandManager.Instance.deck.Clear();
            
            foreach (string cardName in tempDeck)
            {
                Card card = allCards.Find(c => c != null && c.name == cardName);
                if (card != null)
                {
                    HandManager.Instance.deck.Add(card);
                }
            }
            
            Debug.Log($"[DeckBuilder] HandManager sincronizado com {HandManager.Instance.deck.Count} cartas");
        }
    }

    void ShowFeedback(string message)
    {
        if (feedbackText != null)
        {
            feedbackText.text = message;
            CancelInvoke(nameof(ClearFeedback));
            Invoke(nameof(ClearFeedback), 2f);
        }
        Debug.Log($"[DeckBuilder] {message}");
    }

    void ClearFeedback()
    {
        if (feedbackText != null)
        {
            feedbackText.text = "";
        }
    }

    public void LoadAllCardsFromResources()
    {
        Card[] cards = Resources.LoadAll<Card>("Cards");
        allCards = new List<Card>(cards);
        Debug.Log($"[DeckBuilder] {allCards.Count} cartas carregadas de Resources/Cards");
    }
    
    public void LoadAllCardsFromProject()
    {
        #if UNITY_EDITOR
        // No Editor, carrega todas as cartas do projeto
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:Card");
        allCards.Clear();
        
        foreach (string guid in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            Card card = UnityEditor.AssetDatabase.LoadAssetAtPath<Card>(path);
            if (card != null)
            {
                allCards.Add(card);
            }
        }
        Debug.Log($"[DeckBuilder] {allCards.Count} cartas carregadas do projeto");
        #else
        // Em build, usa Resources
        LoadAllCardsFromResources();
        #endif
    }
}
