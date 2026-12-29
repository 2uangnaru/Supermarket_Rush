using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SupermarketRush.Core;
using SupermarketRush.Tools;

// What a loss costs in the campaign, and what each way out of it is worth. Plays the 50 production levels with the same bot mixes
// as Generator V5 (PlayerModels) through the production RuleEngine. Bot figures compare prices; they are not human win rates.
static class CampaignProbe
{
    public sealed class Row
    {
        public int Display;public string Class;public double Win,Moves;
        // Share of losses where the way out leads to a win, and how far back the last winnable board is.
        public double Undo,Revive,Guided,Shuffle,Hammer,StepsBack,UndoAlive,Unsold;public int Losses;
    }
    // Order: Random, Greedy, Objective, Rescue, Lookahead (Generation.PlayerModels).
    public static readonly double[][] Mix={new[]{.30,.50,.20,0,0},new[]{.10,.30,.35,.25,0},new[]{0,0,.20,.40,.40}};
    public static readonly string[] Names={"Beginner","Casual","Experienced"};

    sealed class Option{public State Next;public int Collected,Gain,Risk,Stolen;}
    sealed class Table
    {
        readonly Level l;readonly Dictionary<string,List<Option>> options=new Dictionary<string,List<Option>>();
        readonly Dictionary<string,bool> alive=new Dictionary<string,bool>();readonly Dictionary<string,State> shuffled=new Dictionary<string,State>();
        public Table(Level level){l=level;}
        public List<Option> Options(State s)
        {
            if(options.TryGetValue(s.Key,out var list))return list;
            list=new List<Option>();var warnings=RuleEngine.Warnings(l,s);int demand=s.Remaining.Values.Sum();
            foreach(var m in RuleEngine.ValidMoves(l,s.Board))
            {
                var r=RuleEngine.Play(l,s,m);var n=r.State;int risk=0;
                if(warnings.Length>0)
                {
                    var red=new HashSet<int>(warnings.Where(e=>RuleEngine.ThreatPending(l,n,e)).SelectMany(e=>RuleEngine.Zone(l,n,e)));
                    risk=n.Remaining.Sum(g=>Math.Max(0,g.Value-n.Board.Where((_,i)=>!red.Contains(i)).Count(c=>c==g.Key)));
                }
                list.Add(new Option{Next=n,Risk=risk,Stolen=n.Stolen-s.Stolen,Gain=demand-n.Remaining.Values.Sum(),
                    Collected=r.Frames.Where(f=>f.Kind==FrameKind.Match&&f.Source=="player").Sum(f=>f.Cells.Length)});
            }
            return options[s.Key]=list;
        }
        public bool Alive(State s)
        {
            if(s.Outcome!=Outcome.Playing)return s.Outcome==Outcome.Win;
            if(alive.TryGetValue(s.Key,out bool a))return a;
            return alive[s.Key]=Options(s).Any(o=>Alive(o.Next));
        }
        static long Rescue(Option c)=>c.Next.Outcome==Outcome.Win?1000000000L:c.Next.Outcome==Outcome.Lose?-1000000000L:
            -c.Risk*100000L-c.Stolen*10000L+c.Gain*100L+c.Collected;
        long Score(Option c,int profile)
        {
            if(profile==0)return 0;if(profile==1)return c.Collected;if(profile==2)return c.Gain*100L+c.Collected;if(profile==3)return Rescue(c);
            if(c.Next.Outcome!=Outcome.Playing)return 2*Rescue(c);
            var second=Options(c.Next);return Rescue(c)+(second.Count>0?second.Max(Rescue):-1000000000L);
        }
        public State Step(State s,double[] mix,Random rnd)
        {
            double r=rnd.NextDouble();int k=0;while(k<4&&(r-=mix[k])>=0)k++;
            var list=Options(s);long best=list.Max(o=>Score(o,k));var top=list.Where(o=>Score(o,k)==best).ToArray();
            return top[rnd.Next(top.Length)].Next;
        }
        public bool Finish(State s,double[] mix,Random rnd){while(s.Outcome==Outcome.Playing)s=Step(s,mix,rnd);return s.Outcome==Outcome.Win;}
        readonly Dictionary<string,State> pointed=new Dictionary<string,State>();
        // The board after the move the hand shows: the first one of the shortest win, as in Revive.Find.
        public State Pointed(State s)
        {
            if(pointed.TryGetValue(s.Key,out var x))return x;
            return pointed[s.Key]=RuleEngine.Advance(l,s,Solver.Search(l,s,SupermarketRush.Core.Revive.Budget,true).First(r=>r!=null).Solution[0]);
        }
        public State Shuffle(State s)
        {
            if(shuffled.TryGetValue(s.Key,out var x))return x;
            var r=RuleEngine.Shuffle(l,s);return shuffled[s.Key]=r.Valid?r.State:null;
        }
        // The item a player would hit: closest to the Shopping List, then the biggest cascade.
        public State Hammer(State s)
        {
            State best=null;int value=-1,demand=s.Remaining.Values.Sum();
            for(int i=0;i<s.Board.Length;i++)
            {
                if(s.Board[i]=='.')continue;var r=RuleEngine.Hammer(l,s,i);if(!r.Valid)continue;
                int v=(r.State.Outcome==Outcome.Win?100000:0)+100*(demand-r.State.Remaining.Values.Sum())+RuleEngine.ValidMoves(l,r.State.Board).Count;
                if(v>value){value=v;best=r.State;}
            }
            return best;
        }
    }

