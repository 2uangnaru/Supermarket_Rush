using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SupermarketRush.Presentation;

namespace SupermarketRush.Mobile
{
    [Serializable]
    public sealed class BoardLook
    {
        public BoardWoodPalette woodPalette = BoardWoodPalette.PastelPinkTray;
        [Range(0, 1)] public float perspectiveStrength = 1;
        [Range(.85f, 1)] public float topWidthRatio = .93f;
        [Range(.012f, .065f)] public float frameThickness = .052f;
        [Range(.002f, .015f)] public float padding = .004f;
        [Range(.01f, .065f)] public float cellGap = .025f;
        [Range(.75f, .90f)] public float itemScale = .87f;
        public Vector2 itemOffset = Vector2.zero;
        [Range(0, 1)] public float itemShadowStrength = .32f;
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
                Round(mesh, rim + pad, rim * 1.65f, -(float)projection.Depth,
                    wood.Depth.Bottom, wood.Depth.Top);
                Round(mesh, rim + pad, rim * 1.65f, 0,
                    wood.OuterRim.Bottom, wood.OuterRim.Top);
                Round(mesh, rim * .87f + pad, rim * 1.48f, 0,
                    wood.Bevel.Bottom, wood.Bevel.Top);
                Round(mesh, rim * .72f + pad, rim * 1.34f, 0,
                    wood.Frame.Bottom, wood.Frame.Top);
                Round(mesh, rim * .16f + pad, rim * .92f, 0,
                    wood.InnerWall.Bottom, wood.InnerWall.Top);
            }
            else
            {
                Round(mesh, pad, rim * .74f, 0,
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

    // BOARD_03: one neon frame on every threatened cell, violet while there is time and red for the last move (Endless Rush look).
    // It only draws the cells it is given; RivalCountdownDisplay decides which ones, and how urgent they are.
    public sealed class BoardZoneGraphic : MaskableGraphic
    {
        public static readonly Color CountCalm = new Color32(98, 28, 176, 255), CountUrgent = new Color32(226, 28, 24, 255),
            CountOutline = new Color32(52, 8, 58, 255);
        private static readonly Color BandCalm = new Color32(150, 48, 250, 255), BandUrgent = new Color32(255, 38, 26, 255),
            CoreCalm = new Color32(248, 226, 255, 255), CoreUrgent = new Color32(255, 240, 226, 255),
            GlowCalm = new Color(.60f, .18f, 1f, .62f), GlowUrgent = new Color(1f, .14f, .06f, .72f);
        private const double Radius = .175; // Share of the cell. Inward offsets must stay below it so that corners never cross.

        private readonly List<CellWarning> cells = new List<CellWarning>();
        private readonly HashSet<int> zone = new HashSet<int>(); // Cells that still hold something to take.
        private BoardProjection projection;
        private float urgency;

        public void SetProjection(BoardProjection value)
        {
            projection = value;
            SetVerticesDirty();
        }

        public void Show(List<CellWarning> warnings, float urgencyWeight, float alpha)
        {
            bool changed = cells.Count != warnings.Count || cells.Count != 0 && Mathf.Abs(urgency - urgencyWeight) > .001f;
            for (int i = 0; i < cells.Count && !changed; i++)
                changed = cells[i].Cell != warnings[i].Cell || cells[i].Urgent != warnings[i].Urgent || cells[i].Empty != warnings[i].Empty;
            if (changed)
            {
                urgency = urgencyWeight;
                cells.Clear();
                cells.AddRange(warnings);
                zone.Clear();
                foreach (var c in cells) if (!c.Empty) zone.Add(c.Cell);
                SetVerticesDirty();
            }
            canvasRenderer.SetAlpha(alpha);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (projection.Width <= 0 || cells.Count == 0) return;
            double unit = projection.Cell;
            var frames = new List<(List<(double X, double Y)> Path, List<(double X, double Y)> Normals, float Heat, float Alpha)>(cells.Count);
            foreach (var c in cells)
            {
                int column = c.Cell % projection.Columns, row = projection.Rows - 1 - c.Cell / projection.Columns;
                double left = GridX(column), right = GridX(column + 1), bottom = GridY(row), top = GridY(row + 1);
                var path = BuildRoundedLoop(new List<(double X, double Y)> { (left, bottom), (left, top), (right, top), (right, bottom) },
                    unit * Radius, unit * Radius);
                // A slot that is already empty has nothing left to lose: its frame stays readable but steps back.
                frames.Add((path, ComputeOutwardNormals(path), c.Urgent ? urgency : 0f, c.Empty ? .34f : 1f));
            }
            // Glow first for every cell, so that no frame is washed out by its neighbour.
            foreach (var f in frames)
            {
                Color glow = Tint(GlowCalm, GlowUrgent, f.Heat, f.Alpha), clear = new Color(glow.r, glow.g, glow.b, 0f);
                AddProjectedRibbon(mesh, f.Path, f.Normals, -unit * .03, unit * (.115 + .035 * f.Heat), glow, clear);
                AddProjectedRibbon(mesh, f.Path, f.Normals, -unit * .165, -unit * .06, clear, glow);
            }
            foreach (var f in frames)
            {
                Color band = Tint(BandCalm, BandUrgent, f.Heat, f.Alpha), core = Tint(CoreCalm, CoreUrgent, f.Heat, f.Alpha);
                AddProjectedRibbon(mesh, f.Path, f.Normals, -unit * .086, 0.0, band, band);
                AddProjectedRibbon(mesh, f.Path, f.Normals, -unit * .062, -unit * .026, core, core);
            }
            for (int i = 0; i < cells.Count; i++)
                if (frames[i].Heat > 0f && !cells[i].Empty && (projection.ZoneEdges(cells[i].Cell, zone) & 3) == 3) AddSpark(mesh, cells[i].Cell, frames[i].Heat);
        }

        private static Color Tint(Color calm, Color hot, float heat, float alpha)
        {
            var c = Color.Lerp(calm, hot, heat);
            c.a *= alpha;
            return c;
        }

        // Three short ticks off the free upper left corner: the last move has started.
        private void AddSpark(VertexHelper mesh, int cell, float heat)
        {
            double unit = projection.Cell, x = GridX(cell % projection.Columns) + unit * Radius * .4,
                y = GridY(projection.Rows - cell / projection.Columns) - unit * Radius * .4;
            Color root = BandUrgent, tip = new Color(1f, .62f, .30f, .9f * heat);
            root.a = heat;
            for (int k = -1; k <= 1; k++)
            {
                double angle = Math.PI * (.75 + .20 * k), dx = Math.Cos(angle), dy = Math.Sin(angle);
                double from = unit * .19, to = from + unit * (k == 0 ? .21 : .16) * heat, half = unit * .027;
                int v = mesh.currentVertCount;
                mesh.AddVert(Point(x + dx * from - dy * half, y + dy * from + dx * half), root, Vector2.zero);
                mesh.AddVert(Point(x + dx * from + dy * half, y + dy * from - dx * half), root, Vector2.zero);
                mesh.AddVert(Point(x + dx * to + dy * half * .45, y + dy * to - dx * half * .45), tip, Vector2.zero);
                mesh.AddVert(Point(x + dx * to - dy * half * .45, y + dy * to + dx * half * .45), tip, Vector2.zero);
                mesh.AddTriangle(v, v + 1, v + 2);
                mesh.AddTriangle(v, v + 2, v + 3);
            }
        }

        private double GridX(int gx) => gx <= 0 ? 0.0 : (gx >= projection.Columns ? projection.Width : gx * (projection.Cell + projection.Gap) - projection.Gap * .5);
        private double GridY(int gy) => gy <= 0 ? 0.0 : (gy >= projection.Rows ? projection.Height : gy * (projection.Cell + projection.Gap) - projection.Gap * .5);

        private static List<(double X, double Y)> BuildRoundedLoop(List<(double X, double Y)> corners, double convexR, double concaveR)
        {
            const int arcSteps = 5;
            var result = new List<(double X, double Y)>(corners.Count * (arcSteps + 1));
            int n = corners.Count;
            for (int i = 0; i < n; i++)
            {
                var pPrev = corners[(i - 1 + n) % n];
                var pCur = corners[i];
                var pNext = corners[(i + 1) % n];

                double v1x = pCur.X - pPrev.X, v1y = pCur.Y - pPrev.Y;
                double v2x = pNext.X - pCur.X, v2y = pNext.Y - pCur.Y;
                double len1 = Math.Sqrt(v1x * v1x + v1y * v1y);
                double len2 = Math.Sqrt(v2x * v2x + v2y * v2y);
                if (len1 < 1e-6 || len2 < 1e-6) continue;
                double d1x = v1x / len1, d1y = v1y / len1;
                double d2x = v2x / len2, d2y = v2y / len2;

                double cross = d1x * d2y - d1y * d2x; // < 0 for clockwise convex 90° right turn, > 0 for concave left turn
                double targetR = cross < 0 ? convexR : concaveR;
                double r = Math.Min(targetR, Math.Min(len1, len2) * .45);

                // Arc start & end points along the two orthogonal segments
                double sx = pCur.X - d1x * r, sy = pCur.Y - d1y * r;
                double ex = pCur.X + d2x * r, ey = pCur.Y + d2y * r;
                // Circle center is offset perpendicularly from start point by r toward turn center
                double cx = sx + d2x * r, cy = sy + d2y * r;
                double a0 = Math.Atan2(sy - cy, sx - cx);
                double a1 = Math.Atan2(ey - cy, ex - cx);
                double da = a1 - a0;
                while (da > Math.PI) da -= Math.PI * 2.0;
                while (da < -Math.PI) da += Math.PI * 2.0;

                for (int s = 0; s <= arcSteps; s++)
                {
                    double ang = a0 + da * (s / (double)arcSteps);
                    double px = cx + Math.Cos(ang) * r, py = cy + Math.Sin(ang) * r;
                    if (result.Count > 0)
                    {
                        var last = result[result.Count - 1];
                        double dx = px - last.X, dy = py - last.Y;
                        if (dx * dx + dy * dy < 1e-6) continue;
                    }
                    result.Add((px, py));
                }
            }
            if (result.Count > 1)
            {
                var first = result[0];
                var last = result[result.Count - 1];
                double dx = first.X - last.X, dy = first.Y - last.Y;
                if (dx * dx + dy * dy < 1e-6) result.RemoveAt(result.Count - 1);
            }
            return result;
        }

        private static List<(double X, double Y)> ComputeOutwardNormals(List<(double X, double Y)> pts)
        {
            int n = pts.Count;
            var normals = new List<(double X, double Y)>(n);
            for (int i = 0; i < n; i++)
            {
                var p0 = pts[(i - 1 + n) % n];
                var p1 = pts[i];
                var p2 = pts[(i + 1) % n];
                double e1x = p1.X - p0.X, e1y = p1.Y - p0.Y;
                double e2x = p2.X - p1.X, e2y = p2.Y - p1.Y;
                double l1 = Math.Sqrt(e1x * e1x + e1y * e1y);
                double l2 = Math.Sqrt(e2x * e2x + e2y * e2y);
                // Clockwise loop -> outward normal of (dx, dy) is (-dy, dx)
                double n1x = l1 > 1e-6 ? -e1y / l1 : 0, n1y = l1 > 1e-6 ? e1x / l1 : 0;
                double n2x = l2 > 1e-6 ? -e2y / l2 : 0, n2y = l2 > 1e-6 ? e2x / l2 : 0;
                double nx = n1x + n2x, ny = n1y + n2y;
                double nl = Math.Sqrt(nx * nx + ny * ny);
                if (nl < 1e-6) normals.Add((n2x, n2y));
                else normals.Add((nx / nl, ny / nl));
            }
            return normals;
        }

        private void AddProjectedRibbon(VertexHelper mesh, List<(double X, double Y)> pts, List<(double X, double Y)> normals,
            double offA, double offB, Color colA, Color colB)
        {
            int n = pts.Count;
            int baseVert = mesh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                var p = pts[i];
                var nm = normals[i];
                mesh.AddVert(Point(p.X + nm.X * offA, p.Y + nm.Y * offA), colA, Vector2.zero);
                mesh.AddVert(Point(p.X + nm.X * offB, p.Y + nm.Y * offB), colB, Vector2.zero);
            }
            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                int a0 = baseVert + i * 2, b0 = a0 + 1;
                int a1 = baseVert + next * 2, b1 = a1 + 1;
                mesh.AddTriangle(a0, a1, b1);
                mesh.AddTriangle(a0, b1, b0);
            }
        }

        private Vector2 Point(double x, double y)
        {
            var p = projection.Project(x, y);
            return new Vector2((float)p.X, (float)p.Y);
        }
    }
}
