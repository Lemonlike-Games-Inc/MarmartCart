using UnityEngine;
using UnityEngine.VFX;

public class AudioManager : MonoBehaviour
{
    public MusicManager musicManager;
    public AudioSource sourceMusic;
    public SfxManager sfxManager;
    public AudioSource sourceSfx;

    [Tooltip("Music entry (a name in the Music Manager) to play when this scene starts. Empty = none: in the gameplay scenes GameTimeManager starts the music.")]
    [SerializeField] private string musicOnStart;

    private void Awake()
    {
        musicManager.Initialize(sourceMusic);

        sfxManager.Initialize(sourceSfx);
    }

    private void Start()
    {
        if (string.IsNullOrEmpty(musicOnStart)) return;

        musicManager.PlayMusic(musicOnStart);
        Debug.Log($"[Audio] Scene music: {musicOnStart}", this);
    }
}
