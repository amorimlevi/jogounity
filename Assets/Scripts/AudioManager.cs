using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Music Clips")]
    public AudioClip menuMusic;
    public AudioClip battleMusic;

    [Header("SFX Clips")]
    public List<SoundClip> soundEffects = new List<SoundClip>();

    [System.Serializable]
    public struct SoundClip
    {
        public string name;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume;
    }

    private Dictionary<string, SoundClip> sfxDictionary = new Dictionary<string, SoundClip>();

    void Awake()
    {
        // Singleton Pattern com "DontDestroyOnLoad" para persistir entre cenas se necessário
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeDictionary();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        // Garante que a música de menu comece a tocar se nenhuma estiver tocando
        if (musicSource != null && !musicSource.isPlaying)
        {
            PlayMusic("Menu");
        }
    }

    void InitializeDictionary()
    {
        sfxDictionary.Clear();
        foreach (var s in soundEffects)
        {
            if (!sfxDictionary.ContainsKey(s.name))
            {
                sfxDictionary.Add(s.name, s);
            }
        }
    }

    public void PlayMusic(string type)
    {
        if (musicSource == null) return;

        AudioClip clipToPlay = null;

        if (type.ToLower() == "menu") clipToPlay = menuMusic;
        else if (type.ToLower() == "battle") clipToPlay = battleMusic;

        // Se já está tocando a mesma música, não reinicia
        if (musicSource.clip == clipToPlay && musicSource.isPlaying) return;

        musicSource.Stop();
        musicSource.clip = clipToPlay;
        if (clipToPlay != null) musicSource.Play();
    }

    public void PlaySFX(string name)
    {
        if (sfxSource == null) return;

        if (sfxDictionary.TryGetValue(name, out SoundClip sound))
        {
            if (sound.clip != null)
            {
                // Usa PlayOneShot para permitir múltiplos sons simultâneos
                float vol = sound.volume > 0 ? sound.volume : 1f;
                sfxSource.PlayOneShot(sound.clip, vol);
            }
        }
        else
        {
            Debug.LogWarning($"[AudioManager] Som não encontrado: {name}");
        }
    }

    // NOVO: Permite tocar um AudioClip específico passado pelo personagem
    public void PlayClip(AudioClip clip, float volume = 1.0f)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    // Método utilitário para botões de UI
    public void PlayClickSound()
    {
        PlaySFX("Click");
    }

    public void SetVolume(float volume)
    {
        if (musicSource != null) musicSource.volume = volume;
        if (sfxSource != null) sfxSource.volume = volume;
    }
}
