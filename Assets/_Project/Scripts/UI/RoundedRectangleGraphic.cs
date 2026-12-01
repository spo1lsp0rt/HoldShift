using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.UI
{
    /// <summary>
    /// Resolution-independent rounded rectangle for uGUI. It avoids texture
    /// assets, so outlined controls remain crisp and the component is portable.
    /// </summary>
    [AddComponentMenu("UI/Rounded Rectangle Graphic")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoundedRectangleGraphic : MaskableGraphic
    {
        [SerializeField, Min(0f)] private float cornerRadius = 12f;
        [SerializeField, Min(0.5f)] private float outlineThickness = 2f;
        [SerializeField] private bool filled;
        [SerializeField, Range(2, 12)] private int cornerSegments = 6;

        public float CornerRadius
        {
            get => cornerRadius;
            set
            {
                cornerRadius = Mathf.Max(0f, value);
                SetVerticesDirty();
            }
        }

        public float OutlineThickness
        {
            get => outlineThickness;
            set
            {
                outlineThickness = Mathf.Max(0.5f, value);
                SetVerticesDirty();
            }
        }

        public bool Filled
        {
            get => filled;
            set
            {
                filled = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();

            Rect rect = GetPixelAdjustedRect();
            if (rect.width <= 0f || rect.height <= 0f)
            {
                return;
            }

            float radius = Mathf.Min(
                cornerRadius,
                Mathf.Min(rect.width, rect.height) * 0.5f);
            List<Vector2> outer = BuildPerimeter(rect, radius);

            if (filled)
            {
                AddFilledMesh(vertexHelper, rect.center, outer);
                return;
            }

            float thickness = Mathf.Min(
                outlineThickness,
                Mathf.Min(rect.width, rect.height) * 0.5f);
            Rect innerRect = new(
                rect.xMin + thickness,
                rect.yMin + thickness,
                Mathf.Max(0f, rect.width - thickness * 2f),
                Mathf.Max(0f, rect.height - thickness * 2f));
            float innerRadius = Mathf.Max(0f, radius - thickness);
            List<Vector2> inner = BuildPerimeter(innerRect, innerRadius);
            AddOutlineMesh(vertexHelper, outer, inner);
        }

        private List<Vector2> BuildPerimeter(Rect rect, float radius)
        {
            int count = cornerSegments * 4;
            List<Vector2> points = new(count);
            Vector2 half = rect.size * 0.5f;
            Vector2 center = rect.center;

            AddCorner(points, center + new Vector2(half.x - radius, -half.y + radius), radius, -90f);
            AddCorner(points, center + new Vector2(half.x - radius, half.y - radius), radius, 0f);
            AddCorner(points, center + new Vector2(-half.x + radius, half.y - radius), radius, 90f);
            AddCorner(points, center + new Vector2(-half.x + radius, -half.y + radius), radius, 180f);
            return points;
        }

        private void AddCorner(
            ICollection<Vector2> points,
            Vector2 center,
            float radius,
            float startAngle)
        {
            for (int index = 0; index < cornerSegments; index++)
            {
                float t = index / (float)(cornerSegments - 1);
                float angle = (startAngle + 90f * t) * Mathf.Deg2Rad;
                points.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        private void AddFilledMesh(
            VertexHelper vertexHelper,
            Vector2 center,
            IReadOnlyList<Vector2> perimeter)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            vertex.position = center;
            vertexHelper.AddVert(vertex);

            for (int index = 0; index < perimeter.Count; index++)
            {
                vertex.position = perimeter[index];
                vertexHelper.AddVert(vertex);
            }

            for (int index = 0; index < perimeter.Count; index++)
            {
                int next = (index + 1) % perimeter.Count;
                vertexHelper.AddTriangle(0, index + 1, next + 1);
            }
        }

        private void AddOutlineMesh(
            VertexHelper vertexHelper,
            IReadOnlyList<Vector2> outer,
            IReadOnlyList<Vector2> inner)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            for (int index = 0; index < outer.Count; index++)
            {
                vertex.position = outer[index];
                vertexHelper.AddVert(vertex);
                vertex.position = inner[index];
                vertexHelper.AddVert(vertex);
            }

            for (int index = 0; index < outer.Count; index++)
            {
                int next = (index + 1) % outer.Count;
                int outerCurrent = index * 2;
                int innerCurrent = outerCurrent + 1;
                int outerNext = next * 2;
                int innerNext = outerNext + 1;

                vertexHelper.AddTriangle(outerCurrent, outerNext, innerNext);
                vertexHelper.AddTriangle(outerCurrent, innerNext, innerCurrent);
            }
        }
    }
}
