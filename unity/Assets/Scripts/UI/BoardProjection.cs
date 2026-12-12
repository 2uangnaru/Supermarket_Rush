using System;
using System.Collections.Generic;

namespace SupermarketRush.Mobile
{
    // Logical coordinates start at the bottom left of the grid. Projected coordinates
    // are relative to the center of the Unity board. Row indices still start at the top.
    public readonly struct BoardProjection
    {
        public readonly int Rows, Columns;
        public readonly double Width, Height, Cell, Gap, Rim, Padding, Depth;
        public readonly double TopRatio;

        public BoardProjection(double availableWidth, double availableHeight, int rows, int columns,
            double topRatio, double strength, double frame, double padding, double gap)
        {
            Rows = rows;
            Columns = columns;
            TopRatio = 1 - (1 - topRatio) * strength;
            double edge = Math.Min(availableWidth, availableHeight);
            Rim = edge * frame;
            Padding = edge * padding;
            Depth = Rim * .58;
            double margin = 2 * (Rim + Padding);
            Cell = Math.Min((availableWidth - margin) / (columns + (columns - 1) * gap),
                (availableHeight - margin - Depth) / (rows + (rows - 1) * gap));
            Gap = Cell * gap;
            Width = columns * Cell + (columns - 1) * Gap;
            Height = rows * Cell + (rows - 1) * Gap;
        }

        public (double X, double Y) Project(double x, double y)
        {
            double v = y / Height;
            double plane = Math.Max(0, Math.Min(1, v));
            double lean = 1 - TopRatio;
            double curve = lean * .5;
            return ((x - Width * .5) * (1 - lean * plane),
                Height * ((1 + curve) * plane / (1 + curve * plane) + v - plane - .5) + Depth * .5);
        }

        public (double X, double Y) Unproject(double x, double y)
        {
            double v = (y - Depth * .5) / Height + .5;
            double lean = 1 - TopRatio;
            double curve = lean * .5;
            if (v >= 0 && v <= 1) v /= 1 + curve - curve * v;
            return (x / (1 - lean * Math.Max(0, Math.Min(1, v))) + Width * .5, v * Height);
        }

        public LayoutRect Bounds(int index)
        {
            double pitch = Cell + Gap;
            return new LayoutRect(index % Columns * pitch,
                (Rows - 1 - index / Columns) * pitch, Cell, Cell);
        }

        public LayoutRect ZoneBounds(int index)
        {
            var cell = Bounds(index);
            double left = Math.Max(0, cell.X - Gap * .5);
            double bottom = Math.Max(0, cell.Y - Gap * .5);
            return new LayoutRect(left, bottom,
                Math.Min(Width, cell.X + Cell + Gap * .5) - left,
                Math.Min(Height, cell.Y + Cell + Gap * .5) - bottom);
        }

        public bool Contains(int index, double x, double y)
        {
            var (u, v) = Unproject(x, y);
            var cell = Bounds(index);
            return Inside(u, v, cell);
        }

        public bool InsideGrid(double x, double y) => Inside(x, y, new LayoutRect(0, 0, Width, Height));

        // Left, top, right, bottom. Shared edges are internal to the union.
        public int ZoneEdges(int index, HashSet<int> zone)
        {
            int edges = 0;
            if (index % Columns == 0 || !zone.Contains(index - 1)) edges |= 1;
            if (index < Columns || !zone.Contains(index - Columns)) edges |= 2;
            if (index % Columns == Columns - 1 || !zone.Contains(index + 1)) edges |= 4;
            if (index >= (Rows - 1) * Columns || !zone.Contains(index + Columns)) edges |= 8;
            return edges;
        }

        private static bool Inside(double x, double y, LayoutRect rect) =>
            x >= rect.X && x <= rect.X + rect.W && y >= rect.Y && y <= rect.Y + rect.H;
    }
}
