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

        public static int Run(LevelCatalog catalog,LevelCatalog salePack,LevelCatalog production,CatalogMeta meta,Action<string> log,LevelCatalog timePack=null)
        {
            int n=0;
            void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("GeneratorV5: "+message);}
            // Sections 1-9 pin the V5.0 classifier (the V5.0 catalog keeps its own measure); section 10 checks V5.1.
            string classifier=V5Config.Classifier;V5Config.Classifier="v5.0";
            try
            {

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
            // Off-list T charges the wave. Every win needs restocked E.
            var needed=L(new[]{"....","..C.","TTCM","MMTC"},"E3",new[]{W(1,(1,"EEE"))});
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
            // Retain the old trap example after balancing the live Level 5 for replacement warnings.
            var l5=TimedRivalDesigner.Clone(catalog.levels.First(x=>x.id==5));
            l5.board=new[]{"ECETMC","TMMECE","CEECTM","TCECCE","CMTECT","ECMTTE"};
            l5.expectedSolution=new[]{new Move(2,3,2,4),new Move(2,5,3,5),new Move(3,6,4,6),new Move(5,1,5,2),new Move(5,3,6,3)};
            l5.AnalyzePriorRetarget=true;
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
            Check(a.Count==1&&a.All(x=>GeneratorV5.Accept(x.Report,slot)&&x.Report.AllWinsRefilled&&InitialBoard.Audit(x.Level).Pass),"accepted drafts pass every gate, initial board full");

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
                // Same path as the editor stamp smoke check. A list-only match delays the sale by one turn.
                var five=ordered.levels[4];
                var listOnly=RuleEngine.Play(five,RuleEngine.Start(five),new Move(3,4,3,5));
                var half=RuleEngine.Play(five,listOnly.State,new Move(5,5,6,5));
                var fired=RuleEngine.Play(five,half.State,new Move(2,1,3,1));
                Check(listOnly.Valid&&listOnly.State.Remaining['C']==0&&RuleEngine.SaleProgress(five,listOnly.State)==0f,
                    "L5 completing the list item gives no charge");
                Check(half.Valid&&half.State.Turn==2&&RuleEngine.SaleProgress(five,half.State)==.5f&&half.State.NextSaleWave==0,
                    "L5 two moves but only one charge");
                Check(fired.Valid&&fired.Frames.Single(fr=>fr.Kind==FrameKind.Sale).Cells.Length==4&&
                    fired.State.SaleCharge==0&&RuleEngine.SaleWavesLeft(five,fired.State)==0&&fired.State.Remaining['M']==5,
                    "L5 third move restocks four and does not recharge from the cascade");
                var prep=ordered.levels[12];
                var prepState=RuleEngine.Start(prep);
                var arrivals=new List<int>();
                foreach(var move in prep.expectedSolution)
                {
                    var step=RuleEngine.Play(prep,prepState,move);
                    if(step.Frames.Any(fr=>fr.Kind==FrameKind.Sale))
                    {
                        arrivals.Add(step.State.Turn);
                        Check(step.State.SaleCharge==0&&RuleEngine.SaleProgress(prep,step.State)==0f,"L13 reset after each wave");
                    }
                    prepState=step.State;
                }
                Check(arrivals.SequenceEqual(new[]{2,3})&&prepState.Outcome==Outcome.Win,"L13 two real waves after a list-only opening");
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
                    if(k==4)Check(r.Waves[0].MeanTriggerTurn>2,"L5 measures actual refill timing, not the authored threshold");
                    if(k>=3)
                    {
                        Check(RuleEngine.HasSale(x)&&r.AllWinsRefilled&&!r.EmptyWaveOnWinPath,"production L"+x.id+" every win restocked, no empty wave on a winning path");
                        Check(r.HardFails.Count==0,"production L"+x.id+" passes every hard gate: "+string.Join("; ",r.HardFails));
                        // L506 was retuned for replacement warnings and now also passes the frame-verified gravity intent.
                        Check(r.IntentFails.Count==0,"production L"+x.id+" passes intent gates: "+string.Join("; ",r.IntentFails));
                    }
                    else Check(!RuleEngine.HasSale(x),"no sale before level 4");
                    entries.Add(new ProgressionEntry{Display=k+1,Level=x,Report=r,Intent=intent,Target=target});
                }
                var prog=ProgressionV5.Evaluate("production",entries);
                Check(prog.Hard.Count==0,"production progression hard rules: "+string.Join("; ",prog.Hard));
            }
            V5Config.Classifier="v5.1";
            V51(catalog,salePack,needed,(ok,msg)=>Check(ok,msg));
            V5Config.Classifier="v5.2";
            V52(catalog,salePack,timePack,production,(ok,msg)=>Check(ok,msg));
            }
            finally{V5Config.Classifier=classifier;}
            log?.Invoke("Generator V5 PASS: "+n+" assertions");
            return n;
        }
        // Generator candidate catalogs under tests/fixtures (written by tools/sync-unity-fixtures.mjs), each checked with the
        // classifier and gates of its own version: V5.1 stays as a regression of the V5.1 method, V5.2 is the current
        // candidate (its Balanced file is also Resources/CandidateBalancedLevels.json, the owner's playtest catalog).
        public static readonly (string file,string label,bool contiguous,string classifier)[] GeneratorFixtures={
            ("v5_1/ProductionV51Balanced.json","v5.1 balanced",true,"v5.1"),("v5_1/ScaleV51.json","v5.1 scale",false,"v5.1"),
            ("v5_2/BalancedV52.json","v5.2 balanced",true,"v5.2"),("v5_2/ScaleV52.json","v5.2 scale",false,"v5.2")};
        // read(relative path) returns the text or null when absent; parsers are the host's JSON reader (JsonUtility or System.Text.Json).
        public static int RunGeneratorFixtures(Func<string,string> read,Func<string,LevelCatalog> catalog,Func<string,CatalogMeta> meta,Action<string> log)
        {
            int n=0;
            foreach(var group in GeneratorFixtures.GroupBy(f=>f.classifier))
            {
                var seen=new HashSet<DifficultyClass>();int found=0;var all=new List<ProgressionEntry>();
                foreach(var f in group)
                {
                    var text=read(f.file);if(text==null)continue;found++;
                    n+=RunV51Catalog(catalog(text),meta(text),f.label,f.contiguous,log,seen,all,f.classifier);
                }
                // Balanced 1-20 followed by the scale pack 21-50 is one run: the hard progression rules hold across it
                // (the scale pack alone re-introduces mechanics that 1-20 already taught).
                string v=group.Key;
                if(found==group.Count())
                {
                    string old=V5Config.Classifier;V5Config.Classifier=v;
                    try
                    {
                        bool contiguous=all.Select((e,k)=>e.Display==all[0].Display+k).All(x=>x);
                        var prog=ProgressionV5.Evaluate(v+" 1-"+all.Count,all);
                        if(!contiguous||prog.Hard.Count>0)throw new InvalidOperationException("Generator "+v+" 1-"+all.Count+": "+(contiguous?string.Join("; ",prog.Hard):"display levels are not contiguous"));
                    }
                    finally{V5Config.Classifier=old;}
                    n++;log?.Invoke("Generator "+v+" progression 1-"+all.Count+" PASS (hard rules)");
                }
                if(found>0&&seen.Count<4)throw new InvalidOperationException("Generator "+v+": candidate catalogs cover "+string.Join(",",seen)+", not the four classes");
            }
            return n;
        }
        // V5.1 candidate catalogs (never the default run): every level passes every V5.1 gate with its planned intent, the
        // measured class equals the planned and recorded class, adaptive zones really move, and a contiguous progression
        // keeps the hard progression rules. Returns the measured classes seen (four-class coverage is checked by the caller).
        public static int RunV51Catalog(LevelCatalog c,CatalogMeta meta,string label,bool contiguous,Action<string> log,HashSet<DifficultyClass> seen=null,List<ProgressionEntry> all=null,string version="v5.1")
        {
            int n=0;void Check(bool ok,string message){n++;if(!ok)throw new InvalidOperationException("Generator "+label+": "+message);}
            string classifier=V5Config.Classifier;V5Config.Classifier=version;
            try
            {
                Check(meta!=null&&meta.catalogVersion!=null&&meta.catalogVersion.StartsWith(version)&&meta.meta.Length==c.levels.Length,"meta and version");
                var entries=new List<ProgressionEntry>();
                for(int k=0;k<c.levels.Length;k++)
                {
                    var x=c.levels[k];var m=meta.meta[k];
                    if(version=="v5.1")x.AnalyzePriorRetarget=true;
                    Check(m.id==x.id&&(k==0||m.display>meta.meta[k-1].display)&&(!contiguous||m.display==meta.meta[0].display+k),"L"+x.id+" meta order");
                    var intent=(V5Intent)Enum.Parse(typeof(V5Intent),m.intent);var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m.target);
                    var st=RuleEngine.Start(x);foreach(var mv in x.expectedSolution)st=RuleEngine.Play(x,st,mv).State;
                    Check(st.Outcome==Outcome.Win,"L"+x.id+" expected solution wins");
                    var r=LevelEvaluator.Evaluate(x,intent,target,m.display,120000,false);
                    Check(r.Complete&&r.Solver=="solvable","L"+x.id+" solvable (exhaustive)");
                    Check(r.Measured==target&&m.measured==target.ToString(),"L"+x.id+" measured "+r.Measured+" = planned "+target);
                    Check(x.difficultyClass==m.measured,"L"+x.id+" difficultyClass "+x.difficultyClass+" = official measured class (badge contract)");
                    Check(r.Pass,"L"+x.id+" passes every V5.1 gate: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));
                    // INITIAL BOARD MUST BE FULL (20/12/2026) for every catalog in use; the archived V5.1 catalogs keep their boards.
                    if(version!="v5.1")Check(InitialBoard.Audit(x).Pass,"L"+x.id+" initial board full, no SOLD OUT, no match, a valid move ("+InitialBoard.Audit(x)+")");
                    if(m.display>=4)Check(RuleEngine.HasSale(x)&&r.AllWinsRefilled&&!r.EmptyWaveOnWinPath,"L"+x.id+" every win restocked, no empty wave on a winning path");
                    if(x.rivalEvents.Any(RuleEngine.IsAdaptive))Check(r.RelocationExposure>=.15,"L"+x.id+" adaptive zone moves in play");
                    seen?.Add(r.Measured);
                    entries.Add(new ProgressionEntry{Display=m.display,Level=x,Report=r,Intent=intent,Target=target});
                    all?.Add(entries[entries.Count-1]);
                }
                if(contiguous)
                {
                    var prog=ProgressionV5.Evaluate(label,entries);
                    Check(prog.Hard.Count==0,"progression hard rules: "+string.Join("; ",prog.Hard));
                }
            }
            finally{V5Config.Classifier=classifier;}
            log?.Invoke("Generator "+label+" PASS: "+n+" assertions");
            return n;
        }

        // 10. V5.1: classifier (structural band and behaviour band, the lower one wins), Super Hard depth gate,
        // frame-verified rescue, adaptive relocation in play, settled contested restock, empty waves off the win paths,
        // both timer policies.
        static void V51(LevelCatalog catalog,LevelCatalog salePack,Level needed,Action<bool,string> Check)
        {
            Check(V5Config.ClassifyV51(47.9)==DifficultyClass.Easy&&V5Config.ClassifyV51(48)==DifficultyClass.Normal&&V5Config.ClassifyV51(62)==DifficultyClass.Hard&&V5Config.ClassifyV51(76)==DifficultyClass.SuperHard,"V5.1 bands");
            Check(V5Config.Behaviour(.8)==DifficultyClass.Easy&&V5Config.Behaviour(.55)==DifficultyClass.Normal&&V5Config.Behaviour(.3)==DifficultyClass.Hard&&V5Config.Behaviour(.29)==DifficultyClass.SuperHard,"V5.1 behaviour bands");
            Check(V5Config.FairCeiling.All(x=>x>0&&x<=1),"fair ceilings in (0,1]");
            foreach(var lv in catalog.levels.Take(3))
            {
                var r=LevelEvaluator.Evaluate(lv,V5Intent.Teaching,DifficultyClass.Easy,lv.id);
                Check(r.Classifier=="v5.1"&&(int)r.Measured==Math.Min((int)r.Structural,(int)r.Behaviour),"L"+lv.id+" class = lower of structural and behaviour");
                Check(r.Difficulty>=0&&r.Difficulty<=100&&Math.Abs(r.DifficultyRaw-100*r.DifficultyParts.Select((x,k)=>x*V5Config.DifficultyWeights[k]).Sum())<1e-9,"L"+lv.id+" V5.0 raw score kept");
            }
            var shallow=LevelEvaluator.Evaluate(needed,V5Intent.Climax,DifficultyClass.SuperHard,20);
            Check(shallow.HardFails.Any(f=>f.StartsWith("superhard-shallow")),"a short puzzle cannot be Super Hard: "+string.Join("; ",shallow.HardFails));
            // Rescue credit only from the player's own frames.
            var l3=catalog.levels[2];var g3=ExperienceGraph.Build(l3);
            bool rescued=false;
            foreach(var x in g3.Nodes)foreach(var e in x.Out)
            {
                Check(e.Rescue<=e.SavedTotal&&e.SavedSwap>=0&&e.SavedGravity>=0&&e.SavedCascade>=0&&e.FellIn>=0,"rescue never exceeds the items the player moved out");
                Check(e.SavedTotal<=x.NeededInZone||x.NeededInZone==0&&e.SavedTotal==0||e.SavedTotal<=e.FellIn+x.NeededInZone,"saved items come from the zone");
                if(e.Rescue>0)rescued=true;
            }
            Check(rescued,"approved L3 has a real rescue");
            // Adaptive zones relocate when announced; a fixed warning can move only on an empty-zone replacement.
            var l316=salePack?.levels.FirstOrDefault(x=>x.id==316);
            if(l316!=null)
            {
                var r316=LevelEvaluator.Evaluate(l316,V5Intent.Territory,DifficultyClass.Normal,15);
                Check(r316.RelocationExposure>0&&r316.MissExposure>0,"L316 zone really moves after a miss ("+r316.RelocationExposure+")");
                var g316=ExperienceGraph.Build(l316);
                Check(g316.Nodes.SelectMany(x=>x.Out).Any(e=>e.Relocated)&&l316.rivalEvents.Any(RuleEngine.IsAdaptive),"adaptive events relocate in play");
            }
            var r3=LevelEvaluator.Evaluate(l3,V5Intent.Rescue,DifficultyClass.Normal,3);
            Check(r3.RelocationExposure>0&&g3.Nodes.All(n=>n.Out.Where(e=>e.Relocated).All(e=>
                n.S.RetargetTurn(0)<0&&g3.Nodes[e.To].S.RetargetTurn(0)>=0)),
                "fixed zone relocation requires a replacement warning");
            // Settled contested restock implies the wave landed in a zone.
            foreach(var lv in salePack?.levels??new Level[0])
            {
                if(!RuleEngine.HasSale(lv)||lv.rivalEvents.Length==0)continue;
                var gx=ExperienceGraph.Build(lv,60000);if(!gx.Complete)continue;
                Check(gx.Nodes.SelectMany(x=>x.Out).SelectMany(e=>e.Waves).All(w=>!w.FreshTargetIntoZone||w.IntoZone),"L"+lv.id+" contested restock is a subset of restock into a zone");
                break;
            }
            // Empty waves off the winning paths: L307 fires an empty first wave.
            var l307=salePack?.levels.FirstOrDefault(x=>x.id==307);
            if(l307!=null)
            {
                var r307=LevelEvaluator.Evaluate(l307,V5Intent.Preparation,DifficultyClass.Normal,13);
                Check(r307.EmptyWaveExposure>0&&r307.EmptyWaveLossShare>=0&&r307.EmptyWaveLossShare<=1&&r307.EmptyWaveFromWinnable>=0&&r307.EmptyWaveFromWinnable<=1,"L307 empty wave measured off the win paths");
            }
            // Timer policies: worst-case expiry and never-expired graphs are both exhaustive for a timed level.
            var timed=(salePack?.levels??new Level[0]).FirstOrDefault(x=>x.rivalEvents.Any(RuleEngine.IsTimed)&&RuleEngine.HasSale(x));
            if(timed!=null)
            {
                var ge=ExperienceGraph.Build(timed,120000,TimingPolicy.Expired);var gn=ExperienceGraph.Build(timed,120000,TimingPolicy.NeverExpired);
                Check(ge.Complete&&gn.Complete,"L"+timed.id+" both timer policies exhaustive");
                var rt=LevelEvaluator.Evaluate(timed,V5Intent.Tension,DifficultyClass.Normal,10);
                Check(rt.SlowTimingChecked,"L"+timed.id+" slow-timing refill gate checked");
            }
        }
        // 11. V5.2: every timer expiry time (AnyTiming) contains both extreme policies and really explores mixed expiry;
        // the every-timing restock gate is computed; rescue gates per intent (approved L3 passes, an automatic rescue fails).
        static void V52(LevelCatalog catalog,LevelCatalog salePack,LevelCatalog timePack,LevelCatalog production,Action<bool,string> Check)
        {
            // Playtest catalog save slots: production keeps its old slot; each candidate catalog version gets its own.
            Check(ProductionCatalog.SlotSuffix(CatalogChoice.Production,"v5.2-balanced")==".production"&&ProductionCatalog.SlotSuffix(CatalogChoice.Production,null)==".production","production save slot unchanged");
            Check(ProductionCatalog.SlotSuffix(CatalogChoice.CandidateBalanced,"v5.2-balanced")==".candidate.v5.2-balanced","candidate save slot per catalog version");
            Check(ProductionCatalog.SlotSuffix(CatalogChoice.CandidateBalanced,"v5.3-balanced")!=ProductionCatalog.SlotSuffix(CatalogChoice.CandidateBalanced,"v5.2-balanced"),"a regenerated candidate never reuses an old slot");
            Check(ProductionCatalog.SlotSuffix(CatalogChoice.CandidateBalanced,"a b/c")==".candidate.a_b_c","slot suffix is a safe key");
            Check(ProductionCatalog.ResourceFor(CatalogChoice.Production)=="ProductionLevels"&&ProductionCatalog.ResourceFor(CatalogChoice.CandidateBalanced)=="CandidateBalancedLevels","catalog resources");
            int mixed=0,covered=0;
            foreach(var l in (timePack?.levels??new Level[0]).Where(x=>x.rivalEvents.Any(RuleEngine.IsTimed)))
            {
                var a=ExperienceGraph.Build(l,300000,TimingPolicy.AnyTiming);var e=ExperienceGraph.Build(l,300000,TimingPolicy.Expired);var n=ExperienceGraph.Build(l,300000,TimingPolicy.NeverExpired);
                if(!a.Complete||!e.Complete||!n.Complete)continue;covered++;
                Check(e.Index.Keys.All(a.Index.ContainsKey)&&n.Index.Keys.All(a.Index.ContainsKey),"L"+l.id+" any-timing graph contains both extreme timings");
                if(a.Index.Keys.Any(k=>!e.Index.ContainsKey(k)&&!n.Index.ContainsKey(k)))mixed++;
            }
            if(timePack!=null){Check(covered>=3,"timer regression covers "+covered+" timed pack levels");Check(mixed>=1,"mixed expiry reaches states neither extreme reaches");}
            var timed=(salePack?.levels??new Level[0]).FirstOrDefault(x=>x.rivalEvents.Any(RuleEngine.IsTimed)&&RuleEngine.HasSale(x));
            if(timed!=null)
            {
                var rt=LevelEvaluator.Evaluate(timed,V5Intent.Tension,DifficultyClass.Normal,10);
                Check(rt.AnyTimingChecked&&rt.AnyTimingStates>0,"L"+timed.id+" every-timing restock gate computed");
                Check(rt.AllWinsRefilledSlowTiming||!rt.SlowTimingChecked||!rt.AllWinsRefilledAnyTiming,"L"+timed.id+" every-timing gate is at least as strict as never-expired");
            }
            var l3=catalog.levels[2];var r3=LevelEvaluator.Evaluate(l3,V5Intent.Rescue,DifficultyClass.Easy,3);
            Check(!r3.IntentFails.Any(f=>f.StartsWith("rescue-")),"approved L3 passes the V5.2 Rescue gate: "+string.Join("; ",r3.IntentFails));
            Check(r3.RescueChoice>0&&r3.RescueChoice<=1&&r3.DecisiveCritical<=r3.CriticalRescueShare+1e-9,"rescue choice and decisive critical are bounded");
            // The original L517 was a negative example for the V5.2 intent gate.
            // Keep that scenario as a fixture when the live production level is rebalanced.
            var l517=new Level
            {
                id=517,name="Historical automatic rescue",rows=5,columns=5,board=new[]{"TEETC","MCTEC","MTMME","CEMCM","CEETE"},
                goals=new[]{new Goal{item="C",count=8},new Goal{item="E",count=9}},
                rivalEvents=new[]{new RivalEvent{target="C",capacity=1,countdown=2,
                    zone=new[]{new Cell{row=1,column=4},new Cell{row=1,column=5},new Cell{row=2,column=4},new Cell{row=2,column=5}}}},
                saleWaves=new[]{new SaleWave{turn=3,drops=new[]{new SaleDrop{column=3,items="CCEC"}}}},
                expectedSolution=new[]{new Move(5,4,5,5),new Move(3,1,3,2),new Move(5,4,5,5),new Move(1,3,2,3),new Move(4,2,4,3)},
                AnalyzePriorRetarget=true
            };
            var automatic=LevelEvaluator.Evaluate(l517,V5Intent.CriticalRescue,DifficultyClass.Hard,17);
            Check(automatic.CriticalRescueShare>.9&&automatic.RescueChoice<.05&&automatic.IntentFails.Any(f=>f.StartsWith("rescue-automatic")),
                "Historical L517: every move rescues, so critical 100% is not a decision (rescue-automatic)");
        }
        static V5Report Clone(V5Report r)
        {
            var x=(V5Report)typeof(V5Report).GetMethod("MemberwiseClone",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(r,null);
            x.HardFails=new List<string>();x.IntentFails=new List<string>();return x;
        }
    }
}
