using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public static class ApiClient {
    public static IEnumerator Send(string method, string path, string jsonBody, bool auth, Action<long,string> done) {
        string url = ApiConfig.BaseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
        using (var req = new UnityWebRequest(url, method)) {
            if (method != UnityWebRequest.kHttpVerbGET) {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(string.IsNullOrEmpty(jsonBody) ? "{}" : jsonBody));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Accept", "application/json");
            if (auth) {
                if (string.IsNullOrWhiteSpace(ApiSession.Token)) { done?.Invoke(0, "Missing API token. Sign in first."); yield break; }
                req.SetRequestHeader("Authorization", "Bearer " + ApiSession.Token);
            }
            yield return req.SendWebRequest();
            long code = req.responseCode;
            string response = req.downloadHandler != null ? req.downloadHandler.text : "";
            if (code == 401) Debug.LogWarning("API token expired/invalid. Return player to login.");
            done?.Invoke(code, response);
        }
    }
}
