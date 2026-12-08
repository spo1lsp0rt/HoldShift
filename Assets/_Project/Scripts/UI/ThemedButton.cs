using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HoldShift.UI
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class ThemedButton : MonoBehaviour
    {
        [SerializeField] private UIVisualProfile profile;
        [SerializeField] private Button button;
        [SerializeField] private RoundedRectangleGraphic outline;
        [SerializeField, Min(0f)] private float cornerRadius = 20f;

        private UIVisualProfile subscribedProfile;

        public void Configure(UIVisualProfile visualProfile, RoundedRectangleGraphic outlineGraphic, float radius)
        {
            profile = visualProfile;
            button = GetComponent<Button>();
            outline = outlineGraphic;
            cornerRadius = radius;
            Subscribe();
            Apply();
        }

        public void Apply()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            if (profile == null || button == null)
            {
                return;
            }

            ColorBlock colors = button.colors;
            colors.normalColor = profile.NormalColor;
            colors.highlightedColor = profile.HighlightedColor;
            colors.pressedColor = profile.PressedColor;
            colors.selectedColor = profile.SelectedColor;
            colors.disabledColor = profile.DisabledColor;
            button.colors = colors;

            if (outline != null)
            {
                outline.CornerRadius = cornerRadius;
                outline.OutlineThickness = profile.OutlineThickness;
                outline.Filled = false;
                outline.color = profile.OutlineColor;
                outline.raycastTarget = false;
            }
        }

        private void Reset()
        {
            button = GetComponent<Button>();
            outline = transform.Find("Outline")?.GetComponent<RoundedRectangleGraphic>();
        }

        private void OnEnable()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            Subscribe();
            Apply();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnValidate()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }

            if (outline == null)
            {
                outline = transform.Find("Outline")?.GetComponent<RoundedRectangleGraphic>();
            }

            Subscribe();
            Apply();
        }

        private void Subscribe()
        {
            if (subscribedProfile == profile)
            {
                return;
            }

            Unsubscribe();
            subscribedProfile = profile;
            if (subscribedProfile != null)
            {
                subscribedProfile.Changed += HandleProfileChanged;
            }
        }

        private void Unsubscribe()
        {
            if (subscribedProfile != null)
            {
                subscribedProfile.Changed -= HandleProfileChanged;
                subscribedProfile = null;
            }
        }

        private void HandleProfileChanged()
        {
            Apply();
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                if (button != null)
                {
                    EditorUtility.SetDirty(button);
                }
                if (outline != null)
                {
                    EditorUtility.SetDirty(outline);
                }
            }
#endif
        }
    }
}
