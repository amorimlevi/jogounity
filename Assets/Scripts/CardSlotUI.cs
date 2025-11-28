using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class CardSlotUI : MonoBehaviour
{
    [Header("References")]
    public Image cardImage;
    public Image backgroundImage;
    public TMP_Text cardNameText;
    public TMP_Text cardCostText;
    public TMP_Text cardStatsText;
    public GameObject lockedOverlay;
    public Button button;

    [Header("Colors")]
    public Color ownedColor = new Color(0.2f, 0.3f, 0.4f, 1f);
    public Color lockedColor = new Color(0.1f, 0.1f, 0.1f, 0.8f);
    public Color inDeckColor = new Color(0.2f, 0.4f, 0.2f, 1f);

    public Action OnClick;
    
    private Card currentCard;
    private bool isOwned;
    private bool isInDeck;

    void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(HandleClick);
        }
    }

    public void Setup(Card card, bool owned, bool inDeck)
    {
        currentCard = card;
        isOwned = owned;
        isInDeck = inDeck;
        
        if (card == null) return;

        if (cardNameText != null)
            cardNameText.text = card.cardName;
        
        if (cardCostText != null)
            cardCostText.text = card.energyCost.ToString();
        
        if (cardImage != null && card.artwork != null)
            cardImage.sprite = card.artwork;

        if (cardStatsText != null)
        {
            string stats = "";
            if (card.healthBonus != 0) stats += $"+{card.healthBonus} HP\n";
            if (card.damageBonus != 0) stats += $"+{card.damageBonus} DMG\n";
            if (card.defenseBonus != 0) stats += $"+{card.defenseBonus} DEF\n";
            if (card.lifeSteal > 0) stats += $"{card.lifeSteal}% Roubo\n";
            if (card.criticalChance > 0) stats += $"{card.criticalChance}% Crit\n";
            cardStatsText.text = stats.TrimEnd('\n');
        }

        UpdateVisuals();
    }

    void UpdateVisuals()
    {
        if (backgroundImage != null)
        {
            if (!isOwned)
                backgroundImage.color = lockedColor;
            else if (isInDeck)
                backgroundImage.color = inDeckColor;
            else
                backgroundImage.color = ownedColor;
        }

        if (lockedOverlay != null)
            lockedOverlay.SetActive(!isOwned);
        
        if (button != null)
            button.interactable = isOwned;
    }

    void HandleClick()
    {
        if (!isOwned) return;
        OnClick?.Invoke();
    }

    public void SetHighlight(bool highlight)
    {
        if (backgroundImage != null)
        {
            if (highlight)
                backgroundImage.color = Color.yellow;
            else
                UpdateVisuals();
        }
    }
}
