using UnityEngine;
using UnityEngine.UI;

public class UltimateButtonHandler : MonoBehaviour
{
    private Button myButton;

    void Start()
    {
        myButton = GetComponent<Button>();
        if (myButton != null)
        {
            myButton.onClick.AddListener(OnClick);
        }
    }

    void OnClick()
    {
        // Debug.Log("UltimateButtonHandler: Clique detectado!");
        
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnUltimateButtonClicked();
        }
        else
        {
            Debug.LogError("UltimateButtonHandler: GameManager não encontrado!");
        }
    }
}
