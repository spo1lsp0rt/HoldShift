using UnityEngine;

namespace HoldShift.UI
{
    [CreateAssetMenu(fileName = "ShiftVisualProfile", menuName = "HoldShift/Visual Profile")]
    public sealed class ShiftVisualProfile : ScriptableObject
    {
        [SerializeField] private Gradient scoreColors = new();
        [SerializeField] private AnimationCurve scale = AnimationCurve.EaseInOut(0f, 1f, 1f, 8f);
        [SerializeField] private AnimationCurve vibration = new(new Keyframe(0f, 0f), new Keyframe(0.18f, 0f), new Keyframe(0.45f, 7f), new Keyframe(1f, 7f));
        [SerializeField] private AnimationCurve beat = new(new Keyframe(0f, 0f), new Keyframe(0.35f, 0f), new Keyframe(0.55f, 1f), new Keyframe(1f, 1f));
        [SerializeField] private AnimationCurve shake = new(new Keyframe(0f, 0f), new Keyframe(0.65f, 0f), new Keyframe(1f, 28f));
        [SerializeField] private AnimationCurve glow = new(new Keyframe(0f, 0f), new Keyframe(0.8f, 0f), new Keyframe(1f, 0.3f));
        [SerializeField, Min(1f)] private float beatsPerMinute = 120f;
        [SerializeField, Min(0f)] private float beatScalePulse = 0.07f;
        [SerializeField, Min(0f)] private float beatRotation = 4f;

        public Color EvaluateColor(float charge) => scoreColors.Evaluate(Mathf.Clamp01(charge));
        public float EvaluateScale(float charge) => scale.Evaluate(Mathf.Clamp01(charge));
        public float EvaluateVibration(float charge) => vibration.Evaluate(Mathf.Clamp01(charge));
        public float EvaluateBeat(float charge) => beat.Evaluate(Mathf.Clamp01(charge));
        public float EvaluateShake(float charge) => shake.Evaluate(Mathf.Clamp01(charge));
        public float EvaluateGlow(float charge) => glow.Evaluate(Mathf.Clamp01(charge));
        public float BeatsPerSecond => beatsPerMinute / 60f;
        public float BeatScalePulse => beatScalePulse;
        public float BeatRotation => beatRotation;
    }
}
