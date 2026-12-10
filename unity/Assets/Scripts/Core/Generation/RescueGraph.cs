using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Exact turn-mode state graph with rescue labels, used by the level generator's evaluator. Ported from the R&D
    // sandbox (harness/lab/Lab.cs); uses the production RuleEngine, no Unity dependency.
    public enum GraphValue : byte { Unknown, Win, Lose }

    // How announced target items left the red zone during the player phase (item identity is tracked).
    [Flags] public enum Rescue : int { None=0, Direct=1, Swap=2, Gravity=4, Cascade=8 }

    public sealed class RescueEdge
    {
        public Move Move; public int To;
        public Rescue Flags;
        public int ZoneCollected, SwapOut, GravityOut, CascadeOut, ReEnter, PlayerWaves;
        public bool HeuristicGravityCue;   // TutorialGuide-style cue (zone count decrease without collecting the target)
    }

    public sealed class RescueNode
    {
        public State S; public int Depth; public bool Expanded;
        public List<RescueEdge> Out=new List<RescueEdge>();
        public GraphValue Val=GraphValue.Unknown;
        public int DistWin=int.MaxValue, LongWin=-1, WinSucc, LoseSucc, UnkSucc;
    }

    public sealed class RescueGraph
    {
        public Level L; public List<RescueNode> Nodes=new List<RescueNode>(); public Dictionary<string,int> Index=new Dictionary<string,int>();
        public bool Complete; public RivalEvent Ev; public int Due=-1;
        public RescueNode Root=>Nodes[0];

        public static RescueGraph Build(Level l,int budget=200000,bool label=true)
        {
            var g=new RescueGraph{L=l};
            g.Ev=(l.rivalEvents??Array.Empty<RivalEvent>()).FirstOrDefault();
            if(g.Ev!=null)g.Due=g.Ev.triggerTurn+g.Ev.countdown;
            g.Add(RuleEngine.Start(l),0);
            g.Complete=true;
            for(int k=0;k<g.Nodes.Count;k++)
            {
                var n=g.Nodes[k];
                if(n.S.Outcome!=Outcome.Playing){n.Expanded=true;continue;}
                bool stop=false;
                foreach(var m in RuleEngine.ValidMoves(l,n.S.Board))
                {
                    var nx=RuleEngine.Advance(l,n.S,m);
                    if(!g.Index.TryGetValue(nx.Key,out int to))
                    {
                        if(g.Nodes.Count>=budget){g.Complete=false;stop=true;break;}
                        to=g.Add(nx,n.Depth+1);
                    }
                    n.Out.Add(new RescueEdge{Move=m,To=to});
                }
                if(stop){n.Out.Clear();break;}
                n.Expanded=true;
            }
            g.Solve();
            if(label&&g.Ev!=null)g.LabelEdges();
            return g;
        }
        int Add(State s,int depth){Nodes.Add(new RescueNode{S=s,Depth=depth});Index[s.Key]=Nodes.Count-1;return Nodes.Count-1;}

        void Solve()
        {
            for(int k=Nodes.Count-1;k>=0;k--)
            {
                var n=Nodes[k];
                if(n.S.Outcome==Outcome.Win){n.Val=GraphValue.Win;n.DistWin=0;n.LongWin=0;continue;}
                if(n.S.Outcome==Outcome.Lose){n.Val=GraphValue.Lose;continue;}
                if(!n.Expanded){n.Val=GraphValue.Unknown;continue;}
                foreach(var e in n.Out)
                {
                    var c=Nodes[e.To];
                    if(c.Val==GraphValue.Win){n.WinSucc++;n.DistWin=Math.Min(n.DistWin,c.DistWin+1);n.LongWin=Math.Max(n.LongWin,c.LongWin+1);}
                    else if(c.Val==GraphValue.Lose)n.LoseSucc++;else n.UnkSucc++;
                }
                n.Val=n.WinSucc>0?GraphValue.Win:n.UnkSucc>0?GraphValue.Unknown:GraphValue.Lose;
            }
        }

        public int InZone(string board)
        {
            if(Ev==null)return 0;char t=Ev.target[0];
            return Ev.zone.Count(p=>board[RuleEngine.Index(L,p.row,p.column)]==t);
        }
        public HashSet<int> ZoneSet()=>new HashSet<int>(Ev.zone.Select(p=>RuleEngine.Index(L,p.row,p.column)));

        // Projected deficit if the announced grab happened on the current board.
        public int Deficit(State s)
        {
            if(Ev==null)return 0;char t=Ev.target[0];
            int need=s.Remaining.TryGetValue(t,out int n)?n:0;
            int stock=s.Board.Count(c=>c==t);
            int exp=s.Turn<Due?Math.Min(Ev.capacity,InZone(s.Board)):0;
            return Math.Max(0,need-(stock-exp));
        }

        void LabelEdges()
        {
            var zone=ZoneSet();char t=Ev.target[0];
            foreach(var n in Nodes)
            {
                if(!n.Expanded||n.S.Turn>=Due)continue;
                foreach(var e in n.Out)LabelEdge(n.S,e,zone,t);
            }
        }
        void LabelEdge(State s,RescueEdge e,HashSet<int> zone,char t)
        {
            var tr=RuleEngine.Play(L,s,e.Move);
            var res=IdentityTracker.Track(L,s.Board,tr,zone);
            e.PlayerWaves=tr.Frames.Count(f=>f.Kind==FrameKind.Match&&f.Source=="player");
            foreach(var it in res.Items)
            {
                if(it.Kind!=t)continue;
                bool startIn=zone.Contains(it.Start);
                if(startIn&&it.CollectedBy=="player"&&it.CollectedWave>=0&&it.PlayerPhase)e.ZoneCollected++;
                if(startIn&&it.FirstExit!=null&&it.CollectedBy==null&&it.GrabbedFrame<0&&!zone.Contains(it.PlayerEndPos))
                {
                    if(it.FirstExit=="swap")e.SwapOut++;
                    else if(it.FirstExit=="gravity1")e.GravityOut++;
                    else if(it.FirstExit.StartsWith("gravity",StringComparison.Ordinal))e.CascadeOut++;
                }
                if(!startIn&&it.PlayerEndPos>=0&&zone.Contains(it.PlayerEndPos))e.ReEnter++;
            }
            if(e.ZoneCollected>0)e.Flags|=Rescue.Direct;
            if(e.SwapOut>0)e.Flags|=Rescue.Swap;
            if(e.GravityOut>0)e.Flags|=Rescue.Gravity;
            if(e.CascadeOut>0)e.Flags|=Rescue.Cascade;
            bool collected=false,grav=false;string playerEnd=s.Board;
            foreach(var f in tr.Frames){if(f.Source!="player")break;playerEnd=f.Board;collected|=f.Counts.ContainsKey(t);grav|=f.Kind==FrameKind.Gravity;}
            e.HeuristicGravityCue=!collected&&grav&&InZone(playerEnd)<InZone(s.Board);
        }

        // Forward DP of rescue-flag combinations over all paths (bitset over the 16 masks), counted at winning leaves.
        public Dictionary<(int mask,int stolen),double> WinningFlagCombos()
        {
            var sets=new int[Nodes.Count];sets[0]=1;
            for(int k=0;k<Nodes.Count;k++)
            {
                var n=Nodes[k];if(!n.Expanded||n.S.Outcome!=Outcome.Playing)continue;
                foreach(var e in n.Out)
                {
                    int add=(int)e.Flags,src=sets[k],dst=0;
                    for(int m=0;m<16;m++)if((src>>m&1)!=0)dst|=1<<(m|add);
                    sets[e.To]|=dst;
                }
            }
            var res=new Dictionary<(int,int),double>();
            for(int k=0;k<Nodes.Count;k++)if(Nodes[k].S.Outcome==Outcome.Win)
                for(int m=0;m<16;m++)if((sets[k]>>m&1)!=0){var key=(m,Nodes[k].S.Stolen);res[key]=res.TryGetValue(key,out var c)?c+1:1;}
            return res;
        }
    }

    public sealed class TrackedItem
    {
        public int Id; public char Kind; public int Start; public int Pos; public int PlayerEndPos=-1;
        public string CollectedBy; public int CollectedWave=-1; public bool PlayerPhase; public int GrabbedFrame=-1;
        public string FirstExit; // swap | gravity1 | gravityN | rivalgravity
    }
    public sealed class TrackResult { public List<TrackedItem> Items=new List<TrackedItem>(); public bool Consistent=true; }

    // Identity tracking through production frames (Swap/Match/Gravity/Grab/Miss).
    public static class IdentityTracker
    {
        public static TrackResult Track(Level l,string start,TurnResult tr,HashSet<int> zone)
        {
            int n=start.Length,R=l.rows,C=l.columns;
            var ids=new int[n];var res=new TrackResult();
            for(int i=0;i<n;i++){ids[i]=start[i]=='.'?-1:i;if(start[i]!='.')res.Items.Add(new TrackedItem{Id=i,Kind=start[i],Start=i,Pos=i});}
            var byId=res.Items.ToDictionary(x=>x.Id);
            int playerWave=0,gravCount=0;bool playerPhase=true;
            for(int fi=0;fi<tr.Frames.Count;fi++)
            {
                var f=tr.Frames[fi];
                if(f.Source=="rival"&&playerPhase){playerPhase=false;for(int i=0;i<n;i++)if(ids[i]>=0)byId[ids[i]].PlayerEndPos=i;}
                switch(f.Kind)
                {
                    case FrameKind.Swap:
                    {
                        int a=f.Cells[0],b=f.Cells[1];int x=ids[a];ids[a]=ids[b];ids[b]=x;
                        foreach(var (cell,id) in new[]{(a,ids[a]),(b,ids[b])})
                            if(id>=0){var it=byId[id];if(zone.Contains(it.Pos)&&!zone.Contains(cell)&&it.FirstExit==null)it.FirstExit="swap";it.Pos=cell;}
                        break;
                    }
                    case FrameKind.Match:
                    {
                        if(f.Source=="player")playerWave++;
                        foreach(int c in f.Cells){int id=ids[c];if(id<0){res.Consistent=false;continue;}var it=byId[id];it.CollectedBy=f.Source;
                            it.CollectedWave=f.Source=="player"?playerWave:-1;it.PlayerPhase=playerPhase;it.Pos=-1;ids[c]=-1;}
                        break;
                    }
                    case FrameKind.Grab:
                        foreach(int c in f.Cells){int id=ids[c];if(id<0){res.Consistent=false;continue;}var it=byId[id];it.GrabbedFrame=fi;it.Pos=-1;ids[c]=-1;}
                        break;
                    case FrameKind.Gravity:
                    {
                        if(f.Source=="player")gravCount++;
                        var nids=new int[n];for(int i=0;i<n;i++)nids[i]=-1;
                        for(int c=0;c<C;c++){int w=R-1;for(int r=R-1;r>=0;r--){int id=ids[r*C+c];if(id<0)continue;int dst=w*C+c;nids[dst]=id;var it=byId[id];
                            if(zone.Contains(it.Pos)&&!zone.Contains(dst)&&it.FirstExit==null)it.FirstExit=f.Source=="rival"?"rivalgravity":(gravCount==1?"gravity1":"gravity"+gravCount);
                            it.Pos=dst;w--;}}
                        ids=nids;break;
                    }
                }
                for(int i=0;i<n;i++){char ch=f.Board[i];if((ch=='.')!=(ids[i]<0)||(ids[i]>=0&&byId[ids[i]].Kind!=ch))res.Consistent=false;}
            }
            if(playerPhase)for(int i=0;i<n;i++)if(ids[i]>=0)byId[ids[i]].PlayerEndPos=i;
            foreach(var it in res.Items)if(it.PlayerEndPos<0&&it.CollectedBy==null&&it.GrabbedFrame<0)it.PlayerEndPos=it.Pos;
            return res;
        }
    }
}
