using System;
using System.Linq;
using System.Collections.Generic;

namespace SupermarketRush.Core
{
    public sealed class BranchReport
    {
        public Move Move;
        public string Status, ImmediateReason;
        public int? MinMovesAfter;
        public int States;
        public int TargetInZoneAfterMove;
        public int Stolen;
    }

    public sealed class AnalysisReport
    {
        public string Status;
        public int ValidFirstMoves, WinningFirstMoves, LosingFirstMoves, UnknownFirstMoves;
        public int StatesExamined;
        public int? MinMoves, MinSafeMoves, RescueMargin;
        public int? ZoneTargetCount, ExpectedSteal, StockSurplus, Threat;
        public BranchReport[] Branches;
    }

    // An authoring-time analysis, not runtime AI. All branches use RuleEngine.
    public static class LevelAnalysis
    {
        public static AnalysisReport Analyze(Level level, State initial=null, int totalBudget=50000)
        {
            if(totalBudget<1)throw new ArgumentOutOfRangeException(nameof(totalBudget));
            initial=initial??RuleEngine.Start(level);
            var report=new AnalysisReport();
            var branches=new List<BranchReport>();
            var warning=RuleEngine.Warnings(level,initial).FirstOrDefault();
            // The rival takes every item in its zone: the exposure is every grocery the list still needs there,
            // and the threat is what the list would be short of if the zone were emptied now.
            int TargetInZone(State s,RivalEvent e)
                =>RuleEngine.Zone(level,s,e).Count(i=>s.Remaining.TryGetValue(s.Board[i],out int need)&&need>0);
            int Shortfall(State s,RivalEvent e,bool exposed)
            {
                var zone=exposed?new HashSet<int>(RuleEngine.Zone(level,s,e)):new HashSet<int>();
                int shortfall=0;
                foreach(var g in s.Remaining)
                {
                    if(g.Value<=0)continue;
                    int outside=0;for(int i=0;i<s.Board.Length;i++)if(s.Board[i]==g.Key&&!zone.Contains(i))outside++;
                    shortfall+=Math.Max(0,g.Value-outside);
                }
                return shortfall;
            }
            if(warning!=null)
            {
                report.ZoneTargetCount=TargetInZone(initial,warning);
                report.ExpectedSteal=RuleEngine.Zone(level,initial,warning).Count(i=>initial.Board[i]!='.');
                report.Threat=Shortfall(initial,warning,true);
                report.StockSurplus=report.ZoneTargetCount-report.Threat;
            }
            if(initial.Outcome!=Outcome.Playing)
            {
                report.Status=initial.Outcome==Outcome.Win?"solvable":"unsolvable";
                report.MinMoves=initial.Outcome==Outcome.Win?0:(int?)null;
                report.Branches=Array.Empty<BranchReport>();return report;
            }

            var moves=RuleEngine.ValidMoves(level,initial.Board);
            report.ValidFirstMoves=moves.Count;
            foreach(var move in moves)
            {
                var next=RuleEngine.Advance(level,initial,move);
                var b=new BranchReport{Move=move,ImmediateReason=next.Reason,Stolen=next.Stolen-initial.Stolen};
                if(warning!=null)b.TargetInZoneAfterMove=TargetInZone(next,warning);
                if(next.Outcome==Outcome.Win){b.Status="solvable";b.MinMovesAfter=0;}
                else if(next.Outcome==Outcome.Lose)b.Status="unsolvable";
                else if(report.StatesExamined>=totalBudget)b.Status="unknown";
                else
                {
                    var solved=Solver.Solve(level,next,totalBudget-report.StatesExamined);
                    b.Status=solved.Status;b.States=solved.States;b.MinMovesAfter=solved.MinMoves;
                    report.StatesExamined+=solved.States;
                    // A budget-limited search may already have proved existence of a win.
                    if(b.Status=="unknown"&&solved.Solution!=null)b.Status="solvable";
                }
                branches.Add(b);
                if(b.Status=="solvable")
                {
                    report.WinningFirstMoves++;
                    int length=1+b.MinMovesAfter.Value;
                    report.MinMoves=report.MinMoves.HasValue?Math.Min(report.MinMoves.Value,length):length;
                }
                else if(b.Status=="unsolvable")report.LosingFirstMoves++;
                else report.UnknownFirstMoves++;
            }
            report.Branches=branches.ToArray();
            report.Status=report.WinningFirstMoves>0?"solvable":report.UnknownFirstMoves>0?"unknown":"unsolvable";

            // Rescue metric is defined only for the currently active warning:
            // first turn where enough target stock is preserved against that event.
            // Search only up to the due turn. A terminal win before AI is safe.
            // A rescue is NOT a proof of eventual level victory.
            if(warning!=null)
            {
                int due=RuleEngine.FloorDue(level,initial,warning);
                var q=new Queue<State>();var seen=new HashSet<string>{initial.Key};q.Enqueue(initial);
                int? min=null;bool truncated=false;
                while(q.Count>0)
                {
                    var s=q.Dequeue();
                    if(s.Outcome==Outcome.Win){min=s.Turn-initial.Turn;break;}
                    if(s.Outcome==Outcome.Lose)continue;
                    if(Shortfall(s,warning,s.Turn<due)==0){min=s.Turn-initial.Turn;break;}
                    if(s.Turn>=due)continue;
                    foreach(var m in RuleEngine.ValidMoves(level,s.Board))
                    {
                        if(report.StatesExamined>=totalBudget){truncated=true;break;}
                        var next=RuleEngine.Advance(level,s,m);
                        report.StatesExamined++;
                        if(seen.Add(next.Key))q.Enqueue(next);
                    }
                    if(truncated)break;
                }
                if(min.HasValue&&!truncated){report.MinSafeMoves=min;report.RescueMargin=due-initial.Turn-min.Value;}
            }
            return report;
        }
    }
}
