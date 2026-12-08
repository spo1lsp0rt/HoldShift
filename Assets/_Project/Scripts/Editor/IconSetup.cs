using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.Editor
{
    public static class IconSetup
    {
        private const string IconFolder = "Assets/_Project/Art/Icons/";
        private static readonly Color Ink = new(0.035f, 0.045f, 0.06f, 1f);

        public static Image Create(Transform parent, string name, string fileName, Vector2 size)
        {
            GameObject iconObject = new(name, typeof(RectTransform));
            iconObject.transform.SetParent(parent, false);
            RectTransform rect = iconObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;
            Image image = iconObject.AddComponent<Image>();
            Configure(image, fileName);
            return image;
        }

        public static Sprite Load(string fileName)
        {
            string path = IconFolder + fileName + ".Png";
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing icon texture at {path}");
            }

            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                throw new InvalidOperationException($"Could not load icon sprite at {path}");
            }
            return sprite;
        }

        private static void Configure(Image image, string fileName)
        {
            image.sprite = Load(fileName);
            image.color = Ink;
            image.preserveAspect = true;
            image.raycastTarget = false;
            EditorUtility.SetDirty(image);
        }
    }
}
