using System;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    // Persist the moves, then derive the board (including SOLD OUT) with the same rules.
    // Timed levels also persist what the clock decided: the expired flags sampled when each move was accepted,
    // the idle-board grabs (immediate expiry, no move) and the elapsed active seconds at the last save, so a
    // resumed attempt rebuilds exactly the same state and timer. Turn levels leave the timed lists empty.
    [Serializable]
    public sealed class AttemptReplay
    {
        public int levelId;
        public List<Move> moves = new List<Move>();
        public List<int> expiredMasks = new List<int>();  // per move: bit k = timer of event k had run out at input
        public List<int> expiries = new List<int>();      // idle grabs: movesBefore * 32 + eventIndex
        public List<float> timerElapsed = new List<float>();
        // timerSeconds of each event when the clock was saved. Saves made before this field use previousTimerSeconds.
        public List<float> timerLimits = new List<float>();
        public int firstZoneGrabStep; // 1-based across moves and expiries. Old saves lack this field.
        // First step played on the retuned zones (RivalEvent.previousZone). Saves made before that retune lack this field.
        public int firstZoneRetuneStep;
        // First move or idle action using the empty-zone replacement warning rule.
        public int firstRetargetStep;

        private void BeginZoneGrabRule()
        {
            int next=moves.Count+(expiries?.Count??0)+1;
            if(firstZoneGrabStep==0)firstZoneGrabStep=next;
            if(firstZoneRetuneStep==0)firstZoneRetuneStep=next;
            if(firstRetargetStep==0)firstRetargetStep=next;
        }

        public void AddMove(Move move, IReadOnlyList<bool> expiredAtInput)
        {
            BeginZoneGrabRule();
            if (expiredMasks == null) expiredMasks = new List<int>();
            moves.Add(move);
            if (expiredAtInput == null) return;
            // Keep the mask list aligned with the moves.
            while (expiredMasks.Count < moves.Count - 1) expiredMasks.Add(-1);
            int mask = 0;
            for (int k = 0; k < expiredAtInput.Count && k < 31; k++) if (expiredAtInput[k]) mask |= 1 << k;
            expiredMasks.Add(mask);
        }

        public void AddExpire(int eventIndex)
        {
            BeginZoneGrabRule();
            if (expiries == null) expiries = new List<int>();
            expiries.Add(moves.Count * 32 + eventIndex);
        }

        public void SaveClock(RivalClock clock)
        {
            if (timerElapsed == null) timerElapsed = new List<float>();
            timerElapsed.Clear();
            if (timerLimits == null) timerLimits = new List<float>();
            timerLimits.Clear();
            if (clock == null) return;
            foreach (var s in clock.Snapshot()) timerElapsed.Add((float)s);
            for (int k = 0; k < timerElapsed.Count; k++) timerLimits.Add(clock.TimerSeconds(k));
        }

        // Elapsed seconds to resume with. If the level's timer was retuned since the save, a clock that had
        // already run out on the timer it was saved with stays out; a clock still running continues on the new timer.
        public double[] ClockSnapshot(Level level = null)
        {
            if (timerElapsed == null || timerElapsed.Count == 0) return null;
            var r = new double[timerElapsed.Count];
            for (int i = 0; i < r.Length; i++) r[i] = timerElapsed[i];
            var events = level?.rivalEvents;
            if (events == null) return r;
            for (int k = 0; k < r.Length && k < events.Length; k++)
            {
                var e = events[k];
                if (!RuleEngine.IsTimed(e)) continue;
                float saved = timerLimits != null && k < timerLimits.Count ? timerLimits[k]
                    : e.previousTimerSeconds > 0 ? e.previousTimerSeconds : e.timerSeconds;
                if (saved != e.timerSeconds && r[k] >= saved + RivalClock.AnnounceSeconds)
                    r[k] = Math.Max(r[k], e.timerSeconds + RivalClock.AnnounceSeconds);
            }
            return r;
        }

        public State Restore(Level level)
        {
            var masks = expiredMasks ?? new List<int>();
            var idle = expiries ?? new List<int>();
            // Every valid move removes at least three items; only finite sale waves add items.
            int stock = level.rows * level.columns;
            if (level.saleWaves != null) foreach (var w in level.saleWaves) foreach (var d in w.drops ?? new SaleDrop[0]) stock += d.items?.Length ?? 0;
            if (level.id != levelId || moves == null || moves.Count + idle.Count == 0 ||
                moves.Count > stock / 3 ||
                (masks.Count != 0 && masks.Count != moves.Count) ||
                firstZoneGrabStep<0 || firstZoneGrabStep>moves.Count+idle.Count ||
                firstZoneRetuneStep<0 || firstZoneRetuneStep>moves.Count+idle.Count ||
                (firstZoneRetuneStep>0 && (firstZoneGrabStep==0 || firstZoneRetuneStep<firstZoneGrabStep))||
                firstRetargetStep<0||firstRetargetStep>moves.Count+idle.Count||
                (firstRetargetStep>0&&(firstZoneRetuneStep==0||firstRetargetStep<firstZoneRetuneStep)))
                return null;

            var state = RuleEngine.Start(level);
            int e = 0, step = 0;
            // Each step replays with the rule and zones it was played on.
            int Era()
            {
                step++;
                if(firstZoneGrabStep==0||step<firstZoneGrabStep)return RivalEra.Capacity;
                if(firstZoneRetuneStep==0||step<firstZoneRetuneStep)return RivalEra.FirstTakeAll;
                return firstRetargetStep==0||step<firstRetargetStep?RivalEra.PriorRetarget:RivalEra.Current;
            }
            for (int i = 0; i <= moves.Count; i++)
            {
                for (; e < idle.Count && idle[e] / 32 == i; e++)
                {
                    int k = idle[e] % 32;
                    if (level.rivalEvents == null || k >= level.rivalEvents.Length) return null;
                    state = RuleEngine.ExpireState(level,state,k,era:Era());
                    if(state==null)return null;
                }
                if (i == moves.Count) break;
                bool[] flags = null;
                if (masks.Count > 0 && masks[i] >= 0)
                {
                    flags = new bool[level.rivalEvents?.Length ?? 0];
                    for (int k = 0; k < flags.Length; k++) flags[k] = (masks[i] >> k & 1) != 0;
                }
                state = RuleEngine.Advance(level,state,moves[i],null,flags,Era());
                if (state == null) return null;
            }
            return e == idle.Count ? state : null;
        }
    }
}
