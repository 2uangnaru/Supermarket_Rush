using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Generator V5 (ĐỀ XUẤT 16/12/2026). One exact reachable state graph per level and timing policy, with:
    // - per-edge features taken from the production RuleEngine frames (what the player collected, what the rival took,
    //   which sale wave fired and how many items really landed), never from NextSaleWave / SaleCursor alone;
    // - a history mask per node: which combinations of "a non-empty refill has landed" and "a wave fired empty" can
    //   reach it. The board key alone would merge histories, so the mask is propagated along every edge (exact);
    // - exact values (win / lose / unknown) and exact per-move mixtures of the five bot profiles (player models).
    // Nothing here is a human win rate. Incomplete graphs are reported as such and never pass a gate.
    // Expired: every timer has run out (worst case, = turn mode at the floor). NeverExpired: no timer ever runs out.
    // AnyTiming (V5.2): at every move, every combination of "expired / not yet" for the timed events already past their
    // countdown floor. A timer that expires at move t is "not yet" before t and "expired" at t, so the graph holds every
    // real expiry time of every timed event, mixed with turn events and chained events (and both policies above).
    public enum TimingPolicy { Expired, NeverExpired, AnyTiming }

    public sealed class XWave { public int Wave, Planned, Queued, Landed, CarryOut, Discarded, GoalRelevant, Space; public bool Cascade, IntoZone, FreshTargetIntoZone; }
    // V5.1: FreshTargetIntoZone is judged on the settled board after the wave and its cascade (a needed item still in an
    // announced zone whose threat is pending), not on the board the wave landed on.

    public sealed class XEdge
    {
        public Move Move; public int To;
        public int Collected, GoalGain, Stolen, NeededStolen, Risk, MatchWaves;
        public bool SwapInThreat;             // the swap touched a cell of an announced zone holding a needed item
        public XWave[] Waves;                 // sale waves fired by this move (usually 0 or 1)
        public bool EarlySale;                // a wave was brought forward by a dead board (saleRescue early)
        public double Rescue;                 // V5.1: needed items the player's frames moved out of a consequential zone (net)
        // V5.1 frame attribution: needed items (goal as before the move) leaving the announced zones in each player frame.
        public int SavedSwap, SavedMatch, SavedGravity, SavedCascade, FellIn;
        public bool Grab, Miss;               // a rival grab / an empty-handed grab (Miss frame) happened in this move
        public bool Charged;                  // the move earned a FLASH SALE charge point (RuleEngine SaleChargeCells, 22/12/2026 rule)
        public bool Relocated, RelocatedThreat; // an adaptive zone was announced away from its authored cells (and holds needed goods)
        public int SavedTotal=>SavedSwap+SavedMatch+SavedGravity+SavedCascade;
    }

    public sealed class XNode
    {
        public State S; public bool Expanded; public List<XEdge> Out=new List<XEdge>();
        public GraphValue Val=GraphValue.Unknown; public int DistWin=int.MaxValue, LongLose=-1, WinSucc, LoseSucc;
        public byte Hist;                     // bit (landed?1:0)+(emptyFired?2:0) -> reachable history combination
        public int NeededInZone, Shortfall;   // needed items inside announced zones; shortfall if every zone were emptied now
        public bool DueThreat;                // some announced rival acts right after the next move (turn floor reached)
        public double PathCount;              // winning paths from here (log scale reported)
    }

    public static class PlayerModels
    {
        // Per-move mixtures of the bot profiles (ĐỀ XUẤT proxies, to be calibrated against human playtests).
        // Order: Random, Greedy, Objective, Rescue, Lookahead.
        public static readonly double[] Beginner={0.30,0.50,0.20,0,0};
        public static readonly double[] Casual={0.10,0.30,0.35,0.25,0};
        public static readonly double[] Experienced={0,0,0.20,0.40,0.40};
        public static double[] Pure(BotProfile p){var w=new double[5];w[(int)p]=1;return w;}
    }

    public sealed class ExperienceGraph
    {
        public Level L; public TimingPolicy Policy; public bool Complete; public List<XNode> Nodes=new List<XNode>();
        public Dictionary<string,int> Index=new Dictionary<string,int>();
        public XNode Root=>Nodes[0];
        IReadOnlyList<bool> timers;

        internal static int CumulativeCharge(Level l,State s) =>
            (s.NextSaleWave==0?0:l.saleWaves[s.NextSaleWave-1].turn)+s.SaleCharge;

        public static ExperienceGraph Build(Level l,int budget=120000,TimingPolicy policy=TimingPolicy.Expired,int maxTurn=int.MaxValue,int maxCharge=int.MaxValue)
        {
            var g=new ExperienceGraph{L=l,Policy=policy};
            int events=l.rivalEvents?.Length??0;
            g.timers=policy==TimingPolicy.Expired?null:Enumerable.Repeat(false,events).ToArray();
            g.Add(RuleEngine.Start(l));
            g.Complete=true;
            for(int k=0;k<g.Nodes.Count;k++)
            {
                var n=g.Nodes[k];
                g.Annotate(n);
                if(n.S.Outcome!=Outcome.Playing){n.Expanded=true;continue;}
                if(n.S.Turn>=maxTurn||CumulativeCharge(l,n.S)>=maxCharge)continue;   // depth-limited prediction graph: frontier left unexpanded
                var warnings=RuleEngine.Warnings(l,n.S);
                bool stop=false;
                var timings=policy==TimingPolicy.AnyTiming?g.Timings(n.S):new[]{g.timers};
                foreach(var m in RuleEngine.ValidMoves(l,n.S.Board))
                {
                    var seen=timings.Length>1?new HashSet<string>():null;
                    foreach(var timing in timings)
                    {
                        var res=RuleEngine.Play(l,n.S,m,timing);
                        if(!res.Valid)throw new InvalidOperationException("ValidMoves and Play disagree.");
                        if(seen!=null&&!seen.Add(res.State.Key))continue;   // this timing changed nothing for this move
                        if(!g.Index.TryGetValue(res.State.Key,out int to))
                        {
                            if(g.Nodes.Count>=budget){g.Complete=false;stop=true;break;}
                            to=g.Add(res.State);
                        }
                        n.Out.Add(g.Edge(n,m,to,res,warnings));
                    }
                    if(stop)break;
                }
                if(stop){n.Out.Clear();break;}
                n.Expanded=true;
            }
            g.Solve();
            g.Propagate();
            return g;
        }
        int Add(State s){Nodes.Add(new XNode{S=s});Index[s.Key]=Nodes.Count-1;return Nodes.Count-1;}

        // AnyTiming: the expiry flags to try for the next move. Only timed events that are active, not done, and past their
        // countdown floor after this move can grab, so only they branch (2^p combinations, p is 0-2 in practice).
        IReadOnlyList<bool>[] Timings(State s)
        {
            var ev=L.rivalEvents??Array.Empty<RivalEvent>();var open=new List<int>();
            for(int k=0;k<ev.Length;k++)
            {
                if(!RuleEngine.IsTimed(ev[k]))continue;
                int at=s.TimedStatus==null?-1:s.TimedStatus[k];
                if(at>=0&&s.Turn+1>=RuleEngine.FloorDue(L,s,ev[k]))open.Add(k);
            }
            var list=new IReadOnlyList<bool>[1<<open.Count];
            for(int mask=0;mask<list.Length;mask++)
            {
                var f=new bool[ev.Length];
                for(int b=0;b<open.Count;b++)f[open[b]]=(mask&(1<<b))!=0;
                list[mask]=f;
            }
            return list;
        }
        // V5.2 timing facts on a graph: no win without a landed restock, no win after an empty wave.
        public bool WinWithoutRefill=>Nodes.Any(n=>n.S.Outcome==Outcome.Win&&(n.Hist&0b0101)!=0);
        public bool WinAfterEmptyWave=>Nodes.Any(n=>n.S.Outcome==Outcome.Win&&(n.Hist&0b1100)!=0);

        // Threat view of a settled state: only zones already announced (what the player can see).
        void Annotate(XNode n)
        {
            if(n.S.Outcome!=Outcome.Playing||L.rivalEvents==null)return;
            var threatened=new HashSet<int>();
            for(int k=0;k<L.rivalEvents.Length;k++)
            {
                if(RuleEngine.Activation(L,n.S,k)<0)continue;
                foreach(int i in RuleEngine.Zone(L,n.S,k))threatened.Add(i);
                if(RuleEngine.FloorDue(L,n.S,L.rivalEvents[k])<=n.S.Turn+1)n.DueThreat=true;
            }
            if(threatened.Count==0)return;
            var supply=RuleEngine.SaleSupply(L,n.S);
            foreach(var g in n.S.Remaining)
            {
                if(g.Value<=0)continue;
                int inZone=threatened.Count(i=>n.S.Board[i]==g.Key);
                int outside=n.S.Board.Where((c,i)=>c==g.Key&&!threatened.Contains(i)).Count()+(supply.TryGetValue(g.Key,out int x)?x:0);
                n.NeededInZone+=Math.Min(inZone,g.Value);
                n.Shortfall+=Math.Max(0,g.Value-outside);
            }
        }

        XEdge Edge(XNode n,Move m,int to,TurnResult res,RivalEvent[] warnings)
        {
            var s=n.S;var next=res.State;var frames=res.Frames;
            int demand=s.Remaining.Values.Sum();
            var e=new XEdge{Move=m,To=to,
                Collected=frames.Where(f=>f.Kind==FrameKind.Match&&f.Source=="player").Sum(f=>f.Cells.Length),
                GoalGain=demand-next.Remaining.Values.Sum(),Stolen=next.Stolen-s.Stolen,
                MatchWaves=frames.Count(f=>f.Kind==FrameKind.Match)};
            // Same risk measure as BotSimulation (threats advertised before the move).
            if(warnings.Length>0)
            {
                var threatened=warnings.Where(w=>RuleEngine.ThreatPending(L,next,w)).SelectMany(w=>RuleEngine.Zone(L,next,w)).ToHashSet();
                e.Risk=next.Remaining.Sum(g=>Math.Max(0,g.Value-next.Board.Where((_,i)=>!threatened.Contains(i)).Count(c=>c==g.Key)));
                var before=new HashSet<int>();
                for(int k=0;k<L.rivalEvents.Length;k++)if(RuleEngine.Activation(L,s,k)>=0)foreach(int i in RuleEngine.Zone(L,s,k))before.Add(i);
                int a=RuleEngine.Index(L,m.r1,m.c1),b=RuleEngine.Index(L,m.r2,m.c2);
                e.SwapInThreat=(before.Contains(a)&&s.Remaining.TryGetValue(s.Board[a],out int ra)&&ra>0)||(before.Contains(b)&&s.Remaining.TryGetValue(s.Board[b],out int rb)&&rb>0);
            }
            foreach(var f in frames.Where(f=>f.Kind==FrameKind.Grab))
                foreach(var c in f.Counts)e.NeededStolen+=Math.Min(c.Value,f.Remaining.TryGetValue(c.Key,out int r)?r:0);
            e.Grab=frames.Any(f=>f.Kind==FrameKind.Grab);e.Miss=frames.Any(f=>f.Kind==FrameKind.Miss);
            e.Charged=frames.Any(f=>f.Source=="player"&&f.SaleChargeCells.Length>0);
            Attribute(s,frames,e);
            // A rescue is credited only for needed items the player's own frames (swap, match, gravity, cascade) moved out of
            // an announced zone whose loss would matter (shortfall), at any move of the countdown. The rival not having acted
            // yet, or a goal finished elsewhere, is not a rescue.
            if(n.NeededInZone>0&&n.Shortfall>0)e.Rescue=Math.Min(n.NeededInZone,Math.Max(0,e.SavedTotal-e.FellIn));
            if(L.rivalEvents!=null)for(int k=0;k<L.rivalEvents.Length;k++)
            {
                var ev=L.rivalEvents[k];
                bool replacement=next.RetargetTurn(k)>=0&&next.RetargetTurn(k)!=s.RetargetTurn(k);
                bool newAdaptive=RuleEngine.IsAdaptive(ev)&&RuleEngine.Activation(L,s,k)<0;
                if((!replacement&&!newAdaptive)||RuleEngine.Activation(L,next,k)<0||next.Outcome!=Outcome.Playing)continue;
                var z=RuleEngine.Zone(L,next,k);
                if(!replacement&&z.SequenceEqual(ev.zone.Select(p=>RuleEngine.Index(L,p.row,p.column)).OrderBy(x=>x)))continue;
                e.Relocated=true;
                if(z.Any(i=>next.Remaining.TryGetValue(next.Board[i],out int need)&&need>0))e.RelocatedThreat=true;
            }
            var waves=new List<XWave>();int cursor=s.NextSaleWave;
            var carry=s.SaleCarry==null?0:s.SaleCarry.Sum(x=>x.Length);
            for(int i=0;i<frames.Count;i++)
            {
                var f=frames[i];if(f.Kind!=FrameKind.Sale)continue;
                if(f.Source==SaleRule.Early)e.EarlySale=true;
                var w=new XWave{Wave=cursor};
                w.Planned=L.saleWaves[cursor].drops.Sum(d=>d.items.Length);
                w.Queued=carry+w.Planned;w.Landed=f.Cells.Length;
                foreach(var d in L.saleWaves[cursor].drops){int col=d.column-1;for(int row=0;row<L.rows&&f.Board[row*L.columns+col]=='.';row++)w.Space++;w.Space+=f.Cells.Count(x=>x%L.columns==col);}
                foreach(var c in f.Counts)w.GoalRelevant+=Math.Min(c.Value,f.Remaining.TryGetValue(c.Key,out int r)?r:0);
                w.Cascade=i+1<frames.Count&&frames[i+1].Kind==FrameKind.Match&&frames[i+1].Source==SaleRule.Scheduled;
                // Zones announced on the settled board after the wave (the board the player sees next).
                if(L.rivalEvents!=null)for(int k=0;k<L.rivalEvents.Length;k++)
                {
                    if(RuleEngine.Activation(L,next,k)<0)continue;
                    var z=RuleEngine.Zone(L,next,k);char t=L.rivalEvents[k].target[0];
                    if(f.Cells.Any(z.Contains))w.IntoZone=true;
                    if(RuleEngine.ThreatPending(L,next,L.rivalEvents[k])&&f.Cells.Any(x=>z.Contains(x)&&next.Remaining.TryGetValue(next.Board[x],out int need)&&need>0))w.FreshTargetIntoZone=true;
                }
                cursor++;
                bool last=cursor>=L.saleWaves.Length||frames.Skip(i+1).All(x=>x.Kind!=FrameKind.Sale);
                w.CarryOut=last&&next.SaleCarry!=null?next.SaleCarry.Sum(x=>x.Length):0;
                w.Discarded=Math.Max(0,w.Queued-w.Landed-w.CarryOut);
                carry=w.CarryOut;
                waves.Add(w);
            }
            e.Waves=waves.Count==0?Array.Empty<XWave>():waves.ToArray();
            return e;
        }


        // Needed items (goal before the move) inside the zones announced before the move, followed through the player's
        // frames until the rival or a sale acts: each drop is credited to the frame that caused it.
        void Attribute(State s,IReadOnlyList<Frame> frames,XEdge e)
        {
            if(L.rivalEvents==null)return;
            var zone=new HashSet<int>();
            for(int k=0;k<L.rivalEvents.Length;k++)if(RuleEngine.Activation(L,s,k)>=0)foreach(int i in RuleEngine.Zone(L,s,k))zone.Add(i);
            if(zone.Count==0)return;
            int Count(string b){int c=0;foreach(var g in s.Remaining){if(g.Value<=0)continue;int x=0;foreach(int i in zone)if(b[i]==g.Key)x++;c+=Math.Min(x,g.Value);}return c;}
            int prev=Count(s.Board),matches=0;
            foreach(var f in frames)
            {
                if(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss||f.Kind==FrameKind.Sale||f.Source!="player")break;
                int cur=Count(f.Board),d=prev-cur;prev=cur;
                if(f.Kind==FrameKind.Match)matches++;
                if(d<0){e.FellIn-=d;continue;}
                if(d==0)continue;
                if(f.Kind==FrameKind.Swap)e.SavedSwap+=d;
                else if(f.Kind==FrameKind.Match){if(matches==1)e.SavedMatch+=d;else e.SavedCascade+=d;}
                else if(f.Kind==FrameKind.Gravity){if(matches>=2)e.SavedCascade+=d;else e.SavedGravity+=d;}
            }
        }

        // Children always have a larger turn than their parent, so insertion order is topological.
        void Solve()
        {
            for(int k=Nodes.Count-1;k>=0;k--)
            {
                var n=Nodes[k];
                if(n.S.Outcome==Outcome.Win){n.Val=GraphValue.Win;n.DistWin=0;n.PathCount=1;continue;}
                if(n.S.Outcome==Outcome.Lose){n.Val=GraphValue.Lose;n.LongLose=0;continue;}
                if(!n.Expanded){n.Val=GraphValue.Unknown;continue;}
                bool unknown=false;int longLose=-1;
                foreach(var e in n.Out)
                {
                    var c=Nodes[e.To];
                    if(c.Val==GraphValue.Win){n.WinSucc++;n.DistWin=Math.Min(n.DistWin,c.DistWin+1);n.PathCount+=c.PathCount;}
                    else if(c.Val==GraphValue.Lose){n.LoseSucc++;longLose=Math.Max(longLose,c.LongLose+1);}
                    else unknown=true;
                }
                n.Val=n.WinSucc>0?GraphValue.Win:unknown?GraphValue.Unknown:GraphValue.Lose;
                if(n.Val==GraphValue.Lose)n.LongLose=longLose;
            }
        }
        void Propagate()
        {
            Root.Hist=1;
            foreach(var n in Nodes)
            {
                if(n.Hist==0)continue;
                foreach(var e in n.Out)
                {
                    bool landed=e.Waves.Any(w=>w.Landed>0),empty=e.Waves.Any(w=>w.Landed==0);
                    byte h=0;
                    for(int c=0;c<4;c++)if((n.Hist&(1<<c))!=0)h|=(byte)(1<<((c|(landed?1:0)|(empty?2:0))));
                    Nodes[e.To].Hist|=h;
                }
            }
        }

        // Bot scores, identical to BotSimulation (checked by GeneratorV5Checks).
        long ObjectiveScore(XEdge e)=>e.GoalGain*100L+e.Collected;
        long RescueScore(XEdge e)
        {
            var c=Nodes[e.To].S;
            if(c.Outcome==Outcome.Win)return 1000000000L;
            if(c.Outcome==Outcome.Lose)return -1000000000L;
            return -e.Risk*100000L-e.Stolen*10000L+ObjectiveScore(e);
        }
        long Score(XEdge e,BotProfile p)
        {
            switch(p)
            {
                case BotProfile.Random:return 0;
                case BotProfile.Greedy:return e.Collected;
                case BotProfile.Objective:return ObjectiveScore(e);
                case BotProfile.Rescue:return RescueScore(e);
                default:
                    var c=Nodes[e.To];
                    if(c.S.Outcome==Outcome.Win)return 2000000000L;
                    if(c.S.Outcome==Outcome.Lose)return -2000000000L;
                    long future=c.Out.Count>0?c.Out.Max(RescueScore):-1000000000L;
                    return RescueScore(e)+future;
            }
        }
        // Per-move probability of each edge under a mixture of bot profiles (ties split uniformly, as BotSimulation).
        public double[] MovePolicy(XNode n,double[] mix)
        {
            var p=new double[n.Out.Count];
            if(n.Out.Count==0)return p;
            for(int b=0;b<5;b++)
            {
                if(mix[b]<=0)continue;
                long best=long.MinValue;var sel=new List<int>();
                for(int i=0;i<n.Out.Count;i++)
                {
                    long s=Score(n.Out[i],(BotProfile)b);
                    if(s<best)continue;if(s>best){best=s;sel.Clear();}sel.Add(i);
                }
                foreach(int i in sel)p[i]+=mix[b]/sel.Count;
            }
            return p;
        }
        public double[][] Policies(double[] mix)=>Nodes.Select(n=>n.Expanded&&n.S.Outcome==Outcome.Playing?MovePolicy(n,mix):Array.Empty<double>()).ToArray();

        // Exact win probability per node under the mixture (unknown leaves count as not won; Unknown mass reported).
        public double[] WinProb(double[][] pol,out double unknownAtRoot)
        {
            var w=new double[Nodes.Count];var u=new double[Nodes.Count];
            for(int k=Nodes.Count-1;k>=0;k--)
            {
                var n=Nodes[k];
                if(n.S.Outcome==Outcome.Win){w[k]=1;continue;}
                if(n.S.Outcome==Outcome.Lose)continue;
                if(!n.Expanded){u[k]=1;continue;}
                for(int i=0;i<n.Out.Count;i++){w[k]+=pol[k][i]*w[n.Out[i].To];u[k]+=pol[k][i]*u[n.Out[i].To];}
            }
            unknownAtRoot=u[0];return w;
        }
        // Probability of visiting each node.
        public double[] Occupancy(double[][] pol)
        {
            var o=new double[Nodes.Count];o[0]=1;
            for(int k=0;k<Nodes.Count;k++)
            {
                if(o[k]==0)continue;var n=Nodes[k];
                for(int i=0;i<n.Out.Count;i++)o[n.Out[i].To]+=o[k]*pol[k][i];
            }
            return o;
        }
        // P(the path meets an edge with mark(edge) somewhere and then wins), P(the path meets such an edge).
        public (double meetAndWin,double meet) EdgeEvent(double[][] pol,double[] win,Func<XNode,XEdge,bool> mark)
        {
            var a=new double[Nodes.Count];var b=new double[Nodes.Count];
            for(int k=Nodes.Count-1;k>=0;k--)
            {
                var n=Nodes[k];
                for(int i=0;i<n.Out.Count;i++)
                {
                    var e=n.Out[i];double p=pol[k][i];if(p==0)continue;
                    if(mark(n,e)){a[k]+=p*win[e.To];b[k]+=p;}
                    else{a[k]+=p*a[e.To];b[k]+=p*b[e.To];}
                }
            }
            return (a[0],b[0]);
        }
        // Same for visiting a node with mark(node) (including the root).
        public (double meetAndWin,double meet) NodeEvent(double[][] pol,double[] win,Func<XNode,bool> mark)
        {
            var a=new double[Nodes.Count];var b=new double[Nodes.Count];
            for(int k=Nodes.Count-1;k>=0;k--)
            {
                var n=Nodes[k];
                if(mark(n)){a[k]=win[k];b[k]=1;continue;}
                for(int i=0;i<n.Out.Count;i++){double p=pol[k].Length>i?pol[k][i]:0;a[k]+=p*a[n.Out[i].To];b[k]+=p*b[n.Out[i].To];}
            }
            return (a[0],b[0]);
        }
    }
}
