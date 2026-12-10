using System;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    // Persist the moves, then derive the board (including SOLD OUT) with the same rules.
    [Serializable]
    public sealed class AttemptReplay
    {
        public int levelId;
        public List<Move> moves = new List<Move>();

        public State Restore(Level level)
        {
            // Every valid move removes at least three items and the board has no refill.
            if (level.id != levelId || moves == null || moves.Count == 0 ||
                moves.Count > level.rows * level.columns / 3)
                return null;

            var state = RuleEngine.Start(level);
            foreach (var move in moves)
            {
                state = RuleEngine.Advance(level, state, move);
                if (state == null) return null;
            }
            return state;
        }
    }
}
