using HoldShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.Editor
{
    public static class ButtonStyleSetup
    {
        private const string ProfilePath = "Assets/_Project/Data/UIVisualProfile.asset";

        public static void Apply(Button button, float cornerRadius)
        {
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

            ThemedButton themedButton = button.GetComponent<ThemedButton>();
            if (themedButton == null)
            {
                themedButton = button.gameObject.AddComponent<ThemedButton>();
            }
            themedButton.Configure(GetOrCreateProfile(), graphic, cornerRadius);
            EditorUtility.SetDirty(themedButton);
        }

        private static UIVisualProfile GetOrCreateProfile()
        {
            UIVisualProfile profile = AssetDatabase.LoadAssetAtPath<UIVisualProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UIVisualProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
                AssetDatabase.SaveAssets();
            }
            return profile;
        }
    }
}
