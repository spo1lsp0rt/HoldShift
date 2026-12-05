using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HoldShift.UI
{
    [AddComponentMenu("UI/Volume Icon Graphic")]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VolumeIconGraphic : MaskableGraphic
    {
        [SerializeField, Range(0f, 1f)] private float volume = 1f;

        public float Volume
        {
            get => volume;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(volume, clamped))
                {
                    return;
                }

                volume = clamped;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rect = GetPixelAdjustedRect();
            float size = Mathf.Min(rect.width, rect.height);
            if (size <= 0f)
            {
                return;
            }

            Vector2 center = rect.center;
            Vector2[] speaker =
            {
                Point(center, size, -0.38f, -0.14f),
                Point(center, size, -0.18f, -0.14f),
                Point(center, size, 0.04f, -0.36f),
                Point(center, size, 0.04f, 0.36f),
                Point(center, size, -0.18f, 0.14f),
                Point(center, size, -0.38f, 0.14f)
            };
            AddFilledPolygon(vertexHelper, speaker);

            if (volume <= 0.001f)
            {
                AddLine(vertexHelper, Point(center, size, 0.18f, -0.13f),
                    Point(center, size, 0.4f, 0.13f), size * 0.045f);
                AddLine(vertexHelper, Point(center, size, 0.18f, 0.13f),
                    Point(center, size, 0.4f, -0.13f), size * 0.045f);
                return;
            }

            AddArc(vertexHelper, center + new Vector2(size * 0.02f, 0f), size * 0.22f, size * 0.04f);
            if (volume > 0.5f)
            {
                AddArc(vertexHelper, center + new Vector2(size * 0.02f, 0f), size * 0.37f, size * 0.04f);
            }
        }

        private static Vector2 Point(Vector2 center, float size, float x, float y)
        {
            return center + new Vector2(x, y) * size;
        }

        private void AddFilledPolygon(VertexHelper vertexHelper, IReadOnlyList<Vector2> points)
        {
            int start = vertexHelper.currentVertCount;
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;
            foreach (Vector2 point in points)
            {
                vertex.position = point;
                vertexHelper.AddVert(vertex);
            }

            for (int index = 1; index < points.Count - 1; index++)
            {
                vertexHelper.AddTriangle(start, start + index, start + index + 1);
            }
        }

        private void AddArc(VertexHelper vertexHelper, Vector2 center, float radius, float thickness)
        {
            const int segments = 12;
            for (int index = 0; index < segments; index++)
            {
                float startAngle = Mathf.Lerp(-52f, 52f, index / (float)segments) * Mathf.Deg2Rad;
                float endAngle = Mathf.Lerp(-52f, 52f, (index + 1) / (float)segments) * Mathf.Deg2Rad;
                Vector2 start = center + new Vector2(Mathf.Cos(startAngle), Mathf.Sin(startAngle)) * radius;
                Vector2 end = center + new Vector2(Mathf.Cos(endAngle), Mathf.Sin(endAngle)) * radius;
                AddLine(vertexHelper, start, end, thickness);
            }
        }

        private void AddLine(VertexHelper vertexHelper, Vector2 start, Vector2 end, float thickness)
        {
            Vector2 direction = (end - start).normalized;
            Vector2 normal = new(-direction.y, direction.x);
            Vector2 offset = normal * (thickness * 0.5f);
            int index = vertexHelper.currentVertCount;
            UIVertex vertex = UIVertex.simpleVert;
            vertex.color = color;

            vertex.position = start - offset;
            vertexHelper.AddVert(vertex);
            vertex.position = start + offset;
            vertexHelper.AddVert(vertex);
            vertex.position = end + offset;
            vertexHelper.AddVert(vertex);
            vertex.position = end - offset;
            vertexHelper.AddVert(vertex);

            vertexHelper.AddTriangle(index, index + 1, index + 2);
            vertexHelper.AddTriangle(index, index + 2, index + 3);
        }
    }
}
