using UnityEngine;

namespace SSB
{
    /// <summary>
    /// Communication bridge between React Native and Unity.
    /// React sends user data at app start. Unity sends results on level complete.
    /// 
    /// React Native calls:
    ///   UnitySendMessage("ReactBridge", "ReceiveUserData", "{\"userId\":\"abc\",\"displayName\":\"Player1\"}")
    /// </summary>
    public class ReactBridge : MonoBehaviour
    {
        public static ReactBridge Instance { get; private set; }

        public UserData CurrentUser { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        // Called by React Native via UnitySendMessage at app start
        public void ReceiveUserData(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            CurrentUser = JsonUtility.FromJson<UserData>(json);
            Debug.Log($"[ReactBridge] User received: {CurrentUser.displayName}");
        }

        // Called by Unity when level ends
        public void SendLevelResult(LevelResult result)
        {
            string json = JsonUtility.ToJson(result);

            #if UNITY_ANDROID && !UNITY_EDITOR
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    activity.Call("sendMessageToReact", json);
                }));
            }
            #else
            Debug.Log($"[ReactBridge → RN] {json}");
            #endif
        }
    }

    [System.Serializable]
    public class UserData
    {
        public string userId;
        public string displayName;
        // Add any other fields React sends
    }

    [System.Serializable]
    public class LevelResult
    {
        public string userId;
        public int world;
        public int level;
        public float completionTimeSeconds;
        public bool completed;
        public int hintsUsed;
    }
}