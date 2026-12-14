using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    internal sealed class LevelMapPath : MaskableGraphic
    {
        private LevelMapLayout.Route route;
        private float thickness;
        private bool hasLayout;

        internal void SetLayout(LevelMapLayout.Route layout, float pathWidth)
        {
            route = layout;
            thickness = pathWidth;
            hasLayout = true;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vertices)
        {
            vertices.Clear();
            if (!hasLayout) return;
            DrawStrip(vertices, 1.05f, -.12f, new Color32(134,67,65,95));
            DrawStrip(vertices, 1f, -.055f, new Color32(219,152,103,255));
            DrawStrip(vertices, .95f, 0, new Color32(249,205,147,255));
            DrawStrip(vertices, .85f, .022f, new Color32(255,228,178,255));
        }

        private void DrawStrip(VertexHelper vertices, float widthFactor, float offset, Color32 tint)
        {
            const int samples = 18;
            var rect = rectTransform.rect;
            int start = vertices.currentVertCount;
            for (int index = route.First - 1; index < route.Last; index++)
            {
                bool tail = index < route.First;
                float a = tail ? .07f : (float)LevelMapLayout.X(index);
                float b = (float)LevelMapLayout.X(index + 1);
                float y0 = (float)route.NodeY(index), y1 = (float)route.NodeY(index + 1);
                float bend = tail ? -.03f : index % 2 == 0 ? .205f : -.13f;
                if (index == -1)
                {
                    y0 -= (float)route.Spacing * 1.22f;
                    a = .17f;
                    bend = -.115f;
                }
                for (int n = tail ? 0 : 1; n <= samples; n++)
                {
                    float t = (float)n / samples;
                    float smooth = t * t * (3 - 2 * t);
                    float curve = Mathf.Sin(t * Mathf.PI);
                    float x = Mathf.Lerp(a, b, smooth) + bend * curve * curve;
                    float tangent = (b - a) * 6 * t * (1 - t) + bend * Mathf.PI * Mathf.Sin(2 * t * Mathf.PI);
                    var p = new Vector2(rect.xMin + rect.width * x,
                        rect.yMin + Mathf.Lerp(y0, y1, t) + offset * thickness);
                    var side = new Vector2(y1 - y0, -rect.width * tangent).normalized * (thickness * widthFactor * .5f);
                    int j = vertices.currentVertCount;
                    vertices.AddVert(p - side, tint, Vector2.zero);
                    vertices.AddVert(p + side, tint, Vector2.zero);
                    if (j == start) continue;
                    vertices.AddTriangle(j - 2, j - 1, j);
                    vertices.AddTriangle(j, j - 1, j + 1);
                }
            }
        }
    }
}
