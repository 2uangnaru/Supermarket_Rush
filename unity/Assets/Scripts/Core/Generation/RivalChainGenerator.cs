using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Multi-rival levels: the first event comes from the single-event motif search (DesignIntentGenerator), every
    // follow-up event is searched on the composed level and chained after the previous one (after = previous, rest =
    // moves of calm), so threats stay sequential and never stack two timers. Each follow-up must create its own
    // situation (different target, rescue or size) and every event must still matter in the final level. Timers are
    // designed per event afterwards with the timed designer (the other events keep their own settings).
    // Deterministic: proposals come from GenRng(seed), budgets count evaluations.
    public static class RivalChainGenerator
    {
        // ĐỀ XUẤT: gates of the composed level (design hypotheses, not player data).
        public const int MaxThreatsAtOnce=2, MaxTrapsOnSolution=1;
        public static readonly int[] Countdowns={1,2,3,4}, Rests={0,1,2,3}, Capacities={1,2};
        // ĐỀ XUẤT: more threats must not turn the level into a wall. Bot win floors (turn mode) by intent, calibrated on
        // the approved 15 levels: Casual 86-100% on normal levels, Average 31-37% only on the hardest (L5, L15). The
        // Beginner bot is deliberately pessimistic (3-13% on approved levels) and is not gated here.
        public static double AverageFloor(TimedIntent i)=>i==TimedIntent.Intro?0.9:i==TimedIntent.Climax?0.5:0.75;
        public static double CasualFloor(TimedIntent i)=>i==TimedIntent.Intro?0.85:i==TimedIntent.Climax?0.35:0.6;

        // Event count when the GD leaves it to the generator: intro levels teach one threat; tension adds a second,
        // climax tries a third and keeps two when no third event passes its gates.
        public static int AutoEvents(GenerateRequest q)=>q.Intent==RescueIntent.Relax?1:q.TimedIntent==TimedIntent.Intro?1:q.TimedIntent==TimedIntent.Climax?3:2;

        // Timing plan per event: q.Timing for the first, FollowUpTimings (cycled) for the others; "auto" lets the
        // designer pick hybrid or true and keeps turn mode when no timer passes.
        public static string TimingOf(GenerateRequest q,int k)
        {
            if(k==0)return q.Timing;
            var f=q.FollowUpTimings;
            if(f!=null&&f.Length>0)return f[(k-1)%f.Length];
            return q.Timing==RivalTiming.Turn?RivalTiming.Turn:"auto";
        }

        public static GenSpec BaseSpec(GenerateRequest q)
        {
            var s=DesignIntentGenerator.SpecFor(q);
            if(q.Spec==null)
            {
                // Room for several threats: taller board, longer level, a bigger (still bounded) search.
                s.Rows=Math.Max(s.Rows,6);s.Cols=Math.Max(s.Cols,5);s.StateBudget=Math.Max(s.StateBudget,60000);
                s.MaxMoves=Math.Max(s.MaxMoves,6);
            }
            return s;
        }

        public static List<GeneratedLevel> Generate(GenerateRequest q,Func<string,int,int,bool> progress=null,Action<string> log=null)
        {
            int want=q.Events>0?q.Events:AutoEvents(q);bool auto=q.Events<=0;
            var spec=BaseSpec(q);
            log?.Invoke("chain plan: "+want+" event(s), first countdown "+spec.Countdown+", follow-ups "+string.Join(",",Enumerable.Range(1,Math.Max(0,want-1)).Select(k=>TimingOf(q,k))));
            // Stage 1: turn-mode boards for the first event (same motif search and gates as single-event drafts).
            var bases=new List<Level>();var keys=new HashSet<string>();
            LevelGenerator.SearchTurn(spec,q.Seed,q.Attempts,(l,r)=>
            {
                if(!keys.Add(LevelGenerator.CanonicalFingerprint(l)))return true;
                if(!LevelGenerator.Verify(l,500000))return true;
                bases.Add(l);return bases.Count<Math.Max(q.Want,2*q.TurnShortlist); // chains fail more often than single drafts
            },(a,acc)=>progress==null||progress("base",a,q.Attempts),q.Audit);

            var result=new List<GeneratedLevel>();var seen=new HashSet<string>();int bi=0;
            foreach(var b in bases)
            {
                if(progress!=null&&!progress("chain",bi,bases.Count))break;
                var rng=new GenRng(GenRng.Mix(q.Seed,"chain/"+bi++));
                var cur=b;List<Level> last=null;
                for(int k=1;k<want;k++)
                {
                    var next=AddEvent(cur,k,q,spec,rng,log);
                    if(next.Count==0){log?.Invoke("base "+bi+": no follow-up event #"+(k+1)+" passed");break;}
                    cur=next[0];last=next;
                }
                if(cur.rivalEvents.Length<Math.Min(2,want)||(!auto&&cur.rivalEvents.Length<want))continue;
                // Stage 3: timers, event by event, on the composed level. The ranked alternatives of the last follow-up
                // are each tried, so a timer that fails on the best follow-up can still pass on the next one.
                foreach(var composed in last??new List<Level>{cur})
                {
                    var timed=DesignTimers(composed,q,log,out double quality,out string why);
                    if(timed==null)continue;
                    if(!LevelGenerator.Verify(timed,500000)){log?.Invoke("rejected: unsolvable after timers");continue;}
                    var seq=RivalSequenceAnalysis.Analyze(timed,400000);
                    var fails=Gates(seq,timed,null);
                    var slow=PlaythroughAnalysis.Analyze(timed,true,400000);
                    if(slow.Complete&&slow.TrapsOnSolution>MaxTrapsOnSolution)fails.Add("hidden traps on the solution ("+slow.TrapsOnSolution+")");
                    if(fails.Count>0){log?.Invoke("rejected chain: "+string.Join("; ",fails));continue;}
                    if(!seen.Add(LevelGenerator.CanonicalFingerprint(timed)))continue;
                    var g=new GeneratedLevel{Level=timed,Playthrough=slow,Sequence=seq,
                        Quality=quality+Score(seq),Rationale=timed.rivalEvents.Length+" rival events: "+string.Join(" → ",Enumerable.Range(0,timed.rivalEvents.Length)
                            .Select(k=>"#"+(k+1)+" "+Describe(timed.rivalEvents[k])+" ("+seq.Events[k].RescueOnSolution+")"))+". "+why};
                    result.Add(g);
                    break; // one draft per base board: the alternatives are fallbacks, not near-duplicate drafts
                }
            }
            result=result.OrderByDescending(x=>x.Quality).Take(q.Want).ToList();
            for(int i=0;i<result.Count;i++)
            {
                var l=result[i].Level;l.id=q.FirstId+i;
                string plan=string.Join("+",l.rivalEvents.Select(RuleEngine.Timing));
                l.name=spec.Intent+" x"+l.rivalEvents.Length+" "+plan+" #"+(i+1);
                l.designIntent="GENERATED-DRAFT intent="+spec.Intent+" events="+l.rivalEvents.Length+" timing="+plan+" timedIntent="+q.TimedIntent+" seed="+q.Seed+
                    ": cần GD review trước khi đưa vào progression.";
            }
            return result;
        }

        public static string Describe(RivalEvent e)=>RuleEngine.Timing(e)+(RuleEngine.IsTriggered(e)?"/triggered":"")+" "+e.target+"x"+e.capacity+
            " zone "+e.zone.Length+" countdown "+e.countdown+(RuleEngine.IsTimed(e)?" timer "+e.timerSeconds+"s":"")+(e.after>0?" after #"+e.after+" rest "+e.rest:"");

        // Ranked follow-ups kept per stage (the best is chained on; all are tried for the timers of the last event).
        public const int Alternatives=3;

        // Stage 2: one chained turn-mode follow-up event, searched on the composed level. Returns the passing
        // candidates, best first (at most Alternatives).
        static List<Level> AddEvent(Level cur,int k,GenerateRequest q,GenSpec spec,GenRng rng,Action<string> log)
        {
            var prev=cur.rivalEvents[k-1];
            var items=RuleEngine.Items.Where(c=>string.Concat(cur.board).Count(x=>x==c)>=3).ToList();
            // Prefer a new item, then the goal items: the follow-up must be a new situation.
            var order=items.OrderBy(c=>c.ToString()==prev.target?2:cur.goals.Any(g=>g.item==c.ToString())?1:0).ThenBy(_=>rng.Next()).ToList();
            var passed=new List<(Level l,double score)>();int tried=0;
            for(int attempt=0;attempt<q.ChainCandidates&&tried<q.ChainCandidates;attempt++)
            {
                char y=order[attempt%order.Count];
                int rest=Rests[rng.Int(Rests.Length)],cd=Countdowns[rng.Int(Countdowns.Length)],cap=Capacities[rng.Int(Capacities.Length)];
                if(cd==prev.countdown&&rng.Int(3)>0)cd=Countdowns[(Array.IndexOf(Countdowns,cd)+1+rng.Int(Countdowns.Length-1))%Countdowns.Length];
                int surplus=rng.Int(2);
                var l=TimedRivalDesigner.Clone(cur);
                var goal=l.goals.FirstOrDefault(g=>g.item==y.ToString());
                int stock=string.Concat(l.board).Count(c=>c==y);
                if(goal==null)
                {
                    int count=Math.Min(stock-surplus,4+rng.Int(4));if(count<3)continue;
                    l.goals=l.goals.Concat(new[]{new Goal{item=y.ToString(),count=count}}).OrderBy(g=>g.item).ToArray();
                }
                // Zone: a window around target items on the board the player will see when the event activates
                // (shortest win of the level with the new order, at the previous event's resolution + rest).
                var board=BoardAtActivation(l,k,rest,out int left);if(board==null)continue;
                // The threat must land before the shortest win ends the level, or the player simply outruns it.
                if(left<=1)continue;
                cd=Math.Min(cd,left-1);
                if(cd==prev.countdown&&cd>1&&rng.Int(2)==0)cd--;
                var zone=PickZone(l,board,y,cap,rng);if(zone==null)continue;
                var e=new RivalEvent{triggerTurn=0,countdown=cd,capacity=cap,target=y.ToString(),zone=zone,after=k,rest=rest};
                l.rivalEvents=l.rivalEvents.Concat(new[]{e}).ToArray();
                try{RuleEngine.Validate(l);}catch(ArgumentException){continue;}
                tried++;
                if(!LevelGenerator.Verify(l,300000))continue;
                if(l.verification.minMoves>spec.MaxMoves+3*k)continue;
                var seq=RivalSequenceAnalysis.Analyze(l,300000);
                var fails=Gates(seq,l,k);
                if(fails.Count>0){log?.Invoke("  follow-up #"+(k+1)+" "+Describe(e)+": "+string.Join("; ",fails));continue;}
                // Bot check (bounded-cognition profiles, turn mode): the extra threat must stay fair.
                var bots=TimeAnalysis.Analyze(l,PlayerProfile.Defaults,new TimeAnalysisOptions{StateBudget=200000});
                if(bots.Status!="ok")continue;
                double avg=bots.Get("Average").Win,beg=bots.Get("Casual").Win;
                if(avg<AverageFloor(q.TimedIntent)||beg<CasualFloor(q.TimedIntent)){log?.Invoke("  follow-up #"+(k+1)+" "+Describe(e)+": too hard for bots (Average "+avg.ToString("0.00")+", Casual "+beg.ToString("0.00")+")");continue;}
                double score=Score(seq)+0.5*avg+0.3*beg-0.02*Math.Abs(l.verification.minMoves-(spec.MaxMoves+k));
                passed.Add((l,score));
            }
            return passed.OrderByDescending(x=>x.score).Take(Alternatives).Select(x=>x.l).ToList();
        }

        // Board on the shortest worst-case win when event k would activate (previous event resolved + rest moves).
        static string BoardAtActivation(Level l,int k,int rest,out int left)
        {
            left=0;
            var probe=TimedRivalDesigner.Clone(l);var sol=Solver.Solve(probe,null,300000);if(sol.Solution==null)return null;
            var s=RuleEngine.Start(probe);int resolved=-1;
            var prev=probe.rivalEvents[k-1];
            foreach(var m in sol.Solution)
            {
                var before=s;s=RuleEngine.Play(probe,s,m).State;
                if(resolved<0&&RuleEngine.Activation(probe,before,k-1)>=0&&RuleEngine.Activation(probe,s,k-1)==RivalStatus.Done)resolved=s.Turn;
                if(resolved>=0&&s.Turn>=resolved+rest){left=sol.Solution.Length-s.Turn;return s.Outcome==Outcome.Playing?s.Board:null;}
            }
            return null;
        }

        static Cell[] PickZone(Level l,string board,char y,int cap,GenRng rng)
        {
            var shapes=new[]{(1,2),(2,1),(2,2),(1,3)};
            var options=new List<Cell[]>();
            foreach(var (h,w) in shapes)
                for(int r=1;r+h-1<=l.rows;r++)for(int c=1;c+w-1<=l.columns;c++)
                {
                    int hits=0;var cells=new List<Cell>();
                    for(int i=0;i<h;i++)for(int j=0;j<w;j++){cells.Add(new Cell{row=r+i,column=c+j});if(board[RuleEngine.Index(l,r+i,c+j)]==y)hits++;}
                    if(hits>=1&&hits<=cap+1)options.Add(cells.ToArray());
                }
            return options.Count==0?null:options[rng.Int(options.Count)];
        }

        // Gates on the composed level. newEvent: index of the event just added (null = final level).
        public static List<string> Gates(RivalSequenceReport s,Level l,int? newEvent)
        {
            var f=new List<string>();
            if(!s.Complete){f.Add("analysis budget");return f;}
            if(!s.StartWinnable){f.Add("unsolvable");return f;}
            if(!s.Sequential)f.Add("two timers at once");
            if(s.MaxActiveThreats>MaxThreatsAtOnce)f.Add("too many threats at once ("+s.MaxActiveThreats+")");
            foreach(var e in s.Events)
            {
                string id="#"+(e.Index+1);
                if(!e.ActivatesOnSolution)f.Add(id+" never appears on the solution");
                else if(e.ExposureAtActivation<1)f.Add(id+" zone empty when it appears");
                else if(e.ResolveTurn<0)f.Add(id+" outrun on the solution: the player never faces it");
                if(!e.Matters)f.Add(id+" grab never costs anything");
                if(!e.Rescuable)f.Add(id+" cannot be rescued");
            }
            if(newEvent.HasValue)
            {
                var e=s.Events[newEvent.Value];
                if(!e.RealThreat&&e.RecoverableGrabs==0)f.Add("#"+(newEvent+1)+" no real threat");
            }
            if(s.RepeatedSituations>0)f.Add("repeats an earlier situation");
            if(l.rivalEvents.Length>=2&&s.DistinctCountdowns<2&&s.DistinctTimers<2)f.Add("every event has the same countdown");
            return f;
        }

        // Higher = more distinct situations, real threats with a rescue, calm between them.
        public static double Score(RivalSequenceReport s)
        {
            double v=0;
            foreach(var e in s.Events)
            {
                v+=e.RealThreat?0.3:0.1;
                v+=e.RestOnSolution>=1&&e.RestOnSolution<=3?0.1:0;
                v+=e.RescueOnSolution!=Rescue.None?0.1:0;
            }
            v+=0.1*s.Events.Select(e=>e.RescueOnSolution).Distinct().Count()+0.05*s.Events.Select(e=>e.Target).Distinct().Count();
            v+=0.05*(s.DistinctCountdowns+s.DistinctTimers+s.DistinctCapacities);
            return v;
        }

        // Stage 3: per-event timer design. Plan "turn" keeps turn mode; "hybrid"/"true" must pass the designer;
        // "auto" tries both and falls back to turn mode. Timers already used in the level are avoided (diversity).
        static Level DesignTimers(Level l,GenerateRequest q,Action<string> log,out double quality,out string why)
        {
            quality=0;why="";var cur=TimedRivalDesigner.Clone(l);var reasons=new List<string>();
            for(int k=0;k<cur.rivalEvents.Length;k++)
            {
                string plan=TimingOf(q,k);
                if(plan==RivalTiming.Turn)continue;
                var o=new TimedDesignOptions{MaxTrueFloor=1};
                if(plan==RivalTiming.Hybrid)o.Expiries=new[]{RivalMode.NextMove};
                else if(plan==RivalTiming.True)o.Expiries=new[]{RivalMode.Immediate};
                else if(plan=="triggered")
                {
                    o.Expiries=new[]{RivalMode.NextMove,RivalMode.Immediate};o.TriggeredOnly=true;
                    var target=cur.rivalEvents[k].target;
                    o.Triggers=cur.goals.Where(g=>g.item!=target).SelectMany(g=>Enumerable.Range(1,Math.Min(3,g.count)).Select(c=>(g.item,c))).ToArray();
                    if(o.Triggers.Length==0){log?.Invoke("  #"+(k+1)+" triggered: no other order to trigger it");return null;}
                }
                o.AvoidTimers=cur.rivalEvents.Where(RuleEngine.IsTimed).Select(e=>e.timerSeconds).ToArray();
                var rec=TimedRivalDesigner.Recommend(cur,k,q.TimedIntent,o);
                if(!rec.UseTimer)
                {
                    if(plan=="auto"){reasons.Add("#"+(k+1)+" turn ("+Short(rec)+")");continue;}
                    log?.Invoke("  #"+(k+1)+" "+plan+" rejected: "+Short(rec));return null;
                }
                cur=rec.Apply(cur);quality+=rec.Best.Score;reasons.Add("#"+(k+1)+" "+rec.Best.Label);
            }
            why=string.Join("; ",reasons);
            return cur;
        }
        static string Short(TimedRecommendation r)=>r.Best==null?r.Rationale:string.Join(", ",r.Best.Fails.Take(2));
    }
}
