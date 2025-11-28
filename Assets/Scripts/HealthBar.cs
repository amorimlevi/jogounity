using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public Slider slider;
    
    // Ajuste isso para a barra ficar na altura certa acima da cabeça
    public Vector3 offset = new Vector3(0, 2.5f, 0); 

    void Start()
    {
        if (slider == null) 
            slider = GetComponent<Slider>();
    }

    public void SetMaxHealth(int maxHealth)
    {
        slider.maxValue = maxHealth;
        slider.value = maxHealth;
    }

    public void SetHealth(int health)
    {
        slider.value = health;
    }

    [Header("Settings")]
    public bool useCameraRotation = true;
    public Vector3 fixedRotation = new Vector3(90, 0, 0);

    void LateUpdate()
    {
        if (useCameraRotation)
        {
             // Copia a rotação da câmera. Assim a barra sempre "olha" pra tela.
             transform.rotation = Camera.main.transform.rotation;
        }
        else
        {
             // Usa rotação fixa definida no Inspector
             transform.rotation = Quaternion.Euler(fixedRotation);
        }
    }
}
