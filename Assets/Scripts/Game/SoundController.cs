using UnityEngine;

namespace AlchemyMatch.Game
{
    public class SoundController : MonoBehaviour
    {
        public static SoundController Instance;

        AudioSource bgmSource;
        AudioSource sfxSource;
        AudioSource pitchSource;
        AlchemyTheme theme;

        public float MusicVolume { get; private set; }
        public float SfxVolume { get; private set; }

        public void Setup(AlchemyTheme t)
        {
            Instance = this;
            theme = t;
            bgmSource = gameObject.AddComponent<AudioSource>();
            sfxSource = gameObject.AddComponent<AudioSource>();
            pitchSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.playOnAwake = false;
            sfxSource.playOnAwake = false;
            pitchSource.playOnAwake = false;

            MusicVolume = PlayerPrefs.GetFloat("AM_VolMusic", 0.55f);
            SfxVolume = PlayerPrefs.GetFloat("AM_VolSfx", 0.85f);
            ApplyVolumes();
            EnsureMusicPlaying();
        }

        void ApplyVolumes()
        {
            if (bgmSource != null) bgmSource.volume = MusicVolume;
            if (sfxSource != null) sfxSource.volume = SfxVolume;
            if (pitchSource != null) pitchSource.volume = SfxVolume;
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat("AM_VolMusic", MusicVolume);
            ApplyVolumes();
        }

        public void SetSfxVolume(float v)
        {
            SfxVolume = Mathf.Clamp01(v);
            PlayerPrefs.SetFloat("AM_VolSfx", SfxVolume);
            ApplyVolumes();
        }

        public void EnsureMusicPlaying()
        {
            if (theme != null && theme.bgmClip != null && bgmSource != null)
            {
                if (bgmSource.clip != theme.bgmClip) bgmSource.clip = theme.bgmClip;
                if (!bgmSource.isPlaying) bgmSource.Play();
            }
        }

        public void Click()
        {
            if (theme != null && theme.clickClip != null) sfxSource.PlayOneShot(theme.clickClip, 0.8f);
        }

        public void Match(int cascade = 1)
        {
            if (theme != null && theme.matchClip != null)
            {
                pitchSource.pitch = Mathf.Clamp(0.96f + 0.08f * (cascade - 1), 0.9f, 1.55f);
                pitchSource.PlayOneShot(theme.matchClip, 0.9f);
            }
        }

        public void SpecialBurst()
        {
            if (theme != null && theme.matchClip != null)
            {
                pitchSource.pitch = 1.32f;
                pitchSource.PlayOneShot(theme.matchClip, 1.0f);
            }
        }

        public void CollectElement()
        {
            if (theme != null && theme.winClip != null)
            {
                pitchSource.pitch = 1.35f;
                pitchSource.PlayOneShot(theme.winClip, 0.45f);
            }
        }

        public void Win()
        {
            if (theme != null && theme.winClip != null) sfxSource.PlayOneShot(theme.winClip, 1.0f);
        }

        public void Lose()
        {
            if (theme != null && theme.loseClip != null) sfxSource.PlayOneShot(theme.loseClip, 1.0f);
        }
    }
}
