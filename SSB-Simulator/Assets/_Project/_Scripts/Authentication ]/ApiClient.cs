using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class APIClient : MonoBehaviour
{
    public static APIClient Instance { get; private set; }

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

    public IEnumerator Post(
        string endpoint,
        string jsonBody,
        Action<bool, long, string> callback,
        string bearerToken = null)
    {
        string url = APIConfig.BuildURL(endpoint);

        using (UnityWebRequest request =
               new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
        {
            byte[] body = Encoding.UTF8.GetBytes(
                string.IsNullOrEmpty(jsonBody) ? "{}" : jsonBody);

            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.SetRequestHeader(
                "Accept", "application/json");

            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                request.SetRequestHeader(
                    "Authorization", "Bearer " + bearerToken);
            }

            yield return request.SendWebRequest();

            long statusCode = request.responseCode;

            string response =
                request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

            bool success =
                request.result == UnityWebRequest.Result.Success &&
                statusCode >= 200 &&
                statusCode < 300;

            Debug.Log(
                $"[APIClient] POST {url} | HTTP {statusCode}");

            if (!success)
            {
                Debug.LogWarning(
                    $"[APIClient] Request failed. " +
                    $"Result: {request.result}, " +
                    $"HTTP: {statusCode}, " +
                    $"Error: {request.error}, " +
                    $"Response: {response}");
            }

            callback?.Invoke(success, statusCode, response);
        }
    }

    public IEnumerator Get(
        string endpoint,
        Action<bool, long, string> callback,
        string bearerToken = null)
    {
        string url = APIConfig.BuildURL(endpoint);

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader(
                "Accept", "application/json");

            if (!string.IsNullOrWhiteSpace(bearerToken))
            {
                request.SetRequestHeader(
                    "Authorization", "Bearer " + bearerToken);
            }

            yield return request.SendWebRequest();

            long statusCode = request.responseCode;

            string response =
                request.downloadHandler != null
                    ? request.downloadHandler.text
                    : string.Empty;

            bool success =
                request.result == UnityWebRequest.Result.Success &&
                statusCode >= 200 &&
                statusCode < 300;

            Debug.Log(
                $"[APIClient] GET {url} | HTTP {statusCode}");

            if (!success)
            {
                Debug.LogWarning(
                    $"[APIClient] Request failed. " +
                    $"Result: {request.result}, " +
                    $"HTTP: {statusCode}, " +
                    $"Error: {request.error}, " +
                    $"Response: {response}");
            }

            callback?.Invoke(success, statusCode, response);
        }
    }
}