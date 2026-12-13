using System;

namespace SupermarketRush.Presentation
{
    internal readonly struct SoldOutWaveTiming
    {
        internal const float ImpactPhase = 16f / 60, LiftPhase = 28f / 60;
        private const float HoverPhase = ImpactPhase * .88f, HoldingPhase = LiftPhase - .0001f;
        private const double Beat = 1d / 30, MaxStagger = .25, MaxDuration = .85, StrikeFraction = .06;
        private const double Epsilon = .000001;

        private readonly double duration, spacing, strikeDuration, sharedApproachEnd;
        internal double LiftAt { get; }
        internal double EndAt { get; }

        internal SoldOutWaveTiming(int rows, double duration)
        {
            this.duration = duration;
            double window = Math.Min(MaxStagger, Math.Max(0, MaxDuration - duration));
            double interval = rows > 1 ? Math.Min(2 * Beat, window / (rows - 1)) : 0;
            double fullBeats = Math.Floor((interval + Epsilon) / Beat);
            spacing = fullBeats >= 1 ? fullBeats * Beat : interval;
            double lastRowDelay = spacing * (rows - 1);
            strikeDuration = duration * StrikeFraction;
            sharedApproachEnd = ImpactPhase * duration - strikeDuration;
            LiftAt = LiftPhase * duration + lastRowDelay;
            EndAt = duration + lastRowDelay;
        }

        internal double ContactAt(int row) => ImpactPhase * duration + row * spacing;
        internal bool HasContacted(double elapsed, int row) => elapsed + Epsilon >= ContactAt(row);
        internal bool HasEnded(double elapsed) => elapsed + Epsilon >= EndAt;

        internal float PhaseAt(double elapsed, int row)
        {
            if (HasEnded(elapsed)) return 1;
            if (spacing == 0) return (float)Math.Max(0, elapsed / duration);

            // All stamps move together except for the short stroke that gives each row its own impact.
            if (elapsed + Epsilon >= LiftAt)
                return Math.Max(LiftPhase, (float)(LiftPhase + (elapsed - LiftAt) / duration));
            if (elapsed < sharedApproachEnd)
            {
                double progress = Math.Max(0, elapsed / sharedApproachEnd);
                return (float)(HoverPhase * progress * progress * (3 - 2 * progress));
            }

            double untilContact = ContactAt(row) - elapsed;
            if (untilContact <= Epsilon)
                return (float)Math.Min(HoldingPhase, ImpactPhase + Math.Max(0, -untilContact / duration));
            double stroke = Math.Max(0, 1 - untilContact / strikeDuration);
            return HoverPhase + (float)(stroke * stroke) * (ImpactPhase - HoverPhase);
        }
    }
}
