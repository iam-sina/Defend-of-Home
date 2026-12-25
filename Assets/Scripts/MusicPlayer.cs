using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance;

    public AudioClip musicClip;
    [Range(0f, 1f)] public float volume = 0.4f;

    void Awake()
    {
        // If a music player already exists (we came back to the menu), delete this copy
        if (Instance != null) { Destroy(gameObject); return; }

        Instance = this;
        DontDestroyOnLoad(gameObject);   // survives scene changes, so the music never restarts

        AudioSource src = GetComponent<AudioSource>();
        if (src == null) src = gameObject.AddComponent<AudioSource>();

        src.clip = musicClip;
        src.loop = true;                 // repeats forever
        src.volume = volume;
        src.spatialBlend = 0f;           // 2D sound, same volume everywhere
        src.playOnAwake = false;
        src.Play();
    }
}