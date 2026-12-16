using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Checks
{
    // Generator V5: experience graph parity with the bot simulation, exhaustive restock-history gates, refill facts from
    // Sale frames, the three evaluation axes, progression rules and the production catalog. Shared by .NET, Mono and Unity.
    public static class GeneratorV5Checks
    {
        static Level L(string[] b,string goals,SaleWave[] w=null,RivalEvent[] ev=null)=>new Level{id=900,name="check",rows=b.Length,columns=b[0].Length,board=b,
            goals=goals.Split(',').Select(g=>new Goal{item=g.Substring(0,1),count=int.Parse(g.Substring(1))}).ToArray(),rivalEvents=ev??new RivalEvent[0],saleWaves=w,
            expectedSolution=Array.Empty<Move>()};
        static SaleWave W(int t,params (int c,string s)[] d)=>new SaleWave{turn=t,drops=d.Select(x=>new SaleDrop{column=x.c,items=x.s}).ToArray()};

        public static int Run(LevelCatalog catalog,LevelCatalog salePack,LevelCatalog production,CatalogMeta meta,Action<string> log)
        {
            int n=0;
            void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("GeneratorV5: "+message);}

            // 1. The experience graph replays BotSimulation exactly for every pure profile (same scores, same ties).
            var parity=catalog.levels.Take(6).Concat(salePack?.levels.Where(RuleEngine.HasSale).Take(3)??Enumerable.Empty<Level>()).ToList();
            foreach(var l in parity)
            {
                var g=ExperienceGraph.Build(l,60000);
                Check(g.Complete,"L"+l.id+" graph complete");
                foreach(BotProfile p in Enum.GetValues(typeof(BotProfile)))
                {
                    double w=g.WinProb(g.Policies(PlayerModels.Pure(p)),out _)[0];
                    var bot=BotSimulation.Evaluate(l,p,60000);
                    Check(bot.Complete&&Math.Abs(bot.Win-w)<1e-9,"L"+l.id+" "+p+" win "+w+" vs BotSimulation "+bot.Win);
                }
                var s=Solver.Solve(l,null,200000);
                Check((g.Root.Val==GraphValue.Win)==(s.Status=="solvable")&&(s.MinMoves==null||g.Root.DistWin==s.MinMoves.Value),"L"+l.id+" graph value = solver");
                Check(g.Nodes.Count==s.States,"L"+l.id+" same reachable states as the solver ("+g.Nodes.Count+" vs "+s.States+")");
            }

            // 2. Restock history per winning state (exhaustive, not the expected solution only).
            // Shelf already holds 3 T, the wave brings more: wins exist before any restock lands.
            var optional=L(new[]{"....","..C.","TTCM","MMTC"},"T3",new[]{W(2,(1,"TTT"))});
            var ro=LevelEvaluator.Evaluate(optional,V5Intent.IntroSale,DifficultyClass.Easy,4);
            Check(!ro.AllWinsRefilled&&ro.WinsWithoutRefill>0&&ro.HardFails.Any(f=>f.StartsWith("win-without-refill")),"a win before the restock fails the level-4+ gate");
            // Shelf short by 3: every win needs restocked T.
            var needed=L(new[]{"....","..C.","TTCM","MMTC"},"T6",new[]{W(1,(1,"TTT"))});
            var rn=LevelEvaluator.Evaluate(needed,V5Intent.IntroSale,DifficultyClass.Easy,4);
            Check(rn.AllWinsRefilled&&rn.WinsWithoutRefill==0&&rn.WinStates>0,"every win of a short shelf is restocked");
            Check(rn.Waves.Length==1&&rn.Waves[0].Planned==3&&rn.Waves[0].LandedMax<=3&&rn.Waves[0].Reach>.99,"wave facts from Sale frames");
            // Display 1-3 never have a sale; 4+ always do.
            Check(LevelEvaluator.Evaluate(catalog.levels[0],V5Intent.Teaching,DifficultyClass.Easy,4).HardFails.Contains("no-flash-sale"),"level 4+ without sale fails");
            Check(LevelEvaluator.Evaluate(needed,V5Intent.IntroSale,DifficultyClass.Easy,3).HardFails.Contains("sale-before-level-4"),"sale before level 4 fails");

            // 3. Planned vs landed on the authored pack (audit 16/12/2026): L307 wave 1 lands 0 on its expected solution.
            var l307=salePack?.levels.FirstOrDefault(x=>x.id==307);
            if(l307!=null)
            {
                var st=RuleEngine.Start(l307);var landed=new List<int>();
                foreach(var m in l307.expectedSolution){var t=RuleEngine.Play(l307,st,m);landed.AddRange(t.Frames.Where(f=>f.Kind==FrameKind.Sale).Select(f=>f.Cells.Length));st=t.State;}
                Check(landed.Count>=1&&landed[0]==0&&st.Outcome==Outcome.Win,"L307 first wave lands 0 on the expected solution (NextSaleWave alone would hide it)");
                var r307=LevelEvaluator.Evaluate(l307,V5Intent.Preparation,DifficultyClass.Normal,10);
                Check(r307.Waves[0].GraphEmptyShare>0,"L307 empty first wave seen in the graph");
                Check(r307.EmptyWaveOnWinPath&&r307.WinsAfterEmptyWave>0&&r307.HardFails.Any(x=>x.StartsWith("empty-wave-on-win-path")),"an empty wave on a winning path is a hard fail");
            }

            // 4. Forecast: with no earlier wave a column can only lose items, so its free cells never drop below the start;
            // a drop no larger than the floor always lands in full (approved L4, board after 2 moves, Casual mix).
            var src=catalog.levels[3];
            var f=RefillDesigner.Predict(src,2);
            var startEmpty=Enumerable.Range(0,src.columns).Select(c=>Enumerable.Range(0,src.rows).Count(r=>src.board[r][c]=='.')).ToArray();
            Check(f!=null&&f.Reach>0&&f.Boards.Count>0&&f.Columns.All(c=>c.Floor>=startEmpty[c.Column-1]),"forecast floor >= empty cells at start");
            var col=f.Columns.OrderByDescending(c=>c.Floor).First();
            int q=RefillDesigner.Quantity(col,.999,6);
            Check(col.Floor==0?q==0:q==Math.Min(6,col.Floor),"full-landing quantity = column floor");
            if(q>0)
            {
                char gi=src.goals[0].item[0];
                var sim=RefillDesigner.Simulate(src,f,col.Column,new string(gi,q),gi);
                Check(Math.Abs(sim.landed-q)<1e-9&&Math.Abs(sim.goal-q)<1e-9,"simulated landing of a drop within the floor");
            }

            // 5. Axes and gates: difficulty classes, fairness cannot be bought back by quality.
            Check(V5Config.Classify(0)==DifficultyClass.Easy&&V5Config.Classify(30)==DifficultyClass.Normal&&V5Config.Classify(55)==DifficultyClass.Hard&&V5Config.Classify(80)==DifficultyClass.SuperHard,"class bands");
            Check(Math.Abs(V5Config.DifficultyWeights.Sum()-1)<1e-9&&Math.Abs(V5Config.BaseQuality.Sum()-1)<1e-9,"weights sum to 1");
            foreach(V5Intent i in Enum.GetValues(typeof(V5Intent)))Check(Math.Abs(V5Config.QualityProfile(i).Sum()-1)<1e-9,"profile "+i);
            var l1=LevelEvaluator.Evaluate(catalog.levels[0],V5Intent.Teaching,DifficultyClass.Easy,1);
            Check(l1.Measured==DifficultyClass.Easy,"approved L1 measures Easy");
            var l3=LevelEvaluator.Evaluate(catalog.levels[2],V5Intent.Rescue,DifficultyClass.Normal,3);
            Check(l3.Measured==DifficultyClass.Normal,"approved L3 measures Normal");
            var wrong=LevelEvaluator.Evaluate(catalog.levels[2],V5Intent.Rescue,DifficultyClass.Easy,3);
            Check(!wrong.Pass&&wrong.HardFails.Any(x=>x.StartsWith("difficulty")),"a measured class different from the target fails (no relabelling)");
            var l5=catalog.levels.First(x=>x.id==5);
            var r5=LevelEvaluator.Evaluate(l5,V5Intent.Satisfaction,DifficultyClass.Hard,7);
            Check(r5.HiddenTrapRate>V5Config.TrapCeiling[(int)DifficultyClass.Hard]&&r5.HardFails.Any(x=>x.StartsWith("hidden-trap")),"hidden trap fails the hard gate whatever the quality score");

            // 6. Progression rules on synthetic sequences (reports reused, classes forced).
            ProgressionEntry E(Level l,V5Report r,int d,DifficultyClass c){var x=Clone(r);x.Measured=c;x.Target=c;return new ProgressionEntry{Display=d,Level=l,Report=x,Target=c,Intent=r.Intent};}
            var sale=rn;
            var seq=new List<ProgressionEntry>{E(catalog.levels[0],l1,1,DifficultyClass.Easy),E(catalog.levels[2],l3,2,DifficultyClass.Normal),
                E(needed,sale,3,DifficultyClass.Hard),E(needed,sale,4,DifficultyClass.Hard)};
            var pr=ProgressionV5.Evaluate("synthetic",seq);
            Check(pr.Hard.Any(h=>h.Contains("FLASH SALE before level 4")),"sale before 4 flagged");
            Check(pr.Hard.Any(h=>h.Contains("Hard after Hard")),"Hard after Hard in the first 10 flagged");
            Check(pr.Hard.Any(h=>h.Contains("taught on a Hard")),"new mechanic on a Hard level flagged");
            var sh=new List<ProgressionEntry>{E(needed,sale,4,DifficultyClass.SuperHard),E(needed,sale,5,DifficultyClass.SuperHard)};
            var ps=ProgressionV5.Evaluate("sh",sh);
            Check(ps.Hard.Any(h=>h.Contains("Super Hard in the first"))&&ps.Hard.Any(h=>h.Contains("Super Hard after Super Hard")),"Super Hard rules");

            // 7. Determinism: the same slot and seed give the same level.
            var slot=new SlotSpec{Display=4,Target=DifficultyClass.Easy,Intent=V5Intent.IntroSale,Rival=false,Rows=0,Cols=0};
            var seeds=catalog.levels.Take(2).ToList();
            var a=GeneratorV5.Search(slot,seeds,11,40,1);var b=GeneratorV5.Search(slot,seeds,11,40,1);
            Check(a.Count==b.Count&&a.Zip(b,(x,y)=>LevelGenerator.Fingerprint(x.Level)==LevelGenerator.Fingerprint(y.Level)).All(x=>x),"generator is deterministic");
            Check(a.Count==1&&a.All(x=>GeneratorV5.Accept(x.Report,slot)&&x.Report.AllWinsRefilled),"accepted drafts pass every gate");

            // 8. Save migration of the default run.
            Check(ProductionCatalog.MigrateCleared(15,20)==15&&ProductionCatalog.MigrateCleared(30,20)==20&&ProductionCatalog.MigrateCleared(-1,20)==0,"progress migration");
            Check(ProductionCatalog.MigrateStreak(5,3)==3&&ProductionCatalog.MigrateStreak(2,3)==2,"streak migration");

            // 9. Production catalog (default run): approved 1-3 unchanged, a real restock on every winning path from 4,
            // measured class = planned class, expected solution wins, progression hard rules hold.
            if(production!=null)
            {
                var ordered=ProductionCatalog.Order(production);
                Check(meta!=null&&meta.meta!=null&&meta.meta.Length==ordered.levels.Length,"meta for every production level");
                for(int k=0;k<3;k++)
                {
                    var x=ordered.levels[k];var y=catalog.levels[k];
                    Check(x.id==y.id&&string.Join("/",x.board)==string.Join("/",y.board)&&string.Join(",",x.goals.Select(g=>g.item+g.count))==string.Join(",",y.goals.Select(g=>g.item+g.count))
                        &&x.rivalEvents.Length==y.rivalEvents.Length&&!RuleEngine.HasSale(x),"production L"+(k+1)+" is the approved level");
                }
                var entries=new List<ProgressionEntry>();
                for(int k=0;k<ordered.levels.Length;k++)
                {
                    var x=ordered.levels[k];var m=meta.For(x.id);
                    Check(m!=null&&m.display==k+1,"display "+(k+1)+" meta");
                    var st=RuleEngine.Start(x);foreach(var mv in x.expectedSolution)st=RuleEngine.Play(x,st,mv).State;
                    Check(st.Outcome==Outcome.Win,"production L"+x.id+" expected solution wins");
                    var intent=(V5Intent)Enum.Parse(typeof(V5Intent),m.intent);var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m.target);
                    var r=LevelEvaluator.Evaluate(x,intent,target,k+1,120000,false);
                    Check(r.Complete&&r.Solver=="solvable","production L"+x.id+" solvable (exhaustive)");
                    Check(r.Measured==target,"production L"+x.id+" measured "+r.Measured+" = planned "+target);
                    if(k>=3)
                    {
                        Check(RuleEngine.HasSale(x)&&r.AllWinsRefilled&&!r.EmptyWaveOnWinPath,"production L"+x.id+" every win restocked, no empty wave on a winning path");
                        Check(r.Pass,"production L"+x.id+" passes every gate: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));
                    }
                    else Check(!RuleEngine.HasSale(x),"no sale before level 4");
                    entries.Add(new ProgressionEntry{Display=k+1,Level=x,Report=r,Intent=intent,Target=target});
                }
                var prog=ProgressionV5.Evaluate("production",entries);
                Check(prog.Hard.Count==0,"production progression hard rules: "+string.Join("; ",prog.Hard));
            }
            log?.Invoke("Generator V5 PASS: "+n+" assertions");
            return n;
        }
        static V5Report Clone(V5Report r)
        {
            var x=(V5Report)typeof(V5Report).GetMethod("MemberwiseClone",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(r,null);
            x.HardFails=new List<string>();x.IntentFails=new List<string>();return x;
        }
    }
}
