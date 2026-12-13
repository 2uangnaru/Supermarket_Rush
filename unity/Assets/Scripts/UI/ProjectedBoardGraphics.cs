using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SupermarketRush.Mobile
{
    [Serializable]
    public sealed class BoardLook
    {
        public BoardWoodPalette woodPalette = BoardWoodPalette.WarmCaramel;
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
        [Range(0, 1)] public float imprintStrength = .54f;
        [Range(.35f, .60f)] public float stampDuration = .45f;
        [Range(.0f, .08f)] public float woodCompression = .04f;
        [Range(0, 1)] public float impactStrength = .86f;
        [Range(0, .06f)] public float staggerDelay = .035f;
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
        private float opacity, border, pulseStart;
        private bool urgent;

        public void SetProjection(BoardProjection value, BoardLook look)
        {
            projection = value;
            opacity = look.redZoneOpacity;
            border = look.redZoneBorderThickness;
            SetVerticesDirty();
        }

        public void Show(HashSet<int> zone, bool imminent, bool reducedMotion)
        {
            bool changed = !cells.SetEquals(zone);
            if (changed)
            {
                cells.Clear();
                cells.UnionWith(zone);
                SetVerticesDirty();
            }
            bool pulse = !reducedMotion && imminent && (!urgent || changed);
            urgent = imminent;
            if (pulse) pulseStart = Time.unscaledTime;
            if (!imminent || reducedMotion)
            {
                pulseStart = 0;
                canvasRenderer.SetAlpha(1);
            }
        }

        private void Update()
        {
            if (!urgent || pulseStart <= 0) return;
            float progress = (Time.unscaledTime - pulseStart) / .52f;
            canvasRenderer.SetAlpha(1 - .22f * Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI));
            if (progress >= 1) pulseStart = 0;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (projection.Width <= 0) return;
            var fill = new Color(.84f, .10f, .085f, opacity);
            foreach (int cell in cells)
            {
                var b = projection.ZoneBounds(cell);
                Quad(mesh, Point(b.X, b.Y), Point(b.X, b.Y + b.H),
                    Point(b.X + b.W, b.Y + b.H), Point(b.X + b.W, b.Y), fill);
            }
            foreach (int cell in cells)
            {
                var b = projection.ZoneBounds(cell);
                Vector2 bl = Point(b.X, b.Y), tl = Point(b.X, b.Y + b.H);
                Vector2 tr = Point(b.X + b.W, b.Y + b.H), br = Point(b.X + b.W, b.Y);
                var edges = projection.ZoneEdges(cell, cells);
                if ((edges & 1) != 0) Dash(mesh, bl, tl);
                if ((edges & 2) != 0) Dash(mesh, tl, tr);
                if ((edges & 4) != 0) Dash(mesh, tr, br);
                if ((edges & 8) != 0) Dash(mesh, br, bl);
            }
        }

        private Vector2 Point(double x, double y)
        {
            var p = projection.Project(x, y);
            return new Vector2((float)p.X, (float)p.Y);
        }

        private void Dash(VertexHelper mesh, Vector2 from, Vector2 to)
        {
            float cell = (float)projection.Cell;
            float length = (to - from).magnitude;
            Vector2 direction = (to - from) / length;
            Vector2 normal = new Vector2(direction.y, -direction.x);
            float width = cell * border;
            var dark = new Color(.60f, .08f, .06f, .72f);
            Quad(mesh, from, to, to + normal * width * 2.8f, from + normal * width * 2.8f, dark);
            var dash = new Color(1, .86f, .68f, .96f);
            Vector2 inset = normal * (width * .85f);
            for (float s = cell * .035f; s < length; s += cell * .235f)
            {
                Vector2 a = from + direction * s + inset;
                Vector2 b = from + direction * Mathf.Min(s + cell * .14f, length) + inset;
                Quad(mesh, a, b, b + normal * width, a + normal * width, dash);
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero);
            mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero);
            mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
