using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SSB
{
    public enum LoadState { Idle, FadingOut, Unloading, Loading, FadingIn }

    public class SceneLoader : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private string menuSceneName = "Menu";
        [SerializeField] private float fadeDuration = 0.4f;
        [SerializeField] private float minimumLoadTime = 2f;
        [SerializeField] private CanvasGroup transitionCanvasGroup;
        [SerializeField] private GameObject loadingIndicator;

        public LoadState State { get; private set; } = LoadState.Idle;
        public float LoadProgress { get; private set; }

        public event Action OnLoadStarted;
        public event Action OnLoadComplete;
        public event Action<string> OnLoadFailed;

        private string _currentLoadedScene;

        private void Awake()
        {
            if (transitionCanvasGroup != null)
            {
                transitionCanvasGroup.alpha = 0f;
                transitionCanvasGroup.blocksRaycasts = false;
            }

            if (loadingIndicator != null)
                loadingIndicator.SetActive(false);
        }

        public void LoadMenu()
        {
            TryStartLoad(menuSceneName);
        }

        public void LoadScene(string sceneName)
        {
            TryStartLoad(sceneName);
        }

        public void LoadLevel(LevelAddress address)
        {
            if (!address.IsValid)
            {
                OnLoadFailed?.Invoke($"Invalid level address: {address}");
                return;
            }

            TryStartLoad(address.ToSceneName());
        }

        public void LoadLevel(int world, int level)
        {
            LoadLevel(new LevelAddress(world, level));
        }

        public void UnloadCurrentLevel()
        {
            if (State != LoadState.Idle || string.IsNullOrEmpty(_currentLoadedScene)) return;

            State = LoadState.FadingOut;
            if (transitionCanvasGroup != null)
                transitionCanvasGroup.blocksRaycasts = true;

            StartCoroutine(UnloadSequence());
        }

        private bool TryStartLoad(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                OnLoadFailed?.Invoke("Scene name is empty.");
                return false;
            }

            if (State != LoadState.Idle)
            {
                OnLoadFailed?.Invoke($"Already loading. State: {State}");
                return false;
            }

            // Lock state synchronously before starting the coroutine so same-frame double clicks are ignored
            State = LoadState.FadingOut;
            if (transitionCanvasGroup != null)
                transitionCanvasGroup.blocksRaycasts = true;

            StartCoroutine(LoadSequence(sceneName));
            return true;
        }

        private IEnumerator LoadSequence(string sceneName)
        {
            State = LoadState.FadingOut;
            OnLoadStarted?.Invoke();
            SetLoadingIndicator(true);

            float loadStartTime = Time.realtimeSinceStartup;

            // Fade out
            yield return FadeCoroutine(0f, 1f);

            // Unload previous level if any
            if (!string.IsNullOrEmpty(_currentLoadedScene))
            {
                State = LoadState.Unloading;
                yield return UnloadSceneCoroutine(_currentLoadedScene);
                _currentLoadedScene = null;
            }

            // Guard against duplicate additive loads if this scene was already loaded outside SceneLoader
            Scene existingScene = SceneManager.GetSceneByName(sceneName);
            if (existingScene.isLoaded && existingScene != gameObject.scene)
            {
                State = LoadState.Unloading;
                yield return UnloadSceneCoroutine(sceneName);
            }

            // Load new scene
            State = LoadState.Loading;
            LoadProgress = 0f;

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
            if (loadOp == null)
            {
                State = LoadState.FadingIn;
                SetLoadingIndicator(false);
                yield return FadeCoroutine(1f, 0f);
                State = LoadState.Idle;
                OnLoadFailed?.Invoke($"Scene not found: {sceneName}");
                yield break;
            }

            loadOp.allowSceneActivation = false;

            while (loadOp.progress < 0.9f)
            {
                LoadProgress = loadOp.progress / 0.9f;
                yield return null;
            }

            LoadProgress = 1f;
            loadOp.allowSceneActivation = true;

            yield return new WaitUntil(() => loadOp.isDone);

            // Wait remaining time if load was too fast
            float elapsed = Time.realtimeSinceStartup - loadStartTime;
            if (elapsed < minimumLoadTime)
                yield return new WaitForSecondsRealtime(minimumLoadTime - elapsed);

            _currentLoadedScene = sceneName;
            Scene loadedScene = SceneManager.GetSceneByName(sceneName);
            if (loadedScene.IsValid() && loadedScene.isLoaded)
                SceneManager.SetActiveScene(loadedScene);

            // Fade in
            State = LoadState.FadingIn;
            SetLoadingIndicator(false);
            yield return FadeCoroutine(1f, 0f);

            State = LoadState.Idle;
            OnLoadComplete?.Invoke();
        }

        private IEnumerator UnloadSequence()
        {
            State = LoadState.FadingOut;
            yield return FadeCoroutine(0f, 1f);

            State = LoadState.Unloading;
            yield return UnloadSceneCoroutine(_currentLoadedScene);
            _currentLoadedScene = null;

            State = LoadState.FadingIn;
            yield return FadeCoroutine(1f, 0f);
            State = LoadState.Idle;
        }

        private IEnumerator UnloadSceneCoroutine(string sceneName)
        {
            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (!scene.isLoaded) yield break;

            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(scene);
            if (unloadOp != null)
                yield return unloadOp;
        }

        private IEnumerator FadeCoroutine(float from, float to)
        {
            if (transitionCanvasGroup == null) yield break;

            transitionCanvasGroup.blocksRaycasts = true;

            if (fadeDuration > 0f)
            {
                float elapsed = 0f;
                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    transitionCanvasGroup.alpha = Mathf.Lerp(from, to, elapsed / fadeDuration);
                    yield return null;
                }
            }

            transitionCanvasGroup.alpha = to;
            transitionCanvasGroup.blocksRaycasts = (to > 0.5f);
        }

        private void SetLoadingIndicator(bool active)
        {
            if (loadingIndicator != null)
                loadingIndicator.SetActive(active);
        }
    }
}