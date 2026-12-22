using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SSB
{
    public class InputPreviewOverlay : MonoBehaviour
    {
        [Header("Overlay UI")]
        [Tooltip("The white panel container anchored near the top of the screen.")]
        [SerializeField] private GameObject whitePanel;
        [Tooltip("TMP text inside the white panel that mirrors what the user is typing.")]
        [SerializeField] private TMP_Text previewText;
        [Tooltip("Optional: shows the active field's placeholder name (e.g. 'Email Address') above the typed text.")]
        [SerializeField] private TMP_Text fieldLabelText;
        [SerializeField] private Button okButton;

        [Header("Target Input Fields")]
        [Tooltip("If enabled, automatically hooks every TMP_InputField under searchRoot (or this GameObject).")]
        [SerializeField] private bool autoFindInputFields = true;
        [SerializeField] private Transform searchRoot;
        [Tooltip("Manually assign specific fields here if autoFindInputFields is off, or to add extra fields.")]
        [SerializeField] private List<TMP_InputField> manualInputFields = new List<TMP_InputField>();

        [Header("Behavior")]
        [Tooltip("Turn on to only show the overlay on Android/iOS. Leave off while testing in the Unity Editor.")]
        [SerializeField] private bool mobileOnly = false;
        [SerializeField] private char passwordMaskChar = '•';

        private TMP_InputField _activeField;
        private readonly List<FieldListenerBinding> _bindings = new List<FieldListenerBinding>();

        private struct FieldListenerBinding
        {
            public TMP_InputField Field;
            public UnityAction<string> OnSelect;
            public UnityAction<string> OnValueChanged;
            public UnityAction<string> OnSubmit;
            public UnityAction<string> OnEndEdit;
        }

        private void Awake()
        {
            if (okButton != null)
                okButton.onClick.AddListener(OnOkButtonClicked);

            CloseOverlay();

            if (mobileOnly && !Application.isMobilePlatform)
                return;

            RegisterAllFields();
        }

        private void OnDestroy()
        {
            if (okButton != null)
                okButton.onClick.RemoveListener(OnOkButtonClicked);

            foreach (var binding in _bindings)
            {
                if (binding.Field == null) continue;
                binding.Field.onSelect.RemoveListener(binding.OnSelect);
                binding.Field.onValueChanged.RemoveListener(binding.OnValueChanged);
                binding.Field.onSubmit.RemoveListener(binding.OnSubmit);
                binding.Field.onEndEdit.RemoveListener(binding.OnEndEdit);
            }
            _bindings.Clear();
        }

        private void RegisterAllFields()
        {
            var uniqueFields = new HashSet<TMP_InputField>();

            if (autoFindInputFields)
            {
                Transform root = searchRoot != null ? searchRoot : transform;
                TMP_InputField[] found = root.GetComponentsInChildren<TMP_InputField>(includeInactive: true);
                foreach (var field in found)
                {
                    if (field != null) uniqueFields.Add(field);
                }
            }

            foreach (var field in manualInputFields)
            {
                if (field != null) uniqueFields.Add(field);
            }

            foreach (var field in uniqueFields)
            {
                TMP_InputField capturedField = field;

                var binding = new FieldListenerBinding
                {
                    Field = capturedField,
                    OnSelect = _ => OpenOverlay(capturedField),
                    OnValueChanged = value => HandleValueChanged(capturedField, value),
                    OnSubmit = _ => ConfirmAndClose(),
                    OnEndEdit = _ => HandleEndEdit(capturedField)
                };

                capturedField.onSelect.AddListener(binding.OnSelect);
                capturedField.onValueChanged.AddListener(binding.OnValueChanged);
                capturedField.onSubmit.AddListener(binding.OnSubmit);
                capturedField.onEndEdit.AddListener(binding.OnEndEdit);

                _bindings.Add(binding);
            }
        }

        private void OpenOverlay(TMP_InputField field)
        {
            if (field == null || !field.interactable) return;

            _activeField = field;

            if (whitePanel != null)
                whitePanel.SetActive(true);

            UpdateFieldLabel(field);
            UpdatePreviewText(field, field.text);
        }

        private void HandleValueChanged(TMP_InputField field, string newValue)
        {
            if (_activeField != field) return;
            UpdatePreviewText(field, newValue);
        }

        private void HandleEndEdit(TMP_InputField field)
        {
            // Fires on Enter/Done, tapping outside, or dismissing the Android keyboard with Back
            if (_activeField == field)
            {
                CloseOverlay();
            }
        }

        private void OnOkButtonClicked()
        {
            ConfirmAndClose();
        }

        private void ConfirmAndClose()
        {
            if (_activeField != null)
            {
                TMP_InputField fieldToClose = _activeField;
                _activeField = null;
                fieldToClose.DeactivateInputField();
            }

            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            CloseOverlay();
        }

        private void CloseOverlay()
        {
            _activeField = null;

            if (previewText != null)
                previewText.text = "";

            if (fieldLabelText != null)
                fieldLabelText.text = "";

            if (whitePanel != null)
                whitePanel.SetActive(false);
        }

        private void UpdatePreviewText(TMP_InputField field, string rawValue)
        {
            if (previewText == null) return;

            if (string.IsNullOrEmpty(rawValue))
            {
                previewText.text = "";
                return;
            }

            bool isPassword = field.contentType == TMP_InputField.ContentType.Password;
            previewText.text = isPassword
                ? new string(passwordMaskChar, rawValue.Length)
                : rawValue;
        }

        private void UpdateFieldLabel(TMP_InputField field)
        {
            if (fieldLabelText == null) return;

            if (field.placeholder is TMP_Text placeholderTmp && !string.IsNullOrWhiteSpace(placeholderTmp.text))
            {
                fieldLabelText.text = placeholderTmp.text;
            }
            else
            {
                fieldLabelText.text = "";
            }
        }
    }
}