using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    [RequireComponent(typeof(Image))]
    public class ProfilePictureDisplay : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private Image targetImage;
        [Tooltip("Shown when the player has not uploaded a photo (profile_picture_url is null) or while loading.")]
        [SerializeField] private Sprite defaultAvatarSprite;

        private void Awake()
        {
            if (targetImage == null)
                targetImage = GetComponent<Image>();
        }

        private void OnEnable()
        {
            ProfilePictureCache.OnProfilePictureChanged += HandleProfilePictureChanged;
            RefreshDisplay();
        }

        private void OnDisable()
        {
            ProfilePictureCache.OnProfilePictureChanged -= HandleProfilePictureChanged;
        }

        public async void RefreshDisplay()
        {
            if (targetImage == null) return;

            if (AuthManager.Instance == null || string.IsNullOrEmpty(AuthManager.Instance.CurrentBearerToken))
            {
                ApplySprite(null);
                return;
            }

            // Fetch GET /me once if the session didn't already load the profile
            if (!AuthManager.Instance.HasLoadedProfile)
            {
                ApplySprite(null); // Show default immediately while waiting
                await AuthManager.Instance.GetPlayerProfile();
                if (this == null || !isActiveAndEnabled) return;
            }

            string url = AuthManager.Instance.CurrentProfilePictureUrl;

            // Null URL means keep the app's default image
            if (string.IsNullOrWhiteSpace(url))
            {
                ApplySprite(null);
                return;
            }

            Sprite loadedSprite = await ProfilePictureCache.GetProfilePictureAsync(url);

            if (this == null || !isActiveAndEnabled) return;

            ApplySprite(loadedSprite);
        }

        private void HandleProfilePictureChanged(Sprite newSprite)
        {
            ApplySprite(newSprite);
        }

        private void ApplySprite(Sprite sprite)
        {
            if (targetImage == null) return;
            targetImage.sprite = sprite != null ? sprite : defaultAvatarSprite;
        }
    }
}