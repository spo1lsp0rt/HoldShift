using System;
using System.Globalization;
using HoldShift.Core;
using UnityEngine;

namespace HoldShift.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class HoldShiftGame : MonoBehaviour
    {
        [SerializeField] private ShiftInputController input;
        [SerializeField, Min(0.1f)] private float chargeUpSeconds = 9f;
        [SerializeField, Min(0.1f)] private float chargeDownSeconds = 1.25f;
        [SerializeField, Min(0f)] private double basePointsPerSecond = 8d;
        [SerializeField, Min(0f)] private float exponent = 10f;

        private bool wasHeld;

        public double Score { get; private set; }
        public float Charge { get; private set; }
        public bool IsHeld { get; private set; }

        public event Action<bool> HoldChanged;

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            IsHeld = input != null && input.IsHeld;

            if (IsHeld != wasHeld)
            {
                wasHeld = IsHeld;
                HoldChanged?.Invoke(IsHeld);
            }

            float direction = IsHeld ? 1f / chargeUpSeconds : -1f / chargeDownSeconds;
            Charge = Mathf.Clamp01(Charge + direction * deltaTime);

            if (IsHeld && deltaTime > 0f)
            {
                double multiplier = Math.Pow(2d, Charge * exponent);
                Score += basePointsPerSecond * multiplier * deltaTime;
            }
        }

        private void OnDisable()
        {
            IsHeld = false;
            if (wasHeld)
            {
                wasHeld = false;
                HoldChanged?.Invoke(false);
            }
        }

        public static string FormatScore(double score)
        {
            if (score < 1000d)
            {
                return Math.Floor(Math.Max(0d, score)).ToString("0", CultureInfo.InvariantCulture);
            }

            if (score >= 1e15d)
            {
                return score.ToString("0.00e+0", CultureInfo.InvariantCulture);
            }

            string[] suffixes = { "K", "M", "B", "T" };
            double value = score;
            int suffix = -1;
            do
            {
                value /= 1000d;
                suffix++;
            }
            while (value >= 1000d && suffix < suffixes.Length - 1);

            int decimals = value >= 100d ? 0 : value >= 10d ? 1 : 2;
            return value.ToString("F" + decimals, CultureInfo.InvariantCulture) + suffixes[suffix];
        }
    }
}
