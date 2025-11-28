using UnityEngine;
using UnityEngine.UI;
using TMPro;

[ExecuteInEditMode]
public class ProfilePanelCreator : MonoBehaviour
{
    [Header("Criar Painel de Perfil")]
    public bool createPanel = false;
    
    void Update()
    {
        if (createPanel)
        {
            createPanel = false;
            CreateProfilePanel();
        }
    }
    
    [ContextMenu("Criar Painel de Perfil")]
    public void CreateProfilePanel()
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
        
        GameObject panelGO = new GameObject("ProfilePanel");
        panelGO.transform.SetParent(canvas.transform, false);
        
        RectTransform panelRect = panelGO.AddComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        
        Image bgImage = panelGO.AddComponent<Image>();
        bgImage.color = new Color(0, 0, 0, 0.9f);
        
        ProfileUI profileUI = panelGO.AddComponent<ProfileUI>();
        profileUI.profilePanel = panelGO;
        
        GameObject contentGO = new GameObject("Content");
        contentGO.transform.SetParent(panelGO.transform, false);
        RectTransform contentRect = contentGO.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.1f, 0.1f);
        contentRect.anchorMax = new Vector2(0.9f, 0.9f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;
        
        Image contentBg = contentGO.AddComponent<Image>();
        contentBg.color = new Color(0.15f, 0.15f, 0.2f, 1f);
        
        VerticalLayoutGroup layout = contentGO.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(30, 30, 30, 30);
        layout.spacing = 15;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        
        profileUI.displayNameText = CreateText(contentGO.transform, "DisplayName", "JOGADOR", 48, Color.white, 80);
        profileUI.playerIdText = CreateText(contentGO.transform, "PlayerId", "ID: --------", 18, Color.gray, 30);
        
        CreateSeparator(contentGO.transform);
        
        GameObject rankRow = CreateRow(contentGO.transform, "RankRow", 100);
        profileUI.mmrText = CreateText(rankRow.transform, "MMR", "1000", 72, Color.yellow, 100);
        profileUI.rankTierText = CreateText(rankRow.transform, "RankTier", "OURO", 36, new Color(1f, 0.75f, 0f), 50);
        
        CreateSeparator(contentGO.transform);
        
        GameObject statsRow = CreateRow(contentGO.transform, "StatsRow", 80);
        CreateStatBox(statsRow.transform, "Wins", "VITÓRIAS", "0", Color.green, out profileUI.winsText);
        CreateStatBox(statsRow.transform, "Losses", "DERROTAS", "0", Color.red, out profileUI.lossesText);
        CreateStatBox(statsRow.transform, "Winrate", "WINRATE", "0%", Color.cyan, out profileUI.winrateText);
        CreateStatBox(statsRow.transform, "Total", "PARTIDAS", "0", Color.white, out profileUI.totalGamesText);
        
        GameObject advRow = CreateRow(contentGO.transform, "AdvancedRow", 60);
        CreateStatBox(advRow.transform, "Streak", "SEQUÊNCIA", "0", new Color(1f, 0.5f, 0f), out profileUI.currentStreakText);
        CreateStatBox(advRow.transform, "BestStreak", "MELHOR", "0", new Color(1f, 0.8f, 0f), out profileUI.bestStreakText);
        CreateStatBox(advRow.transform, "HighMMR", "MAIOR MMR", "1000", Color.magenta, out profileUI.highestMMRText);
        CreateStatBox(advRow.transform, "Damage", "DANO TOTAL", "0", Color.red, out profileUI.totalDamageText);
        
        CreateSeparator(contentGO.transform);
        
        GameObject resourceRow = CreateRow(contentGO.transform, "ResourceRow", 50);
        TMP_Text coinsLabel = CreateText(resourceRow.transform, "CoinsLabel", "MOEDAS:", 24, Color.yellow, 50);
        profileUI.coinsText = CreateText(resourceRow.transform, "Coins", "0", 32, Color.yellow, 50);
        
        GameObject collectionRow = CreateRow(contentGO.transform, "CollectionRow", 40);
        profileUI.ownedCardsText = CreateText(collectionRow.transform, "Cards", "0 cartas", 20, Color.white, 40);
        profileUI.selectedHeroText = CreateText(collectionRow.transform, "Hero", "Tank", 20, Color.cyan, 40);
        
        GameObject closeBtn = CreateButton(contentGO.transform, "CloseButton", "FECHAR", 60);
        profileUI.closeProfileButton = closeBtn.GetComponent<Button>();
        
        panelGO.SetActive(false);
        
        Debug.Log("Painel de Perfil criado com sucesso! Arraste o ProfilePanel para o campo 'profilePanel' do ProfileUI.");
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
    
    GameObject CreateRow(Transform parent, string name, float height)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, height);
        
        HorizontalLayoutGroup layout = go.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 20;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;
        
        return go;
    }
    
    void CreateStatBox(Transform parent, string name, string label, string value, Color valueColor, out TMP_Text valueText)
    {
        GameObject box = new GameObject(name + "Box");
        box.transform.SetParent(parent, false);
        
        RectTransform rect = box.AddComponent<RectTransform>();
        
        Image bg = box.AddComponent<Image>();
        bg.color = new Color(0.1f, 0.1f, 0.15f, 0.8f);
        
        VerticalLayoutGroup layout = box.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(5, 5, 5, 5);
        layout.spacing = 2;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        
        CreateText(box.transform, "Label", label, 12, Color.gray, 18);
        valueText = CreateText(box.transform, "Value", value, 24, valueColor, 30);
    }
    
    void CreateSeparator(Transform parent)
    {
        GameObject sep = new GameObject("Separator");
        sep.transform.SetParent(parent, false);
        
        RectTransform rect = sep.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(0, 2);
        
        Image img = sep.AddComponent<Image>();
        img.color = new Color(0.3f, 0.3f, 0.4f, 1f);
    }
    
    GameObject CreateButton(Transform parent, string name, string text, float height)
    {
        GameObject btnGO = new GameObject(name);
        btnGO.transform.SetParent(parent, false);
        
        RectTransform rect = btnGO.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(200, height);
        
        Image img = btnGO.AddComponent<Image>();
        img.color = new Color(0.8f, 0.2f, 0.2f, 1f);
        
        Button btn = btnGO.AddComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.highlightedColor = new Color(1f, 0.3f, 0.3f);
        colors.pressedColor = new Color(0.6f, 0.1f, 0.1f);
        btn.colors = colors;
        
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        
        RectTransform textRect = textGO.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        
        TMP_Text btnText = textGO.AddComponent<TextMeshProUGUI>();
        btnText.text = text;
        btnText.fontSize = 24;
        btnText.color = Color.white;
        btnText.alignment = TextAlignmentOptions.Center;
        btnText.fontStyle = FontStyles.Bold;
        
        return btnGO;
    }
}
