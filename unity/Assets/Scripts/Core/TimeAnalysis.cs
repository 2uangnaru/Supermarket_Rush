using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // How a simulated player picks moves.
    // Heuristic: bounded cognition. Scores each move by what the player can PERCEIVE (first match only, through the
    //   first gravity, or the full cascade), attends to the red zone only some of the time, plans PlanDepth own moves
    //   ahead, and picks with a softmax (Temperature, in goal-item units) plus Epsilon slips. It never sees solver values.
    // Optimal: expectimax over the exact (state, time) graph with Epsilon slips; a strong-player reference only.
    public enum PolicyKind { Heuristic, Optimal }

    // Speed/skill HYPOTHESES for simulated players, not measured data. Calibrate from playtest decisionMs and choices
    // before trusting absolute numbers. Solver compute time is never used as think time.
    public sealed class PlayerProfile
    {
        public readonly string Name; public readonly double MedianSeconds, Sigma, Epsilon;
        public readonly PolicyKind Kind;
        public readonly int PlanDepth;              // own moves looked ahead (1 = this move only)
        public readonly bool SeesGravity, SeesCascade;
        public readonly double RedZoneAttention;    // share of decisions in which the announced threat is considered
        public readonly double Temperature;         // softmax temperature in goal-item units (0 = argmax)
        // Optimal-policy profile (legacy signature).
        public PlayerProfile(string name,double medianSeconds,double epsilon,double sigma=0.5)
            :this(name,medianSeconds,epsilon,sigma,PolicyKind.Optimal,int.MaxValue,true,true,1,0){}
        private PlayerProfile(string name,double median,double epsilon,double sigma,PolicyKind kind,int depth,bool gravity,bool cascade,double attention,double temperature)
        {
            if(median<=0||sigma<=0||epsilon<0||epsilon>1||depth<1||attention<0||attention>1||temperature<0)throw new ArgumentOutOfRangeException(nameof(name));
            Name=name;MedianSeconds=median;Epsilon=epsilon;Sigma=sigma;Kind=kind;PlanDepth=depth;SeesGravity=gravity||cascade;SeesCascade=cascade;
            RedZoneAttention=attention;Temperature=temperature;
        }
        public static PlayerProfile Heuristic(string name,double medianSeconds,double epsilon,int planDepth,bool seesGravity,bool seesCascade,
            double redZoneAttention,double temperature,double sigma=0.5)
            =>new PlayerProfile(name,medianSeconds,epsilon,sigma,PolicyKind.Heuristic,planDepth,seesGravity,seesCascade,redZoneAttention,temperature);
        // Median think time for a board offering validMoves choices (Hick-style scaling, 7 choices = median).
        public double MedianFor(int validMoves)=>MedianSeconds*Math.Log(1+Math.Max(1,validMoves),2)/3.0;
        // Perception level: 0 first match only, 1 through the first gravity, 2 full resolution.
        public int Perception=>SeesCascade?2:SeesGravity?1:0;
        public static readonly PlayerProfile[] Defaults=
        {
            Heuristic("Beginner",10.0,0.10,1,false,false,0.50,1.00),
            Heuristic("Casual",6.5,0.08,2,true,false,0.70,0.70),
            Heuristic("Average",4.5,0.05,2,true,true,0.85,0.50),
            Heuristic("Experienced",3.0,0.03,3,true,true,0.95,0.30),
            new PlayerProfile("Expert",2.0,0.03),
        };
    }

    public sealed class TimeAnalysisOptions
    {
        public double BucketSeconds=0.5, ClutchWindowSeconds=2.0, AnnounceSeconds=RivalClock.AnnounceSeconds;
        public int StateBudget=200000;
        // Every timer counts as already expired: the turn-mode reference with countdown = floor. Only Last-Turn
        // rescues exist in this reference.
        public bool TurnBaseline;
        // With TurnBaseline: -1 = every timed event, k = only event k (the others keep their real timers). Lets the
        // designer judge one event of a multi-event level against its own turn reference.
        public int BaselineEvent=-1;
        internal bool Baseline(int k)=>TurnBaseline&&(BaselineEvent<0||BaselineEvent==k);
    }

    public sealed class ProfileResult
    {
        public string Profile;
        public double Win;              // bot win probability with this speed and policy
        public double PerfectWin;       // same speed, optimal choices: Time-Constrained Solvability
        public double Activated;        // P(a timed threat became active): triggered levels
        public double TimePressure;     // P(a timer ran out before the rival acted or the level ended)
        public double Saved;            // P(rival acted on an empty zone, or the level was won while the threat was live)
        // Rescues with a real choice (at most half of the moves save). Mutually exclusive, never summed into one score:
        public double LastSecond;       // saving move accepted while the timer ran, within the clutch window
        public double Overtime;         // saving move accepted after the timer ran out, thanks to the move floor/nextMove
        public double LastTurn;         // turn reference only: saving move on the last allowed move
        public double LostToClock;      // P(rival took at least one item)
        public double PostTimeoutRecoverability=double.NaN; // P(win | rival took items)
        public double PostTimeoutSolvability=double.NaN;    // share of post-grab states still winnable for every timing
        public double WinIfSaved=double.NaN;                // P(win | rival took nothing)
        // What losing the race to the clock costs: P(win | saved) - P(win | taken). Near 0 = cosmetic threat.
        public double TimeoutCost=>double.IsNaN(WinIfSaved)||double.IsNaN(PostTimeoutRecoverability)?double.NaN:WinIfSaved-PostTimeoutRecoverability;
        // Per rival event (index = level.rivalEvents index; turn events stay empty). With one timed event the fields
        // above equal that event's entry; with several they are sums over events (expected counts, not probabilities).
        public ProfileResult[] Events=Array.Empty<ProfileResult>();
        // Metrics of one timed event, with the level win rates. Falls back to the aggregate when not split.
        public ProfileResult For(int k)
        {
            if(k<0||k>=Events.Length||Events[k]==null)return this;
            var e=Events[k];e.Profile=Profile;e.Win=Win;e.PerfectWin=PerfectWin;return e;
        }
    }

    public sealed class TimeReport
    {
        public string Status;           // "ok", "unknown" (budget), "overlap" (two timers at once: unsupported)
        public int States;
        public bool LogicalWorst;       // winnable when every timer runs out immediately
        public bool RobustAnyTiming;    // winnable whatever the timers do (adversarial clock)
        public bool HasTimer;
        public ProfileResult[] Profiles=Array.Empty<ProfileResult>();
        public ProfileResult Get(string name)=>Profiles.First(p=>p.Profile==name);
    }

    // Exact evaluation over (state, active-time bucket). Supports any number of timed events as long as at most one is
    // active at a time.
    public static class TimeAnalysis
    {
        private sealed class Node
        {
            public State S; public Move[] Moves; public int[] C0,C1; public int Ex=-1, Active=-1, Done, NValid, Zone, Savers;
            public bool Immediate, FloorNow; public bool[] FloorAfter; public int[] ZoneAfter;
            // Rival grabs that take a grocery still needed for the Shopping List: per move (on time / timer out) and idle expiry.
            public bool[] Loss0,Loss1; public bool ExLoss;
            public double[][] Score;    // [perception*2+aware][move]: heuristic one-ply score, built lazily
        }
        private sealed class Graph
        {
            public Level L; public List<Node> N=new List<Node>(); public Dictionary<string,int> Index=new Dictionary<string,int>();
            public int[] Order; public bool Overlap, Truncated;
        }
        private const int LastSecondFlag=1,OvertimeFlag=2,LastTurnFlag=3,Flags=4;

        // The rival takes every item in its zone, so the exposure is every grocery the list still needs there.
        private static int ZoneTargets(Level l,State s,int k)
        {
            if(k<0)return 0;int n=0;
            foreach(int i in RuleEngine.Zone(l,s,k))if(s.Remaining.TryGetValue(s.Board[i],out int need)&&need>0)n++;
            return n;
        }
        // True when event k's grab on this transition took a grocery the list still needed at that moment.
        // Taking surplus or off-list items, or another event grabbing on the same move, is not event k's loss.
        internal static bool TookNeeded(Level l,State s,State next,Func<List<Frame>,State> replay,int k)
        {
            if(k<0||next.Stolen<=s.Stolen)return false;
            var frames=new List<Frame>();replay(frames);
            return frames.Any(f=>f.Source=="rival"&&f.Kind==FrameKind.Grab&&f.Event==k&&f.Counts!=null&&
                f.Counts.Keys.Any(item=>f.Remaining.TryGetValue(item,out int need)&&need>0));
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
                    if(s.Timed[k]>=0&&RuleEngine.IsTimed(events[k])){if(n.Active>=0)g.Overlap=true;else n.Active=k;}
                }
                g.Index[s.Key]=g.N.Count;g.N.Add(n);return g.N.Count-1;
            }
            Add(RuleEngine.Start(l));
            for(int v=0;v<g.N.Count;v++)
            {
                var n=g.N[v];if(n.S.Outcome!=Outcome.Playing)continue;
                var moves=RuleEngine.ValidMoves(l,n.S.Board);n.Moves=moves.ToArray();
                n.NValid=moves.Count;n.C0=new int[moves.Count];n.C1=new int[moves.Count];
                n.FloorAfter=new bool[moves.Count];n.ZoneAfter=new int[moves.Count];
                n.Loss0=new bool[moves.Count];n.Loss1=new bool[moves.Count];
                n.Zone=ZoneTargets(l,n.S,n.Active);
                if(n.Active>=0)
                {
                    var e=events[n.Active];int k=n.Active,due=RuleEngine.FloorDue(l,n.S,e);
                    n.Immediate=RuleEngine.IsImmediate(e);n.FloorNow=n.S.Turn>=due;
                    for(int i=0;i<moves.Count;i++)n.FloorAfter[i]=n.S.Turn+1>=due;
                    if(n.Immediate&&n.FloorNow)
                    {
                        var ex=RuleEngine.ExpireState(l,n.S,k);n.Ex=Add(ex);if(n.Ex<0)return g;
                        n.ExLoss=TookNeeded(l,n.S,ex,f=>RuleEngine.ExpireState(l,n.S,k,f),k);
                    }
                }
                for(int i=0;i<moves.Count;i++)
                {
                    var m=moves[i];var s=n.S;
                    var s0=RuleEngine.Advance(l,s,m,null,none);
                    var s1=n.Active>=0?RuleEngine.Advance(l,s,m,null,null):s0;
                    n.C0[i]=Add(s0);n.C1[i]=s1.Key==s0.Key?n.C0[i]:Add(s1);
                    if(n.C0[i]<0||n.C1[i]<0)return g;
                    n.Loss0[i]=TookNeeded(l,s,s0,f=>RuleEngine.Advance(l,s,m,f,none),n.Active);
                    n.Loss1[i]=s1.Key==s0.Key?n.Loss0[i]:TookNeeded(l,s,s1,f=>RuleEngine.Advance(l,s,m,f,null),n.Active);
                    n.ZoneAfter[i]=n.Active>=0&&s0.RetargetTurn(n.Active)!=s.RetargetTurn(n.Active)
                        ?0:ZoneTargets(l,s0,n.Active);
                    if(n.Zone>0&&(n.ZoneAfter[i]==0||s0.Outcome==Outcome.Win))n.Savers++;
                }
            }
            // Idle expiry either resolves an event or consumes its one replacement warning.
            g.Order=Enumerable.Range(0,g.N.Count).OrderBy(i=>g.N[i].S.Turn).ThenBy(i=>g.N[i].Done)
                .ThenBy(i=>g.N[i].S.RetargetTurns?.Count(x=>x>=0)??0).ToArray();
            return g;
        }

        // ---- Bounded-cognition move scoring -------------------------------------------------------------------------
        // Score units are goal items. The player sees the announced threats (RuleEngine.Warnings), not the clock math.
        private const double WinValue=100, RescueWeight=3, RiskWeight=5, ClearWeight=0.05, FutureDiscount=0.9;

        private static double[] OnePly(Graph g,int v,int perception,bool aware)
        {
            var n=g.N[v];int slot=perception*2+(aware?1:0);
            if(n.Score==null)n.Score=new double[6][];
            if(n.Score[slot]!=null)return n.Score[slot];
            var l=g.L;var s=n.S;var warnings=RuleEngine.Warnings(l,s);int demand=s.Remaining.Values.Sum();
            var noFlags=new bool[(l.rivalEvents??Array.Empty<RivalEvent>()).Length];
            var result=new double[n.Moves.Length];
            for(int i=0;i<n.Moves.Length;i++)
            {
                var tr=RuleEngine.Play(l,s,n.Moves[i],noFlags);
                // Perceived frame: first match (0), first gravity after it (1), last player frame (2).
                Frame seen=null;bool matched=false;
                foreach(var f in tr.Frames)
                {
                    if(f.Source!="player")break;
                    seen=f;
                    if(f.Kind==FrameKind.Match){if(perception==0)break;matched=true;}
                    else if(f.Kind==FrameKind.Gravity&&matched&&perception==1)break;
                }
                string board=seen?.Board??s.Board;var rem=seen?.Remaining??s.Remaining;
                int left=rem.Values.Sum();
                double score=(demand-left)+ClearWeight*(s.Board.Count(c=>c!='.')-board.Count(c=>c!='.'));
                if(left==0)score+=WinValue;
                // An aware player reads the HUD: the rival takes every red item, so each grocery still on the list counts.
                if(aware)foreach(var w in warnings)
                {
                    var zone=RuleEngine.Zone(l,s,w);
                    foreach(var goal in rem)
                    {
                        if(goal.Value<=0)continue;char t=goal.Key;int before=0,after=0;
                        foreach(int ix in zone){if(s.Board[ix]==t)before++;if(board[ix]==t)after++;}
                        int stock=board.Count(c=>c==t);
                        score+=RescueWeight*Math.Max(0,before-after)-RiskWeight*Math.Max(0,goal.Value-(stock-after));
                    }
                }
                result[i]=score;
            }
            n.Score[slot]=result;return result;
        }

        // Fixed move distribution of a heuristic profile at node v (independent of the clock). Look-ahead is cautious:
        // it imagines the rival acting as soon as it is allowed (C1), so a turn level and its turn reference match.
        private static double[] HeuristicPolicy(Graph g,int v,PlayerProfile p,Dictionary<(int,int,bool),double> memo)
        {
            var n=g.N[v];int m=n.Moves.Length;var pr=new double[m];
            double Best(int c,int depth,bool aware)
            {
                var cn=g.N[c];
                if(cn.S.Outcome==Outcome.Win)return WinValue;
                if(cn.S.Outcome==Outcome.Lose)return -WinValue;
                if(depth<=0)return 0;
                if(memo.TryGetValue((c,depth,aware),out double b))return b;
                var one=OnePly(g,c,p.Perception,aware);b=double.MinValue;
                for(int i=0;i<one.Length;i++)b=Math.Max(b,one[i]+FutureDiscount*Best(cn.C1[i],depth-1,aware));
                memo[(c,depth,aware)]=b;return b;
            }
            void Mix(bool aware,double weight)
            {
                if(weight<=0)return;
                var one=OnePly(g,v,p.Perception,aware);var sc=new double[m];
                for(int i=0;i<m;i++)sc[i]=one[i]+(p.PlanDepth>1?FutureDiscount*Best(n.C1[i],p.PlanDepth-1,aware):0);
                double max=sc.Max();
                if(p.Temperature<=1e-9){int top=sc.Count(x=>x>=max-1e-9);for(int i=0;i<m;i++)if(sc[i]>=max-1e-9)pr[i]+=weight/top;return;}
                double z=0;var e=new double[m];for(int i=0;i<m;i++){e[i]=Math.Exp((sc[i]-max)/p.Temperature);z+=e[i];}
                for(int i=0;i<m;i++)pr[i]+=weight*e[i]/z;
            }
            Mix(true,p.RedZoneAttention);Mix(false,1-p.RedZoneAttention);
            for(int i=0;i<m;i++)pr[i]=(1-p.Epsilon)*pr[i]+p.Epsilon/m;
            return pr;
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
                var res=Evaluate(g,p,options,robust,true);
                res.PerfectWin=Evaluate(g,new PlayerProfile(p.Name,p.MedianSeconds,0,p.Sigma),options,robust,false).Win;
                results.Add(res);
            }
            report.Profiles=results.ToArray();
            return report;
        }

        private static ProfileResult Evaluate(Graph g,PlayerProfile p,TimeAnalysisOptions o,bool[] robust,bool metrics)
        {
            var N=g.N;var L=g.L;int count=N.Count;var order=g.Order;
            var vs=new double[count];var vt=new double[count][];
            var nt=new int[count];
            // Per-node bucket count: (timer + announce) / bucket. 0 is impossible because timer >= 3 s.
            for(int v=0;v<count;v++)if(N[v].Active>=0)
                nt[v]=o.Baseline(N[v].Active)?1:Math.Max(1,(int)Math.Round((L.rivalEvents[N[v].Active].timerSeconds+o.AnnounceSeconds)/o.BucketSeconds));
            var pmfCache=new Dictionary<(int,int),double[]>();
            double[] Pmf(int nValid,int NT)
            {
                if(pmfCache.TryGetValue((nValid,NT),out var r))return r;
                double logM=Math.Log(p.MedianFor(nValid));r=new double[NT+1];double prev=0;
                for(int k=1;k<=NT;k++){double c=k==NT?1:Phi((Math.Log((k+0.5)*o.BucketSeconds)-logM)/p.Sigma);r[k]=c-prev;prev=c;}
                pmfCache[(nValid,NT)]=r;return r;
            }
            bool heuristic=p.Kind==PolicyKind.Heuristic;
            var pi=heuristic?new double[count][]:null;var memo=heuristic?new Dictionary<(int,int,bool),double>():null;
            double[] Pi(int v)=>pi[v]??(pi[v]=HeuristicPolicy(g,v,p,memo));
            double Terminal(int c)=>N[c].S.Outcome==Outcome.Win?1:0;
            double Value(int c)=>N[c].S.Outcome!=Outcome.Playing?Terminal(c):N[c].Active<0?vs[c]:vt[c][0];
            bool SameTimer(int from,int to)
            {
                int k=N[from].Active;
                return k>=0&&N[to].Active==k&&N[from].S.RetargetTurn(k)==N[to].S.RetargetTurn(k)&&
                    N[from].S.Timed[k]==N[to].S.Timed[k];
            }
            double Enter(int c,int a2,int parent)
            {
                var n=N[c];if(n.S.Outcome!=Outcome.Playing)return Terminal(c);
                if(n.Active<0)return vs[c];
                return vt[c][SameTimer(parent,c)?Math.Min(a2,nt[c]):0];
            }
            double Q(int v,int a,int i)
            {
                var n=N[v];
                if(n.Active<0)return Enter(n.C0[i],0,v);
                int NT=nt[v];var pm=Pmf(n.NValid,NT);double q=0,tail=0;
                for(int k=1;k<=NT;k++)
                {
                    if(a+k>=NT){tail+=pm[k];continue;}
                    q+=pm[k]*Enter(n.C0[i],a+k,v);
                }
                if(tail>0)q+=tail*(n.Immediate&&n.FloorNow?Enter(n.Ex,0,v):Enter(n.C1[i],NT,v));
                return q;
            }
            double[] Probs(int v,double[] q)
            {
                if(heuristic)return Pi(v);
                double best=q.Max();int top=q.Count(x=>x>=best-1e-12);var pr=new double[q.Length];
                for(int i=0;i<q.Length;i++)pr[i]=p.Epsilon/q.Length+(q[i]>=best-1e-12?(1-p.Epsilon)/top:0);
                return pr;
            }
            double[] Qs(int v,int a){var n=N[v];var q=new double[n.C0.Length];for(int i=0;i<q.Length;i++)q[i]=Q(v,a,i);return q;}
            double Policy(int v,int a){var q=Qs(v,a);var pr=Probs(v,q);double s=0;for(int i=0;i<q.Length;i++)s+=pr[i]*q[i];return s;}

            for(int idx=count-1;idx>=0;idx--)
            {
                int v=order[idx];var n=N[v];
                if(n.S.Outcome!=Outcome.Playing){vs[v]=Terminal(v);continue;}
                if(n.Active<0){vs[v]=Policy(v,0);continue;}
                vt[v]=new double[nt[v]+1];
                for(int a=nt[v];a>=0;a--)vt[v][a]=Policy(v,a);
            }
            var res=new ProfileResult{Profile=p.Name};
            res.Win=Value(0);
            if(!metrics)return res;
            int ne=(L.rivalEvents??Array.Empty<RivalEvent>()).Length;
            res.Events=new ProfileResult[ne];
            for(int k=0;k<ne;k++)if(RuleEngine.IsTimed(L.rivalEvents[k]))res.Events[k]=new ProfileResult{Profile=p.Name};
            var gm=new double[ne];var gw=new double[ne];var gs=new double[ne];

            // Forward occupancy with a rescue-category flag carried until the threat resolves: the last move that emptied
            // the zone was a Last-Second, Overtime or Last-Turn rescue (or none).
            var ms=new double[count];var mt=new double[count][,];
            if(N[0].Active<0)ms[0]=1;else{mt[0]=new double[nt[0]+1,Flags];mt[0][0,0]=1;res.Activated=1;res.Events[N[0].Active].Activated=1;}
            double grabMass=0,grabWin=0,grabSolv=0;
            int window=(int)Math.Round(o.ClutchWindowSeconds/o.BucketSeconds);
            void Credit1(ProfileResult r,int flag,double w){if(flag==LastSecondFlag)r.LastSecond+=w;else if(flag==OvertimeFlag)r.Overtime+=w;else if(flag==LastTurnFlag)r.LastTurn+=w;}
            void Credit(int k,int flag,double w){Credit1(res,flag,w);Credit1(res.Events[k],flag,w);}
            void Push(int v,int c,int a2,int flag,double w,int moveFlag,bool loss)
            {
                var n=N[v];var cn=N[c];int k=n.Active;var ev=k>=0?res.Events[k]:null;
                bool resolved=k>=0&&(cn.S.Timed==null||cn.S.Timed[k]==RivalStatus.Done);
                if(k>=0&&cn.S.Outcome==Outcome.Win&&!resolved){res.Saved+=w;ev.Saved+=w;Credit(k,moveFlag!=0?moveFlag:flag,w);}
                if(resolved)
                {
                    if(loss)
                    {
                        double win=Value(c),solv=robust[c]?1:0;
                        res.LostToClock+=w;grabMass+=w;grabWin+=w*win;grabSolv+=w*solv;
                        ev.LostToClock+=w;gm[k]+=w;gw[k]+=w*win;gs[k]+=w*solv;
                    }
                    else{res.Saved+=w;ev.Saved+=w;Credit(k,flag,w);}
                }
                // A new timer starts (from no timer, or right after the previous chained one resolved).
                if(cn.Active>=0&&cn.Active!=k){res.Activated+=w;res.Events[cn.Active].Activated+=w;}
                if(cn.S.Outcome!=Outcome.Playing)return;
                if(cn.Active<0){ms[c]+=w;return;}
                bool same=SameTimer(v,c);int a=same?Math.Min(a2,nt[c]):0;int f=same?flag:0;
                if(mt[c]==null)mt[c]=new double[nt[c]+1,Flags];
                mt[c][a,f]+=w;
            }
            foreach(int v in order)
            {
                var n=N[v];if(n.S.Outcome!=Outcome.Playing)continue;
                if(n.Active<0)
                {
                    if(ms[v]==0)continue;var pr=Probs(v,heuristic?null:Qs(v,0));
                    for(int i=0;i<pr.Length;i++)if(pr[i]>0)Push(v,n.C0[i],0,0,ms[v]*pr[i],0,n.Loss0[i]);
                    continue;
                }
                if(mt[v]==null)continue;int NT=nt[v];var pm=Pmf(n.NValid,NT);
                bool choice=n.Savers*2<=n.NValid; // a rescue counts only if at most half of the moves would save
                for(int a=0;a<=NT;a++)
                {
                    double row=0;for(int f=0;f<Flags;f++)row+=mt[v][a,f];
                    if(row==0)continue;
                    var pr=Probs(v,heuristic?null:Qs(v,a));
                    for(int f=0;f<Flags;f++)
                    {
                        double m=mt[v][a,f];if(m==0)continue;
                        for(int k=1;k<=NT;k++)
                        {
                            if(pm[k]==0)continue;
                            bool expired=a+k>=NT;
                            if(expired&&a<NT){res.TimePressure+=m*pm[k];res.Events[n.Active].TimePressure+=m*pm[k];}
                            if(expired&&n.Immediate&&n.FloorNow)
                            {
                                // True timer: the clock runs out mid-thought and the rival acts before any move.
                                Push(v,n.Ex,0,f,m*pm[k],0,n.ExLoss);continue;
                            }
                            for(int i=0;i<pr.Length;i++)
                            {
                                if(pr[i]==0)continue;double w=m*pm[k]*pr[i];
                                int cat=0;
                                if(choice&&n.Zone>0)
                                {
                                    if(o.Baseline(n.Active)){if(n.FloorAfter[i])cat=LastTurnFlag;}
                                    else if(expired)cat=OvertimeFlag;
                                    else if(a+k>=NT-window)cat=LastSecondFlag;
                                }
                                bool empties=n.Zone>0&&n.ZoneAfter[i]==0;
                                int f2=empties?cat:n.ZoneAfter[i]>0?0:f;
                                Push(v,expired?n.C1[i]:n.C0[i],a+k,f2,w,empties||n.Zone==0?0:cat,expired?n.Loss1[i]:n.Loss0[i]);
                            }
                        }
                    }
                }
            }
            if(grabMass>1e-12){res.PostTimeoutRecoverability=grabWin/grabMass;res.PostTimeoutSolvability=grabSolv/grabMass;}
            if(1-grabMass>1e-12)res.WinIfSaved=Math.Max(0,Math.Min(1,(res.Win-grabWin)/(1-grabMass)));
            for(int k=0;k<ne;k++)
            {
                var e=res.Events[k];if(e==null)continue;
                if(gm[k]>1e-12){e.PostTimeoutRecoverability=gw[k]/gm[k];e.PostTimeoutSolvability=gs[k]/gm[k];}
                if(1-gm[k]>1e-12)e.WinIfSaved=Math.Max(0,Math.Min(1,(res.Win-gw[k])/(1-gm[k])));
            }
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
