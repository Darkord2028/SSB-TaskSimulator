using System;
using System.IO;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SSB
{
    public class ProfilePictureUploader : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button uploadButton;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject loadingIndicator;

        [Header("Upload Encoding Settings")]
        [Tooltip("Square pixel resolution for uploaded avatars (keeps uploads fast and under the 8192px / 10MB limit).")]
        [SerializeField] private int targetSize = 512;
        [Range(50, 100)]
        [SerializeField] private int jpegQuality = 85;

        private bool _isUploading;

        private void Awake()
        {
            if (uploadButton != null)
                uploadButton.onClick.AddListener(OnUploadButtonClicked);

            if (loadingIndicator != null)
                loadingIndicator.SetActive(false);
        }

        private void OnEnable()
        {
            if (!_isUploading)
                ShowStatus("", Color.white);
        }

        private void OnDestroy()
        {
            if (uploadButton != null)
                uploadButton.onClick.RemoveListener(OnUploadButtonClicked);
        }

        private void OnUploadButtonClicked()
        {
            if (_isUploading) return;

#if UNITY_EDITOR
            string path = UnityEditor.EditorUtility.OpenFilePanel("Select Profile Picture", "", "png,jpg,jpeg");
            if (!string.IsNullOrEmpty(path))
            {
                ProcessAndUploadFromFile(path);
            }
#else
            if (NativeGallery.IsMediaPickerBusy()) return;

            NativeGallery.GetImageFromGallery((path) =>
            {
                if (!string.IsNullOrEmpty(path))
                {
                    Texture2D pickedTex = NativeGallery.LoadImageAtPath(path, maxSize: 1024, markTextureNonReadable: false);
                    if (pickedTex != null)
                    {
                        _ = UploadTextureAsync(pickedTex);
                    }
                    else
                    {
                        ShowStatus("Could not load selected image.", Color.red);
                    }
                }
            }, "Select Profile Picture", "image/*");
#endif
        }

        private async void ProcessAndUploadFromFile(string filePath)
        {
            byte[] rawBytes;
            try
            {
                rawBytes = File.ReadAllBytes(filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ProfilePictureUploader] Failed to read file: {ex.Message}");
                ShowStatus("Failed to read selected file.", Color.red);
                return;
            }

            Texture2D sourceTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!sourceTex.LoadImage(rawBytes))
            {
                Destroy(sourceTex);
                ShowStatus("Invalid image file. Please select a JPG or PNG.", Color.red);
                return;
            }

            await UploadTextureAsync(sourceTex);
        }

        private async Task UploadTextureAsync(Texture2D sourceTexture)
        {
            SetBusyState(true);
            ShowStatus("Uploading profile picture...", Color.yellow);

            try
            {
                if (AuthManager.Instance == null)
                {
                    Debug.LogError("[ProfilePictureUploader] AuthManager.Instance is null.");
                    ShowStatus("Not connected to authentication service.", Color.red);
                    return;
                }

                byte[] uploadBytes = null;
                Texture2D processedTex = null;

                try
                {
                    processedTex = CropAndResizeToSquare(sourceTexture, targetSize);
                    uploadBytes = processedTex.EncodeToJPG(jpegQuality);
                }
                finally
                {
                    if (processedTex != null) Destroy(processedTex);
                    if (sourceTexture != null) Destroy(sourceTexture);
                }

                if (uploadBytes == null || uploadBytes.Length == 0)
                {
                    ShowStatus("Failed to process image.", Color.red);
                    return;
                }

                string newUrl = await AuthManager.Instance.UploadProfilePicture(uploadBytes, "image/jpeg");

                if (this == null) return; // Guard in case scene changed mid-upload

                if (!string.IsNullOrEmpty(newUrl))
                {
                    ProfilePictureCache.SaveUploadedPicture(newUrl, uploadBytes);
                    ShowStatus("Profile picture updated!", Color.green);
                }
                else
                {
                    string error = !string.IsNullOrEmpty(AuthManager.Instance.LastErrorMessage)
                        ? AuthManager.Instance.LastErrorMessage
                        : "Upload failed. Please try again.";
                    ShowStatus(error, Color.red);
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ProfilePictureUploader] Unexpected upload error: {ex}");
                if (this != null)
                    ShowStatus("Upload failed. Please try again.", Color.red);
            }
            finally
            {
                if (this != null)
                    SetBusyState(false);
            }
        }

        private Texture2D CropAndResizeToSquare(Texture2D source, int size)
        {
            Vector2 scale = Vector2.one;
            Vector2 offset = Vector2.zero;

            if (source.width > source.height)
            {
                scale.x = (float)source.height / source.width;
                offset.x = (1f - scale.x) * 0.5f;
            }
            else if (source.height > source.width)
            {
                scale.y = (float)source.width / source.height;
                offset.y = (1f - scale.y) * 0.5f;
            }

            RenderTexture rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture previous = RenderTexture.active;

            try
            {
                Graphics.Blit(source, rt, scale, offset);

                RenderTexture.active = rt;
                Texture2D result = new Texture2D(size, size, TextureFormat.RGB24, false);
                result.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                result.Apply();
                return result;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        private void SetBusyState(bool busy)
        {
            _isUploading = busy;
            if (uploadButton != null) uploadButton.interactable = !busy;
            if (loadingIndicator != null) loadingIndicator.SetActive(busy);
        }

        private void ShowStatus(string message, Color color)
        {
            if (statusText != null)
            {
                statusText.text = message;
                statusText.color = color;
            }
        }
    }
}