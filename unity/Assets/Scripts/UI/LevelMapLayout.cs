using System;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    internal enum MapNodeState { Locked, Current, Completed }

    internal static class LevelMapLayout
    {
        // Pot-Free Playfield design pixels. Slots are offsets from the current catalog position.
        internal const int ReferenceWidth = 941, ReferenceHeight = 1672;
        internal const int FirstSlot = -1, LastSlot = 3;
        private static readonly double[] SlotY = { 1534, 1258, 1048, 831, 637, 463, 438 };
        private static readonly double[] SlotWidth = { 208, 196, 207, 190, 180, 169, 154 };

        private readonly struct RoutePoint
        {
            internal readonly double Y, X, Width;
            internal RoutePoint(double y, double x, double width) { Y = y; X = x; Width = width; }
        }

        // Also sampled when rendering MAP_FIXED_PATH_01. X/Y describe the center of its walking surface.
        private static readonly RoutePoint[] Curve =
        {
            new RoutePoint(438, 554, 37),
            new RoutePoint(463, 557, 47),
            new RoutePoint(507, 632, 51),
            new RoutePoint(547, 645, 53),
            new RoutePoint(583, 609, 54),
            new RoutePoint(637, 548, 57),
            new RoutePoint(697, 507, 58),
            new RoutePoint(735, 499, 60),
            new RoutePoint(781, 526, 62),
            new RoutePoint(831, 543, 63),
            new RoutePoint(888, 590, 65),
            new RoutePoint(938, 618, 67),
            new RoutePoint(984, 608, 69),
            new RoutePoint(1048, 544, 72),
            new RoutePoint(1122, 568, 74),
            new RoutePoint(1171, 588, 76),
            new RoutePoint(1209, 565, 78),
            new RoutePoint(1258, 525, 80),
            new RoutePoint(1303, 485, 80),
            new RoutePoint(1364, 407, 87),
            new RoutePoint(1414, 377, 90),
            new RoutePoint(1468, 394, 93),
            new RoutePoint(1508, 430, 94),
            new RoutePoint(1534, 452, 94),
            new RoutePoint(1578, 475, 95),
            new RoutePoint(1610, 479, 95)
        };

        internal readonly struct MapPlacement
        {
            internal readonly double X, Y, Width;
            internal MapPlacement(double x, double y, double width) { X = x; Y = y; Width = width; }
        }

        internal static MapPlacement Placement(double slot)
        {
            slot = Clamp(slot, FirstSlot - 1, LastSlot + 1);
            int lower = Math.Min((int)Math.Floor(slot) + 2, SlotY.Length - 2);
            double t = slot + 2 - lower;
            double y = Lerp(SlotY[lower], SlotY[lower + 1], t);
            return new MapPlacement(InterpolateX(y) / ReferenceWidth, 1 - y / ReferenceHeight,
                Lerp(SlotWidth[lower], SlotWidth[lower + 1], t) / ReferenceWidth);
        }

        private static double InterpolateX(double y)
        {
            int i = 0;
            while (i < Curve.Length - 2 && y > Curve[i + 1].Y) i++;
            var a = Curve[i];
            var b = Curve[i + 1];
            var before = Curve[Math.Max(0, i - 1)];
            var after = Curve[Math.Min(Curve.Length - 1, i + 2)];
            double span = b.Y - a.Y;
            double t = Clamp((y - a.Y) / span, 0, 1);
            double t2 = t * t, t3 = t2 * t;
            double da = (b.X - before.X) / (b.Y - before.Y) * span;
            double db = (after.X - a.X) / (after.Y - a.Y) * span;
            return (2 * t3 - 3 * t2 + 1) * a.X + (t3 - 2 * t2 + t) * da +
                (-2 * t3 + 3 * t2) * b.X + (t3 - t2) * db;
        }

        internal static int FirstIndex(int focus, bool includeDeparting = false) =>
            Math.Max(0, focus + FirstSlot - (includeDeparting ? 1 : 0));

        internal static int LastIndex(int count, int focus) =>
            Math.Min(count - 1, focus + LastSlot);

        internal static MapNodeState State(ProgressFlow progress, int index)
        {
            if (!progress.CanPlay(index + 1)) return MapNodeState.Locked;
            return index < progress.Cleared ? MapNodeState.Completed : MapNodeState.Current;
        }

        private static double Clamp(double value, double min, double max) => Math.Max(min, Math.Min(max, value));
        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
