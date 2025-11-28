using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using System;

public class PlayFabManager : MonoBehaviour
{
    public static PlayFabManager Instance;

    [Header("Player Identification")]
    public string PlayFabId;
    public string DisplayName;
    
    [Header("Currency")]
    public int Coins = 0;
    
    [Header("Player Data (Cached)")]
    public PlayerData Data;
    public PlayerStats Stats;
    
    public int RankMMR => Data?.mmr ?? 1000;
    public List<string> CurrentDeck => Data?.currentDeck ?? new List<string>();
    
    public event Action OnLoginSuccess;
    public event Action<string> OnLoginError;
    public event Action OnDataLoaded;
    public event Action OnDataSaved;
    public event Action<int> OnCoinsChanged;

    private bool isDataDirty = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Data = PlayerData.CreateDefault();
            Stats = new PlayerStats();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void Login()
    {
        var request = new LoginWithCustomIDRequest
        {
            CustomId = SystemInfo.deviceUniqueIdentifier,
            CreateAccount = true,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true,
                GetPlayerProfile = true,
                GetTitleData = true,
                GetUserVirtualCurrency = true
            }
        };

        PlayFabClientAPI.LoginWithCustomID(request, OnLoginSuccessCallback, OnErrorCallback);
    }

    public void OnLoginSuccessCallback(LoginResult result)
    {
        HandleLoginSuccess(result);
    }

    public void HandleLoginSuccess(LoginResult result)
    {
        Debug.Log($"[PlayFab] Login com sucesso! ID: {result.PlayFabId}");
        PlayFabId = result.PlayFabId;
        
        if (result.InfoResultPayload != null)
        {
            if (result.InfoResultPayload.UserVirtualCurrency != null)
            {
                foreach(var currency in result.InfoResultPayload.UserVirtualCurrency)
                {
                    if (currency.Key == "GC") 
                    {
                        Coins = currency.Value;
                        OnCoinsChanged?.Invoke(Coins);
                    }
                }
            }
            
            if (result.InfoResultPayload.AccountInfo?.TitleInfo?.DisplayName != null)
            {
                DisplayName = result.InfoResultPayload.AccountInfo.TitleInfo.DisplayName;
            }
        }

        LoadPlayerData();
    }

    private void OnErrorCallback(PlayFabError error)
    {
        Debug.LogError($"[PlayFab] Erro: {error.GenerateErrorReport()}");
        OnLoginError?.Invoke(error.ErrorMessage);
    }

    #region Data Load/Save

    public void LoadPlayerData()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest()
        {
            Keys = new List<string>() { "PlayerData", "PlayerStats" }
        }, 
        result => 
        {
            Debug.Log("[PlayFab] Dados carregados.");
            
            if (result.Data.ContainsKey("PlayerData"))
            {
                Data = PlayerData.FromJson(result.Data["PlayerData"].Value);
                Debug.Log($"[PlayFab] MMR: {Data.mmr}, Deck: {Data.currentDeck.Count} cartas, Owned: {Data.ownedCards.Count} cartas");
            }
            else
            {
                Data = PlayerData.CreateDefault();
                SavePlayerData();
            }
            
            if (result.Data.ContainsKey("PlayerStats"))
            {
                Stats = PlayerStats.FromJson(result.Data["PlayerStats"].Value);
            }
            else
            {
                Stats = new PlayerStats();
            }

            OnDataLoaded?.Invoke();
            OnLoginSuccess?.Invoke();
        }, 
        OnErrorCallback);
    }

    public void SavePlayerData(Action onComplete = null)
    {
        if (string.IsNullOrEmpty(PlayFabId))
        {
            Debug.LogWarning("[PlayFab] Tentou salvar sem estar logado!");
            return;
        }

        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "PlayerData", Data.ToJson() },
                { "PlayerStats", Stats.ToJson() }
            }
        };

        PlayFabClientAPI.UpdateUserData(request, 
            result => 
            {
                Debug.Log("[PlayFab] Dados salvos na nuvem!");
                isDataDirty = false;
                OnDataSaved?.Invoke();
                onComplete?.Invoke();
            }, 
            OnErrorCallback);
    }

    public void SaveIfDirty()
    {
        if (isDataDirty)
        {
            SavePlayerData();
        }
    }

    private void MarkDirty()
    {
        isDataDirty = true;
    }

    #endregion

    #region Deck Management

    public void SetDeck(List<string> newDeck)
    {
        Data.currentDeck = new List<string>(newDeck);
        MarkDirty();
        Debug.Log($"[PlayFab] Deck atualizado: {Data.currentDeck.Count} cartas");
    }

    public void AddCardToCollection(string cardId)
    {
        if (!Data.ownedCards.Contains(cardId))
        {
            Data.ownedCards.Add(cardId);
            MarkDirty();
            Debug.Log($"[PlayFab] Carta '{cardId}' adicionada à coleção!");
        }
    }

    public bool OwnsCard(string cardId)
    {
        return Data.ownedCards.Contains(cardId);
    }

    public void SetSelectedHero(string heroId)
    {
        Data.selectedHero = heroId;
        MarkDirty();
    }

    #endregion

    #region Match Results

    public void RecordMatchResult(bool won, int mmrChange)
    {
        Data.totalGamesPlayed++;
        
        if (won)
        {
            Data.wins++;
            Stats.winStreak++;
            if (Stats.winStreak > Stats.bestWinStreak)
                Stats.bestWinStreak = Stats.winStreak;
        }
        else
        {
            Data.losses++;
            Stats.winStreak = 0;
        }
        
        Data.mmr = Mathf.Max(0, Data.mmr + mmrChange);
        
        if (Data.mmr > Stats.highestMMR)
            Stats.highestMMR = Data.mmr;
        
        Debug.Log($"[PlayFab] Partida registrada: {(won ? "Vitória" : "Derrota")} | MMR: {Data.mmr} ({(mmrChange >= 0 ? "+" : "")}{mmrChange})");
        
        SavePlayerData();
    }

    public void AddMatchStats(int damageDealt, int damageReceived)
    {
        Stats.damageDealtTotal += damageDealt;
        Stats.damageReceivedTotal += damageReceived;
        MarkDirty();
    }

    #endregion

    #region Currency

    public void AddCoins(int amount, string reason = "")
    {
        var request = new AddUserVirtualCurrencyRequest
        {
            VirtualCurrency = "GC",
            Amount = amount
        };

        PlayFabClientAPI.AddUserVirtualCurrency(request,
            result => 
            {
                Coins = result.Balance;
                OnCoinsChanged?.Invoke(Coins);
                Debug.Log($"[PlayFab] +{amount} moedas ({reason}). Total: {Coins}");
            },
            OnErrorCallback);
    }

    public void SpendCoins(int amount, Action onSuccess, Action onFail = null)
    {
        if (Coins < amount)
        {
            Debug.LogWarning("[PlayFab] Moedas insuficientes!");
            onFail?.Invoke();
            return;
        }

        var request = new SubtractUserVirtualCurrencyRequest
        {
            VirtualCurrency = "GC",
            Amount = amount
        };

        PlayFabClientAPI.SubtractUserVirtualCurrency(request,
            result => 
            {
                Coins = result.Balance;
                OnCoinsChanged?.Invoke(Coins);
                Debug.Log($"[PlayFab] -{amount} moedas. Total: {Coins}");
                onSuccess?.Invoke();
            },
            error => 
            {
                OnErrorCallback(error);
                onFail?.Invoke();
            });
    }

    public void RefreshCoins()
    {
        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(),
            result =>
            {
                if (result.VirtualCurrency.ContainsKey("GC"))
                {
                    Coins = result.VirtualCurrency["GC"];
                    OnCoinsChanged?.Invoke(Coins);
                }
            },
            OnErrorCallback);
    }

    #endregion

    void OnApplicationPause(bool pause)
    {
        if (pause) SaveIfDirty();
    }

    void OnApplicationQuit()
    {
        SaveIfDirty();
    }
}
