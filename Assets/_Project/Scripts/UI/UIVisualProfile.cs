using System;
using UnityEngine;

namespace HoldShift.UI
{
    [CreateAssetMenu(fileName = "UIVisualProfile", menuName = "HoldShift/UI Visual Profile")]
    public sealed class UIVisualProfile : ScriptableObject
    {
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color highlightedColor = new(0.84313726f, 0.84313726f, 0.84313726f, 1f);
        [SerializeField] private Color pressedColor = new(0.62f, 0.78f, 0.86f, 1f);
        [SerializeField] private Color selectedColor = new(0.84313726f, 0.84313726f, 0.84313726f, 1f);
        [SerializeField] private Color disabledColor = new(1f, 1f, 1f, 0.4f);
        [SerializeField] private Color outlineColor = new(0.035f, 0.045f, 0.06f, 1f);
        [SerializeField, Min(0.5f)] private float outlineThickness = 4f;

        public Color NormalColor => normalColor;
        public Color HighlightedColor => highlightedColor;
        public Color PressedColor => pressedColor;
        public Color SelectedColor => selectedColor;
        public Color DisabledColor => disabledColor;
        public Color OutlineColor => outlineColor;
        public float OutlineThickness => outlineThickness;

        public event Action Changed;

        private void OnValidate()
        {
            Changed?.Invoke();
        }
    }
}
