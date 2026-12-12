using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;
using SupermarketRush.Presentation;

namespace SupermarketRush.Checks
{
    // FLASH SALE, SOLD OUT interaction and Adaptive Red Zone. Shared by .NET, Mono and Unity runners.
    public static class FlashSaleChecks
    {
        static Level L(string[] b,string goals,SaleWave[] w,string overflow=null,RivalEvent[] ev=null)=>new Level{id=900,name="check",rows=b.Length,columns=b[0].Length,board=b,
            goals=goals.Split(',').Select(g=>new Goal{item=g.Substring(0,1),count=int.Parse(g.Substring(1))}).ToArray(),rivalEvents=ev??new RivalEvent[0],saleWaves=w,saleOverflow=overflow};
        static SaleWave W(int t,params (int c,string s)[] d)=>new SaleWave{turn=t,drops=d.Select(x=>new SaleDrop{column=x.c,items=x.s}).ToArray()};
        static RivalEvent Ev(int countdown,char target,int capacity,params (int r,int c)[] zone)=>
            new RivalEvent{triggerTurn=0,countdown=countdown,capacity=capacity,target=target.ToString(),zone=zone.Select(p=>new Cell{row=p.r,column=p.c}).ToArray()};

        public static int Run(LevelCatalog catalog,LevelCatalog timePack,LevelCatalog salePack,Action<string> log)
        {
            int n=0;
            void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("FlashSale: "+message);}
            void Throws(Action a,string message){try{a();}catch(ArgumentException){n++;return;}throw new InvalidOperationException("FlashSale: "+message);}
            int Index(TurnResult t,FrameKind k)=>t.Frames.Select((f,i)=>(f,i)).Where(x=>x.f.Kind==k).Select(x=>x.i).DefaultIfEmpty(-1).First();

            // 1. Levels without a sale or an adaptive zone are untouched: no sale state, legacy keys, authored zones.
            foreach(var l in catalog.levels.Concat(timePack?.levels??Array.Empty<Level>()))
            {
                var s=RuleEngine.Start(l);
                Check(!RuleEngine.HasSale(l)&&RuleEngine.SaleWavesLeft(l,s)==0&&RuleEngine.SaleMovesLeft(l,s)==-1&&RuleEngine.SaleSupply(l,s).Count==0,"L"+l.id+" has no sale");
                Check(!s.Key.Contains("|s")&&!s.Key.Contains("|z"),"L"+l.id+" keeps the legacy state key");
                Check(FeelPlanner.SaleTracker(l,s)=="","L"+l.id+" shows no sale tracker");
                foreach(var m in l.expectedSolution)
                {
                    for(int k=0;k<l.rivalEvents.Length;k++)
                    {
                        var authored=l.rivalEvents[k].zone.Select(p=>RuleEngine.Index(l,p.row,p.column)).OrderBy(i=>i);
                        Check(RuleEngine.Zone(l,s,k).OrderBy(i=>i).SequenceEqual(authored),"L"+l.id+" fixed zone is the authored zone");
                    }
                    var t=RuleEngine.Play(l,s,m);Check(t.Frames.All(f=>f.Kind!=FrameKind.Sale),"L"+l.id+" never restocks");s=t.State;
                }
            }

