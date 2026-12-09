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
            int TargetInZone(State s,RivalEvent e)
                =>e.zone.Count(p=>s.Board[RuleEngine.Index(level,p.row,p.column)]==e.target[0]);
            if(warning!=null)
            {
                char target=warning.target[0];
                int demand=initial.Remaining.TryGetValue(target,out int n)?n:0;
                report.ZoneTargetCount=TargetInZone(initial,warning);
                report.ExpectedSteal=Math.Min(warning.capacity,report.ZoneTargetCount.Value);
                report.StockSurplus=initial.Board.Count(c=>c==target)-demand;
                report.Threat=report.ExpectedSteal-report.StockSurplus;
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
                var next=RuleEngine.Play(level,initial,move).State;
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
                int due=warning.triggerTurn+warning.countdown;
                var q=new Queue<State>();var seen=new HashSet<string>{initial.Key};q.Enqueue(initial);
                int? min=null;bool truncated=false;
                while(q.Count>0)
                {
                    var s=q.Dequeue();
                    if(s.Outcome==Outcome.Win){min=s.Turn-initial.Turn;break;}
                    if(s.Outcome==Outcome.Lose)continue;
                    char t=warning.target[0];
                    int need=s.Remaining.TryGetValue(t,out int n)?n:0;
                    int count=s.Board.Count(c=>c==t);
                    int exposure=s.Turn<due?Math.Min(warning.capacity,TargetInZone(s,warning)):0;
                    if(count-exposure>=need){min=s.Turn-initial.Turn;break;}
                    if(s.Turn>=due)continue;
                    foreach(var m in RuleEngine.ValidMoves(level,s.Board))
                    {
                        if(report.StatesExamined>=totalBudget){truncated=true;break;}
                        var next=RuleEngine.Play(level,s,m).State;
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
