using SSB;
using UnityEngine;
using UnityEngine.UI;

public class LevelLoader : MonoBehaviour
{
    public static LevelLoader Instance { get; private set; }

    [SerializeField] private Button loadLevelButton;
    [SerializeField] private Button startGameButton;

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
        loadLevelButton.gameObject.SetActive(false);

        startGameButton.onClick.AddListener(LoadLevel);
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

        loadLevelButton.gameObject.SetActive(true);
    }

    public void EnableLoadLevelButton(bool enable)
    {
        loadLevelButton.gameObject.SetActive(enable);
    }

}
