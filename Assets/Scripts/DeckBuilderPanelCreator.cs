using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteInEditMode]
public class DeckBuilderPanelCreator : MonoBehaviour
{
    [Header("Criar Painel de Deck Builder")]
    public bool createPanel = false;
    
    void Update()
    {
        if (createPanel)
        {
            createPanel = false;
            CreateDeckBuilderPanel();
        }
    }
    
    [ContextMenu("Criar Painel de Deck Builder")]
    public void CreateDeckBuilderPanel()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindFirstObjectByType<Canvas>();
        }
        
        if (canvas == null)
        {
            Debug.LogError("Nenhum Canvas encontrado!");
            return;
        }
        
        GameObject panelGO = new GameObject("DeckBuilderPanel");
        panelGO.transform.SetParent(canvas.transform, false);
        
        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        
        Image bgImage = panelGO.AddComponent<Image>();
        bgImage.color = new Color(0, 0, 0, 0.95f);
        
        DeckBuilderUI deckUI = panelGO.AddComponent<DeckBuilderUI>();
        deckUI.deckBuilderPanel = panelGO;
        
        GameObject contentGO = new GameObject("Content");
        contentGO.transform.SetParent(panelGO.transform, false);
        RectTransform contentRect = contentGO.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.02f, 0.02f);
        contentRect.anchorMax = new Vector2(0.98f, 0.98f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        
        // Header
        GameObject headerGO = CreateHeader(contentGO.transform);
        TMP_Text titleText = headerGO.GetComponentInChildren<TMP_Text>();
        
        // Left Panel - Collection
        GameObject leftPanel = CreatePanel(contentGO.transform, "CollectionPanel", 
            new Vector2(0, 0.1f), new Vector2(0.48f, 0.85f));
        
        TMP_Text collectionTitle = CreateText(leftPanel.transform, "Title", "COLEÇÃO", 28, Color.white, 40);
        RectTransform collTitleRect = collectionTitle.GetComponent<RectTransform>();
        collTitleRect.anchorMin = new Vector2(0, 1);
        collTitleRect.anchorMax = new Vector2(1, 1);
        collTitleRect.pivot = new Vector2(0.5f, 1);
        collTitleRect.anchoredPosition = new Vector2(0, -5);
        
        GameObject collectionScroll = CreateScrollArea(leftPanel.transform, "CollectionScroll",
            new Vector2(0, 0), new Vector2(1, 0.9f));
        deckUI.collectionContainer = collectionScroll.transform.Find("Viewport/Content");
        
        // Right Panel - Current Deck
        GameObject rightPanel = CreatePanel(contentGO.transform, "DeckPanel",
            new Vector2(0.52f, 0.1f), new Vector2(1, 0.85f));
        
        GameObject deckHeader = new GameObject("DeckHeader");
        deckHeader.transform.SetParent(rightPanel.transform, false);
        RectTransform deckHeaderRect = deckHeader.AddComponent<RectTransform>();
        deckHeaderRect.anchorMin = new Vector2(0, 1);
        deckHeaderRect.anchorMax = new Vector2(1, 1);
        deckHeaderRect.pivot = new Vector2(0.5f, 1);
        deckHeaderRect.sizeDelta = new Vector2(0, 40);
        deckHeaderRect.anchoredPosition = new Vector2(0, -5);
        
        HorizontalLayoutGroup deckHeaderLayout = deckHeader.AddComponent<HorizontalLayoutGroup>();
        deckHeaderLayout.childAlignment = TextAnchor.MiddleCenter;
        deckHeaderLayout.spacing = 20;
        deckHeaderLayout.childControlWidth = true;
        deckHeaderLayout.childControlHeight = true;
        
        TMP_Text deckTitle = CreateText(deckHeader.transform, "Title", "MEU DECK", 28, Color.cyan, 40);
        deckUI.deckCountText = CreateText(deckHeader.transform, "Count", "0 / 10", 24, Color.green, 40);
        
        GameObject deckScroll = CreateScrollArea(rightPanel.transform, "DeckScroll",
            new Vector2(0, 0), new Vector2(1, 0.85f));
        deckUI.deckContainer = deckScroll.transform.Find("Viewport/Content");
        
        // Buttons Row
        GameObject buttonsRow = new GameObject("ButtonsRow");
        buttonsRow.transform.SetParent(contentGO.transform, false);
        RectTransform buttonsRect = buttonsRow.AddComponent<RectTransform>();
        buttonsRect.anchorMin = new Vector2(0, 0);
        buttonsRect.anchorMax = new Vector2(1, 0.08f);
        buttonsRect.offsetMin = Vector2.zero;
        buttonsRect.offsetMax = Vector2.zero;
        
        HorizontalLayoutGroup buttonsLayout = buttonsRow.AddComponent<HorizontalLayoutGroup>();
        buttonsLayout.spacing = 30;
        buttonsLayout.childAlignment = TextAnchor.MiddleCenter;
        buttonsLayout.childControlWidth = false;
        buttonsLayout.childControlHeight = true;
        buttonsLayout.childForceExpandWidth = false;
        
        GameObject clearBtn = CreateButton(buttonsRow.transform, "ClearButton", "LIMPAR DECK", 
            new Vector2(180, 50), new Color(0.6f, 0.3f, 0.1f));
        deckUI.clearDeckButton = clearBtn.GetComponent<Button>();
        
        GameObject saveBtn = CreateButton(buttonsRow.transform, "SaveButton", "SALVAR", 
            new Vector2(200, 50), new Color(0.2f, 0.6f, 0.2f));
        deckUI.saveButton = saveBtn.GetComponent<Button>();
        
        GameObject closeBtn = CreateButton(buttonsRow.transform, "CloseButton", "FECHAR", 
            new Vector2(150, 50), new Color(0.6f, 0.2f, 0.2f));
        deckUI.closeButton = closeBtn.GetComponent<Button>();
        
        // Feedback Text
        deckUI.feedbackText = CreateText(contentGO.transform, "Feedback", "", 20, Color.yellow, 30);
        RectTransform feedbackRect = deckUI.feedbackText.GetComponent<RectTransform>();
        feedbackRect.anchorMin = new Vector2(0.3f, 0.85f);
        feedbackRect.anchorMax = new Vector2(0.7f, 0.9f);
        feedbackRect.offsetMin = Vector2.zero;
        feedbackRect.offsetMax = Vector2.zero;
        
        // Create Card Slot Prefab
        GameObject cardSlotPrefab = CreateCardSlotPrefab(panelGO.transform);
        deckUI.cardSlotPrefab = cardSlotPrefab;
        cardSlotPrefab.SetActive(false);
        
        panelGO.SetActive(false);
        
        Debug.Log("Painel de Deck Builder criado com sucesso!");
        Debug.Log("IMPORTANTE: Arraste as cartas ScriptableObject para a lista 'allCards' no DeckBuilderUI!");
    }
    
    GameObject CreateHeader(Transform parent)
    {
        GameObject header = new GameObject("Header");
        header.transform.SetParent(parent, false);
        
        RectTransform rect = header.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0, 0.9f);
        rect.anchorMax = new Vector2(1, 1);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        
        Image bg = header.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.15f, 0.2f, 1f);
        
        TMP_Text title = CreateText(header.transform, "Title", "DECK BUILDER", 36, Color.white, 50);
        RectTransform titleRect = title.GetComponent<RectTransform>();
        titleRect.anchorMin = Vector2.zero;
        titleRect.anchorMax = Vector2.one;
        titleRect.offsetMin = Vector2.zero;
        titleRect.offsetMax = Vector2.zero;
        
        return header;
    }
    
    GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        
        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.12f, 0.12f, 0.18f, 1f);
        
        return panel;
    }
    
    GameObject CreateScrollArea(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject scrollGO = new GameObject(name);
        scrollGO.transform.SetParent(parent, false);
        
        RectTransform scrollRect = scrollGO.AddComponent<RectTransform>();
        scrollRect.anchorMin = anchorMin;
        scrollRect.anchorMax = anchorMax;
        scrollRect.offsetMin = new Vector2(10, 10);
        scrollRect.offsetMax = new Vector2(-10, -50);
        
        Image scrollBg = scrollGO.AddComponent<Image>();
        scrollBg.color = new Color(0.08f, 0.08f, 0.12f, 1f);
        
        ScrollRect scroll = scrollGO.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        
        GameObject viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollGO.transform, false);
        
        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        
        Image viewportMask = viewport.AddComponent<Image>();
        viewportMask.color = Color.white;
        Mask mask = viewport.AddComponent<Mask>();
        mask.showMaskGraphic = false;
        
        GameObject content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        
        RectTransform contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0, 1);
        contentRect.anchorMax = new Vector2(1, 1);
        contentRect.pivot = new Vector2(0.5f, 1);
        contentRect.sizeDelta = new Vector2(0, 0);
        
        GridLayoutGroup grid = content.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(120, 160);
        grid.spacing = new Vector2(10, 10);
        grid.padding = new RectOffset(10, 10, 10, 10);
        grid.constraint = GridLayoutGroup.Constraint.Flexible;
        grid.childAlignment = TextAnchor.UpperLeft;
        
        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        
        scroll.viewport = viewportRect;
        scroll.content = contentRect;
        
        return scrollGO;
    }
    
    GameObject CreateCardSlotPrefab(Transform parent)
    {
        GameObject slot = new GameObject("CardSlotPrefab");
        slot.transform.SetParent(parent, false);
        
        RectTransform rect = slot.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(120, 160);
        
        Image bg = slot.AddComponent<Image>();
        bg.color = new Color(0.2f, 0.25f, 0.35f, 1f);
        
        Button btn = slot.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(0.3f, 0.4f, 0.5f);
        colors.pressedColor = new Color(0.15f, 0.2f, 0.25f);
        btn.colors = colors;
        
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
        TMP_Text nameText = CreateText(slot.transform, "CardName", "Nome", 12, Color.white, 20);
        RectTransform nameRect = nameText.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0, 0.15f);
        nameRect.anchorMax = new Vector2(1, 0.35f);
        nameRect.offsetMin = new Vector2(5, 0);
        nameRect.offsetMax = new Vector2(-5, 0);
        slotUI.cardNameText = nameText;
        
        // Energy Cost
        GameObject costBg = new GameObject("CostBg");
        costBg.transform.SetParent(slot.transform, false);
        
        RectTransform costBgRect = costBg.AddComponent<RectTransform>();
        costBgRect.anchorMin = new Vector2(0, 0.85f);
        costBgRect.anchorMax = new Vector2(0.3f, 1);
        costBgRect.offsetMin = Vector2.zero;
        costBgRect.offsetMax = Vector2.zero;
        
        Image costBgImg = costBg.AddComponent<Image>();
        costBgImg.color = new Color(0.2f, 0.4f, 0.8f, 1f);
        
        TMP_Text costText = CreateText(costBg.transform, "Cost", "1", 16, Color.white, 20);
        RectTransform costRect = costText.GetComponent<RectTransform>();
        costRect.anchorMin = Vector2.zero;
        costRect.anchorMax = Vector2.one;
        costRect.offsetMin = Vector2.zero;
        costRect.offsetMax = Vector2.zero;
        slotUI.cardCostText = costText;
        
        // Stats Text
        TMP_Text statsText = CreateText(slot.transform, "Stats", "", 9, Color.gray, 30);
        RectTransform statsRect = statsText.GetComponent<RectTransform>();
        statsRect.anchorMin = new Vector2(0, 0);
        statsRect.anchorMax = new Vector2(1, 0.15f);
        statsRect.offsetMin = new Vector2(3, 2);
        statsRect.offsetMax = new Vector2(-3, 0);
        statsText.alignment = TextAlignmentOptions.BottomLeft;
        slotUI.cardStatsText = statsText;
        
        // Locked Overlay
        GameObject lockedGO = new GameObject("LockedOverlay");
        lockedGO.transform.SetParent(slot.transform, false);
        
        RectTransform lockedRect = lockedGO.AddComponent<RectTransform>();
        lockedRect.anchorMin = Vector2.zero;
        lockedRect.anchorMax = Vector2.one;
        lockedRect.offsetMin = Vector2.zero;
        lockedRect.offsetMax = Vector2.zero;
        
        Image lockedImg = lockedGO.AddComponent<Image>();
        lockedImg.color = new Color(0, 0, 0, 0.7f);
        
        TMP_Text lockedText = CreateText(lockedGO.transform, "LockedText", "🔒", 32, Color.gray, 50);
        RectTransform lockedTextRect = lockedText.GetComponent<RectTransform>();
        lockedTextRect.anchorMin = Vector2.zero;
        lockedTextRect.anchorMax = Vector2.one;
        lockedTextRect.offsetMin = Vector2.zero;
        lockedTextRect.offsetMax = Vector2.zero;
        
        slotUI.lockedOverlay = lockedGO;
        lockedGO.SetActive(false);
        
        return slot;
    }
    
    TMP_Text CreateText(Transform parent, string name, string content, float fontSize, Color color, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, height);
        
        TMP_Text text = go.AddComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        
        return text;
    }
    
    GameObject CreateButton(Transform parent, string name, string text, Vector2 size, Color color)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);
        
        RectTransform rect = btnGO.AddComponent<RectTransform>();
        rect.sizeDelta = size;
        
        Image img = btnGO.AddComponent<Image>();
        img.color = color;
        
        Button btn = btnGO.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = color * 1.2f;
        colors.pressedColor = color * 0.8f;
        btn.colors = colors;
        
        LayoutElement layout = btnGO.AddComponent<LayoutElement>();
        layout.minWidth = size.x;
        layout.preferredWidth = size.x;
        
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        TMP_Text btnText = textGO.AddComponent<TextMeshProUGUI>();
        btnText.text = text;
        btnText.fontSize = 18;
        btnText.color = Color.white;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.fontStyle = FontStyles.Bold;
        
        return btnGO;
    }
}
