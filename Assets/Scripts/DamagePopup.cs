using UnityEngine;
using TMPro;

public class DamagePopup : MonoBehaviour
{
    public float moveSpeed = 2f;
    public float disappearSpeed = 3f;
    public float lifeTime = 1f;

    private TextMeshPro textMesh;
    private Color textColor;
    private float disappearTimer;

    void Awake()
    {
        textMesh = GetComponent<TextMeshPro>();
        if (textMesh == null)
        {
            // Tenta pegar no filho se não estiver no mesmo objeto
            textMesh = GetComponentInChildren<TextMeshPro>();
        }
    }

    public void Setup(int damageAmount)
    {
        Setup(damageAmount.ToString(), Color.white); // Padrão branco se não especificar
    }

    public void Setup(string text, Color color)
    {
        if (textMesh != null)
        {
            textMesh.text = text;
            textMesh.color = color;
            textColor = color;
            disappearTimer = lifeTime;
        }
    }

    void Update()
    {
        // Move para cima
        transform.position += new Vector3(0, moveSpeed * Time.deltaTime, 0);

        disappearTimer -= Time.deltaTime;
        if (disappearTimer < 0)
        {
            // Efeito de desaparecer (Fade Out)
            textColor.a -= disappearSpeed * Time.deltaTime;
            if (textMesh != null) textMesh.color = textColor;

            if (textColor.a <= 0)
            {
                Destroy(gameObject);
            }
        }
    }
}
