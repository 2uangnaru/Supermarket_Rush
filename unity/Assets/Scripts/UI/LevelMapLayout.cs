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
        private static readonly double[] SlotY = { 1390, 1365, 1170, 945, 733, 541, 510 };
        private static readonly double[] SlotWidth = { 208, 196, 207, 190, 180, 169, 154 };

        private readonly struct RoutePoint
        {
            internal readonly double Y, X, Width;
            internal RoutePoint(double y, double x, double width) { Y = y; X = x; Width = width; }
        }

        // Both path sprites are baked from this curve. Coordinates follow the center of the walking surface.
        private static readonly RoutePoint[] Curve =
        {
            new RoutePoint(510, 554, 37),
            new RoutePoint(541, 557, 47),
            new RoutePoint(591, 631, 51),
            new RoutePoint(631, 644, 53),
            new RoutePoint(675, 608, 54),
            new RoutePoint(733, 548, 57),
            new RoutePoint(797, 507, 58),
            new RoutePoint(838, 499, 60),
            new RoutePoint(889, 526, 62),
            new RoutePoint(945, 543, 63),
            new RoutePoint(1004, 590, 65),
            new RoutePoint(1056, 618, 67),
            new RoutePoint(1102, 608, 69),
            new RoutePoint(1170, 544, 72),
            new RoutePoint(1188, 547, 72),
            new RoutePoint(1239, 567, 74),
            new RoutePoint(1285, 588, 76),
            new RoutePoint(1320, 565, 78),
            new RoutePoint(1365, 525, 80),
            new RoutePoint(1390, 510, 74)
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
