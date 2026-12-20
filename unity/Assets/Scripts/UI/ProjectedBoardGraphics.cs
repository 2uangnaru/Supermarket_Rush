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
            // H2-T4 Warm Berry-Plum calm Rhythm B breathing (~3.2s at 2+ MOVES, ~1.85s at 1 MOVE), locked in phase with tile floor.
            float speed = urgent ? 3.4f : 1.95f;
            float depth = urgent ? .20f : .18f;
            float wave = .5f + .5f * Mathf.Sin(Time.unscaledTime * speed);
            canvasRenderer.SetAlpha(1f - depth * (1f - wave));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (projection.Width <= 0 || cells.Count == 0) return;

            // H2-T4 (Warm Berry-Plum Recessed Zone + Bulletproof Inward-Aligned 3D Mulberry & Soft Rose-Lavender/Gold Rounded Frame):
            // - Outer edge of border sits strictly at off=0 along the tile boundary (zero bleed onto the pink board frame!).
            // - All offsets stay strictly < convexR (0.142 * Cell) so rounded corners never pinch or self-intersect.
            // - Supports any zone topology: 1x1, 2x2, 2x3, L-shape, or split Adaptive zones.
            var loops = TraceOuterLoops();
            if (loops.Count == 0) return;

            Color haloCol = urgent
                ? new Color(.92f, .32f, .64f, .34f)
                : new Color(.925f, .729f, .886f, .22f);
            Color haloFade = new Color(haloCol.r, haloCol.g, haloCol.b, 0f);
            Color outerDark = new Color(.345f, .098f, .353f, .98f); // Deep Mulberry #58195A — warm Rival berry contrast, zero glare
            Color coreCol = urgent
                ? new Color(1f, .92f, .96f, 1f)         // Crisp Pearl-Rose Cream #FFEBF5 on Imminent (1 MOVE / <= 2.5s), cohesive with T4 Berry
                : new Color(.941f, .800f, .910f, .96f); // Soft Rose-Lavender #F0CCE8 on Warning (2+ MOVES)

            double cellSize = projection.Cell;
            double convexR = cellSize * .142;
            double concaveR = cellSize * .090;
            double rimWidth = cellSize * (urgent ? .082 : .070);
            double coreOuter = -rimWidth * .26;
            double coreInner = -rimWidth * .74;
            // Keep inward halo strictly < convexR (<= 0.130 * Cell) so inner corner vertices never cross/pinch!
            double haloInner = -Math.Min(convexR * .92, rimWidth + cellSize * (urgent ? .062 : .052));
            double haloOuter = cellSize * (urgent ? .024 : .018);

            foreach (var rawLoop in loops)
            {
                var smooth = BuildRoundedLoop(rawLoop, convexR, concaveR);
                if (smooth.Count < 3) continue;
                var normals = ComputeOutwardNormals(smooth);

                // 1. Soft plum/magenta glow strictly inside the border (+ tiny 2% outer feather within board padding)
                AddProjectedRibbon(mesh, smooth, normals, 0.0, haloOuter, haloCol, haloFade);
                AddProjectedRibbon(mesh, smooth, normals, haloInner, -rimWidth * .85, haloFade, haloCol);
                // 2. Bold dark-plum 3D contrast frame seated cleanly inward from the outer boundary (0 bleed on board frame!)
                AddProjectedRibbon(mesh, smooth, normals, -rimWidth, 0.0, outerDark, outerDark);
                // 3. Luminous lilac (2+M) / warning gold (1M) glossy inner core nested inside the dark-plum frame
                AddProjectedRibbon(mesh, smooth, normals, coreInner, coreOuter, coreCol, coreCol);
            }
        }

        private double GridX(int gx) => gx <= 0 ? 0.0 : (gx >= projection.Columns ? projection.Width : gx * (projection.Cell + projection.Gap) - projection.Gap * .5);
        private double GridY(int gy) => gy <= 0 ? 0.0 : (gy >= projection.Rows ? projection.Height : gy * (projection.Cell + projection.Gap) - projection.Gap * .5);

        private struct DirEdge { public int X0, Y0, X1, Y1; public bool Used; }

        private List<List<(double X, double Y)>> TraceOuterLoops()
        {
            var edges = new List<DirEdge>();
            int cols = projection.Columns, rows = projection.Rows;
            foreach (int cell in cells)
            {
                int r = cell / cols, c = cell % cols;
                int y = rows - 1 - r;
                int mask = projection.ZoneEdges(cell, cells);
                // Clockwise directed edges (zone interior is always to the RIGHT of edge direction)
                if ((mask & 1) != 0) edges.Add(new DirEdge { X0 = c, Y0 = y, X1 = c, Y1 = y + 1 });
                if ((mask & 2) != 0) edges.Add(new DirEdge { X0 = c, Y0 = y + 1, X1 = c + 1, Y1 = y + 1 });
                if ((mask & 4) != 0) edges.Add(new DirEdge { X0 = c + 1, Y0 = y + 1, X1 = c + 1, Y1 = y });
                if ((mask & 8) != 0) edges.Add(new DirEdge { X0 = c + 1, Y0 = y, X1 = c, Y1 = y });
            }

            var outgoing = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < edges.Count; i++)
            {
                var key = (edges[i].X0, edges[i].Y0);
                if (!outgoing.TryGetValue(key, out var list)) { list = new List<int>(); outgoing[key] = list; }
                list.Add(i);
            }

            var loops = new List<List<(double X, double Y)>>();
            for (int start = 0; start < edges.Count; start++)
            {
                if (edges[start].Used) continue;
                var gridPts = new List<(int X, int Y)>();
                int curIdx = start;
                int safety = edges.Count + 2;
                while (safety-- > 0)
                {
                    var e = edges[curIdx];
                    e.Used = true;
                    edges[curIdx] = e;
                    gridPts.Add((e.X0, e.Y0));
                    int dx = e.X1 - e.X0, dy = e.Y1 - e.Y0;
                    if (!outgoing.TryGetValue((e.X1, e.Y1), out var nextList)) break;
                    int best = -1, bestRank = -1;
                    for (int k = 0; k < nextList.Count; k++)
                    {
                        int ni = nextList[k];
                        if (edges[ni].Used) continue;
                        int ndx = edges[ni].X1 - edges[ni].X0, ndy = edges[ni].Y1 - edges[ni].Y0;
                        // Prefer right turn (convex exterior), then straight, then left turn (keeps diagonally touching cells separate)
                        int cross = dx * ndy - dy * ndx;
                        int rank = cross < 0 ? 3 : (cross == 0 ? 2 : 1);
                        if (rank > bestRank) { bestRank = rank; best = ni; }
                    }
                    if (best < 0) break;
                    curIdx = best;
                }

                // Remove collinear intermediate grid points so each straight side is a single segment
                var simplified = new List<(double X, double Y)>();
                int n = gridPts.Count;
                for (int i = 0; i < n; i++)
                {
                    var pPrev = gridPts[(i - 1 + n) % n];
                    var pCur = gridPts[i];
                    var pNext = gridPts[(i + 1) % n];
                    int dx1 = pCur.X - pPrev.X, dy1 = pCur.Y - pPrev.Y;
                    int dx2 = pNext.X - pCur.X, dy2 = pNext.Y - pCur.Y;
                    if (dx1 * dy2 - dy1 * dx2 != 0)
                        simplified.Add((GridX(pCur.X), GridY(pCur.Y)));
                }
                if (simplified.Count >= 3) loops.Add(simplified);
            }
            return loops;
        }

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
