using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // FLASH SALE charge experience (ĐỀ XUẤT 22/12/2026). The runtime rule (ĐÃ DUYỆT 22/12/2026, RuleEngine.Resolve):
    // a player move earns at most one charge point, when one of its match steps holds an item that is not needed at that
    // step (outside the Shopping List, or already complete); the surplus of the step that completes an item does not
    // charge. Everything below is measured on the exact reachable graph of RuleEngine states (ExperienceGraph, edges
    // marked from the frames' SaleChargeCells), so the simulator cannot drift from the runtime rule.
    // Bot and time figures are proxies of player behaviour, not human win rates or human durations.
    public sealed class ChargeReport
    {
        public int Waves; public string Thresholds; public int PlannedItems;
        // Win rate per strategy group (exact over the graph): pure bots and the three player mixtures.
        public double RandomWin, ListFirstWin, SaleFirstWin, RescueWin, LookaheadWin, BeginnerWin, CasualWin, ExperiencedWin;
        // Casual play.
        public double ExpectedMoves, ExpectedWinMoves, EstimatedSeconds, EstimatedWinSeconds;
        public double SaleReach, AllWavesReach, MovesToFirstSale, MovesToFirstSaleExperienced;
        public double WinWithSale, WinWithoutSale, WinGivenSale;   // P(win and a wave fired), P(win and none fired), P(win | fired)
        public double ChargeMoveShare;      // moves that earn a point while a wave is pending
        public double PureChargeShare;      // ... with no Shopping List progress and no rescue (a move made only for the SALE)
        public double IdleShare;            // moves with no list progress, no charge, no rescue (while anything is pending)
        public double MeanOptions, MeanWinningOptions;   // valid moves / winning moves per visited live state
        public double ChoiceRate;           // live winnable states (wave pending) where a list move and a charge move both keep the win
        public double ChoiceStakes;         // ... where both kinds exist and the best of each differ by >= 10 points of Casual win
        public double StarvedExposure;      // P(reaching a live state that needs the next wave and can never fire it)
        public double StarvedLossShare;     // share of Casual losses that went through such a state
        public double DeadlockRate;         // P(Casual loses on a board with no valid move), before or after the sale
        public double NearLossExposure, NearLossRecoverability, ComebackExposure, ComebackWin;
        public int MinPureCharge;           // fewest SALE-only moves on any winning path (forced grind)
        public int MinIdle;                 // fewest moves that do nothing useful on any winning path
        // Depth of play (ĐỀ XUẤT 23/12/2026), Casual expectations: DecisionMoves = moves made where the best and the worst option
        // differ by >= 10 points of Casual win (a move that matters); PostSaleMoves = moves after the first wave has landed (the
        // refill opens a new phase instead of ending the level); TurningPoints = moves that change the situation (a wave
        // lands, needed goods are rescued or lost, a Shopping List line is completed while others remain).
        public double DecisionMoves, PostSaleMoves, TurningPoints; public int StrategyClusters;
        public double SkillGap;             // Experienced - Random: how much winning depends on play, not on luck
        public const double RngDependence=0;   // restock is scripted and the rival deterministic: no random outcome
    }

    public static class ChargeAnalysis
    {
        // Duration proxy (ĐỀ XUẤT): think time per move plus presentation beats (FeelPlanner: match step, FLASH SALE 2.0 s,
        // rival grab). Used only to compare levels with each other.
        public static double ThinkSeconds=3.5, MatchStepSeconds=0.45, SaleSeconds=2.0, GrabSeconds=1.2;

        // Experience score 0-100 (ĐỀ XUẤT 22/12/2026), the tuning objective next to Quality. Parts, each 0-1:
        //   choice  real choice between the list and the SALE (both kinds keep the win), stakes: the choice matters;
        //   agency  losses come from the rival, the stock or the plan, not from a board that ran out of moves;
        //   drama   near-loss recovered and comeback after a steal (Normal and above; Easy scores 1);
        //   flow    few moves made only to charge, few moves that do nothing;
        //   depth   Easy: the plain list-first and sale-first plans both win (readable onboarding); Normal and above: at
        //           least one plain plan fails, so mixing them is the skill;
        //   pace    Casual expected moves inside the class band (longer is not better).
        public static readonly string[] ExperienceKeys={"choice","stakes","agency","drama","flow","depth","pace"};
        public static readonly double[] ExperienceWeights={.20,.10,.15,.15,.15,.10,.15};
        public static readonly double[][] PaceBand={new[]{2.0,4},new[]{2.5,5},new[]{3.0,6},new[]{3.5,7}};
        public static double Experience(V5Report r,Dictionary<string,double> parts=null)
        {
            var c=r.Charge;if(c==null)return 0;
            double Clamp(double v)=>Math.Max(0,Math.Min(1,v));
            int t=(int)r.Target;bool easy=r.Target==DifficultyClass.Easy;
            double loss=Math.Max(.05,1-c.CasualWin);
            var p=new double[7];
            p[0]=c.Waves==0?1:Clamp(c.ChoiceRate/.5);
            p[1]=c.Waves==0?1:Clamp(c.ChoiceStakes/.4);
            p[2]=1-Clamp(c.DeadlockRate/loss);
            p[3]=easy?1:.5*Clamp(c.NearLossExposure*c.NearLossRecoverability/.3)+.5*Clamp(c.ComebackExposure*c.ComebackWin/.15);
            p[4]=1-.5*Clamp(c.PureChargeShare/.4)-.5*Clamp(c.IdleShare/.4);
            p[5]=easy?(c.ListFirstWin+c.SaleFirstWin)/2:Clamp((2-c.ListFirstWin-c.SaleFirstWin)/.5);
            var band=PaceBand[t];double m=c.ExpectedMoves;
            p[6]=Clamp(1-Math.Max(0,band[0]-m)-Math.Max(0,m-band[1]));
            if(parts!=null)for(int k=0;k<7;k++)parts[ExperienceKeys[k]]=p[k];
            return 100*p.Select((v,k)=>v*ExperienceWeights[k]).Sum();
        }

        static long Objective(XEdge e)=>e.GoalGain*100L+e.Collected;
        static bool Pure(XEdge e)=>e.Charged&&e.GoalGain==0&&e.Rescue<=0;
        static bool Idle(XEdge e)=>!e.Charged&&e.GoalGain==0&&e.Rescue<=0&&e.Waves.Length==0;
        static bool BoardShort(State s)=>s.Remaining.Any(x=>x.Value>0&&s.Board.Count(c=>c==x.Key)<x.Value);

        // Sale-first bot: a charging move whenever a wave is pending, the Objective bot otherwise (ties split uniformly).
        static double[][] SaleFirst(Level l,ExperienceGraph g)
        {
            return g.Nodes.Select(n=>
            {
                if(!n.Expanded||n.S.Outcome!=Outcome.Playing||n.Out.Count==0)return Array.Empty<double>();
                bool pending=RuleEngine.SaleWavesLeft(l,n.S)>0;
                long Score(XEdge e)=>(pending&&e.Charged?1L<<40:0)+Objective(e);
                long best=n.Out.Max(Score);var p=new double[n.Out.Count];int c=n.Out.Count(e=>Score(e)==best);
                for(int i=0;i<p.Length;i++)if(Score(n.Out[i])==best)p[i]=1.0/c;
                return p;
            }).ToArray();
        }

        public static ChargeReport Analyze(Level l,ExperienceGraph g,V5Report r)
        {
            var x=new ChargeReport{Waves=l.saleWaves?.Length??0};
            if(x.Waves>0){x.Thresholds=string.Join(",",l.saleWaves.Select(w=>w.turn));x.PlannedItems=l.saleWaves.Sum(w=>w.drops.Sum(d=>d.items.Length));}
            var casual=g.Policies(PlayerModels.Casual);var wC=g.WinProb(casual,out _);var occ=g.Occupancy(casual);
            x.CasualWin=wC[0];x.BeginnerWin=r.BeginnerWin;x.ExperiencedWin=r.ExperiencedWin;x.RandomWin=r.RandomWin;
            x.ListFirstWin=g.WinProb(g.Policies(PlayerModels.Pure(BotProfile.Objective)),out _)[0];
            x.RescueWin=g.WinProb(g.Policies(PlayerModels.Pure(BotProfile.Rescue)),out _)[0];
            x.LookaheadWin=g.WinProb(g.Policies(PlayerModels.Pure(BotProfile.Lookahead)),out _)[0];
            x.SaleFirstWin=x.Waves>0?g.WinProb(SaleFirst(l,g),out _)[0]:x.ListFirstWin;
            x.SkillGap=x.ExperiencedWin-x.RandomWin;
            x.NearLossExposure=r.NearLossExposure;x.NearLossRecoverability=r.NearLossRecoverability;x.ComebackExposure=r.ComebackExposure;x.ComebackWin=r.ComebackWin;

            // Moves, time and move kinds along Casual play.
            double moves=0,winMoves=0,secs=0,winSecs=0,charge=0,pure=0,idle=0,options=0,winOpts=0,live=0,choice=0,stakes=0,choiceW=0,dead=0,lost=0;
            // Expected remaining moves / seconds to a win, per node (for the conditional figures).
            var mW=new double[g.Nodes.Count];var sW=new double[g.Nodes.Count];
            for(int k=g.Nodes.Count-1;k>=0;k--)
            {
                var n=g.Nodes[k];if(!n.Expanded||n.S.Outcome!=Outcome.Playing)continue;
                for(int i=0;i<n.Out.Count;i++)
                {
                    var e=n.Out[i];double p=casual[k][i];double t=Seconds(e);
                    mW[k]+=p*(wC[e.To]+mW[e.To]);sW[k]+=p*(t*wC[e.To]+sW[e.To]);
                }
            }
            x.ExpectedWinMoves=wC[0]==0?0:mW[0]/wC[0];x.EstimatedWinSeconds=wC[0]==0?0:sW[0]/wC[0];
            for(int k=0;k<g.Nodes.Count;k++)
            {
                var n=g.Nodes[k];double o=occ[k];if(o==0)continue;
                if(n.S.Outcome==Outcome.Lose){lost+=o;if(n.S.Reason=="dead-board")dead+=o;continue;}
                if(!n.Expanded||n.S.Outcome!=Outcome.Playing||n.Out.Count==0)continue;
                bool pending=x.Waves>0&&RuleEngine.SaleWavesLeft(l,n.S)>0;
                if(n.Out.Max(e=>wC[e.To])-n.Out.Min(e=>wC[e.To])>=.1)x.DecisionMoves+=o;
                if(x.Waves>0&&n.S.NextSaleWave>0)x.PostSaleMoves+=o;
                for(int i=0;i<n.Out.Count;i++)
                {
                    var e=n.Out[i];var to=g.Nodes[e.To].S;
                    bool line=to.Outcome==Outcome.Playing&&n.S.Remaining.Any(q=>q.Value>0&&to.Remaining.TryGetValue(q.Key,out int left)&&left<=0);
                    if(line||e.Rescue>0||e.NeededStolen>0||e.Waves.Any(w=>w.Landed>0))x.TurningPoints+=o*casual[k][i];
                }
                live+=o;options+=o*n.Out.Count;winOpts+=o*n.WinSucc;
                for(int i=0;i<n.Out.Count;i++)
                {
                    var e=n.Out[i];double p=o*casual[k][i];
                    moves+=p;secs+=p*Seconds(e);
                    if(pending&&e.Charged){charge+=p;if(Pure(e))pure+=p;}
                    if(Idle(e))idle+=p;
                }
                if(pending&&n.Val==GraphValue.Win)
                {
                    choiceW+=o;
                    double bestList=-1,bestSale=-1;bool listWin=false,saleWin=false;
                    foreach(var e in n.Out)
                    {
                        var c=g.Nodes[e.To];
                        if(e.Charged){bestSale=Math.Max(bestSale,wC[e.To]);saleWin|=c.Val==GraphValue.Win;}
                        else if(e.GoalGain>0){bestList=Math.Max(bestList,wC[e.To]);listWin|=c.Val==GraphValue.Win;}
                    }
                    if(listWin&&saleWin)choice+=o;
                    if(bestList>=0&&bestSale>=0&&Math.Abs(bestList-bestSale)>=.1)stakes+=o;
                }
            }
            x.StrategyClusters=r.StrategyClusters;
            x.ExpectedMoves=moves;x.EstimatedSeconds=secs;
            x.ChargeMoveShare=moves==0?0:charge/moves;x.PureChargeShare=moves==0?0:pure/moves;x.IdleShare=moves==0?0:idle/moves;
            x.MeanOptions=live==0?0:options/live;x.MeanWinningOptions=live==0?0:winOpts/live;
            x.ChoiceRate=choiceW==0?0:choice/choiceW;x.ChoiceStakes=choiceW==0?0:stakes/choiceW;
            x.DeadlockRate=dead;

            if(x.Waves>0)
            {
                // Sale reach and timing (Casual and Experienced), win with / without a wave.
                var fire=g.EdgeEvent(casual,wC,(n,e)=>e.Waves.Length>0);
                x.SaleReach=fire.meet;x.WinWithSale=fire.meetAndWin;x.WinWithoutSale=Math.Max(0,wC[0]-fire.meetAndWin);
                x.WinGivenSale=fire.meet==0?0:fire.meetAndWin/fire.meet;
                x.AllWavesReach=g.EdgeEvent(casual,wC,(n,e)=>e.Waves.Any(w=>w.Wave==x.Waves-1)).meet;
                x.MovesToFirstSale=FirstSaleTurn(g,casual);
                x.MovesToFirstSaleExperienced=FirstSaleTurn(g,g.Policies(PlayerModels.Experienced));
                // Starved: the board alone cannot finish the list, a wave is pending, and no continuation ever fires one.
                var canFire=new bool[g.Nodes.Count];
                for(int k=g.Nodes.Count-1;k>=0;k--)foreach(var e in g.Nodes[k].Out)if(e.Waves.Length>0||canFire[e.To]){canFire[k]=true;break;}
                bool Starved(XNode n)=>n.S.Outcome==Outcome.Playing&&n.Expanded&&RuleEngine.SaleWavesLeft(l,n.S)>0&&BoardShort(n.S)&&!canFire[g.Index[n.S.Key]];
                var st=g.NodeEvent(casual,wC,Starved);
                x.StarvedExposure=st.meet;x.StarvedLossShare=lost==0?0:(st.meet-st.meetAndWin)/lost;
            }
            x.MinPureCharge=MinCost(g,Pure);x.MinIdle=MinCost(g,Idle);
            return x;
        }

        static double Seconds(XEdge e)=>ThinkSeconds+MatchStepSeconds*e.MatchWaves+SaleSeconds*e.Waves.Length+(e.Grab||e.Miss?GrabSeconds:0);

        // Mean turn of the first wave, given that one fires.
        static double FirstSaleTurn(ExperienceGraph g,double[][] pol)
        {
            var reach=new double[g.Nodes.Count];reach[0]=1;double p=0,t=0;
            for(int k=0;k<g.Nodes.Count;k++)
            {
                var n=g.Nodes[k];if(reach[k]==0)continue;
                for(int i=0;i<n.Out.Count;i++)
                {
                    var e=n.Out[i];double q=reach[k]*(pol[k].Length>i?pol[k][i]:0);if(q==0)continue;
                    if(e.Waves.Length>0){p+=q;t+=q*g.Nodes[e.To].S.Turn;}else reach[e.To]+=q;
                }
            }
            return p==0?0:t/p;
        }

        // Fewest marked moves on any winning path (insertion order is topological: children come later).
        static int MinCost(ExperienceGraph g,Func<XEdge,bool> mark)
        {
            var best=new int[g.Nodes.Count];
            for(int k=g.Nodes.Count-1;k>=0;k--)
            {
                var n=g.Nodes[k];best[k]=int.MaxValue;
                if(n.S.Outcome==Outcome.Win){best[k]=0;continue;}
                if(n.Val!=GraphValue.Win)continue;
                foreach(var e in n.Out)if(best[e.To]!=int.MaxValue)best[k]=Math.Min(best[k],best[e.To]+(mark(e)?1:0));
            }
            return best[0]==int.MaxValue?-1:best[0];
        }
    }
}
