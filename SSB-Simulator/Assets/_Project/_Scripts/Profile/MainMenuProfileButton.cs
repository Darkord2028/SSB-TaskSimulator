using UnityEngine;
using UnityEngine.SceneManagement;
using SSB;

public class MainMenuProfileButton : MonoBehaviour
{
    [SerializeField] private string profileSceneName = "ProfileScene";

    public void OpenProfile()
    {
        if (GameContext.Instance != null && GameContext.Instance.SceneLoader != null)
            GameContext.Instance.SceneLoader.LoadScene(profileSceneName);
        else
            SceneManager.LoadScene(profileSceneName);
    }
}
