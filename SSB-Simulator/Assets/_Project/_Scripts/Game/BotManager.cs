using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using SSB;

public class BotManager : MonoBehaviour
{
    [Header("Global Configuration")]
    [SerializeField] private BotManagerConfig config;

    [Header("Scene-Specific References")]
    [SerializeField] private Transform botContainer;
    [SerializeField] private CinemachineCamera introCamera;
    [SerializeField] private GameObject infoCanvas;
    [SerializeField] private GameObject levelCompletedPanel;
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private Button passItemButton;
    [SerializeField] private Button rulesPanelButton;
    [SerializeField] private TextMeshProUGUI pickUpItemButtonText;
    [SerializeField] private TextMeshProUGUI infoPanelText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private LevelGoal _levelGoal;

    private HintSystem hintSystem;

    public int CurrentBotIndex => _currentBotIndex;
    public int BotCount => config.defaultBotCount;

    private Dictionary<int, BotController> _spawnedBots = new Dictionary<int, BotController>();
    private int _currentBotIndex = -1;
    private int _lastDisplayedSecond = -1;
    private float _currentSpawnSpace;
    private string _activeInfoText;

    #region Unity Callbacks

    private void OnEnable()
    {
        _levelGoal.OnLevelComplete.AddListener(HandleLevelComplete);
    }

    private void OnDisable()
    {
        _levelGoal.OnLevelComplete.RemoveListener(HandleLevelComplete);
    }

    private void Awake()
    {
        hintSystem = GetComponent<HintSystem>();
    }

    private void Start()
    {
        if (config == null)
        {
            Debug.LogError("BotManagerConfig is missing! Please assign it in the inspector.");
            return;
        }

        hintSystem.SetTimePenalty(config.timePenaltySeconds);
        hintSystem.SetHintDuration(config.hintDuration);

        GameContext.Instance.RegisterLevel(this, _levelGoal, hintSystem);
        SpawnBots();

        if (infoCanvas != null) infoCanvas.gameObject.SetActive(true);
        if (rulesPanelButton != null)
        {
            rulesPanelButton.onClick.AddListener(HandleCinematic);
        }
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

    #region Intro Sequence

    private void HandleCinematic()
    {
        if (config.playIntroCinematic && introCamera != null)
        {
            StartCoroutine(PlayIntroSequence());
        }
        else
        {
            EndIntroSequence();
        }
    }

    private IEnumerator PlayIntroSequence()
    {
        introCamera.gameObject.SetActive(true);
        cinemachineCamera.gameObject.SetActive(false);

        CinemachineSplineDolly splineDolly = introCamera.GetComponent<CinemachineSplineDolly>();

        if (splineDolly != null)
        {
            float elapsed = 0f;
            while (elapsed < config.introDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / config.introDuration;
                splineDolly.CameraPosition = Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(config.introDuration);
        }

        EndIntroSequence();
    }

    private void EndIntroSequence()
    {
        if (introCamera != null) introCamera.gameObject.SetActive(false);
        cinemachineCamera.gameObject.SetActive(true);
        if (_spawnedBots.Count > 0) SwitchToBot(0);

        _levelGoal.EnableTimer(true);
    }

    #endregion

    #region Spawning

    protected virtual BotController SpawnBot(Vector3 position, Quaternion rotation, int index)
    {
        GameObject botInstance = Instantiate(config.botPrefab, position, rotation, botContainer);
        botInstance.name = $"Bot_{index + 1}";
        return botInstance.GetComponent<BotController>();
    }

    private void SpawnBots()
    {
        for (int i = 0; i < config.defaultBotCount; ++i)
        {
            Vector3 spawnPos = new Vector3(
                transform.position.x, transform.position.y, transform.position.z + _currentSpawnSpace);

            _currentSpawnSpace += config.botSpawnSpace;

            BotController botController = SpawnBot(spawnPos, Quaternion.identity, i);
            _spawnedBots.Add(i, botController);
            botController.SetBotManager(this);
            botController.SetChestNumber(i + 1);

            CreateBotButton(i);
        }
    }

    private void CreateBotButton(int index)
    {
        GameObject buttonInstance = Instantiate(config.buttonPrefab, buttonContainer);
        buttonInstance.name = $"Button_{index + 1}";

        TextMeshProUGUI buttonText = buttonInstance.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null) buttonText.text = $"{index + 1}";

        int botIndex = index;
        Button btn = buttonInstance.GetComponent<Button>();
        btn.onClick.AddListener(() => SwitchToBot(botIndex));
    }

    #endregion

    #region Bot Switching.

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

    public void SetPickupItemText(string text) => pickUpItemButtonText.text = text;

    public void TogglePassItemButton(bool enable) => passItemButton.gameObject.SetActive(enable);

    #endregion

    #region Level Complete

    private void HandleLevelComplete()
    {
        levelCompletedPanel.SetActive(true);
    }

    #endregion

    #region Info Panels

    public void ShowWrongPlacementPanel(bool show) => ShowInfoPanel(config.wrongItemPlacementText, show);
    public void ShowHazardTouchedPanel(bool show) => ShowInfoPanel(config.touchedHazardArea, show);
    public void ShowItemOverloadPanel(bool show) => ShowInfoPanel(config.itemOverloadText, show);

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