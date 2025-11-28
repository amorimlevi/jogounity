using UnityEngine;

public class PlayFabBootstrapper : MonoBehaviour
{
    void Awake()
    {
        // Se PlayFabManager não existe, cria um
        if (PlayFabManager.Instance == null)
        {
            GameObject pfmGO = new GameObject("PlayFabManager");
            pfmGO.AddComponent<PlayFabManager>();
            Debug.Log("[PlayFabBootstrapper] PlayFabManager criado automaticamente.");
        }
        else
        {
            Debug.Log("[PlayFabBootstrapper] PlayFabManager já existe.");
        }
    }
}
