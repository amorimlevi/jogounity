using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class PlayerData
{
    public int mmr = 1000;
    public int wins = 0;
    public int losses = 0;
    public List<string> ownedCards = new List<string>();
    public List<string> currentDeck = new List<string>();
    public string selectedHero = "Tank";
    public int totalGamesPlayed = 0;
    
    public static PlayerData CreateDefault()
    {
        var data = new PlayerData();
        data.ownedCards = new List<string> 
        { 
            "Carta_ataque", 
            "Carta_Vida", 
            "Espinhos" 
        };
        data.currentDeck = new List<string> 
        { 
            "Carta_ataque", 
            "Carta_Vida" 
        };
        return data;
    }
    
    public string ToJson()
    {
        return JsonUtility.ToJson(this);
    }
    
    public static PlayerData FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            return CreateDefault();
            
        try
        {
            return JsonUtility.FromJson<PlayerData>(json);
        }
        catch
        {
            Debug.LogWarning("[PlayerData] Erro ao parsear JSON, usando dados padrão.");
            return CreateDefault();
        }
    }
}

[Serializable]
public class PlayerStats
{
    public int highestMMR = 1000;
    public int winStreak = 0;
    public int bestWinStreak = 0;
    public int damageDealtTotal = 0;
    public int damageReceivedTotal = 0;
    
    public string ToJson()
    {
        return JsonUtility.ToJson(this);
    }
    
    public static PlayerStats FromJson(string json)
    {
        if (string.IsNullOrEmpty(json))
            return new PlayerStats();
            
        try
        {
            return JsonUtility.FromJson<PlayerStats>(json);
        }
        catch
        {
            return new PlayerStats();
        }
    }
}
