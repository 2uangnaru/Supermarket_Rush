using System;
using SupermarketRush.Core;

namespace SupermarketRush.Mobile
{
    internal enum MapNodeState { Locked, Current, Completed }

    internal static class LevelMapLayout
    {
        internal const int ReferenceWidth = 941, ReferenceHeight = 1672;
        internal const int LastSlot = 3;
        internal const float BasketPivotY = 1f - 704f / 768f;
        private const double VisibleBasketRatio = 663.0 / 768;

        // Contact points on the slats of MAIN_CHECKOUT_BG, measured from its top edge.
        // The last point is the entry approach, beyond the four resting positions.
        private static readonly double[] SlotY = { 1260, 956, 764, 573, 473 };
        private static readonly double[] SlotWidth = { .265, .202, .182, .155, .112 };
        private static readonly (double Y, double X)[] Belt =
        {
            (473, 543), (500, 548), (530, 596), (550, 617), (573, 626), (600, 625),
            (650, 579), (700, 523), (750, 491), (764, 488), (800, 488), (855, 513),
            (920, 548), (956, 557), (1000, 562), (1080, 544), (1160, 519), (1260, 508)
        };

        internal readonly struct MapPlacement
        {
            internal readonly double X, Y, Width;
            internal MapPlacement(double x, double y, double width) { X = x; Y = y; Width = width; }
        }

        internal static MapPlacement Placement(double slot)
        {
            slot = Clamp01(slot / (LastSlot + 1)) * (LastSlot + 1);
            int lower = Math.Min((int)slot, LastSlot);
            double t = slot - lower;
            double y = Lerp(SlotY[lower], SlotY[lower + 1], t);
            return new MapPlacement(BeltX(y) / ReferenceWidth, 1 - y / ReferenceHeight,
                Lerp(SlotWidth[lower], SlotWidth[lower + 1], t) / VisibleBasketRatio);
        }

        private static double BeltX(double y)
        {
            int i = 0;
            while (i < Belt.Length - 2 && y > Belt[i + 1].Y) i++;
            var a = Belt[i];
            var b = Belt[i + 1];
            var before = Belt[Math.Max(0, i - 1)];
            var after = Belt[Math.Min(Belt.Length - 1, i + 2)];
            double span = b.Y - a.Y;
            double t = (y - a.Y) / span;
            double t2 = t * t, t3 = t2 * t;
            double da = (b.X - before.X) / (b.Y - before.Y) * span;
            double db = (after.X - a.X) / (after.Y - a.Y) * span;
            return (2 * t3 - 3 * t2 + 1) * a.X + (t3 - 2 * t2 + t) * da +
                (-2 * t3 + 3 * t2) * b.X + (t3 - t2) * db;
        }

        internal static MapPlacement Dispatch(double travel)
        {
            var start = Placement(0);
            // Ease right late so the base first follows the belt toward the bumper.
            double x = Lerp(start.X, 1.18, travel * travel * travel);
            double y = Lerp(start.Y, .165, 1 - (1 - travel) * (1 - travel));
            return new MapPlacement(x, y, start.Width * Lerp(1, 1.03, Math.Sin(travel * Math.PI)));
        }

        internal static int LastIndex(int count, int focus) =>
            Math.Min(count - 1, focus + LastSlot);

        internal static MapNodeState State(ProgressFlow progress, int index)
        {
            if (!progress.CanPlay(index + 1)) return MapNodeState.Locked;
            return index < progress.Cleared ? MapNodeState.Completed : MapNodeState.Current;
        }

        private static double Clamp01(double value) => Math.Max(0, Math.Min(1, value));
        private static double Lerp(double a, double b, double t) => a + (b - a) * t;
    }
}
