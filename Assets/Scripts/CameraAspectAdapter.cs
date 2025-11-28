using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraAspectAdapter : MonoBehaviour
{
    [Header("Configuração Alvo (Referência 9:16)")]
    public float targetAspectWidth = 9.0f;
    public float targetAspectHeight = 16.0f;

    [Header("Ajuste Manual Player 1 (Padrão)")]
    // Configuração baseada no Inspector da imagem enviada (Ortográfica)
    public Vector3 player1CameraPos = new Vector3(0, 11.41f, -6.79f); 
    public Vector3 player1CameraRot = new Vector3(60, 0, 0);
    public float player1OrthoSize = 7.0f;

    // Valores originais da câmera
    private float initialOrthographicSize;
    private float initialFieldOfView;
    private Camera cam;
    
    // Adicionado para Multiplayer
    private bool isRotated = false;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    [Header("Ajuste Manual Player 2")]
    // Espelhado do Player 1 (Z positivo)
    public Vector3 player2CameraPos = new Vector3(0, 11.41f, 6.79f); 
    public Vector3 player2CameraRot = new Vector3(60, 180, 0);

    void Start()
    {
        cam = GetComponent<Camera>();

        // Forçar modo ORTOGRÁFICO conforme solicitado pela imagem
        if (!cam.orthographic)
        {
            cam.orthographic = true;
        }
        
        // Aplica o Size desejado
        cam.orthographicSize = player1OrthoSize;
        initialOrthographicSize = player1OrthoSize; // IMPORTANTE: Atualizar o valor inicial para que o AspectAdapter use o novo size
        
        // Aplica a configuração do Player 1
        transform.position = player1CameraPos;
        transform.rotation = Quaternion.Euler(player1CameraRot);

        // FORÇA A POSIÇÃO DE NOVO PARA GARANTIR
        // Algum script externo ou callback do Unity pode estar sobrescrevendo
        // Vamos garantir que startPosition seja o valor correto
        transform.position = new Vector3(0, 11.41f, -6.79f);

        // Salva os valores iniciais DEPOIS de aplicar os ajustes manuais para garantir que o "Reset" volte para cá
        // initialOrthographicSize = cam.orthographicSize; // Já setado acima
        initialFieldOfView = cam.fieldOfView;
        
        originalPosition = transform.position;
        originalRotation = transform.rotation;

        AdjustCamera();
    }

    void LateUpdate()
    {
        // Se não estiver rotacionado (Player 2), forçamos a posição do Player 1
        // Isso impede que outros scripts (como Cinemachine ou código antigo) movam a câmera
        if (!isRotated)
        {
             // Verifica Player 1
             if (transform.position.y != 11.41f)
             {
                 transform.position = player1CameraPos;
                 transform.rotation = Quaternion.Euler(player1CameraRot);
             }
        }
        else
        {
            // Verifica Player 2 (Força também)
            // Nota: Usa Distance ou Aproximação para evitar conflito de float
            if (Mathf.Abs(transform.position.y - 11.41f) > 0.1f || transform.position.z < 0)
            {
                 transform.position = player2CameraPos;
                 transform.rotation = Quaternion.Euler(player2CameraRot);
            }
        }
        
        AdjustCamera();
    }

    // Método para rodar a câmera para o Jogador 2 (Client)
    public void RotateForPlayer2()
    {
        // REMOVIDO O RETORNO ANTECIPADO (isRotated) PARA FORÇAR ATUALIZAÇÃO SEMPRE
        // if (isRotated) return;
        
        isRotated = true;

        // Usa os valores configurados no Inspector (FORÇA VALORES CORRETOS SE PRECISAR)
        // Verifica se os valores internos estão desatualizados e corrige
        if (player2CameraPos.y != 11.41f) 
        {
            player2CameraPos = new Vector3(0, 11.41f, 6.79f);
        }

        transform.position = player2CameraPos;
        transform.rotation = Quaternion.Euler(player2CameraRot);
        
        Debug.Log($"[CameraAdapter] Câmera P2 Ajustada. Pos: {transform.position}");
    }

    // Método para restaurar (caso saia da partida)
    public void ResetCamera()
    {
        if (!isRotated) return;
        isRotated = false;
        
        transform.position = originalPosition;
        transform.rotation = originalRotation;
    }

    void Update()
    {
        // Removido AdjustCamera do Update para usar no LateUpdate
        // AdjustCamera();
    }

    void AdjustCamera()
    {
        if (cam == null) return;

        float targetAspect = targetAspectWidth / targetAspectHeight;
        float currentAspect = (float)Screen.width / (float)Screen.height;

        // Fator de diferença: > 1 se a tela for mais estreita que o alvo
        float difference = targetAspect / currentAspect;

        if (cam.orthographic)
        {
            // Câmera Ortográfica (2D)
            if (currentAspect < targetAspect)
            {
                // Tela mais estreita: Aumenta o tamanho vertical para caber a largura
                cam.orthographicSize = initialOrthographicSize * difference;
            }
            else
            {
                // Tela mais larga: Mantém altura original (sobra espaço nas laterais)
                cam.orthographicSize = initialOrthographicSize;
            }
        }
        else
        {
            // Câmera Perspectiva (3D)
            if (currentAspect < targetAspect)
            {
                // Tela mais estreita que o alvo: Precisamos aumentar o FOV Vertical 
                // para manter o FOV Horizontal visível (evitar cortes laterais).

                // 1. Calcula o FOV Horizontal (em radianos) baseado na configuração original/alvo
                float targetVerticalFovRad = initialFieldOfView * Mathf.Deg2Rad;
                float targetHorizontalFovRad = 2 * Mathf.Atan(Mathf.Tan(targetVerticalFovRad / 2) * targetAspect);
                
                // 2. Calcula o novo FOV Vertical necessário para manter esse FOV Horizontal no aspecto atual da tela
                float newVerticalFovRad = 2 * Mathf.Atan(Mathf.Tan(targetHorizontalFovRad / 2) / currentAspect);
                
                cam.fieldOfView = newVerticalFovRad * Mathf.Rad2Deg;
            }
            else
            {
                // Tela mais larga ou igual: O padrão do Unity (Vertical FOV fixo) já funciona bem,
                // pois ele expande a visão horizontalmente sem cortar nada verticalmente.
                cam.fieldOfView = initialFieldOfView;
            }
        }
    }
}
