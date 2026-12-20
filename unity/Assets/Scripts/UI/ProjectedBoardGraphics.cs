using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    [Serializable]
    public sealed class BoardLook
    {
        public BoardWoodPalette woodPalette = BoardWoodPalette.PastelPinkTray;
        [Range(0, 1)] public float perspectiveStrength = 1;
        [Range(.85f, 1)] public float topWidthRatio = .93f;
        [Range(.012f, .048f)] public float frameThickness = .026f;
        [Range(.002f, .015f)] public float padding = .004f;
        [Range(.01f, .065f)] public float cellGap = .025f;
        [Range(.75f, .90f)] public float itemScale = .87f;
        public Vector2 itemOffset = Vector2.zero;
        [Range(0, 1)] public float itemShadowStrength = .32f;
        [Range(.2f, .55f)] public float redZoneOpacity = .31f;
        [Range(.012f, .045f)] public float redZoneBorderThickness = .022f;
        [Range(.65f, .94f)] public float soldOutScale = .89f;
        [Range(0, 1)] public float imprintStrength = .72f;
        [Range(.40f, .80f)] public float stampDuration = .60f;
        [Range(.0f, .08f)] public float woodCompression = .07f;
        [Range(0, 1)] public float impactStrength = .86f;
    }

    public sealed class BoardTrayGraphic : MaskableGraphic
    {
        private BoardProjection projection;
        private bool frame;
        private BoardWoodColors wood;

        internal void SetProjection(BoardProjection value, bool drawFrame, BoardWoodColors colors)
        {
            projection = value;
            frame = drawFrame;
            wood = colors;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (projection.Width <= 0) return;
            float rim = (float)projection.Rim;
            float pad = (float)projection.Padding;
            if (frame)
            {
                Round(mesh, rim + pad, rim * 1.8f, -(float)projection.Depth,
                    wood.Depth.Bottom, wood.Depth.Top);
                Round(mesh, rim + pad, rim * 1.8f, 0,
                    wood.OuterRim.Bottom, wood.OuterRim.Top);
                Round(mesh, rim * .88f + pad, rim * 1.62f, 0,
                    wood.Bevel.Bottom, wood.Bevel.Top);
                Round(mesh, rim * .73f + pad, rim * 1.48f, 0,
                    wood.Frame.Bottom, wood.Frame.Top);
                Round(mesh, rim * .23f + pad, rim * 1.04f, 0,
                    wood.InnerWall.Bottom, wood.InnerWall.Top);
            }
            else
            {
                Round(mesh, pad, rim * .81f, 0,
                    wood.Backing.Bottom, wood.Backing.Top);
            }
        }

        private void Round(VertexHelper mesh, float outset, float radius, float depth, Color bottom, Color top)
        {
            float width = (float)projection.Width, height = (float)projection.Height;
            float left = -outset, right = width + outset, low = -outset, high = height + outset;
            int start = mesh.currentVertCount;
            Add(width * .5f, height * .5f);
            const int steps = 7;
            for (int corner = 0; corner < 4; corner++)
            {
                float x = corner == 0 || corner == 3 ? right - radius : left + radius;
                float y = corner < 2 ? high - radius : low + radius;
                for (int i = 0; i <= steps; i++)
                {
                    float angle = (corner + i / (float)steps) * Mathf.PI * .5f;
                    Add(x + Mathf.Cos(angle) * radius, y + Mathf.Sin(angle) * radius);
                }
            }
            int points = 4 * (steps + 1);
            for (int i = 0; i < points; i++)
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points);

            void Add(float x, float y)
            {
                var p = projection.Project(x, y);
                mesh.AddVert(new Vector3((float)p.X, (float)p.Y + depth),
                    Color.Lerp(bottom, top, Mathf.InverseLerp(low, high, y)), Vector2.zero);
            }
        }
    }

    // Remap standard Image vertices to a quadrilateral while keeping the sprite's UVs.
    public sealed class BoardTileWarp : BaseMeshEffect
    {
        private Vector2 bottomLeft, topLeft, topRight, bottomRight;

        public void SetCorners(Vector2 bl, Vector2 tl, Vector2 tr, Vector2 br)
        {
            bottomLeft = bl;
            topLeft = tl;
            topRight = tr;
            bottomRight = br;
            graphic.SetVerticesDirty();
        }

        public void CopyTo(BoardTileWarp target) =>
            target.SetCorners(bottomLeft, topLeft, topRight, bottomRight);

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || bottomLeft == topRight) return;
            var rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                float u = (vertex.position.x - rect.xMin) / rect.width;
                float v = (vertex.position.y - rect.yMin) / rect.height;
                var p = Vector2.LerpUnclamped(Vector2.LerpUnclamped(bottomLeft, bottomRight, u),
                    Vector2.LerpUnclamped(topLeft, topRight, u), v);
                vertex.position = Vector2.Scale(p, rect.size) + rect.center;
                mesh.SetUIVertex(vertex, i);
            }
        }
    }

    public sealed class BoardItemShadow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            var faded = color;
            faded.a = 0;
            mesh.AddVert(rect.center, color, Vector2.zero);
            const int steps = 24;
            for (int i = 0; i < steps; i++)
            {
                float t = i * (2 * Mathf.PI / steps);
                var direction = new Vector2(Mathf.Cos(t), Mathf.Sin(t));
                mesh.AddVert(rect.center + Vector2.Scale(direction, rect.size * .5f), faded, Vector2.zero);
                mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % steps);
            }
        }
    }

    public sealed class BoardZoneGraphic : MaskableGraphic
    {
        private readonly HashSet<int> cells = new HashSet<int>();
        private BoardProjection projection;
        private float opacity, border;
        private bool urgent, reduced;

        public void SetProjection(BoardProjection value, BoardLook look)
        {
            projection = value;
            opacity = look.redZoneOpacity;
            border = look.redZoneBorderThickness;
            SetVerticesDirty();
        }

        public void Show(HashSet<int> zone, bool imminent, bool reducedMotion)
        {
            bool changed = !cells.SetEquals(zone) || urgent != imminent;
            reduced = reducedMotion;
            urgent = imminent;
            if (changed)
            {
                cells.Clear();
                cells.UnionWith(zone);
                SetVerticesDirty();
            }
            if (reducedMotion || cells.Count == 0)
                canvasRenderer.SetAlpha(1f);
        }

        private void Update()
        {
            if (reduced || cells.Count == 0) return;
            // Smooth continuous LED shelf breathing: calm subtle glow on 2+ moves, sharper warm pulse on 1 move / imminent.
            float speed = urgent ? 6.2f : 2.4f;
            float depth = urgent ? .26f : .14f;
            float wave = .5f + .5f * Mathf.Sin(Time.unscaledTime * speed);
            canvasRenderer.SetAlpha(1f - depth * (1f - wave));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (projection.Width <= 0 || cells.Count == 0) return;

            // Option B (Under-Slot LED Shelf Rim, no motes):
            // Keep cell centers 100% clear so groceries never look washed out; render a crisp luminous LED rim
            // + soft inward-fading halo along each threatened cell's true 2.5D projected slot perimeter.
            Color rimCore = urgent
                ? new Color(1f, .66f, .16f, .96f)      // Warm Amber-Gold LED on Imminent (1 MOVE / <= 2.5s)
                : new Color(.74f, .31f, .88f, .84f);   // Rival Orchid-Violet LED on Warning (2+ MOVES)
            Color rimHot = urgent
                ? new Color(1f, .93f, .64f, .88f)
                : new Color(.95f, .76f, 1f, .62f);
            Color haloEdge = urgent
                ? new Color(1f, .46f, .18f, .34f)
                : new Color(.72f, .24f, .86f, .24f);
            Color haloFade = new Color(haloEdge.r, haloEdge.g, haloEdge.b, 0f);

            float rimFrac = urgent ? .072f : .058f;
            float hotFrac = urgent ? .028f : .022f;
            float haloFrac = urgent ? .22f : .17f;

            foreach (int cell in cells)
            {
                var b = projection.Bounds(cell);
                double inset = Math.Min(b.W, b.H) * .012;
                double x0 = b.X + inset, y0 = b.Y + inset, x1 = b.X + b.W - inset, y1 = b.Y + b.H - inset;
                double w = x1 - x0, h = y1 - y0;

                // 1. Soft inward-fading LED glow halo around the 4 slot walls (0% alpha in the center!)
                FrameGradient(mesh, x0, y0, x1, y1, w * haloFrac, h * haloFrac, haloEdge, haloFade);
                // 2. Main luminous LED rim along the slot edge
                FrameSolid(mesh, x0, y0, x1, y1, w * rimFrac, h * rimFrac, rimCore);
                // 3. Crisp bright inner LED specular hairline
                double hOffX = w * (rimFrac * .30), hOffY = h * (rimFrac * .30);
                FrameSolid(mesh, x0 + hOffX, y0 + hOffY, x1 - hOffX, y1 - hOffY, w * hotFrac, h * hotFrac, rimHot);
            }
        }

        private void FrameSolid(VertexHelper mesh, double x0, double y0, double x1, double y1, double tx, double ty, Color color)
        {
            Vector2 obl = Point(x0, y0), otl = Point(x0, y1), otr = Point(x1, y1), obr = Point(x1, y0);
            Vector2 ibl = Point(x0 + tx, y0 + ty), itl = Point(x0 + tx, y1 - ty), itr = Point(x1 - tx, y1 - ty), ibr = Point(x1 - tx, y0 + ty);
            Quad(mesh, obl, otl, itl, ibl, color);
            Quad(mesh, otl, otr, itr, itl, color);
            Quad(mesh, otr, obr, ibr, itr, color);
            Quad(mesh, obr, obl, ibl, ibr, color);
        }

        private void FrameGradient(VertexHelper mesh, double x0, double y0, double x1, double y1, double tx, double ty, Color outerColor, Color innerColor)
        {
            Vector2 obl = Point(x0, y0), otl = Point(x0, y1), otr = Point(x1, y1), obr = Point(x1, y0);
            Vector2 ibl = Point(x0 + tx, y0 + ty), itl = Point(x0 + tx, y1 - ty), itr = Point(x1 - tx, y1 - ty), ibr = Point(x1 - tx, y0 + ty);
            QuadGrad(mesh, obl, otl, itl, ibl, outerColor, outerColor, innerColor, innerColor);
            QuadGrad(mesh, otl, otr, itr, itl, outerColor, outerColor, innerColor, innerColor);
            QuadGrad(mesh, otr, obr, ibr, itr, outerColor, outerColor, innerColor, innerColor);
            QuadGrad(mesh, obr, obl, ibl, ibr, outerColor, outerColor, innerColor, innerColor);
        }

        private Vector2 Point(double x, double y)
        {
            var p = projection.Project(x, y);
            return new Vector2((float)p.X, (float)p.Y);
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            QuadGrad(mesh, a, b, c, d, color, color, color, color);
        }

        private static void QuadGrad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, ca, Vector2.zero);
            mesh.AddVert(b, cb, Vector2.zero);
            mesh.AddVert(c, cc, Vector2.zero);
            mesh.AddVert(d, cd, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
