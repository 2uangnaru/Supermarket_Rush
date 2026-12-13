using System;
using System.Collections.Generic;
using UnityEngine;

namespace SupermarketRush.Mobile
{
    // Cells are added in board order. Only populated rows consume a slot on the timeline.
    internal sealed class SoldOutStampWave
    {
        private const double Beat = 1d / 30, MaxStaggerWindow = .25, MaxTotalDuration = .85;
        private const double ClockTolerance = .000001;
        private readonly List<SoldOutStamp> stamps = new List<SoldOutStamp>(64);
        private readonly List<int> rowStarts = new List<int>(8);
        private int lastRow = -1, nextImpact, readyFrame;
        private bool started;
        private double startedAt, duration, spacing, total;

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
            duration = stampDuration;
            spacing = RowSpacing(RowCount, duration);
            total = duration + spacing * (RowCount - 1);
            RefreshTravelDistance();
        }

        internal static double RowSpacing(int rows, double stampDuration)
        {
            if (rows <= 1) return 0;
            double window = Math.Min(MaxStaggerWindow, Math.Max(0, MaxTotalDuration - stampDuration));
            double interval = Math.Min(2 * Beat, window / (rows - 1));
            // Full 30 Hz steps also land on whole frames when rendering at 60 Hz.
            double wholeBeats = Math.Floor((interval + ClockTolerance) / Beat);
            return wholeBeats >= 1 ? wholeBeats * Beat : interval;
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
            if (elapsed + ClockTolerance >= total)
            {
                Finish();
                return false;
            }

            bool impact = false;
            for (int row = 0; row < RowCount; row++)
            {
                double rowElapsed = elapsed - row * spacing;
                if (rowElapsed < -ClockTolerance) break;
                float phase = rowElapsed + ClockTolerance >= duration ? 1 :
                    (float)(Math.Max(0, rowElapsed) / duration);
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
