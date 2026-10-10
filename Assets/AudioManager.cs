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
        // Giữ AudioManager tồn tại xuyên suốt các màn chơi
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
        // Phát nhạc nền ngay khi vào game
        if (bgmClip != null)
        {
            musicSource.clip = bgmClip;
            musicSource.loop = true; // Lặp lại nhạc nền
            musicSource.Play();
        }
    }

    // Hàm phát hiệu ứng âm thanh (SFX)
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // Các hàm gọi nhanh âm thanh
    public void PlayClick() { PlaySFX(clickClip); }
    public void PlayMatch() { PlaySFX(matchClip); }
    public void PlayWin() { PlaySFX(winClip); musicSource.Stop(); }
    public void PlayLose() { PlaySFX(loseClip); musicSource.Stop(); }

    // Các hàm điều chỉnh âm lượng (Dùng cho thanh Slider)
    public void SetMusicVolume(float volume) { musicSource.volume = volume; }
    public void SetSFXVolume(float volume) { sfxSource.volume = volume; }
}