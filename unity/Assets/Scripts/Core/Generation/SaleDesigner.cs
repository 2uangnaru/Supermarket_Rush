using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // FLASH SALE archetypes. Each one is a reason to restock, not a decoration:
    // IntroSale: the list cannot be finished from the shelf alone; one generous wave brings the rest.
    // ComboSale: restocked items fall into matches (cascade for the player).
    // SalePreparation: discard overflow, so clearing a column before the wave decides how much of it you get.
    // SaleComeback: the rival can take what you need; the sale is the way back.
    // LastChanceSale: the list is only finishable once the last wave has arrived.
    // CompetitiveSale: restock lands where the rival is reaching, rescue the fresh stock too.
    // ReliefSale: a breather after a peak. No rival, short, generous: the wave lands into matches (satisfying cascade);
    // the sale may be optional (it adds options and combos, not pressure).
    public enum SaleIntent { IntroSale, ComboSale, SalePreparation, SaleComeback, LastChanceSale, CompetitiveSale, ReliefSale }

    public sealed class SaleSpec
    {
        public SaleIntent Intent;
        public int MinWaves=1,MaxWaves=1,FirstTurnMin=2,FirstTurnMax=4,GapMin=2,GapMax=4,MaxColumns=2,MinDrop=2,MaxDrop=3;
        public int MinExtra=1,MaxExtra=3;   // how much the sale item's goal exceeds the shelf
        public string Overflow=SaleRule.Carry;
        public int MinMoves=2,MaxMoves=8; public double MinOpening=0.4;
        public bool NeedsRival, NoRival;
        public int StateBudget=60000,BotBudget=60000;
        public static SaleSpec For(SaleIntent i)
        {
            switch(i)
            {
                case SaleIntent.IntroSale:return new SaleSpec{Intent=i,FirstTurnMin=2,FirstTurnMax=3,MaxColumns=1,MinDrop=2,MaxDrop=3,MinExtra=2,MaxExtra=3,MinMoves=2,MaxMoves=5,MinOpening=0.6};
                case SaleIntent.ComboSale:return new SaleSpec{Intent=i,MaxWaves=2,FirstTurnMin=2,FirstTurnMax=4,MaxColumns=2,MinDrop=2,MaxDrop=4,MinExtra=1,MaxExtra=3,MinMoves=2,MaxMoves=6,MinOpening=0.5};
                case SaleIntent.SalePreparation:return new SaleSpec{Intent=i,MaxWaves=2,FirstTurnMin=3,FirstTurnMax=4,MaxColumns=2,MinDrop=3,MaxDrop=4,MinExtra=2,MaxExtra=3,Overflow=SaleRule.Discard,MinMoves=3,MaxMoves=8,MinOpening=0.35};
                case SaleIntent.SaleComeback:return new SaleSpec{Intent=i,MaxWaves=2,FirstTurnMin=3,FirstTurnMax=5,MaxColumns=2,MinDrop=2,MaxDrop=3,MinExtra=1,MaxExtra=2,MinMoves=3,MaxMoves=8,NeedsRival=true,MinOpening=0.35};
                case SaleIntent.LastChanceSale:return new SaleSpec{Intent=i,MinWaves=2,MaxWaves=3,FirstTurnMin=2,FirstTurnMax=3,GapMin=2,GapMax=3,MaxColumns=2,MinDrop=2,MaxDrop=3,MinExtra=2,MaxExtra=3,MinMoves=4,MaxMoves=9,MinOpening=0.4};
                case SaleIntent.CompetitiveSale:return new SaleSpec{Intent=i,MaxWaves=2,FirstTurnMin=2,FirstTurnMax=3,MaxColumns=1,MinDrop=2,MaxDrop=3,MinExtra=1,MaxExtra=2,MinMoves=3,MaxMoves=8,MinOpening=0.35};
                case SaleIntent.ReliefSale:return new SaleSpec{Intent=i,MaxWaves=1,FirstTurnMin=1,FirstTurnMax=2,MaxColumns=2,MinDrop=3,MaxDrop=4,MinExtra=0,MaxExtra=1,MinMoves=2,MaxMoves=4,MinOpening=0.7,NoRival=true};
                default:throw new ArgumentException(i.ToString());
            }
        }
    }

    public sealed class SaleDraft
    {
        public Level Level; public SaleReport Report; public double Penalty; public List<string> Fails=new List<string>();
        public string Rationale; public int BaseId;
    }

    public static class SaleDesigner
    {
        // Graph-stage gates (cheap) then bot-stage gates. Thresholds are ĐỀ XUẤT, tuned on the experimental pack.
        public static double ReachFloor=0.8, DeadlockMax=0.15, DeadlockBeforeMax=SaleAnalysis.DeadlockBeforeFlag;
        public static int CompetitiveLead=1;   // moves the competitive rival announces before the first wave
        static double P(bool fail,double w,List<string> fails,string reason){if(fail){fails.Add(reason);return w;}return 0;}

        public static List<string> GraphGates(SaleSpec s,Level l,SaleReport r,out double pen)
        {
            var f=new List<string>();pen=0;
            if(!r.Complete){f.Add("search-incomplete");pen=1e5;return f;}
            if(r.Status!="solvable"){f.Add("unsolvable");pen=5e4;return f;}
            pen+=P(r.MinMoves<s.MinMoves,300,f,"minMoves<"+s.MinMoves);
            pen+=P(r.MinMoves>s.MaxMoves,300,f,"minMoves>"+s.MaxMoves);
            pen+=P(r.WinningFirstMoveRatio<s.MinOpening,400*(s.MinOpening-r.WinningFirstMoveRatio)+40,f,"opening<"+s.MinOpening);
            pen+=P(r.DeadlockSaleRate>DeadlockMax,300*(r.DeadlockSaleRate-DeadlockMax)+30,f,"deadlock-sale>"+DeadlockMax);
            // Prefer levels that cannot jam before the sale: a dead board before a wave is a loss (rescue off) or a
            // rule players may not expect (rescue on).
            pen+=P(r.DeadlockBeforeSaleRate>DeadlockBeforeMax,400*(r.DeadlockBeforeSaleRate-DeadlockBeforeMax)+40,f,"deadlock-before-sale>"+DeadlockBeforeMax);
            pen+=P(r.RescueOnly,800,f,"win-needs-deadlock");
            // The sale must be needed except where it is a relief / combo beat (it may just open options there).
            if(s.Intent!=SaleIntent.ComboSale&&s.Intent!=SaleIntent.ReliefSale)pen+=P(r.WavesNeeded<1,500,f,"sale-optional");
            switch(s.Intent)
            {
                case SaleIntent.IntroSale:
                    pen+=P(r.SolvableWithoutSale,500,f,"solvable-without-sale");
                    pen+=P(r.SaleCascadeRate<0.3,300*(0.3-r.SaleCascadeRate)+30,f,"cascade<0.3");
                    pen+=P(r.PostSaleSolvability<0.5,300*(0.5-r.PostSaleSolvability)+30,f,"post-sale<0.5");
                    break;
                case SaleIntent.ComboSale:
                    pen+=P(r.SaleCascadeRate<0.6,400*(0.6-r.SaleCascadeRate)+30,f,"cascade<0.6");
                    pen+=P(r.PostSaleSolvability<0.6,300*(0.6-r.PostSaleSolvability)+30,f,"post-sale<0.6");
                    break;
                case SaleIntent.SalePreparation:
                    pen+=P(r.PreparationStakes<0.25||r.PreparationStakes>0.75,400*Math.Abs(r.PreparationStakes-0.5)+20,f,"stakes-not-0.25..0.75");
                    pen+=P(r.MeaningfulChoiceRate<0.3,300*(0.3-r.MeaningfulChoiceRate)+20,f,"choice<0.3");
                    break;
                case SaleIntent.SaleComeback:
                    pen+=P(r.BehindShare<0.15,400*(0.15-r.BehindShare)+30,f,"rarely-behind");
                    pen+=P(r.ComebackPotential<0.4,400*(0.4-r.ComebackPotential)+30,f,"comeback<0.4");
                    pen+=P(r.SolvableWithoutSale,300,f,"solvable-without-sale");
                    break;
                case SaleIntent.LastChanceSale:
                    pen+=P(r.WavesNeeded<r.Waves,500,f,"win-before-last-wave");
                    pen+=P(r.PostSaleSolvability<0.4,300*(0.4-r.PostSaleSolvability)+30,f,"post-sale<0.4");
                    break;
                case SaleIntent.CompetitiveSale:
                    pen+=P(r.IntoZoneRate<0.3,400*(0.3-r.IntoZoneRate)+30,f,"restock-outside-zone");
                    // Review 12/12: a competitive level must not be winnable before the rival has acted.
                    pen+=P(r.WinBeforeRival,500,f,"win-before-rival");
                    // ...and the fresh stock must be what the rival wants, inside its zone (not just any restock nearby).
                    pen+=P(r.FreshTargetIntoZoneRate<0.25,400*(0.25-r.FreshTargetIntoZoneRate)+40,f,"fresh-target-not-contested");
                    pen+=P(r.PostSaleSolvability<0.4,300*(0.4-r.PostSaleSolvability)+30,f,"post-sale<0.4");
                    break;
                case SaleIntent.ReliefSale:
                    pen+=P((l.rivalEvents?.Length??0)>0,1000,f,"relief-has-rival");
                    pen+=P(r.SaleCascadeRate<0.6,400*(0.6-r.SaleCascadeRate)+30,f,"cascade<0.6");
                    pen+=P(r.PostSaleSolvability<0.7,300*(0.7-r.PostSaleSolvability)+30,f,"post-sale<0.7");
                    pen+=P(r.CascadeMoveShare<0.15,300*(0.15-r.CascadeMoveShare)+20,f,"cascade-moves<0.15");
                    break;
            }
            return f;
        }
        public static List<string> BotGates(SaleSpec s,SaleReport r,out double pen)
        {
            var f=new List<string>();pen=0;
            double reachG=r.ReachSale[(int)BotProfile.Greedy],reachR=r.ReachSale[(int)BotProfile.Random];
            var greedy=r.Bot(BotProfile.Greedy);var obj=r.Bot(BotProfile.Objective);var objNo=r.BotNoSale(BotProfile.Objective);
            pen+=P(double.IsNaN(reachG)||reachG<ReachFloor,300,f,"greedy-reach<"+ReachFloor);
            switch(s.Intent)
            {
                case SaleIntent.IntroSale:
                    pen+=P(reachR<0.7,200,f,"random-reach<0.7");
                    pen+=P(greedy.Win<0.6,300*(0.6-greedy.Win)+30,f,"greedy-win<0.6");
                    break;
                case SaleIntent.ComboSale:pen+=P(greedy.Win<0.4,300*(0.4-greedy.Win)+30,f,"greedy-win<0.4");break;
                case SaleIntent.ReliefSale:
                    pen+=P(greedy.Win<0.8,300*(0.8-greedy.Win)+30,f,"greedy-win<0.8");
                    pen+=P(r.Bot(BotProfile.Random).Win<0.5,300*(0.5-r.Bot(BotProfile.Random).Win)+30,f,"random-win<0.5");break;
                case SaleIntent.LastChanceSale:
                case SaleIntent.SalePreparation:
                    pen+=P(Math.Max(obj.Win,r.Bot(BotProfile.Lookahead).Win)<0.5,300,f,"planner-win<0.5");break;
                case SaleIntent.SaleComeback:
                case SaleIntent.CompetitiveSale:
                    pen+=P(objNo!=null&&obj.Win-objNo.Win<0.15,300,f,"objective-gain<0.15");break;
            }
            return f;
        }

        // Proposes the waves for one candidate. All randomness comes from rng.
        static Level Propose(Level baseLevel,SaleSpec s,GenRng rng)
        {
            var l=TimedRivalDesigner.Clone(baseLevel);
            var board=string.Concat(l.board);
            if(s.NoRival)l.rivalEvents=new RivalEvent[0];
            string pal=new string(board.Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray());
            char item;
            var rival=(l.rivalEvents??Array.Empty<RivalEvent>()).FirstOrDefault();
            if(s.NeedsRival&&rival==null)return null;
            if(s.NeedsRival&&l.goals.Any(g=>g.item==rival.target))item=rival.target[0];
            else item=l.goals.OrderByDescending(g=>g.count).ThenBy(g=>g.item).Skip(l.goals.Length>1?rng.Int(2):0).First().item[0];
            int extra=s.MinExtra+rng.Int(s.MaxExtra-s.MinExtra+1);
            var goal=l.goals.First(g=>g.item[0]==item);
            int shelf=board.Count(c=>c==item);
            // The shelf alone falls short by extra: the sale has to bring at least that much.
            goal.count=shelf+extra;
            int need=goal.count-shelf;
            int waves=s.MinWaves+rng.Int(s.MaxWaves-s.MinWaves+1);
            int turn=s.FirstTurnMin+rng.Int(s.FirstTurnMax-s.FirstTurnMin+1);
            var list=new List<SaleWave>();int supplied=0;
            for(int w=0;w<waves;w++)
            {
                bool last=w==waves-1;
                int cols=1+rng.Int(s.MaxColumns);
                var columns=Enumerable.Range(1,l.columns).OrderBy(_=>rng.Next()).Take(cols).OrderBy(c=>c).ToArray();
                var drops=new List<SaleDrop>();
                foreach(int c in columns)
                {
                    int len=s.MinDrop+rng.Int(s.MaxDrop-s.MinDrop+1);
                    var chars=new char[len];
                    int pattern=rng.Int(3); // 0: run of the sale item, 1: mixed, 2: other items around one sale item
                    for(int k=0;k<len;k++)
                    {
                        bool sale=pattern==0||(pattern==1&&rng.Int(2)==0)||(pattern==2&&k==len-1);
                        // LastChance keeps most of the needed stock for the last wave.
                        if(s.Intent==SaleIntent.LastChanceSale&&!last&&rng.Int(3)!=0)sale=false;
                        chars[k]=sale?item:pal[rng.Int(pal.Length)];
                    }
                    supplied+=chars.Count(x=>x==item);
                    drops.Add(new SaleDrop{column=c,items=new string(chars)});
                }
                if(last&&supplied<need)
                {
                    var d=drops[rng.Int(drops.Count)];
                    int add=Math.Min(need-supplied,SaleRule.MaxItems-d.items.Length);
                    d.items=new string(item,add)+d.items;supplied+=add;
                }
                list.Add(new SaleWave{turn=turn,drops=drops.ToArray()});
                turn+=s.GapMin+rng.Int(s.GapMax-s.GapMin+1);
            }
            if(supplied<need||turn>SaleRule.MaxTurn+s.GapMax)return null;
            if(s.Intent==SaleIntent.CompetitiveSale)
            {
                // Race for the fresh stock (review 12/12/2026): the rival lines up one move BEFORE the wave on the column the
                // wave restocks, and the wave tops that column with its target, so the fresh items land in the red zone and
                // the rival takes them unless the player uses them first. One red zone at a time (after any earlier threat).
                var first=list[0];var drop=first.drops.OrderByDescending(d=>d.items.Count(x=>x==item)).First();
                drop.items+=new string(item,2);if(drop.items.Length>SaleRule.MaxItems)drop.items=drop.items.Substring(drop.items.Length-SaleRule.MaxItems);
                var ev=(l.rivalEvents??Array.Empty<RivalEvent>()).ToList();
                ev.Add(new RivalEvent{triggerTurn=Math.Max(0,first.turn-CompetitiveLead),countdown=2+rng.Int(2),capacity=1+rng.Int(2),target=item.ToString(),
                    zone=Enumerable.Range(1,Math.Min(3,l.rows)).Select(r=>new Cell{row=r,column=drop.column}).ToArray(),after=ev.Count});
                l.rivalEvents=ev.ToArray();
            }
            l.saleWaves=list.ToArray();l.saleOverflow=s.Overflow==SaleRule.Carry?null:s.Overflow;
            l.expectedSolution=Array.Empty<Move>();l.verification=null;
            return l;
        }
        static Level Mutate(Level cur,SaleSpec s,GenRng rng)
        {
            var l=TimedRivalDesigner.Clone(cur);
            var w=l.saleWaves[rng.Int(l.saleWaves.Length)];
            string pal=new string(string.Concat(l.board).Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray());
            switch(rng.Int(4))
            {
                case 0:
                    int idx=Array.IndexOf(l.saleWaves,w);
                    int lo=idx==0?1:l.saleWaves[idx-1].turn+1,hi=idx==l.saleWaves.Length-1?SaleRule.MaxTurn:l.saleWaves[idx+1].turn-1;
                    w.turn=Math.Max(lo,Math.Min(hi,w.turn+(rng.Int(2)==0?-1:1)));break;
                case 1:
                {
                    var d=w.drops[rng.Int(w.drops.Length)];var x=d.items.ToCharArray();int k=rng.Int(x.Length);
                    char was=x[k];x[k]=pal[rng.Int(pal.Length)];d.items=new string(x);
                    if(SupplyShort(l))return null;break;
                }
                case 2:
                {
                    var d=w.drops[rng.Int(w.drops.Length)];
                    var free=Enumerable.Range(1,l.columns).Where(c=>w.drops.All(o=>o.column!=c)).ToList();
                    if(free.Count==0)return null;d.column=free[rng.Int(free.Count)];
                    w.drops=w.drops.OrderBy(o=>o.column).ToArray();break;
                }
                default:
                {
                    var d=w.drops[rng.Int(w.drops.Length)];var x=d.items.ToList();
                    if(x.Count>s.MinDrop&&rng.Int(2)==0)x.RemoveAt(rng.Int(x.Count));else if(x.Count<s.MaxDrop+1)x.Insert(rng.Int(x.Count+1),pal[rng.Int(pal.Length)]);
                    d.items=new string(x.ToArray());if(SupplyShort(l))return null;break;
                }
            }
            // Competitive: the rival announces CompetitiveLead moves before the first wave; keep it on the (possibly moved) wave.
            if(s.Intent==SaleIntent.CompetitiveSale&&l.rivalEvents.Length>0)l.rivalEvents[l.rivalEvents.Length-1].triggerTurn=Math.Max(0,l.saleWaves[0].turn-CompetitiveLead);
            return l;
        }
        static bool SupplyShort(Level l)
        {
            var start=RuleEngine.Start(l);
            return start.Outcome==Outcome.Lose;
        }

        public static string Explain(SaleSpec s,Level l,SaleReport r)
        {
            var parts=new List<string>();
            var g=l.goals.Select(x=>x.item+"×"+x.count);
            parts.Add(s.Intent+": "+l.saleWaves.Length+" wave(s) at cumulative charge "+string.Join("/",l.saleWaves.Select(w=>w.turn))+
                (l.saleOverflow==SaleRule.Discard?", overflow discarded":""));
            parts.Add(r.SolvableWithoutSale?"without the sale the list is still finishable (min "+r.MinMovesWithoutSale+" moves)":"without the sale the list cannot be finished: the shelf is short");
            parts.Add("min "+r.MinMoves+" moves, winning openings "+Math.Round(r.WinningFirstMoveRatio*100)+"%");
            parts.Add("restock cascades "+Math.Round(r.SaleCascadeRate*100)+"%, winnable when wave 1 lands "+Math.Round(r.PostSaleSolvability*100)+"%");
            if(r.BehindShare>0)parts.Add("behind-on-stock states "+Math.Round(r.BehindShare*100)+"%, still winnable "+Math.Round(r.ComebackPotential*100)+"%");
            if(r.IntoZoneRate>0)parts.Add("restock into red zone "+Math.Round(r.IntoZoneRate*100)+"%");
            if(r.ReachSale!=null)parts.Add("greedy reaches the sale "+Math.Round(r.ReachSale[(int)BotProfile.Greedy]*100)+"%");
            var obj=r.Bot(BotProfile.Objective);var objNo=r.BotNoSale(BotProfile.Objective);
            if(obj!=null&&objNo!=null)parts.Add("Objective bot win "+Math.Round(objNo.Win*100)+"% -> "+Math.Round(obj.Win*100)+"% with the sale");
            return string.Join("; ",parts);
        }

        // Designs sale waves on top of verified base levels. Same inputs => same drafts. log gets rejection reasons.
        public static List<SaleDraft> Design(IList<Level> bases,SaleIntent intent,ulong seed,int attempts,int want,int firstId=950,Action<string> log=null,SaleSpec spec=null)
        {
            var s=spec??SaleSpec.For(intent);
            var rng=new GenRng(GenRng.Mix(seed,"sale/"+intent));
            var result=new List<SaleDraft>();var seen=new HashSet<string>();
            var causes=new Dictionary<string,int>();
            Level best=null;double bestPen=double.MaxValue;List<string> bestFails=null;
            Level cur=null;double curPen=double.MaxValue;int stall=0;Level baseLevel=null;int baseIx=0;
            for(int attempt=0;attempt<attempts&&result.Count<want;attempt++)
            {
                bool fresh=cur==null||stall>25;
                if(fresh){baseLevel=bases[baseIx++%bases.Count];cur=null;curPen=double.MaxValue;stall=0;}
                Level cand;
                try{cand=fresh?Propose(baseLevel,s,rng):Mutate(cur,s,rng);RuleEngine.Validate(cand??throw new ArgumentException("none"));}
                catch(Exception){stall++;continue;}
                if(RuleEngine.Start(cand).Outcome!=Outcome.Playing){stall++;continue;}
                var rep=SaleAnalysis.Analyze(cand,s.StateBudget,s.BotBudget,false);
                var fails=GraphGates(s,cand,rep,out double pen);
                if(fails.Count>0&&pen<bestPen){best=cand;bestPen=pen;bestFails=fails;}
                if(fails.Count>0)
                {
                    foreach(var f in fails)causes[f]=causes.TryGetValue(f,out int n)?n+1:1;
                    if(pen<=curPen){stall=pen==curPen?stall+1:0;cur=cand;curPen=pen;}else stall++;
                    continue;
                }
                if(!seen.Add(LevelGenerator.CanonicalFingerprint(cand))){cur=null;continue;}
                var full=SaleAnalysis.Analyze(cand,s.StateBudget,s.BotBudget,true);
                var botFails=BotGates(s,full,out double botPen);
                if(botFails.Count>0)
                {
                    foreach(var f in botFails)causes[f]=causes.TryGetValue(f,out int n)?n+1:1;
                    if(botPen<=curPen){cur=cand;curPen=botPen;}else stall++;
                    continue;
                }
                cand.id=firstId+result.Count;
                cand.name=intent+" draft";
                cand.designIntent="GENERATED-DRAFT "+intent+": "+Explain(s,cand,full);
                LevelGenerator.Verify(cand);
                result.Add(new SaleDraft{Level=cand,Report=full,Rationale=Explain(s,cand,full),BaseId=baseLevel.id});
                log?.Invoke("accepted #"+result.Count+" at attempt "+attempt+" from base "+baseLevel.id);
                cur=null;
            }
            if(log!=null&&result.Count<want&&best!=null)log("closest rejected: base "+string.Join("/",best.board)+" goals "+string.Join(",",best.goals.Select(g=>g.item+g.count))+" waves "+string.Join(" | ",best.saleWaves.Select(w=>"T"+w.turn+" "+string.Join(",",w.drops.Select(d=>"c"+d.column+":"+d.items))))+" -> "+string.Join(", ",bestFails));
            if(log!=null)log("rejection causes: "+string.Join(", ",causes.OrderByDescending(k=>k.Value).Select(k=>k.Key+" ×"+k.Value)));
            return result;
        }
    }
}
