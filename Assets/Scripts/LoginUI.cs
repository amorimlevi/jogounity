using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;

public class LoginUI : MonoBehaviour
{
    private bool isSubscribedToEvents = false;
    
    [Header("Screens")]
    public GameObject loginPanel;
    public GameObject registerPanel;
    public GameObject registerCanvas; // Canvas do registro (se separado)
    public GameObject recoverPanel;
    public GameObject mainMenuPanel;

    [Header("Login Inputs")]
    public TMP_InputField emailLoginInput;
    public TMP_InputField passwordLoginInput;
    public Button loginButton;
    public Button guestButton;

    [Header("Register Inputs")]
    public TMP_InputField usernameRegisterInput;
    public TMP_InputField emailRegisterInput;
    public TMP_InputField passwordRegisterInput;
    public Button registerButton; // Botão de CONFIRMAR o registro

    [Header("Navigation Buttons")]
    public Button goToRegisterButton; // Botão na tela de Login que diz "Criar Conta"
    public Button backToLoginButton;  // Botão na tela de Registro que diz "Voltar"

    [Header("Recover Inputs")]
    public TMP_InputField emailRecoverInput;
    public Button recoverButton;

    [Header("Feedback")]
    public TMP_Text messageText; // Para erros ou sucesso

    void Awake()
    {
        // Garante que PlayFabManager existe antes de Start()
        if (PlayFabManager.Instance == null)
        {
            GameObject pfmGO = new GameObject("PlayFabManager");
            pfmGO.AddComponent<PlayFabManager>();
            Debug.Log("[LoginUI] PlayFabManager criado automaticamente.");
        }
        
        // Busca RegisterCanva se não estiver atribuído (pode estar desativado)
        if (registerCanvas == null)
        {
            var allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
            foreach (var canvas in allCanvases)
            {
                if (canvas.gameObject.name == "RegisterCanva")
                {
                    registerCanvas = canvas.gameObject;
                    Debug.Log("[LoginUI] RegisterCanva encontrado via busca.");
                    break;
                }
            }
        }
        
        // Busca RegisterPanel dentro do RegisterCanva
        if (registerPanel == null && registerCanvas != null)
        {
            var panel = registerCanvas.transform.Find("RegisterPanel");
            if (panel != null)
            {
                registerPanel = panel.gameObject;
                Debug.Log("[LoginUI] RegisterPanel encontrado via busca.");
            }
        }
    }

    void Start()
    {
        // Inicializa estado
        ShowLogin();
        
        // Se já estiver logado (recarregamento de cena), pula pro menu
        if (PlayFabClientAPI.IsClientLoggedIn())
        {
            OnLoginSuccess();
            return;
        }

        // Configura botões de Ação
        loginButton.onClick.AddListener(LoginWithEmail);
        registerButton.onClick.AddListener(RegisterWithEmail);
        guestButton.onClick.AddListener(LoginGuest);
        
        // Configura botões de Navegação
        if (goToRegisterButton != null)
        {
            goToRegisterButton.onClick.AddListener(ShowRegister);
            Debug.Log("[LoginUI] goToRegisterButton configurado.");
        }
        else
        {
            Debug.LogWarning("[LoginUI] goToRegisterButton é NULL! Arraste o botão no Inspector.");
        }
        
        if (backToLoginButton != null) backToLoginButton.onClick.AddListener(ShowLogin);
        
        if (recoverButton != null) 
            recoverButton.onClick.AddListener(RecoverPassword);
    }

    // --- ACTIONS ---

    void LoginWithEmail()
    {
        string email = emailLoginInput.text;
        string password = passwordLoginInput.text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            SetMessage("Preencha todos os campos.", Color.red);
            return;
        }

        SetMessage("Conectando...", Color.yellow);
        loginButton.interactable = false;

