using System;
using System.Reflection;
using HoldShift.Core;
using HoldShift.Gameplay;
using HoldShift.Leaderboard;
using HoldShift.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HoldShift.Editor
{
    public static class LeaderboardSetup
    {
        private const string SettingsPath = "Assets/_Project/Data/SupabaseSettings_Public.asset";
        private static readonly Color Ink = new(0.035f, 0.045f, 0.06f, 1f);
        private static readonly Color Muted = new(0.25f, 0.32f, 0.38f, 0.9f);
        private static readonly Color Paper = new(0.99f, 0.99f, 0.985f, 0.98f);

        public static void UpdateButtonStyles()
        {
            Scene scene = EditorSceneManager.OpenScene(ProjectSetup.MainScenePath, OpenSceneMode.Single);
            int updatedCount = 0;
            foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (button.name != "Open Leaderboard" && button.name != "Close Leaderboard" && button.name != "Sync Now")
                {
                    continue;
                }

                float radius = Mathf.Min(20f, button.GetComponent<RectTransform>().rect.height * 0.3f);
                ButtonStyleSetup.Apply(button, radius);
                updatedCount++;
            }

            if (updatedCount != 3)
            {
                throw new InvalidOperationException($"Expected 3 leaderboard buttons, found {updatedCount}.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        public static void Create(HoldShiftGame game, ShiftInputController input, Transform canvas,
            TMP_FontAsset font)
        {
            SupabaseSettings settings = GetOrCreateSettings();
            GameObject serviceObject = new("Leaderboard Service", typeof(LeaderboardService));
            LeaderboardService service = serviceObject.GetComponent<LeaderboardService>();
            SetField(service, "game", game);
            SetField(service, "settings", settings);

            GameObject root = CreateUIObject("Leaderboard UI", canvas);
            Stretch(root.GetComponent<RectTransform>());

            Button openButton = CreateButton(root.transform, "Open Leaderboard", "TOP 10", font,
                new Vector2(250f, 70f), 26f, true);
            SetRect(openButton.GetComponent<RectTransform>(), new Vector2(1f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(250f, 70f), new Vector2(-155f, -60f));

            GameObject panel = CreatePanel(root.transform, "Leaderboard Panel", new Vector2(560f, 720f));
            SetRect(panel.GetComponent<RectTransform>(), new Vector2(1f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(560f, 720f), new Vector2(-310f, 0f));

            CreateText(panel.transform, "Title", "LEADERBOARD", font, new Vector2(420f, 64f),
                new Vector2(-30f, 300f), 40f, TextAlignmentOptions.Center, Ink);
            Button closeButton = CreateButton(panel.transform, "Close Leaderboard", "X", font,
                new Vector2(58f, 58f), 28f, true);
            SetRect(closeButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(58f, 58f), new Vector2(224f, 300f));

            CreateText(panel.transform, "Rank Header", "RANK", font, new Vector2(80f, 28f),
                new Vector2(-190f, 236f), 17f, TextAlignmentOptions.Left, Muted);
            CreateText(panel.transform, "Name Header", "PLAYER", font, new Vector2(240f, 28f),
                new Vector2(-35f, 236f), 17f, TextAlignmentOptions.Left, Muted);
            CreateText(panel.transform, "Score Header", "SCORE", font, new Vector2(150f, 28f),
                new Vector2(174f, 236f), 17f, TextAlignmentOptions.Right, Muted);

            GameObject[] rows = new GameObject[10];
            TMP_Text[] ranks = new TMP_Text[10];
            TMP_Text[] names = new TMP_Text[10];
            TMP_Text[] scores = new TMP_Text[10];
            for (int index = 0; index < rows.Length; index++)
            {
                GameObject row = CreateUIObject("Row " + (index + 1), panel.transform);
                SetRect(row.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f), new Vector2(490f, 44f), new Vector2(0f, 185f - index * 48f));
                RoundedRectangleGraphic rowGraphic = row.AddComponent<RoundedRectangleGraphic>();
                ConfigureRounded(rowGraphic, 12f, index % 2 == 0
                    ? new Color(0.84f, 0.93f, 0.97f, 0.75f)
                    : new Color(0.84f, 0.93f, 0.97f, 0.35f));
                ranks[index] = CreateText(row.transform, "Rank", string.Empty, font, new Vector2(60f, 36f),
                    new Vector2(-192f, 0f), 20f, TextAlignmentOptions.Left, Ink);
                names[index] = CreateText(row.transform, "Name", string.Empty, font, new Vector2(250f, 36f),
                    new Vector2(-45f, 0f), 19f, TextAlignmentOptions.Left, Ink);
                scores[index] = CreateText(row.transform, "Score", string.Empty, font, new Vector2(145f, 36f),
                    new Vector2(168f, 0f), 19f, TextAlignmentOptions.Right, Ink);
            }

            TMP_Text bestText = CreateText(panel.transform, "Personal Best", "YOUR BEST  0", font,
                new Vector2(460f, 36f), new Vector2(0f, -255f), 22f, TextAlignmentOptions.Center, Ink);
            TMP_Text statusText = CreateText(panel.transform, "Status", "READY", font,
                new Vector2(460f, 28f), new Vector2(0f, -290f), 16f, TextAlignmentOptions.Center, Muted);
            Button syncButton = CreateButton(panel.transform, "Sync Now", "SYNC NOW", font,
                new Vector2(260f, 48f), 20f, true);
            SetRect(syncButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(260f, 48f), new Vector2(0f, -334f));

            LeaderboardUI view = root.AddComponent<LeaderboardUI>();
            SetField(view, "service", service);
            SetField(view, "panel", panel);
            SetField(view, "openButton", openButton);
            SetField(view, "closeButton", closeButton);
            SetField(view, "syncButton", syncButton);
            SetField(view, "statusText", statusText);
            SetField(view, "bestText", bestText);
            SetField(view, "rows", rows);
            SetField(view, "rankTexts", ranks);
            SetField(view, "nameTexts", names);
            SetField(view, "scoreTexts", scores);

            BuildNameGate(root.transform, font, service, input, game);
        }

        private static void BuildNameGate(Transform parent, TMP_FontAsset font, LeaderboardService service,
            ShiftInputController input, HoldShiftGame game)
        {
            GameObject gate = CreateUIObject("Name Gate", parent);
            Stretch(gate.GetComponent<RectTransform>());
            Image blocker = gate.AddComponent<Image>();
            blocker.color = new Color(0.84f, 0.93f, 0.97f, 0.99f);
            blocker.raycastTarget = true;

            GameObject panel = CreatePanel(gate.transform, "Name Panel", new Vector2(700f, 430f));
            CreateText(panel.transform, "Title", "YOUR NAME", font, new Vector2(600f, 70f),
                new Vector2(0f, 145f), 48f, TextAlignmentOptions.Center, Ink);
            CreateText(panel.transform, "Hint", "2-12 LATIN LETTERS", font, new Vector2(600f, 30f),
                new Vector2(0f, 93f), 18f, TextAlignmentOptions.Center, Muted);

            GameObject inputObject = CreateUIObject("Name Input", panel.transform);
            SetRect(inputObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(560f, 88f), new Vector2(0f, 25f));
            RoundedRectangleGraphic inputGraphic = inputObject.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(inputGraphic, 22f, Color.white);
            inputGraphic.raycastTarget = true;

            GameObject viewport = CreateUIObject("Text Viewport", inputObject.transform);
            SetRect(viewport.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(520f, 78f), Vector2.zero);
            viewport.AddComponent<RectMask2D>();
            TMP_Text inputText = CreateText(viewport.transform, "Text", string.Empty, font,
                new Vector2(500f, 70f), Vector2.zero, 34f, TextAlignmentOptions.MidlineLeft, Ink);
            TMP_Text placeholder = CreateText(viewport.transform, "Placeholder", "PLAYER", font,
                new Vector2(500f, 70f), Vector2.zero, 34f, TextAlignmentOptions.MidlineLeft,
                new Color(0.25f, 0.32f, 0.38f, 0.5f));

            TMP_InputField nameInput = inputObject.AddComponent<TMP_InputField>();
            nameInput.targetGraphic = inputGraphic;
            nameInput.textViewport = viewport.GetComponent<RectTransform>();
            nameInput.textComponent = (TextMeshProUGUI)inputText;
            nameInput.placeholder = placeholder;
            nameInput.lineType = TMP_InputField.LineType.SingleLine;
            nameInput.contentType = TMP_InputField.ContentType.Standard;
            nameInput.characterLimit = 12;
            nameInput.customCaretColor = true;
            nameInput.caretColor = Ink;
            nameInput.selectionColor = new Color(0.55f, 0.8f, 0.95f, 0.55f);
            nameInput.text = string.Empty;

            TMP_Text errorText = CreateText(panel.transform, "Error", string.Empty, font,
                new Vector2(580f, 30f), new Vector2(0f, -48f), 16f, TextAlignmentOptions.Center,
                new Color(0.65f, 0.12f, 0.18f, 1f));
            Button confirmButton = CreateButton(panel.transform, "Confirm Name", "START SHIFTING", font,
                new Vector2(470f, 76f), 28f);
            SetRect(confirmButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(470f, 76f), new Vector2(0f, -135f));

            LeaderboardNameGate nameGate = parent.gameObject.AddComponent<LeaderboardNameGate>();
            SetField(nameGate, "service", service);
            SetField(nameGate, "gameplayInput", input);
            SetField(nameGate, "game", game);
            SetField(nameGate, "gate", gate);
            SetField(nameGate, "nameInput", nameInput);
            SetField(nameGate, "confirmButton", confirmButton);
            SetField(nameGate, "errorText", errorText);
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size)
        {
            GameObject panel = CreateUIObject(name, parent);
            SetRect(panel.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), size, Vector2.zero);
            Image hitArea = panel.AddComponent<Image>();
            hitArea.color = new Color(1f, 1f, 1f, 0.001f);
            hitArea.raycastTarget = true;
            AddRoundedRect(panel.transform, "Shadow", size + new Vector2(-6f, -8f),
                new Vector2(5f, -7f), 34f, new Color(0.15f, 0.25f, 0.32f, 0.1f));
            AddRoundedRect(panel.transform, "Outline", size, Vector2.zero, 34f, Ink);
            AddRoundedRect(panel.transform, "Fill", size - new Vector2(12f, 12f),
                Vector2.zero, 28f, Paper);
            return panel;
        }

        private static Button CreateButton(Transform parent, string name, string caption,
            TMP_FontAsset font, Vector2 size, float fontSize, bool outlined = false)
        {
            GameObject buttonObject = CreateUIObject(name, parent);
            SetRect(buttonObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), size, Vector2.zero);
            RoundedRectangleGraphic graphic = buttonObject.AddComponent<RoundedRectangleGraphic>();
            ConfigureRounded(graphic, Mathf.Min(20f, size.y * 0.3f), Color.white);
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
            if (outlined)
            {
                ButtonStyleSetup.Apply(button, Mathf.Min(20f, size.y * 0.3f));
            }
            CreateText(buttonObject.transform, "Caption", caption, font,
                size - new Vector2(16f, 4f), Vector2.zero, fontSize, TextAlignmentOptions.Center, Ink);
            return button;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value,
            TMP_FontAsset font, Vector2 size, Vector2 position, float fontSize,
            TextAlignmentOptions alignment, Color color)
        {
            GameObject textObject = CreateUIObject(name, parent);
            SetRect(textObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), size, position);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            return text;
        }

        private static RoundedRectangleGraphic AddRoundedRect(Transform parent, string name,
            Vector2 size, Vector2 position, float radius, Color color)
        {
            GameObject gameObject = CreateUIObject(name, parent);
            SetRect(gameObject.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), size, position);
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

        public static void ConfigureFromEnvironment()
        {
            string url = System.Environment.GetEnvironmentVariable("SUPABASE_URL");
            string key = System.Environment.GetEnvironmentVariable("SUPABASE_PUBLISHABLE_KEY");
            if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(key))
            {
                throw new System.InvalidOperationException(
                    "SUPABASE_URL and SUPABASE_PUBLISHABLE_KEY must be provided.");
            }

            SupabaseSettings settings = GetOrCreateSettings();
            SetField(settings, "projectUrl", url.Trim());
            SetField(settings, "publishableKey", key.Trim());
            AssetDatabase.SaveAssets();
            Debug.Log("Supabase public leaderboard configuration saved.");
        }

        private static SupabaseSettings GetOrCreateSettings()
        {
            SupabaseSettings settings = AssetDatabase.LoadAssetAtPath<SupabaseSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<SupabaseSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
                AssetDatabase.SaveAssets();
            }

            return settings;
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

        private static void SetRect(RectTransform rect, Vector2 anchor, Vector2 pivot,
            Vector2 size, Vector2 position)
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