    public static Row[][] Run(string catalog,int runs)
    {
        var root=TimedJson.Parse(File.ReadAllText(catalog));
        var order=TimedJson.L(TimedJson.G(root,"progression")).Select(TimedJson.I).ToArray();
        var cls=TimedJson.L(TimedJson.G(root,"levels")).ToDictionary(x=>TimedJson.I(TimedJson.G(x,"id")),x=>(string)TimedJson.G(TimedJson.G(x,"v5"),"measured"));
        var levels=TimedJson.LoadCanonical(catalog).ToDictionary(l=>l.id);
        var rows=Mix.Select(_=>new Row[order.Length]).ToArray();
        Parallel.For(0,order.Length,i=>
        {
            var l=levels[order[i]];var t=new Table(l);
            for(int m=0;m<Mix.Length;m++)
            {
                var mix=Mix[m];var rnd=new Random(1000*i+m);var row=new Row{Display=i+1,Class=cls[l.id]};int won=0;
                for(int k=0;k<runs;k++)
                {
                    var path=new List<State>{RuleEngine.Start(l)};
                    while(path[path.Count-1].Outcome==Outcome.Playing)path.Add(t.Step(path[path.Count-1],mix,rnd));
                    row.Moves+=path.Count-1;
                    if(path[path.Count-1].Outcome==Outcome.Win){won++;continue;}
                    row.Losses++;
                    var last=path[path.Count-2];int back=1;while(!t.Alive(path[path.Count-1-back]))back++;
                    row.StepsBack+=back;if(back==1)row.UndoAlive++;
                    if(t.Finish(last,mix,rnd))row.Undo++;
                    if(t.Finish(path[path.Count-1-back],mix,rnd))row.Revive++;
                    if(back==path.Count-1)row.Unsold++; // only the start of the level can be won: Retry is free, so no revive is offered
                    else if(t.Finish(t.Pointed(path[path.Count-1-back]),mix,rnd))row.Guided++;
                    var s=t.Shuffle(last);if(s!=null&&t.Finish(s,mix,rnd))row.Shuffle++;
                    var h=t.Hammer(last);if(h!=null&&t.Finish(h,mix,rnd))row.Hammer++;
                }
                row.Win=(double)won/runs;row.Moves/=runs;rows[m][i]=row;
            }
        });
        return rows;
    }
}
