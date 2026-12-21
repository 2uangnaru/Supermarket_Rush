using System;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    // Deterministic active-time clock for timed rival events. Presentation decides when time may run
    // (board stable and interactive, no animation, forced tutorial, dialog, pause or background) and feeds
    // simulated or real deltas; tests and replays feed recorded deltas, so behaviour never depends on frame rate.
    public sealed class RivalClock
    {
        // Seconds after a warning appears before its timer starts counting, so the threat is read first.
        // Hypothesis to tune in playtest; the time analysis adds it to every timed event.
        public const double AnnounceSeconds=1.5;

        private readonly Level level;
        private readonly double[] elapsed;
        private readonly int[] activation,retargetTurn;

        public RivalClock(Level level)
        {
            this.level=level??throw new ArgumentNullException(nameof(level));
            int n=level.rivalEvents?.Length??0;
            elapsed=new double[n];activation=new int[n];retargetTurn=new int[n];
            for(int k=0;k<n;k++){activation[k]=RivalStatus.Pending;retargetTurn[k]=-1;}
        }

        // Call after every resolved state change (start, move, expire). Starts timers of newly active events.
        public void Sync(State s)
        {
            for(int k=0;k<elapsed.Length;k++)
            {
                if(!RuleEngine.IsTimed(level.rivalEvents[k]))continue;
                int a=s.Timed[k];
                int replacement=s.RetargetTurn(k);
                if(a!=activation[k]||replacement!=retargetTurn[k])
                {activation[k]=a;retargetTurn[k]=replacement;elapsed[k]=0;}
            }
        }

        // Advance active time; returns events whose timer ran out during this delta (each reported once).
        public List<int> Tick(double seconds,bool running)
        {
            var expired=new List<int>();
            if(!running||seconds<=0)return expired;
            for(int k=0;k<elapsed.Length;k++)
            {
                if(activation[k]<0)continue;
                bool before=Expired(k);
                elapsed[k]+=seconds;
                if(!before&&Expired(k))expired.Add(k);
            }
            return expired;
        }

        public bool Active(int k)=>k>=0&&k<elapsed.Length&&activation[k]>=0;
        public double Limit(int k)=>level.rivalEvents[k].timerSeconds+AnnounceSeconds;
        public float TimerSeconds(int k)=>k>=0&&k<elapsed.Length?level.rivalEvents[k].timerSeconds:0;
        public bool Expired(int k)=>Active(k)&&elapsed[k]>=Limit(k);
        // Seconds still shown on the timer (the announce period shows the full duration).
        public double Remaining(int k)=>Active(k)?Math.Max(0,Math.Min(level.rivalEvents[k].timerSeconds,Limit(k)-elapsed[k])):0;
        public double ElapsedSeconds(int k)=>Active(k)?elapsed[k]:0;
        public bool Announcing(int k)=>Active(k)&&elapsed[k]<AnnounceSeconds;

        // Exact clock state for Undo and for resuming a saved attempt: elapsed active seconds per event.
        public double[] Snapshot()=>(double[])elapsed.Clone();
        // Restore after the state has been restored: activations come from the state, elapsed from the snapshot.
        // Events not active in the state keep 0. A missing snapshot means "timers start fresh".
        public void Restore(State s,IReadOnlyList<double> snapshot)
        {
            for(int k=0;k<elapsed.Length;k++)
            {
                activation[k]=RuleEngine.IsTimed(level.rivalEvents[k])?s.Timed[k]:RivalStatus.Pending;
                retargetTurn[k]=s.RetargetTurn(k);
                elapsed[k]=activation[k]>=0&&snapshot!=null&&k<snapshot.Count?Math.Max(0,snapshot[k]):0;
            }
        }

        // Snapshot taken at the moment a move is accepted. A move accepted before the timer reaches zero is in time.
        public bool[] ExpiredFlags()
        {
            var flags=new bool[elapsed.Length];
            for(int k=0;k<flags.Length;k++)flags[k]=Expired(k);
            return flags;
        }
    }

    // One recorded input: active (counted) seconds since the board last became interactive, then the move.
    public sealed class TimedInput
    {
        public readonly double ActiveSeconds; public readonly Move Move;
        public TimedInput(double activeSeconds,Move move){ActiveSeconds=activeSeconds;Move=move;}
    }
    public sealed class TimedReplayStep
    {
        public string Kind; public int Turn, EventIndex=-1, Stolen; public double ClockSeconds; public bool[] Expired;
    }

    // Replays a timed session exactly as the runtime does: tick, immediate expiries, then the move with the
    // expiry flags sampled at input. Same inputs always give the same steps and final state.
    public static class TimedReplay
    {
        public static State Run(Level level,IEnumerable<TimedInput> inputs,List<TimedReplayStep> log=null)
        {
            var s=RuleEngine.Start(level);var clock=new RivalClock(level);clock.Sync(s);
            foreach(var input in inputs)
            {
                if(s.Outcome!=Outcome.Playing)break;
                foreach(int k in clock.Tick(input.ActiveSeconds,true))
                {
                    if(!RuleEngine.CanExpire(level,s,k))continue;
                    var ex=RuleEngine.Expire(level,s,k);
                    s=ex.State;clock.Sync(s);
                    log?.Add(new TimedReplayStep{Kind="expire",Turn=s.Turn,EventIndex=k,Stolen=s.Stolen,ClockSeconds=clock.ElapsedSeconds(k)});
                    if(s.Outcome!=Outcome.Playing)return s;
                }
                var flags=clock.ExpiredFlags();
                var r=RuleEngine.Play(level,s,input.Move,flags);
                if(!r.Valid){log?.Add(new TimedReplayStep{Kind="invalid",Turn=s.Turn});continue;}
                s=r.State;clock.Sync(s);
                log?.Add(new TimedReplayStep{Kind="move",Turn=s.Turn,Stolen=s.Stolen,Expired=flags});
            }
            return s;
        }
    }
}
