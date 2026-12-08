using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("Top Bar UI")]
    public TextMeshProUGUI movesText;
    public TextMeshProUGUI scoreText;

    [Header("Popup Panels")]
    public GameObject pausePanel;
    public GameObject winPanel;
    public GameObject losePanel;
    public GameObject settingsPanel;

    [Header("Settings Sliders")]
    public Slider musicSlider;
    public Slider sfxSlider;

    void Awake()
    {
        if (Instance == null) Instance = this;
    }

    void Start()
    {
        if (musicSlider != null)
        {
            musicSlider.value = AudioManager.Instance.musicSource.volume;
            musicSlider.onValueChanged.AddListener(val => AudioManager.Instance.SetMusicVolume(val));
        }

        if (sfxSlider != null)
        {
            sfxSlider.value = AudioManager.Instance.sfxSource.volume;
            sfxSlider.onValueChanged.AddListener(val => AudioManager.Instance.SetSFXVolume(val));
        }
    }

    public void UpdateUI(int currentMoves, int currentScore)
    {
        movesText.text = "Moves : " + currentMoves;
        scoreText.text = "Score: " + currentScore;
    }

    public void ShowWin() { winPanel.SetActive(true); }
    public void ShowLose() { losePanel.SetActive(true); }

    public void Btn_Pause()
    {
        AudioManager.Instance.PlayClick();
        pausePanel.SetActive(true);
        GameManager.Instance.TogglePause(true);
    }

    public void Btn_Resume()
    {
        AudioManager.Instance.PlayClick();
        pausePanel.SetActive(false);
        GameManager.Instance.TogglePause(false);
    }

    public void Btn_Settings()
    {
        AudioManager.Instance.PlayClick();
        settingsPanel.SetActive(true);
    }

    public void Btn_CloseSettings()
    {
        AudioManager.Instance.PlayClick();
        settingsPanel.SetActive(false);
    }

    public void Btn_Replay()
    {
        AudioManager.Instance.PlayClick();
        GameManager.Instance.TogglePause(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Btn_Quit()
    {
        AudioManager.Instance.PlayClick();
        Application.Quit();
    }
}
