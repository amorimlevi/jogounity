using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ProfileUI : MonoBehaviour
{
    [Header("Panel")]
    public GameObject profilePanel;
    public Button openProfileButton;
    public Button closeProfileButton;
    
    [Header("Player Info")]
    public TMP_Text displayNameText;
    public TMP_Text playerIdText;
    
    [Header("Rank")]
    public TMP_Text mmrText;
    public TMP_Text rankTierText;
    public Image rankIcon;
    public Sprite[] rankIcons;
    
    [Header("Stats")]
    public TMP_Text winsText;
    public TMP_Text lossesText;
    public TMP_Text winrateText;
    public TMP_Text totalGamesText;
    
    [Header("Advanced Stats")]
    public TMP_Text currentStreakText;
    public TMP_Text bestStreakText;
    public TMP_Text highestMMRText;
    public TMP_Text totalDamageText;
    
    [Header("Currency")]
    public TMP_Text coinsText;
    
    [Header("Collection")]
    public TMP_Text ownedCardsText;
    public TMP_Text selectedHeroText;

    void Start()
    {
        TryAutoFindReferences();
        
        if (openProfileButton != null)
            openProfileButton.onClick.AddListener(OpenProfile);
            
        if (closeProfileButton != null)
            closeProfileButton.onClick.AddListener(CloseProfile);
            
        if (profilePanel != null)
            profilePanel.SetActive(false);
            
        if (PlayFabManager.Instance != null)
        {
            PlayFabManager.Instance.OnDataLoaded += RefreshUI;
            PlayFabManager.Instance.OnCoinsChanged += OnCoinsChanged;
        }
    }
    
    void TryAutoFindReferences()
    {
        if (openProfileButton == null)
        {
            var allButtons = FindObjectsByType<Button>(FindObjectsSortMode.None);
            foreach (var btn in allButtons)
            {
                string name = btn.name.ToLower();
                if (name.Contains("perfil") || name.Contains("profile"))
                {
                    openProfileButton = btn;
                    Debug.Log($"[ProfileUI] Botão de perfil encontrado: {btn.name}");
                    break;
                }
            }
        }
        
        if (profilePanel == null)
        {
            var panels = Resources.FindObjectsOfTypeAll<RectTransform>();
            foreach (var panel in panels)
            {
                if (panel.name.ToLower().Contains("profilepanel"))
                {
                    profilePanel = panel.gameObject;
                    Debug.Log($"[ProfileUI] ProfilePanel encontrado: {panel.name}");
                    break;
                }
            }
        }
    }
    
    void OnDestroy()
    {
        if (PlayFabManager.Instance != null)
        {
            PlayFabManager.Instance.OnDataLoaded -= RefreshUI;
            PlayFabManager.Instance.OnCoinsChanged -= OnCoinsChanged;
        }
    }
    
    public void OpenProfile()
    {
        if (profilePanel != null)
        {
            profilePanel.SetActive(true);
            RefreshUI();
        }
    }
    
    public void CloseProfile()
    {
        if (profilePanel != null)
            profilePanel.SetActive(false);
    }
    
    void OnCoinsChanged(int newAmount)
    {
        if (coinsText != null)
            coinsText.text = FormatNumber(newAmount);
    }
    
    public void RefreshUI()
    {
        if (PlayFabManager.Instance == null) return;
        
        var pfm = PlayFabManager.Instance;
        var data = pfm.Data;
        var stats = pfm.Stats;
        
        if (displayNameText != null)
            displayNameText.text = string.IsNullOrEmpty(pfm.DisplayName) ? "Jogador" : pfm.DisplayName;
            
        if (playerIdText != null)
            playerIdText.text = $"ID: {pfm.PlayFabId?.Substring(0, 8) ?? "---"}...";
        
        if (mmrText != null)
            mmrText.text = data.mmr.ToString();
            
        UpdateRankTier(data.mmr);
        
        if (winsText != null)
            winsText.text = data.wins.ToString();
            
        if (lossesText != null)
            lossesText.text = data.losses.ToString();
            
        if (totalGamesText != null)
            totalGamesText.text = data.totalGamesPlayed.ToString();
            
        if (winrateText != null)
        {
            float winrate = data.totalGamesPlayed > 0 
                ? (float)data.wins / data.totalGamesPlayed * 100f 
                : 0f;
            winrateText.text = $"{winrate:F1}%";
        }
        
        if (currentStreakText != null)
            currentStreakText.text = stats.winStreak > 0 ? $"{stats.winStreak}!" : "0";
            
        if (bestStreakText != null)
            bestStreakText.text = stats.bestWinStreak.ToString();
            
        if (highestMMRText != null)
            highestMMRText.text = stats.highestMMR.ToString();
            
        if (totalDamageText != null)
            totalDamageText.text = FormatNumber(stats.damageDealtTotal);
        
        if (coinsText != null)
            coinsText.text = FormatNumber(pfm.Coins);
        
        if (ownedCardsText != null)
            ownedCardsText.text = $"{data.ownedCards.Count} cartas";
            
        if (selectedHeroText != null)
            selectedHeroText.text = data.selectedHero;
    }
    
    void UpdateRankTier(int mmr)
    {
        string tier;
        Color tierColor;
        int iconIndex = 0;
        
        if (mmr >= 2000)
        {
            tier = "MESTRE";
            tierColor = new Color(1f, 0.84f, 0f); // Ouro
            iconIndex = 5;
        }
        else if (mmr >= 1600)
        {
            tier = "DIAMANTE";
            tierColor = new Color(0.7f, 0.9f, 1f); // Azul claro
            iconIndex = 4;
        }
        else if (mmr >= 1300)
        {
            tier = "PLATINA";
            tierColor = new Color(0.9f, 0.9f, 0.95f); // Platina
            iconIndex = 3;
        }
        else if (mmr >= 1000)
        {
            tier = "OURO";
            tierColor = new Color(1f, 0.75f, 0f); // Laranja
            iconIndex = 2;
        }
        else if (mmr >= 700)
        {
            tier = "PRATA";
            tierColor = new Color(0.75f, 0.75f, 0.8f); // Prata
            iconIndex = 1;
        }
        else
        {
            tier = "BRONZE";
            tierColor = new Color(0.8f, 0.5f, 0.2f); // Bronze
            iconIndex = 0;
        }
        
        if (rankTierText != null)
        {
            rankTierText.text = tier;
            rankTierText.color = tierColor;
        }
        
        if (rankIcon != null && rankIcons != null && iconIndex < rankIcons.Length)
        {
            rankIcon.sprite = rankIcons[iconIndex];
            rankIcon.color = tierColor;
        }
    }
    
    string FormatNumber(int number)
    {
        if (number >= 1000000)
            return $"{number / 1000000f:F1}M";
        if (number >= 1000)
            return $"{number / 1000f:F1}K";
        return number.ToString();
    }
}
