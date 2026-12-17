using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    // Resamples the existing slats along the curved interior of MAIN_CHECKOUT_BG.
    // Source and destination use the same cross section so UVs never sample the rails.
    internal sealed class CheckoutBeltGraphic : MaskableGraphic
    {
        // Height from the top of the 941×1672 plate, then the interior edges in pixels.
        private static readonly Vector3[] InnerEdges =
        {
            new Vector3(505, 498, 621), new Vector3(520, 521, 642), new Vector3(550, 557, 675),
            new Vector3(585, 566, 689), new Vector3(600, 562, 689), new Vector3(630, 530, 678),
            new Vector3(670, 473, 639), new Vector3(710, 432, 599), new Vector3(750, 407, 578),
            new Vector3(790, 395, 577), new Vector3(830, 407, 590), new Vector3(870, 430, 615),
            new Vector3(910, 450, 637), new Vector3(950, 461, 653), new Vector3(990, 462, 661),
            new Vector3(1030, 455, 663), new Vector3(1065, 443, 657), new Vector3(1100, 425, 646),
            new Vector3(1140, 403, 632), new Vector3(1180, 386, 619), new Vector3(1220, 370, 607),
            new Vector3(1260, 362, 597), new Vector3(1300, 357, 590), new Vector3(1316, 359, 585)
        };

        private Texture plate;
        private float travel, opacity;

        public override Texture mainTexture => plate != null ? plate : base.mainTexture;

        internal void Bind(Texture texture)
        {
            plate = texture;
            raycastTarget = false;
            enabled = false;
        }

        internal void Present(float position, float alpha)
        {
            enabled = plate != null && alpha > .002f;
            if (!enabled) return;
            travel = position;
            opacity = alpha;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!enabled) return;

            const int columns = 4, rows = 166;
            const float top = 523, bottom = 1316;
            var bounds = rectTransform.rect;
            var vertex = UIVertex.simpleVert;
            for (int row = 0; row <= rows; row++)
            {
                float y = Mathf.Lerp(top, bottom, row / (float)rows);
                var edges = At(y);
                float offset = travel * Mathf.Lerp(20, 51, (y - top) / (bottom - top));
                float sourceY = Mathf.Max(InnerEdges[0].x, y - offset);
                var sourceEdges = At(sourceY);
                float fade = Mathf.SmoothStep(0, 1, (y - top) / 63) *
                    Mathf.SmoothStep(0, 1, (bottom - y) / 43) * opacity;

                for (int col = 0; col < columns; col++)
                {
                    float feather = 6 / (edges.y - edges.x);
                    float across = col == 0 ? 0 : col == 1 ? feather : col == 2 ? 1 - feather : 1;
                    float x = Mathf.Lerp(edges.x, edges.y, across);
                    float sourceX = Mathf.Lerp(sourceEdges.x, sourceEdges.y, across);
                    float rowY = 1 - y / LevelMapLayout.ReferenceHeight;
                    vertex.position = new Vector3(bounds.xMin + bounds.width * x / LevelMapLayout.ReferenceWidth,
                        bounds.yMin + bounds.height * rowY);
                    vertex.uv0 = new Vector2(sourceX / LevelMapLayout.ReferenceWidth, 1 - sourceY / LevelMapLayout.ReferenceHeight);
                    vertex.color = new Color(1, 1, 1, col == 0 || col == columns - 1 ? 0 : fade);
                    mesh.AddVert(vertex);
                }
                if (row == 0) continue;

                for (int col = 0; col < columns - 1; col++)
                {
                    int i = (row - 1) * columns + col;
                    mesh.AddTriangle(i, i + 1, i + columns);
                    mesh.AddTriangle(i + 1, i + columns + 1, i + columns);
                }
            }
        }

        private static Vector2 At(float y)
        {
            int i = 0;
            while (i < InnerEdges.Length - 2 && y > InnerEdges[i + 1].x) i++;
            var a = InnerEdges[i];
            var b = InnerEdges[i + 1];
            float t = Mathf.InverseLerp(a.x, b.x, y);
            return new Vector2(Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.z, b.z, t));
        }
    }
}
