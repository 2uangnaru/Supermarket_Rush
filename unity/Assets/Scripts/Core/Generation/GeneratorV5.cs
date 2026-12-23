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
        // V5.1: Cycles = at least this many rival events, extra ones chained (after/rest) on the same shelf so an adaptive
        // zone can move once its cells are SOLD OUT; MixTimed = first event by turns, the chained ones on a Hybrid timer.
        public int Cycles; public bool MixTimed;
        // V5.1 guided generation: share of starts that are fresh motif boards (0 = seeds first, as V5.0).
        public double FreshShare;
        public int MinWaves=1,MaxWaves=1; public string Overflow;   // null = carry
        public RescueIntent Motif=RescueIntent.Direct; public int Rows=5,Cols=5,Colors=4;
        public int MinMoves=2,MaxMoves=10; public double QualityFloor=45;
        // V5.2 pacing: Casual win window inside the class band (e.g. a gentle first Hard: casual=0.45). Default = the band.
        public double CasualMin=0,CasualMax=1;
        // Fresh Market (ĐỀ XUẤT 22/12/2026): items shown in this slot, one per generator colour in palette order (e.g. "TMEO"
        // shows broccoli where the generator used cheese). null = the generator palette. Rules are blind to item identity,
        // so the search runs on the palette and accepted levels are renamed (ItemPlanner.Relabel); figures do not change.
        // ItemDirector.Auto = the Item Director chooses them from ItemHistory, the approved levels before this one.
        public string Items; public IList<ItemLevel> ItemHistory; public ulong ItemSeed=1;
        // Journey slots (ĐỀ XUẤT 23/12/2026, JourneyPlanner): layered starts (GoalKinds Shopping List lines on a Colors-kind board)
        // and depth targets measured on Casual play. Length only counts when it is made of decisions, so the move window is
        // paired with a floor of decision moves and moves after the first refill, and a ceiling of idle moves and dead boards.
        public bool Layered; public int GoalKinds=2;
        // Intents that serve the same beat: a draft that passes every gate but its own intent is measured against these too.
        public V5Intent[] AltIntents=Array.Empty<V5Intent>();
        public SlotSpec With(V5Intent i){var s=(SlotSpec)MemberwiseClone();s.Intent=i;return s;}
        public double MovesLo=0,MovesHi=99,DecisionMin=0,PostSaleMin=0,DeadMax=1,IdleMax=1;
        public bool DepthOk(V5Report r)
        {
            var c=r.Charge;if(!Layered)return true;
            return c!=null&&r.Waves.Length>=MinWaves&&r.Waves.Length<=MaxWaves&&c.ExpectedMoves>=MovesLo&&c.ExpectedMoves<=MovesHi&&c.DecisionMoves>=DecisionMin&&c.PostSaleMoves>=PostSaleMin&&c.DeadlockRate<=DeadMax&&c.IdleShare<=IdleMax;
        }
        public double DepthGap(V5Report r)
        {
            var c=r.Charge;if(!Layered||c==null)return 0;
            return Math.Abs(r.Waves.Length-Math.Min(MaxWaves,Math.Max(MinWaves,r.Waves.Length)))+Math.Max(0,MovesLo-c.ExpectedMoves)+Math.Max(0,c.ExpectedMoves-MovesHi)+Math.Max(0,DecisionMin-c.DecisionMoves)+Math.Max(0,PostSaleMin-c.PostSaleMoves)
                +5*Math.Max(0,c.DeadlockRate-DeadMax)+3*Math.Max(0,c.IdleShare-IdleMax);
        }
        public static double Centre(DifficultyClass c)=>(V5Config.V51?new[]{28.0,55,69,85}:new[]{14.0,42,67,88})[(int)c];
        public string Signature=>(Rival?(MultiRival?"multi-rival":"rival"):"no-rival")+(Timed?"+timer":"")+(Adaptive?"+adaptive":"")+"+sale"+MinWaves+"-"+MaxWaves+(Cycles>1?"+cycles"+Cycles:"")+(MixTimed?"+mixtimed":"")+(FreshShare>0?"+fresh":"")+(Overflow==SaleRule.Discard?"+discard":"")+(CasualMin>0||CasualMax<1?"+casual"+CasualMin.ToString("0.00",CultureInfo.InvariantCulture)+"-"+CasualMax.ToString("0.00",CultureInfo.InvariantCulture):"");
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

        // Boards at the first crossing of cumulative charge `turn`, after Rival, before the proposed wave.
        // Earlier waves are part of the level; a far dummy wave keeps the list finishable so no path stops
        // early because the shelf alone is short (the dummy never fires before `turn`).
        public static Forecast Predict(Level l,int turn,double[] mix=null,int budget=60000)
        {
            mix=mix??PlayerModels.Casual;
            var twin=TimedRivalDesigner.Clone(l);
            var waves=(twin.saleWaves??Array.Empty<SaleWave>()).Where(w=>w.turn<turn).ToList();
            var board=string.Concat(twin.board);
            var need=new System.Text.StringBuilder();
            foreach(var g in twin.goals){int have=board.Count(c=>c==g.item[0])+waves.Sum(w=>w.drops.Sum(d=>d.items.Count(c=>c==g.item[0])));for(int k=have;k<g.count&&need.Length<SaleRule.MaxItems;k++)need.Append(g.item[0]);}
            if(need.Length==0)need.Append(twin.goals[0].item[0]);
            waves.Add(new SaleWave{turn=SaleRule.MaxTurn,drops=new[]{new SaleDrop{column=1,items=need.ToString()}}});
            twin.saleWaves=waves.ToArray();twin.saleRescue=null;
            try{RuleEngine.Validate(twin);}catch(ArgumentException){return null;}
            if(RuleEngine.Start(twin).Outcome!=Outcome.Playing)return null;
            var g2=ExperienceGraph.Build(twin,budget,TimingPolicy.Expired,maxCharge:turn);
            var pol=g2.Policies(mix);var occ=g2.Occupancy(pol);
            var f=new Forecast{Turn=turn,Complete=g2.Complete,Columns=Enumerable.Range(0,l.columns).Select(c=>new ColumnForecast{Column=c+1,Floor=int.MaxValue}).ToArray()};
            for(int k=0;k<g2.Nodes.Count;k++)
            {
                var n=g2.Nodes[k];if(occ[k]==0)continue;
                // A dead board at the threshold can still receive this refill before the verdict.
                if(n.S.Outcome==Outcome.Win||ExperienceGraph.CumulativeCharge(twin,n.S)<turn)
                {
                    if(n.S.Outcome!=Outcome.Playing)f.EndedBefore+=occ[k];
                    continue;
                }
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
                case V5Intent.Preparation:return V5Config.V51?(1,4,2):(2,5,3);
                case V5Intent.Comeback:return (Math.Max(1,due),due+2,due+1);
                case V5Intent.Competition:return (Math.Max(1,due-1),due+1,due);
                case V5Intent.Clutch:case V5Intent.Climax:case V5Intent.Achievement:return (2,5,3);
                default:return (1,4,2);
            }
        }

        // Designs the waves and the sale item's goal on the current board. Returns null when no column can take a drop.
        [ThreadStatic] public static string LastFailure;   // why the last Design returned null (search statistics)
        public static Level Design(Level seed,SlotSpec s,GenRng rng,List<string> why)
        {
            LastFailure=null;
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
            var list=new List<SaleWave>();double expectedGoal=0;int prev=0;var waveGoal=new List<double>();
            for(int w=0;w<waves;w++)
            {
                // V5.1: a later wave may follow the next move (small boards run out of moves before prev+2).
                int gap=V5Config.V51?1:2;
                int wlo=w==0?lo:prev+gap,whi=w==0?hi:prev+3,wpref=w==0?pref:prev+gap+rng.Int(2);
                goal.count=shelf+list.Sum(x=>x.drops.Sum(d=>d.items.Count(c=>c==item)))+1;   // the forecast must not end on earlier restock
                Forecast best=null;double bestU=double.MinValue;double bestReach=0;
                // Journey: forecasts are the slowest step of the search, so only the preferred threshold and a neighbour are tried;
                // the climb moves the threshold later with exact evaluations.
                int alt=s.Layered?wpref+(rng.Int(2)==0?-1:1):0;
                for(int t=Math.Max(1,wlo);t<=Math.Min(SaleRule.MaxTurn-1,whi);t++)
                {
                    if(s.Layered&&t!=wpref&&t!=alt)continue;
                    l.saleWaves=list.Count==0?null:list.ToArray();
                    var f=Predict(l,t,null,s.Layered?2500:60000);if(f!=null&&s.Layered&&!f.Complete)f=null;if(f!=null)bestReach=Math.Max(bestReach,f.Reach);if(f==null||f.Reach<(w==0?.85:V5Config.V51?.6:.75))continue;
                    double space=f.Columns.Max(c=>c.Mean);
                    double u=f.Reach*2+Math.Min(space,4)*.5-Math.Abs(t-wpref)*.6+rng.Int(100)*.001;
                    if(u>bestU){bestU=u;best=f;}
                }
                if(best==null){LastFailure="w"+(w+1)+"-reach<"+(w==0?"85":V5Config.V51?"60":"75")+(bestReach<.5?" (<50%)":"");break;}
                var ranked=best.Columns.Where(c=>c.Mean>=.8).OrderByDescending(c=>c.Mean+(s.Intent==V5Intent.Competition&&zoneCols.Contains(c.Column)?1.5:0)
                    -((s.Intent==V5Intent.GravityRescue||s.Intent==V5Intent.Comeback)&&zoneCols.Contains(c.Column)?1:0)+rng.Int(100)*.002).ToList();
                if(ranked.Count==0){LastFailure="w"+(w+1)+"-no-space";break;}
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
                if(drops.Count==0){LastFailure="w"+(w+1)+"-no-drop";break;}
                list.Add(new SaleWave{turn=best.Turn,drops=drops.OrderBy(d=>d.column).ToArray()});prev=best.Turn;waveGoal.Add(expectedGoal-waveGoal.Sum());
            }
            if(list.Count<s.MinWaves){LastFailure=LastFailure??"too-few-waves";return null;}
            l.saleWaves=list.ToArray();
            if(s.Overflow==SaleRule.Discard)l.saleOverflow=SaleRule.Discard;
            int supply=list.Sum(w=>w.drops.Sum(d=>d.items.Count(c=>c==item)));
            double goalShare=s.Intent==V5Intent.Comeback?.45:GoalShare[(int)s.Target];   // comeback: the restock must cover a loss
            int extra=Math.Max(1,(int)Math.Round(expectedGoal*goalShare));
            // V5.1 multi-wave: every wave has a role on the winning path, so the list needs most of what the earlier waves bring
            // plus part of the last one (otherwise the game ends before the last wave and it is dead weight).
            if(V5Config.V51&&list.Count>=2)extra=Math.Max(1,(int)Math.Floor(waveGoal.Take(list.Count-1).Sum()*.8))+Math.Max(1,(int)Math.Round(waveGoal[list.Count-1]*goalShare));
            goal.count=shelf+Math.Min(supply,extra);
            if(supply<1){LastFailure="no-goal-supply";return null;}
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
            if(s.Layered)return LayeredPenalty(r,s);
            double p=0;
            foreach(var f in r.HardFails)p+=f.StartsWith("difficulty")?0:1000;
            p+=300*r.IntentFails.Count;
            p+=4*Math.Abs(r.Difficulty-SlotSpec.Centre(s.Target));
            if(r.Measured!=s.Target)p+=150;
            // V5.1: the behaviour band (Casual win) is half of the class, so steer it too.
            if(V5Config.V51){int t=(int)s.Target;double lo=Math.Max(s.CasualMin,V5Config.CasualWinFloor[t]),hi=Math.Min(s.CasualMax+.001,t==0?1.01:V5Config.CasualWinFloor[t-1]);p+=400*(Math.Max(0,lo-r.CasualWin)+Math.Max(0,r.CasualWin-hi));}
            if(r.MinMoves<s.MinMoves||r.MinMoves>s.MaxMoves)p+=200;
            p+=Math.Max(0,s.QualityFloor-r.Quality)*6;
            // V5.1: prefer refills that still land after a mistake (an announced wave landing nothing on a losing path).
            if(V5Config.V51)p+=100*r.EmptyWaveLossShare+200*r.EmptyWaveExposure;
            p+=150*s.DepthGap(r);
            p-=r.Quality;
            return p;
        }
        // Journey search (ĐỀ XUẤT 23/12/2026): the gates are exactly those of LevelEvaluator; a failed one costs a fixed step plus its
        // distance to the threshold, so the climb knows which way is better. Accept() still requires every gate to pass.
        static double LayeredPenalty(V5Report r,SlotSpec s)
        {
            int t=(int)s.Target;double Below(double v,double floor)=>Math.Max(0,floor-v);double Above(double v,double top)=>Math.Max(0,v-top);var c=r.Charge;
            double p=120*r.HardFails.Count(f=>!f.StartsWith("difficulty"))+120*r.IntentFails.Count+(r.Measured!=s.Target?120:0);
            double lo=Math.Max(s.CasualMin,V5Config.CasualWinFloor[t]),hi=Math.Min(s.CasualMax+.001,t==0?1.01:V5Config.CasualWinFloor[t-1]);
            p+=600*(Below(r.CasualWin,lo)+Above(r.CasualWin,hi))+600*Below(r.ExperiencedWin,V5Config.SkilledWinFloor[t]);
            double band=V5Config.ClassFloorV51[t],top=t==3?100:V5Config.ClassFloorV51[t+1];
            p+=8*Below(r.Difficulty,band+1)+3*Above(r.Difficulty,top+6);
            p+=1500*Above(r.HiddenTrapRate,V5Config.TrapCeiling[t])+800*Below(r.WinningFirstMoveRatio,V5Config.OpeningFloor[t]);
            p+=400*Below(r.QualityParts["fairness"],V5Config.FairnessFloor)+400*Below(r.QualityParts["clarity"],V5Config.ClarityFloor);
            p+=1500*Above(r.PreSaleDeadlockRate,V5Config.PreSaleDeadlockMax)+800*Below(r.SaleReach,.9)+(r.WinStates==0?0:600.0*(r.WinsWithoutRefill+r.WinsAfterEmptyWave)/r.WinStates);
            foreach(var w in r.Waves)p+=300*Below(w.Reach>=.5?w.Efficiency:1,.6)+300*Below(w.Reach,.3);
            if(c!=null)p+=1000*Above(c.StarvedExposure,V5Config.StarvedMax)+400*Above(c.PureChargeShare,V5Config.PureChargeMax)+(s.Display>=5?600*Below(c.ChoiceRate,V5Config.ChoiceFloor):0)+60*Above(c.MinPureCharge,V5Config.ForcedChargeMax);
            switch(s.Intent)
            {
                case V5Intent.Rescue:case V5Intent.CriticalRescue:case V5Intent.GravityRescue:
                    p+=400*Below(r.RescueOpportunityRate,.35)+300*Below(r.RescueReadability,.5)+300*Below(r.RescueStakes,.25)+300*Below(r.RescueChoice,.3);
                    if(s.Intent==V5Intent.GravityRescue)p+=400*Below(r.GravityRescueShare+r.CascadeRescueShare,.25)+300*Below(r.GravityMoments,.3)+200*Below(r.GravityPlanned,.4)+200*Below(r.GravityReadability,.4);
                    break;
                case V5Intent.Tension:p+=800*Below(r.NearLossExposure,.15)+300*Below(r.NearLossRecoverability,.55);break;
                case V5Intent.Clutch:p+=1200*Below(r.ClutchOpportunity,.07);break;
                case V5Intent.Comeback:p+=500*Below(r.ComebackExposure,.15)+300*Below(r.ComebackWin,.35)+500*Below(r.SaleComebackExposure,.08)+300*Below(r.SaleComebackWin,.35);break;
                case V5Intent.Competition:p+=400*Below(r.ContestedRestockRate,.35);break;
                case V5Intent.Territory:p+=400*Below(r.RelocationExposure,.2)+200*Below(r.RelocationThreatRate,.5)+500*Below(r.RelocationAfterMiss,.12);break;
                case V5Intent.Achievement:case V5Intent.Climax:p+=300*Below(r.CriticalDecisionRate,s.Target==DifficultyClass.SuperHard?.55:.25);break;
            }
            if(s.Target==DifficultyClass.SuperHard)p+=60*Below(r.MinMoves??0,4)+400*Below(r.ExperiencedWin-r.CasualWin,.32)+60*Below(r.StrategyClusters,2);
            p+=40*(Below(r.MinMoves??0,s.MinMoves)+Above(r.MinMoves??0,s.MaxMoves))+100*s.DepthGap(r)+6*Below(r.Quality,s.QualityFloor);
            return p-.5*r.Quality;
        }
        public static bool Accept(V5Report r,SlotSpec s)=>r.Pass&&r.Quality>=s.QualityFloor&&r.MinMoves>=s.MinMoves&&r.MinMoves<=s.MaxMoves&&r.CasualWin>=s.CasualMin&&r.CasualWin<=s.CasualMax&&s.DepthOk(r);

        // Mechanics of the slot applied to a seed (rival stripped, timer or adaptive zone set) before the sale design.
        public static Level Fit(Level seed,SlotSpec s)
        {
            var l=TimedRivalDesigner.Clone(seed);
            if(!s.Rival)l.rivalEvents=new RivalEvent[0];
            else
            {
                if(l.rivalEvents.Length==0)return null;
                int want=Math.Max(s.Cycles,s.MultiRival?2:1);
                if(want>l.rivalEvents.Length)l.rivalEvents=Chain(l,want,s.MultiRival);
                if(!s.MultiRival&&s.Cycles<=1&&l.rivalEvents.Length>1)l.rivalEvents=new[]{l.rivalEvents[0]};
                if(s.MultiRival&&l.rivalEvents.Length<2)return null;
                foreach(var e in l.rivalEvents)
                {
                    if(e.mode==RivalMode.Triggered){e.mode=RivalMode.Time;e.activateItem=null;e.activateCount=0;}
                    bool timed=s.Timed||(s.MixTimed&&e!=l.rivalEvents[0]);
                    if(timed&&!RuleEngine.IsTimed(e)){e.mode=RivalMode.Time;e.expiry=RivalMode.NextMove;e.timerSeconds=10;}
                    if(!timed&&RuleEngine.IsTimed(e)){e.mode=null;e.expiry=null;e.timerSeconds=0;e.previousTimerSeconds=0;e.countdown=Math.Max(1,e.countdown);}
                    if(timed&&RuleEngine.IsImmediate(e)){e.expiry=RivalMode.NextMove;e.countdown=Math.Max(1,e.countdown);}
                    e.legacyZone=null;e.previousZone=null;
                    if(!s.Adaptive&&RuleEngine.IsAdaptive(e)){e.zoneMode=null;e.altZone=null;}
                }
                // Adaptive: a chained cycle adapts (its zone is decided when it is announced, after the earlier cycle emptied
                // cells); a single event adapts only to cells SOLD OUT from the start.
                if(s.Adaptive&&!l.rivalEvents.Any(RuleEngine.IsAdaptive)){var ad=l.rivalEvents.FirstOrDefault(x=>x.after>0)??l.rivalEvents[0];ad.zoneMode=ZoneMode.Replenish;ad.altZone=null;}
            }
            l.saleWaves=null;l.saleOverflow=null;l.saleVisibility=null;l.saleRescue=null;
            try{RuleEngine.Validate(l);}catch(ArgumentException){return null;}
            return l;
        }

        // Motif of a fresh board: an explicit motif flag wins, otherwise the one that serves the intent.
        public static RescueIntent GuidedMotif(SlotSpec s)
        {
            if(s.Motif!=RescueIntent.Direct)return s.Motif;
            switch(s.Intent)
            {
                case V5Intent.GravityRescue:return RescueIntent.Gravity;
                case V5Intent.CriticalRescue:case V5Intent.Clutch:case V5Intent.Climax:return s.Target>=DifficultyClass.Hard?RescueIntent.Critical:RescueIntent.Swap;
                case V5Intent.Comeback:case V5Intent.Preparation:return RescueIntent.Sacrifice;
                case V5Intent.Satisfaction:case V5Intent.Relief:case V5Intent.Release:case V5Intent.Reward:return RescueIntent.Cascade;
                case V5Intent.Tension:case V5Intent.Competition:return RescueIntent.Swap;
                default:return RescueIntent.Direct;
            }
        }

        // Layered start (ĐỀ XUẤT 23/12/2026): a full board of s.Colors kinds where s.GoalKinds of them are Shopping List lines with
        // nearly all of their shelf stock needed, the others feed the FLASH SALE charge, and the Rival zone covers needed goods.
        // The sale design then raises one line above its shelf stock, so the list is finished in stages around the refill.
        static readonly int[][] ZoneShapes={new[]{2,2},new[]{2,3},new[]{3,2},new[]{1,3},new[]{1,4},new[]{2,1},new[]{3,1}};
        // Of a dozen random boards the one with the most openings is kept: moves for the list and moves that charge the sale.
        public static Level LayeredStart(SlotSpec s,GenRng rng)
        {
            Level best=null;double bestU=double.MinValue;
            for(int t=0;t<12;t++)
            {
                var l=LayeredDraft(s,rng);if(l==null)continue;
                var b=string.Concat(l.board);int list=0,charge=0;
                foreach(var m in RuleEngine.ValidMoves(l,b))
                {
                    var x=b.ToCharArray();int i=(m.r1-1)*l.columns+m.c1-1,j=(m.r2-1)*l.columns+m.c2-1;var y=x[i];x[i]=x[j];x[j]=y;
                    bool g=false,f=false;foreach(int q in RuleEngine.Matches(x,l.rows,l.columns))if(l.goals.Any(o=>o.item[0]==x[q]))g=true;else f=true;
                    if(g)list++;if(f)charge++;
                }
                double u=Math.Min(list,4)+1.5*Math.Min(charge,3)+rng.Int(100)*.005;
                if(u>bestU){bestU=u;best=l;}
            }
            return best;
        }
        static Level LayeredDraft(SlotSpec s,GenRng rng)
        {
            int R=s.Rows>0?s.Rows:6,C=s.Cols>0?s.Cols:5,K=Math.Max(3,Math.Min(s.Colors,6)),G=Math.Max(1,Math.Min(s.GoalKinds,K-2)),n=R*C;
            string pal=GenBoard.Pal.Substring(0,K);
            var kinds=pal.OrderBy(_=>rng.Next()).ToArray();
            // Quotas: list lines share 50-65% of the board, every filler kind keeps at least 3 items so it can charge the sale.
            int listCells=(int)Math.Round(n*(.42+.06*G+.01*rng.Int(8)));var quota=new int[K];
            for(int k=0;k<K;k++)quota[k]=k<G?listCells/G:(n-listCells)/(K-G);
            for(int left=n-quota.Sum(),k=0;left>0;left--,k=(k+1)%K)quota[k]++;
            char[] b=null;
            for(int t=0;t<12&&b==null;t++)
            {
                var bag=Enumerable.Range(0,K).SelectMany(k=>Enumerable.Repeat(kinds[k],quota[k])).OrderBy(_=>rng.Next()).ToArray();
                for(int f=0;f<400;f++)
                {
                    int bad=-1;for(int i=0;i<n;i++)if(GenBoard.LocalMatch(bag,R,C,i)){bad=i;break;}
                    if(bad<0){b=bag;break;}
                    int j=rng.Int(n);var x=bag[bad];bag[bad]=bag[j];bag[j]=x;
                }
            }
            if(b==null)return null;
            var l=new Level{id=990,name="Layered draft",designIntent="GENERATED-DRAFT layered",rows=R,columns=C,board=GenBoard.Rows(b,R,C),expectedSolution=Array.Empty<Move>(),rivalEvents=Array.Empty<RivalEvent>()};
            l.goals=Enumerable.Range(0,G).Select(k=>new Goal{item=kinds[k].ToString(),count=Math.Max(3,b.Count(c=>c==kinds[k])-rng.Int(4))}).ToArray();
            if(s.Rival)
            {
                List<Cell> best=null;double bestU=-1;char target=kinds[0];
                for(int t=0;t<6;t++)
                {
                    var z=ZoneShapes[rng.Int(ZoneShapes.Length)];if(z[0]>R||z[1]>C)continue;
                    int zr=1+rng.Int(R-z[0]+1),zc=1+rng.Int(C-z[1]+1);
                    var cells=new List<Cell>();for(int r=0;r<z[0];r++)for(int c=0;c<z[1];c++)cells.Add(new Cell{row=zr+r,column=zc+c});
                    var hit=cells.Select(q=>b[(q.row-1)*C+q.column-1]).Where(ch=>l.goals.Any(g=>g.item[0]==ch)).ToList();
                    double u=hit.Count+rng.Int(100)*.01;if(hit.Count>0&&u>bestU){bestU=u;best=cells;target=hit.GroupBy(x=>x).OrderByDescending(x=>x.Count()).ThenBy(x=>x.Key).First().Key;}
                }
                if(best==null)return null;
                l.rivalEvents=new[]{new RivalEvent{triggerTurn=rng.Int(2),countdown=2+rng.Int(2),capacity=1,target=target.ToString(),zone=best.ToArray()}};
            }
            return l;
        }

        // Appends chained cycles: each one starts when the previous one has acted (after = its 1-based index, no rest) with
        // the same countdown and capacity. Cycles revisit the same shelf (the adaptive story); a multi-rival slot puts every
        // other cycle on the mirrored shelf and, with two goals, on the other goal item.
        static RivalEvent[] Chain(Level l,int count,bool multi)
        {
            var list=l.rivalEvents.ToList();
            while(list.Count<count)
            {
                var p=list[list.Count-1];var e=RuleEngine.CloneEvent(p);
                e.after=list.Count;e.rest=0;e.triggerTurn=0;e.zoneMode=null;e.altZone=null;e.legacyZone=null;e.previousZone=null;
                if(multi&&list.Count%2==1)
                {
                    e.zone=p.zone.Select(z=>new Cell{row=z.row,column=l.columns+1-z.column}).ToArray();
                    var other=l.goals.Select(g=>g.item).FirstOrDefault(x=>x!=p.target);if(other!=null)e.target=other;
                }
                list.Add(e);
            }
            return list.ToArray();
        }

        // One co-optimisation step on any part of the level.
        public static Level Mutate(Level cur,SlotSpec s,GenRng rng,List<string> why)
        {
            var l=TimedRivalDesigner.Clone(cur);int R=l.rows,C=l.columns;var b=string.Concat(l.board).ToCharArray();
            string pal=new string(b.Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray());
            int op=rng.Int(10);if(s.Layered&&op>=7&&rng.Int(4)>0)op=rng.Int(7);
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
                case 2:  // board: put an item back into a hole (INITIAL BOARD MUST BE FULL: no headroom is ever made)
                {
                    int c=rng.Int(C);int top=0;while(top<R&&b[top*C+c]=='.')top++;
                    if(top>0){var x=(char[])b.Clone();x[(top-1)*C+c]=pal[rng.Int(pal.Length)];if(RuleEngine.Matches(x,R,C).Length==0){b=x;why?.Add("restore c"+(c+1));}}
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
                        if(e.zone.All(z=>z.row+dr>=1&&z.row+dr<=R&&z.column+dc>=1&&z.column+dc<=C)){var same=l.rivalEvents.Where(x=>x.zone.Length==e.zone.Length&&x.zone.All(z=>e.zone.Any(y=>y.row==z.row&&y.column==z.column))).ToList();foreach(var x in same)x.zone=x.zone.Select(z=>new Cell{row=z.row+dr,column=z.column+dc}).ToArray();why?.Add("zone shift");}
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
            return RuleEngine.Start(l).Outcome==Outcome.Playing&&InitialBoard.Audit(l).Pass;
        }

        // Seeds: authored levels (kept as starting points, never edited in place) and fresh motif boards.
        public static List<V5Candidate> Search(SlotSpec s,IList<Level> seeds,ulong seed,int evaluations,int want,Action<string> log=null,
            Func<Level,bool> fresh=null,int stateBudget=60000,int climb=40)
        {
            var rng=new GenRng(GenRng.Mix(seed,"v5/"+s.Display+"/"+s.Intent+"/"+s.Target));
            var found=new List<V5Candidate>();var seen=new HashSet<string>();var causes=new Dictionary<string,int>();
            // V5.1: evaluation cache (colour/mirror-equivalent drafts are the same puzzle) and cheap gates before the graph.
            var cache=new Dictionary<string,V5Report>();CacheHits=0;
            V5Report Ev(Level x)
            {
                var cheap=V5Config.V51?CheapReject(x):null;if(cheap!=null){causes[cheap]=causes.TryGetValue(cheap,out int c0)?c0+1:1;return null;}
                string key=LevelGenerator.CanonicalFingerprint(x);
                if(cache.TryGetValue(key,out var hit)){CacheHits++;return hit;}
                var r=Eval(x,s,stateBudget);cache[key]=r;OnEvaluated?.Invoke(x,r);return r;
            }
            int evals=0,seedIx=0;V5Candidate closest=null;
            var pool=(seeds??new List<Level>()).Select(x=>Fit(x,s)).Where(x=>x!=null&&(s.Rows==0||x.rows==s.Rows&&x.columns==s.Cols)).ToList();
            while(evals<evaluations&&found.Count<want)
            {
                Level start;string name;
                Level known=s.Layered&&seeds!=null&&seeds.Count>0&&rng.Int(2)==0?TimedRivalDesigner.Clone(seeds[rng.Int(seeds.Count)]):null;
                if(known!=null){start=known;name="variation of L"+known.id;}   // keeps its own sale; only accepted once it became another puzzle
                else if(s.Layered)
                {
                    var q=LayeredStart(s,rng);start=q==null?null:Fit(q,s);name="layered "+s.Colors+"k"+s.GoalKinds+"g";
                    if(start==null){evals++;continue;}
                }
                else
                {
                bool freshFirst=s.FreshShare>0&&rng.Int(1000)<s.FreshShare*1000;
                if(pool.Count>0&&!freshFirst&&(seedIx<pool.Count*2||rng.Int(3)>0)){start=pool[seedIx%pool.Count];name="seed L"+start.id;seedIx++;}
                else
                {
                    // Guided: board size from the class (harder = taller board, longer plans), motif from the intent.
                    int fr=s.Rows>0?s.Rows:V5Config.V51&&(s.Target>=DifficultyClass.Hard||s.MaxWaves>=2)?6:5+rng.Int(2),fc=s.Cols>0?s.Cols:5;
                    var motif=V5Config.V51?GuidedMotif(s):s.Motif;   // V5.0 builds stay reproducible
                    var spec=GenSpec.For(s.Rival?(motif==RescueIntent.FlashSale||motif==RescueIntent.Relax?RescueIntent.Direct:motif):RescueIntent.Relax);spec.Rows=fr;spec.Cols=fc;spec.Colors=s.Colors;spec.Event=s.Rival;
                    if(spec.ZoneW>s.Cols)spec.ZoneW=s.Cols;
                    Level p=null;try{p=MotifMethod.Propose(spec,rng);}catch(Exception){}
                    if(p==null){evals++;continue;}
                    // INITIAL BOARD MUST BE FULL (20/12/2026): no headroom; the first wave lands in the space the player's
                    // matches open (every winning path must still pass a real restock, LevelEvaluator).
                    p.id=990;
                    start=Fit(p,s);name="fresh "+s.Motif;if(start==null){evals++;continue;}
                }
                }
                // Seed boards recorded before INITIAL BOARD MUST BE FULL keep their holes on disk; the draft starts full.
                if(string.Concat(start.board).IndexOf('.')>=0){var filled=InitialBoard.Fill(start,rng);if(filled==null){evals++;continue;}start=filled;name+=" (holes filled)";}
                var why=new List<string>{"start: "+name};
                var cur=known??RefillDesigner.Design(start,s,rng,why);evals++;
                if(known!=null)for(int k=2+rng.Int(3);k>0;k--){var x=Mutate(cur,s,rng,why);if(Valid(x))cur=x;}
                if(cur==null||!Valid(cur)){string k="sale-design-failed"+(cur==null&&RefillDesigner.LastFailure!=null?":"+RefillDesigner.LastFailure:"");causes[k]=causes.TryGetValue(k,out int z)?z+1:1;continue;}
                var rep=Ev(cur);if(rep==null)continue;double pen=Penalty(rep,s);
                var curWhy=new List<string>(why);
                // Journey: climb from the most promising of a few starts instead of the first one.
                for(int k=0;s.Layered&&known==null&&k<4&&evals<evaluations;k++)
                {
                    var q=LayeredStart(s,rng);q=q==null?null:Fit(q,s);evals++;if(q==null)continue;
                    var w2=new List<string>{"start: "+name};var d=RefillDesigner.Design(q,s,rng,w2);if(d==null||!Valid(d))continue;
                    var dr=Ev(d);if(dr==null)continue;double dp=Penalty(dr,s);if(dp<pen){cur=d;rep=dr;pen=dp;curWhy=w2;}
                }
                int stall=0;
                for(int step=0;step<climb&&evals<evaluations;step++)
                {
                    if(Accept(rep,s))break;
                    if(s.Layered&&(stall>70||(step>60&&pen>900)))break;   // journey climbs are long; leave a flat or hopeless one
                    var mwhy=new List<string>();
                    var m=Mutate(cur,s,rng,mwhy);if(s.Layered&&rng.Int(3)==0)m=Mutate(m,s,rng,mwhy);evals++;stall++;
                    if(!Valid(m))continue;
                    var mr=Ev(m);if(mr==null)continue;double mp=Penalty(mr,s);
                    if(mp<pen-1e-9)stall=0;
                    if(mp<=pen){cur=m;rep=mr;pen=mp;curWhy.AddRange(mwhy);}
                }
                foreach(var f in rep.HardFails.Concat(rep.IntentFails)){string key=f.Split(' ')[0];causes[key]=causes.TryGetValue(key,out int n)?n+1:1;}
                if(rep.Quality<s.QualityFloor){causes["quality<"+s.QualityFloor]=causes.TryGetValue("quality<"+s.QualityFloor,out int q)?q+1:1;}
                if(rep.Pass&&(rep.CasualWin<s.CasualMin||rep.CasualWin>s.CasualMax)){causes["casual-window"]=causes.TryGetValue("casual-window",out int cw)?cw+1:1;}
                var cand=new V5Candidate{Level=cur,Report=rep,Fitness=pen,SeedName=name,Design=curWhy,Evaluations=evals,Slot=s};
                if(closest==null||pen<closest.Fitness)closest=cand;
                var use=s;
                if(s.Layered&&rep.HardFails.Count==0&&!Accept(rep,s))
                    foreach(var alt in s.AltIntents)
                    {
                        if(alt==s.Intent)continue;var s2=s.With(alt);var r2=Eval(cur,s2,stateBudget);evals++;
                        if(Accept(r2,s2)){use=s2;cand.Slot=s2;cand.Report=rep=r2;break;}
                    }
                if(!Accept(rep,use))continue;
                string fp=LevelGenerator.CanonicalFingerprint(cur);
                if(!seen.Add(fp)||(fresh!=null&&!fresh(cur))){causes["duplicate"]=causes.TryGetValue("duplicate",out int d)?d+1:1;continue;}
                if(s.Items==ItemDirector.Auto)cand.Level=ItemDirector.One(s.ItemHistory,cur,s.Display,rep.Measured,s.ItemSeed,out _);
                else if(!string.IsNullOrEmpty(s.Items))cand.Level=ItemPlanner.Relabel(cur,ItemPlanner.PaletteMap(s.Items));
                found.Add(cand);
                log?.Invoke($"  accepted {name} after {evals} evaluations: D{rep.Difficulty:0.0} Q{rep.Quality:0.0} T{rep.Tension:0.0}");
            }
            if(log!=null)
            {
                log($"  slot #{s.Display} {s.Target} {s.Intent}: {found.Count}/{want} after {evals} evaluations");
                if(found.Count<want&&closest!=null)log("  closest: "+closest.SeedName+" D"+closest.Report.Difficulty.ToString("0.0",CultureInfo.InvariantCulture)+" Q"+closest.Report.Quality.ToString("0.0",CultureInfo.InvariantCulture)+" fails "+string.Join("; ",closest.Report.HardFails.Concat(closest.Report.IntentFails)));
                log("  cache hits "+CacheHits+" of "+(CacheHits+cache.Count)+" evaluations");
                log("  rejection causes: "+string.Join(", ",causes.OrderByDescending(k=>k.Value).Select(k=>k.Key+" x"+k.Value)));
            }
            Rejections=causes;Closest=closest;
            return found;
        }
        [ThreadStatic] public static int CacheHits;
        // Cheap gates: a goal the board plus every planned restock cannot cover, or a zone that starts with no goal item
        // and cannot adapt, is rejected without building the state graph.
        public static string CheapReject(Level l)
        {
            var board=string.Concat(l.board);
            foreach(var g in l.goals)
            {
                int supply=board.Count(c=>c==g.item[0])+(RuleEngine.HasSale(l)?l.saleWaves.Sum(w=>w.drops.Sum(d=>d.items.Count(c=>c==g.item[0]))):0);
                if(supply<g.count)return "cheap:supply";
            }
            foreach(var e in l.rivalEvents??Array.Empty<RivalEvent>())
                if(e.after==0&&!RuleEngine.IsAdaptive(e)&&!RuleEngine.HasSale(l)&&e.zone.All(z=>board[(z.row-1)*l.columns+z.column-1]=='.'))return "cheap:empty-zone";
            return null;
        }
        // Benchmark hook: every evaluated draft (start and each mutation), accepted or not.
        [ThreadStatic] public static Action<Level,V5Report> OnEvaluated;
        [ThreadStatic] public static Dictionary<string,int> Rejections; [ThreadStatic] public static V5Candidate Closest;
    }
}
