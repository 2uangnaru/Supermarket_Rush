using System.Collections.Generic;
using UnityEngine;

namespace SupermarketRush.Mobile
{
    // Cells are added in board order. Only populated rows consume a slot on the timeline.
    internal sealed class SoldOutStampWave
    {
        private const float DefaultRowDelay = .07f, MaxStaggerWindow = .25f, MaxTotalDuration = .85f;
        private readonly List<SoldOutStamp> stamps = new List<SoldOutStamp>(64);
        private readonly List<int> rowStarts = new List<int>(8);
        private int lastRow = -1, nextImpact;
        private double startedAt;
        private float duration, spacing, total;

        internal int RowCount => rowStarts.Count;

        internal void Add(int row, SoldOutStamp stamp)
        {
            if (row != lastRow)
            {
                rowStarts.Add(stamps.Count);
                lastRow = row;
            }
            stamps.Add(stamp);
            stamp.Begin();
        }

        internal void Start(double now, float stampDuration)
        {
            startedAt = now;
            duration = stampDuration;
            float window = Mathf.Clamp(MaxTotalDuration - stampDuration, 0, MaxStaggerWindow);
            spacing = RowCount > 1 ? Mathf.Min(DefaultRowDelay, window / (RowCount - 1)) : 0;
            total = duration + spacing * (RowCount - 1);
            RefreshApproachDistance();
        }

        internal void RefreshApproachDistance()
        {
            if (RowCount == 0) return;
            float distance = float.PositiveInfinity;
            // One drop distance in board units keeps the speed consistent across rows without crossing the tray ceiling.
            if (RowCount > 1)
                foreach (SoldOutStamp stamp in stamps)
                    distance = Mathf.Min(distance, stamp.AvailableApproachDistance);
            foreach (SoldOutStamp stamp in stamps)
                stamp.ApproachDistanceLimit = distance;
        }

        internal float RemainingDuration(double now) =>
            RowCount == 0 ? 0 : Mathf.Max(0, total - (float)(now - startedAt));

        // Returns one audible beat for this frame, even if a hitch crosses several row contacts.
        internal bool Tick(double now)
        {
            if (RowCount == 0) return false;
            float elapsed = (float)(now - startedAt);
            if (elapsed >= total)
            {
                Finish();
                return false;
            }

            bool impact = false;
            for (int row = 0; row < RowCount; row++)
            {
                float phase = (elapsed - row * spacing) / duration;
                if (phase < 0) break;
                bool contact = row == nextImpact && phase >= SoldOutStamp.ImpactAt;
                if (contact) nextImpact++;
                int end = row + 1 < RowCount ? rowStarts[row + 1] : stamps.Count;
                for (int i = rowStarts[row]; i < end; i++)
                {
                    SoldOutStamp stamp = stamps[i];
                    if (!stamp.isActiveAndEnabled) continue;
                    stamp.Sample(phase);
                    if (contact && phase < 1) impact = true;
                }
            }
            return impact;
        }

        internal void Finish()
        {
            foreach (SoldOutStamp stamp in stamps)
                if (stamp.isActiveAndEnabled) stamp.Finish();
            stamps.Clear();
            rowStarts.Clear();
            lastRow = -1;
            nextImpact = 0;
        }
    }
}
