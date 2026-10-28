using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class TabItem
{
    [Tooltip("The button that triggers this tab.")]
    public Button tabButton;

    [Tooltip("The content panel to display when this tab is active.")]
    public GameObject tabContent;

    [Tooltip("Optional visual indicator (e.g., highlight, underline, active icon) to show when this tab is active.")]
    public GameObject selectedGraphic;
}

public class TabManager : MonoBehaviour
{
    [Header("Tab Configuration")]
    [SerializeField] private List<TabItem> tabs = new List<TabItem>();

    [Tooltip("The index of the tab to open on Start (0 is the first tab).")]
    [SerializeField] private int defaultTabIndex = 0;

    private void Start()
    {
        // Wire up the button click events automatically
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i; // Cache the index for the lambda closure
            if (tabs[i].tabButton != null)
            {
                tabs[i].tabButton.onClick.AddListener(() => SelectTab(index));
            }
        }

        // Initialize the default tab
        if (tabs.Count > 0)
        {
            SelectTab(defaultTabIndex);
        }
    }

    /// <summary>
    /// Activates the target tab and deactivates all others.
    /// </summary>
    public void SelectTab(int index)
    {
        if (index < 0 || index >= tabs.Count) return;

        for (int i = 0; i < tabs.Count; i++)
        {
            bool isTargetTab = (i == index);

            // Toggle the content panel
            if (tabs[i].tabContent != null)
            {
                tabs[i].tabContent.SetActive(isTargetTab);
            }

            // Toggle the optional selected graphic
            if (tabs[i].selectedGraphic != null)
            {
                tabs[i].selectedGraphic.SetActive(isTargetTab);
            }

            // Optional: Disable button interaction for the currently active tab
            if (tabs[i].tabButton != null)
            {
                tabs[i].tabButton.interactable = !isTargetTab;
            }
        }
    }
}