using System;

namespace SupermarketRush.Core
{
    // Counts sequential production completions within one catalog.
    public sealed class ProgressFlow
    {
        public int Total { get; }
        public int Cleared { get; private set; }
        public int ConsecutiveWins { get; private set; }
        public bool Complete => Cleared == Total;
        private int streakBeforeLoss;
        public int ContinueLevel => Math.Min(Total, Cleared + 1);

        public ProgressFlow(int total, int savedCleared, int savedConsecutiveWins = 0)
        {
            if (total < 1) throw new ArgumentOutOfRangeException(nameof(total));
            Total = total;
            Cleared = Math.Max(0, Math.Min(total, savedCleared));
            ConsecutiveWins = Math.Max(0, Math.Min(Cleared, savedConsecutiveWins));
        }

        public bool CanPlay(int id, bool debug = false) => id >= 1 && id <= Total && (debug || id <= ContinueLevel);

        // The return value still reports whether a new level was cleared.
        public bool RecordResult(int id, Outcome outcome, bool debug = false)
        {
            if (debug || !CanPlay(id)) return false;
            if (outcome != Outcome.Playing && outcome != Outcome.Win)
            {
                streakBeforeLoss = ConsecutiveWins;
                ConsecutiveWins = 0;
            }
            if (outcome != Outcome.Win || Complete || id != Cleared + 1) return false;
            Cleared = id;
            ConsecutiveWins++;
            return true;
        }

        // Undo on the lose screen takes back the loss just recorded, so the streak it ended goes on.
        public void RevertLoss() => ConsecutiveWins = streakBeforeLoss;
    }
}
