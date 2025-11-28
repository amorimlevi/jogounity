using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems; // Necessário para detectar mouse
using TMPro; 

public class CardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Card cardData;
    
    [Header("UI Elements")]
    public TMP_Text nameText;
    public TMP_Text descriptionText;
    public TMP_Text statsText; 
    public Image artworkImage;
    public Image backgroundImage; // Fundo da carta para colorir

    private Button button;
    private Vector3 originalScale;

    void Start()
    {
        // Configura Canvas e Raycaster inicialmente para evitar adição em tempo de execução (o que quebra o Raycast)
        if (_canvas == null) _canvas = gameObject.GetComponent<Canvas>();
        if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
        
        if (gameObject.GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();

        _canvas.overrideSorting = false; // Começa desligado para respeitar o layout

        // --- AUTO REPARO VISUAL ---
        // 1. Garante que a imagem base seja Branca (para não tingir o template de preto)
        Image baseImage = GetComponent<Image>();
        if (baseImage != null)
        {
            baseImage.color = Color.white;
            
            if (baseImage.sprite == null) 
            {
                Debug.LogError($"[ERRO CRÍTICO] A carta {name} não tem SPRITE atribuído no componente Image!");
                // Tenta recuperar se possível (apenas para teste, substitua pelo nome exato do seu arquivo se souber)
                // baseImage.sprite = Resources.Load<Sprite>("NomeDaSuaImagem"); 
            }
            else
            {
                Debug.Log($"[CardUI] Carta {name} iniciada. Sprite: {baseImage.sprite.name}. Cor: {baseImage.color}");
            }
        }

        // 2. Garante que o botão não pinte a carta
        button = GetComponent<Button>();
        if (button != null)
        {
            button.transition = Selectable.Transition.None; // Desliga a tintura do botão
            button.onClick.RemoveAllListeners(); 
            button.onClick.AddListener(OnCardClicked);
        }
        // ---------------------------
        
        // Se não tiver background atribuído, NÃO tenta pegar o do próprio objeto (para evitar pintar a moldura)
        if (backgroundImage == null)
        {
            // Tenta achar filho
            Transform bg = transform.Find("Background");
            if (bg != null) backgroundImage = bg.GetComponent<Image>();
        }

        originalScale = transform.localScale;
        UpdateVisuals();
    }

    public void Setup(Card card)
    {
        cardData = card;
        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (cardData == null) return;

        // Configura cor do texto baseado no tipo
        Color textColor = Color.black; // Permanente (Preto)
        
        if (cardData.cardType == Card.CardType.Temporary)
        {
             textColor = Color.blue; // Temporária (Azul)
        }

        if (nameText != null) 
        {
            nameText.text = cardData.cardName;
        }

        if (descriptionText != null) 
        {
            descriptionText.text = cardData.description;
        }
        
        if (artworkImage != null)
        {
            if (cardData.artwork != null)
            {
                artworkImage.sprite = cardData.artwork;
                artworkImage.color = Color.white;
                artworkImage.gameObject.SetActive(true);
            }
            else
            {
                // Se não tem arte, esconde a imagem da arte para não ficar um quadrado branco
                artworkImage.gameObject.SetActive(false); 
            }
        }
        
        UpdateStatsText();
        UpdateCardColor();
    }

    void UpdateStatsText()
    {
        if (statsText == null) return;

        string stats = "";
        
        // Custo de Energia
        stats += $"<color=#FFFF00><b>CUSTO: {cardData.energyCost}</b></color>\n\n";

        // [REMOVIDO A PEDIDO]: Não mostrar mais "[1 ROUND]" pois o prefab já é visualmente diferente
        /*
        if (cardData.cardType == Card.CardType.Temporary)
        {
             stats += "<color=blue><b>[1 ROUND]</b></color>\n";
        }
        */

        // Removidos emojis que causam bug (quadrados) no TextMeshPro padrão
        // Usando formatação de texto simples e cores claras
        
        if (cardData.damageBonus > 0) stats += $"<color=#FF8888>ATK +{cardData.damageBonus}</color>\n";
        if (cardData.healthBonus > 0) stats += $"<color=#88FF88>HP +{cardData.healthBonus}</color>\n";
        if (cardData.defenseBonus > 0) stats += $"<color=#8888FF>DEF +{cardData.defenseBonus}</color>\n";
        
        // Especiais
        if (cardData.lifeSteal > 0) stats += $"<color=#FF88FF>Vamp +{cardData.lifeSteal}%</color>\n";
        if (cardData.thorns > 0) stats += $"<color=#FFAA55>Espinho +{cardData.thorns}%</color>\n";
        if (cardData.dodgeChance > 0) stats += $"<color=#88FFFF>Esqv +{cardData.dodgeChance}%</color>\n";
        if (cardData.attackSpeedBonus > 0) stats += $"<color=#FFFF88>Vel +{cardData.attackSpeedBonus}%</color>\n";
        
        // Crítico
        if (cardData.criticalChance > 0) stats += $"Crit {cardData.criticalChance}%\n";
        if (cardData.firstAttackGuaranteedCritical) stats += $"1º Hit Crítico!\n";

        statsText.text = stats;
    }

    void UpdateCardColor()
    {
        // Agora que usamos Prefabs diferentes para Temp/Perm, 
        // essa função serve apenas para colorir o fundo baseado nos stats (se desejar)
        // Se o prefab já tiver a cor certa, podemos até desativar isso.
        
        /* CÓDIGO ANTIGO DE PINTURA DESATIVADO PARA RESPEITAR O PREFAB
        if (backgroundImage != null)
        {
             // ... lógica antiga ...
        }
        */
    }

    // --- INTERAÇÃO DO MOUSE (HOVER) ---

    private Canvas _canvas;

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Aumenta a carta quando passa o mouse
        transform.localScale = originalScale * 1.2f; 

        // Ativa o override para "pular para frente"
        if (_canvas != null)
        {
            _canvas.overrideSorting = true;
            _canvas.sortingOrder = 10; 
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Volta ao tamanho normal
        transform.localScale = originalScale;

        // Desativa o override para voltar ao normal no layout
        if (_canvas != null)
        {
            _canvas.overrideSorting = false;
            _canvas.sortingOrder = 0;
        }
    }

    void OnCardClicked()
    {
        if (HandManager.Instance.TryPlayCard(cardData))
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX("CardSelect");
            Destroy(gameObject);
        }
        else
        {
            // Feedback visual de erro (opcional: tremer a carta)
            Debug.Log("Clique falhou: Energia insuficiente.");
        }
    }
}
