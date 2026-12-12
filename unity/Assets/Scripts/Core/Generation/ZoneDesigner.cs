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
        static string Pct(double x)=>Math.Round(x*100)+"%";
    }
}
