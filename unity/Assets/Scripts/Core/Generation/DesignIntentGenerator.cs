using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // What the GD asks for. Timing: turn | hybrid | true | auto (hybrid or true, whichever the designer gates prefer).
    // FlashSale always builds a triggered event (hybrid or true timer once the sale starts).
    public sealed class GenerateRequest
    {
        public RescueIntent Intent=RescueIntent.Direct;
        public string Timing=RivalTiming.Turn;
        public TimedIntent TimedIntent=TimedIntent.Tension;
        public ulong Seed=1;
        public int Attempts=600;      // candidate evaluations of the turn search (deterministic budget)
        public int TurnShortlist=6;   // accepted turn boards passed to the (slower) timer stage
        public int Want=3;
        public int FirstId=900;
        public GenSpec Spec;          // optional override of GenSpec.For(Intent)
        public TimedDesignOptions TimerOptions; // optional override
        public Action<GenReport> Audit;   // optional: every turn-stage evaluation (benchmarks, rejection causes)
        // Rival events per level: 1 = single-event drafts (default), N = exactly N chained events, 0 = the generator
        // decides from the design intent (RivalChainGenerator.AutoEvents). Each follow-up event gets its own timing
        // from FollowUpTimings (turn | hybrid | true | triggered | auto, cycled); null = turn for turn levels, else auto.
        public int Events=1;
        public string[] FollowUpTimings;
        public int ChainCandidates=60;    // follow-up proposals evaluated per event and base board (deterministic budget)
    }

    public static class DesignIntentGenerator
    {
        public const int MaxTimedTrapsOnSolution=2; // ĐỀ XUẤT: reject timed drafts with this many slow-mode traps on the line
        public static GenSpec SpecFor(GenerateRequest q)
        {
            var s=q.Spec??GenSpec.For(q.Intent);
            if(q.Timing==RivalTiming.True&&q.Intent!=RescueIntent.Relax)
            {
                // True timing lives on surplus boards with a small, readable zone: running out of time costs the
                // surplus (and must cost something), not the whole level. The right surplus depends on the board
                // (match-3 granularity), so Generate tries cap..cap+2 and lets the stake/recovery gates choose.
                s.Cap=Math.Min(s.Cap,2);s.Surplus=Math.Max(s.Cap,s.Surplus);s.RecoverableThreat=true;
                s.ZoneW=Math.Min(s.ZoneW,2);s.ZoneH=Math.Min(s.ZoneH,2);
                // Roomier board: more ways to regroup the target after a grab (post-timeout recovery).
                if(q.Spec==null){s.Rows=Math.Max(s.Rows,6);s.StateBudget=Math.Max(s.StateBudget,40000);}
            }
            // Hybrid Tension/Climax: the grab after a timeout must cost the surplus, not the level (designer gate HybridRecoverMin).
            if(q.Timing==RivalTiming.Hybrid&&q.TimedIntent!=TimedIntent.Intro&&q.Spec==null&&q.Intent!=RescueIntent.Relax&&q.Intent!=RescueIntent.FlashSale&&q.Intent!=RescueIntent.Critical)
            {s.Surplus=Math.Max(1,s.Surplus);s.RecoverableThreat=true;}
            // Intro timers teach the clock without punishment: running out must stay recoverable (PTR > 0).
            if(q.TimedIntent==TimedIntent.Intro&&(q.Timing!=RivalTiming.Turn||q.Intent==RescueIntent.FlashSale)&&q.Spec==null){s.Surplus=Math.Max(1,s.Surplus);s.RecoverableThreat=true;s.MaxMoves=Math.Min(s.MaxMoves,3);s.MinOpening=Math.Max(s.MinOpening,0.7);}
            return s;
        }

        // progress(stage, done, total) returns false to cancel. Same request => same levels.
        public static List<GeneratedLevel> Generate(GenerateRequest q,Func<string,int,int,bool> progress=null,Action<string> log=null)
        {
            if(q.Events!=1)return RivalChainGenerator.Generate(q,progress,log);
            var spec=SpecFor(q);
            bool timed=q.Timing!=RivalTiming.Turn||q.Intent==RescueIntent.FlashSale;
            var shortlist=new List<(Level L,GenReport R)>();var keys=new HashSet<string>();
            int need=timed?Math.Max(q.Want,q.TurnShortlist):q.Want;
            int variants=q.Timing==RivalTiming.True&&q.Spec==null?3:1,baseSurplus=spec.Surplus,done=0;
            for(int v=0;v<variants;v++)
            {
                spec.Surplus=baseSurplus+v;int found=0,budget=q.Attempts/variants;
                LevelGenerator.SearchTurn(spec,q.Seed,budget,(l,r)=>
                {
                    if(!keys.Add(LevelGenerator.CanonicalFingerprint(l))){log?.Invoke("rejected: duplicate (colour/mirror)");return true;}
                    if(!LevelGenerator.Verify(l)){log?.Invoke("rejected: solver could not verify");return true;}
                    shortlist.Add((l,r));return ++found<need;
                },(a,acc)=>progress==null||progress("turn",done+a,q.Attempts),q.Audit);
                done+=budget;
            }

            var result=new List<GeneratedLevel>();int k=0;
            foreach(var (l,r) in shortlist)
            {
                if(progress!=null&&!progress("timer",k,shortlist.Count))break;
                k++;
                var g=new GeneratedLevel{Level=l,Turn=r};
                if(!timed){g.Quality=-r.Penalty;g.Rationale="Turn-Based "+spec.Intent+": minMoves "+r.M["minMoves"]+", opening "+r.M["opening"].ToString("0.00");result.Add(g);continue;}
                var o=q.TimerOptions??new TimedDesignOptions();
                if(q.TimerOptions==null)
                {
                    if(q.Timing==RivalTiming.Hybrid)o.Expiries=new[]{RivalMode.NextMove};
                    else if(q.Timing==RivalTiming.True)o.Expiries=new[]{RivalMode.Immediate};
                    o.MaxTrueFloor=1; // floor 0 is allowed, not required: 1 guaranteed move often keeps the board robust
                    var ev=l.rivalEvents[0];
                    if(RuleEngine.IsTriggered(ev)){o.Triggers=new[]{(ev.activateItem,ev.activateCount)};o.TriggeredOnly=true;}
                }
                // Recommend starts from a turn-style countdown; the flash sale proxy keeps its 2-move floor.
                var probe=TimedRivalDesigner.Clone(l);
                if(RuleEngine.IsTriggered(probe.rivalEvents[0])){var e=probe.rivalEvents[0];e.countdown=Math.Max(2,e.countdown);}
                g.Timer=TimedRivalDesigner.Recommend(probe,0,q.TimedIntent,o);
                if(!g.Timer.UseTimer){log?.Invoke("rejected "+LevelGenerator.Fingerprint(l)+": "+g.Timer.Rationale);continue;}
                g.Level=g.Timer.Apply(probe);
                if(!LevelGenerator.Verify(g.Level)){log?.Invoke("rejected: unsolvable with timer");continue;} // worst-case timing must stay solvable
                // Whole play-through: a slow player must not meet two "looks best but loses" moves on the intended line.
                // (Turn drafts keep their traps: there they are the puzzle insight.)
                g.Playthrough=PlaythroughAnalysis.Analyze(g.Level,true);
                if(g.Playthrough.Complete&&g.Playthrough.TrapsOnSolution>=MaxTimedTrapsOnSolution){log?.Invoke("rejected: hidden traps on the solution when slow ("+g.Playthrough.TrapsOnSolution+")");continue;}
                g.Quality=g.Timer.Best.Score;g.Rationale=g.Timer.Rationale;
                result.Add(g);
            }
            result=result.OrderByDescending(x=>x.Quality).Take(q.Want).ToList();
            for(int i=0;i<result.Count;i++)
            {
                var l=result[i].Level;l.id=q.FirstId+i;
                string timing=l.rivalEvents.Length>0?RuleEngine.Timing(l.rivalEvents[0]):RivalTiming.Turn;
                l.name=spec.Intent+" "+timing+" #"+(i+1);
                l.designIntent="GENERATED-DRAFT intent="+spec.Intent+" timing="+timing+(timed?" timedIntent="+q.TimedIntent:"")+" seed="+q.Seed+
                    ": cần GD review trước khi đưa vào progression.";
            }
            return result;
        }
    }
}
