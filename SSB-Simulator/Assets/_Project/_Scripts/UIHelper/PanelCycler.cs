using UnityEngine;
using UnityEngine.UI;

public class PanelCycler : MonoBehaviour
{
    [Header("Panels")]
    [Tooltip("Drag all the panels you want to cycle through here, in sequential order.")]
    [SerializeField] private GameObject[] panels;

    [Header("Audio")]
    [Tooltip("AudioSource on this GameObject (auto-assigned if left empty).")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("Match each AudioClip index to its corresponding panel index. Leave empty if a panel has no sound.")]
    [SerializeField] private AudioClip[] panelSounds;
    [SerializeField] private bool playSoundOnStart = true;

    [Header("Controls")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;

    [Header("Settings")]
    [Tooltip("If true, clicking Next on the last panel goes back to the first. If false, the button disables at the end.")]
    [SerializeField] private bool loopCycling = true;

    private int _currentIndex = 0;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        if (panels == null || panels.Length == 0)
        {
            Debug.LogWarning("[PanelCycler] No panels assigned in the Inspector!");
            return;
        }

        // Automatically wire up the button clicks
        if (nextButton != null) nextButton.onClick.AddListener(NextPanel);
        if (previousButton != null) previousButton.onClick.AddListener(PreviousPanel);

        // Force the UI to show only the starting panel on boot
        UpdatePanels(_currentIndex, playSoundOnStart);
    }

    private void OnDisable()
    {
        if (audioSource != null)
            audioSource.Stop();
    }

    private void OnDestroy()
    {
        if (nextButton != null) nextButton.onClick.RemoveListener(NextPanel);
        if (previousButton != null) previousButton.onClick.RemoveListener(PreviousPanel);
    }

    public void NextPanel()
    {
        if (panels == null || panels.Length == 0) return;

        int nextIndex = _currentIndex;

        if (loopCycling)
        {
            // Wraps around to 0 if we exceed the array length
            nextIndex = (_currentIndex + 1) % panels.Length;
        }
        else if (_currentIndex < panels.Length - 1)
        {
            // Stops at the end
            nextIndex++;
        }

        if (nextIndex == _currentIndex && panels.Length > 1) return;

        _currentIndex = nextIndex;
        UpdatePanels(_currentIndex, true);
    }

    public void PreviousPanel()
    {
        if (panels == null || panels.Length == 0) return;

        int prevIndex = _currentIndex;

        if (loopCycling)
        {
            // Wraps around to the last index if we go below 0
            prevIndex = (_currentIndex - 1 + panels.Length) % panels.Length;
        }
        else if (_currentIndex > 0)
        {
            // Stops at the beginning
            prevIndex--;
        }

        if (prevIndex == _currentIndex && panels.Length > 1) return;

        _currentIndex = prevIndex;
        UpdatePanels(_currentIndex, true);
    }

    private void UpdatePanels(int targetIndex, bool playSound)
    {
        // Loop through the array and turn on ONLY the target panel
        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
            {
                panels[i].SetActive(i == targetIndex);
            }
        }

        if (playSound)
        {
            PlayPanelSound(targetIndex);
        }

        UpdateButtonInteractability();
    }

    private void PlayPanelSound(int targetIndex)
    {
        if (audioSource == null) return;

        // Stop previous panel's audio so clips/voiceovers don't overlap
        audioSource.Stop();

        if (panelSounds != null && targetIndex >= 0 && targetIndex < panelSounds.Length && panelSounds[targetIndex] != null)
        {
            audioSource.clip = panelSounds[targetIndex];
            audioSource.Play();
        }
    }

    private void UpdateButtonInteractability()
    {
        // If we are looping, buttons should never be disabled
        if (loopCycling) return;

        if (previousButton != null)
            previousButton.interactable = (_currentIndex > 0);

        if (nextButton != null)
            nextButton.interactable = (_currentIndex < panels.Length - 1);
    }
}