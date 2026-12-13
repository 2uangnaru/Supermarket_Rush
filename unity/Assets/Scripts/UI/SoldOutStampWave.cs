using System.Collections.Generic;
using SupermarketRush.Presentation;
using UnityEngine;

namespace SupermarketRush.Mobile
{
    // Cells are added in board order. Only populated rows consume a slot on the timeline.
    internal sealed class SoldOutStampWave
    {
        private readonly List<SoldOutStamp> stamps = new List<SoldOutStamp>(64);
        private readonly List<int> rowStarts = new List<int>(8);
        private int lastRow = -1, nextImpact, readyFrame;
        private bool started;
        private double startedAt;
        private SoldOutWaveTiming timing;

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

        internal void Start(float stampDuration)
        {
            // Let Unity finish the setup frame before starting the clock for a multi-row wave.
            readyFrame = Time.frameCount + (RowCount > 1 ? 1 : 0);
            started = false;
            timing = new SoldOutWaveTiming(RowCount, stampDuration);
            RefreshTravelDistance();
        }

        internal void RefreshTravelDistance()
        {
            if (RowCount == 0) return;
            float distance = float.PositiveInfinity;
            // Both directions share a short flight so a lower row stays clear of the previous row's center.
            if (RowCount > 1)
                foreach (SoldOutStamp stamp in stamps)
                    distance = Mathf.Min(distance, stamp.AvailableWaveTravel);
            foreach (SoldOutStamp stamp in stamps)
                stamp.WaveTravelLimit = distance;
        }

        // Returns one audible beat for this frame, even if a hitch crosses several row contacts.
        internal bool Tick(double now)
        {
            if (RowCount == 0 || Time.frameCount < readyFrame) return false;
            if (!started)
            {
                startedAt = now;
                started = true;
            }
            double elapsed = now - startedAt;
            if (timing.HasEnded(elapsed))
            {
                Finish();
                return false;
            }

            bool impact = false;
            for (int row = 0; row < RowCount; row++)
            {
                float phase = timing.PhaseAt(elapsed, row);
                bool contact = row == nextImpact && timing.HasContacted(elapsed, row);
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
