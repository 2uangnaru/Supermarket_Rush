using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Tools
{
    // Generator V5 commands (see tools/timed-rival/README.md, docs/LEVEL_DESIGN_MINDSET_V5.md):
    //   v5eval <canonical.json> <id:Intent:Class:display,...>   three-axis report of authored levels
    //   v5replay <canonical.json> [ids]                          planned vs landed refill on the expected solution
    public static class V5Cli
    {
        internal static string P(double x)=>double.IsNaN(x)?"-":(x*100).ToString("0",CultureInfo.InvariantCulture)+"%";
        internal static string F(double x,string f="0.0")=>x.ToString(f,CultureInfo.InvariantCulture);

        public static int Run(string[] a)
        {
            // classifier=v5.0|v5.1 (default v5.1): V5.0 re-measures a V5.0 catalog with its own method.
            var cls=a.FirstOrDefault(x=>x.StartsWith("classifier="));
            if(cls!=null){V5Config.Classifier=cls.Substring(11);a=a.Where(x=>x!=cls).ToArray();}
            switch(a[0])
            {
                case "v5replay":return Replay(a);
                case "v5eval":return Eval(a);
                case "v5slot":return Slot(a);
                case "v5build":return Build(a);
                case "v5report":return Report(a);
                case "v5bench":return V5Bench.Run(a);
                case "v5audit":return V5Bench.Audit(a);
                case "v5rescue":return V5Bench.Rescue(a);
                case "v5calib":return V5Calib.Run(a);
                case "v5fill":return V5Fill.Run(a);
                case "v5charge":return V5Charge.Run(a);
                case "v5tune":return V5Tune.Run(a);
                case "v5items":return V5Items.Run(a);
                case "v5journey":return V5Journey.Run(a);
                case "v5patch":return V5Fill.Patch(a);
                case "v5reverify":return V5Fill.Reverify(a);
                default:return -1;
            }
        }

        // Expected-solution replay: planned items per wave vs items that really landed (Sale frame cells).
        static int Replay(string[] a)
        {
            var levels=TimedJson.LoadCanonical(a[1]);
            var ids=a.Length>2?a[2].Split(',').Select(int.Parse).ToList():levels.Where(RuleEngine.HasSale).Select(l=>l.id).ToList();
            int tp=0,tl=0;
            foreach(int id in ids)
            {
                var l=levels.First(x=>x.id==id);var s=RuleEngine.Start(l);int planned=0,landed=0;var per=new List<string>();
                int cursor=0;
                foreach(var m in l.expectedSolution)
                {
                    var t=RuleEngine.Play(l,s,m);
                    foreach(var f in t.Frames.Where(f=>f.Kind==FrameKind.Sale)){int p=l.saleWaves[cursor].drops.Sum(d=>d.items.Length);planned+=p;landed+=f.Cells.Length;per.Add(f.Cells.Length+"/"+p);cursor++;}
                    s=t.State;
                }
                int unfired=l.saleWaves.Skip(cursor).Count();
                Console.WriteLine($"L{id}: planned(fired) {planned}, landed {landed}, waves {string.Join(" ",per)}{(unfired>0?$", {unfired} wave(s) not reached":"")}, outcome {s.Outcome}");
                tp+=planned;tl+=landed;
            }
            Console.WriteLine($"TOTAL planned {tp}, landed {tl} ({P(tp==0?0:tl/(double)tp)})");
            return 0;
        }

        static int Eval(string[] a)
        {
            var levels=a[1].Split('+').SelectMany(TimedJson.LoadCanonical).ToArray();
            foreach(var spec in a[2].Split(','))
            {
                var p=spec.Split(':');var l=levels.First(x=>x.id==int.Parse(p[0]));
                var intent=(V5Intent)Enum.Parse(typeof(V5Intent),p[1]);var cls=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),p[2]);int display=int.Parse(p[3]);
                var sw=Stopwatch.StartNew();var r=LevelEvaluator.Evaluate(l,intent,cls,display);
                Console.Write(Summary(r));Console.WriteLine($"  ({sw.ElapsedMilliseconds} ms)");
            }
            return 0;
        }

        // Slot text: display:Class:Intent[:flag,flag...] flags: norival timed adaptive multi w1-2 discard motif=Gravity rows=6 cols=5 colors=4 moves=2-8 q=45
        static double D(string x)=>double.Parse(x,CultureInfo.InvariantCulture);
        internal static SlotSpec ParseSlot(string text)
        {
            var p=text.Split(':');
            var s=new SlotSpec{Display=int.Parse(p[0]),Target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),p[1]),Intent=(V5Intent)Enum.Parse(typeof(V5Intent),p[2]),Rows=0,Cols=0};
            foreach(var f in (p.Length>3?p[3]:"").Split(new[]{',',' '},StringSplitOptions.RemoveEmptyEntries))
            {
                var kv=f.Split('=');
                switch(kv[0])
                {
                    case "norival":s.Rival=false;break;
                    case "timed":s.Timed=true;break;
                    case "adaptive":s.Adaptive=true;break;
                    case "multi":s.MultiRival=true;break;
                    case "mixtimed":s.MixTimed=true;break;
                    case "cycles":s.Cycles=int.Parse(kv[1]);break;
                    case "fresh":s.FreshShare=double.Parse(kv[1],CultureInfo.InvariantCulture);break;
                    case "casual":s.CasualMin=double.Parse(kv[1],CultureInfo.InvariantCulture);break;
                    case "casualmax":s.CasualMax=double.Parse(kv[1],CultureInfo.InvariantCulture);break;
                    case "items":s.Items=kv[1];break;   // a product string in palette order, or auto (after=<catalog>)
                    case "layered":s.Layered=true;break;
                    case "goals":s.GoalKinds=int.Parse(kv[1]);break;
                    case "mv":{var m=kv[1].Split('-');s.MovesLo=D(m[0]);s.MovesHi=D(m[1]);break;}
                    case "dec":s.DecisionMin=D(kv[1]);break;
                    case "post":s.PostSaleMin=D(kv[1]);break;
                    case "dead":s.DeadMax=D(kv[1]);break;
                    case "idle":s.IdleMax=D(kv[1]);break;
                    case "discard":s.Overflow=SaleRule.Discard;break;
                    case "motif":s.Motif=(RescueIntent)Enum.Parse(typeof(RescueIntent),kv[1]);break;
                    case "rows":s.Rows=int.Parse(kv[1]);break;
                    case "cols":s.Cols=int.Parse(kv[1]);break;
                    case "colors":s.Colors=int.Parse(kv[1]);break;
                    case "q":s.QualityFloor=double.Parse(kv[1],CultureInfo.InvariantCulture);break;
                    case "moves":{var m=kv[1].Split('-');s.MinMoves=int.Parse(m[0]);s.MaxMoves=int.Parse(m[1]);break;}
                    default:
                        if(kv[0].StartsWith("w")){var m=kv[0].Substring(1).Split('-');s.MinWaves=int.Parse(m[0]);s.MaxWaves=int.Parse(m[m.Length-1]);break;}
                        throw new FormatException("slot flag "+f);
                }
            }
            if(s.Rows>0&&s.Cols==0)s.Cols=5;
            return s;
        }
        // Seed pool: canonical files and, for scale, fresh boards from Level Generator V2 ("gen:<RescueIntent>:<count>", turn-mode,
        // solver-verified, seed 1). Approved L1-3 stay unique; generated seeds get unique ids from 800 so each is used once.
        internal static List<Level> SeedPool(string files)
        {
            var list=files.Split('+').Where(f=>f.Length>0&&!f.StartsWith("gen:")).SelectMany(TimedJson.LoadCanonical).Where(l=>l.id>3).ToList();
            int next=800;
            foreach(var g in files.Split('+').Where(f=>f.StartsWith("gen:")))foreach(var l in SaleCli.Bases(g,1)){l.id=next++;list.Add(l);}
            return list;
        }
        internal static string Describe(Level l)=>"goals "+string.Join(",",l.goals.Select(g=>g.item+"x"+g.count))+" | rival "+
            string.Join(" ; ",(l.rivalEvents??Array.Empty<RivalEvent>()).Select(e=>$"T{e.triggerTurn}+{e.countdown} {RuleEngine.Timing(e)}{(RuleEngine.IsTimed(e)?" "+e.timerSeconds+"s":"")} {e.zoneMode??"fixed"} zone "+string.Join(" ",e.zone.Select(z=>z.row+","+z.column))))+
            " | waves "+SaleAnalysis.FormatWaves(l)+(l.saleOverflow==SaleRule.Discard?" (discard)":"");

        // v5slot <slot> <seed> <evaluations> <want> <seed files a+b+c>
        static int Slot(string[] a)
        {
            // after=<approved catalog[+...]>: history for items=auto; itemseed=<n>
            var after=a.FirstOrDefault(x=>x.StartsWith("after="));var itemSeed=a.FirstOrDefault(x=>x.StartsWith("itemseed="));a=a.Where(x=>x!=after&&x!=itemSeed).ToArray();
            var s=ParseSlot(a[1]);if(after!=null)s.ItemHistory=V5Items.History(after.Substring(6));if(itemSeed!=null)s.ItemSeed=ulong.Parse(itemSeed.Substring(9));
            var seeds=SeedPool(a[5]);var sw=Stopwatch.StartNew();
            var found=GeneratorV5.Search(s,seeds,ulong.Parse(a[2]),int.Parse(a[3]),int.Parse(a[4]),x=>Console.WriteLine(x));
            foreach(var c in found)
            {
                var r=LevelEvaluator.Evaluate(c.Level,s.Intent,s.Target,s.Display);
                Console.Write(Summary(r));
                foreach(var row in c.Level.board)Console.WriteLine("    "+row);
                Console.WriteLine("    "+Describe(c.Level));
                foreach(var w in c.Design)Console.WriteLine("    - "+w);
            }
            Console.WriteLine($"({sw.ElapsedMilliseconds} ms)");
            return found.Count>0?0:1;
        }

        public static string Arc(V5Intent i)
        {
            switch(i)
            {
                case V5Intent.Teaching:case V5Intent.IntroSale:case V5Intent.Novelty:return "Hiểu luật -> thử -> thành công";
                case V5Intent.Satisfaction:case V5Intent.Relief:case V5Intent.Release:case V5Intent.Reward:return "Hiểu board -> Match -> SALE -> Cascade -> Thỏa mãn";
                case V5Intent.Surprise:case V5Intent.Rescue:case V5Intent.GravityRescue:return "Bình thường -> Nguy cơ -> Cứu hàng -> Giải tỏa";
                case V5Intent.Tension:case V5Intent.CriticalRescue:return "Áp lực tăng -> Suýt thua -> Quyết định quan trọng -> Chiến thắng";
                case V5Intent.Comeback:return "Bất lợi -> Lo lắng -> SALE -> Phục hồi -> Chiến thắng";
                case V5Intent.Competition:case V5Intent.Territory:return "Cảnh báo -> Hàng mới -> Tranh giành -> Thành tựu";
                case V5Intent.Preparation:return "Chuẩn bị -> SALE -> Tận dụng -> Chuẩn bị -> SALE";
                case V5Intent.Clutch:return "Áp lực -> Đợt hàng cuối -> Cứu sát nút -> Chiến thắng";
                default:return "Cạnh tranh -> Bất lợi -> Cứu ván -> Cao trào -> Chiến thắng";
            }
        }

        // Plan TSV: display <TAB> class <TAB> intent[|fallback...] <TAB> flags (as v5slot) [<TAB> pin=<id>]
        // v5build <plan.tsv> <seed> <evaluations per slot> <alternatives> <out canonical> <seed files a+b> [catalogVersion] [firstId] [exclude=<catalog.json>...] [keep=<catalog.json> redo=<d,d>]
        static int Build(string[] a)
        {
            var seeds=SeedPool(a[6]);var pinSource=a[6].Split('+').Where(f=>!f.StartsWith("gen:")).SelectMany(TimedJson.LoadCanonical).ToList();
            ulong seed=ulong.Parse(a[2]);int evals=int.Parse(a[3]),alts=int.Parse(a[4]);string version=a.Length>7?a[7]:"v5.0";int firstId=a.Length>8?int.Parse(a[8]):500;
            var used=new HashSet<string>();var usedSeeds=new HashSet<string>();
            var levels=new List<object>();var order=new List<int>();var sw=Stopwatch.StartNew();int failed=0;
            string Key(Level l)=>string.Concat(l.board).Replace('.','_');
            string Mirror(Level l)=>string.Concat(l.board.Select(r=>new string(r.Reverse().ToArray()))).Replace('.','_');
            // exclude=<catalog.json>: boards (and mirrors) and seed levels of an earlier catalog are not reused (scale pack after production).
            foreach(var ex in a.Skip(9).Where(x=>x.StartsWith("exclude=")).Select(x=>x.Substring(8)))
            {
                foreach(var l in TimedJson.LoadCanonical(ex)){used.Add(Key(l));used.Add(Mirror(l));}
                foreach(var x in TimedJson.L(TimedJson.G(TimedJson.Parse(File.ReadAllText(ex)),"levels"))){var m=TimedJson.G(x,"v5");if(m!=null&&TimedJson.G(m,"seed") is string sd)usedSeeds.Add(sd);}
            }
            // keep=<catalog.json> redo=<d,d>: entries of an existing V5 catalog are copied verbatim (by display) except the redo
            // displays, which are searched again; kept boards and seeds are excluded from the new search.
            var keepMap=new Dictionary<int,(object entry,int id)>();var redo=new HashSet<int>();
            foreach(var r in a.Skip(9).Where(x=>x.StartsWith("redo=")))foreach(var d in r.Substring(5).Split(','))redo.Add(int.Parse(d));
            foreach(var kp in a.Skip(9).Where(x=>x.StartsWith("keep=")).Select(x=>x.Substring(5)))
            {
                var kl=TimedJson.LoadCanonical(kp);
                foreach(var x in TimedJson.L(TimedJson.G(TimedJson.Parse(File.ReadAllText(kp)),"levels")))
                {
                    var m=TimedJson.G(x,"v5");int d=TimedJson.I(TimedJson.G(m,"display"));if(redo.Contains(d))continue;
                    var l=kl.First(y=>y.id==TimedJson.I(TimedJson.G(x,"id")));keepMap[d]=(x,l.id);used.Add(Key(l));used.Add(Mirror(l));
                    if(TimedJson.G(m,"seed") is string sd&&sd.StartsWith("seed"))usedSeeds.Add(sd);
                }
            }
            foreach(var line in File.ReadAllLines(a[1]).Where(x=>x.Trim().Length>0&&!x.StartsWith("#")))
            {
                var c=line.Split('\t');
                var pin=c.Length>4&&c[4].StartsWith("pin=")?int.Parse(c[4].Substring(4)):(int?)null;
                var intents=c[2].Split('|');
                if(keepMap.TryGetValue(int.Parse(c[0]),out var kept)){levels.Add(kept.entry);order.Add(kept.id);Console.WriteLine($"#{c[0]} kept L{kept.id}");continue;}
                if(pin!=null)
                {
                    var l=TimedRivalDesigner.Clone(pinSource.First(x=>x.id==pin.Value));
                    var s0=ParseSlot(c[0]+":"+c[1]+":"+intents[0]+":"+c[3]);
                    var r0=LevelEvaluator.Evaluate(l,s0.Intent,s0.Target,s0.Display);
                    used.Add(Key(l));used.Add(Mirror(l));
                    levels.Add(Entry(l,r0,s0,"pinned approved level L"+pin,new List<string>{"Giữ nguyên level đã duyệt L"+pin+"."},version));order.Add(l.id);
                    Console.WriteLine($"#{s0.Display} pinned L{pin}: measured {r0.Measured} D{F(r0.Difficulty)} Q{F(r0.Quality)} T{F(r0.Tension)}");
                    if(!r0.Pass)Console.WriteLine("  pinned level fails: "+string.Join("; ",r0.HardFails.Concat(r0.IntentFails)));
                    continue;
                }
                V5Candidate best=null;SlotSpec bestSlot=null;
                foreach(var intent in intents)
                {
                    var s=ParseSlot(c[0]+":"+c[1]+":"+intent+":"+c[3]);
                    var found=GeneratorV5.Search(s,seeds.Where(x=>!usedSeeds.Contains("seed L"+x.id)).ToList(),seed,evals,alts,x=>Console.WriteLine(x),
                        l=>!used.Contains(Key(l))&&!used.Contains(Mirror(l)));
                    var pick=found.OrderByDescending(x=>x.Report.Quality-Math.Abs(x.Report.Difficulty-SlotSpec.Centre(s.Target))*.5).FirstOrDefault();
                    if(pick!=null){best=pick;bestSlot=s;break;}
                }
                if(best==null){Console.WriteLine($"#{c[0]} {c[1]} {c[2]}: NO CANDIDATE");failed++;continue;}
                var lv=best.Level;lv.id=firstId+bestSlot.Display;
                lv.name=Title(bestSlot,lv);
                var sol=Solver.Solve(lv,null,500000);
                if(sol.MinMoves==null){Console.WriteLine($"#{c[0]} solver {sol.Status}");failed++;continue;}
                lv.expectedSolution=sol.Solution.ToArray();
                lv.verification=new Verification{states=sol.States,winningTerminalStates=sol.WinningTerminalStates,minMoves=sol.MinMoves.Value,validFirstMoves=sol.ValidFirstMoves,winningStealCounts=sol.WinningStealCounts.ToArray()};
                var rep=LevelEvaluator.Evaluate(lv,bestSlot.Intent,bestSlot.Target,bestSlot.Display);
                if(!rep.Pass){Console.WriteLine($"#{c[0]} re-evaluation failed: "+string.Join("; ",rep.HardFails.Concat(rep.IntentFails)));failed++;continue;}
                lv.designIntent=$"V5 {bestSlot.Target} {bestSlot.Intent}: "+Why(rep);
                used.Add(Key(lv));used.Add(Mirror(lv));if(best.SeedName.StartsWith("seed"))usedSeeds.Add(best.SeedName);
                levels.Add(Entry(lv,rep,bestSlot,best.SeedName,best.Design,version));order.Add(lv.id);
                Console.WriteLine($"#{bestSlot.Display} L{lv.id} {bestSlot.Target} {bestSlot.Intent}: D{F(rep.Difficulty)} Q{F(rep.Quality)} T{F(rep.Tension)} from {best.SeedName} ({sw.ElapsedMilliseconds/1000}s)");
            }
            var root=new TimedJson.Obj{{"schemaVersion",LevelPacks.TimeRivalSchema},{"catalogVersion",version},{"progression",order.Cast<object>().ToList()},{"levels",levels}};
            File.WriteAllText(a[5],TimedJson.Stringify(root)+"\n");
            Console.WriteLine($"{order.Count} level(s), {failed} slot(s) without candidate -> {a[5]} ({sw.ElapsedMilliseconds/1000}s)");
            return failed==0?0:1;
        }
        internal static string Title(SlotSpec s,Level l)
        {
            string[] names={"Easy Basket","Fresh Aisle","Quick Restock","Market Morning","Fruit Stand","Deli Counter","Corner Shop","Bakery Run","Dairy Dash","Snack Shelf"};
            int k=(int)((uint)l.board.Sum(r=>r.Sum(ch=>(int)ch))%names.Length);   // runtime-independent (no string hash)
            return "#"+s.Display+" "+s.Intent+" — "+names[k];
        }
        internal static string Why(V5Report r)
        {
            var p=new List<string>();
            p.Add($"casual {P(r.CasualWin)} / skilled {P(r.ExperiencedWin)} win (bot proxy)");
            if(r.ThreatExposure>0)p.Add($"threat {P(r.ThreatExposure)}, rescue {P(r.RescueOpportunityRate)} ({P(r.GravityRescueShare)} gravity)");
            if(r.NearLossExposure>0)p.Add($"near-loss {P(r.NearLossExposure)} recoverable {P(r.NearLossRecoverability)}");
            if(r.ComebackExposure>0)p.Add($"comeback {P(r.ComebackExposure)} -> win {P(r.ComebackWin)}");
            if(r.HasSale)p.Add($"SALE {r.Waves.Length} wave(s), landed {string.Join("/",r.Waves.Select(w=>F(w.LandedMean)+" of "+w.Planned))}, every win restocked");
            return string.Join("; ",p);
        }
        internal static TimedJson.Obj Entry(Level l,V5Report r,SlotSpec s,string seed,List<string> design,string version)
        {
            var o=TimedJson.Canonical(l,"Generator V5 from "+seed+". "+string.Join(" ",design.Take(6)));
            o.Add("v5",new TimedJson.Obj{{"catalogVersion",version},{"display",s.Display},{"target",s.Target.ToString()},{"measured",r.Measured.ToString()},
                {"difficulty",Math.Round(r.Difficulty,1)},{"confidence",r.Confidence},{"quality",Math.Round(r.Quality,1)},{"tension",Math.Round(r.Tension,1)},
                {"intent",s.Intent.ToString()},{"arc",Arc(s.Intent)},{"seed",seed},
                {"landed",r.Waves.Select(w=>(object)Math.Round(w.LandedMean,2)).ToList()}});
            return o;
        }

        // Entries of a V5 catalog, re-evaluated from scratch (the stored v5 block only says what was planned).
        internal static List<ProgressionEntry> Entries(string path)
        {
            var root=TimedJson.Parse(File.ReadAllText(path));var levels=TimedJson.LoadCanonical(path);var list=new List<ProgressionEntry>();
            var order=TimedJson.L(TimedJson.G(root,"progression")).Select(TimedJson.I).ToList();
            foreach(var x in TimedJson.L(TimedJson.G(root,"levels")))
            {
                var meta=TimedJson.G(x,"v5");var l=levels.First(y=>y.id==TimedJson.I(TimedJson.G(x,"id")));
                var e=new ProgressionEntry{Level=l,Display=TimedJson.I(TimedJson.G(meta,"display")),Intent=(V5Intent)Enum.Parse(typeof(V5Intent),(string)TimedJson.G(meta,"intent")),
                    Target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),(string)TimedJson.G(meta,"target"))};
                e.Report=LevelEvaluator.Evaluate(l,e.Intent,e.Target,e.Display);e.Mechanics=ProgressionV5.Mechanics(l);
                list.Add(e);
            }
            return list.OrderBy(e=>order.IndexOf(e.Level.id)).ToList();
        }

        // v5report <out.md> <name=catalog.json> [name=catalog.json ...]: level quality, FLASH SALE and progression reports,
        // then the comparison of every catalog given. Exit 1 when the first catalog breaks a hard rule.
        static int Report(string[] a)
        {
            var md=new StringBuilder();var all=new List<(string name,List<ProgressionEntry> seq,ProgressionV5Report rep)>();
            foreach(var arg in a.Skip(2))
            {
                var kv=arg.Split(new[]{'='},2);var seq=Entries(kv[1]);all.Add((kv[0],seq,ProgressionV5.Evaluate(kv[0],seq)));
            }
            var (name,first,prog)=all[0];
            md.AppendLine("# Generator V5 — báo cáo catalog `"+name+"`\n");
            md.AppendLine("Mọi con số là proxy từ state graph chính xác và mô hình bot (Beginner/Casual/Skilled), **không phải** tỷ lệ thắng của người chơi thật. Cần human playtest để hiệu chỉnh.\n");
            md.AppendLine("## Level Quality Report\n");
            md.AppendLine("| # | ID | Target | Measured (score, conf.) | Quality | Tension | Intent | Board | Goals | Waves | Rival | Casual/Skilled win | Near-loss | Rescue | Comeback | Clutch | Forgiveness | Trap | Gate |");
            md.AppendLine("|---:|---:|---|---|---:|---:|---|---|---|---:|---|---|---:|---:|---:|---:|---:|---:|---|");
            foreach(var e in first)
            {
                var r=e.Report;var l=e.Level;
                string rival=string.Join("; ",l.rivalEvents.Select(x=>RuleEngine.Timing(x)+"/"+(x.zoneMode??"fixed")+" T"+x.triggerTurn+"+"+x.countdown));
                md.AppendLine($"| {e.Display} | {l.id} | {e.Target} | {r.Measured} ({F(r.Difficulty)}, {r.Confidence}) | {F(r.Quality)} | {F(r.Tension)} | {e.Intent} | {l.rows}x{l.columns} | {string.Join(",",l.goals.Select(g=>g.item+"×"+g.count))} | {(RuleEngine.HasSale(l)?l.saleWaves.Length:0)} | {(rival==""?"—":rival)} | {P(r.CasualWin)} / {P(r.ExperiencedWin)} | {P(r.NearLossExposure)} | {P(r.RescueOpportunityRate)} | {P(r.ComebackExposure)}→{P(r.ComebackWin)} | {P(r.ClutchOpportunity)} | {P(r.Forgiveness)} | {P(r.HiddenTrapRate)} | {(r.Pass?"PASS":"FAIL: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)))} |");
            }
            md.AppendLine("\n### Lý do, vị trí, khác biệt, rủi ro\n");
            for(int i=0;i<first.Count;i++)
            {
                var e=first[i];var r=e.Report;var prev=i>0?first[i-1]:null;
                md.AppendLine($"- **{(e.Level.name.StartsWith("#")?"":"#"+e.Display+" ")}L{e.Level.id} {e.Level.name}** — {Arc(e.Intent)}. {Why(r)}.");
                md.AppendLine($"  - Vị trí: {e.Target} ở #{e.Display}"+(prev==null?".":$", sau {prev.Report.Measured} {prev.Intent} (D {F(prev.Report.Difficulty)} → {F(r.Difficulty)}); similarity với level trước {F(ProgressionV5.Similarity(prev,e),"0.00")}."));
                var risk=new List<string>();
                if(r.Confidence!="High")risk.Add("độ khó gần ngưỡng lớp ("+r.Confidence+")");
                if(r.NearLossExposure>=.5)risk.Add("near-loss cao, cần xem người chơi có mệt không");
                if(r.HiddenTrapRate>0)risk.Add("trap proxy "+P(r.HiddenTrapRate));
                if((e.Level.rivalEvents??Array.Empty<RivalEvent>()).Any(RuleEngine.IsTimed))risk.Add("timer: chỉ worst-case expiry được kiểm chứng exhaustive");
                if(r.HasSale&&r.Waves.Any(w=>w.Efficiency<.8))risk.Add("có wave nhập dưới 80% lượng dự kiến (carry/discard)");
                md.AppendLine("  - Rủi ro cần human playtest: "+(risk.Count==0?"tỷ lệ thắng thật so với proxy.":string.Join("; ",risk)+"."));
            }
            md.AppendLine("\n## FLASH SALE Report\n");
            md.AppendLine("| # | ID | Wave | Turn | Drops | Planned | Reach | Landed mean [min..max] | Space | Carry | Discard | Empty (Casual / graph) | Efficiency | Goal items | Cascade | Into zone | Post-sale win | All wins restocked | Gate |");
            md.AppendLine("|---:|---:|---:|---:|---|---:|---:|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---|---|");
            foreach(var e in first.Where(x=>x.Report.HasSale))
                foreach(var w in e.Report.Waves)
                    md.AppendLine($"| {e.Display} | {e.Level.id} | {w.Wave} | {w.Turn} | {w.Drops} | {w.Planned} | {P(w.Reach)} | {F(w.LandedMean,"0.00")} [{F(w.LandedMin,"0")}..{F(w.LandedMax,"0")}] | {F(w.ExpectedSpaceMean)} | {F(w.CarryMean,"0.00")} | {F(w.DiscardMean,"0.00")} | {P(w.EmptyRate)} / {P(w.GraphEmptyShare)} | {P(w.Efficiency)} | {F(w.GoalRelevantMean,"0.00")} | {P(w.CascadeRate)} | {P(w.IntoZoneRate)} | {P(e.Report.PostSaleSolvability)} | {(e.Report.AllWinsRefilled&&!e.Report.EmptyWaveOnWinPath?"yes":"NO")} | {(e.Report.Pass?"PASS":"FAIL")} |");
            md.AppendLine("\nĐịnh nghĩa: *Planned* = số món cấu hình; *Landed* = số ô thực nhận hàng trong frame Sale (không dùng NextSaleWave); *Space* = ô trống ở cột nhận ngay trước wave; *Empty (graph)* = tỷ lệ mọi lần wave kích hoạt trong toàn state graph mà nhập 0 món (gồm cả đường thua); *All wins restocked* = kiểm chứng exhaustive bằng cờ lịch sử refill trên từng trạng thái thắng.\n");
            md.AppendLine("## Progression Report\n");
            foreach(var (n,seq,p) in all)
            {
                md.AppendLine($"### {n}\n");
                md.AppendLine($"- Lớp đo được theo thứ tự: `{p.Classes}` (E/N/H/S); mix {string.Join(", ",p.Mix.Select(k=>k.Key+" "+k.Value))}.");
                md.AppendLine($"- Đường độ khó: {string.Join(" → ",p.Curve.Select(x=>F(x,"0")))}.");
                md.AppendLine($"- Giới thiệu mechanic: {string.Join(", ",p.Introductions.Select(x=>"#"+x.display+" "+x.mechanic))}; learning load tối đa {p.MaxLearningLoad}.");
                md.AppendLine($"- Tension & Release {P(p.TensionRelease)}; chuỗi Easy dài nhất {p.MaxEasyRun}; chuỗi near-loss dài nhất {p.MaxNearLossRun}; bước nhảy độ khó lớn nhất +{F(p.MaxJump,"0")} ({p.Spikes} cảnh báo).");
                md.AppendLine($"- Near-loss {P(p.NearLossShare)} số level; comeback {P(p.ComebackShare)}; rescue {P(p.RescueShare)}; satisfaction TB {F(p.SatisfactionMean,"0.00")}; SALE diversity (cửa sổ 5) {P(p.SaleDiversity)}; similarity kề nhau TB {F(p.MeanSimilarity,"0.00")} / max {F(p.MaxSimilarity,"0.00")}.");
                md.AppendLine($"- Quality TB {F(p.QualityMean)} (min {F(p.MinQuality)}); điểm progression (mềm) {F(p.Score,"0.000")}.");
                md.AppendLine("- Vi phạm cứng: "+(p.Hard.Count==0?"không có.":string.Join("; ",p.Hard)));
                md.AppendLine("- Cảnh báo: "+(p.Warnings.Count==0?"không có.":string.Join("; ",p.Warnings))+"\n");
            }
            if(all.Count>1)
            {
                md.AppendLine("### So sánh\n");
                md.AppendLine("| Phương án | Số level | Lớp | Vi phạm cứng | Quality TB | Tension&Release | SALE diversity | Similarity TB | Near-loss | Comeback | Spikes | Điểm |");
                md.AppendLine("|---|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
                foreach(var (n,seq,p) in all)md.AppendLine($"| {n} | {seq.Count} | `{p.Classes}` | {p.Hard.Count} | {F(p.QualityMean)} | {P(p.TensionRelease)} | {P(p.SaleDiversity)} | {F(p.MeanSimilarity,"0.00")} | {P(p.NearLossShare)} | {P(p.ComebackShare)} | {p.Spikes} | {F(p.Score,"0.000")} |");
                int full=all.Max(x=>x.seq.Count);
                foreach(var x in all.Where(x=>x.seq.Count<full))md.AppendLine($"- {x.name}: thiếu {full-x.seq.Count} slot (không tìm được ứng viên qua mọi gate trong ngân sách), không đủ điều kiện làm catalog production.");
                var bestP=all.Where(x=>x.rep.Hard.Count==0&&x.seq.Count==full).OrderByDescending(x=>x.rep.Score).FirstOrDefault();
                md.AppendLine("\nĐề xuất theo dữ liệu hiện có: "+(bestP.name==null?"không phương án đủ slot nào qua toàn bộ gate cứng.":"**"+bestP.name+"** (đủ slot, qua mọi gate cứng, điểm mềm cao nhất). Các phương án còn lại giữ làm đối chứng cho human playtest; không suy ra retention từ bot."));
            }
            File.WriteAllText(a[1],md.ToString());
            Console.WriteLine($"{name}: {prog.Hard.Count} hard violation(s), score {F(prog.Score,"0.000")} -> {a[1]}");
            foreach(var h in prog.Hard)Console.WriteLine("  HARD "+h);
            return prog.Hard.Count==0&&first.All(e=>e.Report.Pass||e.Display<=3)?0:1;
        }

        internal static string Summary(V5Report r)
        {
            var sb=new StringBuilder();
            sb.AppendLine($"#{r.DisplayLevel} L{r.LevelId} {r.Name} | {r.Intent} target {r.Target} -> measured {r.Measured} D{F(r.Difficulty)} ({r.Confidence}) Q{F(r.Quality)} T{F(r.Tension)} | {r.Solver} min {r.MinMoves} states {r.States}");
            if(r.DifficultyParts!=null)sb.AppendLine("  difficulty parts practical/forgive/critical/depth/rival/stock/mech: "+string.Join(" ",r.DifficultyParts.Select(x=>F(x,"0.00"))));
            sb.AppendLine($"  win beginner {P(r.BeginnerWin)} casual {P(r.CasualWin)} skilled {P(r.ExperiencedWin)} greedy {P(r.GreedyWin)} random {P(r.RandomWin)}; openings {P(r.WinningFirstMoveRatio)}; forgiveness {P(r.Forgiveness)}; critical {P(r.CriticalDecisionRate)}; turns {F(r.ExpectedTurns)}");
            sb.AppendLine($"  threat {P(r.ThreatExposure)} near-loss {P(r.NearLossExposure)} (recover {P(r.NearLossRecoverability)}) rescue opp {P(r.RescueOpportunityRate)} succ {P(r.RescueSuccessRate)} read {P(r.RescueReadability)} [D{P(r.DirectRescueShare)} G{P(r.GravityRescueShare)} C{P(r.CascadeRescueShare)}] comeback {P(r.ComebackExposure)}->{P(r.ComebackWin)} clutch {P(r.ClutchOpportunity)} trap {P(r.HiddenTrapRate)} cascade {P(r.CascadeMoveShare)} margin {F(r.StockMargin,"0.00")}");
            sb.AppendLine($"  v5.1: stakes {P(r.RescueStakes)} critical {P(r.CriticalRescueShare)} saved-by gravity {P(r.SavedByGravityShare)} cascade {P(r.SavedByCascadeShare)} | miss {P(r.MissExposure)} relocate {P(r.RelocationExposure)} (threat {P(r.RelocationThreatRate)}) miss->relocate {P(r.RelocationAfterMiss)} | sale comeback {P(r.SaleComebackExposure)}->{P(r.SaleComebackWin)} beginner comeback {P(r.ComebackReadableWin)} | contested restock {P(r.ContestedRestockRate)} | empty wave {P(r.EmptyWaveExposure)} of-losses {P(r.EmptyWaveLossShare)} from-winnable {P(r.EmptyWaveFromWinnable)} | strategies {r.StrategyClusters}");
            if(r.HasSale)
            {
                sb.AppendLine($"  SALE reach {P(r.SaleReach)} allWinsRefilled {r.AllWinsRefilled} ({r.WinsWithoutRefill}/{r.WinStates} win states without) emptyOnWin {r.EmptyWaveOnWinPath} ({r.WinsAfterEmptyWave}) eff {P(r.RefillEfficiency)} goalRel {P(r.EffectiveSupply)} postSale {P(r.PostSaleSolvability)} preDeadlock {P(r.PreSaleDeadlockRate)} meaningful {r.MeaningfulWaves}/{r.Waves.Length}");
                foreach(var w in r.Waves)sb.AppendLine($"    W{w.Wave} T{w.Turn} {w.Drops} planned {w.Planned} reach {P(w.Reach)} landed {F(w.LandedMean,"0.00")} [{F(w.LandedMin,"0")}..{F(w.LandedMax,"0")}] empty {P(w.EmptyRate)} (graph {P(w.GraphEmptyShare)}) carry {F(w.CarryMean,"0.00")} discard {F(w.DiscardMean,"0.00")} goal {F(w.GoalRelevantMean,"0.00")} cascade {P(w.CascadeRate)} zone {P(w.IntoZoneRate)} space {F(w.ExpectedSpaceMean,"0.0")} eff {P(w.Efficiency)}");
            }
            sb.AppendLine("  quality: "+string.Join(" ",r.QualityParts.Select(k=>k.Key+" "+F(k.Value,"0.00"))));
            sb.AppendLine("  "+(r.Pass?"PASS":"FAIL: "+string.Join("; ",r.HardFails.Concat(r.IntentFails))));
            return sb.ToString();
        }
    }
}
