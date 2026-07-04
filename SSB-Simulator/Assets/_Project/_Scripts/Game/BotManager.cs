using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using SSB;

public class BotManager : MonoBehaviour
{
    [Header("Bot Config")]
    [SerializeField] private GameObject botPrefab;
    [SerializeField] private int botCount = 3;
    [SerializeField] private float botSpawnSpace = 2f;

    [Header("UI Config")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private GameObject buttonPrefab;
    [SerializeField] private Button passItemButton;
    [SerializeField] private TextMeshProUGUI pickUpItemButtonText;
    [SerializeField] private TextMeshProUGUI infoPanelText;
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Text Info")]
    [TextArea] [SerializeField] private string wrongItemPlacementText;
    [TextArea] [SerializeField] private string touchedHazardArea;
    [TextArea] [SerializeField] private string itemOverloadText;

    [Header("Camera Config")]
    [SerializeField] private CinemachineCamera cinemachineCamera;

    [Header("References")]
    [SerializeField] private LevelGoal _levelGoal;
    [SerializeField] private HintSystem hintSystem;

    public int CurrentBotIndex => _currentBotIndex;
    public int BotCount => botCount;

    private Dictionary<int, BotController> _spawnedBots = new Dictionary<int, BotController>();
    private int _currentBotIndex = -1;
    private int _lastDisplayedSecond = -1;
    private float _currentSpawnSpace;
    private string _activeInfoText;

    #region Unity Callbacks

    private void Start()
    {
        GameContext.Instance.RegisterLevel(this, _levelGoal, hintSystem);
        SpawnBots();
    }

    private void Update()
    {
        if (_levelGoal == null || timerText == null) return;

        int currentSecond = Mathf.FloorToInt(_levelGoal.CurrentTime);
        if (currentSecond != _lastDisplayedSecond)
        {
            _lastDisplayedSecond = currentSecond;
            timerText.text = _levelGoal.GetFormattedTime();
        }
    }

    #endregion

    #region Spawning

    protected virtual BotController SpawnBot(Vector3 position, Quaternion rotation, int index)
    {
        GameObject botInstance = Instantiate(botPrefab, position, rotation);
        botInstance.name = $"Bot_{index + 1}";
        return botInstance.GetComponent<BotController>();
    }

    private void SpawnBots()
    {
        for (int i = 0; i < botCount; ++i)
        {
            Vector3 spawnPos = new Vector3(
                transform.position.x,
                transform.position.y,
                transform.position.z + _currentSpawnSpace);

            _currentSpawnSpace += botSpawnSpace;

            BotController botController = SpawnBot(spawnPos, Quaternion.identity, i);
            _spawnedBots.Add(i, botController);
            botController.SetBotManager(this);
            botController.SetChestNumber(i + 1);
            botController.transform.SetParent(transform);

            CreateBotButton(i);
        }

        if (_spawnedBots.Count > 0)
            SwitchToBot(0);
    }

    private void CreateBotButton(int index)
    {
        GameObject buttonInstance = Instantiate(buttonPrefab, buttonContainer);
        buttonInstance.name = $"Button_{index + 1}";

        TextMeshProUGUI buttonText = buttonInstance.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null)
            buttonText.text = $"{index + 1}";

        int botIndex = index;
        Button btn = buttonInstance.GetComponent<Button>();
        btn.onClick.AddListener(() => SwitchToBot(botIndex));
    }

    #endregion

    #region Bot Switching

    public void SwitchToBot(int index)
    {
        if (_currentBotIndex == index) return;

        if (_currentBotIndex >= 0 && _spawnedBots.TryGetValue(_currentBotIndex, out BotController prevBot))
            prevBot.IsPossessed = false;

        _currentBotIndex = index;

        if (_spawnedBots.TryGetValue(index, out BotController activeBot))
        {
            activeBot.IsPossessed = true;
            cinemachineCamera.Target.TrackingTarget = activeBot.transform;

            CinemachineOrbitalFollow orbitalFollow = cinemachineCamera.GetComponent<CinemachineOrbitalFollow>();
            if (orbitalFollow != null)
            {
                orbitalFollow.HorizontalAxis.Value = 0f;
                orbitalFollow.VerticalAxis.Value = 20f;
            }

            cinemachineCamera.PreviousStateIsValid = false;
        }
    }

    public BotController GetBot(int index) => _spawnedBots.TryGetValue(index, out var bot) ? bot : null;

    public void SetPickupItemText(string text)
    {
        pickUpItemButtonText.text = text;
    }
    public void TogglePassItemButton(bool enable)
    {
        passItemButton.gameObject.SetActive(enable);
    }

    #endregion

    #region Info Panels

    public void ShowWrongPlacementPanel(bool show)
    {
        ShowInfoPanel(wrongItemPlacementText, show);
    }

    public void ShowHazardTouchedPanel(bool show)
    {
        ShowInfoPanel(touchedHazardArea, show);
    }

    public void ShowItemOverloadPanel(bool show)
    {
        ShowInfoPanel(itemOverloadText, show);
    }

    private void ShowInfoPanel(string text, bool show)
    {
        if (infoPanelText == null) return;

        if (show)
        {
            _activeInfoText = text;
            infoPanelText.text = text;
            infoPanelText.transform.parent.gameObject.SetActive(true);
        }
        else
        {
            if (_activeInfoText == text)
            {
                _activeInfoText = null;
                infoPanelText.transform.parent.gameObject.SetActive(false);
            }
        }
    }

    #endregion
}