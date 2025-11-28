/*
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
*/
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Importante para usar TMP_InputField

public class CharacterSelectionUI : MonoBehaviour
{
    [Header("Botões de Seleção")]
    public Button btnTanque;
    public Button btnMelee;
    public Button btnRange;
    public Button btnAssassin; // Novo botão

    [Header("Botões de Conexão")]
    public Button btnPlay;  // Botão JOGAR
    public Button btnHost;  // Mantido para compatibilidade, mas esconderemos
    public Button btnClient; // Mantido para compatibilidade, mas esconderemos

    [Header("Relay UI")]
    public TMP_InputField inputJoinCode; 
    public TextMeshProUGUI textJoinCodeDisplay; // Agora usado para STATUS
    
    [Header("Info UI")]
    public TMP_Text charNameText;
    public TMP_Text passiveNameText;
    public TMP_Text passiveDescText;
    public TMP_Text ultimateNameText;
    public TMP_Text ultimateDescText;

    [Header("Visual")]
    public Color selectedColor = Color.green;
    public Color normalColor = Color.white;
    
    public FusionLauncher fusionLauncher; 

    private int selectedIndex = 1; 

    // Estrutura de Dados interna para as infos
    [System.Serializable]
    public struct CharInfo
    {
        public string name;
        public string passiveName;
        public string passiveDesc;
        public string ultName;
        public string ultDesc;
    }

    private CharInfo[] charData = new CharInfo[]
    {
        // Index 0: Tanque
        new CharInfo { 
            name = "Tanque de Guerra", 
            passiveName = "Passiva: Espinhos", 
            passiveDesc = "Reflete parte do dano recebido de volta aos inimigos próximos.",
            ultName = "Ultimate: Sobrevivência",
            ultDesc = "Desfere um golpe esmagador (3x Dano) e recupera 20% da Vida Máxima instantaneamente."
        },
        // Index 1: Melee
        new CharInfo { 
            name = "Roselittle", 
            passiveName = "Passiva: Fúria de Sangue", 
            passiveDesc = "Ganha Velocidade de Ataque drasticamente conforme perde vida.",
            ultName = "Ultimate: Execução",
            ultDesc = "Um ataque brutal que causa triplo de dano e rouba vida do alvo."
        },
        // Index 2: Range
        new CharInfo { 
            name = "Rosebigle", 
            passiveName = "Passiva: Mira Letal", 
            passiveDesc = "Seus ataques têm chance de acertar pontos vitais, causando Dano Crítico (2x).",
            ultName = "Ultimate: Disparo Carregado",
            ultDesc = "Dispara um projétil de alta potência que causa dano massivo e recupera vida."
        },
        // Index 3: Assassino
        new CharInfo { 
            name = "BabaUl", 
            passiveName = "Passiva: Evasão Sombria", 
            passiveDesc = "Tem alta chance (25%+) de desviar completamente de ataques inimigos, anulando todo o dano.",
            ultName = "Ultimate: Corte Fantasma",
            ultDesc = "Um golpe rápido e letal que ignora parte da defesa do alvo."
        }
    };

    void Start()
    {
        // Configura STATUS
        if (inputJoinCode != null) inputJoinCode.gameObject.SetActive(false); // Esconde campo de código
        if (textJoinCodeDisplay != null) 
        {
            textJoinCodeDisplay.text = "";
            // textJoinCodeDisplay.gameObject.SetActive(false); // Mantemos ativo para status
        }

        // Configura seleção de personagens
        if(btnTanque) btnTanque.onClick.AddListener(() => SelectCharacter(0));
        if(btnMelee) btnMelee.onClick.AddListener(() => SelectCharacter(1));
        if(btnRange) btnRange.onClick.AddListener(() => SelectCharacter(2));
        if(btnAssassin) btnAssassin.onClick.AddListener(() => SelectCharacter(3));
        
        SelectCharacter(1);

        if (fusionLauncher == null) fusionLauncher = FindFirstObjectByType<FusionLauncher>();

        // CONFIGURA BOTÃO JOGAR (QUICK MATCH)
        if (btnPlay != null)
        {
            btnPlay.onClick.AddListener(OnPlayClick);
        }
        // Se não tiver botão Play, usa o Host como Play
        else if (btnHost != null)
        {
            Debug.LogWarning("Botão Play não atribuído. Usando botão Host como Play.");
            btnHost.onClick.AddListener(OnPlayClick);
            // Renomeie o texto do botão no Editor para "JOGAR"
        }

        // Esconde botões antigos se existirem e não forem usados
        if (btnClient != null) btnClient.gameObject.SetActive(false);
        if (inputJoinCode != null) inputJoinCode.gameObject.SetActive(false);
    }

    void OnPlayClick()
    {
        if (fusionLauncher != null)
        {
            if (btnPlay != null) btnPlay.interactable = false;
            if (btnHost != null) btnHost.interactable = false;

            UpdateStatus("Conectando ao Lobby...");
            fusionLauncher.FindMatch();
        }
    }

    public void UpdateStatus(string status)
    {
        if (textJoinCodeDisplay != null)
        {
            textJoinCodeDisplay.text = status;
            textJoinCodeDisplay.gameObject.SetActive(true);
        }
    }

    public void ResetButtons()
    {
        if (btnPlay != null) btnPlay.interactable = true;
        if (btnHost != null) btnHost.interactable = true;
        if (btnClient != null) btnClient.interactable = true;
    }

    // Método chamado pelo FusionLauncher quando conecta
    public void HideMenu()
    {
        Debug.Log("HideMenu chamado - desativando Canvas");
        // Desativa o Canvas inteiro
        gameObject.SetActive(false);
    }
    
    public void ShowMenu()
    {
        Debug.Log("ShowMenu chamado - ativando Canvas");
        // Reativa o Canvas
        gameObject.SetActive(true);
        
        // Garante que os botões principais estejam visíveis
        if (btnHost != null) btnHost.gameObject.SetActive(true);
        if (btnPlay != null) btnPlay.gameObject.SetActive(true);
        if (btnTanque != null) btnTanque.gameObject.SetActive(true);
        if (btnMelee != null) btnMelee.gameObject.SetActive(true);
        if (btnRange != null) btnRange.gameObject.SetActive(true);
        if (btnAssassin != null) btnAssassin.gameObject.SetActive(true);
    }

    void SelectCharacter(int index)
    {
        selectedIndex = index;
        
        // Atualiza as cores dos botões
        if(btnTanque) btnTanque.GetComponent<Image>().color = (index == 0) ? selectedColor : normalColor;
        if(btnMelee) btnMelee.GetComponent<Image>().color = (index == 1) ? selectedColor : normalColor;
        if(btnRange) btnRange.GetComponent<Image>().color = (index == 2) ? selectedColor : normalColor;
        if(btnAssassin) btnAssassin.GetComponent<Image>().color = (index == 3) ? selectedColor : normalColor;

        // Atualiza Textos Informativos
        if (index >= 0 && index < charData.Length)
        {
            CharInfo info = charData[index];
            if (charNameText != null) charNameText.text = info.name;
            if (passiveNameText != null) passiveNameText.text = info.passiveName;
            if (passiveDescText != null) passiveDescText.text = info.passiveDesc;
            if (ultimateNameText != null) ultimateNameText.text = info.ultName;
            if (ultimateDescText != null) ultimateDescText.text = info.ultDesc;
        }

        // Atualiza o FusionLauncher
        if (fusionLauncher != null)
        {
            fusionLauncher.SetCharacterIndex(index);
        }
    }
}


