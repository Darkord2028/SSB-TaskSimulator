using System;
using System.Collections.Generic;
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

        // Shared in-memory cache keyed by URL (used by both the local player and leaderboard rows)
        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Task<Sprite>> _inFlightDownloads = new Dictionary<string, Task<Sprite>>();

        private static string _localPlayerUrl;

        /// <summary>
        /// Fired whenever the logged-in player's profile picture is uploaded or cleared.
        /// </summary>
        public static event Action<Sprite> OnProfilePictureChanged;

        /// <summary>
        /// Gets the logged-in player's profile picture (checks memory -> local disk -> network).
        /// </summary>
        public static async Task<Sprite> GetProfilePictureAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return null;

            // 1. In-memory cache hit
            if (_spriteCache.TryGetValue(url, out Sprite cached) && cached != null)
            {
                _localPlayerUrl = url;
                return cached;
            }

            // 2. Local disk cache hit
            if (PlayerPrefs.GetString(CachedUrlPrefsKey, "") == url && File.Exists(CacheFilePath))
            {
                try
                {
                    byte[] diskBytes = File.ReadAllBytes(CacheFilePath);
                    Sprite diskSprite = CreateSpriteFromBytes(diskBytes);
                    if (diskSprite != null)
                    {
                        _localPlayerUrl = url;
                        _spriteCache[url] = diskSprite;
                        return diskSprite;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ProfilePictureCache] Failed to read disk cache: {ex.Message}");
                }
            }

            // 3. Download and persist to disk for the local player
            Sprite downloaded = await DownloadWithDeduplicationAsync(url, saveToLocalDisk: true);
            if (downloaded != null)
                _localPlayerUrl = url;

            return downloaded;
        }

        /// <summary>
        /// Gets any player's avatar for leaderboard rows (checks memory -> network).
        /// Does not overwrite the local player's disk cache.
        /// </summary>
        public static Task<Sprite> GetLeaderboardAvatarAsync(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return Task.FromResult<Sprite>(null);

            if (_spriteCache.TryGetValue(url, out Sprite cached) && cached != null)
                return Task.FromResult(cached);

            return DownloadWithDeduplicationAsync(url, saveToLocalDisk: false);
        }

        /// <summary>
        /// Immediately caches newly uploaded bytes under the returned URL and notifies all displays.
        /// </summary>
        public static Sprite SaveUploadedPicture(string newUrl, byte[] imageBytes)
        {
            if (string.IsNullOrWhiteSpace(newUrl) || imageBytes == null || imageBytes.Length == 0)
                return null;

            Sprite sprite = CreateSpriteFromBytes(imageBytes);
            if (sprite == null) return null;

            WriteToDisk(newUrl, imageBytes);

            _localPlayerUrl = newUrl;
            _spriteCache[newUrl] = sprite;

            OnProfilePictureChanged?.Invoke(sprite);
            return sprite;
        }

        /// <summary>
        /// Clears all cached sprites and deletes the local disk file. Call on Logout.
        /// </summary>
        public static void ClearCache()
        {
            _localPlayerUrl = null;
            _spriteCache.Clear();

            PlayerPrefs.DeleteKey(CachedUrlPrefsKey);
            PlayerPrefs.Save();

            if (File.Exists(CacheFilePath))
            {
                try { File.Delete(CacheFilePath); }
                catch (Exception ex) { Debug.LogWarning($"[ProfilePictureCache] Failed to delete cache file: {ex.Message}"); }
            }

            OnProfilePictureChanged?.Invoke(null);
        }

        /// <summary>
        /// Optional: frees memory for other players' leaderboard avatars when closing the leaderboard screen,
        /// while preserving the logged-in player's avatar.
        /// </summary>
        public static void ClearOtherPlayerAvatars()
        {
            var keysToRemove = new List<string>();
            foreach (var kvp in _spriteCache)
            {
                if (kvp.Key != _localPlayerUrl)
                {
                    if (kvp.Value != null)
                    {
                        if (kvp.Value.texture != null)
                            UnityEngine.Object.Destroy(kvp.Value.texture);
                        UnityEngine.Object.Destroy(kvp.Value);
                    }
                    keysToRemove.Add(kvp.Key);
                }
            }

            foreach (string key in keysToRemove)
                _spriteCache.Remove(key);
        }

        private static async Task<Sprite> DownloadWithDeduplicationAsync(string url, bool saveToLocalDisk)
        {
            // If another UI element (e.g. top_three + entries + me) is already fetching this exact URL, share the task
            if (_inFlightDownloads.TryGetValue(url, out Task<Sprite> existingTask))
                return await existingTask;

            Task<Sprite> downloadTask = DownloadAsync(url, saveToLocalDisk);
            _inFlightDownloads[url] = downloadTask;

            try
            {
                return await downloadTask;
            }
            finally
            {
                _inFlightDownloads.Remove(url);
            }
        }

        private static async Task<Sprite> DownloadAsync(string url, bool saveToLocalDisk)
        {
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
                        if (saveToLocalDisk)
                            WriteToDisk(url, bytes);

                        _spriteCache[url] = sprite;
                        return sprite;
                    }
                }
                else
                {
                    Debug.LogWarning($"[ProfilePictureCache] Could not load image ({request.responseCode}): {url}");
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