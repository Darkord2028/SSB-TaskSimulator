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
    [SerializeField] private TextMeshProUGUI infoPanelText;
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Text Info")]
    [TextArea]
    [SerializeField] private string wrongItemPlacementText;
    [TextArea]
    [SerializeField] private string touchedHazardArea;
    [TextArea]
    [SerializeField] private string itemOverloadText;

    [Header("Camera Config")]
    [SerializeField] private CinemachineCamera cinemachineCamera;

    [Header("References")]
    [SerializeField] private LevelGoal _levelGoal;

    private Dictionary<int, BotController> _spawnedBots = new Dictionary<int, BotController>();
    private float currentSpawnSpace;

    private void Start()
    {
        SpawnBots();
    }

    private void Update()
    {
        timerText.text = _levelGoal.GetFormattedTime();
    }

    private void SpawnBots()
    {
        for (int i = 0; i < botCount; ++i)
        {
            Vector3 spawnPos = new Vector3(transform.position.x, transform.position.y, transform.position.z + currentSpawnSpace);

            currentSpawnSpace += botSpawnSpace;

            GameObject botInstance = Instantiate(botPrefab, spawnPos, Quaternion.identity);
            botInstance.name = $"Bot_{i + 1}";

            BotController botController = botInstance.GetComponent<BotController>();
            _spawnedBots.Add(i, botController);
            botController.SetBotManager(this);

            GameObject buttonInstance = Instantiate(buttonPrefab, buttonContainer);
            buttonInstance.name = $"Button_{i + 1}";

            botController.SetChestNumber(i + 1);

            TextMeshProUGUI buttonText = buttonInstance.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = $"{i + 1}";
            }

            int botIndex = i;
            Button btn = buttonInstance.GetComponent<Button>();
            btn.onClick.AddListener(() => SwitchToBot(botIndex));
        }

        if (_spawnedBots.Count > 0)
        {
            SwitchToBot(0);
        }
    }

    private void SwitchToBot(int index)
    {
        foreach (KeyValuePair<int, BotController> kvp in _spawnedBots)
        {
            bool isTargetBot = (kvp.Key == index);
            kvp.Value.IsPossessed = isTargetBot;
        }

        if (_spawnedBots.TryGetValue(index, out BotController activeBot))
        {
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

    public void ShowWrongPlacementPanel(bool show)
    {
        infoPanelText.text = wrongItemPlacementText;
        infoPanelText.transform.parent.gameObject.SetActive(show);
    }

    public void ShowHazardTouchedPanel(bool show)
    {
        infoPanelText.text = touchedHazardArea;
        infoPanelText.transform.parent.gameObject.SetActive(show);
    }

    public void ShowItemOverloadPanel(bool show)
    {
        infoPanelText.text = itemOverloadText;
        infoPanelText.transform.parent.gameObject.SetActive(show);
    }
}