            // 2. Validation: finite, ordered, in-range waves; sale fields need waves; zone modes need what they use.
            var good=L(new[]{"....",".C..","TTCM","MMTC"},"T6",new[]{W(1,(1,"TTT"))});
            RuleEngine.Validate(good);n++;
            Level Bad(Action<Level> f){var x=TimedRivalDesigner.Clone(good);f(x);return x;}
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(0,(1,"T"))})),"wave turn 0 rejected");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(2,(1,"T")),W(2,(2,"T"))})),"wave turns must increase");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(1,(1,"T"),(1,"M"))})),"one drop per column");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(1,(5,"T"))})),"column in range");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(1,(1,""))})),"empty drop rejected");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(1,(1,"TX"))})),"unknown item rejected");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(1,(1,new string('T',17)))})),"drop size bounded");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{W(65,(1,"T"))})),"wave turn bounded");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleWaves=new[]{new SaleWave{turn=1,drops=new SaleDrop[0]}})),"wave needs a drop");
            Throws(()=>RuleEngine.Validate(Bad(x=>{x.saleWaves=null;x.saleOverflow=SaleRule.Discard;})),"overflow needs waves");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleOverflow="keep")),"overflow is carry or discard");
            Throws(()=>RuleEngine.Validate(Bad(x=>x.saleVisibility="all")),"visibility is count or items");
            var zoned=L(new[]{"....",".C..","TTCM","MMTC"},"T3",null,null,new[]{Ev(2,'M',1,(4,1),(4,2))});
            RuleEngine.Validate(zoned);n++;
            Throws(()=>{var x=TimedRivalDesigner.Clone(zoned);x.rivalEvents[0].zoneMode="grow";RuleEngine.Validate(x);},"unknown zone mode rejected");
            Throws(()=>{var x=TimedRivalDesigner.Clone(zoned);x.rivalEvents[0].zoneMode=ZoneMode.Relocate;RuleEngine.Validate(x);},"relocate needs an alternative zone");

            // 3. Scheduled restock: after the move that reaches the wave turn, into empty cells only, lowest first, then cascade.
            {
                var s=RuleEngine.Start(good);
                Check(RuleEngine.SaleWavesLeft(good,s)==1&&RuleEngine.SaleMovesLeft(good,s)==1&&FeelPlanner.SaleTracker(good,s)=="LAST SALE IN 1","tracker before the wave");
                Check(RuleEngine.SaleSupply(good,s)['T']==3,"future supply counted");
                var t=RuleEngine.Play(good,s,new Move(3,3,4,3));
                int sale=Index(t,FrameKind.Sale);
                Check(t.Valid&&sale>0&&t.Frames[sale].Source==SaleRule.Scheduled,"wave fires after the player's move");
                var before=t.Frames[sale-1].Board;var landed=t.Frames[sale];
                Check(landed.Cells.All(i=>before[i]=='.'&&!s.IsSoldOut(i)),"restock lands only on empty, restockable cells");
                foreach(var col in landed.Cells.GroupBy(i=>i%good.columns))
                {
                    int low=col.Max();
                    Check(col.Count()==(low-col.Min())/good.columns+1,"restock stacks contiguously in its column");
                    Check(low+good.columns>=before.Length||before[low+good.columns]!='.',"restock settles on stock or the floor (no floating item)");
                }
                Check(FeelPlanner.AnimationId(good,before,landed)==VisualIds.SaleDrop,"restock uses ANIM_18");
                Check(FeelPlanner.SaleDrops(good,landed).All(d=>d.From<0&&(d.To-d.From)%good.columns==0),"restock falls in from above the board");
                Check(t.Frames.Skip(sale+1).Any(f=>f.Kind==FrameKind.Match&&f.Source==SaleRule.Scheduled),"restock cascades credit the player");
                Check(t.State.Outcome==Outcome.Win&&t.State.NextSaleWave==1&&RuleEngine.SaleWavesLeft(good,t.State)==0,"restock cascade wins");
                Check(FeelPlanner.Reaction(t).Kind==ReactionKind.Win,"win outranks the sale reaction");
                Check(t.State.Key.Contains("|s1:"),"sale cursor is part of the state key");
                var again=RuleEngine.Play(good,RuleEngine.Start(good),new Move(3,3,4,3));
                Check(again.State.Key==t.State.Key&&again.Frames.Count==t.Frames.Count,"restock is deterministic");
                Check(!RuleEngine.Play(good,s,new Move(1,1,1,2)).Valid,"invalid swap does not count toward the sale");
            }

            // 4. Dead board before a sale never stalls: the next wave comes early; with nothing left the level is lost.
            {
                var early=L(new[]{"....","....","TTC.","CCTM"},"T3,M3",new[]{W(5,(4,"MM"))});
                var t=RuleEngine.Play(early,RuleEngine.Start(early),new Move(3,3,4,3));
                int sale=Index(t,FrameKind.Sale);
                Check(sale>0&&t.Frames[sale].Source==SaleRule.Early&&t.State.NextSaleWave==1,"dead board brings the next wave early");
                Check(t.State.Outcome==Outcome.Playing||t.State.Outcome==Outcome.Win,"early sale keeps the level alive");
                var lose=L(new[]{"....","....","TTC.","CCTM"},"T3,M2",new[]{W(5,(4,"M"))});
                var u=RuleEngine.Play(lose,RuleEngine.Start(lose),new Move(3,3,4,3));
                Check(Index(u,FrameKind.Sale)>0&&u.State.Outcome==Outcome.Lose,"no move after the last wave ends the level");
            }

            // 5. Overflow: carry keeps what did not fit for the next wave; discard drops it; the last wave clears carry.
            {
                var carry=L(new[]{".....",".....","CCTCC","CTETM","EEMCE"},"T3,C9",new[]{W(1,(5,"LSLMLS")),W(5,(1,"CCC"))});
                var discard=TimedRivalDesigner.Clone(carry);discard.saleOverflow=SaleRule.Discard;
                var a=RuleEngine.Play(carry,RuleEngine.Start(carry),new Move(3,2,3,3)).State;
                var b=RuleEngine.Play(discard,RuleEngine.Start(discard),new Move(3,2,3,3)).State;
                Check(a.Outcome==Outcome.Playing&&a.NextSaleWave==1,"first wave landed, board still playable");
                Check(a.SaleCarry!=null&&a.SaleCarry.Sum(x=>x.Length)>0,"carry keeps the overflow");
                Check(b.SaleCarry==null||b.SaleCarry.Sum(x=>x.Length)==0,"discard drops the overflow");
                Check(RuleEngine.SaleSupply(carry,a).Values.Sum()>RuleEngine.SaleSupply(discard,b).Values.Sum(),"carried items stay in the supply");
            }

            // 6. Rival before sale on the same move; the restock may refill the zone only for the next cycle.
            {
                var both=L(new[]{"....",".C..","TTCM","MMTC"},"T6",new[]{W(1,(1,"TTT"))},null,new[]{Ev(1,'M',1,(4,1),(4,2))});
                var t=RuleEngine.Play(both,RuleEngine.Start(both),new Move(3,3,4,3));
                int rival=Math.Max(Index(t,FrameKind.Grab),Index(t,FrameKind.Miss)),sale=Index(t,FrameKind.Sale);
                Check(rival>=0&&sale>rival,"rival acts before the restock on the same move");
            }

            // 7. Every pack level: replay, invariants over deterministic playthroughs.
            var levels=(salePack?.levels??Array.Empty<Level>()).ToList();
            var walks=0;
            foreach(var l in levels)
            {
                RuleEngine.Validate(l);
                var s=RuleEngine.Start(l);
                foreach(var m in l.expectedSolution){var t=RuleEngine.Play(l,s,m);Check(t.Valid,"L"+l.id+" solution move valid");s=t.State;}
                Check(s.Outcome==Outcome.Win,"L"+l.id+" expected solution wins");
                var solved=Solver.Solve(l);
                Check(solved.Status=="solvable"&&solved.MinMoves==l.verification.minMoves,"L"+l.id+" verification min moves");
                int total=RuleEngine.HasSale(l)?l.saleWaves.Sum(w=>w.drops.Sum(d=>d.items.Length)):0;
                for(int seed=1;seed<=12;seed++)
                {
                    walks++;var rng=new Random(seed*7919+l.id);
                    var cur=RuleEngine.Start(l);int landed=0;var dead=new HashSet<int>();
                    var announced=new Dictionary<int,int[]>();
                    for(int step=0;step<40&&cur.Outcome==Outcome.Playing;step++)
                    {
                        var moves=RuleEngine.ValidMoves(l,cur.Board);
                        if(moves.Count==0)break;
                        var t=RuleEngine.Play(l,cur,moves[rng.Next(moves.Count)]);
                        Check(t.Valid,"L"+l.id+" valid move accepted");
                        int lastRival=-1,firstSale=-1;string prev=cur.Board;
                        for(int i=0;i<t.Frames.Count;i++)
                        {
                            var f=t.Frames[i];
                            if(f.Kind==FrameKind.Grab||f.Kind==FrameKind.Miss)lastRival=i;
                            if(f.Kind==FrameKind.Sale)
                            {
                                if(firstSale<0)firstSale=i;landed+=f.Cells.Length;
                                Check(f.Cells.All(c=>prev[c]=='.'&&!dead.Contains(c)),"L"+l.id+" restock never lands on stock or SOLD OUT");
                            }
                            prev=f.Board;
                        }
                        Check(firstSale<0||lastRival<firstSale,"L"+l.id+" rival resolves before the restock");
                        var next=t.State;
                        foreach(int c in dead)Check(next.IsSoldOut(c)&&next.Board[c]=='.',"L"+l.id+" SOLD OUT never revives");
                        for(int c=0;c<next.Board.Length;c++)if(next.IsSoldOut(c)){Check(next.Board[c]=='.',"L"+l.id+" SOLD OUT is empty");dead.Add(c);}
                        if(RuleEngine.HasSale(l)&&next.Outcome==Outcome.Playing)
                            Check(next.NextSaleWave>=l.saleWaves.Count(w=>w.turn<=next.Turn),"L"+l.id+" due waves have fired");
                        for(int k=0;k<l.rivalEvents.Length;k++)
                        {
                            var e=l.rivalEvents[k];
                            bool warn=RuleEngine.Warnings(l,next).Contains(e);
                            if(!warn){announced.Remove(k);continue;}
                            var z=RuleEngine.Zone(l,next,k).OrderBy(i=>i).ToArray();
                            bool fresh=!announced.TryGetValue(k,out var was);
                            if(!fresh&&RuleEngine.IsAdaptive(e))
                                Check(was.SequenceEqual(z),"L"+l.id+" adaptive zone is fixed during its countdown");
                            announced[k]=z;
                            if(RuleEngine.IsAdaptive(e)||e.zoneMode==ZoneMode.Shrink)
                            {
                                // Announced zones never include SOLD OUT; a cell sold out later in the countdown stays
                                // (no change mid-countdown) and the grab simply finds nothing there.
                                if(fresh||e.zoneMode==ZoneMode.Shrink)Check(z.All(i=>!next.IsSoldOut(i)),"L"+l.id+" adaptive zone never targets SOLD OUT when announced");
                                Check(z.Length<=e.zone.Length,"L"+l.id+" adaptive zone never grows");
                            }
                        }
                        cur=next;
                    }
                    Check(landed<=total,"L"+l.id+" finite supply: restock never exceeds the authored waves");
                    if(RuleEngine.HasSale(l)&&cur.NextSaleWave>=l.saleWaves.Length)
                        Check(RuleEngine.SaleWavesLeft(l,cur)==0&&FeelPlanner.SaleTracker(l,cur)=="","L"+l.id+" tracker hidden after the last wave");
                }
            }
            if(salePack!=null)
            {
                Check(levels.Count>=8&&levels.Count<=12,"experimental pack has 8-12 levels");
                Check(levels.Any(x=>!RuleEngine.HasSale(x)&&x.rivalEvents.All(e=>!RuleEngine.IsAdaptive(e))),"pack keeps a no-SALE baseline");
                Check(levels.Any(x=>x.rivalEvents.Any(RuleEngine.IsAdaptive)),"pack has an adaptive zone level");
                Check(levels.Any(x=>RuleEngine.HasSale(x)&&x.rivalEvents.Any(RuleEngine.IsTimed)),"pack has SALE + rival timer");
                Check(levels.All(x=>x.id>=301&&x.id<=399),"pack ids stay in 301-399, apart from the catalog and the time pack");
                // Composition on top of the time pack, as the Unity loader does; the approved catalog is not modified.
                var baseIds=catalog.levels.Select(x=>x.id).ToArray();
                var withTime=timePack!=null?LevelPacks.Compose(catalog,timePack):catalog;
                var all=LevelPacks.Compose(withTime,salePack);
                Check(all.levels.Take(salePack.progression.Length).Select(x=>x.id).SequenceEqual(salePack.progression),"pack progression leads the composed run");
                Check(catalog.levels.Select(x=>x.id).SequenceEqual(baseIds),"approved catalog unchanged");
                Check(salePack.progression.Length==20&&salePack.progression[0]==1&&salePack.progression[1]==2,"20-level proposal keeps the approved opening");
            }

            // 8. Adaptive zone semantics on a hand board: replenish swaps SOLD OUT cells for the nearest live ones,
            //    relocate moves when half the zone is gone, shrink only hides SOLD OUT cells; none is item-aware.
            {
                var b=L(new[]{"TMCE","MCET","CETM","ETMC"},"T1",null,null,new[]{Ev(2,'T',1,(1,1),(1,2))});
                RuleEngine.Validate(b);
                var s=RuleEngine.Start(b);
                foreach(var mode in new[]{ZoneMode.Shrink,ZoneMode.Replenish,ZoneMode.Relocate})
                {
                    var x=ZoneDesigner.WithMode(b,0,mode);RuleEngine.Validate(x);
                    var z=RuleEngine.Zone(x,RuleEngine.Start(x),0).OrderBy(i=>i).ToArray();
                    Check(z.SequenceEqual(new[]{0,1}),mode+" equals the authored zone while nothing is SOLD OUT");
                }
                var adaptive=levels.FirstOrDefault(x=>x.rivalEvents.Any(RuleEngine.IsAdaptive))??b;
                var report=ZoneDesigner.Recommend(adaptive,Math.Max(0,Array.FindIndex(adaptive.rivalEvents,RuleEngine.IsAdaptive)),50000);
                Check(report.All.Count==4&&report.Why.Length>0,"zone designer compares every mode and explains");
            }
            log("FlashSale PASS: "+n+" assertions, "+levels.Count+" pack levels, "+walks+" playthroughs");
            return n;
        }
    }
}
