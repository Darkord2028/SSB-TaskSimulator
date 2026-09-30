using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public class NetworkMonitor : MonoBehaviour
{
    public static NetworkMonitor Instance { get; private set; }

    public static event Action<bool> OnNetworkStatusChanged;

    private bool _isCurrentlyOnline = false;

    public bool IsOnline => _isCurrentlyOnline;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        StartCoroutine(ConnectionCheckRoutine(5f));
    }

    private IEnumerator ConnectionCheckRoutine(float intervalSeconds)
    {
        WaitForSeconds wait = new WaitForSeconds(intervalSeconds);

        while (true)
        {
            yield return StartCoroutine(CheckInternetConnection());
            yield return wait;
        }
    }

    private IEnumerator CheckInternetConnection()
    {
        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            UpdateStatus(false);
            yield break;
        }

        using (UnityWebRequest request = UnityWebRequest.Get("https://clients3.google.com/generate_204"))
        {
            request.timeout = 3;
            yield return request.SendWebRequest();

            bool success = request.result == UnityWebRequest.Result.Success;
            UpdateStatus(success);
        }
    }

    private void UpdateStatus(bool isOnline)
    {
        if (_isCurrentlyOnline != isOnline)
        {
            _isCurrentlyOnline = isOnline;
            OnNetworkStatusChanged?.Invoke(_isCurrentlyOnline);
            Debug.Log($"[NetworkMonitor] Connection state changed. Online: {_isCurrentlyOnline}");
        }
    }
}