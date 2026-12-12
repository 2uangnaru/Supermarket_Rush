using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Adaptive Red Zone authoring: what happens to one rival event's zone when it is announced on a board that has
    // already lost cells to SOLD OUT, for each zone mode. All numbers are over the exact reachable state graph.
    public sealed class ZoneModeReport
    {
        public string Mode; public Level Level;
        public string Status; public int? MinMoves; public int States;
        public int Activations;             // reachable states where the event is announced
        public double LostShare;            // mean share of the authored zone already SOLD OUT at announcement
        public double DeadShare;            // announcements whose authored zone is entirely SOLD OUT (a sure miss)
        public double AdaptedShare;         // announcements where the zone actually differs from the authored one
        public double ExposureMean;         // mean min(capacity, targets inside the zone used) at announcement
        public double EmptyThreatShare;     // announcements with no target in the zone used (a sure miss)
        public bool WinBeforeRival;         // some win ends before event k has acted (the threat can be skipped entirely)
        public double ObjectiveWin, LookaheadWin, GreedyWin;
        public RivalSequenceReport Sequence;
        public List<string> Notes=new List<string>();
    }

    public static class ZoneDesigner
    {
        public static readonly string[] Modes={ZoneMode.Fixed,ZoneMode.Shrink,ZoneMode.Replenish,ZoneMode.Relocate};

        // Relocate target when the GD gave none: the same shape moved down as far as it fits (stock settles low).
        public static Cell[] DefaultAltZone(Level l,RivalEvent e)
        {
            int top=e.zone.Min(p=>p.row),bottom=e.zone.Max(p=>p.row),shift=l.rows-bottom;
            if(shift<=0)shift=-(top-1);
            return e.zone.Select(p=>new Cell{row=p.row+shift,column=p.column}).ToArray();
        }
        public static Level WithMode(Level l,int k,string mode,Cell[] alt=null)
        {
            var x=TimedRivalDesigner.Clone(l);var e=x.rivalEvents[k];
            e.zoneMode=mode==ZoneMode.Fixed?null:mode;
            e.altZone=mode==ZoneMode.Relocate?(alt??DefaultAltZone(x,e)):null;
            return x;
        }

        public static ZoneModeReport Evaluate(Level l,int k,int budget=200000,int botBudget=60000)
        {
            var e=l.rivalEvents[k];
            var rep=new ZoneModeReport{Mode=string.IsNullOrEmpty(e.zoneMode)?ZoneMode.Fixed:e.zoneMode,Level=l};
            var g=RescueGraph.Build(l,budget,false);
            rep.States=g.Nodes.Count;
            rep.Status=!g.Complete?"unknown":g.Root.Val==GraphValue.Win?"solvable":"unsolvable";
            rep.MinMoves=g.Root.Val==GraphValue.Win?g.Root.DistWin:(int?)null;
            var authored=e.zone.Select(p=>RuleEngine.Index(l,p.row,p.column)).OrderBy(i=>i).ToArray();
            rep.WinBeforeRival=g.Nodes.Any(n=>n.S.Outcome==Outcome.Win&&RuleEngine.Activation(l,n.S,k)!=RivalStatus.Done);
            double lost=0,dead=0,adapted=0,exposure=0,empty=0;
            foreach(var n in g.Nodes)
            {
                if(n.S.Outcome!=Outcome.Playing||RuleEngine.Activation(l,n.S,k)!=n.S.Turn)continue;
                // Announced on this turn: for untracked turn events Activation==Turn only at triggerTurn.
                rep.Activations++;
                int so=authored.Count(n.S.IsSoldOut);
                lost+=so/(double)authored.Length;if(so==authored.Length)dead++;
                var used=RuleEngine.Zone(l,n.S,k);
                if(!used.SequenceEqual(authored))adapted++;
                int targets=used.Count(i=>n.S.Board[i]==e.target[0]);
                exposure+=Math.Min(e.capacity,targets);if(targets==0)empty++;
            }
            if(rep.Activations>0)
            {
                double a=rep.Activations;
                rep.LostShare=lost/a;rep.DeadShare=dead/a;rep.AdaptedShare=adapted/a;rep.ExposureMean=exposure/a;rep.EmptyThreatShare=empty/a;
            }
            rep.ObjectiveWin=BotSimulation.Evaluate(l,BotProfile.Objective,botBudget).Win;
            rep.LookaheadWin=BotSimulation.Evaluate(l,BotProfile.Lookahead,botBudget).Win;
            rep.GreedyWin=BotSimulation.Evaluate(l,BotProfile.Greedy,botBudget).Win;
            if(l.rivalEvents.Length>1)rep.Sequence=RivalSequenceAnalysis.Analyze(l,budget*2);
            return rep;
        }

        // Compares every mode for event k and recommends one. The authored (fixed) zone is kept unless an adaptive
        // mode turns a frequent sure miss into a real, still rescuable threat without breaking solvability or the
        // planner bots: "game hay hơn, không phải mechanic nhiều hơn".
        public static (ZoneModeReport Best,List<ZoneModeReport> All,string Why) Recommend(Level l,int k,int budget=200000)
        {
            var all=Modes.Select(m=>Evaluate(WithMode(l,k,m),k,budget)).ToList();
            var fixedRep=all[0];
            ZoneModeReport best=fixedRep;string why;
            if(fixedRep.EmptyThreatShare<0.2&&fixedRep.DeadShare<0.1)
                why="fixed zone kept: the authored zone is rarely lost before the announcement (sure miss "+Pct(fixedRep.EmptyThreatShare)+")";
            else
            {
                var ok=all.Skip(1).Where(r=>r.Status=="solvable"&&r.LookaheadWin>=Math.Min(1,fixedRep.LookaheadWin)-0.05&&
                    r.EmptyThreatShare<fixedRep.EmptyThreatShare-0.1&&(r.Sequence==null||r.Sequence.Complete&&r.Sequence.Events[k].Rescuable)).ToList();
                if(ok.Count==0)why="fixed zone kept: no adaptive mode makes the threat real while keeping the level fair (sure miss "+Pct(fixedRep.EmptyThreatShare)+")";
                else
                {
                    // Smallest change that works: shrink < replenish < relocate in visual disruption.
                    best=ok.OrderBy(r=>r.EmptyThreatShare).ThenBy(r=>Array.IndexOf(Modes,r.Mode)).First();
                    why=best.Mode+": sure-miss announcements "+Pct(fixedRep.EmptyThreatShare)+" -> "+Pct(best.EmptyThreatShare)+
                        ", authored zone lost at announcement "+Pct(fixedRep.LostShare)+", zone adapted in "+Pct(best.AdaptedShare)+
                        ", Lookahead win "+Pct(fixedRep.LookaheadWin)+" -> "+Pct(best.LookaheadWin)+", Objective "+Pct(fixedRep.ObjectiveWin)+" -> "+Pct(best.ObjectiveWin);
                }
            }
            return (best,all,why);
        }
        // Teaching level for the adaptive zone (review 12/12/2026): one plain turn threat, easy, announced after the player
        // has already emptied part of its zone, so the replenish move is seen often and reads at once ("the rival steps to
        // the next shelf"). Variants only delay the announcement (triggerTurn 1..3); board, list and zone stay authored.
        public sealed class IntroCandidate { public Level Level; public ZoneModeReport Fixed, Adaptive; public double SeenGreedy, SeenRandom, ActsGreedy, Score; public string Why; }
        public static List<IntroCandidate> IntroCandidates(IEnumerable<Level> pool,int budget=100000)
        {
            var list=new List<IntroCandidate>();
            foreach(var src in pool)
            {
                if(src.rivalEvents==null||src.rivalEvents.Length!=1||RuleEngine.IsTimed(src.rivalEvents[0])||RuleEngine.HasSale(src))continue;
                // holes>0: the top zone cells start empty (an already sold-out shelf), announced at the authored turn.
                foreach(int holes in new[]{0,1,2})
                foreach(int trigger in holes>0?new[]{src.rivalEvents[0].triggerTurn}:new[]{1,2,3})
                foreach(int boost in new[]{0,2,3,4})
                foreach(int countdown in new[]{src.rivalEvents[0].countdown,2}.Distinct())
                {
                    var x=TimedRivalDesigner.Clone(src);x.rivalEvents[0].triggerTurn=trigger;x.rivalEvents[0].countdown=countdown;
                    if(holes>0)
                    {
                        var top=x.rivalEvents[0].zone.Where(p=>p.row==1).OrderBy(p=>p.column).Take(holes).ToList();
                        if(top.Count<holes||top.Count==x.rivalEvents[0].zone.Length)continue;
                        foreach(var p in top){var row=x.board[0].ToCharArray();row[p.column-1]='.';x.board[0]=new string(row);}
                    }
                    if(boost>0)
                    {
                        // A slightly longer list keeps the level going past the threat; never more than the shelf holds.
                        var g=x.goals.OrderByDescending(q=>q.count).ThenBy(q=>q.item).First();
                        int shelf=string.Concat(x.board).Count(c=>c==g.item[0]);
                        if(g.count+boost>shelf)continue;g.count+=boost;
                    }x.expectedSolution=Array.Empty<Move>();x.verification=null;
                    try{RuleEngine.Validate(x);}catch(ArgumentException){continue;}
                    var f=Evaluate(x,0,budget,budget);
                    if(f.Status!="solvable"||f.Activations==0)continue;
                    var a=Evaluate(WithMode(x,0,ZoneMode.Replenish),0,budget,budget);
                    if(a.Status!="solvable")continue;
                    // What a typical player meets (bot play, not the whole graph): the zone visibly adapted, then the rival acting.
                    var al=a.Level;var authored=al.rivalEvents[0].zone.Select(p=>RuleEngine.Index(al,p.row,p.column)).OrderBy(i=>i).ToArray();
                    bool Seen(State s)=>s.Outcome==Outcome.Playing&&RuleEngine.Activation(al,s,0)>=0&&!RuleEngine.Zone(al,s,0).SequenceEqual(authored);
                    bool Acts(State s)=>s.Outcome==Outcome.Playing&&RuleEngine.Activation(al,s,0)==RivalStatus.Done;
                    double seenG=BotSimulation.Reach(al,BotProfile.Greedy,Seen,budget),seenR=BotSimulation.Reach(al,BotProfile.Random,Seen,budget);
                    double actsG=BotSimulation.Reach(al,BotProfile.Greedy,Acts,budget);
                    if(double.IsNaN(seenG)||double.IsNaN(seenR)||double.IsNaN(actsG))continue;
                    // Seen often, makes the threat real, stays easy and short.
                    double score=seenG*2+seenR+actsG+(f.EmptyThreatShare-a.EmptyThreatShare)*2+a.GreedyWin+a.ObjectiveWin-(a.MinMoves??9)*0.1;
                    if(a.GreedyWin<0.6||seenG<0.5||actsG<0.5||a.MinMoves>6)score-=5;
                    list.Add(new IntroCandidate{Level=a.Level,Fixed=f,Adaptive=a,SeenGreedy=seenG,SeenRandom=seenR,ActsGreedy=actsG,Score=score,
                        Why="from L"+src.id+(holes>0?", "+holes+" zone shelf cell(s) empty from the start":"")+" announced at move "+trigger+(boost>0?", list +"+boost:"")+", countdown "+countdown+": zone adapts in "+Pct(a.AdaptedShare)+" of announcements, greedy sees it adapt "+Pct(seenG)+" (random "+Pct(seenR)+"), rival acts in greedy play "+Pct(actsG)+", sure miss "+
                            Pct(f.EmptyThreatShare)+" -> "+Pct(a.EmptyThreatShare)+", greedy "+Pct(a.GreedyWin)+", objective "+Pct(a.ObjectiveWin)+", min "+a.MinMoves});
                }
            }
            return list.OrderByDescending(c=>c.Score).ToList();
        }
        // Teaching level, two cycles (review 12/12/2026 #2): the player first SEES the rival lose shelf cells to SOLD OUT
        // (a plain fixed threat on a zone the player tends to empty), then the next threat on the same shelf adapts
        // (replenish) and is announced with its full countdown once the first has acted. Only a second, chained copy of
        // the authored threat is added (multi-rival, one red zone at a time); board stays, the list may grow a little.
        public sealed class TwoCycleCandidate { public Level Level; public ZoneModeReport Second; public double LossGreedy, LossRandom, SeenGreedy, SeenRandom, ActsGreedy, Score; public string Why; }
        public static List<TwoCycleCandidate> TwoCycleCandidates(IEnumerable<Level> pool,int budget=100000)
        {
            var list=new List<TwoCycleCandidate>();
            foreach(var src in pool)
            {
                // Sources: one plain turn threat, or a turn chain of two (long enough for two cycles): its second threat then
                // moves onto the first shelf and adapts. Short single-threat levels are usually won before a second cycle.
                if(src.rivalEvents==null||RuleEngine.HasSale(src)||src.rivalEvents.Any(q=>RuleEngine.IsTimed(q)||RuleEngine.IsAdaptive(q)))continue;
                if(src.rivalEvents.Length!=1&&!(src.rivalEvents.Length==2&&src.rivalEvents[1].after==1))continue;
                var e=src.rivalEvents[0];var f2=src.rivalEvents.Length==2?src.rivalEvents[1]:e;
                foreach(int trigger in new[]{e.triggerTurn,1}.Distinct())
                foreach(int countdown in new[]{e.countdown,2,1}.Distinct())
                foreach(int second in new[]{f2.countdown,e.countdown,2,3}.Distinct())
                foreach(int cap in new[]{f2.capacity,e.capacity,1}.Distinct())
                foreach(int rest in new[]{f2.rest,0,1}.Distinct())
                foreach(int boost in new[]{0,2,3,4,6})
                {
                    var x=TimedRivalDesigner.Clone(src);var a0=x.rivalEvents[0];a0.triggerTurn=trigger;a0.countdown=countdown;a0.zoneMode=null;a0.altZone=null;
                    var a1=new RivalEvent{triggerTurn=0,countdown=second,capacity=cap,target=a0.target,
                        zone=a0.zone.Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),after=1,rest=rest,zoneMode=ZoneMode.Replenish};
                    x.rivalEvents=new[]{a0,a1};
                    if(boost>0)
                    {
                        var g=x.goals.OrderByDescending(q=>q.count).ThenBy(q=>q.item).First();
                        int shelf=string.Concat(x.board).Count(c=>c==g.item[0]);
                        if(g.count+boost>shelf)continue;g.count+=boost;
                    }x.expectedSolution=Array.Empty<Move>();x.verification=null;
                    try{RuleEngine.Validate(x);}catch(ArgumentException){continue;}
                    var r=Evaluate(x,1,budget,budget);
                    if(r.Status!="solvable"){Reject("two-cycle: "+r.Status);continue;}
                    if(r.WinBeforeRival){Reject("two-cycle: win before the second cycle");continue;}
                    var al=r.Level;var authored=al.rivalEvents[0].zone.Select(p=>RuleEngine.Index(al,p.row,p.column)).OrderBy(i=>i).ToArray();
                    // Loss: the first threat is on the board while a cell of its shelf is SOLD OUT (the rival comes up short).
                    bool Loss(State s)=>s.Outcome==Outcome.Playing&&RuleEngine.Activation(al,s,0)>=0&&authored.Any(s.IsSoldOut);
                    // Seen: the second threat is announced on a shelf that moved; Acts: it then takes its turn.
                    bool Seen(State s)=>s.Outcome==Outcome.Playing&&RuleEngine.Activation(al,s,1)>=0&&!RuleEngine.Zone(al,s,1).SequenceEqual(authored);
                    bool Acts(State s)=>s.Outcome==Outcome.Playing&&RuleEngine.Activation(al,s,1)==RivalStatus.Done;
                    double lossG=BotSimulation.Reach(al,BotProfile.Greedy,Loss,budget),lossR=BotSimulation.Reach(al,BotProfile.Random,Loss,budget);
                    double seenG=BotSimulation.Reach(al,BotProfile.Greedy,Seen,budget),seenR=BotSimulation.Reach(al,BotProfile.Random,Seen,budget);
                    double actsG=BotSimulation.Reach(al,BotProfile.Greedy,Acts,budget);
                    if(new[]{lossG,lossR,seenG,seenR,actsG}.Any(double.IsNaN))continue;
                    double score=lossG+seenG*2+seenR+actsG+r.GreedyWin+r.ObjectiveWin-(r.MinMoves??9)*0.1;
                    if(r.GreedyWin<0.6||seenG<0.5||actsG<0.5||r.MinMoves>7)score-=5;
                    list.Add(new TwoCycleCandidate{Level=al,Second=r,LossGreedy=lossG,LossRandom=lossR,SeenGreedy=seenG,SeenRandom=seenR,ActsGreedy=actsG,Score=score,
                        Why="from L"+src.id+": threat at move "+trigger+", countdown "+countdown+", then the same shelf again (replenish, countdown "+second+", capacity "+cap+") "+(rest>0?"after "+rest+" quiet move":"right after")+(boost>0?", list +"+boost:"")+
                            ": greedy sees the first zone lose stock "+Pct(lossG)+" (random "+Pct(lossR)+"), sees the second zone adapt "+Pct(seenG)+" (random "+Pct(seenR)+"), second rival acts "+Pct(actsG)+
                            ", greedy "+Pct(r.GreedyWin)+", objective "+Pct(r.ObjectiveWin)+", min "+r.MinMoves});
                }
            }
            return list.OrderByDescending(c=>c.Score).ToList();
        }
        // Multi-rival introduction (review 12/12/2026 #2): the generated chains are too hard to teach "a second threat
        // follows the first" (L110 proxy 0.99). Design backwards from an easy single-threat level instead: keep it whole
        // and add ONE light follow-up (same wanted item, capacity 1, 2-3 moves of warning, 0-1 quiet move between threats)
        // on another 2x2 shelf. Keep variants the rival cannot be skipped by and actually reaches in greedy play, and
        // rank by the progression difficulty proxy (bots), easiest first.
        // Why teaching/intro variants were dropped (reason -> count), filled by TwoCycleCandidates and ChainIntroCandidates.
        public static readonly Dictionary<string,int> Rejects=new Dictionary<string,int>();
        static void Reject(string why){Rejects.TryGetValue(why,out int n);Rejects[why]=n+1;}
        public sealed class ChainIntroCandidate { public Level Level; public ZoneModeReport Second; public double ActsGreedy, Difficulty, Score; public string Why; }
        public static List<ChainIntroCandidate> ChainIntroCandidates(IEnumerable<Level> pool,int budget=100000)
        {
            var list=new List<ChainIntroCandidate>();
            foreach(var src in pool)
            {
                if(src.rivalEvents==null||src.rivalEvents.Length!=1||RuleEngine.IsTimed(src.rivalEvents[0])||RuleEngine.HasSale(src)||RuleEngine.IsAdaptive(src.rivalEvents[0]))continue;
                var e=src.rivalEvents[0];var first=new HashSet<int>(e.zone.Select(p=>RuleEngine.Index(src,p.row,p.column)));
                for(int r=1;r<src.rows;r++)
                for(int c=1;c<src.columns;c++)
                foreach(int cd in new[]{3,2})
                foreach(int rest in new[]{1,0})
                foreach(int boost in new[]{0,2,3,4,6})
                {
                    var zone=new[]{new Cell{row=r,column=c},new Cell{row=r,column=c+1},new Cell{row=r+1,column=c},new Cell{row=r+1,column=c+1}};
                    if(zone.All(p=>first.Contains(RuleEngine.Index(src,p.row,p.column))))continue;
                    var x=TimedRivalDesigner.Clone(src);
                    x.rivalEvents=new[]{x.rivalEvents[0],new RivalEvent{triggerTurn=0,countdown=cd,capacity=1,target=e.target,zone=zone,after=1,rest=rest}};
                    if(boost>0)
                    {
                        var g=x.goals.OrderByDescending(q=>q.count).ThenBy(q=>q.item).First();
                        int shelf=string.Concat(x.board).Count(ch=>ch==g.item[0]);
                        if(g.count+boost>shelf)continue;g.count+=boost;
                    }x.expectedSolution=Array.Empty<Move>();x.verification=null;
                    try{RuleEngine.Validate(x);}catch(ArgumentException){continue;}
                    var rep=Evaluate(x,1,budget,budget);
                    if(rep.Status!="solvable"){Reject("chain: "+rep.Status);continue;}
                    if(rep.WinBeforeRival){Reject("chain: win before the second rival");continue;}
                    if(rep.EmptyThreatShare>0.3){Reject("chain: second threat often a sure miss");continue;}
                    var al=rep.Level;
                    double acts=BotSimulation.Reach(al,BotProfile.Greedy,s=>s.Outcome==Outcome.Playing&&RuleEngine.Activation(al,s,1)==RivalStatus.Done,budget);
                    if(double.IsNaN(acts)||acts<0.6){Reject("chain: second rival rarely acts in greedy play");continue;}
                    double diff=ProgressionDirector.Profile(al,null,budget,budget).Difficulty;
                    list.Add(new ChainIntroCandidate{Level=al,Second=rep,ActsGreedy=acts,Difficulty=diff,Score=acts-diff*2-(rep.MinMoves??9)*0.05,
                        Why="from L"+src.id+": second threat (same item "+e.target+", capacity 1, warning "+cd+" moves, "+rest+" quiet move(s) after the first) on rows "+r+"-"+(r+1)+" columns "+c+"-"+(c+1)+
                            (boost>0?", list +"+boost:"")+": difficulty proxy "+Math.Round(diff,2)+", second rival acts in greedy play "+Pct(acts)+", sure-miss announcements "+Pct(rep.EmptyThreatShare)+
                            ", greedy "+Pct(rep.GreedyWin)+", objective "+Pct(rep.ObjectiveWin)+", min "+rep.MinMoves});
                }
            }
            return list.OrderByDescending(c=>c.Score).ToList();
        }
        static string Pct(double x)=>Math.Round(x*100)+"%";
    }
}
