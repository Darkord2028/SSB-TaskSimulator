using UnityEngine;
using UnityEngine.UI;

public class PanelCycler : MonoBehaviour
{
    [Header("Panels")]
    [Tooltip("Drag all the panels you want to cycle through here, in sequential order.")]
    [SerializeField] private GameObject[] panels;

    [Header("Controls")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;

    [Header("Settings")]
    [Tooltip("If true, clicking Next on the last panel goes back to the first. If false, the button disables at the end.")]
    [SerializeField] private bool loopCycling = true;

    private int _currentIndex = 0;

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
        UpdatePanels(_currentIndex);
    }

    public void NextPanel()
    {
        if (loopCycling)
        {
            // Wraps around to 0 if we exceed the array length
            _currentIndex = (_currentIndex + 1) % panels.Length;
        }
        else
        {
            // Stops at the end
            if (_currentIndex < panels.Length - 1) _currentIndex++;
        }

        UpdatePanels(_currentIndex);
    }

    public void PreviousPanel()
    {
        if (loopCycling)
        {
            // Wraps around to the last index if we go below 0
            _currentIndex = (_currentIndex - 1 + panels.Length) % panels.Length;
        }
        else
        {
            // Stops at the beginning
            if (_currentIndex > 0) _currentIndex--;
        }

        UpdatePanels(_currentIndex);
    }

    private void UpdatePanels(int targetIndex)
    {
        // Loop through the array and turn on ONLY the target panel
        for (int i = 0; i < panels.Length; i++)
        {
            if (panels[i] != null)
            {
                panels[i].SetActive(i == targetIndex);
            }
        }

        UpdateButtonInteractability();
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