        var request = new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true,
                GetUserInventory = true,
                GetUserVirtualCurrency = true,
                GetTitleData = true
            }
        };

        PlayFabClientAPI.LoginWithEmailAddress(request, 
            result => 
            {
                // Passa os dados para o nosso Manager processar
                PlayFabManager.Instance.HandleLoginSuccess(result);
                OnLoginSuccess();
            }, 
            error => 
            {
                SetMessage("Erro: " + error.ErrorMessage, Color.red);
                loginButton.interactable = true;
            }
        );
    }

    void RegisterWithEmail()
    {
        string email = emailRegisterInput.text;
        string password = passwordRegisterInput.text;
        string username = usernameRegisterInput.text;

        if (password.Length < 6)
        {
            SetMessage("Senha muito curta (min 6).", Color.red);
            return;
        }

        SetMessage("Criando conta...", Color.yellow);
        registerButton.interactable = false;

        var request = new RegisterPlayFabUserRequest
        {
            Email = email,
            Password = password,
            Username = username,
            DisplayName = username, // Define o nome visível igual ao username
            RequireBothUsernameAndEmail = false
        };

        PlayFabClientAPI.RegisterPlayFabUser(request, 
            result => 
            {
                SetMessage("Conta criada! Logando...", Color.green);
                // Após registrar, o PlayFab NÃO loga automático com todos os dados que queremos.
                // Então fazemos o login manual em seguida para garantir o fluxo correto.
                LoginAfterRegister(email, password);
            }, 
            error => 
            {
                SetMessage("Erro: " + error.ErrorMessage, Color.red);
                registerButton.interactable = true;
            }
        );
    }

    void LoginAfterRegister(string email, string password)
    {
        SetMessage("Conectando...", Color.yellow);

        var request = new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = password,
            InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
            {
                GetUserAccountInfo = true,
                GetUserInventory = true,
                GetUserVirtualCurrency = true,
                GetTitleData = true
            }
        };

        PlayFabClientAPI.LoginWithEmailAddress(request, 
            result => 
            {
                PlayFabManager.Instance.HandleLoginSuccess(result);
                OnLoginSuccess();
            }, 
            error => 
            {
                SetMessage("Erro: " + error.ErrorMessage, Color.red);
                registerButton.interactable = true;
            }
        );
    }

    void LoginGuest()
    {
        SetMessage("Entrando como convidado...", Color.yellow);
        guestButton.interactable = false;
        
        if (!isSubscribedToEvents)
        {
            PlayFabManager.Instance.OnLoginSuccess += OnLoginSuccess;
            PlayFabManager.Instance.OnLoginError += OnLoginError;
            isSubscribedToEvents = true;
        }
        
        PlayFabManager.Instance.Login();
    }
    
    void OnLoginError(string msg)
    {
        if (this == null) return;
        SetMessage(msg, Color.red);
        guestButton.interactable = true;
    }

    void RecoverPassword()
    {
        string email = emailRecoverInput.text;
        if (string.IsNullOrEmpty(email))
        {
            SetMessage("Digite seu email.", Color.red);
            return;
        }

        var request = new SendAccountRecoveryEmailRequest
        {
            Email = email,
            TitleId = PlayFabSettings.TitleId
        };

        PlayFabClientAPI.SendAccountRecoveryEmail(request,
            result => SetMessage("Email de recuperação enviado!", Color.green),
            error => SetMessage("Erro: " + error.ErrorMessage, Color.red)
        );
    }

    // --- UI HELPERS ---

    void OnLoginSuccess()
    {
        if (this == null) return;
        
        UnsubscribeEvents();
        
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        gameObject.SetActive(false);
        
        Debug.Log("LoginUI: Login finalizado, liberando Menu.");
    }
    
    void UnsubscribeEvents()
    {
        if (isSubscribedToEvents && PlayFabManager.Instance != null)
        {
            PlayFabManager.Instance.OnLoginSuccess -= OnLoginSuccess;
            PlayFabManager.Instance.OnLoginError -= OnLoginError;
            isSubscribedToEvents = false;
        }
    }
    
    void OnDestroy()
    {
        UnsubscribeEvents();
    }

    void SetMessage(string msg, Color color)
    {
        if (messageText != null)
        {
            messageText.text = msg;
            messageText.color = color;
        }
    }

    // Botões de navegação entre painéis
    public void ShowRegister()
    {
        Debug.Log($"[LoginUI] ShowRegister - loginPanel:{loginPanel != null}, registerCanvas:{registerCanvas != null}, registerPanel:{registerPanel != null}");
        
        if (loginPanel != null) loginPanel.SetActive(false);
        if (registerCanvas != null) registerCanvas.SetActive(true);
        if (registerPanel != null) registerPanel.SetActive(true);
        if (recoverPanel != null) recoverPanel.SetActive(false);
        SetMessage("", Color.white);
    }

    public void ShowLogin()
    {
        if (loginPanel != null) loginPanel.SetActive(true);
        if (registerCanvas != null) registerCanvas.SetActive(false);
        if (registerPanel != null) registerPanel.SetActive(false);
        if (recoverPanel != null) recoverPanel.SetActive(false);
        SetMessage("", Color.white);
    }
    
    public void ShowRecover()
    {
        loginPanel.SetActive(false);
        if (recoverPanel) recoverPanel.SetActive(true);
        SetMessage("", Color.white);
    }
}
