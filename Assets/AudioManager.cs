using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Sources")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Audio Clips")]
    public AudioClip bgmClip;
    public AudioClip clickClip;
    public AudioClip matchClip;
    public AudioClip winClip;
    public AudioClip loseClip;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (bgmClip != null)
        {
            musicSource.clip = bgmClip;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public void PlayClick() { PlaySFX(clickClip); }
    public void PlayMatch() { PlaySFX(matchClip); }
    public void PlayWin() { PlaySFX(winClip); musicSource.Stop(); }
    public void PlayLose() { PlaySFX(loseClip); musicSource.Stop(); }

    public void SetMusicVolume(float volume) { musicSource.volume = volume; }
    public void SetSFXVolume(float volume) { sfxSource.volume = volume; }
}
