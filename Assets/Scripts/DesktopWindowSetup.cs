using UnityEngine;

public class DesktopWindowSetup : MonoBehaviour
{
    [Header("Configurações de PC")]
    public int windowWidth = 450;  // Largura simula um celular
    public int windowHeight = 800; // Altura simula um celular
    public bool fullScreen = false;

    void Awake()
    {
        // Esse código só roda se for Windows, Mac ou Linux (Standalone)
        // Não afeta o Android/iOS
#if UNITY_STANDALONE
        if (Screen.fullScreenMode != FullScreenMode.Windowed)
        {
            Screen.SetResolution(windowWidth, windowHeight, fullScreen);
        }
#endif
    }
}
