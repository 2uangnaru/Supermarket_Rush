using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Speed/skill HYPOTHESES for simulated players, not measured data. Calibrate from playtest decisionMs
    // (log-normal mixed model) before trusting absolute numbers. Solver compute time is never used as think time.
    public sealed class PlayerProfile
    {
        public readonly string Name; public readonly double MedianSeconds, Sigma, Epsilon;
        public PlayerProfile(string name,double medianSeconds,double epsilon,double sigma=0.5)
        {
            if(medianSeconds<=0||sigma<=0||epsilon<0||epsilon>1)throw new ArgumentOutOfRangeException(nameof(name));
            Name=name;MedianSeconds=medianSeconds;Epsilon=epsilon;Sigma=sigma;
        }
        // Median think time for a board offering validMoves choices (Hick-style scaling, 7 choices = median).
        public double MedianFor(int validMoves)=>MedianSeconds*Math.Log(1+Math.Max(1,validMoves),2)/3.0;
        public static readonly PlayerProfile[] Defaults=
        {
            new PlayerProfile("Beginner",10.0,0.40),
            new PlayerProfile("Casual",6.5,0.30),
            new PlayerProfile("Average",4.5,0.20),
            new PlayerProfile("Experienced",3.0,0.10),
            new PlayerProfile("Expert",2.0,0.05),
        };
    }

    public sealed class TimeAnalysisOptions
    {
        public double BucketSeconds=0.5, ClutchWindowSeconds=2.0, AnnounceSeconds=RivalClock.AnnounceSeconds;
        public int StateBudget=200000;
        // Every timer counts as already expired: the turn-mode reference with countdown = floor. Clutch then
        // only counts saves made on the last allowed move.
        public bool TurnBaseline;
    }

    public sealed class ProfileResult
    {
        public string Profile;
        public double Win;              // bot win probability with this speed and mistake rate
        public double PerfectWin;       // same speed, no mistakes: Time-Constrained Solvability
        public double TimePressure;     // P(a timer ran out before the rival acted or the level ended)
        public double Saved;            // P(rival acted on an empty zone, or the level was won while the threat was live)
        public double Clutch;           // P(saved, and the saving move came in the last seconds or the last allowed move)
        public double LostToClock;      // P(rival took at least one item)
        public double PostTimeoutRecoverability=double.NaN; // P(win | rival took items)
        public double PostTimeoutSolvability=double.NaN;    // share of post-grab states still winnable for every timing
    }

    public sealed class TimeReport
    {
        public string Status;           // "ok", "unknown" (budget), "overlap" (two timers at once: unsupported)
        public int States;
        public bool LogicalWorst;       // winnable when every timer runs out immediately (turn floor)
        public bool RobustAnyTiming;    // winnable whatever the timers do (adversarial clock)
        public bool HasTimer;
        public ProfileResult[] Profiles=Array.Empty<ProfileResult>();
        public ProfileResult Get(string name)=>Profiles.First(p=>p.Profile==name);
    }

    // Exact evaluation over (state, active-time bucket). Timer-aware players see the clock but not their own next
    // think time; they pick (1-eps) uniformly among best expected moves, eps uniformly among all moves.
    // Supports any number of timed events as long as at most one is active at a time.
    public static class TimeAnalysis
    {
        private sealed class Node
        {
            public State S; public int[] C0,C1; public int Ex=-1, Active=-1, Done, NValid, Zone, Savers;
            public bool Immediate, FloorNow; public bool[] FloorAfter; public int[] ZoneAfter;
        }
        private sealed class Graph
        {
            public Level L; public List<Node> N=new List<Node>(); public Dictionary<string,int> Index=new Dictionary<string,int>();
            public int[] Order; public bool Overlap, Truncated;
        }

        private static int ZoneTargets(Level l,State s,int k)
        {
            if(k<0)return 0;var e=l.rivalEvents[k];char t=e.target[0];int n=0;
            foreach(var p in e.zone)if(s.Board[RuleEngine.Index(l,p.row,p.column)]==t)n++;
            return Math.Min(n,e.capacity);
        }

        private static Graph Build(Level l,int budget)
        {
            var g=new Graph{L=l};var events=l.rivalEvents??Array.Empty<RivalEvent>();
            var none=new bool[events.Length];
            int Add(State s)
            {
                if(g.Index.TryGetValue(s.Key,out int id))return id;
                if(g.N.Count>=budget){g.Truncated=true;return -1;}
                var n=new Node{S=s};
                if(s.Timed!=null)for(int k=0;k<s.Timed.Length;k++)
                {
                    if(s.Timed[k]==RivalStatus.Done)n.Done++;
                    if(s.Timed[k]>=0){if(n.Active>=0)g.Overlap=true;else n.Active=k;}
                }
                g.Index[s.Key]=g.N.Count;g.N.Add(n);return g.N.Count-1;
            }
            Add(RuleEngine.Start(l));
            for(int v=0;v<g.N.Count;v++)
            {
                var n=g.N[v];if(n.S.Outcome!=Outcome.Playing)continue;
                var moves=RuleEngine.ValidMoves(l,n.S.Board);
                n.NValid=moves.Count;n.C0=new int[moves.Count];n.C1=new int[moves.Count];
                n.FloorAfter=new bool[moves.Count];n.ZoneAfter=new int[moves.Count];
                n.Zone=ZoneTargets(l,n.S,n.Active);
                if(n.Active>=0)
                {
                    var e=events[n.Active];int a=n.S.Timed[n.Active];
                    n.Immediate=RuleEngine.IsImmediate(e);n.FloorNow=n.S.Turn-a>=e.countdown;
                    for(int i=0;i<moves.Count;i++)n.FloorAfter[i]=n.S.Turn+1-a>=e.countdown;
                    if(n.Immediate&&n.FloorNow){n.Ex=Add(RuleEngine.ExpireState(l,n.S,n.Active));if(n.Ex<0)return g;}
                }
                for(int i=0;i<moves.Count;i++)
                {
                    var s0=RuleEngine.Advance(l,n.S,moves[i],null,none);
                    var s1=n.Active>=0?RuleEngine.Advance(l,n.S,moves[i],null,null):s0;
                    n.C0[i]=Add(s0);n.C1[i]=s1.Key==s0.Key?n.C0[i]:Add(s1);
                    if(n.C0[i]<0||n.C1[i]<0)return g;
                    n.ZoneAfter[i]=ZoneTargets(l,s0,n.Active);
                    if(n.Zone>0&&(n.ZoneAfter[i]==0||s0.Outcome==Outcome.Win))n.Savers++;
                }
            }
            // Moves raise Turn; expiries keep Turn and raise the done count: this order is topological.
            g.Order=Enumerable.Range(0,g.N.Count).OrderBy(i=>g.N[i].S.Turn).ThenBy(i=>g.N[i].Done).ToArray();
            return g;
        }

        private static double Phi(double x)
        {
            double t=1/(1+0.2316419*Math.Abs(x)),d=0.3989422804*Math.Exp(-x*x/2);
            double p=d*t*(0.319381530+t*(-0.356563782+t*(1.781477937+t*(-1.821255978+t*1.330274429))));
            return x>0?1-p:p;
        }

        public static TimeReport Analyze(Level level,IEnumerable<PlayerProfile> profiles=null,TimeAnalysisOptions options=null)
        {
            options=options??new TimeAnalysisOptions();
            var list=(profiles??PlayerProfile.Defaults).ToArray();
            var g=Build(level,options.StateBudget);
            var report=new TimeReport{States=g.N.Count,HasTimer=(level.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed)};
            if(g.Truncated){report.Status="unknown";return report;}
            if(g.Overlap){report.Status="overlap";return report;}
            var N=g.N;int count=N.Count;var order=g.Order;

            // Logical (every timer instantly expired) and robust (adversarial clock) solvability.
            var worst=new bool[count];var robust=new bool[count];
            for(int idx=count-1;idx>=0;idx--)
            {
                int v=order[idx];var n=N[v];
                if(n.S.Outcome!=Outcome.Playing){worst[v]=robust[v]=n.S.Outcome==Outcome.Win;continue;}
                bool w=false,r=false;
                for(int i=0;i<n.C0.Length;i++){w|=worst[n.C1[i]];r|=robust[n.C0[i]]&&robust[n.C1[i]];}
                if(n.Ex>=0){w=worst[n.Ex];r&=robust[n.Ex];}
                worst[v]=w;robust[v]=r;
            }
            report.LogicalWorst=worst[0];report.RobustAnyTiming=robust[0];report.Status="ok";

            var results=new List<ProfileResult>();
            foreach(var p in list)
            {
                var noisy=Evaluate(g,p,p.Epsilon,options,robust,true);
                var perfect=Evaluate(g,p,0,options,robust,false);
                noisy.PerfectWin=perfect.Win;results.Add(noisy);
            }
            report.Profiles=results.ToArray();
            return report;
        }

        private static ProfileResult Evaluate(Graph g,PlayerProfile p,double eps,TimeAnalysisOptions o,bool[] robust,bool metrics)
        {
            var N=g.N;var L=g.L;int count=N.Count;var order=g.Order;
            var vs=new double[count];var vt=new double[count][];
            var nt=new int[count];
            // Per-node bucket count: (timer + announce) / bucket. 0 is impossible because timer >= 3 s.
            for(int v=0;v<count;v++)if(N[v].Active>=0)
                nt[v]=o.TurnBaseline?1:Math.Max(1,(int)Math.Round((L.rivalEvents[N[v].Active].timerSeconds+o.AnnounceSeconds)/o.BucketSeconds));
            var pmfCache=new Dictionary<(int,int),double[]>();
            double[] Pmf(int nValid,int NT)
            {
                if(pmfCache.TryGetValue((nValid,NT),out var r))return r;
                double logM=Math.Log(p.MedianFor(nValid));r=new double[NT+1];double prev=0;
                for(int k=1;k<=NT;k++){double c=k==NT?1:Phi((Math.Log((k+0.5)*o.BucketSeconds)-logM)/p.Sigma);r[k]=c-prev;prev=c;}
                pmfCache[(nValid,NT)]=r;return r;
            }
            double Terminal(int c)=>N[c].S.Outcome==Outcome.Win?1:0;
            double Enter(int c,int a2,int parentActive)
            {
                var n=N[c];if(n.S.Outcome!=Outcome.Playing)return Terminal(c);
                if(n.Active<0)return vs[c];
                return vt[c][n.Active==parentActive?Math.Min(a2,nt[c]):0];
            }
            double Q(int v,int a,int i)
            {
                var n=N[v];
                if(n.Active<0)return Enter(n.C0[i],0,-1);
                int NT=nt[v];var pm=Pmf(n.NValid,NT);double q=0,tail=0;
                for(int k=1;k<=NT;k++)
                {
                    if(a+k>=NT){tail+=pm[k];continue;}
                    q+=pm[k]*Enter(n.C0[i],a+k,n.Active);
                }
                if(tail>0)q+=tail*(n.Immediate&&n.FloorNow?Enter(n.Ex,0,n.Active):Enter(n.C1[i],NT,n.Active));
                return q;
            }
            double[] Probs(double[] q)
            {
                double best=q.Max();int top=q.Count(x=>x>=best-1e-12);var pr=new double[q.Length];
                for(int i=0;i<q.Length;i++)pr[i]=eps/q.Length+(q[i]>=best-1e-12?(1-eps)/top:0);
                return pr;
            }
            double Policy(double[] q){var pr=Probs(q);double s=0;for(int i=0;i<q.Length;i++)s+=pr[i]*q[i];return s;}
            double[] Qs(int v,int a){var n=N[v];var q=new double[n.C0.Length];for(int i=0;i<q.Length;i++)q[i]=Q(v,a,i);return q;}

            for(int idx=count-1;idx>=0;idx--)
            {
                int v=order[idx];var n=N[v];
                if(n.S.Outcome!=Outcome.Playing){vs[v]=Terminal(v);continue;}
                if(n.Active<0){vs[v]=Policy(Qs(v,0));continue;}
                vt[v]=new double[nt[v]+1];
                for(int a=nt[v];a>=0;a--)vt[v][a]=Policy(Qs(v,a));
            }
            var res=new ProfileResult{Profile=p.Name};
            res.Win=N[0].S.Outcome!=Outcome.Playing?Terminal(0):N[0].Active<0?vs[0]:vt[0][0];
            if(!metrics)return res;

            // Forward occupancy with a "late save" flag: the last move that emptied the zone came within the
            // clutch window, in overtime, or as the last move before the rival acts.
            var ms=new double[count];var mt=new double[count][,];
            if(N[0].Active<0)ms[0]=1;else{mt[0]=new double[nt[0]+1,2];mt[0][0,0]=1;}
            double grabMass=0,grabWin=0,grabSolv=0;
            int window=o.TurnBaseline?int.MinValue/2:(int)Math.Round(o.ClutchWindowSeconds/o.BucketSeconds);
            void Push(int v,int c,int a2,int flag,double w,bool late)
            {
                var n=N[v];var cn=N[c];
                bool resolved=n.Active>=0&&(cn.S.Timed==null||cn.S.Timed[n.Active]==RivalStatus.Done);
                if(n.Active>=0&&cn.S.Outcome==Outcome.Win&&!resolved){res.Saved+=w;if(late||flag==1)res.Clutch+=w;}
                if(resolved)
                {
                    if(cn.S.Stolen>n.S.Stolen)
                    {
                        res.LostToClock+=w;grabMass+=w;
                        grabWin+=w*(cn.S.Outcome!=Outcome.Playing?Terminal(c):cn.Active<0?vs[c]:vt[c][0]);
                        grabSolv+=w*(robust[c]?1:0);
                    }
                    else{res.Saved+=w;if(flag==1)res.Clutch+=w;}
                }
                if(cn.S.Outcome!=Outcome.Playing)return;
                if(cn.Active<0){ms[c]+=w;return;}
                bool same=cn.Active==n.Active;int a=same?Math.Min(a2,nt[c]):0;int f=same?flag:0;
                if(mt[c]==null)mt[c]=new double[nt[c]+1,2];
                mt[c][a,f]+=w;
            }
            foreach(int v in order)
            {
                var n=N[v];if(n.S.Outcome!=Outcome.Playing)continue;
                if(n.Active<0)
                {
                    if(ms[v]==0)continue;var pr=Probs(Qs(v,0));
                    for(int i=0;i<pr.Length;i++)if(pr[i]>0)Push(v,n.C0[i],0,0,ms[v]*pr[i],false);
                    continue;
                }
                if(mt[v]==null)continue;int NT=nt[v];var pm=Pmf(n.NValid,NT);
                for(int a=0;a<=NT;a++)
                {
                    if(mt[v][a,0]==0&&mt[v][a,1]==0)continue;
                    var pr=Probs(Qs(v,a));
                    for(int f=0;f<2;f++)
                {
                    double m=mt[v][a,f];if(m==0)continue;
                    for(int k=1;k<=NT;k++)
                    {
                        if(pm[k]==0)continue;
                        bool expired=a+k>=NT;
                        if(expired&&a<NT)res.TimePressure+=m*pm[k];
                        if(expired&&n.Immediate&&n.FloorNow)
                        {
                            // The timer runs out mid-thought: the rival acts before any move.
                            Push(v,n.Ex,0,f,m*pm[k],false);continue;
                        }
                        for(int i=0;i<pr.Length;i++)
                        {
                            if(pr[i]==0)continue;double w=m*pm[k]*pr[i];
                            bool lastMove=expired&&n.FloorAfter[i];
                            // A clutch save needs time pressure AND a real choice: at most half of the moves would save.
                            bool late=(lastMove||(!o.TurnBaseline&&a+k>=NT-window))&&n.Savers*2<=n.NValid;
                            int f2=n.Zone>0&&n.ZoneAfter[i]==0?(late?1:0):n.ZoneAfter[i]>0?0:f;
                            Push(v,expired?n.C1[i]:n.C0[i],a+k,f2,w,late&&n.Zone>0);
                        }
                    }
                }
                }
            }
            if(grabMass>1e-12){res.PostTimeoutRecoverability=grabWin/grabMass;res.PostTimeoutSolvability=grabSolv/grabMass;}
            return res;
        }

        // P(a player completes `moves` decisions within the timer plus announce): Time Rescue Margin.
        public static double RescueMargin(PlayerProfile p,double timerSeconds,int moves,int validMoves,double announceSeconds=RivalClock.AnnounceSeconds)
        {
            if(moves<=0)return 1;
            double limit=timerSeconds+announceSeconds,dt=0.1;int n=(int)Math.Ceiling(limit/dt);
            var one=new double[n+1];double logM=Math.Log(p.MedianFor(validMoves)),prev=0;
            for(int k=0;k<=n;k++){double c=Phi((Math.Log((k+0.5)*dt)-logM)/p.Sigma);one[k]=c-prev;prev=c;}
            var dist=new double[n+1];dist[0]=1;
            for(int m=0;m<moves;m++)
            {
                var next=new double[n+1];
                for(int i=0;i<=n;i++)if(dist[i]>0)for(int k=0;i+k<=n;k++)next[i+k]+=dist[i]*one[k];
                dist=next;
            }
            return Math.Min(1,dist.Sum());
        }
    }
}
