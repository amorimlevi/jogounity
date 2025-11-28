using UnityEngine;
using System.Collections;

public class WebGLKeepAlive : MonoBehaviour
{
    [Tooltip("Frequência do 'ping' de áudio para manter a aba ativa.")]
    public float pingInterval = 5f;

    private AudioSource audioSource;
    private AudioClip silentClip;

    void Awake()
    {
        // Cria um AudioSource invisível
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.loop = true; // Loop contínuo é melhor que PlayOneShot repetido
        audioSource.playOnAwake = false;
        audioSource.volume = 0.0001f; // Volume mínimo possível mas não zero
        audioSource.spatialBlend = 0; // 2D Sound

        // Gera um ruído branco (White Noise) em vez de silêncio absoluto
        // Navegadores podem otimizar clips vazios. Ruído garante atividade de DSP.
        int sampleRate = 44100;
        int lengthSamples = sampleRate * 2; // 2 segundos
        float[] samples = new float[lengthSamples];
        for(int i = 0; i < samples.Length; i++)
        {
            samples[i] = Random.Range(-0.01f, 0.01f);
        }
        
        silentClip = AudioClip.Create("WhiteNoiseKeepAlive", lengthSamples, 1, sampleRate, false);
        silentClip.SetData(samples, 0);
        audioSource.clip = silentClip;
        
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Inicia o áudio imediatamente e deixa em loop
        if (audioSource != null && silentClip != null)
        {
            audioSource.Play();
        }
        
        StartCoroutine(KeepAliveRoutine());
    }

    IEnumerator KeepAliveRoutine()
    {
        while (true)
        {
            // Apenas um log para verificar se a thread está viva
            // Se este log parar de aparecer quando muda de aba, o navegador congelou a aba.
            // Debug.Log($"[WebGLKeepAlive] Heartbeat: {System.DateTime.Now}");

            yield return new WaitForSeconds(1f);
        }
    }
}
