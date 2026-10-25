using SSB;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LevelLoader : MonoBehaviour
{
    public static LevelLoader Instance { get; private set; }

    [SerializeField] private GameObject selectedLevelPanel;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button skipBriefingButton;
    [SerializeField] private TextMeshProUGUI selectedLevelText;

    private int _currentWorld;
    private int _currentLevel;

    private LevelSelectButton _selectButton;
    private LevelSelectButtonState _buttonState;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        selectedLevelPanel.SetActive(false);

        if (startGameButton != null)
        {
            startGameButton.onClick.AddListener(LoadLevel);
        }
        if (skipBriefingButton != null)
        {
            skipBriefingButton.onClick.AddListener(LoadLevel);
        }

    }

    private void OnDestroy()
    {
        if (startGameButton != null)
        {
            startGameButton.onClick.RemoveListener(LoadLevel);
        }
        if (skipBriefingButton != null)
        {
            skipBriefingButton.onClick.RemoveListener(LoadLevel);
        }
    }

    private void LoadLevel()
    {
        GameContext.Instance.SceneLoader.LoadLevel(_currentWorld, _currentLevel);
    }

    public void SetLevel(int world, int level, LevelSelectButton selectButton)
    {
        if (_selectButton != null)
        {
            _selectButton.SetButtonState(_buttonState);
        }

        _currentWorld = world;
        _currentLevel = level;

        _selectButton = selectButton;
        _buttonState = selectButton.GetButtonState();
        _selectButton.SetButtonState(LevelSelectButtonState.Selected);

        selectedLevelPanel.SetActive(true);
        selectedLevelText.text = $"Level - {level}";
    }

    public void EnableLoadLevelButton(bool enable)
    {
        selectedLevelPanel.SetActive(enable);
    }

}
