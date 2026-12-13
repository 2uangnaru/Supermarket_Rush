using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Core
{
    // One rival event inside a level, judged on the exact worst-case game graph (every timer already expired, idle
    // expiries forced: the solver's model). "Solution" fields follow the level's expectedSolution.
    public sealed class RivalEventReport
    {
        public int Index; public string Timing, Target; public int Capacity, Countdown, After, Rest; public float Timer;
        public bool ActivatesOnSolution; public int ActivationTurn=-1, ResolveTurn=-1, StolenOnSolution, ExposureAtActivation, ThreatAtActivation;
        public int RestOnSolution=-1;          // moves between the previous event resolving and this one activating
        public Rescue RescueOnSolution;        // how its focus groceries left its zone on the solution line
        // Over every winnable state where this event resolves (grab or miss), worst-case timing:
        public int ResolveEdges;               // resolution transitions out of winnable states
        public int FatalGrabs;                 // ... where the grab turns a winnable state into a lost one (a real threat)
        public int RecoverableGrabs;           // ... where items are taken and the level is still winnable
        public int CleanSaves;                 // ... where nothing is taken (rescued in time) and the level is still winnable
        public int GoalSaves;                  // ... where no grocery still needed for a goal is taken and the level is still winnable
        public bool Matters=>FatalGrabs>0||RecoverableGrabs>0;   // the grab can cost something on some line
        public bool Rescuable=>GoalSaves>0;
        public bool RealThreat=>FatalGrabs>0;
        public string Signature=>Target+"|"+RescueOnSolution+"|"+Capacity;
    }
    public sealed class RivalSequenceReport
    {
        public bool Complete=true; public int States; public bool StartWinnable; public int MinMoves=-1;
        public int MaxActiveTimers, MaxActiveThreats;   // simultaneous timed events / announced threats in any reachable state
        public bool Sequential=>MaxActiveTimers<=1;
        public RivalEventReport[] Events=Array.Empty<RivalEventReport>();
        public Dictionary<string,int> StockMargin=new Dictionary<string,int>(); // stock - goal - max possible zone exposure
        public int RepeatedSituations;  // later events with the same focus, rescue and zone size as an earlier one
        public int DistinctCountdowns, DistinctTimers, DistinctCapacities;
    }

    public static class RivalSequenceAnalysis
    {
        private sealed class Node { public State S; public bool Win; public int Dist=int.MaxValue; public bool Expanded; }

        public static RivalSequenceReport Analyze(Level l,int budget=200000)
        {
            var events=l.rivalEvents??Array.Empty<RivalEvent>();int n=events.Length;
            var rep=new RivalSequenceReport();
            rep.Events=events.Select((e,k)=>new RivalEventReport{Index=k,Timing=RuleEngine.Timing(e),Target=e.target,Capacity=e.zone.Length,
                Countdown=e.countdown,After=e.after,Rest=e.rest,Timer=e.timerSeconds}).ToArray();
            foreach(var g in l.goals)
            {
                int stock=string.Concat(l.board).Count(c=>c==g.item[0]);
                rep.StockMargin[g.item]=stock-g.count-Math.Min(stock,events.Sum(e=>e.zone.Length));
            }
            rep.DistinctCountdowns=events.Select(e=>e.countdown).Distinct().Count();
            rep.DistinctTimers=events.Where(RuleEngine.IsTimed).Select(e=>e.timerSeconds).Distinct().Count();
            rep.DistinctCapacities=events.Select(e=>e.zone.Length).Distinct().Count();

            // Worst-case graph (post-order), same transitions as PlaythroughAnalysis slow mode.
            var memo=new Dictionary<string,Node>();var order=new List<Node>();var kids=new Dictionary<Node,List<(Move M,Node N)>>();
            bool over=false;
            Node Build(State s)
            {
                if(memo.TryGetValue(s.Key,out var hit))return hit;
                var node=new Node{S=s};memo[s.Key]=node;
                if(memo.Count>budget){over=true;return node;}
                var list=new List<(Move,Node)>();kids[node]=list;
                if(s.Outcome==Outcome.Playing)
                {
                    int timers=0,threats=RuleEngine.Warnings(l,s).Length;
                    for(int k=0;k<n;k++)if(RuleEngine.IsTimed(events[k])&&s.Timed[k]>=0)timers++;
                    rep.MaxActiveTimers=Math.Max(rep.MaxActiveTimers,timers);rep.MaxActiveThreats=Math.Max(rep.MaxActiveThreats,threats);
                    int ex=-1;for(int k=0;k<n&&ex<0;k++)if(RuleEngine.CanExpire(l,s,k))ex=k;
                    if(ex>=0)list.Add((null,Build(RuleEngine.ExpireState(l,s,ex))));
                    else foreach(var m in RuleEngine.ValidMoves(l,s.Board)){if(over)break;list.Add((m,Build(RuleEngine.Advance(l,s,m))));}
                }
                node.Expanded=!over;
                if(s.Outcome!=Outcome.Playing)node.Win=s.Outcome==Outcome.Win;
                else node.Win=list.Any(x=>x.Item2.Win);
                if(s.Outcome==Outcome.Win)node.Dist=0;
                else foreach(var x in list)if(x.Item2.Dist!=int.MaxValue)node.Dist=Math.Min(node.Dist,x.Item2.Dist+(x.Item1==null?0:1));
                order.Add(node);return node;
            }
            var root=Build(RuleEngine.Start(l));
            rep.States=memo.Count;rep.Complete=!over;if(over)return rep;
            rep.StartWinnable=root.Win;rep.MinMoves=root.Dist==int.MaxValue?-1:root.Dist;

            // Resolution edges out of winnable states: classify each event's grab (fatal / recoverable / clean save).
            foreach(var node in order)
            {
                if(!node.Win||node.S.Outcome!=Outcome.Playing)continue;
                foreach(var (m,child) in kids[node])
                {
                    var resolved=Resolved(l,node.S,child.S);if(resolved.Count==0)continue;
                    var per=ActionsPerEvent(l,node.S,m,resolved);
                    foreach(int k in resolved)
                    {
                        var r=rep.Events[k];r.ResolveEdges++;
                        if(!per.TryGetValue(k,out var frame))continue;
                        if(frame.Cells.Length>0){if(child.Win)r.RecoverableGrabs++;else r.FatalGrabs++;}
                        else if(child.Win)r.CleanSaves++;
                        if(child.Win&&!frame.Counts.Keys.Any(item=>frame.Remaining.TryGetValue(item,out int need)&&need>0))r.GoalSaves++;
                    }
                }
            }

            // Solution line: activation, exposure/threat at activation, rest, rescue kind, items lost.
            var s0=RuleEngine.Start(l);var cur=s0;
            void Activations(State before,State after)
            {
                for(int k=0;k<n;k++)
                {
                    var r=rep.Events[k];if(r.ActivationTurn>=0)continue;
                    if(before!=null&&RuleEngine.Activation(l,before,k)>=0)continue;
                    if(RuleEngine.Activation(l,after,k)<0||after.Outcome!=Outcome.Playing)continue;
                    var e=events[k];r.ActivatesOnSolution=true;r.ActivationTurn=after.Turn;
                    var zone=new HashSet<int>(RuleEngine.Zone(l,after,k));
                    r.ExposureAtActivation=zone.Count(i=>after.Board[i]!='.');
                    r.ThreatAtActivation=after.Remaining.Sum(g=>Math.Max(0,g.Value-
                        after.Board.Where((_,i)=>!zone.Contains(i)).Count(c=>c==g.Key)));
                    int prev=e.after>0?e.after-1:k-1;
                    if(prev>=0&&rep.Events[prev].ResolveTurn>=0)r.RestOnSolution=after.Turn-rep.Events[prev].ResolveTurn;
                }
            }
            Activations(null,cur);
            void Step(Move m)
            {
                var active=Enumerable.Range(0,n).Where(k=>RuleEngine.Activation(l,cur,k)>=0).ToList();
                var tr=m==null?null:RuleEngine.Play(l,cur,m);
                State next;int ex=-1;
                if(m==null){for(int k=0;k<n&&ex<0;k++)if(RuleEngine.CanExpire(l,cur,k))ex=k;next=RuleEngine.ExpireState(l,cur,ex);}
                else next=tr.State;
                if(tr!=null)foreach(int k in active)
                {
                    var e=events[k];var zone=new HashSet<int>(RuleEngine.Zone(l,cur,k));
                    var t=IdentityTracker.Track(l,cur.Board,tr,zone);
                    foreach(var it in t.Items)
                    {
                        if(it.Kind!=e.target[0]||!zone.Contains(it.Start))continue;
                        if(it.CollectedBy=="player"&&it.PlayerPhase)rep.Events[k].RescueOnSolution|=Rescue.Direct;
                        else if(it.CollectedBy==null&&it.GrabbedFrame<0&&it.FirstExit!=null&&!zone.Contains(it.PlayerEndPos))
                        {
                            if(it.FirstExit=="swap")rep.Events[k].RescueOnSolution|=Rescue.Swap;
                            else if(it.FirstExit=="gravity1")rep.Events[k].RescueOnSolution|=Rescue.Gravity;
                            else if(it.FirstExit.StartsWith("gravity",StringComparison.Ordinal))rep.Events[k].RescueOnSolution|=Rescue.Cascade;
                        }
                    }
                }
                var resolved=Resolved(l,cur,next);
                if(resolved.Count>0)
                {
                    var per=ActionsPerEvent(l,cur,m,resolved);
                    foreach(int k in resolved)
                    {
                        rep.Events[k].ResolveTurn=next.Turn;
                        if(per.TryGetValue(k,out var frame))rep.Events[k].StolenOnSolution+=frame.Cells.Length;
                    }
                }
                Activations(cur,next);cur=next;
            }
            foreach(var m in l.expectedSolution??Array.Empty<Move>())
            {
                while(cur.Outcome==Outcome.Playing&&Enumerable.Range(0,n).Any(k=>RuleEngine.CanExpire(l,cur,k)))Step(null);
                if(cur.Outcome!=Outcome.Playing)break;
                if(!RuleEngine.Play(l,cur,m).Valid)break;
                Step(m);
            }
            for(int k=1;k<n;k++)
                for(int j=0;j<k;j++)
                    if(rep.Events[k].Target==rep.Events[j].Target&&rep.Events[k].RescueOnSolution==rep.Events[j].RescueOnSolution&&
                       rep.Events[k].Capacity==rep.Events[j].Capacity){rep.RepeatedSituations++;break;}
            return rep;
        }

        // Events that resolved (grab or miss) between two consecutive states.
        public static List<int> Resolved(Level l,State before,State after)
        {
            var list=new List<int>();var events=l.rivalEvents??Array.Empty<RivalEvent>();
            for(int k=0;k<events.Length;k++)
            {
                int a=RuleEngine.Activation(l,before,k),b=RuleEngine.Activation(l,after,k);
                if(a>=0&&b==RivalStatus.Done&&after.Outcome!=Outcome.Win)list.Add(k);
                else if(a>=0&&b==RivalStatus.Done&&after.Outcome==Outcome.Win&&after.Stolen>before.Stolen)list.Add(k);
            }
            return list;
        }
        // Items taken by each resolving event: grab/miss frames come in event order (RuleEngine.Advance).
        private static Dictionary<int,Frame> ActionsPerEvent(Level l,State s,Move m,List<int> resolved)
        {
            var per=new Dictionary<int,Frame>();
            TurnResult tr=null;
            if(m!=null)tr=RuleEngine.Play(l,s,m);
            else for(int k=0;k<(l.rivalEvents?.Length??0);k++)if(RuleEngine.CanExpire(l,s,k)){tr=RuleEngine.Expire(l,s,k);break;}
            if(tr==null)return per;
            var acts=tr.Frames.Where(f=>f.Source=="rival"&&(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)).ToList();
            for(int i=0;i<acts.Count&&i<resolved.Count;i++)per[resolved[i]]=acts[i];
            return per;
        }
    }
}
