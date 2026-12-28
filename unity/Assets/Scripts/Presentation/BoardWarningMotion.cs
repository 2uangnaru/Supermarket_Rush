using System;
using System.Collections.Generic;

namespace SupermarketRush.Presentation
{
    // Read-only presentation timing. The caller supplies the actual announced cells and HUD urgency.
    public sealed class BoardWarningMotion
    {
        public const float FadeInSeconds = .20f;
        public const float FadeOutSeconds = .16f;
        public const float RetargetFadeSeconds = .10f;
        public const float UrgencySeconds = .28f;
        public const float HighlightSeconds = .32f;
        private const float NormalSpeed = 4.5f, UrgentSpeed = 8f; // The Endless Rush warning rhythm.

        private readonly HashSet<int> zone = new HashSet<int>();
        private readonly HashSet<int> outgoing = new HashSet<int>();
        private float enterTime, exitTime, exitDuration, exitStart;
        private float urgencyTime, urgencyStart, highlightTime = HighlightSeconds;
        private float phase, outgoingUrgency;

        public IReadOnlyCollection<int> Zone => zone;
        public IReadOnlyCollection<int> Outgoing => outgoing;
        public bool Urgent { get; private set; }
        public bool OutgoingUrgent { get; private set; }
        public bool ReducedMotion { get; private set; }
        public float Urgency { get; private set; }
        public float OutgoingUrgency => outgoingUrgency;
        public float IncomingOpacity { get; private set; }
        public float OutgoingOpacity { get; private set; }
        public bool HasVisibleZone => zone.Count != 0 || outgoing.Count != 0;
        public float Highlight => ReducedMotion || highlightTime >= HighlightSeconds
            ? 0f : (float)Math.Sin(Math.PI * highlightTime / HighlightSeconds);
        public float Wave => ReducedMotion ? .5f : .5f + .5f * (float)Math.Sin(phase);
        public float Pulse => Wave + .35f * Highlight * (1f - Wave);
        public float BorderOpacity => IncomingOpacity * (ReducedMotion ? 1f :
            1f - (.18f + .02f * Urgency) * (1f - Pulse));
        public float OutgoingBorderOpacity => OutgoingOpacity * (1f - (.18f + .02f * outgoingUrgency) * (1f - Wave));
        public float HudScale => ReducedMotion ? 1f : 1f + .024f * Urgency * (2f * Pulse - 1f);
        public float CountScale => ReducedMotion ? 1f : 1f + .045f * Pulse;
        public float IncomingWeight(int cell) => zone.Contains(cell) ? IncomingOpacity : 0f;
        public float OutgoingWeight(int cell) => outgoing.Contains(cell) ? OutgoingOpacity : 0f;

        public void Reset()
        {
            zone.Clear(); outgoing.Clear();
            enterTime = exitTime = exitDuration = exitStart = 0f;
            Urgent = OutgoingUrgent = ReducedMotion = false;
            Urgency = IncomingOpacity = OutgoingOpacity = phase = outgoingUrgency = 0f;
            urgencyTime = UrgencySeconds; urgencyStart = 0f; highlightTime = HighlightSeconds;
        }

        public void Show(IEnumerable<int> cells, bool urgent, bool reducedMotion)
        {
            if (!zone.SetEquals(cells))
            {
                if (zone.Count != 0)
                {
                    outgoing.Clear(); outgoing.UnionWith(zone);
                    OutgoingUrgent = Urgent; outgoingUrgency = Urgency;
                    exitStart = OutgoingOpacity = IncomingOpacity;
                    exitTime = 0f;
                }
                zone.Clear(); zone.UnionWith(cells);
                exitDuration = zone.Count == 0 ? FadeOutSeconds : RetargetFadeSeconds;
                enterTime = 0f; IncomingOpacity = 0f;
            }

            urgent = urgent && zone.Count != 0;
            if (Urgent != urgent)
            {
                Urgent = urgent;
                urgencyStart = Urgency;
                urgencyTime = 0f;
                highlightTime = urgent ? 0f : HighlightSeconds;
            }
            SetReducedMotion(reducedMotion);
        }

        public void Advance(float seconds, bool reducedMotion)
        {
            SetReducedMotion(reducedMotion);
            if (ReducedMotion) return;
            float dt = Math.Max(0f, seconds);
            if (dt == 0f) return;

            float previousSpeed = NormalSpeed + (UrgentSpeed - NormalSpeed) * Urgency;
            urgencyTime = Math.Min(UrgencySeconds, urgencyTime + dt);
            Urgency = urgencyStart + ((Urgent ? 1f : 0f) - urgencyStart) * Smooth(urgencyTime / UrgencySeconds);
            float speed = NormalSpeed + (UrgentSpeed - NormalSpeed) * Urgency;
            phase = (phase + (previousSpeed + speed) * .5f * dt) % (2f * (float)Math.PI);
            highlightTime = Math.Min(HighlightSeconds, highlightTime + dt);

            enterTime = Math.Min(FadeInSeconds, enterTime + dt);
            IncomingOpacity = zone.Count == 0 ? 0f : Smooth(enterTime / FadeInSeconds);
            if (outgoing.Count != 0)
            {
                exitTime = Math.Min(exitDuration, exitTime + dt);
                OutgoingOpacity = exitStart * (1f - Smooth(exitTime / exitDuration));
                if (exitTime >= exitDuration) outgoing.Clear();
            }
        }

        private void SetReducedMotion(bool reduced)
        {
            if (ReducedMotion != reduced) phase = 0f;
            ReducedMotion = reduced;
            if (!reduced) return;
            IncomingOpacity = zone.Count == 0 ? 0f : 1f;
            enterTime = FadeInSeconds;
            outgoing.Clear(); OutgoingOpacity = 0f;
            urgencyStart = Urgency = Urgent ? 1f : 0f;
            urgencyTime = UrgencySeconds;
            highlightTime = HighlightSeconds;
        }

        private static float Smooth(float t)
        {
            t = Math.Max(0f, Math.Min(1f,t));
            return t * t * (3f - 2f * t);
        }
    }
}
