using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SSB
{
    public enum LoadState
    {
        Idle,
        FadingOut,
        Unloading,
        Loading,
        FadingIn
    }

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
        private Coroutine _activeLoadCoroutine;

        private void Awake()
        {
            if (transitionCanvasGroup != null)
            {
                transitionCanvasGroup.alpha = 0f;
                transitionCanvasGroup.blocksRaycasts = false;
            }

            SetLoadingIndicator(false);
        }

        public void LoadMenu()
        {
            if (State != LoadState.Idle)
                return;

            StartLoad(menuSceneName);
        }

        public void LoadScene(string sceneName)
{
    if (State != LoadState.Idle)
    {
        Debug.LogWarning(
            $"[SceneLoader] Already loading. State: {State}"
        );
        return;
    }

    if (string.IsNullOrWhiteSpace(sceneName))
    {
        Debug.LogError("[SceneLoader] Scene name is empty.");
        return;
    }

    Scene targetScene = SceneManager.GetSceneByName(sceneName);

    if (targetScene.IsValid() && targetScene.isLoaded)
    {
        Debug.LogWarning(
            $"[SceneLoader] Scene '{sceneName}' is already loaded."
        );
        return;
    }

    StartLoad(sceneName);
}

        public void LoadLevel(LevelAddress address)
        {
            if (!address.IsValid)
            {
                OnLoadFailed?.Invoke($"Invalid level address: {address}");
                return;
            }

            if (State != LoadState.Idle)
            {
                OnLoadFailed?.Invoke($"Already loading. State: {State}");
                return;
            }

            StartLoad(address.ToSceneName());
        }

        public void LoadLevel(int world, int level)
        {
            LoadLevel(new LevelAddress(world, level));
        }

        public void UnloadCurrentLevel()
        {
            if (State != LoadState.Idle ||
                string.IsNullOrEmpty(_currentLoadedScene))
            {
                return;
            }

            _activeLoadCoroutine = StartCoroutine(UnloadSequence());
        }

        private void StartLoad(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName))
            {
                OnLoadFailed?.Invoke("Scene name is empty.");
                return;
            }

            _activeLoadCoroutine = StartCoroutine(LoadSequence(sceneName));
        }


private IEnumerator LoadSequence(string sceneName)
{
    // Do not load a scene that is already loaded.
    Scene targetScene = SceneManager.GetSceneByName(sceneName);

    if (targetScene.IsValid() && targetScene.isLoaded)
    {
        Debug.LogWarning(
            $"[SceneLoader] Scene '{sceneName}' is already loaded. " +
            "Skipping duplicate load."
        );

        State = LoadState.Idle;
        _activeLoadCoroutine = null;
        yield break;
    }

    State = LoadState.FadingOut;
    OnLoadStarted?.Invoke();
    SetLoadingIndicator(true);

    float loadStartTime = Time.realtimeSinceStartup;

    yield return FadeCoroutine(0f, 1f);

    if (!string.IsNullOrEmpty(_currentLoadedScene))
    {
        State = LoadState.Unloading;

        yield return UnloadSceneCoroutine(_currentLoadedScene);

        _currentLoadedScene = null;
    }

    State = LoadState.Loading;
    LoadProgress = 0f;

    AsyncOperation loadOperation =
        SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Additive
        );

    if (loadOperation == null)
    {
        SetLoadingIndicator(false);
        yield return FadeCoroutine(1f, 0f);

        State = LoadState.Idle;
        _activeLoadCoroutine = null;

        OnLoadFailed?.Invoke(
            $"Could not start loading scene: {sceneName}"
        );

        yield break;
    }

    loadOperation.allowSceneActivation = false;

    while (loadOperation.progress < 0.9f)
    {
        LoadProgress = loadOperation.progress / 0.9f;
        yield return null;
    }

    LoadProgress = 1f;
    loadOperation.allowSceneActivation = true;

    yield return new WaitUntil(() => loadOperation.isDone);

    float elapsed = Time.realtimeSinceStartup - loadStartTime;

    if (elapsed < minimumLoadTime)
    {
        yield return new WaitForSecondsRealtime(
            minimumLoadTime - elapsed
        );
    }

    _currentLoadedScene = sceneName;

    Scene loadedScene = SceneManager.GetSceneByName(sceneName);

    if (loadedScene.IsValid() && loadedScene.isLoaded)
    {
        SceneManager.SetActiveScene(loadedScene);
    }

    State = LoadState.FadingIn;
    SetLoadingIndicator(false);

    yield return FadeCoroutine(1f, 0f);

    State = LoadState.Idle;
    _activeLoadCoroutine = null;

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
            _activeLoadCoroutine = null;
        }

        private IEnumerator UnloadSceneCoroutine(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                yield break;

            Scene scene = SceneManager.GetSceneByName(sceneName);

            if (!scene.IsValid() || !scene.isLoaded)
                yield break;

            AsyncOperation unloadOperation =
                SceneManager.UnloadSceneAsync(scene);

            if (unloadOperation != null)
                yield return unloadOperation;
        }

        private IEnumerator FadeCoroutine(float from, float to)
        {
            // Unity objects can become destroyed during scene changes.
            if (transitionCanvasGroup == null)
            {
                Debug.LogWarning(
                    "[SceneLoader] Transition CanvasGroup is missing " +
                    "or destroyed. Skipping fade animation."
                );

                yield break;
            }

            CanvasGroup canvas = transitionCanvasGroup;

            canvas.blocksRaycasts = true;

            float duration = Mathf.Max(0f, fadeDuration);

            if (duration <= 0f)
            {
                if (canvas != null)
                {
                    canvas.alpha = to;
                    canvas.blocksRaycasts = to > 0.5f;
                }

                yield break;
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                // Check again on every frame because the scene
                // containing the CanvasGroup may have been unloaded.
                if (canvas == null)
                {
                    Debug.LogWarning(
                        "[SceneLoader] CanvasGroup was destroyed " +
                        "during the fade. Stopping the fade safely."
                    );

                    yield break;
                }

                elapsed += Time.unscaledDeltaTime;

                canvas.alpha = Mathf.Lerp(
                    from,
                    to,
                    Mathf.Clamp01(elapsed / duration)
                );

                yield return null;
            }

            // Check after the final yield as well.
            if (canvas != null)
            {
                canvas.alpha = to;
                canvas.blocksRaycasts = to > 0.5f;
            }
        }

        private void SetLoadingIndicator(bool active)
        {
            if (loadingIndicator != null)
            {
                loadingIndicator.SetActive(active);
            }
        }
    }
}
