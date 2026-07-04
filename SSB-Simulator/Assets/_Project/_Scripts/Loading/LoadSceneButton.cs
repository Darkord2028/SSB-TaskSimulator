using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    [RequireComponent(typeof(Button))]
    public class LevelSceneButton : MonoBehaviour
    {
        [SerializeField] private string sceneName;

        private void Start()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            GameContext.Instance.SceneLoader.LoadScene(sceneName);
        }
    }
}