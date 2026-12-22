using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Tools
{
    // FLASH SALE authoring commands (see README.md):
    //   sale <intent> <bases> <seed> <attempts> <want> <out.json> [firstId]
    //        bases: canonical.json[:id,id] or gen:<RescueIntent>:<count> (turn-mode base boards from the level generator)
    //   salereport <canonical.json> [ids]   sale quality report, with the no-sale twin for comparison
    public static class SaleCli
    {
        static string P(double x)=>double.IsNaN(x)?"  - ":(x*100).ToString("0",CultureInfo.InvariantCulture).PadLeft(3)+"%";
        public static List<Level> Bases(string spec,ulong seed)
        {
            if(spec.StartsWith("gen:"))
            {
                var p=spec.Split(':');var intent=(RescueIntent)Enum.Parse(typeof(RescueIntent),p[1],true);int n=int.Parse(p[2]);
                var list=new List<Level>();
                LevelGenerator.SearchTurn(GenSpec.For(intent),seed,4000,(l,r)=>{l.id=800+list.Count;LevelGenerator.Verify(l);list.Add(l);return list.Count<n;});
                return list;
            }
            var parts=spec.Split(new[]{".json:"},StringSplitOptions.None);
            var levels=TimedJson.LoadCanonical(parts.Length>1?parts[0]+".json":spec);
            if(parts.Length>1){var ids=parts[1].Split(',').Select(int.Parse).ToList();return ids.Select(id=>levels.First(l=>l.id==id)).ToList();}
            return levels.ToList();
        }
        public static int Design(string[] a)
        {
            var intent=(SaleIntent)Enum.Parse(typeof(SaleIntent),a[1],true);
            ulong seed=ulong.Parse(a[3]);
            var bases=Bases(a[2],seed);
            if(bases.Count==0){Console.Error.WriteLine("no base level");return 1;}
            var sw=Stopwatch.StartNew();
            var drafts=SaleDesigner.Design(bases,intent,seed,int.Parse(a[4]),int.Parse(a[5]),a.Length>7?int.Parse(a[7]):950,s=>Console.Error.WriteLine("  "+s));
            var list=new List<object>();
            foreach(var d in drafts)
            {
                Console.WriteLine($"L{d.Level.id} {intent} (base {d.BaseId})\n  {d.Rationale}");
                foreach(var row in d.Level.board)Console.WriteLine("    "+row);
                Console.WriteLine("    waves: "+Waves(d.Level));
                list.Add(TimedJson.Canonical(d.Level,"Base "+d.BaseId+". "+d.Rationale));
            }
            File.WriteAllText(a[6],TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"levels",list}})+"\n");
            Console.WriteLine($"{drafts.Count} draft(s) -> {a[6]} ({sw.ElapsedMilliseconds} ms)");
            return drafts.Count>0?0:1;
        }
        // zone <canonical> <id> <event 1-based> [out.json]: every zone mode for one rival event, with a recommendation.
        public static int Zone(Level l,int k,string outPath)
        {
            var sw=Stopwatch.StartNew();var (best,all,why)=ZoneDesigner.Recommend(l,k);
            Console.WriteLine($"L{l.id} {l.name} event #{k+1} ({l.rivalEvents[k].target}x{l.rivalEvents[k].capacity}, zone {l.rivalEvents[k].zone.Length} cells)");
            Console.WriteLine("  mode       status     min  announce  lost  dead  adapted  exposure  sure-miss  greedy  objective  lookahead");
            foreach(var r in all)
                Console.WriteLine($"  {r.Mode,-10} {r.Status,-10} {r.MinMoves,3}  {r.Activations,8}  {P(r.LostShare)}  {P(r.DeadShare)}   {P(r.AdaptedShare)}     {r.ExposureMean,5:0.00}     {P(r.EmptyThreatShare)}    {P(r.GreedyWin)}     {P(r.ObjectiveWin)}      {P(r.LookaheadWin)}");
            Console.WriteLine("  recommendation: "+why+$" ({sw.ElapsedMilliseconds} ms)");
            if(outPath!=null)File.WriteAllText(outPath,TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"levels",new List<object>{TimedJson.Canonical(best.Level,why)}}})+"\n");
            return 0;
        }
        // zoneintro <canonical> [ids] [out.json newId]: ranks easy adaptive-zone teaching variants (replenish, delayed announce).
        public static int ZoneIntro(IEnumerable<Level> pick,string outPath,int newId)
        {
            var c=ZoneDesigner.IntroCandidates(pick);
            Console.WriteLine("  score  level  min  adapted  seen(G/R)  acts(G)  sure-miss fixed->adaptive  greedy  objective  lookahead");
            foreach(var x in c.Take(12))
                Console.WriteLine($"  {x.Score,5:0.00}  L{x.Level.id,-4} {x.Adaptive.MinMoves,3}  {P(x.Adaptive.AdaptedShare)}  {P(x.SeenGreedy)}/{P(x.SeenRandom)}  {P(x.ActsGreedy)}   {P(x.Fixed.EmptyThreatShare)} -> {P(x.Adaptive.EmptyThreatShare)}      {P(x.Adaptive.GreedyWin)}   {P(x.Adaptive.ObjectiveWin)}     {P(x.Adaptive.LookaheadWin)}  t{x.Level.rivalEvents[0].triggerTurn}{(x.Adaptive.WinBeforeRival?" skippable":"")}");
            if(c.Count==0){Console.WriteLine("  no candidate");return 1;}
            Console.WriteLine("  best: "+c[0].Why);
            if(outPath!=null){var l=TimedRivalDesigner.Clone(c[0].Level);l.id=newId;if(!LevelGenerator.Verify(l))throw new InvalidOperationException("not solved");
                File.WriteAllText(outPath,TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"levels",new List<object>{TimedJson.Canonical(l,c[0].Why)}}})+"\n");}
            return 0;
        }
        // chainintro <canonical> <ids|all> [out.json newId]: easy multi-rival introduction (ZoneDesigner.ChainIntroCandidates).
        public static int ChainIntro(IEnumerable<Level> pick,string outPath,int newId)
        {
            ZoneDesigner.Rejects.Clear();
            var c=ZoneDesigner.ChainIntroCandidates(pick);
            Console.WriteLine("  rejected: "+string.Join(", ",ZoneDesigner.Rejects.OrderByDescending(k=>k.Value).Select(k=>k.Key+" x"+k.Value)));
            Console.WriteLine("  score  level  min  difficulty  acts(G)  sure-miss  greedy  objective  lookahead");
            foreach(var x in c.Take(12))
                Console.WriteLine($"  {x.Score,5:0.00}  L{x.Level.id,-4} {x.Second.MinMoves,3}  {x.Difficulty,10:0.00}  {P(x.ActsGreedy)}  {P(x.Second.EmptyThreatShare)}  {P(x.Second.GreedyWin)}   {P(x.Second.ObjectiveWin)}     {P(x.Second.LookaheadWin)}  {string.Join(" ",x.Level.rivalEvents[1].zone.Select(p=>p.row+","+p.column))}");
            if(c.Count==0){Console.WriteLine("  no candidate");return 1;}
            Console.WriteLine("  best: "+c[0].Why);
            if(outPath!=null){var l=TimedRivalDesigner.Clone(c[0].Level);l.id=newId;if(!LevelGenerator.Verify(l))throw new InvalidOperationException("not solved");
                File.WriteAllText(outPath,TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"levels",new List<object>{TimedJson.Canonical(l,c[0].Why)}}})+"\n");}
            return 0;
        }
        // zoneteach <canonical> <ids|all> [out.json newId]: two-cycle adaptive zone teaching level (ZoneDesigner.TwoCycleCandidates).
        public static int ZoneTeach(IEnumerable<Level> pick,string outPath,int newId)
        {
            ZoneDesigner.Rejects.Clear();
            var c=ZoneDesigner.TwoCycleCandidates(pick);
            Console.WriteLine("  rejected: "+string.Join(", ",ZoneDesigner.Rejects.OrderByDescending(k=>k.Value).Select(k=>k.Key+" x"+k.Value)));
            Console.WriteLine("  score  level  min  loss(G/R)  adapt-seen(G/R)  acts(G)  greedy  objective  lookahead");
            foreach(var x in c.Take(12))
                Console.WriteLine($"  {x.Score,5:0.00}  L{x.Level.id,-4} {x.Second.MinMoves,3}  {P(x.LossGreedy)}/{P(x.LossRandom)}  {P(x.SeenGreedy)}/{P(x.SeenRandom)}  {P(x.ActsGreedy)}  {P(x.Second.GreedyWin)}   {P(x.Second.ObjectiveWin)}     {P(x.Second.LookaheadWin)}  t{x.Level.rivalEvents[0].triggerTurn} cd{x.Level.rivalEvents[0].countdown} rest{x.Level.rivalEvents[1].rest}");
            if(c.Count==0){Console.WriteLine("  no candidate");return 1;}
            Console.WriteLine("  best: "+c[0].Why);
            if(outPath!=null){var l=TimedRivalDesigner.Clone(c[0].Level);l.id=newId;if(!LevelGenerator.Verify(l))throw new InvalidOperationException("not solved");
                File.WriteAllText(outPath,TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"levels",new List<object>{TimedJson.Canonical(l,c[0].Why)}}})+"\n");}
            return 0;
        }
        // salecompare <canonical> [ids]: each sale level next to its fair no-sale counterpart (goal capped at the shelf).
        public static int Compare(IEnumerable<Level> pick)
        {
            Console.WriteLine("| L | Variant | Min | Openings | Choice | Cascade moves | Random | Greedy | Objective | Lookahead | Complexity |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|");
            foreach(var l in pick)
            {
                if(!RuleEngine.HasSale(l))continue;
                foreach(var (name,x) in new[]{("SALE",l),("no SALE",SaleAnalysis.EquivalentWithoutSale(l))})
                {
                    var r=SaleAnalysis.Analyze(x,200000,60000,true);
                    string W(BotProfile p)=>P(r.Bot(p).Win).Trim();
                    Console.WriteLine($"| {l.id} | {name} ({string.Join(",",x.goals.Select(g=>g.item+g.count))}) | {r.MinMoves?.ToString()??"-"} | {P(r.WinningFirstMoveRatio).Trim()} | {P(r.MeaningfulChoiceRate).Trim()} | {P(r.CascadeMoveShare).Trim()} | "+
                        $"{W(BotProfile.Random)} | {W(BotProfile.Greedy)} | {W(BotProfile.Objective)} | {W(BotProfile.Lookahead)} | {r.MechanicComplexity:0.0} |");
                }
            }
            return 0;
        }
        // salepack <spec.tsv> <progression csv> <out canonical> <out unity mirror>
        // spec.tsv: source json, source id, new id, archetype, name, designIntent. Each level is re-validated, re-solved
        // (expectedSolution = shortest win under worst-case timing) and must pass SaleAnalysis without NO_SOLUTION.
        public static int Pack(string specPath,string progression,string outPath,string unityPath)
        {
            var levels=new List<object>();var mirror=new List<object>();
            foreach(var line in File.ReadAllLines(specPath).Where(x=>x.Trim().Length>0&&!x.StartsWith("#")))
            {
                var c=line.Split('\t');
                // srcId "950/nosale" = the fair no-sale counterpart of 950 (baseline for comparison).
                var src=c[1].Split('/');
                var l=TimedRivalDesigner.Clone(TimedJson.LoadCanonical(c[0]).First(x=>x.id==int.Parse(src[0])));
                if(src.Length>1&&src[1]=="nosale")l=SaleAnalysis.EquivalentWithoutSale(l);
                l.id=int.Parse(c[2]);l.name=c[4];l.designIntent=c[5];
                RuleEngine.Validate(l);
                if(!LevelGenerator.Verify(l))throw new InvalidOperationException("L"+l.id+" not solved");
                var r=SaleAnalysis.Analyze(l,400000,60000,false);
                if(!RuleEngine.HasSale(l)&&r.Flags.Contains("NO_SOLUTION"))throw new InvalidOperationException("L"+l.id+" baseline unsolvable");
                if(r.Flags.Contains("NO_SOLUTION")||!r.Complete)throw new InvalidOperationException("L"+l.id+" fails: "+string.Join(",",r.Flags));
                Console.WriteLine($"L{l.id} {l.name} [{c[3]}]: min {l.verification.minMoves} states {l.verification.states} waves {Waves(l)} flags {(r.Flags.Length==0?"none":string.Join(",",r.Flags))}");
                var o=TimedJson.Canonical(l,null);
                o.Insert(2,new KeyValuePair<string,object>("archetype",c[3]));
                levels.Add(o);mirror.Add(TimedJson.UnityMirror(o));
            }
            var prog=progression.Split(',').Select(int.Parse).Cast<object>().ToList();
            var note="Experimental FLASH SALE / Adaptive Zone pack (schema 2). Never overrides levels/prototype_levels.json or the time pack. "+
                "saleWaves: restock after reaching the cumulative energy threshold (after the rival), items drop per column, first item lowest; "+
                "verification = BFS under worst-case timing.";
            File.WriteAllText(outPath,TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"flashSaleNote",note},{"progression",prog},{"levels",levels}})+"\n");
            File.WriteAllText(unityPath,TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"progression",prog},{"levels",mirror}})+"\n");
            Console.WriteLine($"{levels.Count} level(s) -> {outPath}, {unityPath}");
            return 0;
        }
        // Pool for the Progression Director: every level of the given canonical files. Archetype = designIntent up to ':'.
        static List<LevelProfile> Pool(IEnumerable<string> files)
        {
            var pool=new List<LevelProfile>();
            foreach(var f in files)foreach(var l in TimedJson.LoadCanonical(f))
            {
                var arch=(l.designIntent??"").Split(':')[0];
                pool.Add(ProgressionDirector.Profile(l,arch.Length<=40?arch:""));
            }
            return pool;
        }
        // profile <canonical.json>...: difficulty proxy and mechanics of every level.
        public static int Profiles(string[] files)
        {
            Console.WriteLine("| L | Name | Mechanics | Difficulty | Min | Complexity | Comeback | Cascade moves |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|");
            foreach(var p in Pool(files))
                Console.WriteLine($"| {p.Id} | {p.Name} | {(p.Mechanics.Length==0?"-":p.Signature)} | {p.Difficulty:0.00} | {p.MinMoves?.ToString()??"-"} | {p.Complexity:0.0} | {(p.Comeback?"yes":"no")} | {P(p.CascadeMoveShare).Trim()} |");
            return 0;
        }
        // progression <beats.tsv> <base canonical> <pack canonical>...: beat plan -> ordered levels + evaluation,
        // printed next to the approved 15 alone (before). beats.tsv: role, target difficulty, mechanic to introduce
        // (or -), pinned id (or -).
        public static int Progression(string beatsPath,string baseFile,string[] packs)
        {
            var beats=File.ReadAllLines(beatsPath).Where(x=>x.Trim().Length>0&&!x.StartsWith("#")).Select(x=>x.Split('\t'))
                .Select(c=>new Beat(c[0],double.Parse(c[1],CultureInfo.InvariantCulture),c[2]=="-"?null:c[2],c[3]=="-"?(int?)null:int.Parse(c[3]))).ToList();
            var pool=Pool(new[]{baseFile}.Concat(packs));
            var baseIds=new HashSet<int>(TimedJson.LoadCanonical(baseFile).Select(l=>l.id));
            // Baselines (no-SALE twins kept for comparison) never enter the progression.
            pool.RemoveAll(p=>p.Archetype.StartsWith("Baseline"));
            Console.WriteLine("BEFORE: approved levels in catalog order");
            PrintProgression(ProgressionDirector.Evaluate(ProgressionDirector.Sequence(pool.Where(p=>baseIds.Contains(p.Id)).OrderBy(p=>p.Id).ToList())));
            var rep=ProgressionDirector.Direct(beats,pool,baseIds);
            Console.WriteLine();
            Console.WriteLine("AFTER: director proposal");
            Console.WriteLine("| # | Beat | L | Name | Mechanics | Difficulty | Why |");
            Console.WriteLine("|---|---|---|---|---|---|---|");
            foreach(var s in rep.Slots)
                Console.WriteLine($"| {s.Index} | {s.Beat.Role}{(s.Beat.Introduce!=null?" ("+s.Beat.Introduce+")":"")} | {s.Level.Id} | {s.Level.Name} | {(s.Level.Mechanics.Length==0?"-":s.Level.Signature)} | {s.Level.Difficulty:0.00} | {s.Why} |");
            PrintProgression(rep);
            Console.WriteLine("progression: "+string.Join(",",rep.Slots.Select(s=>s.Level.Id)));
            return rep.HardViolations.Count==0?0:1;
        }
        static List<Beat> ReadBeats(string path)=>File.ReadAllLines(path).Where(x=>x.Trim().Length>0&&!x.StartsWith("#")).Select(x=>x.Split('\t'))
            .Select(c=>new Beat(c[0],double.Parse(c[1],CultureInfo.InvariantCulture),c[2]=="-"?null:c[2],c[3]=="-"?(int?)null:int.Parse(c[3]))).ToList();
        // progcompare <base canonical> <pack canonical>... -- <beats.tsv>...: explores every beat plan (e.g. SALE early / mid /
        // late) under several SALE frequency limits, ranks the complete 20-level candidates, prints the best of each plan,
        // the chosen order and the GD ledger for every SALE slot (needed? why here? new? ready? release? simple? without SALE?).
        public static int ProgCompare(string baseFile,string[] packs,string[] beatFiles)
        {
            var pool=Pool(new[]{baseFile}.Concat(packs));
            var baseIds=new HashSet<int>(TimedJson.LoadCanonical(baseFile).Select(l=>l.id));
            pool.RemoveAll(p=>p.Archetype.StartsWith("Baseline"));
            var plans=beatFiles.Select(f=>(Path.GetFileNameWithoutExtension(f),(IList<Beat>)ReadBeats(f))).ToList();
            var all=ProgressionDirector.Explore(plans,pool,baseIds,new[]{3,4,5,6,int.MaxValue},new[]{1,2,3});
            var before=ProgressionDirector.Evaluate(ProgressionDirector.Sequence(pool.Where(p=>baseIds.Contains(p.Id)).OrderBy(p=>p.Id).ToList()));
            Console.WriteLine("| Candidate | Hard | Score | SALE (first, max/5, adjacent, variety) | Novelty | Load | Repeat | Similarity | Smooth | Tension | Comeback | Mastery | Order |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            void Row(string name,ProgressionReport r)=>Console.WriteLine($"| {name} | {(r.HardViolations.Count==0?"ok":r.HardViolations.Count+" violation(s)")} | {r.Score:0.000} | {r.SaleCount} (L{r.SaleFirstSlot}, {r.SaleMaxInWindow}, {r.SaleAdjacentPairs}, {P(r.SaleVariety).Trim()}) | "+
                $"{r.NoveltyIntervalMean:0.0} | {r.MaxLearningLoad} | {r.LongestRepeat} | {r.MaxAdjacentSimilarity:0.00} | {P(r.CurveSmoothness).Trim()} | {P(r.TensionRelease).Trim()} | {P(r.ComebackFrequency).Trim()} | {P(r.Mastery).Trim()} | {string.Join(",",r.Slots.Select(s=>s.Level.Id))} |");
            Row("BEFORE (15 approved, catalog order)",before);
            foreach(var r in all)Row(r.Name,r);
            Console.WriteLine();
            Console.WriteLine("Best candidate of each plan:");
            Console.WriteLine("| Candidate | Hard | Score | SALE (first, max/5, adjacent, variety) | Novelty | Load | Repeat | Similarity | Smooth | Tension | Comeback | Mastery | Order |");
            Console.WriteLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            Row("BEFORE (15 approved, catalog order)",before);
            foreach(var g in all.Where(r=>r.HardViolations.Count==0).GroupBy(r=>r.Name.Split(' ')[0]))Row(g.First().Name,g.First());
            Console.WriteLine();
            // Retention view (review 12/12/2026 #2): the first ten levels on their own, next to (not inside) the score.
            Console.WriteLine("Retention view (best of each plan; difficulty = bot proxy):");
            Console.WriteLine("| Candidate | Hard in a row (1-10 / all) | Slots 1-10 max / mean / spikes | Hardest intro | First SALE | Curve 1-10 |");
            Console.WriteLine("|---|---|---|---|---|---|");
            void Ret(string name,ProgressionReport r)=>Console.WriteLine($"| {name} | {r.EarlyHardInARow} / {r.HardInARow} | {r.EarlyMax:0.00} / {r.EarlyMean:0.00} / {r.EarlySpikes} | {r.MaxIntroDifficulty:0.00} | {(r.SaleFirstSlot==0?"-":"slot "+r.SaleFirstSlot)} | {string.Join(" ",r.Curve.Take(10).Select(x=>x.ToString("0.00")))} |");
            Ret("BEFORE (15 approved, catalog order)",before);
            foreach(var g in all.Where(r=>r.HardViolations.Count==0).GroupBy(r=>r.Name.Split(' ')[0]))Ret(g.First().Name,g.First());
            Console.WriteLine();
            Console.WriteLine("SALE frequency for the best plan (same beats, other limits):");
            var top=all.FirstOrDefault(r=>r.HardViolations.Count==0);
            if(top!=null)foreach(var r in all.Where(r=>r.HardViolations.Count==0&&r.Name.Split(' ')[0]==top.Name.Split(' ')[0]))
                Console.WriteLine($"  {r.Name}: SALE {r.SaleCount} levels (max {r.SaleMaxInWindow} in 5, adjacent {r.SaleAdjacentPairs}), freshness {r.SaleFreshness:0.00}, comeback {P(r.ComebackFrequency).Trim()}, mastery {P(r.Mastery).Trim()}, score {r.Score:0.000}");
            foreach(var v in all.Where(r=>r.HardViolations.Count>0).SelectMany(r=>r.HardViolations.Select(h=>r.Name.Split(' ')[0]+": "+h)).Distinct())Console.WriteLine("  hard: "+v);
            var best=all.FirstOrDefault(r=>r.HardViolations.Count==0);
            if(best==null){Console.WriteLine("no candidate passes the hard rules");return 1;}
            Console.WriteLine();
            Console.WriteLine("CHOSEN: "+best.Name);
            Console.WriteLine("| # | Beat | L | Name | Mechanics | Difficulty | Why |");
            Console.WriteLine("|---|---|---|---|---|---|---|");
            foreach(var s in best.Slots)
                Console.WriteLine($"| {s.Index} | {s.Beat.Role}{(s.Beat.Introduce!=null?" ("+s.Beat.Introduce+")":"")} | {s.Level.Id} | {s.Level.Name} | {(s.Level.Mechanics.Length==0?"-":s.Level.Signature)} | {s.Level.Difficulty:0.00} | {s.Why} |");
            PrintProgression(best);
            Console.WriteLine();
            Console.WriteLine("SALE ledger:");
            var twins=new Dictionary<int,LevelProfile>();
            // "Without SALE": the same list if the shelf can still finish it, else the fair twin (list capped at the shelf).
            foreach(var line in ProgressionDirector.SaleLedger(best,p=>twins.TryGetValue(p.Id,out var t)?t:twins[p.Id]=ProgressionDirector.Profile(
                p.Report!=null&&p.Report.SolvableWithoutSale?SaleAnalysis.WithoutSale(p.Level):SaleAnalysis.EquivalentWithoutSale(p.Level))))
                Console.WriteLine(line);
            Console.WriteLine();
            Console.WriteLine("Pack levels left out of the chosen order (Level Tool \"suggested slot\" logic):");
            var order=best.Slots.Select(s=>s.Level).ToList();
            foreach(var p in pool.Where(p=>p.Id>=300&&order.All(o=>o.Id!=p.Id)))
            {var (slot,why)=ProgressionDirector.SuggestSlot(order,p);Console.WriteLine($"  L{p.Id} {p.Name} ({p.Archetype}): slot {slot}, {why}");}
            Console.WriteLine("progression: "+string.Join(",",best.Slots.Select(s=>s.Level.Id)));
            return 0;
        }
        static void PrintProgression(ProgressionReport r)
        {
            Console.WriteLine($"hard violations: {(r.HardViolations.Count==0?"none":string.Join("; ",r.HardViolations))}");
            Console.WriteLine($"novelty interval {r.NoveltyIntervalMean:0.0} | max learning load {r.MaxLearningLoad} | longest repeat {r.LongestRepeat} | max adjacent similarity {r.MaxAdjacentSimilarity:0.00} | "+
                $"curve smoothness {P(r.CurveSmoothness).Trim()} | tension-release {P(r.TensionRelease).Trim()} | comeback frequency {P(r.ComebackFrequency).Trim()} | mastery {P(r.Mastery).Trim()}");
            Console.WriteLine("curve: "+string.Join(" ",r.Curve.Select(x=>x.ToString("0.00",CultureInfo.InvariantCulture))));
            foreach(var w in r.Warnings)Console.WriteLine("  warn: "+w);
        }
        public static string Waves(Level l)=>!RuleEngine.HasSale(l)?"-":string.Join(" | ",l.saleWaves.Select(w=>"T"+w.turn+" "+string.Join(",",w.drops.Select(d=>"c"+d.column+":"+d.items))))+
            (string.IsNullOrEmpty(l.saleOverflow)?"":" ("+l.saleOverflow+")");
        public static int Report(Level[] levels,IEnumerable<Level> pick)
        {
            foreach(var l in pick)
            {
                var sw=Stopwatch.StartNew();var r=SaleAnalysis.Analyze(l);
                Console.WriteLine($"L{l.id,-4} {l.name}: {r.Status} states {r.States} min {r.MinMoves} | waves {Waves(l)} | complexity {r.MechanicComplexity:0.0} ({sw.ElapsedMilliseconds} ms)");
                Console.WriteLine($"  without sale: {(RuleEngine.HasSale(l)?(r.SolvableWithoutSale?"solvable min "+r.MinMovesWithoutSale:"UNSOLVABLE"):"-")} | waves needed {r.WavesNeeded} pre-sale win {r.PreSaleWin} win-before-rival {r.WinBeforeRival} late wins {P(r.LateWinShare)}");
                Console.WriteLine($"  openings {P(r.WinningFirstMoveRatio)} meaningful choice {P(r.MeaningfulChoiceRate)} | post-sale {P(r.PostSaleSolvability)} stakes {P(r.PreparationStakes)} cascade {P(r.SaleCascadeRate)} "+
                    $"deadlock {P(r.DeadlockSaleRate)} stuck-before-sale {P(r.DeadlockBeforeSaleRate)}"+(l.saleRescue==SaleRule.RescueEarly?$" rescue-only {r.RescueOnly} min-no-rescue {r.MinMovesWithoutRescue}":"")+$" into-zone {P(r.IntoZoneRate)} fresh-target-in-zone {P(r.FreshTargetIntoZoneRate)} | behind {P(r.BehindShare)} comeback {P(r.ComebackPotential)}");
                Console.WriteLine("  bot        win  no-sale  reach");
                foreach(var b in r.Bots)
                {
                    var n=r.BotNoSale(b.Profile);
                    Console.WriteLine($"  {b.Profile,-10} {P(b.Win)}  {(n==null?"  - ":P(n.Win))}    {(r.ReachSale==null?"  - ":P(r.ReachSale[(int)b.Profile]))}");
                }
                Console.WriteLine("  flags: "+(r.Flags.Length==0?"none":string.Join(", ",r.Flags)));
            }
            return 0;
        }
    }
}
