using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Tools
{
    // Journey pipeline (ĐỀ XUẤT 23/12/2026), any level range:
    //   v5journey plan     <from> <to> <planSeed>
    //   v5journey pool     <from> <to> <planSeed> <displays d,d|all> <variants a-b> <evals> <want> <out.json> [seed=1]
    //   v5journey assemble <from> <to> <planSeed> <pool dir> <pins.json|-> <pin ids d,d|-> <out.json> <version> <firstId>
    // Continue an approved line: add after=<catalog.json> to every command and use - - for the pins. The approved levels are
    // read as history (progression laws, near copies, products), the Item Director chooses the products, and only the new
    // levels are written. An assemble pool directory may also hold levels made for another range (a+b: several directories).
    // Pools can be built in parallel and in several rounds: the same slot and variant always give the same candidates.
    public static class V5Journey
    {
        static string F(double v,string f="0.0")=>v.ToString(f,CultureInfo.InvariantCulture);
        static string P(double v)=>(100*v).ToString("0",CultureInfo.InvariantCulture);
        public static int Run(string[] a)
        {
            var plan=JourneyPlanner.Plan(int.Parse(a[2]),int.Parse(a[3]),ulong.Parse(a[4]));
            // after=<approved catalog>: the range continues that line. Its levels are history (never changed) and its products
            // decide whether the plan must keep a pair of Rival-free levels for one that is hard to see on the red zone.
            var after=a.FirstOrDefault(x=>x.StartsWith("after="))?.Substring(6);if(after!=null)a=a.Where(x=>!x.StartsWith("after=")).ToArray();
            if(after!=null)
            {
                var seen=new HashSet<char>(V5Items.History(after).SelectMany(h=>h.Palette));var lib=ItemLibrary.Default;
                if(lib.Items.Any(c=>!seen.Contains(c)&&lib.LowContrast(c))){int at=JourneyPlanner.MakeRoom(plan);if(at>0)Console.WriteLine("#"+at+" plays without a Rival: room for a low-contrast product");}
            }
            switch(a[1])
            {
                case "plan":foreach(var s in plan)Console.WriteLine(s);Console.WriteLine("score "+F(JourneyPlanner.Score(plan))+" classes "+string.Concat(plan.Select(s=>s.Class.ToString()[0])));return 0;
                case "bench":
                {
                    foreach(var s in plan.Where(x=>a[5].Split(',').Contains(x.Display.ToString())))
                    {
                        var spec=JourneyPlanner.Recipe(s,int.Parse(a[6]));var rng=new GenRng(5);V5Config.SkipTimingGraphs=true;
                        double tD=0,tE=0,tG=0;int nD=0,nE=0,states=0,inc=0;var sw=new Stopwatch();var tot=Stopwatch.StartNew();
                        while(tot.ElapsedMilliseconds<9000)
                        {
                            var q=GeneratorV5.LayeredStart(spec,rng);q=q==null?null:GeneratorV5.Fit(q,spec);if(q==null)continue;
                            sw.Restart();var d=RefillDesigner.Design(q,spec,rng,null);tD+=sw.Elapsed.TotalMilliseconds;nD++;if(d==null)continue;
                            sw.Restart();var g=ExperienceGraph.Build(d,6000);tG+=sw.Elapsed.TotalMilliseconds;
                            sw.Restart();var r=LevelEvaluator.Evaluate(d,spec.Intent,spec.Target,s.Display,6000,false);tE+=sw.Elapsed.TotalMilliseconds;nE++;states+=r.States;if(!r.Complete)inc++;
                        }
                        Console.WriteLine($"{s} {spec.Rows}x{spec.Cols} k{spec.Colors} g{spec.GoalKinds}: design {F(tD/Math.Max(1,nD))} ms x{nD}, graph {F(tG/Math.Max(1,nE))} ms, evaluate {F(tE/Math.Max(1,nE))} ms x{nE}, states {states/Math.Max(1,nE)}, incomplete {inc}");
                    }
                    return 0;
                }
                case "pool":return Pool(plan,a,after);
                case "assemble":return Assemble(plan,a,after);
                default:return -1;
            }
        }

        // Search-time timer seconds are irrelevant to the exact graphs (every expiry order is checked); the class sets the pressure.
        static readonly float[] Seconds={15,12,10,10};
        static readonly Dictionary<Level,DifficultyClass> measured=new Dictionary<Level,DifficultyClass>();
        static DifficultyClass MeasuredOf(Level l)
        {
            if(!measured.TryGetValue(l,out var c))measured[l]=c=LevelEvaluator.Evaluate(l,V5Intent.Achievement,DifficultyClass.Normal,12,20000,false).Measured;
            return c;
        }
        static int Pool(List<JourneySlot> plan,string[] a,string after)
        {
            var only=a[5]=="all"?null:new HashSet<int>(a[5].Split(',').Select(int.Parse));var v=a[6].Split('-').Select(int.Parse).ToArray();
            int evals=int.Parse(a[7]),want=int.Parse(a[8]);ulong seed=ulong.Parse((a.Skip(10).FirstOrDefault(x=>x.StartsWith("seed="))??"seed=1").Substring(5));
            var list=new List<object>();
            // Levels that already passed the V5 gates (earlier catalogs) are starting points for variations, never copied.
            var known=new List<Level>();
            foreach(var x in a.Skip(10).Where(q=>q.StartsWith("seeds=")).SelectMany(q=>q.Substring(6).Split(';')))known.AddRange(TimedJson.LoadCanonical(x).Where(l=>l.id>3&&RuleEngine.HasSale(l)&&InitialBoard.Audit(l).Pass));
            var used=new HashSet<string>(known.Select(LevelGenerator.CanonicalFingerprint));
            // Continuing a line: a variation of an approved level is no use, as a starting point or as a result.
            var old=after==null?new List<Level>():after.Split('+').SelectMany(TimedJson.LoadCanonical).Where(l=>l.id>3).ToList();
            bool New(Level l)=>old.All(q=>JourneyPlanner.BoardOverlap(q,l)<=JourneyPlanner.NearCopy);
            known=known.Where(New).ToList();
            // avoid=<pool;pool>: drafts already in hand. They may start a search, but its results must be other puzzles.
            old.AddRange(a.Skip(10).Where(q=>q.StartsWith("avoid=")).SelectMany(q=>q.Substring(6).Split(';')).SelectMany(TimedJson.LoadCanonical));
            foreach(var s in plan.Where(x=>only==null||only.Contains(x.Display)))for(int k=v[0];k<=v[v.Length-1];k++)
            {
                var sw=Stopwatch.StartNew();var spec=JourneyPlanner.Recipe(s,k,seed);
                V5Config.SkipTimingGraphs=true;
                List<V5Candidate> found;
                // Harvest: a draft met on the way that misses this slot may be exactly what another slot asks for.
                var extra=new List<(Level l,SlotSpec spec,JourneySlot slot)>();int tries=0;
                GeneratorV5.OnEvaluated=(x,r)=>
                {
                    if(tries>=120||!r.Complete||r.Charge==null||r.HardFails.Any(f=>!f.StartsWith("difficulty")&&!f.StartsWith("casual-win")&&!f.StartsWith("skilled-win")&&!f.StartsWith("hidden-trap")&&!f.StartsWith("winning-openings")&&!f.StartsWith("superhard")))return;
                    string fp=LevelGenerator.CanonicalFingerprint(x);if(used.Contains(fp)||!New(x))return;
                    foreach(var o in plan)
                    {
                        if(o.Class!=r.Measured||extra.Count(e=>e.slot==o)>=3)continue;
                        var fit=JourneyPlanner.Serves(x,o,r,seed,5000);if(o.Class==r.Measured&&o.Plays(JourneyPlanner.PlanOf(x)))tries++;
                        if(fit!=null)extra.Add((TimedRivalDesigner.Clone(x),fit,o));
                    }
                };
                var mine=known.Where(l=>s.Plays(JourneyPlanner.PlanOf(l))&&Math.Abs((int)MeasuredOf(l)-(int)s.Class)<=1&&l.saleWaves.Length>=s.MinWaves&&l.saleWaves.Length<=s.MaxWaves&&JourneyPlanner.Fits(l,s)).ToList();
                try{found=GeneratorV5.Search(spec,mine,GenRng.Mix(seed,"journey/"+k),evals,want,null,x=>!used.Contains(LevelGenerator.CanonicalFingerprint(x))&&New(x),5000,250);}finally{V5Config.SkipTimingGraphs=false;GeneratorV5.OnEvaluated=null;}
                var causes=GeneratorV5.Rejections;int kept=0;var harvest=new List<int>();
                foreach(var (l,use,slot,own) in found.Select(c=>(c.Level,c.Slot,s,true)).Concat(extra.Select(e=>(e.l,e.spec,e.slot,false))))
                {
                    foreach(var e in l.rivalEvents.Where(RuleEngine.IsTimed))e.timerSeconds=Seconds[(int)slot.Class];
                    var sol=Solver.Solve(l,null,500000);if(sol.MinMoves==null)continue;
                    l.expectedSolution=sol.Solution.ToArray();
                    l.verification=new Verification{states=sol.States,winningTerminalStates=sol.WinningTerminalStates,minMoves=sol.MinMoves.Value,validFirstMoves=sol.ValidFirstMoves,winningStealCounts=sol.WinningStealCounts.ToArray()};
                    var r=LevelEvaluator.Evaluate(l,use.Intent,slot.Class,slot.Display,120000,false);
                    if(!GeneratorV5.Accept(r,use))continue;
                    var o=TimedJson.Canonical(l);o.Add("slot",new TimedJson.Obj{{"display",slot.Display},{"beat",slot.Beat.ToString()},{"class",slot.Class.ToString()},{"rival",slot.Rival.ToString()},{"intent",use.Intent.ToString()},{"variant",k},{"seed",(int)seed}});
                    list.Add(o);kept++;if(!own)harvest.Add(slot.Display);
                }
                Console.WriteLine($"#{s.Display} v{k} {s.Class} {s.Rival} {spec.Intent} {spec.Rows}x{spec.Cols} k{spec.Colors} g{spec.GoalKinds}: {kept}/{found.Count} ({sw.ElapsedMilliseconds/1000}s)"+
                    (harvest.Count>0?" harvest #"+string.Join(",#",harvest):"")+(kept>0?"":" | "+string.Join(", ",causes.OrderByDescending(x=>x.Value).Where(x=>!x.Key.StartsWith("sale-design")).Take(6).Select(x=>x.Key+" "+x.Value))+(GeneratorV5.Closest==null?"":" | closest D"+F(GeneratorV5.Closest.Report.Difficulty)+" gap "+F(spec.DepthGap(GeneratorV5.Closest.Report),"0.00")+" "+string.Join(";",GeneratorV5.Closest.Report.HardFails.Concat(GeneratorV5.Closest.Report.IntentFails)))));
            }
            File.WriteAllText(a[9],TimedJson.Stringify(new TimedJson.Obj{{"levels",list}})+"\n");
            return 0;
        }

        internal static List<JourneyCandidate> Load(string dir,List<JourneySlot> plan)
        {
            var raw=new List<(Level l,JourneySlot s,V5Intent intent,int variant,ulong seed,string file)>();
            foreach(var f in dir.Split('+').SelectMany(d=>Directory.GetFiles(d,"*.json").OrderBy(x=>x,StringComparer.Ordinal)))
            {
                var levels=TimedJson.LoadCanonical(f);int i=0;
                foreach(var x in TimedJson.L(TimedJson.G(TimedJson.Parse(File.ReadAllText(f)),"levels")))
                {
                    var m=TimedJson.G(x,"slot");var l=levels[i++];int d=TimedJson.I(TimedJson.G(m,"display"));
                    var s=plan.FirstOrDefault(p=>p.Display==d);var intent=(V5Intent)Enum.Parse(typeof(V5Intent),(string)TimedJson.G(m,"intent"));
                    if(s!=null&&(s.Class.ToString()!=(string)TimedJson.G(m,"class")||s.Rival.ToString()!=(string)TimedJson.G(m,"rival")))s=null;   // made for another plan
                    // Made for another range: offered to every slot of this plan that it fits (all limits re-checked).
                    if(s==null)
                    {
                        var c=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),(string)TimedJson.G(m,"class"));var rv=(RivalPlan)Enum.Parse(typeof(RivalPlan),(string)TimedJson.G(m,"rival"));
                        foreach(var o in plan.Where(o=>o.Class==c&&o.Plays(rv)))raw.Add((l,o,o.Intents[0],TimedJson.I(TimedJson.G(m,"variant")),(ulong)TimedJson.I(TimedJson.G(m,"seed")),"#"+d));
                        continue;
                    }
                    // A pool entry of another plan is used only when it fits this plan's slot.
                    if(s==null||s.Class.ToString()!=(string)TimedJson.G(m,"class")||s.Rival.ToString()!=(string)TimedJson.G(m,"rival")||!(s.Intents.Contains(intent)||s.Alternatives.Contains(intent)))continue;
                    raw.Add((l,s,intent,TimedJson.I(TimedJson.G(m,"variant")),(ulong)TimedJson.I(TimedJson.G(m,"seed")),Path.GetFileName(f)));
                }
            }
            var res=new JourneyCandidate[raw.Count];V5Config.SkipTimingGraphs=true;   // each entry passed the full evaluation in Pool; the chosen ones are evaluated in full again
            Parallel.For(0,raw.Count,new ParallelOptions{MaxDegreeOfParallelism=6},i=>
            {
                var (l,s,intent,variant,seed,file)=raw[i];
                if(file[0]=='#')
                {
                    var e=LevelEvaluator.Evaluate(l,intent,s.Class,s.Display,120000,false);var fit=e.Measured==s.Class?JourneyPlanner.Serves(l,s,e,seed,120000):null;
                    if(fit!=null){var y=TimedRivalDesigner.Clone(l);y.verification=l.verification;y.expectedSolution=l.expectedSolution;
                        res[i]=new JourneyCandidate{Display=s.Display,Level=y,Report=LevelEvaluator.Evaluate(l,fit.Intent,s.Class,s.Display,120000,false),Intent=fit.Intent,Spec=fit,Origin="journey slot "+file+" variant "+variant+" seed "+seed+", moved to #"+s.Display};}
                    return;
                }
                var spec=JourneyPlanner.Recipe(s,variant,seed).With(intent);spec.Rows=l.rows;spec.Cols=l.columns;spec.Colors=JourneyPlanner.Kinds(l);spec.GoalKinds=l.goals.Length;
                var r=LevelEvaluator.Evaluate(l,intent,s.Class,s.Display,120000,false);
                if(r.Pass&&JourneyPlanner.Serves(l,s,r,seed,120000)!=null)res[i]=new JourneyCandidate{Display=s.Display,Level=l,Report=r,Intent=intent,Spec=spec,Origin="journey slot #"+s.Display+" variant "+variant+" seed "+seed};
            });
            // A level found for one slot is offered to every other slot of the same class and Rival plan (chapter limits re-checked).
            var foreign=res.Where((x,i)=>x!=null&&raw[i].file[0]=='#').ToList();var own=res.Where((x,i)=>x!=null&&raw[i].file[0]!='#').ToList();var cross=new JourneyCandidate[own.Count][];
            Parallel.For(0,own.Count,new ParallelOptions{MaxDegreeOfParallelism=6},i=>
            {
                var c=own[i];var rival=JourneyPlanner.PlanOf(c.Level);
                cross[i]=plan.Where(o=>o.Display!=c.Display&&o.Class==c.Report.Measured&&o.Plays(rival)).Select(o=>
                {
                    var spec=JourneyPlanner.Serves(c.Level,o,c.Report,1,120000);
                    return spec==null?null:new JourneyCandidate{Display=o.Display,Level=TimedRivalDesigner.Clone(c.Level),Report=LevelEvaluator.Evaluate(c.Level,spec.Intent,o.Class,o.Display,120000,false),Intent=spec.Intent,Spec=spec,Origin=c.Origin+", moved to #"+o.Display};
                }).Where(x=>x!=null).ToArray();
            });
            V5Config.SkipTimingGraphs=false;
            return own.Concat(cross.SelectMany(x=>x)).Concat(foreign).ToList();
        }

        static int Assemble(List<JourneySlot> plan,string[] a,string after)
        {
            var pools=new List<IList<JourneyCandidate>>();var all=Load(a[5],plan);
            int done=0;   // last approved level: everything up to it is history
            if(after!=null)foreach(var e in V5Cli.Entries(after).OrderBy(e=>e.Display))
            {
                done=e.Display;pools.Add(new[]{new JourneyCandidate{Display=e.Display,Level=e.Level,Report=e.Report,Intent=e.Intent,Spec=new SlotSpec{Display=e.Display,Target=e.Target,Intent=e.Intent},Origin="approved"}});
            }
            if(after!=null&&plan[0].Display!=done+1){Console.WriteLine("the approved line ends at #"+done+", the plan starts at #"+plan[0].Display);return 1;}
            if(a[6]!="-")
            {
                var src=TimedJson.LoadCanonical(a[6]);int d=0;var intents=new[]{V5Intent.Teaching,V5Intent.Surprise,V5Intent.Rescue};
                foreach(var id in a[7].Split(',').Select(int.Parse))
                {
                    d++;var l=src.First(x=>x.id==id);var spec=new SlotSpec{Display=d,Target=DifficultyClass.Easy,Intent=intents[Math.Min(d,3)-1]};
                    pools.Add(new[]{new JourneyCandidate{Display=d,Level=l,Report=LevelEvaluator.Evaluate(l,spec.Intent,spec.Target,d),Intent=spec.Intent,Spec=spec,Origin="pinned approved level L"+id}});
                }
            }
            // Drafts too close to an approved level are out before anything is counted.
            if(after!=null){var old=pools.Select(q=>q[0]).Where(q=>q.Display>3).Select(q=>q.Level).ToList();all=all.Where(c=>old.All(q=>JourneyPlanner.BoardOverlap(q,c.Level)<=JourneyPlanner.NearCopy)).ToList();}
            bool missing=false;
            foreach(var s in plan)
            {
                var p=all.Where(c=>c.Display==s.Display).GroupBy(c=>LevelGenerator.CanonicalFingerprint(c.Level)).Select(g=>g.First()).OrderByDescending(c=>c.Value).ToList();
                // At most four drafts of one family, so a rich family never hides the others.
                var reps=new List<Level>();var size=new List<int>();
                p=p.Where(c=>{int k=reps.FindIndex(q=>JourneyPlanner.BoardOverlap(q,c.Level)>JourneyPlanner.NearCopy);if(k<0){reps.Add(c.Level);size.Add(1);return true;}return ++size[k]<=4;}).Take(30).ToList();int fam=reps.Count;
                Console.WriteLine(s+": "+p.Count+" candidates, "+fam+" distinct, D "+string.Join("/",p.Select(c=>F(c.Report.Difficulty,"0")).Distinct().Take(8))+(p.Count>0?", best value "+F(p[0].Value):""));if(p.Count==0)missing=true;pools.Add(p);
            }
            if(missing){Console.WriteLine("slots without candidates: nothing written (gates are not lowered)");return 1;}
            if(a.Contains("debug"))foreach(var q in pools.Skip(done))Console.WriteLine("#"+q[0].Display+" "+string.Join(" ",q.Take(12).Select(c=>F(c.Report.Difficulty,"0")+"n"+P(c.Report.NearLossExposure)+"f"+q.TakeWhile(e=>e!=c).Count(e=>JourneyPlanner.BoardOverlap(e.Level,c.Level)>JourneyPlanner.NearCopy))));
            var pick=JourneyPlanner.AssembleThin(pools);if(pick==null){Console.WriteLine("no sequence satisfies the jump, near-loss and near-copy limits, stuck at #"+JourneyPlanner.StuckAt);return 1;}
            // Products: the whole line is allocated at once, then every level is renamed (the puzzle does not change).
            bool Pin(int id)=>a[6]!="-"&&id<=3;
            if(after!=null)
            {
                foreach(var c in pick.Where(c=>c.Display>done))c.Level.id=int.Parse(a[10])+c.Display;
                var next=pick.Where(c=>c.Display>done).ToList();var named=ItemDirector.Apply(V5Items.History(after),next.Select(c=>(c.Level,c.Display,c.Report.Measured)).ToList(),new ItemPolicy{Seed=ulong.Parse(a.FirstOrDefault(x=>x.StartsWith("itemseed="))?.Substring(9)??"1")},out var d);
                for(int i=0;i<next.Count;i++){named[i].verification=next[i].Level.verification;named[i].expectedSolution=next[i].Level.expectedSolution;next[i].Level=named[i];}
                var broken=ItemDirector.Audit(pick.Select(c=>ItemLevel.From(c.Level,c.Display,c.Report.Measured)).ToList(),done+1,out var stats);
                Console.WriteLine("products: new "+(d.Intro.Count==0?"none":string.Join(" ",d.Intro.Select(x=>x.Key+"#"+x.Value)))+(d.Waiting==""?"":", waiting "+d.Waiting)+" | "+string.Join(" ",d.Picks.Select(x=>x.Pool)));V5Items.Print(stats);
                if(broken.Count>0){Console.WriteLine("product laws broken: "+string.Join("; ",broken));return 1;}
            }
            else
            {
            foreach(var c in pick)if(c.Display>3||a[6]=="-")c.Level.id=int.Parse(a[10])+c.Display;
            var items=JourneyItems.Best(pick.Select(c=>(c.Level,c.Display,c.Report.Measured)).ToList(),Pin,ulong.Parse(a[4]),9000);
            Console.WriteLine("products: "+string.Join(" ",items.Intro.Select(i=>i.Key+"#"+i.Value))+" score "+F(items.Score,"0.00")+" exposures "+string.Join(" ",items.Exposures.Select(x=>x.Key+":"+x.Value))+(items.Violations.Count>0?" VIOLATIONS "+string.Join("; ",items.Violations):""));
            foreach(var c in pick)if(items.Map.TryGetValue(c.Display,out var map)){var y=ItemPlanner.Relabel(c.Level,map);y.verification=c.Level.verification;y.expectedSolution=c.Level.expectedSolution;c.Level=y;}
            var laws=JourneyItems.Audit(pick.Select(c=>(c.Level,c.Display,c.Report.Measured)).ToList(),out _);
            if(laws.Count>0){Console.WriteLine("product laws broken: "+string.Join("; ",laws));return 1;}
            }
            int first=int.Parse(a[10]);var levels=new List<object>();var order=new List<int>();var entries=new List<ProgressionEntry>();
            foreach(var c in pick)
            {
                if(c.Display<=done){entries.Add(JourneyPlanner.Entry(c));continue;}
                var l=c.Level;
                if(c.Display>3||a[6]=="-"){l.id=first+c.Display;l.name=V5Cli.Title(c.Spec,l);}
                var r=c.Report=LevelEvaluator.Evaluate(l,c.Intent,c.Spec.Target,c.Display);
                if(!r.Pass){Console.WriteLine("#"+c.Display+" fails the final evaluation: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));if(c.Display>3)return 1;}
                if(c.Display>3)l.designIntent=$"V5 {c.Spec.Target} {c.Intent} ({c.Spec.Tag}): "+V5Cli.Why(r);
                levels.Add(V5Cli.Entry(l,r,c.Spec,c.Origin,new List<string>(),a[9]));order.Add(l.id);entries.Add(JourneyPlanner.Entry(c));
                var h=r.Charge;
                Console.WriteLine($"#{c.Display} L{l.id} {r.Measured} {c.Intent} {l.rows}x{l.columns} k{JourneyPlanner.Kinds(l)} {string.Join("+",l.goals.Select(g=>g.item+g.count))} r{l.rivalEvents.Length}{(l.rivalEvents.Any(RuleEngine.IsTimed)?"t":"")} w{l.saleWaves?.Length??0} | D{F(r.Difficulty)} Q{F(r.Quality)} T{F(r.Tension)} Ex{F(c.Experience)} | B{P(r.BeginnerWin)} C{P(r.CasualWin)} S{P(r.ExperiencedWin)} | min {r.MinMoves} moves {F(h.ExpectedMoves)} {F(h.EstimatedSeconds,"0")}s dec {F(h.DecisionMoves)} post {F(h.PostSaleMoves)} turn {F(h.TurningPoints)} | dead {P(h.DeadlockRate)} near {P(h.NearLossExposure)}/{P(h.NearLossRecoverability)} cb {P(h.ComebackExposure)}/{P(h.ComebackWin)}");
            }
            var pr=ProgressionV5.Evaluate("journey",entries);
            Console.WriteLine("similarity to the level before: "+string.Join(" ",pick.Skip(1).Select((c,k)=>(c,k)).Where(x=>x.c.Display>done).Select(x=>"#"+x.c.Display+":"+F(JourneyPlanner.Similarity(pick[x.k],x.c),"0.00"))));
            Console.WriteLine($"classes {pr.Classes} score {F(pr.Score,"0.000")} similarity mean {F(pr.MeanSimilarity,"0.00")} max {F(pr.MaxSimilarity,"0.00")} max jump {F(pr.MaxJump)} hard: {string.Join("; ",pr.Hard)} | warnings: {string.Join("; ",pr.Warnings)}");
            var root=new TimedJson.Obj{{"schemaVersion",LevelPacks.TimeRivalSchema},{"catalogVersion",a[9]},{"progression",order.Cast<object>().ToList()},{"levels",levels}};
            File.WriteAllText(a[8],TimedJson.Stringify(root)+"\n");
            return pr.Hard.Count==0?0:1;
        }
    }
}
