using HoldShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.Editor
{
    public static class ButtonStyleSetup
    {
        private static readonly Color Ink = new(0.035f, 0.045f, 0.06f, 1f);
        private static readonly Color Hover = new(0.84313726f, 0.84313726f, 0.84313726f, 1f);

        [MenuItem("HoldShift/Update Button Styles")]
        public static void UpdateAll()
        {
            VolumeControlSetup.UpdatePrefab();
            LeaderboardSetup.UpdateButtonStyles();
        }

        public static void Apply(Button button, float cornerRadius, float outlineThickness = 4f)
        {
            ColorBlock colors = button.colors;
            colors.highlightedColor = Hover;
            colors.selectedColor = Hover;
            button.colors = colors;

            Transform outline = button.transform.Find("Outline");
            if (outline == null)
            {
                GameObject outlineObject = new("Outline", typeof(RectTransform));
                outlineObject.transform.SetParent(button.transform, false);
                outline = outlineObject.transform;
            }

            outline.SetAsFirstSibling();
            RectTransform outlineRect = outline.GetComponent<RectTransform>();
            outlineRect.anchorMin = Vector2.zero;
            outlineRect.anchorMax = Vector2.one;
            outlineRect.offsetMin = Vector2.zero;
            outlineRect.offsetMax = Vector2.zero;

            RoundedRectangleGraphic graphic = outline.GetComponent<RoundedRectangleGraphic>();
            if (graphic == null)
            {
                graphic = outline.gameObject.AddComponent<RoundedRectangleGraphic>();
            }

            graphic.CornerRadius = cornerRadius;
            graphic.OutlineThickness = outlineThickness;
            graphic.Filled = false;
            graphic.color = Ink;
            graphic.raycastTarget = false;
        }
    }
}
