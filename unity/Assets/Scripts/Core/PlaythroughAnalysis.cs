using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Whole play-through quality, not just the first move. Exact game graph from the start state under one timing model:
    //   slow (worst case): every timer has run out. Immediate (true) expiries fire on the idle board before the next move;
    //                      moves use null flags (turn mode with countdown = floor). Same graph as the Solver for hybrid/turn.
    //   onTime:            the player always beats the clock (flags false, no idle expiry).
    // Metrics are structural (no speed model): what a player who understands the rules faces at each decision.
    //   Forgiveness  = winning moves / legal moves at a winnable decision, averaged along a "no-blunder walk"
    //                  (uniform among winning moves). Low = narrow, puzzle-like; high = relaxed.
    //   Hidden trap  = a losing move that collects the most goal items available right now (it looks best but loses).
    //   GreedyWin    = exact win chance of always taking a most-collecting move (ties uniform): does greed solve it?
    //   RandomWin    = exact win chance of uniform random legal moves.
    //   Recovery     = error correction: among non-optimal moves (not on a shortest win), the share that is still
    //                  winnable. High = a mistake costs tempo, not the game; low = every deviation is fatal.
    public sealed class PlaythroughDepth { public int Turn,States; public double Forgiveness,MinForgiveness=1,TrapRate,Recovery; public int RecoveryStates; }
    public sealed class PlaythroughReport
    {
        public string Mode; public bool Complete=true; public int States,Decisions;
        public bool StartWinnable;
        public double Forgiveness,TrapRate,Recovery=double.NaN,GreedyWin,RandomWin;
        public int TrapsOnSolution,CriticalTurn=-1; public double CriticalForgiveness=1;
        public readonly List<PlaythroughDepth> Depths=new List<PlaythroughDepth>();
    }
    public static class PlaythroughAnalysis
    {
        private sealed class Node
        {
            public State S; public Node Forced; public List<Node> Kids; public int[] Progress;
            public bool Win; public int Dist=int.MaxValue; public double Greedy=-1,Random=-1;
        }

        public static PlaythroughReport Analyze(Level l,bool slow=true,int budget=200000)
        {
            var rep=new PlaythroughReport{Mode=slow?"slow":"onTime"};
            int ev=l.rivalEvents?.Length??0;bool[] flags=slow?null:new bool[ev];
            var memo=new Dictionary<string,Node>();var order=new List<Node>();bool over=false;
            int Sum(State s)=>s.Remaining.Values.Sum();
            Node Build(State s)
            {
                if(memo.TryGetValue(s.Key,out var hit))return hit;
                var n=new Node{S=s};memo[s.Key]=n;
                if(memo.Count>budget){over=true;return n;}
                if(s.Outcome!=Outcome.Playing){n.Win=s.Outcome==Outcome.Win;order.Add(n);return n;}
                if(slow)for(int k=0;k<ev;k++)if(RuleEngine.CanExpire(l,s,k))
                {
                    n.Forced=Build(RuleEngine.Expire(l,s,k).State);n.Win=n.Forced.Win;order.Add(n);return n;
                }
                var moves=RuleEngine.ValidMoves(l,s.Board);n.Kids=new List<Node>(moves.Count);n.Progress=new int[moves.Count];
                for(int i=0;i<moves.Count&&!over;i++)
                {
                    var r=RuleEngine.Play(l,s,moves[i],flags);if(!r.Valid)continue;
                    n.Progress[n.Kids.Count]=Sum(s)-Sum(r.State);n.Kids.Add(Build(r.State));
                }
                n.Win=n.Kids.Any(k=>k.Win);order.Add(n);return n;
            }
            var root=Build(RuleEngine.Start(l));
            rep.States=memo.Count;rep.Complete=!over;rep.StartWinnable=root.Win;
            if(over)return rep;

            // Exact policy values and shortest win, children before parents (order is a post-order).
            foreach(var n in order)
            {
                if(n.S.Outcome!=Outcome.Playing){n.Greedy=n.Random=n.Win?1:0;n.Dist=n.Win?0:int.MaxValue;continue;}
                if(n.Forced!=null){n.Greedy=n.Forced.Greedy;n.Random=n.Forced.Random;n.Dist=n.Forced.Dist;continue;}
                if(n.Kids.Count==0){n.Greedy=n.Random=0;continue;}
                n.Random=n.Kids.Average(k=>k.Random);
                int best=n.Progress.Take(n.Kids.Count).Max();
                var g=Enumerable.Range(0,n.Kids.Count).Where(i=>n.Progress[i]==best).ToList();
                n.Greedy=g.Average(i=>n.Kids[i].Greedy);
                int dmin=n.Kids.Min(k=>k.Dist);if(dmin!=int.MaxValue)n.Dist=dmin+1;
            }
            rep.GreedyWin=root.Greedy;rep.RandomWin=root.Random;

            // No-blunder walk: visit mass flows parent -> winning children (uniform), forced expiries pass it on.
            var mass=new Dictionary<Node,double>{[root]=1};
            var depths=new SortedDictionary<int,PlaythroughDepth>();var dmass=new Dictionary<int,double>();var rmass=new Dictionary<int,double>();
            double wsum=0,wf=0,wt=0,rsum=0,wr=0;
            for(int idx=order.Count-1;idx>=0;idx--)
            {
                var n=order[idx];if(!mass.TryGetValue(n,out double p)||p<=0||!n.Win||n.S.Outcome!=Outcome.Playing)continue;
                if(n.Forced!=null){Add(n.Forced,p);continue;}
                var win=n.Kids.Where(k=>k.Win).ToList();
                double forg=(double)win.Count/n.Kids.Count;bool trap=HasTrap(n);
                var off=n.Kids.Where(k=>k.Dist!=n.Dist-1).ToList();
                rep.Decisions++;wsum+=p;wf+=p*forg;wt+=p*(trap?1:0);
                if(!depths.TryGetValue(n.S.Turn,out var d)){depths[n.S.Turn]=d=new PlaythroughDepth{Turn=n.S.Turn};dmass[d.Turn]=0;rmass[d.Turn]=0;}
                d.States++;dmass[d.Turn]+=p;d.Forgiveness+=p*forg;d.TrapRate+=p*(trap?1:0);d.MinForgiveness=Math.Min(d.MinForgiveness,forg);
                if(off.Count>0)
                {
                    double rec=(double)off.Count(k=>k.Win)/off.Count;
                    rsum+=p;wr+=p*rec;rmass[d.Turn]+=p;d.Recovery+=p*rec;d.RecoveryStates++;
                }
                foreach(var k in win)Add(k,p/win.Count);
            }
            void Add(Node k,double p){mass.TryGetValue(k,out double q);mass[k]=q+p;}
            if(wsum>0){rep.Forgiveness=wf/wsum;rep.TrapRate=wt/wsum;}
            if(rsum>0)rep.Recovery=wr/rsum;
            foreach(var d in depths.Values)
            {
                d.Forgiveness/=dmass[d.Turn];d.TrapRate/=dmass[d.Turn];d.Recovery=rmass[d.Turn]>0?d.Recovery/rmass[d.Turn]:double.NaN;
                rep.Depths.Add(d);
                if(d.Forgiveness<rep.CriticalForgiveness){rep.CriticalForgiveness=d.Forgiveness;rep.CriticalTurn=d.Turn;}
            }

            // Hidden traps met on the authored solution line (with the same timing model).
            var s=root;
            foreach(var m in l.expectedSolution??new Move[0])
            {
                while(s.Forced!=null)s=s.Forced;
                if(s.S.Outcome!=Outcome.Playing||s.Kids==null)break;
                if(HasTrap(s))rep.TrapsOnSolution++;
                var r=RuleEngine.Play(l,s.S,m,flags);if(!r.Valid||!memo.TryGetValue(r.State.Key,out var next))break;
                s=next;
            }
            return rep;
        }

        private static bool HasTrap(Node n)
        {
            if(n.Kids==null||n.Kids.Count==0)return false;
            int best=n.Progress.Take(n.Kids.Count).Max();if(best<=0)return false;
            for(int i=0;i<n.Kids.Count;i++)if(n.Progress[i]==best&&!n.Kids[i].Win)return true;
            return false;
        }
    }
}
