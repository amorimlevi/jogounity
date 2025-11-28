using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasScaler))]
public class CanvasSetup : MonoBehaviour
{
    void Start()
    {
        CanvasScaler scaler = GetComponent<CanvasScaler>();

        // Configura para escalar com o tamanho da tela
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        
        // Define a resolução base (Full HD Vertical)
        scaler.referenceResolution = new Vector2(1080, 1920);
        
        // Define o modo de adaptação
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        
        // Prioriza a Altura (1.0f) para garantir que tudo caiba verticalmente
        // Se sentir que ficou muito pequeno em tablets, mude para 0.5f
        scaler.matchWidthOrHeight = 1.0f;
    }
}
