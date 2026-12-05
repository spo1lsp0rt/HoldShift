using System;
using System.Reflection;
using HoldShift.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldShift.Editor
{
    public static class VolumeControlSetup
    {
        private const string MusicWidgetPrefabPath = "Assets/_Project/Prefabs/UI/AmbientTrackWidget.prefab";
        private static readonly Color Ink = new(0.035f, 0.045f, 0.06f, 1f);
        private static readonly Color Paper = new(0.99f, 0.99f, 0.985f, 0.98f);

        [MenuItem("HoldShift/Update Volume Control")]
        public static void UpdatePrefab()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(MusicWidgetPrefabPath);
            try
            {
                Transform existing = root.transform.Find("Volume Control");
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                Create(root.transform);
                ButtonStyleSetup.Apply(root.transform.Find("Previous Track").GetComponent<Button>(), 19f);
                ButtonStyleSetup.Apply(root.transform.Find("Next Track").GetComponent<Button>(), 19f);
                PrefabUtility.SaveAsPrefabAsset(root, MusicWidgetPrefabPath);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static VolumeControl Create(Transform parent)
        {
            GameObject root = CreateUIObject("Volume Control", parent);
            SetRect(root.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f),
                new Vector2(84f, 260f), new Vector2(399f, -33f));
            Image hoverHitArea = root.AddComponent<Image>();
            hoverHitArea.color = Color.clear;
            hoverHitArea.raycastTarget = false;

            Button muteButton = CreateMuteButton(root.transform);
            VolumeIconGraphic volumeIcon = CreateIcon(muteButton.transform);

            GameObject popupObject = CreateUIObject("Volume Popup", root.transform);
            RectTransform popupRoot = popupObject.GetComponent<RectTransform>();
            SetRect(popupRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(84f, 174f), new Vector2(0f, 76f));
            CanvasGroup popup = popupObject.AddComponent<CanvasGroup>();
            popup.alpha = 1f;
            popup.interactable = false;
            popup.blocksRaycasts = false;

            AddRoundedRect(popupRoot, "Shadow", new Vector2(80f, 168f), new Vector2(3f, -4f),
                27f, new Color(0.15f, 0.25f, 0.32f, 0.12f));
            AddRoundedRect(popupRoot, "Outline", new Vector2(84f, 174f), Vector2.zero, 28f, Ink);
            AddRoundedRect(popupRoot, "Fill", new Vector2(76f, 166f), Vector2.zero, 23f, Paper);
            Slider volumeSlider = CreateSlider(popupRoot);

            VolumeControl control = root.AddComponent<VolumeControl>();
            SetField(control, "volumeSlider", volumeSlider);
            SetField(control, "muteButton", muteButton);
            SetField(control, "popup", popup);
            SetField(control, "popupRoot", popupRoot);
            SetField(control, "hoverHitArea", hoverHitArea);
            SetField(control, "volumeIcon", volumeIcon);
            return control;
        }

        private static Button CreateMuteButton(Transform parent)
        {
            GameObject buttonObject = CreateUIObject("Mute Button", parent);
            SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(70f, 66f), new Vector2(0f, 33f));
            RoundedRectangleGraphic graphic = buttonObject.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(graphic, 19f, Color.white);
            graphic.raycastTarget = true;

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.84f, 0.93f, 0.97f, 1f);
            colors.pressedColor = new Color(0.62f, 0.78f, 0.86f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            button.colors = colors;
            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            ButtonStyleSetup.Apply(button, 19f);
            return button;
        }

        private static VolumeIconGraphic CreateIcon(Transform parent)
        {
            GameObject iconObject = CreateUIObject("Volume Icon", parent);
            SetRect(iconObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(36f, 36f), Vector2.zero);
            VolumeIconGraphic icon = iconObject.AddComponent<VolumeIconGraphic>();
            icon.color = Ink;
            icon.raycastTarget = false;
            return icon;
        }

        private static Slider CreateSlider(Transform parent)
        {
            GameObject sliderObject = CreateUIObject("Volume Slider", parent);
            SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(38f, 132f), Vector2.zero);
            Image sliderHitArea = sliderObject.AddComponent<Image>();
            sliderHitArea.color = Color.clear;
            sliderHitArea.raycastTarget = true;

            AddRoundedRect(sliderObject.transform, "Track", new Vector2(9f, 122f),
                Vector2.zero, 4.5f, new Color(0.035f, 0.045f, 0.06f, 0.16f));

            GameObject fillArea = CreateUIObject("Fill Area", sliderObject.transform);
            SetRect(fillArea.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(9f, 122f), Vector2.zero);
            GameObject fill = CreateUIObject("Fill", fillArea.transform);
            Stretch(fill.GetComponent<RectTransform>());
            RoundedRectangleGraphic fillGraphic = fill.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(fillGraphic, 4.5f, new Color(0.035f, 0.045f, 0.06f, 0.72f));
            fillGraphic.raycastTarget = false;

            GameObject handleArea = CreateUIObject("Handle Slide Area", sliderObject.transform);
            SetRect(handleArea.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 104f), Vector2.zero);
            GameObject handle = CreateUIObject("Handle", handleArea.transform);
            SetRect(handle.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(20f, 20f), Vector2.zero);
            RoundedRectangleGraphic handleGraphic = handle.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(handleGraphic, 10f, Ink);
            handleGraphic.raycastTarget = true;
            AddRoundedRect(handle.transform, "Fill", new Vector2(14f, 14f), Vector2.zero, 7f, Color.white);

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handleGraphic;
            slider.direction = Slider.Direction.BottomToTop;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            Navigation navigation = slider.navigation;
            navigation.mode = Navigation.Mode.None;
            slider.navigation = navigation;
            return slider;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject gameObject = new(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static RoundedRectangleGraphic AddRoundedRect(Transform parent, string name, Vector2 size,
            Vector2 position, float radius, Color color)
        {
            GameObject gameObject = CreateUIObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                size, position);
            RoundedRectangleGraphic graphic = gameObject.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(graphic, radius, color);
            graphic.raycastTarget = false;
            return graphic;
        }

        private static void ConfigureRounded(RoundedRectangleGraphic graphic, float radius, Color color)
        {
            graphic.CornerRadius = radius;
            graphic.Filled = true;
            graphic.color = color;
            graphic.raycastTarget = false;
        }

        private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new MissingFieldException(target.GetType().Name, name);
            }
            field.SetValue(target, value);
            if (target is Object unityObject)
            {
                EditorUtility.SetDirty(unityObject);
            }
        }
    }
}
