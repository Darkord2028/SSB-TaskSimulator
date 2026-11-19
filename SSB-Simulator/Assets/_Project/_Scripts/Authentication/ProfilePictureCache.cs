using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace SSB
{
    public static class ProfilePictureCache
    {
        private const string CachedUrlPrefsKey = "SSB_CachedProfilePicUrl";
        private static string CacheFilePath => Path.Combine(Application.persistentDataPath, "profile_picture_cache.img");

        private static string _cachedUrl;
        private static Sprite _cachedSprite;

        private static string _downloadingUrl;
        private static Task<Sprite> _activeDownloadTask;

        /// <summary>
        /// Fired whenever a new profile picture is uploaded or cleared.
        /// Passes null when reverted to default.
        /// </summary>
        public static event Action<Sprite> OnProfilePictureChanged;

        /// <summary>
        /// Returns the cached Sprite if the URL matches, loads it from disk if available,
        /// or downloads it from the backend without a bearer token.
        /// </summary>
        public static async Task<Sprite> GetProfilePictureAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;

            // 1. In-memory cache hit
            if (_cachedSprite != null && _cachedUrl == url)
                return _cachedSprite;

            // 2. Local disk cache hit
            if (PlayerPrefs.GetString(CachedUrlPrefsKey, "") == url && File.Exists(CacheFilePath))
            {
                try
                {
                    byte[] diskBytes = File.ReadAllBytes(CacheFilePath);
                    Sprite diskSprite = CreateSpriteFromBytes(diskBytes);
                    if (diskSprite != null)
                    {
                        _cachedUrl = url;
                        _cachedSprite = diskSprite;
                        return _cachedSprite;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ProfilePictureCache] Failed to read disk cache: {ex.Message}");
                }
            }

            // 3. Deduplicate if another UI element is already downloading this exact URL
            if (_activeDownloadTask != null && _downloadingUrl == url)
                return await _activeDownloadTask;

            _downloadingUrl = url;
            _activeDownloadTask = DownloadAndCacheAsync(url);

            try
            {
                return await _activeDownloadTask;
            }
            finally
            {
                _activeDownloadTask = null;
                _downloadingUrl = null;
            }
        }

        /// <summary>
        /// Immediately caches newly uploaded bytes under the returned URL and notifies all displays.
        /// Avoids an unnecessary download right after uploading.
        /// </summary>
        public static Sprite SaveUploadedPicture(string newUrl, byte[] imageBytes)
        {
            if (string.IsNullOrWhiteSpace(newUrl) || imageBytes == null || imageBytes.Length == 0)
                return null;

            Sprite sprite = CreateSpriteFromBytes(imageBytes);
            if (sprite == null) return null;

            WriteToDisk(newUrl, imageBytes);

            _cachedUrl = newUrl;
            _cachedSprite = sprite;

            OnProfilePictureChanged?.Invoke(_cachedSprite);
            return _cachedSprite;
        }

        /// <summary>
        /// Call this on Logout so the next account does not see the previous user's photo.
        /// </summary>
        public static void ClearCache()
        {
            _cachedUrl = null;
            _cachedSprite = null;

            PlayerPrefs.DeleteKey(CachedUrlPrefsKey);
            PlayerPrefs.Save();

            if (File.Exists(CacheFilePath))
            {
                try { File.Delete(CacheFilePath); }
                catch (Exception ex) { Debug.LogWarning($"[ProfilePictureCache] Failed to delete cache file: {ex.Message}"); }
            }

            OnProfilePictureChanged?.Invoke(null);
        }

        private static async Task<Sprite> DownloadAndCacheAsync(string url)
        {
            // GET /profile-pictures/{picture_id} is publicly readable and requires no bearer token
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                var operation = request.SendWebRequest();
                while (!operation.isDone) await Task.Yield();

                if (request.responseCode == 200)
                {
                    byte[] bytes = request.downloadHandler.data;
                    Sprite sprite = CreateSpriteFromBytes(bytes);
                    if (sprite != null)
                    {
                        WriteToDisk(url, bytes);
                        _cachedUrl = url;
                        _cachedSprite = sprite;
                        return _cachedSprite;
                    }
                }
                else
                {
                    Debug.LogWarning($"[ProfilePictureCache] Could not load profile picture ({request.responseCode}): {url}");
                }
            }

            return null;
        }

        private static void WriteToDisk(string url, byte[] bytes)
        {
            try
            {
                File.WriteAllBytes(CacheFilePath, bytes);
                PlayerPrefs.SetString(CachedUrlPrefsKey, url);
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ProfilePictureCache] Could not save cache to disk: {ex.Message}");
            }
        }

        private static Sprite CreateSpriteFromBytes(byte[] bytes)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(bytes))
            {
                UnityEngine.Object.Destroy(tex);
                return null;
            }

            return Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f
            );
        }
    }
}