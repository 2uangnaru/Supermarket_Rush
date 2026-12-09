using System;

namespace SupermarketRush.Mobile
{
    // Units are arbitrary but consistent (screen pixels or logical QA units).
    // Coordinate origin: bottom-left, relative to the safe area.
    public readonly struct LayoutRect
    {
        public readonly double X, Y, W, H;
        public LayoutRect(double x, double y, double w, double h)
        { X = x; Y = y; W = w; H = h; }
    }

    public readonly struct MobileGeometry
    {
        public readonly LayoutRect Content, Header, Board, Footer, Reaction;
        public readonly double Cell, Gap;
        public readonly bool CanPopIn;
        public MobileGeometry(LayoutRect content, LayoutRect header, LayoutRect board,
            LayoutRect footer, LayoutRect reaction, double cell, double gap, bool canPopIn)
        { Content = content; Header = header; Board = board; Footer = footer;
          Reaction = reaction; Cell = cell; Gap = gap; CanPopIn = canPopIn; }

        public static MobileGeometry Fit(double safeWidth, double safeHeight, int rows, int columns)
        {
            if (safeWidth <= 0 || safeHeight <= 0 || double.IsNaN(safeWidth) || double.IsNaN(safeHeight)
                || double.IsInfinity(safeWidth) || double.IsInfinity(safeHeight)
                || rows < 4 || rows > 8 || columns < 4 || columns > 8)
                throw new ArgumentOutOfRangeException("Invalid safe area or board size.");
            double w = Math.Min(safeWidth, safeHeight * 0.72);
            double h = safeHeight;
            double x = (safeWidth - w) / 2;
            double header = h * 0.24, footer = h * 0.15, verticalGap = h * 0.02;
            double playBottom = footer + verticalGap, playTop = h - header - verticalGap;
            double playHeight = playTop - playBottom;
            double gridGap = w * 0.008;
            double cell = Math.Min((w * 0.94 - (columns - 1) * gridGap) / columns,
                (playHeight - (rows - 1) * gridGap) / rows);
            if (cell <= 0) throw new ArgumentOutOfRangeException("Board cannot fit.");
            double bw = columns * cell + (columns - 1) * gridGap;
            double bh = rows * cell + (rows - 1) * gridGap;
            double by = playBottom + (playHeight - bh) * 0.54;
            double reactionH = Math.Max(0, by - playBottom);
            return new MobileGeometry(
                new LayoutRect(x, 0, w, h),
                new LayoutRect(x, h - header, w, header),
                new LayoutRect(x + (w - bw) / 2, by, bw, bh),
                new LayoutRect(x, 0, w, footer),
                new LayoutRect(x, playBottom, w, reactionH),
                cell, gridGap, reactionH >= w * 0.12);
        }
    }
}
