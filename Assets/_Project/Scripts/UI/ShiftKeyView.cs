using HoldShift.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.UI
{
    [DisallowMultipleComponent]
    public sealed class ShiftKeyView : MonoBehaviour
    {
        [SerializeField] private HoldShiftGame game;
        [SerializeField] private RectTransform keyRoot;
        [SerializeField] private RectTransform face;
        [SerializeField] private Graphic shadow;
        [SerializeField, Min(0f)] private float pressDepth = 18f;
        [SerializeField, Min(0.01f)] private float pressSmoothTime = 0.055f;

        private Vector2 faceRestPosition;
        private Vector3 keyRestScale;
        private Quaternion keyRestRotation;
        private Color shadowColor;
        private float pressAmount;
        private float pressVelocity;

        private void Awake()
        {
            if (keyRoot == null)
            {
                keyRoot = transform as RectTransform;
            }

            faceRestPosition = face != null ? face.anchoredPosition : Vector2.zero;
            keyRestScale = keyRoot != null ? keyRoot.localScale : Vector3.one;
            keyRestRotation = keyRoot != null ? keyRoot.localRotation : Quaternion.identity;
            shadowColor = shadow != null ? shadow.color : Color.clear;
        }

        private void Update()
        {
            if (game == null)
            {
                return;
            }

            pressAmount = Mathf.SmoothDamp(
                pressAmount,
                game.IsHeld ? 1f : 0f,
                ref pressVelocity,
                pressSmoothTime,
                Mathf.Infinity,
                Time.unscaledDeltaTime);

            if (face != null)
            {
                face.anchoredPosition = faceRestPosition + Vector2.down * (pressDepth * pressAmount);
            }

            if (shadow != null)
            {
                Color color = shadowColor;
                color.a = shadowColor.a * (1f - pressAmount * 0.35f);
                shadow.color = color;
            }

            if (keyRoot != null)
            {
                float charge = game.Charge;
                keyRoot.localScale = keyRestScale * (1f + charge * 0.025f);
                keyRoot.localRotation = keyRestRotation * Quaternion.Euler(0f, 0f,
                    Mathf.Sin(Time.unscaledTime * 2.4f) * charge * charge * 1.5f);
            }
        }
    }
}
