using System;
using System.Linq;
using SupermarketRush.Core;

namespace SupermarketRush.Analytics
{
    [Serializable] public sealed class PlaytestEvent
    {
        public int schema=3, sequence, level, attempt, turn, quantity, remaining, waves;
        public string session, name, reason, item, source, outcome, mode;
        // Schema 3 (Generator V5): where the level sits and what it was designed to be. level = Internal ID.
        public int display;
        public string catalogVersion, difficultyClass, designIntent, rivalConfig, saleConfig, levelType;
        public int balance; // coin_earn and coin_spend only: coins owned afterwards.
        public bool debug;
        public long activeMs, decisionMs, animationMs, timerMs;
    }
    // Pure event generation. No network, identity SDK, Unity or wall-clock dependency.
    public sealed class PlaytestTracker
    {
        private readonly string session;
        private readonly Action<PlaytestEvent> sink;
        private readonly Func<long> clock;
        private long origin, pausedTotal, pauseStart, readyAt;
        private bool paused, started, ended, debug;
        private int sequence, attempt;
        private Level level;
        private State state;
        private int display;private string catalogVersion,difficultyClass,designIntent,levelType;
        // Catalog context stamped on every following event (display level, catalog version, planned class, intent).
        public void Context(int displayLevel,string version,string difficulty,string intent)
        {display=displayLevel;catalogVersion=version;difficultyClass=difficulty;designIntent=intent;}
        static string RivalConfig(Level l)=>string.Join(";",(l.rivalEvents??Array.Empty<RivalEvent>()).Select(e=>RuleEngine.Timing(e)+"/"+(string.IsNullOrEmpty(e.zoneMode)?ZoneMode.Fixed:e.zoneMode)+"/T"+e.triggerTurn+"+"+e.countdown));
        static string SaleConfig(Level l)=>!RuleEngine.HasSale(l)?"":string.Join("|",l.saleWaves.Select(w=>"T"+w.turn+":"+w.drops.Sum(d=>d.items.Length)));
        public PlaytestTracker(string sessionId,Action<PlaytestEvent> sink,Func<long> monotonicMs)
        {
            session=sessionId??throw new ArgumentNullException(nameof(sessionId));
            this.sink=sink??throw new ArgumentNullException(nameof(sink));
            clock=monotonicMs??throw new ArgumentNullException(nameof(monotonicMs));
        }
        public long Now=>Math.Max(0,(paused?pauseStart:clock())-origin-pausedTotal);
        public void Begin(Level l,State s,string source="normal")
        {
            if(started&&!ended)Quit("level_change");
            level=l;state=s;attempt++;origin=clock();pausedTotal=0;paused=false;
            levelType=l.GetDifficulty().ToString();
            readyAt=0;started=true;ended=false;debug=source=="debug_undo"||source=="debug_navigation";
            Emit("level_start",s.Turn,source:source);
            Warn(s,null);
            EndIfTerminal();
        }
        private void Emit(string name,int turn,string reason=null,string item=null,int quantity=0,
            int waves=0,string source=null,string outcome=null,long decision=0,long animation=0,string mode=null,long timerMs=0,int balance=0)
        {
            if(!started)return;
            var ev=new PlaytestEvent{session=session,sequence=++sequence,level=level.id,attempt=attempt,
                turn=turn,name=name,reason=reason,item=item,quantity=quantity,waves=waves,
                source=source,outcome=outcome,debug=debug,activeMs=Now,decisionMs=decision,
                animationMs=animation,remaining=state.Remaining.Values.Sum(),mode=mode,timerMs=timerMs,balance=balance,
                display=display,catalogVersion=catalogVersion,difficultyClass=difficultyClass,designIntent=designIntent,
                levelType=levelType,
                rivalConfig=RivalConfig(level),saleConfig=SaleConfig(level)};
            // Failure to write telemetry must never break gameplay.
            try{sink(ev);}catch(Exception){}
        }
        private void Warn(State next,State previous)
        {
            var old=previous==null?Array.Empty<RivalEvent>():RuleEngine.Warnings(level,previous);
            foreach(var w in RuleEngine.Warnings(level,next))
            {
                int k=RuleEngine.EventIndex(level,w);
                if(old.Contains(w)&&previous.RetargetTurn(k)==next.RetargetTurn(k))continue;
                bool timed=RuleEngine.IsTimed(w);string mode=timed?w.mode:RivalMode.Turn;
                Emit("rival_warning",next.Turn,quantity:RuleEngine.Zone(level,next,w).Length,reason:RuleEngine.FloorMovesLeft(level,next,w).ToString(),mode:mode);
                // reason: expiry rule; quantity: guaranteed moves (floor); timerMs: announced duration.
                if(timed)Emit("rival_timer_start",next.Turn,quantity:RuleEngine.FloorMovesLeft(level,next,w),
                    reason:string.IsNullOrEmpty(w.expiry)?RivalMode.NextMove:w.expiry,mode:mode,timerMs:(long)(w.timerSeconds*1000));
            }
        }
        // The active-time clock of a timed event reached zero (UI clock; replay uses RivalClock with recorded deltas).
        public void TimerExpired(Level l,int eventIndex)
        {
            if(!started||ended||l!=level)return;
            var w=level.rivalEvents[eventIndex];
            Emit("rival_timer_expire",state.Turn,quantity:RuleEngine.FloorMovesLeft(level,state,w),
                reason:string.IsNullOrEmpty(w.expiry)?RivalMode.NextMove:w.expiry,mode:w.mode,timerMs:(long)(w.timerSeconds*1000));
        }
        // An immediate-expiry grab: rival acts without a player move, so the turn does not advance.
        public void CommitRival(TurnResult result)
        {
            if(!started||ended||!result.Valid)return;
            if(result.State.Turn!=state.Turn)throw new InvalidOperationException("Rival expiry must not consume a turn.");
            var previous=state;state=result.State;
            foreach(var f in result.Frames)
            {
                if(f.Kind==FrameKind.Match)
                    foreach(var count in f.Counts.OrderBy(p=>p.Key))
                        Emit("match",state.Turn,item:count.Key.ToString(),quantity:count.Value,source:f.Source);
                else if(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)
                    EmitRivalAction(f,"timer");
                else if(f.Kind==FrameKind.Sale)
                    Emit("sale_wave",state.Turn,quantity:f.Cells.Length,source:f.Source);
            }
            Warn(state,previous);readyAt=Now;EndIfTerminal();
        }
        public long InputStarted()=>Now;
        public void Invalid()
        {
            if(!started||ended)return;
            Emit("swap_invalid",state.Turn,decision:Math.Max(0,Now-readyAt));
        }
        public void Hint()
        {
            if(!started||ended)return;
            debug=true;Emit("debug_hint",state.Turn);
        }
        // expiredAtInput: timer flags sampled when the move was accepted (null for turn-only levels).
        public void Commit(TurnResult result,long inputAt,System.Collections.Generic.IReadOnlyList<bool> expiredAtInput=null)
        {
            if(!started||ended||!result.Valid)return;
            if(result.State.Turn!=state.Turn+1)throw new InvalidOperationException("Tracker requires one committed turn.");
            var previous=state;
            state=result.State;
            int waveCount=result.Frames.Count(f=>f.Kind==FrameKind.Match&&f.Source=="player");
            Emit("swap_valid",state.Turn,waves:waveCount,decision:Math.Max(0,inputAt-readyAt),animation:Math.Max(0,Now-inputAt),
                reason:expiredAtInput!=null&&expiredAtInput.Any(x=>x)?"after_timer":null);
            foreach(var f in result.Frames)
            {
                if(f.Kind==FrameKind.Match)
                    foreach(var count in f.Counts.OrderBy(p=>p.Key))
                        Emit("match",state.Turn,item:count.Key.ToString(),quantity:count.Value,source:f.Source);
                else if(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)
                    EmitRivalAction(f,"move");
                else if(f.Kind==FrameKind.Sale)
                    Emit("sale_wave",state.Turn,quantity:f.Cells.Length,source:f.Source);
            }
            if(waveCount>=2)Emit("combo",state.Turn,waves:waveCount);
            Warn(state,previous);readyAt=Now;EndIfTerminal();
        }
        // Coins earned (amount above zero) or spent, with the balance after it. They may follow the end of the level.
        public void Coins(int amount,string source,int balance)=>
            Emit(amount>0?"coin_earn":"coin_spend",state?.Turn??0,quantity:Math.Abs(amount),source:source,balance:balance);
        // A paid revive takes back a loss: the same attempt goes on from an earlier board. quantity: decision points taken back.
        public void Revived(State next,int steps)
        {
            if(!started||!ended||state.Outcome!=Outcome.Lose)return;
            Emit("revive",state.Turn,quantity:steps,reason:state.Reason);
            ended=false;state=next;Warn(state,null);readyAt=Now;
        }
        // A player booster: the board changed without a turn, or (Undo) went back to an earlier one, even after a loss.
        public void BoosterUsed(Booster booster,State next,System.Collections.Generic.IReadOnlyList<Frame> frames=null)
        {
            if(!started||(ended&&booster!=Booster.Undo))return;
            Emit("booster_use",state.Turn,item:booster.ToString().ToLowerInvariant(),reason:ended?"after_loss":null);
            ended=false;
            var previous=booster==Booster.Undo?null:state;state=next;
            if(frames!=null)foreach(var f in frames.Where(f=>f.Kind==FrameKind.Match))
                foreach(var count in f.Counts.OrderBy(p=>p.Key))
                    Emit("match",state.Turn,item:count.Key.ToString(),quantity:count.Value,source:f.Source);
            Warn(state,previous);readyAt=Now;EndIfTerminal();
        }
        private void EmitRivalAction(Frame frame,string source)
        {
            string item=frame.Counts.Count==1?frame.Counts.Keys.First().ToString():null;
            Emit(frame.Kind==FrameKind.Grab?"rival_grab":"rival_miss",state.Turn,item:item,quantity:frame.Cells.Length,source:source);
        }
        private void EndIfTerminal()
        {
            if(state.Outcome==Outcome.Playing||ended)return;
            ended=true;Emit("level_end",state.Turn,reason:state.Reason,outcome:state.Outcome==Outcome.Win?"win":"lose");
        }
        public void Quit(string reason)
        {
            if(!started||ended)return;
            ended=true;Emit("level_end",state.Turn,reason:reason,outcome:"quit");
        }
        public void Undo(Level l,State restored)
        {
            if(started&&!ended){debug=true;Emit("debug_undo",state.Turn);Quit("debug_undo");}
            Begin(l,restored,"debug_undo");
        }
        public void Pause()
        {
            if(!started||paused)return;
            pauseStart=clock();paused=true;
            if(!ended)Emit("app_pause",state.Turn);
        }
        public void Resume()
        {
            if(!started||!paused)return;
            pausedTotal+=Math.Max(0,clock()-pauseStart);paused=false;
            if(!ended)Emit("app_resume",state.Turn);
        }
    }
}
