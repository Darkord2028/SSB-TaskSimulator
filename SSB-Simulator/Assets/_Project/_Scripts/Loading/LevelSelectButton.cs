using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    [RequireComponent(typeof(Button))]
    public class LevelSelectButton : MonoBehaviour
    {
        [SerializeField] private int world;
        [SerializeField] private int level;

        private void Start()
        {
            GetComponent<Button>().onClick.AddListener(OnClick);
        }

        private void OnClick()
        {
            GameContext.Instance.SceneLoader.LoadLevel(world, level);
        }
    }
}