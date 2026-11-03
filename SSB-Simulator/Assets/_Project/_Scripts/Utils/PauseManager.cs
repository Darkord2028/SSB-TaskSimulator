using SSB;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PauseManager : MonoBehaviour
{
    [Header("UI Elements")]
    [Tooltip("The main panel that darkens the screen and holds the pause buttons.")]
    [SerializeField] private GameObject pausePanel;

    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button quitButton;

    [Header("Scene Routing")]
    [SerializeField] private string quitSceneName = "MainMenu";

    private LevelResultReporter _levelReporter;

    private void Awake()
    {
        _levelReporter = GetComponent<LevelResultReporter>();
    }

    private void Start()
    {
        Time.timeScale = 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        if (pauseButton != null) pauseButton.onClick.AddListener(PauseGame);
        if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
        if (restartButton != null) restartButton.onClick.AddListener(RestartScene);
        if (quitButton != null) quitButton.onClick.AddListener(QuitToMenu);
    }

    public void PauseGame()
    {
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void RestartScene()
    {
        Time.timeScale = 1f;
        GameContext.Instance.SceneLoader.LoadLevel(_levelReporter.GetWorld(), _levelReporter.GetLevel());
    }

    public void QuitToMenu()
    {
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(quitSceneName))
        {
            GameContext.Instance.SceneLoader.LoadScene(quitSceneName);
        }
        else
        {
            Debug.LogError("[PauseManager] Quit Scene Name is missing in the Inspector!");
        }
    }
}