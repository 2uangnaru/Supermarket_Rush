using System;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    internal enum MapNodeState { Locked, Current, Completed }

    internal static class LevelMapLayout
    {
        internal const double Focus = .333;
        internal const double Step = .197;

        internal readonly struct Route
        {
            internal readonly int First, Last, MinimumFocus, MaximumFocus;
            internal readonly double Height, Spacing, FocusY;
            internal double Travel => (MaximumFocus - MinimumFocus) * Spacing;

            internal Route(int count, int current, int range, double viewport)
            {
                MinimumFocus = Math.Max(0, current - range);
                MaximumFocus = Math.Min(count - 1, current + range);
                // Include the nodes that can enter the viewport at either scroll limit.
                First = Math.Max(0, MinimumFocus - 2);
                Last = Math.Min(count - 1, MaximumFocus + 4);
                Spacing = Step * viewport;
                FocusY = Focus * viewport;
                Height = viewport + (MaximumFocus - MinimumFocus) * Spacing;
            }

            internal double NodeY(int index) => FocusY + (index - MinimumFocus) * Spacing;
            internal double IndexAtOffset(double offset) => Spacing > 0 ? MinimumFocus + offset / Spacing : MinimumFocus;
            internal double ScrollTarget(double index) =>
                (Math.Min(MaximumFocus, Math.Max(MinimumFocus, index)) - MinimumFocus) * Spacing;
        }

        internal static Route Fit(int count, int current, int range, double viewport) =>
            new Route(count, current, Math.Max(1, range), viewport);

        internal static double X(int index)
        {
            switch (index % 4)
            {
                case 0: return .43;
                case 1: return .49;
                case 2: return .48;
                default: return .47;
            }
        }

        internal static MapNodeState State(ProgressFlow progress, int index)
        {
            if (!progress.CanPlay(index + 1)) return MapNodeState.Locked;
            return index < progress.Cleared ? MapNodeState.Completed : MapNodeState.Current;
        }
    }
}
