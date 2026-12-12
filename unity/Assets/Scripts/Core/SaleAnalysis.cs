using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Core
{
    // Authoring-time quality report of a FLASH SALE level (and of its no-sale twin, for comparison). Every number is a
    // property of the exact reachable state graph or of the exact bot distributions; none of them is a human win rate.
    public sealed class SaleReport
    {
        public bool Complete; public int States; public string Status; public int? MinMoves;
        public int Waves;
        // Hard facts about the sale.
        public bool SolvableWithoutSale; public int? MinMovesWithoutSale;
        public int WavesNeeded;            // fewest waves arrived at any winning end (0: the sale is optional)
        public bool PreSaleWin;            // a win exists before the first wave
        public bool WinBeforeRival;        // a win exists while some rival event has not acted yet (the threat can be skipped)
        // Choice quality.
        public double WinningFirstMoveRatio;
        public double MeaningfulChoiceRate; // winnable decision states where some move loses the level
        // Sale experience.
        public double PostSaleSolvability; // reachable states right after wave 1 that can still win
        public double PreparationStakes;   // 1 - PostSaleSolvability: how much play before the sale decides it
        public double SaleCascadeRate;     // wave arrivals whose restock makes a match
        public double DeadlockSaleRate;    // wave arrivals brought forward by a dead board
        public double DeadlockBeforeSaleRate; // reachable moves that leave no move while waves remain (lose, or early wave with saleRescue)
        public bool RescueOnly;            // saleRescue early and the level cannot be won with the rescue off (the win needs a dead board)
        public int? MinMovesWithoutRescue; // with saleRescue early: fewest moves with the rescue off (lower with rescue = shortcut)
        public double ComebackPotential;   // playing states short on board stock (supply needed) that can still win
        public double BehindShare;         // share of playing states that are short on board stock
        public double LateWinShare;        // winning ends reached only after the last wave
        public double IntoZoneRate;        // wave arrivals that restock a cell of an announced red zone
        public double FreshTargetIntoZoneRate; // wave arrivals that drop the rival's own target item inside its announced zone (real contest)
        public double CascadeMoveShare;    // reachable moves whose resolution has 2+ match waves (any source): satisfaction proxy
        public double MechanicComplexity;
        public BotReport[] Bots, BotsWithoutSale;
        public double[] ReachSale;         // per BotProfile: probability wave 1 arrives before the level ends
        public string[] Flags;
        public BotReport Bot(BotProfile p)=>Bots?.FirstOrDefault(b=>b.Profile==p);
        public BotReport BotNoSale(BotProfile p)=>BotsWithoutSale?.FirstOrDefault(b=>b.Profile==p);
    }

    public static class SaleAnalysis
    {
        // Share of reachable moves that may jam the board before a wave (a losing move like any other below this; ĐỀ XUẤT).
        public const double DeadlockBeforeFlag=0.02;
        public static Level WithoutSale(Level l)
        {
            var x=TimedRivalDesigner.Clone(l);x.saleWaves=null;x.saleOverflow=null;x.saleVisibility=null;x.saleRescue=null;return x;
        }
        // The fair no-sale counterpart for design comparison: same board and rival, but the list only asks for what
        // the shelf holds (goal capped at the board stock), so it stays finishable without a restock.
        public static Level EquivalentWithoutSale(Level l)
        {
            var x=WithoutSale(l);var board=string.Concat(x.board);
            x.goals=x.goals.Select(g=>new Goal{item=g.item,count=Math.Max(1,Math.Min(g.count,board.Count(c=>c==g.item[0])))}).ToArray();
            foreach(var e in x.rivalEvents)if(e.mode==RivalMode.Triggered)e.activateCount=Math.Min(e.activateCount,x.goals.First(g=>g.item==e.activateItem).count);
            return x;
        }
        // Mechanics a player has to keep in mind on this level (rough authoring scale, not a difficulty).
        public static double Complexity(Level l)
        {
            var ev=l.rivalEvents??Array.Empty<RivalEvent>();
            double c=ev.Length;
            if(ev.Any(RuleEngine.IsTimed))c+=1;
            if(ev.Any(RuleEngine.IsChained))c+=.5;
            if(ev.Any(e=>RuleEngine.IsAdaptive(e)||e.zoneMode==ZoneMode.Shrink))c+=1;
            if(RuleEngine.HasSale(l))c+=1+.5*(l.saleWaves.Length-1)+(l.saleOverflow==SaleRule.Discard?.5:0);
            return c;
        }

        // Wave text used by the Level Tool and the CLI: "T2 c4:EEEE | T4 c3:TT,c5:M" (turn, 1-based column: items,
        // first item lands lowest). Empty text = no sale.
        public static string FormatWaves(Level l)=>!RuleEngine.HasSale(l)?"":string.Join(" | ",l.saleWaves.Select(w=>"T"+w.turn+" "+string.Join(",",w.drops.Select(d=>"c"+d.column+":"+d.items))));
        public static SaleWave[] ParseWaves(string text)
        {
            if(string.IsNullOrWhiteSpace(text))return null;
            return text.Split('|').Select(part=>
            {
                var t=part.Trim().Split(new[]{' '},2,StringSplitOptions.RemoveEmptyEntries);
                if(t.Length!=2||!t[0].StartsWith("T"))throw new FormatException("Wave must look like \"T3 c2:EEE\": "+part.Trim());
                return new SaleWave{turn=int.Parse(t[0].Substring(1)),drops=t[1].Split(',').Select(d=>
                {
                    var p=d.Trim().Split(':');
                    if(p.Length!=2||!p[0].StartsWith("c"))throw new FormatException("Drop must look like \"c2:EEE\": "+d.Trim());
                    return new SaleDrop{column=int.Parse(p[0].Substring(1)),items=p[1].Trim()};
                }).ToArray()};
            }).ToArray();
        }
        public static SaleReport Analyze(Level l,int budget=200000,int botBudget=60000,bool bots=true)
        {
            var rep=new SaleReport{Waves=l.saleWaves?.Length??0,MechanicComplexity=Complexity(l)};
            var g=RescueGraph.Build(l,budget,false);
            rep.Complete=g.Complete;rep.States=g.Nodes.Count;
            var root=g.Root;
            rep.Status=root.Val==GraphValue.Win?"solvable":root.Val==GraphValue.Lose?"unsolvable":"unknown";
            rep.MinMoves=root.Val==GraphValue.Win?root.DistWin:(int?)null;
            rep.WinningFirstMoveRatio=root.Out.Count==0?0:root.WinSucc/(double)root.Out.Count;

            var playing=g.Nodes.Where(n=>n.S.Outcome==Outcome.Playing&&n.Expanded).ToList();
            int moves=0,cascadeMoves=0;
            foreach(var n in playing)foreach(var e in n.Out){moves++;if(RuleEngine.Play(l,n.S,e.Move).Frames.Count(f=>f.Kind==FrameKind.Match)>=2)cascadeMoves++;}
            rep.CascadeMoveShare=moves==0?0:cascadeMoves/(double)moves;
            var decisions=playing.Where(n=>n.Val==GraphValue.Win&&n.Out.Count>=2).ToList();
            rep.MeaningfulChoiceRate=decisions.Count==0?0:decisions.Count(n=>n.LoseSucc>0)/(double)decisions.Count;

            bool sale=RuleEngine.HasSale(l);
            var wins=g.Nodes.Where(n=>n.S.Outcome==Outcome.Win).ToList();
            rep.WavesNeeded=wins.Count==0?-1:wins.Min(n=>n.S.NextSaleWave);
            rep.PreSaleWin=wins.Any(n=>n.S.NextSaleWave==0);
            int events=l.rivalEvents?.Length??0;
            rep.WinBeforeRival=events>0&&wins.Any(n=>Enumerable.Range(0,events).Any(k=>RuleEngine.Activation(l,n.S,k)!=RivalStatus.Done));
            rep.LateWinShare=!sale||wins.Count==0?0:wins.Count(n=>n.S.NextSaleWave>=rep.Waves)/(double)wins.Count;
            if(sale)
            {
                int arrivals=0,cascades=0,early=0,intoZone=0,freshInto=0;var firstArrival=new HashSet<int>();
                int stuck=0,allMoves=0;
                foreach(var n in playing)foreach(var e in n.Out)
                {
                    allMoves++;var c=g.Nodes[e.To].S;
                    if(c.Outcome==Outcome.Lose&&c.Reason=="dead-board"&&c.NextSaleWave<rep.Waves)stuck++;
                    else if(c.NextSaleWave>n.S.NextSaleWave&&RuleEngine.Play(l,n.S,e.Move).Frames.Any(f=>f.Kind==FrameKind.Sale&&f.Source==SaleRule.Early))stuck++;
                }
                rep.DeadlockBeforeSaleRate=allMoves==0?0:stuck/(double)allMoves;
                if(l.saleRescue==SaleRule.RescueEarly)
                {
                    var off=TimedRivalDesigner.Clone(l);off.saleRescue=null;
                    var os=Solver.Solve(off,null,budget);
                    rep.RescueOnly=os.Status=="unsolvable";rep.MinMovesWithoutRescue=os.MinMoves;
                }
                foreach(var n in playing)foreach(var e in n.Out)
                {
                    var c=g.Nodes[e.To];
                    if(c.S.NextSaleWave==n.S.NextSaleWave)continue;
                    var frames=RuleEngine.Play(l,n.S,e.Move).Frames;
                    int si=-1;
                    for(int i=0;i<frames.Count;i++)
                    {
                        if(frames[i].Kind!=FrameKind.Sale)continue;
                        arrivals++;if(frames[i].Source==SaleRule.Early)early++;
                        if(i+1<frames.Count&&frames[i+1].Kind==FrameKind.Match&&frames[i+1].Source==SaleRule.Scheduled)cascades++;
                        var zones=new HashSet<int>(Enumerable.Range(0,l.rivalEvents?.Length??0).Where(k=>RuleEngine.Activation(l,c.S,k)>=0).SelectMany(k=>RuleEngine.Zone(l,c.S,k)));
                        if(frames[i].Cells.Any(zones.Contains))intoZone++;
                        var fr=frames[i];
                        if(Enumerable.Range(0,l.rivalEvents?.Length??0).Where(k=>RuleEngine.Activation(l,c.S,k)>=0)
                            .Any(k=>{var z=RuleEngine.Zone(l,c.S,k);char t=l.rivalEvents[k].target[0];return fr.Cells.Any(x=>z.Contains(x)&&fr.Board[x]==t);}))freshInto++;
                        si=i;
                    }
                    if(si>=0&&n.S.NextSaleWave==0)firstArrival.Add(e.To);
                }
                rep.SaleCascadeRate=arrivals==0?0:cascades/(double)arrivals;
                rep.DeadlockSaleRate=arrivals==0?0:early/(double)arrivals;
                rep.IntoZoneRate=arrivals==0?0:intoZone/(double)arrivals;
                rep.FreshTargetIntoZoneRate=arrivals==0?0:freshInto/(double)arrivals;
                var arrived=firstArrival.Select(i=>g.Nodes[i]).Where(n=>n.Val!=GraphValue.Unknown).ToList();
                rep.PostSaleSolvability=arrived.Count==0?0:arrived.Count(n=>n.Val==GraphValue.Win)/(double)arrived.Count;
                rep.PreparationStakes=arrived.Count==0?0:1-rep.PostSaleSolvability;
                var behind=playing.Where(n=>n.S.Remaining.Any(p=>n.S.Board.Count(c=>c==p.Key)<p.Value)).ToList();
                rep.BehindShare=playing.Count==0?0:behind.Count/(double)playing.Count;
                rep.ComebackPotential=behind.Count==0?0:behind.Count(n=>n.Val==GraphValue.Win)/(double)behind.Count;
                var twin=WithoutSale(l);
                var ts=Solver.Solve(twin,null,budget);
                rep.SolvableWithoutSale=ts.Status=="solvable";rep.MinMovesWithoutSale=ts.MinMoves;
                if(bots)rep.BotsWithoutSale=BotSimulation.EvaluateAll(twin,botBudget);
                rep.ReachSale=!bots?null:((BotProfile[])Enum.GetValues(typeof(BotProfile)))
                    .Select(p=>BotSimulation.Reach(l,p,s=>s.NextSaleWave>0,botBudget)).ToArray();
            }
            if(bots)rep.Bots=BotSimulation.EvaluateAll(l,botBudget);
            rep.Flags=Flags(l,rep).ToArray();
            return rep;
        }

        // Provisional authoring gates (ĐỀ XUẤT): a sale must be reached, matter and never be a hidden rescue.
        private static IEnumerable<string> Flags(Level l,SaleReport r)
        {
            if(!r.Complete)yield return "SEARCH_INCOMPLETE";
            if(r.Status!="solvable")yield return "NO_SOLUTION";
            if(!RuleEngine.HasSale(l))yield break;
            if(r.SolvableWithoutSale&&r.PreSaleWin)yield return "SALE_OPTIONAL";
            if(r.DeadlockSaleRate>.2)yield return "SALE_OFTEN_FROM_DEADLOCK";
            if(l.saleRescue!=SaleRule.RescueEarly&&r.DeadlockBeforeSaleRate>DeadlockBeforeFlag)yield return "DEADLOCK_BEFORE_SALE";
            if(r.RescueOnly)yield return "WIN_NEEDS_DEADLOCK";
            if(l.saleRescue==SaleRule.RescueEarly&&r.MinMoves!=null&&(r.MinMovesWithoutRescue==null||r.MinMoves<r.MinMovesWithoutRescue))yield return "DEADLOCK_SHORTCUT";
            double greedyReach=r.ReachSale==null?double.NaN:r.ReachSale[(int)BotProfile.Greedy];
            if(!double.IsNaN(greedyReach)&&greedyReach<.6)yield return "SALE_RARELY_REACHED";
            if(r.PostSaleSolvability<.25)yield return "SALE_ARRIVES_TOO_LATE";
            var obj=r.Bot(BotProfile.Objective);var objNo=r.BotNoSale(BotProfile.Objective);
            if(obj!=null&&objNo!=null&&obj.Complete&&objNo.Complete&&obj.Win-objNo.Win<.05&&r.SolvableWithoutSale)yield return "SALE_ADDS_LITTLE";
        }
    }
}
