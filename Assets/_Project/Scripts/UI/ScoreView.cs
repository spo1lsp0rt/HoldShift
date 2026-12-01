using System;
using HoldShift.Gameplay;
using TMPro;
using UnityEngine;

namespace HoldShift.UI
{
    [DisallowMultipleComponent]
    public sealed class ScoreView : MonoBehaviour
    {
        [SerializeField] private HoldShiftGame game;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text[] outlineTexts = Array.Empty<TMP_Text>();
        [SerializeField] private RectTransform motionRoot;
        [SerializeField] private ShiftVisualProfile profile;

        private Vector2 restPosition;
        private string displayedScore;
        private Material textMaterial;
        private bool glowEnabled;

        private void Awake()
        {
            if (motionRoot == null)
            {
                motionRoot = scoreText != null ? scoreText.rectTransform : transform as RectTransform;
            }

            restPosition = motionRoot != null ? motionRoot.anchoredPosition : Vector2.zero;
        }

        private void Start()
        {
            if (scoreText != null)
            {
                textMaterial = scoreText.fontMaterial;
            }
        }

        private void Update()
        {
            if (game == null || scoreText == null || motionRoot == null || profile == null)
            {
                return;
            }

            float charge = game.Charge;
            string score = HoldShiftGame.FormatScore(game.Score);
            if (score != displayedScore)
            {
                displayedScore = score;
                scoreText.SetText(score);
                foreach (TMP_Text outline in outlineTexts)
                {
                    if (outline != null)
                    {
                        outline.SetText(score);
                    }
                }
            }

            scoreText.color = profile.EvaluateColor(charge);

            float time = Time.unscaledTime;
            float beatWeight = profile.EvaluateBeat(charge);
            float beatPhase = time * profile.BeatsPerSecond * Mathf.PI * 2f;
            float beatWave = Mathf.Sin(beatPhase);
            float scale = profile.EvaluateScale(charge) *
                (1f + beatWeight * profile.BeatScalePulse * (0.5f + 0.5f * beatWave));
            motionRoot.localScale = Vector3.one * scale;
            motionRoot.localRotation = Quaternion.Euler(0f, 0f,
                beatWeight * profile.BeatRotation * beatWave);

            float vibration = profile.EvaluateVibration(charge);
            Vector2 vibrationOffset = new(
                Mathf.Sin(time * 163f) * vibration,
                Mathf.Cos(time * 137f) * vibration * 0.65f);

            float shake = profile.EvaluateShake(charge);
            Vector2 shakeOffset = new Vector2(
                Mathf.Sin(time * 79f) + Mathf.Sin(time * 131f) * 0.5f,
                Mathf.Cos(time * 97f) + Mathf.Sin(time * 113f) * 0.5f) * (shake * 0.5f);

            motionRoot.anchoredPosition = restPosition + vibrationOffset + shakeOffset;
            UpdateGlow(charge);
        }

        private void UpdateGlow(float charge)
        {
            if (textMaterial == null)
            {
                return;
            }

            float glow = profile.EvaluateGlow(charge);
            bool shouldGlow = glow > 0.001f;
            if (shouldGlow != glowEnabled)
            {
                glowEnabled = shouldGlow;
                if (glowEnabled)
                {
                    textMaterial.EnableKeyword(ShaderUtilities.Keyword_Glow);
                }
                else
                {
                    textMaterial.DisableKeyword(ShaderUtilities.Keyword_Glow);
                }
            }

            textMaterial.SetColor(ShaderUtilities.ID_GlowColor, new Color(0.8f, 0.94f, 1f, 1f));
            textMaterial.SetFloat(ShaderUtilities.ID_GlowPower, glow);
        }
    }
}
