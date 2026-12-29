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
        public const double MinVerticalGapRatio = 0.020;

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

            // Compact Option 1 header (no horizontal Warning pill below VS): frees vertical space for a larger, airier board.
            double baseHeader = h * 0.226;
            double baseFooter = Math.Max(h * 0.135, Math.Min(h * 0.155, w * 0.30));
            double verticalGap = h * MinVerticalGapRatio;
            double basePlayHeight = h - baseHeader - baseFooter - 2 * verticalGap;
            double gridGap = w * 0.008;
            double cell = Math.Min((w * 0.968 - (columns - 1) * gridGap) / columns,
                (basePlayHeight - (rows - 1) * gridGap) / rows);
            if (cell <= 0) throw new ArgumentOutOfRangeException("Board cannot fit.");

            double bw = columns * cell + (columns - 1) * gridGap;
            double bh = rows * cell + (rows - 1) * gridGap;

            // On tall portrait screens where the board is width-limited, invest surplus height into
            // HUD readability (header) while keeping VS snug above the board (Option 1).
            double surplus = Math.Max(0, basePlayHeight - bh);
            double desiredHeader = Math.Min(w * 0.655, h * 0.296);
            double headerGrow = Math.Max(0, Math.Min(desiredHeader - baseHeader, surplus * 0.56));
            double header = baseHeader + headerGrow;
            double remaining = Math.Max(0, surplus - headerGrow);

            // On tall portrait screens where surplus exists, invest into a taller solid checkout counter
            // anchored flush to the bottom (leaving safe lower fascia room for a future Ad Banner)
            // without ever shrinking the gameplay board.
            double footerGrow = Math.Max(0, Math.Min(h * 0.048, remaining * 0.72));
            double footerY = 0;
            double footer = baseFooter + footerGrow;

            // Give the compact HUD 5% more height from the counter fascia after fitting the grid.
            // Header + footer stays constant, preserving square cells, both board gaps and reaction space.
            double extraHudHeight = header * 0.05;
            header += extraHudHeight;
            footer -= extraHudHeight;
            double playBottom = footerY + footer + verticalGap;
            double playTop = h - header - verticalGap;
            double playSlack = Math.Max(0, (playTop - playBottom) - bh);
            double minReaction = w * 0.12;
            double boardDrop = playSlack > minReaction
                ? Math.Min((playSlack - minReaction) * 0.35, h * 0.028)
                : Math.Min(playSlack * 0.15, h * 0.015);
            double by = playTop - bh - boardDrop;
            if (by < playBottom) by = playBottom;
            double reactionH = Math.Max(0, by - playBottom);

            return new MobileGeometry(
                new LayoutRect(x, 0, w, h),
                new LayoutRect(x, h - header, w, header),
                new LayoutRect(x + (w - bw) / 2, by, bw, bh),
                new LayoutRect(x, footerY, w, footer),
                new LayoutRect(x, playBottom, w, reactionH),
                cell, gridGap, reactionH >= minReaction);
        }
    }
}
