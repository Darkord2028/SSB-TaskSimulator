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
    [SerializeField] private Transform[] botSpawnTransform;
    [SerializeField] private CinemachineCamera introCamera;
    [SerializeField] private GameObject levelCompletedPanel;
    [SerializeField] private GameObject levelLostPanel;

    [Header("Route Selection UI")]
    [SerializeField] private GameObject routeSelectionPanel;
    [SerializeField] private Transform routeButtonContainer;

    [Header("Standard UI")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private Button passItemButton;
    [SerializeField] private TextMeshProUGUI pickUpItemButtonText;
    [SerializeField] private TextMeshProUGUI infoPanelText;
    [SerializeField] private TextMeshProUGUI timerText;
    [SerializeField] private TextMeshProUGUI timerDeductText;
    [SerializeField] private GameObject jumpPanel;
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private LevelGoal _levelGoal;

    private enum CameraSoundTrigger
    {
        OnGameplayCameraStart,
        OnIntroCameraStart
    }

    [Header("Camera Audio")]
    [SerializeField] private AudioSource cameraAudioSource;
    [SerializeField] private AudioClip cameraStartSound;
    [SerializeField] private CameraSoundTrigger cameraSoundTrigger = CameraSoundTrigger.OnGameplayCameraStart;

    [Header("Gameplay SFX Audio")]
    [Tooltip("Optional separate AudioSource for SFX. Falls back to cameraAudioSource / AudioSource on this object.")]
    [SerializeField] private AudioSource sfxAudioSource;
    [SerializeField] private float repeatSfxCooldown = 0.3f;

    private HintSystem hintSystem;
    private LevelResultReporter levelResultReporter;

    public int CurrentBotIndex => _currentBotIndex;
    public int BotCount => config.defaultBotCount;

    private Dictionary<int, BotController> _spawnedBots = new Dictionary<int, BotController>();
    private Dictionary<int, Vector3> _botSpawnPositions = new Dictionary<int, Vector3>();
    private Dictionary<int, Quaternion> _botSpawnRotations = new Dictionary<int, Quaternion>();
    private int _currentBotIndex = -1;
    private int _lastDisplayedSecond = -1;
    private string _activeInfoText;
    private float _currentSpawnSpace;

    private bool _isCinematicPlaying = false;
    private bool _pendingRouteSelection = false;
    private bool _hasLevelEnded = false;

    private float _lastInvalidPlacementSfxTime = -10f;
    private float _lastHazardSfxTime = -10f;

    #region Unity Callbacks

    private void OnEnable()
    {
        if (_levelGoal != null)
        {
            _levelGoal.OnLevelComplete += HandleLevelComplete;
            _levelGoal.OnLevelLost += HandleLevelLost;
            _levelGoal.OnRouteSelectionRequired += HandleRouteSelectionRequired;
        }

        ItemBase.OnAnyItemOverloadGameOver += HandleItemOverloadGameOver;
    }

    private void OnDisable()
    {
        if (_levelGoal != null)
        {
            _levelGoal.OnLevelComplete -= HandleLevelComplete;
            _levelGoal.OnLevelLost -= HandleLevelLost;
            _levelGoal.OnRouteSelectionRequired -= HandleRouteSelectionRequired;
        }

        ItemBase.OnAnyItemOverloadGameOver -= HandleItemOverloadGameOver;
    }

    private void Awake()
    {
        hintSystem = GetComponent<HintSystem>();
        levelResultReporter = GetComponent<LevelResultReporter>();

        if (cameraAudioSource == null)
            cameraAudioSource = GetComponent<AudioSource>();

        if (sfxAudioSource == null)
            sfxAudioSource = cameraAudioSource != null ? cameraAudioSource : GetComponent<AudioSource>();
    }

    private void Start()
    {
        if (config == null) return;

        hintSystem.SetTimePenalty(config.timePenaltySeconds);
        hintSystem.SetHintDuration(config.hintDuration);

        _levelGoal.SetLevelReporterToItem(levelResultReporter);

        // Pass UI References directly to LevelGoal
        _levelGoal.SetTimerText(timerText);
        _levelGoal.SetTimerDeductText(timerDeductText);

        if (_levelGoal != null)
        {
            _levelGoal.EnableTimer(false);
            _levelGoal.SetTotalBotRequired(config.defaultBotCount);

            if (levelResultReporter.GetLevel() >= 20)
            {
                _levelGoal.SetTotalTime(config.hardTime);
            }
            else if (levelResultReporter.GetLevel() > 10)
            {
                _levelGoal.SetTotalTime(config.mediumTime);
            }
            else
            {
                _levelGoal.SetTotalTime(config.easyTime);
            }
        }

        GameContext.Instance.RegisterLevel(this, _levelGoal, hintSystem);
        SpawnBots();

        CinemachineInputAxisController cinemachineInputAxisController = cinemachineCamera.GetComponent<CinemachineInputAxisController>();
        if (cinemachineInputAxisController != null && cinemachineInputAxisController.Controllers.Count >= 2)
        {
            var xCtrl = cinemachineInputAxisController.Controllers[0];
            var yCtrl = cinemachineInputAxisController.Controllers[1];

#if UNITY_EDITOR
            // These values are ONLY applied when hitting Play inside the Unity Editor.
            // (You will need to add editorXGain and editorYGain to your config class)
            xCtrl.Input.Gain = config.xGain_Editor;
            yCtrl.Input.Gain = config.yGain_Editor;
#else
    // These values are ONLY applied in the final build (e.g., on Android/iOS/PC)
    xCtrl.Input.Gain = config.xGain;
    yCtrl.Input.Gain = config.yGain;
#endif

            // Reassign the modified structs back to the controller array
            cinemachineInputAxisController.Controllers[0] = xCtrl;
            cinemachineInputAxisController.Controllers[1] = yCtrl;
        }

        HandleCinematic();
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
            if (_levelGoal != null) _levelGoal.EnableTimer(false);
            StartCoroutine(PlayIntroSequence());
        }
        else
        {
            EndIntroSequence();
        }
    }

    private IEnumerator PlayIntroSequence()
    {
        _isCinematicPlaying = true;

        if (routeSelectionPanel != null && routeSelectionPanel.activeSelf)
        {
            _pendingRouteSelection = true;
            routeSelectionPanel.SetActive(false);
        }

        introCamera.gameObject.SetActive(true);
        cinemachineCamera.gameObject.SetActive(true);

        introCamera.Priority = 100;
        cinemachineCamera.Priority = 0;

        if (cameraSoundTrigger == CameraSoundTrigger.OnIntroCameraStart)
            PlayCameraStartSound();

        yield return null;
        if (_levelGoal != null) _levelGoal.EnableTimer(false);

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

            splineDolly.CameraPosition = 1f;
        }
        else
        {
            yield return new WaitForSeconds(config.introDuration);
        }

        if (_spawnedBots.Count > 0) SwitchToBot(0, false);

        cinemachineCamera.Priority = 100;
        if (introCamera != null) introCamera.Priority = 0;

        if (cameraSoundTrigger == CameraSoundTrigger.OnGameplayCameraStart)
            PlayCameraStartSound();

        float blendTime = 2.0f;
        var brain = Camera.main.GetComponent<CinemachineBrain>();
        if (brain != null)
        {
            blendTime = brain.DefaultBlend.Time;
        }

        yield return new WaitForSeconds(blendTime);

        if (introCamera != null) introCamera.gameObject.SetActive(false);

        _isCinematicPlaying = false;
        ExecuteGameplayActivation();
    }

    private void EndIntroSequence()
    {
        _isCinematicPlaying = false;

        cinemachineCamera.gameObject.SetActive(true);
        cinemachineCamera.Priority = 100;

        if (introCamera != null)
        {
            introCamera.Priority = 0;
            introCamera.gameObject.SetActive(false);
        }

        if (cameraSoundTrigger == CameraSoundTrigger.OnGameplayCameraStart)
            PlayCameraStartSound();

        ExecuteGameplayActivation();
    }

    private void PlayCameraStartSound()
    {
        if (cameraAudioSource == null || cameraStartSound == null) return;

        cameraAudioSource.Stop();
        cameraAudioSource.clip = cameraStartSound;
        cameraAudioSource.Play();
    }

    private void ExecuteGameplayActivation()
    {
        jumpPanel.SetActive(false);
        if (_pendingRouteSelection)
        {
            _pendingRouteSelection = false;
            ShowRouteSelectionUI();
        }
        else
        {
            if (_spawnedBots.Count > 0 && CurrentBotIndex == -1) SwitchToBot(0, true);
            _levelGoal.EnableTimer(true);
        }
    }

    #endregion

    #region Multi-Route Selection

    private void HandleRouteSelectionRequired()
    {
        if (_isCinematicPlaying)
            _pendingRouteSelection = true;
        else
            ShowRouteSelectionUI();
    }

    private void ShowRouteSelectionUI()
    {
        if (routeSelectionPanel == null) return;

        routeSelectionPanel.SetActive(true);

        foreach (Transform child in routeButtonContainer)
        {
            Destroy(child.gameObject);
        }

        List<StructureRoute> routes = _levelGoal.GetAvailableRoutes();

        for (int i = 0; i < routes.Count; i++)
        {
            if (routes[i].IsCompleted) continue;

            int routeIndex = i;
            GameObject btnObj = Instantiate(config.structureButtonPrefab, routeButtonContainer);

            TextMeshProUGUI btnText = btnObj.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null) btnText.text = routes[i].RouteName;

            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => OnRouteButtonClicked(routeIndex));
        }
    }

    private void OnRouteButtonClicked(int routeIndex)
    {
        if (routeSelectionPanel != null) routeSelectionPanel.SetActive(false);

        _levelGoal.SelectRoute(routeIndex);

        if (_currentBotIndex == -1 && _spawnedBots.Count > 0)
        {
            SwitchToBot(0);
        }

        if (_levelGoal != null)
        {
            _levelGoal.EnableTimer(true);
        }
    }

    #endregion

    #region Spawning

    protected virtual BotController SpawnBot(Vector3 position, Quaternion rotation, int index)
    {
        GameObject botPrefab = config.botMalePrefab;

        if (GameContext.Instance != null && GameContext.Instance.IsMale)
        {
            botPrefab = config.botMalePrefab;
        }
        else
        {
            botPrefab = config.botFemalePrefab;
        }

        GameObject botInstance = Instantiate(botPrefab, position, rotation, botContainer);
        botInstance.name = $"Bot_{index + 1}";
        return botInstance.GetComponent<BotController>();
    }

    private void SpawnBots()
    {
        for (int i = 0; i < config.defaultBotCount; ++i)
        {
            Vector3 spawnPos = new Vector3(botSpawnTransform[i].position.x, botSpawnTransform[i].position.y, botSpawnTransform[i].position.z);
            _currentSpawnSpace += config.botSpawnSpace;

            BotController botController = SpawnBot(spawnPos, botSpawnTransform[i].rotation, i);
            _spawnedBots.Add(i, botController);

            _botSpawnPositions.Add(i, spawnPos);
            _botSpawnRotations.Add(i, botSpawnTransform[i].rotation);

            botController.SetBotManager(this);
            botController.SetChestNumber(i + 1);

            CreateBotButton(i);
        }
    }

    private void CreateBotButton(int index)
    {
        GameObject buttonInstance = Instantiate(config.botButtonPrefab, buttonContainer);
        buttonInstance.name = $"Button_{index + 1}";

        TextMeshProUGUI buttonText = buttonInstance.GetComponentInChildren<TextMeshProUGUI>();
        if (buttonText != null) buttonText.text = $"{index + 1}";

        int botIndex = index;
        Button btn = buttonInstance.GetComponent<Button>();
        btn.onClick.AddListener(() => SwitchToBot(botIndex, true));
    }

    #endregion

    #region Bot Switching

    public void SwitchToBot(int index, bool snapCamera = true)
    {
        if (_currentBotIndex == index) return;

        if (_currentBotIndex >= 0 && _spawnedBots.TryGetValue(_currentBotIndex, out BotController prevBot))
            prevBot.IsPossessed = false;

        _currentBotIndex = index;

        if (_spawnedBots.TryGetValue(index, out BotController activeBot))
        {
            activeBot.IsPossessed = true;
            activeBot.RefreshUI();
            cinemachineCamera.Target.TrackingTarget = activeBot.transform;

            CinemachineOrbitalFollow orbitalFollow = cinemachineCamera.GetComponent<CinemachineOrbitalFollow>();
            if (orbitalFollow != null)
            {
                orbitalFollow.HorizontalAxis.Value = 0f;
                orbitalFollow.VerticalAxis.Value = 20f;
            }

            if (snapCamera && cinemachineCamera != null)
            {
                cinemachineCamera.PreviousStateIsValid = false;
            }
        }
    }

    public void ResetBotsToSpawn()
    {
        foreach (var kvp in _spawnedBots)
        {
            int index = kvp.Key;
            BotController bot = kvp.Value;

            if (bot.ItemHandler != null) bot.ItemHandler.ForceDropItem();

            CharacterController cc = bot.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            bot.transform.position = _botSpawnPositions[index];
            bot.transform.rotation = _botSpawnRotations[index];

            bot.ResetSafePosition();

            if (cc != null) cc.enabled = true;
        }

        SwitchToBot(0, true);
    }

    public BotController GetBot(int index) => _spawnedBots.TryGetValue(index, out var bot) ? bot : null;
    public LevelGoal GetLevelGoal() { return _levelGoal; }
    public void SetPickupItemText(string text) => pickUpItemButtonText.text = text;
    public void TogglePassItemButton(bool enable) => passItemButton.gameObject.SetActive(enable);

    public void SetDropButtonText(string text)
    {
        if (pickUpItemButtonText != null)
            pickUpItemButtonText.text = text;
    }

    #endregion

    #region Level Complete & Info Panels

    private void HandleLevelComplete()
    {
        if (_hasLevelEnded) return;
        _hasLevelEnded = true;

        ShowItemOverloadPanel(false);
        cameraAudioSource?.Stop();

        if (config != null)
            PlaySfx(config.levelCompleteSound);

        if (levelCompletedPanel != null)
            levelCompletedPanel.SetActive(true);
    }

    private void HandleLevelLost()
    {
        if (_hasLevelEnded) return;
        _hasLevelEnded = true;

        if (_levelGoal != null)
            _levelGoal.EnableTimer(false);

        ShowItemOverloadPanel(false);
        cameraAudioSource?.Stop();

        if (config != null)
            PlaySfx(config.levelFailedSound);

        if (_currentBotIndex >= 0 && _spawnedBots.TryGetValue(_currentBotIndex, out BotController activeBot))
            activeBot.IsPossessed = false;

        if (levelLostPanel != null)
            levelLostPanel.SetActive(true);
    }

    private void HandleItemOverloadGameOver(ItemBase overloadedItem)
    {
        TriggerOverloadGameOver();
    }

    public void TriggerOverloadGameOver()
    {
        if (_hasLevelEnded || _isCinematicPlaying) return;

        Debug.Log("[BotManager] Level lost due to item weight overload.");
        HandleLevelLost();
    }

    public void ShowWrongPlacementPanel(bool show)
    {
        if (show && config != null && Time.unscaledTime - _lastInvalidPlacementSfxTime >= repeatSfxCooldown)
        {
            _lastInvalidPlacementSfxTime = Time.unscaledTime;
            PlaySfx(config.invalidPlacementSound);
        }

        ShowInfoPanel(config.wrongItemPlacementText, show);
    }

    public void ShowHazardTouchedPanel(bool show)
    {
        if (show && config != null && Time.unscaledTime - _lastHazardSfxTime >= repeatSfxCooldown)
        {
            _lastHazardSfxTime = Time.unscaledTime;
            PlaySfx(config.hazardTouchedSound);
        }

        ShowInfoPanel(config.touchedHazardArea, show);
    }

    public void ShowItemOverloadPanel(bool show) => ShowInfoPanel(config.itemOverloadText, show);

    private void PlaySfx(AudioClip clip)
    {
        if (sfxAudioSource == null || clip == null) return;
        sfxAudioSource.PlayOneShot(clip);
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

    #region Public API

    public void DeductTime()
    {
        _levelGoal.DeductTime(config.wrongPlacementTimePenalty);
    }

    #endregion
}