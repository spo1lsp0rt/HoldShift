using System;
using System.IO;
using System.Reflection;
using HoldShift.Core;
using HoldShift.Gameplay;
using HoldShift.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldShift.Editor
{
    public static class ProjectSetup
    {
        public const string MainScenePath = "Assets/_Project/Scenes/MainScene.unity";

        private const string FontPath = "Assets/_Project/Art/Fonts/Bungee/Bungee SDF.asset";
        private const string ProfilePath = "Assets/_Project/Data/ShiftVisualProfile.asset";
        private const string ScorePrefabPath = "Assets/_Project/Prefabs/UI/Score.prefab";
        private const string KeyPrefabPath = "Assets/_Project/Prefabs/UI/ShiftKey.prefab";
        private const string MusicWidgetPrefabPath = "Assets/_Project/Prefabs/UI/AmbientTrackWidget.prefab";
        private const string ControlsPath = "Assets/_Project/Settings/HoldShiftControls.inputactions";
        private const string FontCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ 0123456789.KMBTe+-<>_";
        private static readonly Color BackgroundColor = new(0.84f, 0.93f, 0.97f, 1f);

        [MenuItem("HoldShift/Setup Project")]
        public static void Setup()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureProjectFolders();
            AssetDatabase.Refresh();
            TMP_FontAsset font = GetOrCreateFont();
            ShiftVisualProfile profile = GetOrCreateProfile();
            InputActionAsset controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null)
            {
                throw new InvalidOperationException($"Missing input actions at {ControlsPath}");
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateCamera();

            GameObject systems = new("HoldShift");
            ShiftInputController input = systems.AddComponent<ShiftInputController>();
            HoldShiftGame game = systems.AddComponent<HoldShiftGame>();
            SetField(input, "controls", controls);
            SetField(game, "input", input);

            Canvas canvas = CreateCanvas();
            CreateBackground(canvas.transform);

            GameObject scorePrefab = BuildScorePrefab(font, profile);
            GameObject score = InstantiatePrefab(scorePrefab, canvas.transform);
            SetRect(score.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(1800f, 260f), new Vector2(0f, -190f));
            SetField(score.GetComponent<ScoreView>(), "game", game);

            GameObject keyPrefab = BuildKeyPrefab(font);
            GameObject key = InstantiatePrefab(keyPrefab, canvas.transform);
            RectTransform keyRect = key.GetComponent<RectTransform>();
            SetRect(keyRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(640f, 330f), new Vector2(0f, -95f));
            keyRect.localRotation = Quaternion.Euler(0f, 0f, -3f);
            SetField(key.GetComponent<ShiftKeyView>(), "game", game);
            SetField(input, "pointer", key.GetComponent<PressHoldTracker>());

            GameObject musicWidgetPrefab = BuildMusicWidgetPrefab(font, controls);
            GameObject musicWidget = InstantiatePrefab(musicWidgetPrefab, canvas.transform);
            SetRect(musicWidget.GetComponent<RectTransform>(), new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(720f, 104f), new Vector2(0f, 76f));

            LeaderboardSetup.Create(game, input, canvas.transform, font);

            CreateEventSystem();
            AudioSetup.Create(game);
            SaveScene(scene);
            Selection.activeGameObject = systems;
            Debug.Log("HoldShift project setup completed.");
        }

        private static void EnsureProjectFolders()
        {
            string[] folders =
            {
                "Assets/_Project/Scenes",
                "Assets/_Project/Prefabs/UI",
                "Assets/_Project/Data",
                "Assets/_Project/Audio/Music",
                "Assets/_Project/Audio/SFX"
            };
            foreach (string folder in folders)
            {
                Directory.CreateDirectory(folder);
            }
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new("Main Camera", typeof(Camera), typeof(AudioListener),
                typeof(UniversalAdditionalCameraData));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            return camera;
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasObject = new("Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            return canvas;
        }

        private static void CreateBackground(Transform parent)
        {
            GameObject background = CreateUIObject("Background", parent);
            Stretch(background.GetComponent<RectTransform>());
            Image image = background.AddComponent<Image>();
            image.color = BackgroundColor;
            image.raycastTarget = false;
        }

        private static GameObject BuildMusicWidgetPrefab(TMP_FontAsset font, InputActionAsset controls)
        {
            GameObject root = CreateUIObject("Ambient Track Widget", null);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(720f, 104f);

            AddRoundedRect(root.transform, "Shadow", new Vector2(714f, 96f), new Vector2(4f, -6f),
                30f, new Color(0.15f, 0.25f, 0.32f, 0.08f));
            AddRoundedRect(root.transform, "Outline", new Vector2(720f, 100f), Vector2.zero,
                30f, new Color(0.035f, 0.045f, 0.06f, 0.9f));
            AddRoundedRect(root.transform, "Fill", new Vector2(708f, 88f), Vector2.zero,
                25f, new Color(0.99f, 0.99f, 0.985f, 0.94f));

            TMP_Text label = CreateMusicText(root.transform, "Now Playing", "NOW PLAYING",
                font, new Vector2(430f, 26f), new Vector2(0f, 25f), 18f);
            label.color = new Color(0.25f, 0.32f, 0.38f, 0.9f);
            TMP_Text trackName = CreateMusicText(root.transform, "Track Name", "NIGHT TRAIN",
                font, new Vector2(450f, 40f), new Vector2(0f, -13f), 28f);
            trackName.color = new Color(0.035f, 0.045f, 0.06f, 1f);
            trackName.enableAutoSizing = true;
            trackName.fontSizeMin = 16f;
            trackName.fontSizeMax = 28f;
            trackName.overflowMode = TextOverflowModes.Ellipsis;

            Button previousButton = CreateTrackButton(root.transform, font, "Previous Track", "<",
                new Vector2(-304f, 0f));
            Button nextButton = CreateTrackButton(root.transform, font, "Next Track", ">",
                new Vector2(304f, 0f));

            AmbientTrackWidget widget = root.AddComponent<AmbientTrackWidget>();
            SetField(widget, "trackName", trackName);
            SetField(widget, "previousButton", previousButton);
            SetField(widget, "nextButton", nextButton);
            SetField(widget, "controls", controls);
            VolumeControlSetup.Create(root.transform);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MusicWidgetPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static TMP_Text CreateMusicText(Transform parent, string name, string value,
            TMP_FontAsset font, Vector2 size, Vector2 position, float fontSize)
        {
            GameObject textObject = CreateUIObject(name, parent);
            SetRect(textObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), size, position);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private static Button CreateTrackButton(Transform parent, TMP_FontAsset font, string name,
            string caption, Vector2 position)
        {
            GameObject buttonObject = CreateUIObject(name, parent);
            SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(70f, 66f), position);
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

            TMP_Text icon = CreateMusicText(buttonObject.transform, "Icon", caption, font,
                new Vector2(70f, 66f), Vector2.zero, 42f);
            icon.color = new Color(0.035f, 0.045f, 0.06f, 1f);
            return button;
        }

        private static GameObject BuildScorePrefab(TMP_FontAsset font, ShiftVisualProfile profile)
        {
            GameObject root = CreateUIObject("Score", null);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1800f, 260f);
            Vector2[] outlineOffsets =
            {
                new(-4f, 0f), new(4f, 0f), new(0f, -4f), new(0f, 4f),
                new(-4f, -4f), new(-4f, 4f), new(4f, -4f), new(4f, 4f)
            };
            TMP_Text[] outlineTexts = new TMP_Text[outlineOffsets.Length];
            for (int index = 0; index < outlineOffsets.Length; index++)
            {
                TMP_Text outline = CreateScoreText(root.transform, "Outline " + index, font, Color.black);
                outline.rectTransform.anchoredPosition = outlineOffsets[index];
                outlineTexts[index] = outline;
            }

            TextMeshProUGUI text = CreateScoreText(root.transform, "Value", font, Color.white);
            ScoreView view = root.AddComponent<ScoreView>();
            SetField(view, "scoreText", text);
            SetField(view, "outlineTexts", outlineTexts);
            SetField(view, "motionRoot", root.GetComponent<RectTransform>());
            SetField(view, "profile", profile);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ScorePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static TextMeshProUGUI CreateScoreText(Transform parent, string name, TMP_FontAsset font, Color color)
        {
            GameObject textObject = CreateUIObject(name, parent);
            Stretch(textObject.GetComponent<RectTransform>());
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = "0";
            text.fontSize = 180f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Overflow;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private static GameObject BuildKeyPrefab(TMP_FontAsset font)
        {
            GameObject root = CreateUIObject("ShiftKey", null);
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(640f, 330f);
            Image hitArea = root.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0f);
            hitArea.raycastTarget = true;
            root.AddComponent<PressHoldTracker>();

            AddRoundedRect(root.transform, "Soft Shadow",
                new Vector2(630f, 280f), new Vector2(14f, -44f), 46f,
                new Color(0.15f, 0.25f, 0.32f, 0.045f));
            RoundedRectangleGraphic shadow = AddRoundedRect(root.transform, "Contact Shadow",
                new Vector2(600f, 252f), new Vector2(12f, -38f), 42f,
                new Color(0.12f, 0.2f, 0.27f, 0.16f));
            AddRoundedRect(root.transform, "Side Outline", new Vector2(600f, 250f),
                new Vector2(0f, -24f), 38f, new Color(0.035f, 0.045f, 0.06f, 1f));
            AddRoundedRect(root.transform, "Side Face", new Vector2(584f, 234f),
                new Vector2(0f, -23f), 32f, new Color(0.56f, 0.66f, 0.72f, 1f));

            GameObject face = CreateUIObject("Face", root.transform);
            SetRect(face.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(600f, 250f), Vector2.zero);
            RoundedRectangleGraphic faceOutline = face.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(faceOutline, 38f, new Color(0.035f, 0.045f, 0.06f, 1f));
            AddRoundedRect(face.transform, "Face Fill", new Vector2(584f, 234f), Vector2.zero,
                32f, new Color(0.99f, 0.99f, 0.985f, 1f));
            AddRoundedRect(face.transform, "Top Highlight", new Vector2(548f, 198f), new Vector2(0f, 8f),
                26f, new Color(1f, 1f, 1f, 0.22f));

            GameObject labelObject = CreateUIObject("Label", face.transform);
            SetRect(labelObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(540f, 150f), new Vector2(0f, 2f));
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = "SHIFT";
            label.fontSize = 84f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.035f, 0.045f, 0.06f, 1f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;

            ShiftKeyView view = root.AddComponent<ShiftKeyView>();
            SetField(view, "keyRoot", root.GetComponent<RectTransform>());
            SetField(view, "face", face.GetComponent<RectTransform>());
            SetField(view, "shadow", shadow);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, KeyPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static RoundedRectangleGraphic AddRoundedRect(Transform parent, string name, Vector2 size,
            Vector2 position, float radius, Color color)
        {
            GameObject gameObject = CreateUIObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                size, position);
            RoundedRectangleGraphic graphic = gameObject.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(graphic, radius, color);
            return graphic;
        }

        private static void ConfigureRounded(RoundedRectangleGraphic graphic, float radius, Color color)
        {
            graphic.color = color;
            graphic.raycastTarget = false;
            SetField(graphic, "cornerRadius", radius);
            SetField(graphic, "cornerSegments", 12);
            SetField(graphic, "filled", true);
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystem = new("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        private static TMP_FontAsset GetOrCreateFont()
        {
            TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null)
            {
                existing.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                if (!existing.TryAddCharacters(FontCharacters, out string missingGlyphs))
                {
                    throw new InvalidOperationException($"Bungee glyphs could not be added: {missingGlyphs}");
                }
                existing.atlasPopulationMode = AtlasPopulationMode.Static;
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            const string sourcePath = "Assets/_Project/Art/Fonts/Bungee/Bungee-Regular.ttf";
            AssetDatabase.ImportAsset(sourcePath, ImportAssetOptions.ForceSynchronousImport);
            Font source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                throw new InvalidOperationException($"Missing font at {sourcePath}");
            }

            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA,
                1024, 1024, AtlasPopulationMode.Dynamic, false);
            font.name = "Bungee SDF";
            if (!font.TryAddCharacters(FontCharacters, out string missing))
            {
                throw new InvalidOperationException($"Bungee glyphs could not be added: {missing}");
            }
            font.atlasPopulationMode = AtlasPopulationMode.Static;

            AssetDatabase.CreateAsset(font, FontPath);
            font.material.name = "Bungee SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (Texture2D texture in font.atlasTextures)
            {
                texture.name = "Bungee SDF Atlas";
                AssetDatabase.AddObjectToAsset(texture, font);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(FontPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        }

        private static ShiftVisualProfile GetOrCreateProfile()
        {
            ShiftVisualProfile profile = AssetDatabase.LoadAssetAtPath<ShiftVisualProfile>(ProfilePath);
            if (profile != null)
            {
                return profile;
            }

            profile = ScriptableObject.CreateInstance<ShiftVisualProfile>();
            Gradient gradient = new()
            {
                colorKeys = new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(new Color(0.55f, 0.9f, 1f), 0.25f),
                    new GradientColorKey(new Color(0.25f, 0.68f, 1f), 0.43f),
                    new GradientColorKey(new Color(1f, 0.72f, 0.25f), 0.64f),
                    new GradientColorKey(new Color(1f, 0.25f, 0.38f), 0.8f),
                    new GradientColorKey(new Color(0.16f, 0.055f, 0.24f), 1f)
                },
                alphaKeys = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            };
            SetField(profile, "scoreColors", gradient);
            SetField(profile, "scale", new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.2f, 1.25f), new Keyframe(0.5f, 2.2f),
                new Keyframe(0.8f, 4.8f), new Keyframe(1f, 8f)));
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static void SaveScene(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, MainScenePath))
            {
                throw new InvalidOperationException($"Could not save {MainScenePath}");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            PlayerSettings.productName = "HOLD SHIFT";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SampleScene.unity") != null)
            {
                AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
            }
            AssetDatabase.SaveAssets();
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject gameObject = new(name, typeof(RectTransform));
            if (parent != null)
            {
                gameObject.transform.SetParent(parent, false);
            }
            return gameObject;
        }

        private static GameObject InstantiatePrefab(GameObject prefab, Transform parent)
        {
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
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
