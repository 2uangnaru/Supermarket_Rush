using System;
using System.Linq;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    public enum BotProfile { Random, Greedy, Objective, Rescue, Lookahead }

    public sealed class BotReport
    {
        public BotProfile Profile;
        public int States;
        public double Win, StockLoss, DeadBoardLoss, OtherLoss, Unknown;
        public double ExpectedTurns, ExpectedStolen;
        public bool Complete => Unknown < 1e-10;
    }

    // Exact probability mass over uniformly chosen tied best moves, NOT a human win-rate prediction.
    // All simulations use the production rule engine and do not modify the level.
    public static class BotSimulation
    {
        private sealed class Choice
        {
            public State Next;
            public int Collected, GoalGain, Risk, Stolen;
        }
        private struct Mass
        {
            public double Win, Stock, Dead, Other, Unknown, Turns, Stolen;
            public void Add(Mass x,double weight)
            {
                Win+=x.Win*weight;Stock+=x.Stock*weight;Dead+=x.Dead*weight;
                Other+=x.Other*weight;Unknown+=x.Unknown*weight;
                Turns+=x.Turns*weight;Stolen+=x.Stolen*weight;
            }
        }

        private static int Risk(Level level,RivalEvent[] warnings,State next)
        {
            // Only use threats already advertised at the time of the choice.
            int risk=0;
            foreach(var e in warnings)
            {
                char target=e.target[0];
                int demand=next.Remaining.TryGetValue(target,out int n)?n:0;
                int stock=next.Board.Count(c=>c==target);
                int exposure=RuleEngine.ThreatPending(level,next,e)?
                    Math.Min(e.capacity,RuleEngine.Zone(level,next,e).Count(i=>next.Board[i]==target)):0;
                risk+=Math.Max(0,demand-stock+exposure);
            }
            return risk;
        }
        private static List<Choice> Candidates(Level level,State state)
        {
            var list=new List<Choice>();
            var warnings=RuleEngine.Warnings(level,state);
            int demand=state.Remaining.Values.Sum();
            foreach(var m in RuleEngine.ValidMoves(level,state.Board))
            {
                var result=RuleEngine.Play(level,state,m);
                if(!result.Valid)throw new InvalidOperationException("ValidMoves and Play disagree.");
                var next=result.State;
                list.Add(new Choice{Next=next,
                    Collected=result.Frames.Where(f=>f.Kind==FrameKind.Match&&f.Source=="player").Sum(f=>f.Cells.Length),
                    GoalGain=demand-next.Remaining.Values.Sum(),
                    Risk=Risk(level,warnings,next),Stolen=next.Stolen-state.Stolen});
            }
            return list;
        }
        private static long ObjectiveScore(Choice c)=>c.GoalGain*100L+c.Collected;
        private static long RescueScore(Choice c)
        {
            if(c.Next.Outcome==Outcome.Win)return 1000000000L;
            if(c.Next.Outcome==Outcome.Lose)return -1000000000L;
            return -c.Risk*100000L-c.Stolen*10000L+ObjectiveScore(c);
        }
        private static long Score(Level level,Choice c,BotProfile profile)
        {
            switch(profile)
            {
                case BotProfile.Random:return 0;
                case BotProfile.Greedy:return c.Collected;
                case BotProfile.Objective:return ObjectiveScore(c);
                case BotProfile.Rescue:return RescueScore(c);
                case BotProfile.Lookahead:
                    if(c.Next.Outcome==Outcome.Win)return 2000000000L;
                    if(c.Next.Outcome==Outcome.Lose)return -2000000000L;
                    var second=Candidates(level,c.Next);
                    long future=second.Count>0?second.Max(RescueScore):-1000000000L;
                    // Winning in two moves beats nonterminal options; current rescue risk still matters
                    // among nonterminal choices. No exhaustive solver or hidden random refill is used.
                    return RescueScore(c)+future;
                default:throw new ArgumentOutOfRangeException(nameof(profile));
            }
        }
        public static BotReport Evaluate(Level level,BotProfile profile,int stateBudget=50000)
        {
            if(stateBudget<1)throw new ArgumentOutOfRangeException(nameof(stateBudget));
            var initial=RuleEngine.Start(level);
            var memo=new Dictionary<string,Mass>();
            int expanded=0;
            Mass Visit(State s)
            {
                string key=s.Key;
                if(memo.TryGetValue(key,out var cached))return cached;
                if(expanded>=stateBudget)return new Mass{Unknown=1};
                expanded++;
                Mass result=new Mass();
                if(s.Outcome==Outcome.Win)result.Win=1;
                else if(s.Outcome==Outcome.Lose)
                {
                    if(s.Reason=="stock")result.Stock=1;
                    else if(s.Reason=="dead-board")result.Dead=1;
                    else result.Other=1;
                }
                else
                {
                    var choices=Candidates(level,s);
                    if(choices.Count==0)throw new InvalidOperationException("Playing state without legal moves.");
                    long best=long.MinValue;
                    var selected=new List<Choice>();
                    foreach(var choice in choices)
                    {
                        long score=Score(level,choice,profile);
                        if(score<best)continue;
                        if(score>best){best=score;selected.Clear();}
                        selected.Add(choice);
                    }
                    foreach(var c in selected)
                    {
                        var m=Visit(c.Next);
                        m.Turns+=1;m.Stolen+=c.Stolen;
                        result.Add(m,1.0/selected.Count);
                    }
                }
                memo[key]=result;return result;
            }
            var mass=Visit(initial);
            return new BotReport{Profile=profile,States=expanded,Win=mass.Win,StockLoss=mass.Stock,
                DeadBoardLoss=mass.Dead,OtherLoss=mass.Other,Unknown=mass.Unknown,
                ExpectedTurns=mass.Turns,ExpectedStolen=mass.Stolen};
        }
        // Exact probability that this bot passes through a state where hit() holds (for example: a sale wave has
        // arrived) before the level ends. NaN when the budget runs out.
        public static double Reach(Level level,BotProfile profile,Func<State,bool> hit,int stateBudget=50000)
        {
            var memo=new Dictionary<string,double>();int expanded=0;bool cut=false;
            double Visit(State s)
            {
                if(hit(s))return 1;
                if(s.Outcome!=Outcome.Playing)return 0;
                if(memo.TryGetValue(s.Key,out double cached))return cached;
                if(expanded++>=stateBudget){cut=true;return 0;}
                var choices=Candidates(level,s);long best=long.MinValue;var selected=new List<Choice>();
                foreach(var c in choices){long score=Score(level,c,profile);if(score<best)continue;if(score>best){best=score;selected.Clear();}selected.Add(c);}
                double p=selected.Sum(c=>Visit(c.Next))/selected.Count;
                memo[s.Key]=p;return p;
            }
            double r=Visit(RuleEngine.Start(level));
            return cut?double.NaN:r;
        }
        public static BotReport[] EvaluateAll(Level level,int stateBudget=50000)
            => ((BotProfile[])Enum.GetValues(typeof(BotProfile))).Select(p=>Evaluate(level,p,stateBudget)).ToArray();
    }

    public sealed class DifficultyReport
    {
        public int LevelId;
        public AnalysisReport Branches;
        public BotReport[] Bots;
        public double? WinningFirstMoveRatio, TrapRatio;
        public string[] Flags;
        public RivalSequenceReport Sequence;   // levels with several rival events: per-event threat, rescue and rest
    }
    public static class DifficultyControl
    {
        // Authoring heuristics only. Thresholds are provisional and never change the board.
        public static DifficultyReport Evaluate(Level level,int budget=50000)
        {
            var a=LevelAnalysis.Analyze(level,totalBudget:budget);
            var bots=BotSimulation.EvaluateAll(level,budget);
            var flags=new List<string>();
            double? winning=null,trap=null;
            if(a.ValidFirstMoves>0&&a.UnknownFirstMoves==0)
            {
                winning=(double)a.WinningFirstMoves/a.ValidFirstMoves;
                trap=(double)a.LosingFirstMoves/a.ValidFirstMoves;
            }
            if(a.Status=="unsolvable")flags.Add("NO_SOLUTION");
            if(a.UnknownFirstMoves>0||bots.Any(b=>!b.Complete))flags.Add("INCOMPLETE_SEARCH");
            if(winning.HasValue&&winning.Value<.35)flags.Add("NARROW_OPENING");
            if(level.id<=4&&winning.HasValue&&winning.Value<.5)flags.Add("TEACHING_LEVEL_TOO_NARROW");
            if(a.RescueMargin==0&&a.Threat>0)flags.Add("NO_RESCUE_BUFFER");
            if(a.Threat>0&&a.MinSafeMoves==null)flags.Add("RESCUE_NOT_PROVEN");
            if(bots.All(b=>b.Complete)&&bots.Single(b=>b.Profile==BotProfile.Rescue).Win<
                bots.Single(b=>b.Profile==BotProfile.Objective).Win)flags.Add("RESCUE_HEURISTIC_UNDERPERFORMS");
            // Several rival events: each one must be faced, cost something, be rescuable and differ from the others.
            RivalSequenceReport seq=null;
            if((level.rivalEvents?.Length??0)>1)
            {
                seq=RivalSequenceAnalysis.Analyze(level,budget*4);
                if(!seq.Complete)flags.Add("SEQUENCE_INCOMPLETE");
                else
                {
                    if(!seq.Sequential)flags.Add("TIMERS_OVERLAP");
                    if(seq.MaxActiveThreats>2)flags.Add("TOO_MANY_THREATS_AT_ONCE");
                    if(seq.RepeatedSituations>0)flags.Add("REPEATED_RIVAL_SITUATION");
                    foreach(var e in seq.Events)
                    {
                        if(!e.ActivatesOnSolution||e.ResolveTurn<0)flags.Add("EVENT_"+(e.Index+1)+"_NOT_FACED_ON_SOLUTION");
                        if(!e.Matters)flags.Add("EVENT_"+(e.Index+1)+"_COSTS_NOTHING");
                        if(!e.Rescuable)flags.Add("EVENT_"+(e.Index+1)+"_NOT_RESCUABLE");
                    }
                }
            }
            return new DifficultyReport{LevelId=level.id,Branches=a,Bots=bots,
                WinningFirstMoveRatio=winning,TrapRatio=trap,Flags=flags.ToArray(),Sequence=seq};
        }
    }
}
