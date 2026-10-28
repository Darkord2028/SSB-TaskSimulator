using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    public class LevelSelectMenu : MonoBehaviour
    {
        [Header("Tab Buttons")]
        [SerializeField] private Button easyTabButton;
        [SerializeField] private Button difficultTabButton;
        [SerializeField] private Button hardTabButton;

        [Header("Level Grids (Pages)")]
        [SerializeField] private GameObject easyGrid;
        [SerializeField] private GameObject difficultGrid;
        [SerializeField] private GameObject hardGrid;

        private void Start()
        {
            easyTabButton.onClick.AddListener(() => ShowTab(1));
            difficultTabButton.onClick.AddListener(() => ShowTab(2));
            hardTabButton.onClick.AddListener(() => ShowTab(3));
            ShowTab(1);
        }

        private void ShowTab(int worldIndex)
        {
            easyGrid.SetActive(worldIndex == 1);
            difficultGrid.SetActive(worldIndex == 2);
            hardGrid.SetActive(worldIndex == 3);

            // Optional: Add visual underline/highlight logic for the active tab here
        }
    }
}