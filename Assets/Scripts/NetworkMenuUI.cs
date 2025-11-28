/*
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class NetworkMenuUI : MonoBehaviour
{
    [Header("Buttons")]
    public Button hostButton;
    public Button clientButton;
    public Button serverButton; // Opcional, geralmente usado para builds dedicadas

    void Start()
    {
        // Se já estiver conectado (Restart), esconde este menu também
        if (NetworkManager.Singleton != null && (NetworkManager.Singleton.IsServer || NetworkManager.Singleton.IsClient))
        {
            HideButtons();
            return;
        }

        // Garante que os botões tenham listeners
        hostButton.onClick.AddListener(() => 
        {
            NetworkManager.Singleton.StartHost();
            HideButtons();
        });

        clientButton.onClick.AddListener(() => 
        {
            NetworkManager.Singleton.StartClient();
            HideButtons();
        });
        
        if (serverButton != null)
        {
            serverButton.onClick.AddListener(() => 
            {
                NetworkManager.Singleton.StartServer();
                HideButtons();
            });
        }
    }

    void HideButtons()
    {
        gameObject.SetActive(false);
    }
}
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Usando TextMeshPro para UI melhor

public class NetworkMenuUI : MonoBehaviour
{
    [Header("References")]
    public FusionLauncher launcher;

    [Header("UI Elements")]
    public Button playButton; // Botão principal "JOGAR"
    public TMP_Text statusText; // Texto para mostrar "Procurando..." ou "Criando..."
    public GameObject menuPanel; // Painel inteiro para esconder depois

    void Start()
    {
        // Tenta tocar música de menu
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusic("Menu");
        }

        // Se chegou aqui e NÃO está logado (ex: pulou a tela de login no editor), tenta logar como convidado
        // para não quebrar o jogo.
        if (PlayFabManager.Instance != null && string.IsNullOrEmpty(PlayFabManager.Instance.PlayFabId))
        {
             // Opcional: Se quiser forçar o login, descomente a linha abaixo
             // PlayFabManager.Instance.Login();
             UpdateStatus("Aguardando Login...");
        }
        else
        {
            UpdateStatus($"Bem-vindo! (MMR: {PlayFabManager.Instance?.RankMMR ?? 1000})");
        }

        // Configura botão JOGAR
        if (playButton != null)
        {
            playButton.interactable = true; // Sempre ativo, pois supomos que já logou
            playButton.onClick.AddListener(() => 
            {
                // Só permite buscar se estiver logado
                if (PlayFabManager.Instance == null || string.IsNullOrEmpty(PlayFabManager.Instance.PlayFabId)) 
                {
                    UpdateStatus("Erro: Você não está logado!");
                    return;
                }

                if (launcher != null)
                {
                    playButton.interactable = false; 
                    UpdateStatus("Conectando ao Lobby...");
                    launcher.FindMatch();
                }
            });
        }
    }

    void OnPlayFabLogin()
    {
        // Não precisamos mais ouvir isso aqui, pois o LoginUI cuida disso
    }

    public void UpdateStatus(string status)
    {
        if (statusText != null) statusText.text = status;
    }

    public void HideMenu()
    {
        if (menuPanel != null) menuPanel.SetActive(false);
        else gameObject.SetActive(false);
    }
}

