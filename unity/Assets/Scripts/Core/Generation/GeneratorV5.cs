using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Generator V5 (ĐỀ XUẤT 16/12/2026): co-optimises board, goals, rival and FLASH SALE for one progression slot.
    // Design Intent -> Difficulty Target -> predict the boards the player will have when each wave arrives (exact state
    // graph, weighted by the Casual player model) -> choose wave turn, columns, quantity and items from that forecast ->
    // set the goal from the expected landed supply -> exact three-axis evaluation -> mutate any part (board, goals,
    // rival, sale) and re-evaluate. Deterministic: every choice comes from GenRng(seed); budgets count evaluations.
    public sealed class SlotSpec
    {
        public int Display; public DifficultyClass Target; public V5Intent Intent; public string Tag;
        public bool Rival=true; public bool Timed; public bool Adaptive; public bool MultiRival;
        public int MinWaves=1,MaxWaves=1; public string Overflow;   // null = carry
        public RescueIntent Motif=RescueIntent.Direct; public int Rows=5,Cols=5,Colors=4;
        public int MinMoves=2,MaxMoves=10; public double QualityFloor=45;
        public static double Centre(DifficultyClass c)=>new[]{14.0,42,67,88}[(int)c];
        public string Signature=>(Rival?(MultiRival?"multi-rival":"rival"):"no-rival")+(Timed?"+timer":"")+(Adaptive?"+adaptive":"")+"+sale"+MinWaves+"-"+MaxWaves+(Overflow==SaleRule.Discard?"+discard":"");
    }

    public sealed class ColumnForecast { public int Column; public double Mean; public int Floor; public double[] Space=new double[9]; }
    public sealed class Forecast
    {
        public int Turn; public double Reach, EndedBefore; public bool Complete; public ColumnForecast[] Columns;
        public List<(char[] board,double p)> Boards=new List<(char[],double)>();
    }

    public sealed class V5Candidate
    {
        public Level Level; public V5Report Report; public double Fitness; public string SeedName; public List<string> Design=new List<string>();
        public int Evaluations; public SlotSpec Slot;
    }

    public static class RefillDesigner
    {
        static double Clamp(double x)=>Math.Max(0,Math.Min(1,x));
        public static double[] EfficiencyTarget={.95,.88,.8,.75};
        public static double[] GoalShare={.5,.65,.8,.9};   // share of the expected landed sale item the list asks for

        // The boards the player can have right after move `turn` settles (before the wave due then), weighted by the
        // Casual model. Earlier waves are part of the level; a far dummy wave keeps the list finishable so no path stops
        // early because the shelf alone is short (the dummy never fires before `turn`).
        public static Forecast Predict(Level l,int turn,double[] mix=null,int budget=60000)
        {
            mix=mix??PlayerModels.Casual;
            var twin=TimedRivalDesigner.Clone(l);
            var waves=(twin.saleWaves??Array.Empty<SaleWave>()).Where(w=>w.turn<=turn).ToList();
            var board=string.Concat(twin.board);
            var need=new System.Text.StringBuilder();
            foreach(var g in twin.goals){int have=board.Count(c=>c==g.item[0])+waves.Sum(w=>w.drops.Sum(d=>d.items.Count(c=>c==g.item[0])));for(int k=have;k<g.count&&need.Length<SaleRule.MaxItems;k++)need.Append(g.item[0]);}
            if(need.Length==0)need.Append(twin.goals[0].item[0]);
            waves.Add(new SaleWave{turn=SaleRule.MaxTurn,drops=new[]{new SaleDrop{column=1,items=need.ToString()}}});
            twin.saleWaves=waves.ToArray();twin.saleRescue=null;
            try{RuleEngine.Validate(twin);}catch(ArgumentException){return null;}
            if(RuleEngine.Start(twin).Outcome!=Outcome.Playing)return null;
            var g2=ExperienceGraph.Build(twin,budget,TimingPolicy.Expired,turn);
            var pol=g2.Policies(mix);var occ=g2.Occupancy(pol);
            var f=new Forecast{Turn=turn,Complete=g2.Complete,Columns=Enumerable.Range(0,l.columns).Select(c=>new ColumnForecast{Column=c+1,Floor=int.MaxValue}).ToArray()};
            for(int k=0;k<g2.Nodes.Count;k++)
            {
                var n=g2.Nodes[k];if(occ[k]==0)continue;
                if(n.S.Outcome!=Outcome.Playing){if(n.S.Turn<=turn)f.EndedBefore+=occ[k];continue;}
                if(n.S.Turn!=turn)continue;
                f.Reach+=occ[k];var b=n.S.Board.ToCharArray();f.Boards.Add((b,occ[k]));
                for(int c=0;c<l.columns;c++)
                {
                    int s=0;while(s<l.rows&&b[s*l.columns+c]=='.')s++;
                    f.Columns[c].Space[Math.Min(8,s)]+=occ[k];f.Columns[c].Floor=Math.Min(f.Columns[c].Floor,s);
                }
            }
            if(f.Reach<=0)return f;
            foreach(var c in f.Columns){for(int s=0;s<9;s++)c.Space[s]/=f.Reach;c.Mean=Enumerable.Range(0,9).Sum(s=>s*c.Space[s]);if(c.Floor==int.MaxValue)c.Floor=0;}
            f.Boards=f.Boards.OrderByDescending(x=>x.p).Take(40).ToList();
            double tot=f.Boards.Sum(x=>x.p);f.Boards=f.Boards.Select(x=>(x.board,x.p/tot)).ToList();
            return f;
        }

        // Largest drop whose expected landed share stays at or above the target (space distribution of the column).
        public static int Quantity(ColumnForecast c,double target,int max)
        {
            int best=0;
            for(int q=1;q<=max;q++){double landed=Enumerable.Range(0,9).Sum(s=>c.Space[s]*Math.Min(s,q));if(landed/q>=target)best=q;}
            return best;
        }

        // Restock outcome of one drop over the forecast boards: P(the landed items match at once), expected landed goal items.
        public static (double cascade,double goal,double landed) Simulate(Level l,Forecast f,int column,string items,char goalItem)
        {
            double cascade=0,goal=0,landed=0;int C=l.columns;
            foreach(var (board,p) in f.Boards)
            {
                var b=(char[])board.Clone();int c=column-1;int empty=0;while(empty<l.rows&&b[empty*C+c]=='.')empty++;
                int n=Math.Min(empty,items.Length);
                for(int k=0;k<n;k++){b[(empty-1-k)*C+c]=items[k];if(items[k]==goalItem)goal+=p;}
                landed+=p*n;
                if(n>0&&RuleEngine.Matches(b,l.rows,C).Length>0)cascade+=p;
            }
            return (cascade,goal,landed);
        }

        static double CascadeTarget(SlotSpec s)
        {
            switch(s.Intent)
            {
                case V5Intent.IntroSale:case V5Intent.Satisfaction:case V5Intent.Relief:case V5Intent.Release:case V5Intent.Reward:return .9;
                default:return new[]{.75,.55,.4,.35}[(int)s.Target];
            }
        }
        static (int lo,int hi,int pref) TurnWindow(Level l,SlotSpec s)
        {
            int due=(l.rivalEvents??Array.Empty<RivalEvent>()).Where(e=>!RuleEngine.IsTimed(e)||true).Select(e=>e.triggerTurn+Math.Max(1,e.countdown)).DefaultIfEmpty(3).Min();
            switch(s.Intent)
            {
                case V5Intent.IntroSale:case V5Intent.Satisfaction:case V5Intent.Relief:case V5Intent.Release:case V5Intent.Reward:return (1,3,2);
                case V5Intent.Preparation:return (2,5,3);
                case V5Intent.Comeback:return (Math.Max(1,due),due+2,due+1);
                case V5Intent.Competition:return (Math.Max(1,due-1),due+1,due);
                case V5Intent.Clutch:case V5Intent.Climax:case V5Intent.Achievement:return (2,5,3);
                default:return (1,4,2);
            }
        }

        // Designs the waves and the sale item's goal on the current board. Returns null when no column can take a drop.
        public static Level Design(Level seed,SlotSpec s,GenRng rng,List<string> why)
        {
            var l=TimedRivalDesigner.Clone(seed);
            l.saleWaves=null;l.saleOverflow=null;l.saleVisibility=null;l.saleRescue=null;l.expectedSolution=Array.Empty<Move>();l.verification=null;
            var board=string.Concat(l.board);
            var rival=(l.rivalEvents??Array.Empty<RivalEvent>()).FirstOrDefault();
            char item=rival!=null&&(s.Intent==V5Intent.Competition||s.Intent==V5Intent.Comeback||s.Intent==V5Intent.Clutch)&&l.goals.Any(g=>g.item==rival.target)?rival.target[0]
                :l.goals.OrderByDescending(g=>g.count).ThenBy(g=>g.item).Skip(l.goals.Length>1?rng.Int(2):0).First().item[0];
            var goal=l.goals.First(g=>g.item[0]==item);
            int shelf=board.Count(c=>c==item);
            goal.count=Math.Max(goal.count,shelf)+1;   // provisional: the forecast needs a list that a restock completes
            string pal=new string(board.Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray());
            var zoneCols=new HashSet<int>((l.rivalEvents??Array.Empty<RivalEvent>()).SelectMany(e=>e.zone.Select(z=>z.column)));
            int waves=s.MinWaves+rng.Int(s.MaxWaves-s.MinWaves+1);
            var (lo,hi,pref)=TurnWindow(l,s);
            var list=new List<SaleWave>();double expectedGoal=0;int prev=0;
            for(int w=0;w<waves;w++)
            {
                int wlo=w==0?lo:prev+2,whi=w==0?hi:prev+3,wpref=w==0?pref:prev+2+rng.Int(2);
                goal.count=shelf+list.Sum(x=>x.drops.Sum(d=>d.items.Count(c=>c==item)))+1;   // the forecast must not end on earlier restock
                Forecast best=null;double bestU=double.MinValue;
                for(int t=Math.Max(1,wlo);t<=Math.Min(SaleRule.MaxTurn-1,whi);t++)
                {
                    l.saleWaves=list.Count==0?null:list.ToArray();
                    var f=Predict(l,t);if(f==null||f.Reach<(w==0?.85:.75))continue;
                    double space=f.Columns.Max(c=>c.Mean);
                    double u=f.Reach*2+Math.Min(space,4)*.5-Math.Abs(t-wpref)*.6+rng.Int(100)*.001;
                    if(u>bestU){bestU=u;best=f;}
                }
                if(best==null)break;
                var ranked=best.Columns.Where(c=>c.Mean>=.8).OrderByDescending(c=>c.Mean+(s.Intent==V5Intent.Competition&&zoneCols.Contains(c.Column)?1.5:0)
                    -((s.Intent==V5Intent.GravityRescue||s.Intent==V5Intent.Comeback)&&zoneCols.Contains(c.Column)?1:0)+rng.Int(100)*.002).ToList();
                if(ranked.Count==0)break;
                int cols=s.Intent==V5Intent.IntroSale?1:s.Intent==V5Intent.Satisfaction||s.Intent==V5Intent.Climax?Math.Min(2,ranked.Count):1+rng.Int(Math.Min(2,ranked.Count));
                double eff=s.Intent==V5Intent.Preparation?.65:s.Intent==V5Intent.Comeback?.75:EfficiencyTarget[(int)s.Target];
                var drops=new List<SaleDrop>();
                foreach(var c in ranked.Take(cols))
                {
                    int max=s.Intent==V5Intent.IntroSale?4:6;
                    int q=Quantity(c,eff,max);if(q<1)continue;
                    if(s.Intent==V5Intent.Preparation&&q<max)q++;   // more than fits unless the player clears the column first
                    // Item candidates: runs of the sale item, helpers from the board around it.
                    var cands=new List<string>();
                    for(int k=0;k<10;k++)
                    {
                        var x=new char[q];double share=k==0?1:(s.Intent==V5Intent.Comeback?.6:.35)+.1*rng.Int(6);
                        for(int i=0;i<q;i++)x[i]=rng.Int(100)<share*100?item:pal[rng.Int(pal.Length)];
                        cands.Add(new string(x));
                    }
                    double target=CascadeTarget(s);string pick=null;double pickScore=double.MinValue;(double cascade,double goal,double landed) pickSim=default;
                    foreach(var x in cands.Distinct())
                    {
                        var sim=Simulate(l,best,c.Column,x,item);
                        double score=-2*Math.Abs(sim.cascade-target)+Clamp(sim.goal/Math.Max(1,q))+rng.Int(100)*.001;
                        if(score>pickScore){pickScore=score;pick=x;pickSim=sim;}
                    }
                    drops.Add(new SaleDrop{column=c.Column,items=pick});expectedGoal+=pickSim.goal;
                    why?.Add($"W{w+1} T{best.Turn} c{c.Column}: forecast space mean {c.Mean.ToString("0.0",CultureInfo.InvariantCulture)} floor {c.Floor}, drop {q} \"{pick}\" -> landed {pickSim.landed.ToString("0.0",CultureInfo.InvariantCulture)}, goal items {pickSim.goal.ToString("0.0",CultureInfo.InvariantCulture)}, instant match {Math.Round(pickSim.cascade*100)}% (reach {Math.Round(best.Reach*100)}%)");
                }
                if(drops.Count==0)break;
                list.Add(new SaleWave{turn=best.Turn,drops=drops.OrderBy(d=>d.column).ToArray()});prev=best.Turn;
            }
            if(list.Count<s.MinWaves)return null;
            l.saleWaves=list.ToArray();
            if(s.Overflow==SaleRule.Discard)l.saleOverflow=SaleRule.Discard;
            int supply=list.Sum(w=>w.drops.Sum(d=>d.items.Count(c=>c==item)));
            double goalShare=s.Intent==V5Intent.Comeback?.45:GoalShare[(int)s.Target];   // comeback: the restock must cover a loss
            int extra=Math.Max(1,(int)Math.Round(expectedGoal*goalShare));
            goal.count=shelf+Math.Min(supply,extra);
            if(supply<1)return null;
            why?.Add($"goal {item}x{goal.count}: shelf {shelf} + {goal.count-shelf} of the {supply} restocked (expected landed {expectedGoal.ToString("0.0",CultureInfo.InvariantCulture)}), so every win needs real restock");
            return l;
        }
    }

    public static class GeneratorV5
    {
        static double Penalty(V5Report r,SlotSpec s)
        {
            if(!r.Complete)return 1e6;
            if(r.Solver!="solvable")return 5e5;
            double p=0;
            foreach(var f in r.HardFails)p+=f.StartsWith("difficulty")?0:1000;
            p+=300*r.IntentFails.Count;
            p+=4*Math.Abs(r.Difficulty-SlotSpec.Centre(s.Target));
            if(r.Measured!=s.Target)p+=150;
            if(r.MinMoves<s.MinMoves||r.MinMoves>s.MaxMoves)p+=200;
            p+=Math.Max(0,s.QualityFloor-r.Quality)*6;
            p-=r.Quality;
            return p;
        }
        public static bool Accept(V5Report r,SlotSpec s)=>r.Pass&&r.Quality>=s.QualityFloor&&r.MinMoves>=s.MinMoves&&r.MinMoves<=s.MaxMoves;

        // Mechanics of the slot applied to a seed (rival stripped, timer or adaptive zone set) before the sale design.
        public static Level Fit(Level seed,SlotSpec s)
        {
            var l=TimedRivalDesigner.Clone(seed);
            if(!s.Rival)l.rivalEvents=new RivalEvent[0];
            else
            {
                if(l.rivalEvents.Length==0)return null;
                if(!s.MultiRival&&l.rivalEvents.Length>1)l.rivalEvents=new[]{l.rivalEvents[0]};
                if(s.MultiRival&&l.rivalEvents.Length<2)return null;
                foreach(var e in l.rivalEvents)
                {
                    if(e.mode==RivalMode.Triggered){e.mode=RivalMode.Time;e.activateItem=null;e.activateCount=0;}
                    if(s.Timed&&!RuleEngine.IsTimed(e)){e.mode=RivalMode.Time;e.expiry=RivalMode.NextMove;e.timerSeconds=10;}
                    if(!s.Timed&&RuleEngine.IsTimed(e)){e.mode=null;e.expiry=null;e.timerSeconds=0;e.previousTimerSeconds=0;e.countdown=Math.Max(1,e.countdown);}
                    if(s.Timed&&RuleEngine.IsImmediate(e)){e.expiry=RivalMode.NextMove;e.countdown=Math.Max(1,e.countdown);}
                    e.legacyZone=null;e.previousZone=null;
                    if(!s.Adaptive&&RuleEngine.IsAdaptive(e)){e.zoneMode=null;e.altZone=null;}
                }
                if(s.Adaptive&&!l.rivalEvents.Any(RuleEngine.IsAdaptive)){l.rivalEvents[0].zoneMode=ZoneMode.Replenish;l.rivalEvents[0].altZone=null;}
            }
            l.saleWaves=null;l.saleOverflow=null;l.saleVisibility=null;l.saleRescue=null;
            try{RuleEngine.Validate(l);}catch(ArgumentException){return null;}
            return l;
        }

        // One co-optimisation step on any part of the level.
        public static Level Mutate(Level cur,SlotSpec s,GenRng rng,List<string> why)
        {
            var l=TimedRivalDesigner.Clone(cur);int R=l.rows,C=l.columns;var b=string.Concat(l.board).ToCharArray();
            string pal=new string(b.Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray());
            int op=rng.Int(10);
            switch(op)
            {
                case 0:case 1:   // board: recolour or swap (stable, no initial match)
                {
                    for(int t=0;t<20;t++)
                    {
                        var x=(char[])b.Clone();int i=rng.Int(x.Length);if(x[i]=='.')continue;
                        if(op==0)x[i]=pal[rng.Int(pal.Length)];else{int j=rng.Int(x.Length);if(x[j]=='.')continue;var y=x[i];x[i]=x[j];x[j]=y;}
                        if(RuleEngine.Matches(x,R,C).Length>0)continue;b=x;why?.Add("board cell change");break;
                    }
                    break;
                }
                case 2:  // board headroom: remove a column's top item, or put one back
                {
                    int c=rng.Int(C);int top=0;while(top<R&&b[top*C+c]=='.')top++;
                    if(rng.Int(2)==0&&top<R-2){b[top*C+c]='.';why?.Add("headroom c"+(c+1));}
                    else if(top>0){var x=(char[])b.Clone();x[(top-1)*C+c]=pal[rng.Int(pal.Length)];if(RuleEngine.Matches(x,R,C).Length==0){b=x;why?.Add("restore c"+(c+1));}}
                    break;
                }
                case 3:  // goal count
                {
                    var g=l.goals[rng.Int(l.goals.Length)];g.count=Math.Max(1,g.count+(rng.Int(2)==0?-1:1));why?.Add("goal "+g.item+"->"+g.count);break;
                }
                case 4:  // second goal on/off
                {
                    if(l.goals.Length>1&&rng.Int(2)==0){var keep=l.goals.OrderByDescending(g=>g.count).First();l.goals=new[]{keep};why?.Add("single goal");}
                    else
                    {
                        var opts=b.Where(c=>c!='.'&&l.goals.All(g=>g.item[0]!=c)).GroupBy(c=>c).Where(g=>g.Count()>=3).ToList();
                        if(opts.Count>0){var o=opts[rng.Int(opts.Count)];l.goals=l.goals.Concat(new[]{new Goal{item=o.Key.ToString(),count=3+rng.Int(Math.Max(1,o.Count()-2))}}).ToArray();why?.Add("second goal "+o.Key);}
                    }
                    break;
                }
                case 5:  // rival timing / zone
                {
                    if(l.rivalEvents.Length==0)break;var e=l.rivalEvents[rng.Int(l.rivalEvents.Length)];
                    int k=rng.Int(3);
                    if(k==0){e.countdown=Math.Max(RuleEngine.IsTimed(e)?1:1,e.countdown+(rng.Int(2)==0?-1:1));why?.Add("rival countdown "+e.countdown);}
                    else if(k==1&&e.after==0){e.triggerTurn=Math.Max(0,e.triggerTurn+(rng.Int(2)==0?-1:1));why?.Add("rival trigger "+e.triggerTurn);}
                    else
                    {
                        int dr=rng.Int(3)-1,dc=rng.Int(3)-1;
                        if(e.zone.All(z=>z.row+dr>=1&&z.row+dr<=R&&z.column+dc>=1&&z.column+dc<=C)){e.zone=e.zone.Select(z=>new Cell{row=z.row+dr,column=z.column+dc}).ToArray();why?.Add("zone shift");}
                        if(e.altZone!=null&&e.altZone.Length>0&&!e.altZone.All(z=>z.row>=1&&z.row<=R))e.altZone=null;
                    }
                    break;
                }
                case 6:case 7:  // sale wave tweak
                {
                    if(!RuleEngine.HasSale(l))break;var w=l.saleWaves[rng.Int(l.saleWaves.Length)];int idx=Array.IndexOf(l.saleWaves,w);
                    int k=rng.Int(4);var d=w.drops[rng.Int(w.drops.Length)];
                    if(k==0){int lo=idx==0?1:l.saleWaves[idx-1].turn+1,hi=idx==l.saleWaves.Length-1?SaleRule.MaxTurn-1:l.saleWaves[idx+1].turn-1;w.turn=Math.Max(lo,Math.Min(hi,w.turn+(rng.Int(2)==0?-1:1)));why?.Add("wave turn "+w.turn);}
                    else if(k==1){var x=d.items.ToCharArray();x[rng.Int(x.Length)]=pal[rng.Int(pal.Length)];d.items=new string(x);why?.Add("wave item");}
                    else if(k==2){var free=Enumerable.Range(1,C).Where(c=>w.drops.All(o=>o.column!=c)).ToList();if(free.Count>0){d.column=free[rng.Int(free.Count)];w.drops=w.drops.OrderBy(o=>o.column).ToArray();why?.Add("wave column");}}
                    else{var x=d.items.ToList();if(x.Count>1&&rng.Int(2)==0)x.RemoveAt(rng.Int(x.Count));else if(x.Count<8)x.Insert(rng.Int(x.Count+1),pal[rng.Int(pal.Length)]);d.items=new string(x.ToArray());why?.Add("wave size "+d.items.Length);}
                    break;
                }
                default:  // re-plan the sale on the current board from a fresh forecast
                {
                    l.board=GenBoard.Rows(b,R,C);
                    var r=RefillDesigner.Design(l,s,rng,why);if(r!=null)return r;break;
                }
            }
            l.board=GenBoard.Rows(b,R,C);
            if(!s.Rival&&l.rivalEvents.Length>0)l.rivalEvents=new RivalEvent[0];
            return l;
        }

        static V5Report Eval(Level l,SlotSpec s,int budget)=>LevelEvaluator.Evaluate(l,s.Intent,s.Target,s.Display,budget,false);
        static bool Valid(Level l)
        {
            try{RuleEngine.Validate(l);}catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}
            return RuleEngine.Start(l).Outcome==Outcome.Playing;
        }

        // Seeds: authored levels (kept as starting points, never edited in place) and fresh motif boards.
        public static List<V5Candidate> Search(SlotSpec s,IList<Level> seeds,ulong seed,int evaluations,int want,Action<string> log=null,
            Func<Level,bool> fresh=null,int stateBudget=60000,int climb=40)
        {
            var rng=new GenRng(GenRng.Mix(seed,"v5/"+s.Display+"/"+s.Intent+"/"+s.Target));
            var found=new List<V5Candidate>();var seen=new HashSet<string>();var causes=new Dictionary<string,int>();
            int evals=0,seedIx=0;V5Candidate closest=null;
            var pool=(seeds??new List<Level>()).Select(x=>Fit(x,s)).Where(x=>x!=null&&(s.Rows==0||x.rows==s.Rows&&x.columns==s.Cols)).ToList();
            while(evals<evaluations&&found.Count<want)
            {
                Level start;string name;
                if(pool.Count>0&&(seedIx<pool.Count*2||rng.Int(3)>0)){start=pool[seedIx%pool.Count];name="seed L"+start.id;seedIx++;}
                else
                {
                    int fr=s.Rows>0?s.Rows:5+rng.Int(2),fc=s.Cols>0?s.Cols:5;
                    var spec=GenSpec.For(s.Rival?(s.Motif==RescueIntent.FlashSale||s.Motif==RescueIntent.Relax?RescueIntent.Direct:s.Motif):RescueIntent.Relax);spec.Rows=fr;spec.Cols=fc;spec.Colors=s.Colors;spec.Event=s.Rival;
                    if(spec.ZoneW>s.Cols)spec.ZoneW=s.Cols;
                    Level p=null;try{p=MotifMethod.Propose(spec,rng);}catch(Exception){}
                    if(p==null){evals++;continue;}
                    // Headroom so the first wave has guaranteed space.
                    var b=string.Concat(p.board).ToCharArray();int cols=1+rng.Int(2);
                    foreach(int c in Enumerable.Range(0,fc).OrderBy(_=>rng.Next()).Take(cols)){int h=1+rng.Int(2);for(int r=0;r<h;r++)b[r*fc+c]='.';}
                    p.board=GenBoard.Rows(b,fr,fc);p.id=990;
                    start=Fit(p,s);name="fresh "+s.Motif;if(start==null){evals++;continue;}
                }
                var why=new List<string>{"start: "+name};
                var cur=RefillDesigner.Design(start,s,rng,why);evals++;
                if(cur==null||!Valid(cur)){causes["sale-design-failed"]=causes.TryGetValue("sale-design-failed",out int z)?z+1:1;continue;}
                var rep=Eval(cur,s,stateBudget);double pen=Penalty(rep,s);
                var curWhy=new List<string>(why);
                for(int step=0;step<climb&&evals<evaluations;step++)
                {
                    if(Accept(rep,s))break;
                    var mwhy=new List<string>();
                    var m=Mutate(cur,s,rng,mwhy);evals++;
                    if(!Valid(m))continue;
                    var mr=Eval(m,s,stateBudget);double mp=Penalty(mr,s);
                    if(mp<=pen){cur=m;rep=mr;pen=mp;curWhy.AddRange(mwhy);}
                }
                foreach(var f in rep.HardFails.Concat(rep.IntentFails)){string key=f.Split(' ')[0];causes[key]=causes.TryGetValue(key,out int n)?n+1:1;}
                if(rep.Quality<s.QualityFloor){causes["quality<"+s.QualityFloor]=causes.TryGetValue("quality<"+s.QualityFloor,out int q)?q+1:1;}
                var cand=new V5Candidate{Level=cur,Report=rep,Fitness=pen,SeedName=name,Design=curWhy,Evaluations=evals,Slot=s};
                if(closest==null||pen<closest.Fitness)closest=cand;
                if(!Accept(rep,s))continue;
                string fp=LevelGenerator.CanonicalFingerprint(cur);
                if(!seen.Add(fp)||(fresh!=null&&!fresh(cur))){causes["duplicate"]=causes.TryGetValue("duplicate",out int d)?d+1:1;continue;}
                found.Add(cand);
                log?.Invoke($"  accepted {name} after {evals} evaluations: D{rep.Difficulty:0.0} Q{rep.Quality:0.0} T{rep.Tension:0.0}");
            }
            if(log!=null)
            {
                log($"  slot #{s.Display} {s.Target} {s.Intent}: {found.Count}/{want} after {evals} evaluations");
                if(found.Count<want&&closest!=null)log("  closest: "+closest.SeedName+" D"+closest.Report.Difficulty.ToString("0.0",CultureInfo.InvariantCulture)+" Q"+closest.Report.Quality.ToString("0.0",CultureInfo.InvariantCulture)+" fails "+string.Join("; ",closest.Report.HardFails.Concat(closest.Report.IntentFails)));
                log("  rejection causes: "+string.Join(", ",causes.OrderByDescending(k=>k.Value).Select(k=>k.Key+" x"+k.Value)));
            }
            Rejections=causes;Closest=closest;
            return found;
        }
        [ThreadStatic] public static Dictionary<string,int> Rejections; [ThreadStatic] public static V5Candidate Closest;
    }
}
