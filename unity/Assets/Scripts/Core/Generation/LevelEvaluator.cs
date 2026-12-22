using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Generator V5 evaluation (ĐỀ XUẤT 16/12/2026): three independent axes (Difficulty, Quality, Tension), the FLASH SALE
    // refill facts and the experience metrics (near-loss, rescue, comeback, clutch, hidden trap), all from one exact
    // ExperienceGraph. Weights and thresholds are design hypotheses kept in one place (V5Config); bot mixtures are
    // proxies and never a human win rate. See docs/LEVEL_DESIGN_MINDSET_V5.md.
    public enum DifficultyClass { Easy, Normal, Hard, SuperHard }
    public enum V5Intent { Teaching, Surprise, Rescue, IntroSale, Satisfaction, GravityRescue, Tension, CriticalRescue, Relief, Achievement,
        Novelty, Preparation, Comeback, Territory, Competition, Clutch, Release, Climax, Reward }

    public static class V5Config
    {
        // Difficulty weights (prompt §7): Practical, Forgiveness, Criticality, Depth, Rival, Stock, Mechanic.
        public static double[] DifficultyWeights={.25,.20,.15,.15,.10,.10,.05};
        public static double[] ClassFloor={0,30,55,80};                 // score lower bound per class
        // Hard fairness floors per class: practical (Casual) and skilled (Experienced) win, hidden-trap ceiling.
        public static double[] CasualWinFloor={.80,.55,.30,.15};
        public static double[] SkilledWinFloor={.95,.85,.70,.55};
        public static double[] TrapCeiling={.01,.03,.05,.08};
        public static double PreSaleDeadlockMax=.02;
        // FLASH SALE charge gates (ĐỀ XUẤT 22/12/2026, from Level 4 on sale levels; ChargeAnalysis): the next wave is never
        // out of reach when the list needs it, no winning path needs more than one move made only to charge, Casual play
        // spends at most 40% of its moves only charging, and from Level 5 the list and the SALE are a real choice.
        public static bool ChargeGates=true;
        // Search pre-screen only (v5tune): skip the never-expired and any-timing graphs of timed levels and their gates.
        // Every kept level is evaluated again with this off; catalog checks never set it.
        public static bool SkipTimingGraphs;
        public static double StarvedMax=.03,PureChargeMax=.40,ChoiceFloor=.10;public static int ForcedChargeMax=1;
        public static double[] OpeningFloor={.5,.3,.2,.15};   // share of first moves that keep the win
        public static int MinWinningPaths=3;
        public static double FairnessFloor=.3,ClarityFloor=.5;
        public static DifficultyClass Classify(double score)=>score>=ClassFloor[3]?DifficultyClass.SuperHard:score>=ClassFloor[2]?DifficultyClass.Hard:score>=ClassFloor[1]?DifficultyClass.Normal:DifficultyClass.Easy;
        // V5.1 classifier (ĐỀ XUẤT 16/12/2026, benchmark docs/GENERATOR_V5_1_REPORT.md). V5.0 stays available to re-measure the
        // V5.0 catalog with its own method. V5.1: each component is divided by its fair ceiling (p99 over 438 levels that
        // pass the Super Hard fairness gates), depth = solution length + skill gap (decorrelated from practical), bands
        // from agreement with behaviour anchors; the class is the lower of the structural band and the behaviour band.
        // "v5.0" = V5 method; "v5.1" = feasible classifier and V5.1 gates; "v5.2" (default) = same classifier, V5.2 intent gates.
        public static string Classifier="v5.2";
        public static bool V52=>Classifier=="v5.2";
        public static bool V51=>Classifier!="v5.0";
        public static double[] FairCeiling={.76,.74,1,.80,.57,1,.90};
        public static double[] ClassFloorV51={0,48,62,76};
        public static DifficultyClass ClassifyV51(double score)=>score>=ClassFloorV51[3]?DifficultyClass.SuperHard:score>=ClassFloorV51[2]?DifficultyClass.Hard:score>=ClassFloorV51[1]?DifficultyClass.Normal:DifficultyClass.Easy;
        // Behaviour anchor: the Casual model's win chance band (the same values as the class fairness floors).
        public static DifficultyClass Behaviour(double casualWin)=>casualWin>=CasualWinFloor[0]?DifficultyClass.Easy:casualWin>=CasualWinFloor[1]?DifficultyClass.Normal:casualWin>=CasualWinFloor[2]?DifficultyClass.Hard:DifficultyClass.SuperHard;
        // Quality weights (prompt §22): Choice, Satisfaction, Rival, Tension, Fairness, Sale, Pacing, Clarity, Comeback, Novelty.
        public static readonly string[] QualityKeys={"choice","satisfaction","rival","tension","fairness","sale","pacing","clarity","comeback","novelty"};
        public static double[] BaseQuality={.15,.15,.10,.15,.15,.10,.05,.05,.05,.05};
        // Intent profiles multiply the base weights (then renormalise): the intent's own experience counts more.
        public static double[] QualityProfile(V5Intent i)
        {
            var m=Enumerable.Repeat(1.0,10).ToArray();
            void B(string k,double x)=>m[Array.IndexOf(QualityKeys,k)]=x;
            switch(i)
            {
                case V5Intent.Teaching:case V5Intent.IntroSale:case V5Intent.Novelty:B("clarity",4);B("fairness",2);B("tension",.4);B("choice",.6);break;
                case V5Intent.Satisfaction:case V5Intent.Relief:case V5Intent.Release:case V5Intent.Reward:B("satisfaction",3);B("sale",1.5);B("tension",.3);B("choice",.6);break;
                case V5Intent.Rescue:case V5Intent.GravityRescue:case V5Intent.Surprise:B("rival",2.5);B("clarity",2);B("tension",1.4);break;
                case V5Intent.Tension:case V5Intent.CriticalRescue:B("tension",2.5);B("rival",1.8);B("fairness",1.3);break;
                case V5Intent.Preparation:B("choice",2.2);B("sale",2.2);break;
                case V5Intent.Comeback:B("comeback",4);B("sale",1.5);B("tension",1.3);break;
                case V5Intent.Competition:case V5Intent.Territory:B("rival",2.5);B("sale",1.5);break;
                case V5Intent.Clutch:B("tension",2.5);B("comeback",2);break;
                case V5Intent.Achievement:case V5Intent.Climax:B("choice",2);B("tension",2);B("fairness",1.3);break;
            }
            var w=BaseQuality.Select((x,k)=>x*m[k]).ToArray();double s=w.Sum();return w.Select(x=>x/s).ToArray();
        }
    }

    public sealed class WaveReport
    {
        public int Wave, Turn, Planned;
        public double MeanTriggerTurn;
        public double Reach;                       // Casual P(wave fires)
        public double LandedMean, LandedMin, LandedMax, EmptyRate, CarryMean, DiscardMean, GoalRelevantMean, CascadeRate, IntoZoneRate, FreshTargetIntoZoneRate;
        public double Efficiency;                  // mean landed / planned (Casual-weighted, given the wave fires)
        public double GraphLandedMin, GraphEmptyShare;  // over every reachable arrival (uniform), worst case
        public double[] LandedDistribution;        // Casual P(landed = k | fires), k = 0..Planned+carry
        public int Columns; public string Drops;
        public double ExpectedSpaceMean;           // Casual mean empty cells in the wave's columns just before it fires
    }

    public sealed class TimelineStep { public int Turn; public string Event, Threat, Sale, Experience; public double WinPotential; }
    public sealed class Timeline { public string Name; public List<TimelineStep> Steps=new List<TimelineStep>(); public string Outcome; }

    public sealed class V5Report
    {
        public int LevelId; public string Name; public V5Intent Intent; public DifficultyClass Target; public int DisplayLevel;
        public bool Complete; public int States; public string Solver; public int? MinMoves; public string TimingScope;
        // Practical play.
        public double CasualWin, BeginnerWin, ExperiencedWin, GreedyWin, RandomWin, Unknown, ExpectedTurns;
        public double WinningFirstMoveRatio, PathDiversityLog10, Forgiveness, RecoverableMistakeShare, CriticalDecisionRate;
        // Experience.
        public double ThreatExposure, NearLossExposure, NearLossRecoverability, RescueOpportunityRate, RescueSuccessRate, RescueReadability;
        public double DirectRescueShare, GravityRescueShare, CascadeRescueShare;
        // V5.1 (ĐỀ XUẤT): rescue stakes = Casual win after the best rescue minus after the best non-rescue move, at due
        // threats; CriticalRescueShare = share of those moments where every non-rescue move is already lost.
        public double RescueStakes, CriticalRescueShare, SavedByGravityShare, SavedByCascadeShare;
        // V5.2 (ĐỀ XUẤT): the same questions for rescues that work through gravity (a rescue move whose frames moved a
        // needed item out of the zone by falling, or by a later cascade), over the rescue moments where such a move keeps
        // the win. GravityStakes = Casual win after the best gravity rescue minus after the best non-rescue move;
        // GravityCritical = every non-rescue move is already lost; GravityChoice = a non-rescue move exists and is worse by
        // >= 10 points (a real decision, not the only move); GravityReadability = probability that the simple
        // (goal-greedy) policy picks a winning gravity rescue (the reason is visible on the board); GravityPlanned = share
        // of the saved items moved by the first gravity frame rather than a later cascade (foreseeable, not chain luck).
        public double GravityStakes, GravityCritical, GravityChoice, GravityReadability, GravityPlanned, GravityMoments;
        // RescueChoice = rescue moments where a non-rescue move exists and the best rescue is >= 10 points better (when every
        // move rescues, the rescue is automatic: CriticalRescueShare then reads 100% without any decision);
        // DecisiveCritical = critical moments where a non-rescue move exists.
        public double RescueChoice, DecisiveCritical;
        public double MissExposure, RelocationExposure, RelocationThreatRate, RelocationAfterMiss;
        public double SaleComebackExposure, SaleComebackWin, ComebackReadableWin, ContestedRestockRate;
        public int StrategyClusters;
        // Empty waves off the winning paths (Casual): P(some wave fires empty), share of losses that saw one, share of
        // empty waves fired from a still-winnable state (the move that wasted the wave also lost the game).
        public double EmptyWaveExposure, EmptyWaveLossShare, EmptyWaveFromWinnable;
        public double ComebackExposure, ComebackWin, ClutchOpportunity, HiddenTrapRate, ExpectedNeededStolen, CascadeMoveShare, CollectPerMove;
        public double StockMargin;
        // FLASH SALE.
        public bool HasSale, AllWinsRefilled, EmptyWaveOnWinPath; public int WinStates, WinsWithoutRefill, WinsAfterEmptyWave;
        public double SaleReach, PreSaleDeadlockRate, PostSaleSolvability, EffectiveSupply, RefillEfficiency, MeaningfulWaves;
        public WaveReport[] Waves=Array.Empty<WaveReport>();
        public bool AllWinsRefilledSlowTiming=true; public bool SlowTimingChecked;
        // V5.2: every expiry time of every timer (TimingPolicy.AnyTiming), with turn and chained events: no win without a
        // landed restock and no win after an empty wave.
        public bool AnyTimingChecked, AllWinsRefilledAnyTiming=true, NoEmptyWaveAnyTiming=true; public int AnyTimingStates;
        // Axes.
        public double[] DifficultyParts; public double Difficulty; public DifficultyClass Measured; public string Confidence;
        // V5.1: Difficulty is the active classifier's score; DifficultyRaw is always the V5.0 weighted sum.
        public double DifficultyRaw; public DifficultyClass Structural, Behaviour; public string Classifier;
        public Dictionary<string,double> QualityParts=new Dictionary<string,double>(); public double Quality, Tension;
        public List<string> HardFails=new List<string>(), IntentFails=new List<string>(), Notes=new List<string>();
        public bool Pass=>HardFails.Count==0&&IntentFails.Count==0;
        public List<Timeline> Timelines=new List<Timeline>();
        public ChargeReport Charge;   // FLASH SALE charge experience (ĐỀ XUẤT 22/12/2026), exact on the Expired graph
    }

    public static class LevelEvaluator
    {
        static double Clamp(double x)=>double.IsNaN(x)?0:Math.Max(0,Math.Min(1,x));
        static string Pc(double x)=>(x*100).ToString("0",CultureInfo.InvariantCulture)+"%";
        // V5.2 rescue gates (ĐỀ XUẤT): one question set, a threshold per intent. Rescue teaches (light stakes, must be
        // readable), CriticalRescue must decide the game, GravityRescue must be a foreseeable gravity decision.
        // Anchors: approved L3 (Rescue) choice 17% stakes 23% readable 79%; scale L743 (GravityRescue) gravity stakes 62%,
        // choice 100%, readable 67%, planned 48%.
        public static readonly double[] RescueChoiceFloor={.15,.30};   // Rescue, CriticalRescue
        public const double GravityMomentsFloor=.3,GravityChoiceFloor=.3,GravityStakesFloor=.2,GravityCriticalFloor=.3,GravityReadableFloor=.4,GravityPlannedFloor=.4;
        static void RescueGate(V5Report r,List<string> g)
        {
            bool critical=r.Intent==V5Intent.CriticalRescue;
            if(r.RescueChoice<RescueChoiceFloor[critical?1:0])g.Add("rescue-automatic "+Pc(r.RescueChoice));   // every move rescues: no decision
            if(!critical&&r.RescueStakes<.10&&r.DecisiveCritical<.15)g.Add("rescue-no-stakes "+Pc(r.RescueStakes));
            if(critical&&r.RescueStakes<.25&&r.DecisiveCritical<.3)g.Add("rescue-not-decisive "+Pc(r.DecisiveCritical));
            if(!critical&&r.RescueReadability<.5)g.Add("rescue-unreadable "+Pc(r.RescueReadability));
        }
        static void GravityGate(V5Report r,List<string> g)
        {
            if(r.GravityMoments<GravityMomentsFloor)g.Add("gravity-rescue-rare "+Pc(r.GravityMoments));
            else
            {
                if(r.GravityStakes<GravityStakesFloor&&r.GravityCritical<GravityCriticalFloor)g.Add("gravity-no-stakes "+Pc(r.GravityStakes));
                if(r.GravityChoice<GravityChoiceFloor)g.Add("gravity-no-choice "+Pc(r.GravityChoice));
                if(r.GravityReadability<GravityReadableFloor)g.Add("gravity-unreadable "+Pc(r.GravityReadability));
                if(r.GravityPlanned<GravityPlannedFloor)g.Add("gravity-chain-luck "+Pc(r.GravityPlanned));
            }
        }

        public static V5Report Evaluate(Level l,V5Intent intent,DifficultyClass target,int displayLevel,int budget=120000,bool timelines=true)
        {
            var r=new V5Report{LevelId=l.id,Name=l.name,Intent=intent,Target=target,DisplayLevel=displayLevel,HasSale=RuleEngine.HasSale(l)};
            var g=ExperienceGraph.Build(l,budget);
            r.Complete=g.Complete;r.States=g.Nodes.Count;
            var root=g.Root;
            r.Solver=!g.Complete?"incomplete":root.Val==GraphValue.Win?"solvable":root.Val==GraphValue.Lose?"unsolvable":"unknown";
            r.MinMoves=root.Val==GraphValue.Win?root.DistWin:(int?)null;
            bool timed=(l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed);
            r.TimingScope=timed?"timed events: worst-case expiry (every timer out at each move) exhaustive; never-expired policy checked for the refill gate only":"turn mode: exhaustive";
            if(!g.Complete){r.HardFails.Add("search-incomplete");r.Confidence="Unknown";return r;}
            if(root.Val!=GraphValue.Win){r.HardFails.Add("unsolvable");r.Confidence="Unknown";return r;}

            var casual=g.Policies(PlayerModels.Casual);
            var wC=g.WinProb(casual,out double unk);r.CasualWin=wC[0];r.Unknown=unk;
            r.BeginnerWin=g.WinProb(g.Policies(PlayerModels.Beginner),out _)[0];
            r.ExperiencedWin=g.WinProb(g.Policies(PlayerModels.Experienced),out _)[0];
            r.GreedyWin=g.WinProb(g.Policies(PlayerModels.Pure(BotProfile.Greedy)),out _)[0];
            r.RandomWin=g.WinProb(g.Policies(PlayerModels.Pure(BotProfile.Random)),out _)[0];
            var occ=g.Occupancy(casual);
            r.WinningFirstMoveRatio=root.Out.Count==0?0:root.WinSucc/(double)root.Out.Count;
            r.PathDiversityLog10=Math.Log10(Math.Max(1,root.PathCount));

            double sumW=0,forg=0,crit=0,critW=0,mistakes=0,recov=0,moves=0,cascade=0,collect=0,turns=0;
            double threatW=0,rescueStates=0,rescueOk=0,rescueSucc=0,readable=0,direct=0,gravity=0,cas=0,stakes=0,critical=0,savedG=0,savedC=0,savedAll=0;
            double gOk=0,gStakes=0,gCrit=0,gChoice=0,gRead=0,rChoice=0,dCrit=0;
            var simple=g.Policies(new double[]{0,.5,.5,0,0});
            for(int k=0;k<g.Nodes.Count;k++)
            {
                var n=g.Nodes[k];double o=occ[k];
                if(o==0||!n.Expanded||n.S.Outcome!=Outcome.Playing||n.Out.Count==0)continue;
                turns+=o;
                for(int i=0;i<n.Out.Count;i++){var e=n.Out[i];moves+=o*casual[k][i];if(e.MatchWaves>=2)cascade+=o*casual[k][i];collect+=o*casual[k][i]*e.Collected;}
                if(n.Val!=GraphValue.Win)continue;
                sumW+=o;forg+=o*n.WinSucc/(double)n.Out.Count;
                if(n.Out.Count>=2){critW+=o;if(n.LoseSucc>0)crit+=o;}
                foreach(var e in n.Out){var c=g.Nodes[e.To];if(c.Val!=GraphValue.Win||c.DistWin+1>n.DistWin){mistakes+=o;if(c.Val==GraphValue.Win)recov+=o;}}
                if(n.NeededInZone>0&&n.Shortfall>0)threatW+=o;
                if(n.NeededInZone>0&&n.Shortfall>0)
                {
                    rescueStates+=o;
                    bool any=false;double p=0,ps=0,bestR=0,bestN=-1,bestG=-1,psG=0;bool allLost=true;
                    for(int i=0;i<n.Out.Count;i++)
                    {
                        var e=n.Out[i];var c=g.Nodes[e.To];
                        if(e.Rescue<=0){bestN=Math.Max(bestN,wC[e.To]);if(c.Val!=GraphValue.Lose)allLost=false;continue;}
                        bestR=Math.Max(bestR,wC[e.To]);
                        if(c.Val!=GraphValue.Win)continue;
                        any=true;p+=casual[k][i];ps+=simple[k][i];
                        if(e.SavedGravity+e.SavedCascade>0){bestG=Math.Max(bestG,wC[e.To]);psG+=simple[k][i];}
                        // Rescue type from the frames that really moved needed items out of the zone.
                        double t=e.SavedTotal;double q=o*casual[k][i];
                        direct+=q*(e.SavedSwap+e.SavedMatch)/t;gravity+=q*e.SavedGravity/t;cas+=q*e.SavedCascade/t;
                        savedG+=q*e.SavedGravity;savedC+=q*e.SavedCascade;savedAll+=q*t;
                    }
                    if(any){rescueOk+=o;rescueSucc+=o*p;readable+=o*ps;stakes+=o*(bestR-Math.Max(0,bestN));if(allLost)critical+=o;
                        if(bestN>=0&&bestR>=bestN+.1)rChoice+=o;if(bestN>=0&&allLost)dCrit+=o;}
                    if(bestG>=0){gOk+=o;gStakes+=o*(bestG-Math.Max(0,bestN));if(allLost)gCrit+=o;if(bestN>=0&&bestG>=bestN+.1)gChoice+=o;gRead+=o*psG;}
                }
            }
            r.Forgiveness=sumW==0?0:forg/sumW;r.CriticalDecisionRate=critW==0?0:crit/critW;
            r.RecoverableMistakeShare=mistakes==0?1:recov/mistakes;
            r.CascadeMoveShare=moves==0?0:cascade/moves;r.CollectPerMove=moves==0?0:collect/moves;r.ExpectedTurns=turns;
            r.ThreatExposure=g.NodeEvent(casual,wC,n=>n.NeededInZone>0&&n.Shortfall>0&&n.S.Outcome==Outcome.Playing).meet;
            r.RescueOpportunityRate=rescueStates==0?0:rescueOk/rescueStates;
            r.RescueSuccessRate=rescueOk==0?0:rescueSucc/rescueOk;
            r.RescueReadability=rescueOk==0?0:readable/rescueOk;
            r.RescueStakes=rescueOk==0?0:stakes/rescueOk;r.CriticalRescueShare=rescueOk==0?0:critical/rescueOk;
            r.SavedByGravityShare=savedAll==0?0:savedG/savedAll;r.SavedByCascadeShare=savedAll==0?0:savedC/savedAll;
            r.GravityMoments=rescueStates==0?0:gOk/rescueStates;r.RescueChoice=rescueOk==0?0:rChoice/rescueOk;r.DecisiveCritical=rescueOk==0?0:dCrit/rescueOk;
            r.GravityStakes=gOk==0?0:gStakes/gOk;r.GravityCritical=gOk==0?0:gCrit/gOk;r.GravityChoice=gOk==0?0:gChoice/gOk;
            r.GravityReadability=gOk==0?0:gRead/gOk;r.GravityPlanned=savedG+savedC==0?0:savedG/(savedG+savedC);
            double rs=direct+gravity+cas;r.DirectRescueShare=rs==0?0:direct/rs;r.GravityRescueShare=rs==0?0:gravity/rs;r.CascadeRescueShare=rs==0?0:cas/rs;

            // Near-loss: still winnable, a consequential threat or no stock margin, and at most half of the moves keep the win.
            bool NearLoss(XNode n)=>n.S.Outcome==Outcome.Playing&&n.Val==GraphValue.Win&&n.Out.Count>0&&n.WinSucc*2<=n.Out.Count&&
                (n.Shortfall>0||Margin(l,n.S)<=0);
            var nl=g.NodeEvent(casual,wC,NearLoss);r.NearLossExposure=nl.meet;r.NearLossRecoverability=nl.meet==0?0:nl.meetAndWin/nl.meet;
            var cb=g.EdgeEvent(casual,wC,(n,e)=>e.NeededStolen>0);r.ComebackExposure=cb.meet;r.ComebackWin=cb.meet==0?0:cb.meetAndWin/cb.meet;
            // Clutch: a winnable moment where one or two moves keep the win right before a grab or with the last wave pending.
            bool Clutch(XNode n)=>n.S.Outcome==Outcome.Playing&&n.Val==GraphValue.Win&&n.WinSucc<=2&&n.Out.Count>=4&&
                ((n.DueThreat&&n.NeededInZone>0)||(RuleEngine.HasSale(l)&&RuleEngine.SaleWavesLeft(l,n.S)==1&&Margin(l,n.S)<=0));
            r.ClutchOpportunity=g.NodeEvent(casual,wC,Clutch).meetAndWin;
            // Hidden trap: a move from a winnable state into a lost one that still plays on for 3+ moves with no visible threat.
            r.HiddenTrapRate=g.EdgeEvent(casual,wC,(n,e)=>{var c=g.Nodes[e.To];return n.Val==GraphValue.Win&&c.Val==GraphValue.Lose&&c.LongLose>=3&&c.NeededInZone==0&&n.NeededInZone==0;}).meet;
            // V5.1 comeback through FLASH SALE: a needed item was taken and the board alone no longer holds the goal, so only
            // future restock can bring the player back; readable when the Beginner model still recovers from there.
            bool BoardShort(State st)=>st.Remaining.Any(x=>x.Value>0&&st.Board.Count(ch=>ch==x.Key)<x.Value);
            if(RuleEngine.HasSale(l))
            {
                var sc=g.EdgeEvent(casual,wC,(n,e)=>e.NeededStolen>0&&g.Nodes[e.To].S.Outcome==Outcome.Playing&&BoardShort(g.Nodes[e.To].S)&&RuleEngine.SaleWavesLeft(l,g.Nodes[e.To].S)>0);
                r.SaleComebackExposure=sc.meet;r.SaleComebackWin=sc.meet==0?0:sc.meetAndWin/sc.meet;
            }
            {
                var bp=g.Policies(PlayerModels.Beginner);var wB=g.WinProb(bp,out _);
                var cbB=g.EdgeEvent(bp,wB,(n,e)=>e.NeededStolen>0);r.ComebackReadableWin=cbB.meet==0?0:cbB.meetAndWin/cbB.meet;
            }
            r.MissExposure=g.EdgeEvent(casual,wC,(n,e)=>e.Miss).meet;
            var rel=g.EdgeEvent(casual,wC,(n,e)=>e.Relocated);r.RelocationExposure=rel.meet;
            r.RelocationThreatRate=rel.meet==0?0:g.EdgeEvent(casual,wC,(n,e)=>e.RelocatedThreat).meet/rel.meet;
            r.RelocationAfterMiss=MissThenRelocate(g,casual);
            // Distinct ways to win: winning end states grouped by length, items lost to the rival and restock history.
            r.StrategyClusters=g.Nodes.Where(n=>n.S.Outcome==Outcome.Win).Select(n=>n.S.Turn+"|"+n.S.Stolen+"|"+n.Hist).Distinct().Count();
            if(RuleEngine.HasSale(l))
            {
                var ew=g.EdgeEvent(casual,wC,(n,e)=>e.Waves.Any(w=>w.Landed==0));
                r.EmptyWaveExposure=ew.meet;double lose=Math.Max(1e-12,1-wC[0]-r.Unknown);
                r.EmptyWaveLossShare=Clamp((ew.meet-ew.meetAndWin)/lose);
                double fromWin=0,all=0;
                for(int k=0;k<g.Nodes.Count;k++){var n=g.Nodes[k];for(int i=0;i<n.Out.Count;i++){var e=n.Out[i];if(!e.Waves.Any(w=>w.Landed==0))continue;double q=occ[k]*casual[k][i];all+=q;if(n.Val==GraphValue.Win)fromWin+=q;}}
                r.EmptyWaveFromWinnable=all==0?0:fromWin/all;
                if(r.EmptyWaveExposure>.05)r.Notes.Add("empty wave seen by "+Pc(r.EmptyWaveExposure)+" of Casual plays");
                if(r.EmptyWaveLossShare>.25)r.Notes.Add("empty wave in "+Pc(r.EmptyWaveLossShare)+" of Casual losses ("+Pc(r.EmptyWaveFromWinnable)+" fired from a still-winnable state)");
            }
            double stolen=0;for(int k=0;k<g.Nodes.Count;k++){var n=g.Nodes[k];for(int i=0;i<n.Out.Count&&casual[k].Length>i;i++)stolen+=occ[k]*casual[k][i]*n.Out[i].NeededStolen;}
            r.ExpectedNeededStolen=stolen;
            r.StockMargin=Margin(l,RuleEngine.Start(l));

            if(r.HasSale)SaleFacts(l,g,r,casual,occ,wC);
            if(r.HasSale&&timed&&!V5Config.SkipTimingGraphs)
            {
                var slow=ExperienceGraph.Build(l,budget,TimingPolicy.NeverExpired);
                r.SlowTimingChecked=slow.Complete;
                r.AllWinsRefilledSlowTiming=slow.Complete&&!slow.Nodes.Any(n=>n.S.Outcome==Outcome.Win&&(n.Hist&0b0101)!=0);
                if(V5Config.V52)
                {
                    var any=ExperienceGraph.Build(l,budget*2,TimingPolicy.AnyTiming);
                    r.AnyTimingChecked=any.Complete;r.AnyTimingStates=any.Nodes.Count;
                    r.AllWinsRefilledAnyTiming=any.Complete&&!any.WinWithoutRefill;r.NoEmptyWaveAnyTiming=any.Complete&&!any.WinAfterEmptyWave;
                }
            }
            r.Charge=ChargeAnalysis.Analyze(l,g,r);
            Axes(l,r);
            Gates(l,r);
            if(timelines)r.Timelines=Timelines(l,g,casual,wC);
            return r;
        }

        // Stock margin of the needed items: (shelf + future sale supply - still needed) / still needed (0 = exactly enough).
        public static double Margin(Level l,State s)
        {
            int need=s.Remaining.Values.Sum();if(need==0)return 1;
            var supply=RuleEngine.SaleSupply(l,s);int have=0;
            foreach(var g in s.Remaining.Where(x=>x.Value>0))have+=Math.Min(s.Board.Count(c=>c==g.Key)+(supply.TryGetValue(g.Key,out int x)?x:0),g.Value*3);
            return (have-need)/(double)need;
        }

        static void SaleFacts(Level l,ExperienceGraph g,V5Report r,double[][] pol,double[] occ,double[] win)
        {
            var wins=g.Nodes.Where(n=>n.S.Outcome==Outcome.Win).ToList();
            r.WinStates=wins.Count;
            r.WinsWithoutRefill=wins.Count(n=>(n.Hist&0b0101)!=0);   // a history with landed = 0
            r.WinsAfterEmptyWave=wins.Count(n=>(n.Hist&0b1100)!=0);  // a history with an empty wave
            r.AllWinsRefilled=r.WinsWithoutRefill==0;r.EmptyWaveOnWinPath=r.WinsAfterEmptyWave>0;
            int waves=l.saleWaves.Length;
            var triggerTurn=new double[waves];var fire=new double[waves];var landed=new double[waves];var empty=new double[waves];var carryOut=new double[waves];var disc=new double[waves];
            var rel=new double[waves];var casc=new double[waves];var into=new double[waves];var fresh=new double[waves];var space=new double[waves];
            var gMin=Enumerable.Repeat(double.MaxValue,waves).ToArray();var gArr=new double[waves];var gEmpty=new double[waves];
            var dist=new Dictionary<int,double>[waves];for(int w=0;w<waves;w++)dist[w]=new Dictionary<int,double>();
            double dead=0,post=0,postW=0;
            for(int k=0;k<g.Nodes.Count;k++)
            {
                var n=g.Nodes[k];
                for(int i=0;i<n.Out.Count;i++)
                {
                    var e=n.Out[i];double p=occ[k]*(pol[k].Length>i?pol[k][i]:0);
                    var c=g.Nodes[e.To];
                    if(c.S.Outcome==Outcome.Lose&&c.S.Reason=="dead-board"&&c.S.NextSaleWave<waves)dead+=p;
                    foreach(var w in e.Waves)
                    {
                        gArr[w.Wave]++;gMin[w.Wave]=Math.Min(gMin[w.Wave],w.Landed);if(w.Landed==0)gEmpty[w.Wave]++;
                        if(p==0)continue;
                        triggerTurn[w.Wave]+=p*c.S.Turn;fire[w.Wave]+=p;landed[w.Wave]+=p*w.Landed;if(w.Landed==0)empty[w.Wave]+=p;carryOut[w.Wave]+=p*w.CarryOut;disc[w.Wave]+=p*w.Discarded;
                        rel[w.Wave]+=p*w.GoalRelevant;if(w.Cascade)casc[w.Wave]+=p;if(w.IntoZone)into[w.Wave]+=p;if(w.FreshTargetIntoZone)fresh[w.Wave]+=p;
                        dist[w.Wave][w.Landed]=dist[w.Wave].TryGetValue(w.Landed,out double d)?d+p:p;
                        space[w.Wave]+=p*w.Space;
                        if(w.Wave==0&&c.Val!=GraphValue.Unknown){postW+=p;if(c.Val==GraphValue.Win)post+=p;}
                    }
                }
            }
            r.PreSaleDeadlockRate=dead;r.PostSaleSolvability=postW==0?0:post/postW;r.SaleReach=fire[0];
            double totLanded=0,totPlanned=0,totRel=0;int meaningful=0;
            r.Waves=new WaveReport[waves];
            for(int w=0;w<waves;w++)
            {
                var sw=l.saleWaves[w];double f=fire[w];
                var x=new WaveReport{Wave=w+1,Turn=sw.turn,Planned=sw.drops.Sum(d=>d.items.Length),Reach=f,Columns=sw.drops.Length,
                    Drops=string.Join(",",sw.drops.Select(d=>"c"+d.column+":"+d.items)),
                    GraphLandedMin=gArr[w]==0?0:gMin[w],GraphEmptyShare=gArr[w]==0?0:gEmpty[w]/gArr[w]};
                if(f>0)
                {
                    x.MeanTriggerTurn=triggerTurn[w]/f;
                    x.LandedMean=landed[w]/f;x.EmptyRate=empty[w]/f;x.CarryMean=carryOut[w]/f;x.DiscardMean=disc[w]/f;x.GoalRelevantMean=rel[w]/f;
                    x.CascadeRate=casc[w]/f;x.IntoZoneRate=into[w]/f;x.FreshTargetIntoZoneRate=fresh[w]/f;x.ExpectedSpaceMean=space[w]/f;
                    x.LandedMin=dist[w].Keys.Min();x.LandedMax=dist[w].Keys.Max();
                    int top=dist[w].Keys.Max();x.LandedDistribution=Enumerable.Range(0,top+1).Select(k=>dist[w].TryGetValue(k,out double d)?d/f:0).ToArray();
                    x.Efficiency=x.Planned==0?0:Math.Min(1,x.LandedMean/x.Planned);
                }
                totLanded+=landed[w];totPlanned+=f*x.Planned;totRel+=rel[w];
                if(f>=.5&&x.LandedMean>=2&&(x.GoalRelevantMean>=1||x.CascadeRate>=.3))meaningful++;
                r.Waves[w]=x;
            }
            r.RefillEfficiency=totPlanned==0?0:Math.Min(1,totLanded/totPlanned);
            r.EffectiveSupply=totLanded==0?0:totRel/totLanded;
            r.MeaningfulWaves=meaningful;
            r.ContestedRestockRate=r.Waves.Length==0?0:r.Waves.Max(w=>w.FreshTargetIntoZoneRate);
        }

        // Casual P(an empty-handed grab happens and later an adaptive zone is announced somewhere else): the full
        // "rescued -> SOLD OUT -> missed -> new zone" story, tracked with a two-state flag along the policy.
        static double MissThenRelocate(ExperienceGraph g,double[][] pol)
        {
            int n=g.Nodes.Count;var a=new double[n];var b=new double[n];   // a: P(story completes | no miss yet), b: | miss seen
            for(int k=n-1;k>=0;k--)
            {
                var x=g.Nodes[k];
                for(int i=0;i<x.Out.Count;i++)
                {
                    var e=x.Out[i];double p=pol[k].Length>i?pol[k][i]:0;if(p==0)continue;
                    b[k]+=p*(e.Relocated?1:b[e.To]);
                    a[k]+=p*(e.Miss?(e.Relocated?1:b[e.To]):a[e.To]);
                }
            }
            return a[0];
        }

        static double Bell(double x,double centre,double width)=>Clamp(1-Math.Abs(x-centre)/width);

        static void Axes(Level l,V5Report r)
        {
            int goal=l.goals.Sum(x=>x.count);
            double practical=1-(.3*r.BeginnerWin+.5*r.CasualWin+.2*r.ExperiencedWin);
            double forgiveness=1-r.Forgiveness;
            double criticality=r.CriticalDecisionRate;
            double depth=.4*Clamp(((r.MinMoves??0)-2)/8.0)+.6*Clamp(1-r.GreedyWin);
            double rival=.5*Clamp(2*r.ExpectedNeededStolen/Math.Max(1,goal))+.5*Clamp(r.ThreatExposure);
            double stock=Clamp(1-r.StockMargin/.6);
            double mech=Clamp(SaleAnalysis.Complexity(l)/5);
            r.DifficultyParts=new[]{practical,forgiveness,criticality,depth,rival,stock,mech};
            r.DifficultyRaw=100*r.DifficultyParts.Select((x,k)=>x*V5Config.DifficultyWeights[k]).Sum();
            r.Classifier=V5Config.Classifier;r.Behaviour=V5Config.Behaviour(r.CasualWin);
            if(!V5Config.V51)
            {
                r.Difficulty=r.DifficultyRaw;r.Measured=r.Structural=V5Config.Classify(r.Difficulty);
                double edge=V5Config.ClassFloor.Skip(1).Select(b=>Math.Abs(r.Difficulty-b)).Min();
                r.Confidence=edge>=6?"High":edge>=3?"Medium":"Low";
            }
            else
            {
                double depth51=.5*Clamp(((r.MinMoves??0)-2)/6.0)+.5*Clamp((r.ExperiencedWin-r.GreedyWin)/.8);
                var cal=new[]{practical,forgiveness,criticality,depth51,rival,stock,mech};
                r.Difficulty=100*cal.Select((x,k)=>Clamp(x/V5Config.FairCeiling[k])*V5Config.DifficultyWeights[k]).Sum();
                r.Structural=V5Config.ClassifyV51(r.Difficulty);
                r.Measured=(DifficultyClass)Math.Min((int)r.Structural,(int)r.Behaviour);
                double edge=V5Config.ClassFloorV51.Skip(1).Select(b=>Math.Abs(r.Difficulty-b)).Min();
                double cedge=V5Config.CasualWinFloor.Select(b=>Math.Abs(r.CasualWin-b)).Min();
                r.Confidence=r.Structural==r.Behaviour&&edge>=5&&cedge>=.05?"High":Math.Abs((int)r.Structural-(int)r.Behaviour)<=1&&edge>=2.5?"Medium":"Low";
            }

            double timePressure=(l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed)?1:0;
            r.Tension=100*(.30*Clamp(r.NearLossExposure*1.5)+.25*Clamp(r.ThreatExposure)+.15*Clamp(r.ClutchOpportunity*3)+.15*rival+.15*timePressure);

            bool hasRival=(l.rivalEvents?.Length??0)>0;
            double[] forgTarget={.85,.7,.55,.45};
            var q=r.QualityParts;
            q["choice"]=.7*Bell(r.CriticalDecisionRate,.35,.4)+.3*Bell(r.WinningFirstMoveRatio,.6,.6);
            q["satisfaction"]=.5*Clamp(r.CascadeMoveShare*3)+.3*(r.HasSale?r.Waves.Select(w=>w.CascadeRate).DefaultIfEmpty(0).Max():Clamp(r.CascadeMoveShare*3))+.2*Clamp(r.CollectPerMove/6);
            q["rival"]=!hasRival?0:.5*Clamp(r.ThreatExposure*1.5)+.5*r.RescueOpportunityRate;
            q["tension"]=Clamp(r.NearLossExposure*2)*(.4+.6*r.NearLossRecoverability);
            q["fairness"]=Bell(r.Forgiveness,forgTarget[(int)r.Target],.5)*(1-Clamp(r.HiddenTrapRate*10))*(.5+.5*r.RecoverableMistakeShare);
            q["sale"]=!r.HasSale?0:.35*r.RefillEfficiency+.25*r.EffectiveSupply+.2*r.PostSaleSolvability+.2*Clamp(r.MeaningfulWaves/Math.Max(1.0,r.Waves.Length));
            double frac=r.HasSale&&r.ExpectedTurns>0?r.Waves[0].MeanTriggerTurn/r.ExpectedTurns:.4;
            q["pacing"]=!r.HasSale?.6:Bell(frac,.4,.5);
            q["clarity"]=.6*(1-Clamp(r.HiddenTrapRate*8))+.4*(hasRival&&r.RescueOpportunityRate>0?r.RescueReadability:1)-.1*Clamp(SaleAnalysis.Complexity(l)/6-.5);
            q["comeback"]=r.ComebackExposure==0?(r.HasSale&&r.StockMargin<=0?.5:0):Clamp(r.ComebackWin)*Clamp(r.ComebackExposure*4);
            q["novelty"]=.5;   // set by the progression stage (needs the neighbours)
            foreach(var k in V5Config.QualityKeys)q[k]=Clamp(q[k]);
            var w=V5Config.QualityProfile(r.Intent);
            r.Quality=100*V5Config.QualityKeys.Select((k,i)=>q[k]*w[i]).Sum();
        }

        static void Gates(Level l,V5Report r)
        {
            var f=r.HardFails;int t=(int)r.Target;
            if(r.DisplayLevel<=3&&r.HasSale)f.Add("sale-before-level-4");
            if(r.DisplayLevel>=4)
            {
                if(!r.HasSale)f.Add("no-flash-sale");
                else
                {
                    if(!r.AllWinsRefilled)f.Add("win-without-refill ("+r.WinsWithoutRefill+"/"+r.WinStates+" win states)");
                    if(r.EmptyWaveOnWinPath)f.Add("empty-wave-on-win-path ("+r.WinsAfterEmptyWave+" win states)");
                    if(r.SlowTimingChecked&&!r.AllWinsRefilledSlowTiming)f.Add("win-without-refill-slow-timing");
                    if((l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed)&&!r.SlowTimingChecked&&!V5Config.SkipTimingGraphs)f.Add("slow-timing-incomplete");
                    if(V5Config.V52&&!V5Config.SkipTimingGraphs&&(l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed))
                    {
                        if(!r.AnyTimingChecked)f.Add("any-timing-incomplete");
                        else{if(!r.AllWinsRefilledAnyTiming)f.Add("win-without-refill-some-timing");if(!r.NoEmptyWaveAnyTiming)f.Add("empty-wave-on-win-some-timing");}
                    }
                    if(r.PreSaleDeadlockRate>V5Config.PreSaleDeadlockMax)f.Add("pre-sale-deadlock "+Pc(r.PreSaleDeadlockRate));
                    if(r.SaleReach<.9)f.Add("sale-rarely-reached "+Pc(r.SaleReach));
                    // Intelligent refill: a wave the Casual player usually reaches must land most of what the HUD announces
                    // (overflow discarded or carried is waste the player sees counted down to nothing).
                    foreach(var w in r.Waves)if(w.Reach>=.5&&w.Efficiency<(r.Intent==V5Intent.Preparation?.5:.6))f.Add("refill-waste wave "+w.Wave+" "+Pc(w.Efficiency));
                    var c=r.Charge;
                    if(V5Config.ChargeGates&&c!=null&&!l.AnalyzePriorRetarget)
                    {
                        if(c.StarvedExposure>V5Config.StarvedMax)f.Add("charge-starved "+Pc(c.StarvedExposure));
                        if(c.MinPureCharge>V5Config.ForcedChargeMax)f.Add("forced-charge-moves "+c.MinPureCharge);
                        if(c.PureChargeShare>V5Config.PureChargeMax)f.Add("charge-grind "+Pc(c.PureChargeShare));
                        if(r.DisplayLevel>=5&&c.ChoiceRate<V5Config.ChoiceFloor)f.Add("no-list-sale-choice "+Pc(c.ChoiceRate));
                    }
                }
            }
            if(r.CasualWin<V5Config.CasualWinFloor[t])f.Add("casual-win "+Pc(r.CasualWin)+" < "+Pc(V5Config.CasualWinFloor[t]));
            if(r.ExperiencedWin<V5Config.SkilledWinFloor[t])f.Add("skilled-win "+Pc(r.ExperiencedWin)+" < "+Pc(V5Config.SkilledWinFloor[t]));
            if(r.HiddenTrapRate>V5Config.TrapCeiling[t])f.Add("hidden-trap "+Pc(r.HiddenTrapRate)+" > "+Pc(V5Config.TrapCeiling[t]));
            if(r.Measured!=r.Target)f.Add("difficulty "+r.Measured+" ("+r.Difficulty.ToString("0.0",CultureInfo.InvariantCulture)+") != target "+r.Target);
            // V5.1 Super Hard has to be deep, not just hard to win: a longer plan, skill that pays (Skilled far above Casual),
            // more than one way to win and real decisions.
            if(V5Config.V51&&r.Target==DifficultyClass.SuperHard)
            {
                var why=new List<string>();
                if((r.MinMoves??0)<4)why.Add("min "+r.MinMoves);
                if(r.ExperiencedWin-r.CasualWin<.3)why.Add("skill gap "+Pc(r.ExperiencedWin-r.CasualWin));
                if(r.StrategyClusters<2)why.Add("one way to win");
                if(r.CriticalDecisionRate<.5)why.Add("critical "+Pc(r.CriticalDecisionRate));
                if(why.Count>0)f.Add("superhard-shallow ("+string.Join(", ",why)+")");
            }
            // No single hard-to-see solution: enough winning openings and winning paths for the class.
            if(r.WinningFirstMoveRatio<V5Config.OpeningFloor[t])f.Add("winning-openings "+Pc(r.WinningFirstMoveRatio)+" < "+Pc(V5Config.OpeningFloor[t]));
            if(r.PathDiversityLog10<Math.Log10(V5Config.MinWinningPaths))f.Add("single-solution ("+Math.Round(Math.Pow(10,r.PathDiversityLog10))+" winning paths)");
            // Fairness and clarity are mandatory: a high soft score never buys them back.
            if(r.QualityParts.TryGetValue("fairness",out double fair)&&fair<V5Config.FairnessFloor)f.Add("fairness "+fair.ToString("0.00",CultureInfo.InvariantCulture)+" < "+V5Config.FairnessFloor.ToString("0.00",CultureInfo.InvariantCulture));
            if(r.QualityParts.TryGetValue("clarity",out double clear)&&clear<V5Config.ClarityFloor)f.Add("clarity "+clear.ToString("0.00",CultureInfo.InvariantCulture)+" < "+V5Config.ClarityFloor.ToString("0.00",CultureInfo.InvariantCulture));

            var g=r.IntentFails;bool rival=(l.rivalEvents?.Length??0)>0;
            switch(r.Intent)
            {
                case V5Intent.IntroSale:
                    if(r.Waves.Length>0&&r.Waves[0].Efficiency<.8)g.Add("intro-wave-efficiency "+Pc(r.Waves[0].Efficiency));
                    if(r.Waves.Length!=1)g.Add("intro-has-one-wave");break;
                case V5Intent.Satisfaction:case V5Intent.Relief:case V5Intent.Release:case V5Intent.Reward:
                    if(r.CascadeMoveShare<.12&&r.Waves.All(w=>w.CascadeRate<.5))g.Add("little-cascade");
                    if(r.RefillEfficiency<.75)g.Add("refill-efficiency "+Pc(r.RefillEfficiency));break;
                case V5Intent.GravityRescue:
                    if(r.RescueOpportunityRate<.3)g.Add("rescue-rare");
                    if(r.GravityRescueShare+r.CascadeRescueShare<.2)g.Add("no-gravity-rescue");
                    else if(V5Config.V52)GravityGate(r,g);break;
                case V5Intent.Surprise:if(!rival)g.Add("no-rival");break;
                case V5Intent.Rescue:case V5Intent.CriticalRescue:
                    if(!rival)g.Add("no-rival");else if(r.RescueOpportunityRate<.3)g.Add("rescue-rare");
                    if(rival&&r.Intent==V5Intent.CriticalRescue&&r.RescueStakes<.25&&r.CriticalRescueShare<.3)g.Add("rescue-low-stakes "+Pc(r.RescueStakes));
                    if(rival&&V5Config.V52&&r.RescueOpportunityRate>=.3)RescueGate(r,g);break;
                case V5Intent.Tension:
                    if(r.NearLossExposure<.1)g.Add("near-loss-rare "+Pc(r.NearLossExposure));
                    if(r.NearLossRecoverability<.5)g.Add("near-loss-unrecoverable");break;
                case V5Intent.Clutch:
                    if(r.ClutchOpportunity<.05)g.Add("clutch-rare "+Pc(r.ClutchOpportunity));break;
                case V5Intent.Comeback:
                    if(r.ComebackExposure<.1)g.Add("rarely-behind "+Pc(r.ComebackExposure));
                    if(r.ComebackWin<.3)g.Add("comeback-unlikely "+Pc(r.ComebackWin));
                    if(r.HasSale&&(r.SaleComebackExposure<.05||r.SaleComebackWin<.3))g.Add("comeback-without-sale "+Pc(r.SaleComebackExposure));break;
                case V5Intent.Preparation:
                    if(r.HasSale&&(r.PostSaleSolvability>.97||r.PostSaleSolvability<.3))g.Add("preparation-stakes "+Pc(1-r.PostSaleSolvability));break;
                case V5Intent.Competition:
                    if(!rival)g.Add("no-rival");
                    else if(r.HasSale&&r.ContestedRestockRate<.3)g.Add("restock-not-contested "+Pc(r.ContestedRestockRate));break;
                case V5Intent.Territory:
                    if(!(l.rivalEvents??Array.Empty<RivalEvent>()).Any(e=>RuleEngine.IsAdaptive(e)||e.zoneMode==ZoneMode.Shrink))g.Add("no-adaptive-zone");
                    // V5.1: the adaptive zone has to move in play (Casual), and the new zone has to hold goods worth defending.
                    else if((l.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsAdaptive)&&(r.RelocationExposure<.15||r.RelocationThreatRate<.5))g.Add("adaptive-zone-static "+Pc(r.RelocationExposure));
                    // The full story (player rescues, the rival grabs an empty zone, the next cycle is announced elsewhere) has to be
                    // a common way the level plays, not a corner case.
                    else if(V5Config.V51&&(l.rivalEvents??Array.Empty<RivalEvent>()).Any(e=>RuleEngine.IsAdaptive(e)&&e.after>0)&&r.RelocationAfterMiss<.1)g.Add("adaptive-story-rare "+Pc(r.RelocationAfterMiss));break;
                case V5Intent.Achievement:case V5Intent.Climax:
                    if(r.CriticalDecisionRate<.2)g.Add("few-critical-decisions");break;
            }
            if(r.Intent!=V5Intent.Teaching&&r.Intent!=V5Intent.Relief&&r.Intent!=V5Intent.Release&&r.Intent!=V5Intent.Reward&&r.Intent!=V5Intent.Satisfaction
               &&r.Intent!=V5Intent.IntroSale&&!rival)g.Add("no-rival-interaction");
            if(r.HasSale&&r.MeaningfulWaves<1)g.Add("no-meaningful-wave");
            // Every wave needs a role: one the Casual player usually reaches must land a useful restock; one nobody
            // reaches is dead weight (the HUD would count down to nothing).
            foreach(var w in r.Waves)
            {
                if(w.Reach<.3)g.Add("unused-wave W"+w.Wave+" "+Pc(w.Reach));
                else if(w.Reach>=.5&&!(w.LandedMean>=2&&(w.GoalRelevantMean>=1||w.CascadeRate>=.3)))g.Add("wave-without-purpose W"+w.Wave);
            }
        }

        // Representative play-throughs: most likely move of a player model at each step (ties: first). Predicted from
        // gameplay metrics, not measured emotions.
        static List<Timeline> Timelines(Level l,ExperienceGraph g,double[][] casual,double[] wC)
        {
            var list=new List<Timeline>();
            Timeline Walk(string name,Func<XNode,int,int> pick)
            {
                var t=new Timeline{Name=name};int k=0;int guard=0;
                while(g.Nodes[k].S.Outcome==Outcome.Playing&&g.Nodes[k].Out.Count>0&&guard++<40)
                {
                    var n=g.Nodes[k];int i=pick(n,k);if(i<0)break;var e=n.Out[i];var c=g.Nodes[e.To];
                    var ev=new List<string>{e.MatchWaves>=2?"Cascade x"+e.MatchWaves:"Match "+e.Collected};
                    if(e.Rescue>0)ev.Add(e.MatchWaves>=2?"Cascade rescue":e.SwapInThreat?"Direct rescue":"Gravity rescue");
                    if(e.Stolen>0)ev.Add("Rival took "+e.Stolen+(e.NeededStolen>0?" ("+e.NeededStolen+" needed)":""));
                    foreach(var w in e.Waves)ev.Add("SALE wave "+(w.Wave+1)+": "+w.Landed+"/"+w.Planned+" landed"+(w.Cascade?", cascade":""));
                    string threat=c.NeededInZone==0?"low":c.DueThreat?"high (due)":"medium";
                    string sale=!RuleEngine.HasSale(l)?"-":RuleEngine.SaleWavesLeft(l,c.S)==0?"all waves in":"wave "+(c.S.NextSaleWave+1)+" in "+RuleEngine.SaleMovesLeft(l,c.S);
                    string exp=c.S.Outcome==Outcome.Win?"achievement":c.S.Outcome==Outcome.Lose?"loss":e.Rescue>0?"relief (rescue)":e.NeededStolen>0?"setback":
                        e.Waves.Any(w=>w.Landed>0)?"restock":c.NeededInZone>0&&c.DueThreat?"pressure":e.MatchWaves>=2?"satisfaction":"steady";
                    t.Steps.Add(new TimelineStep{Turn=c.S.Turn,Event=string.Join("; ",ev),Threat=threat,Sale=sale,WinPotential=wC[e.To],Experience=exp});
                    k=e.To;
                }
                t.Outcome=g.Nodes[k].S.Outcome.ToString();return t;
            }
            int ArgMax(double[] p){int b=-1;double v=-1;for(int i=0;i<p.Length;i++)if(p[i]>v+1e-12){v=p[i];b=i;}return b;}
            list.Add(Walk("Optimal",(n,k)=>{int b=-1,d=int.MaxValue;for(int i=0;i<n.Out.Count;i++){var c=g.Nodes[n.Out[i].To];if(c.Val==GraphValue.Win&&c.DistWin<d){d=c.DistWin;b=i;}}return b;}));
            list.Add(Walk("Typical (Casual)",(n,k)=>ArgMax(casual[k])));
            var beginner=g.Policies(PlayerModels.Beginner);
            list.Add(Walk("Beginner",(n,k)=>ArgMax(beginner[k])));
            return list;
        }
    }
}
