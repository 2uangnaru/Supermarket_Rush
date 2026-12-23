using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Tools
{
    // v5items compare <catalog>[+<catalog>...] [samples=6000] [seed=1] [out=<file.md>]
    // v5items apply   <catalog>[+<catalog>...] production-v5|v5.2-line|<philosophy> [samples=6000] [seed=1]
    // v5items auto    <approved>[+...] <new catalog> <out.json> [seed=1]   products for the levels after an approved line
    // v5items audit   <catalog>[+<catalog>...] [from=<display>]             the Item Director's laws and figures
    // v5items scale   <approved>[+...] <last display> [seed=1] [puzzles=<catalog>[+...]]   a line of any length, laws and time
    // Item Director (ĐỀ XUẤT 23/12/2026, docs/ITEM_DIRECTOR.md): no schedule by hand, approved levels are never written.
    // Fresh Market item schedule (ĐỀ XUẤT 22/12/2026). One progression line = the catalogs joined in display order
    // (Production V5.0 alone; Balanced V5.2 + Scale 21-50). compare: audit table, then the three philosophies
    // (conservative, balanced, active, each the best of a seeded search), the brief's hypothesis and the baseline,
    // scored on the same criteria (ItemPlanner.Measure). apply: rename the items of each level to its planned pool in
    // the canonical JSON (board, goal, Rival target/activator, FLASH SALE stock) and note it. Rules are blind to item
    // identity, so solver and strategy figures do not change (ItemChecks); run the regression suites after apply.
    public static class V5Items
    {
        public static int Run(string[] a)
        {
            string Arg(string k,string d){var x=a.FirstOrDefault(s=>s.StartsWith(k+"="));return x==null?d:x.Substring(k.Length+1);}
            switch(a[1]){case "auto":return Auto(a,ulong.Parse(Arg("seed","1")));case "audit":return Audit(a[2],int.Parse(Arg("from","1")));
                case "scale":return Scale(a[2],int.Parse(a[3]),ulong.Parse(Arg("seed","1")),Arg("puzzles",a[2]));}
            var files=a[2].Split('+');int samples=int.Parse(Arg("samples","6000")),seed=int.Parse(Arg("seed","1"));
            var roots=files.Select(f=>TimedJson.Parse(File.ReadAllText(f))).ToList();
            var beats=ItemPlanner.Beats(Load(files,roots));
            // Plans start from the generator palette (git show <commit before Fresh Market>:levels/<catalog>.json).
            if(beats.Any(b=>b.Items.Any(c=>ItemCatalog.Fresh.IndexOf(c)>=0))){Console.WriteLine("refused: the catalog already shows Fresh Market items (plan from the generator palette)");return 2;}
            if(a[1]=="compare")
            {
                var sb=new StringBuilder();
                Audit(beats,sb);
                var reports=new List<ScheduleReport>{ItemPlanner.Plan(beats,new ItemSchedule{Name="baseline",Philosophy="baseline"}),
                    ItemPlanner.Plan(beats,ItemPlanner.Hypothesis(beats))};
                foreach(var p in new[]{"conservative","balanced","active"})reports.Add(ItemPlanner.Best(beats,p,samples,seed));
                Compare(reports,sb);
                var best=reports.Skip(1).OrderBy(r=>r.Score).First();
                sb.AppendLine("\nBest: "+best.Schedule.Philosophy+" — "+best.Schedule);
                // Sensitivity: each weight halved and doubled, the same candidate schedules rescored.
                var names=new[]{"vi phạm","cạnh mechanic mới","ra mắt ở Normal","món gặp < 3 lần","nợ độ mới","level lặp","pool đổi quá nhiều","sau đỉnh khó","món mới giống món cũ","món mới trong vùng đỏ"};
                var w0=(double[])ItemPlanner.Weights.Clone();int same=0,total=0;var flips=new List<string>();
                for(int i=1;i<w0.Length;i++)foreach(var f in new[]{.5,2.0})
                {
                    ItemPlanner.Weights=(double[])w0.Clone();ItemPlanner.Weights[i]*=f;
                    var win=reports.OrderBy(ItemPlanner.Rescore).First();total++;
                    if(win==best)same++;else flips.Add(names[i]+" x"+f+" -> "+win.Schedule.Philosophy);
                }
                ItemPlanner.Weights=w0;
                sb.AppendLine("Độ nhạy trọng số: "+same+"/"+total+" biến thể giữ nguyên lựa chọn"+(flips.Count>0?" (đổi: "+string.Join("; ",flips)+")":"")+".");
                foreach(var r in reports.Skip(1))Detail(beats,r,sb);
                var text=sb.ToString();Console.Write(text);
                var outPath=Arg("out",null);if(outPath!=null)File.WriteAllText(outPath,text);
                return 0;
            }
            if(a[1]=="apply")
            {
                var philosophy=a[3];
                var r=philosophy=="production-v5"?ItemPlanner.Plan(beats,ItemPlanner.ProductionV5):philosophy=="v5.2-line"?ItemPlanner.Plan(beats,ItemPlanner.LineV52):
                    philosophy=="hypothesis"?ItemPlanner.Plan(beats,ItemPlanner.Hypothesis(beats)):ItemPlanner.Best(beats,philosophy,samples,seed);
                if(r.Violations.Count>0){Console.WriteLine("refused: "+string.Join("; ",r.Violations));return 2;}
                var byId=r.Plans.ToDictionary(p=>p.Id);int changed=0;
                for(int f=0;f<files.Length;f++)
                {
                    foreach(var x in TimedJson.L(TimedJson.G(roots[f],"levels")))
                    {
                        int id=TimedJson.I(TimedJson.G(x,"id"));if(!byId.TryGetValue(id,out var p)||p.MapText.Length==0)continue;
                        Rename(x,p.Map);changed++;
                        string note="Fresh Market (22/12/2026): items "+p.MapText+(p.Introduced!='\0'?", first "+ItemCatalog.Get(p.Introduced).Name:"")+".";
                        Set(x,"notes",TimedJson.G(x,"notes") is string n&&n.Length>0?n+" "+note:note);
                    }
                    File.WriteAllText(files[f],TimedJson.Stringify(roots[f])+"\n");
                }
                Console.WriteLine(philosophy+": "+r.Schedule+" | "+changed+" level(s) renamed, score "+r.Score.ToString("F1",CultureInfo.InvariantCulture));
                return 0;
            }
            Console.Error.WriteLine("usage: v5items compare|apply <catalog>[+<catalog>] [philosophy]");return 1;
        }

        static string N(double v,string f="0.00")=>v.ToString(f,CultureInfo.InvariantCulture);
        internal static void Print(ItemLineStats s)
        {
            Console.WriteLine($"  {s.Levels} levels, {s.Shown} products shown, {s.Pools} different sets ({s.SamePoolWithin10} back within ten levels), longest absence {s.LongestAbsence} ({s.LongestItem}, limit {s.MaxAbsence}), overlap with the level before {N(s.MeanOverlap)}, worst pair {N(s.WorstPair)}{(s.Balance>0?", least shown / most shown "+N(s.Balance):"")}");
            Console.WriteLine("  levels per product "+string.Join(" ",s.Exposures.Select(x=>x.Key+":"+x.Value))+" | on the list "+string.Join(" ",s.Lists.Select(x=>x.Key+":"+x.Value)));
        }

        // Rename a batch of finished levels, then prove that only names changed: rules, mapping, solver and the V5 evaluation.
        static int Auto(string[] a,ulong seed)
        {
            var history=History(a[2]);var root=TimedJson.Parse(File.ReadAllText(a[3]));var src=Load(new[]{a[3]},new List<object>{root}).OrderBy(x=>x.Item2).ToList();
            var done=ItemDirector.Apply(history,src.Select(x=>(x.Item1,x.Item2,x.Item3)).ToList(),new ItemPolicy{Seed=seed},out var d);
            var issues=new List<string>();string cls=V5Config.Classifier;V5Config.Classifier="v5.2";
            var checks=new string[done.Count];
            System.Threading.Tasks.Parallel.For(0,done.Count,new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=6},i=>
            {
                var (l,display,c,intent)=src[i];var y=done[i];var s0=Solver.Solve(l);var s1=Solver.Solve(y);
                if(s0.Status!=s1.Status||s0.States!=s1.States||s0.MinMoves!=s1.MinMoves||s0.WinningTerminalStates!=s1.WinningTerminalStates){checks[i]="#"+display+" solver result changed";return;}
                if(s1.MinMoves==null){checks[i]="#"+display+" has no winning path";return;}
                if(intent=="")return;var it=(V5Intent)Enum.Parse(typeof(V5Intent),intent);
                var r0=LevelEvaluator.Evaluate(l,it,c,display,120000,false);var r1=LevelEvaluator.Evaluate(y,it,c,display,120000,false);
                if(!r1.Pass||r1.Measured!=c||Math.Abs(r0.Difficulty-r1.Difficulty)>1e-6||Math.Abs(r0.CasualWin-r1.CasualWin)>1e-9)
                    checks[i]="#"+display+" measured "+r1.Measured+" D"+N(r1.Difficulty)+" (was "+c+" D"+N(r0.Difficulty)+") "+string.Join("; ",r1.HardFails.Concat(r1.IntentFails));
            });
            V5Config.Classifier=cls;issues.AddRange(checks.Where(x=>x!=null));
            var line=history.Concat(src.Select((x,i)=>ItemLevel.From(done[i],x.Item2,x.Item3))).ToList();
            issues.AddRange(ItemDirector.Audit(line,src[0].Item2,out var stats));
            foreach(var p in d.Picks)Console.WriteLine($"#{p.Display} {src.First(x=>x.Item2==p.Display).Item3} {p.Pool} {(p.Introduced!='\0'?"new "+p.Introduced:"")} | {p.Why}");
            Print(stats);if(d.Waiting!="")Console.WriteLine("  still waiting: "+d.Waiting);
            if(issues.Count>0){Console.WriteLine("refused, nothing written: "+string.Join("; ",issues));return 2;}
            foreach(var x in TimedJson.L(TimedJson.G(root,"levels")))
            {
                int id=TimedJson.I(TimedJson.G(x,"id"));var p=d.At(src.First(q=>q.Item1.id==id).Item2);Rename(x,p.Map);
                string note="Item Director seed "+seed+": "+p.Pool+(p.Introduced!='\0'?", first "+ItemCatalog.Get(p.Introduced).Name:"")+".";
                Set(x,"notes",TimedJson.G(x,"notes") is string n&&n.Length>0?n+" "+note:note);
            }
            File.WriteAllText(a[4],TimedJson.Stringify(root)+"\n");Console.WriteLine("written "+a[4]+": rules, mapping, solver and evaluation unchanged on "+done.Count+" levels");return 0;
        }

        static int Audit(string files,int from)
        {
            var v=ItemDirector.Audit(History(files),from,out var s);Print(s);
            foreach(var f in files.Split('+'))foreach(var l in TimedJson.LoadCanonical(f))v.AddRange(ItemDirector.MappingIssues(l));
            Console.WriteLine(v.Count==0?"  no violation":"  "+v.Count+" violation(s): "+string.Join("; ",v));return v.Count==0?0:1;
        }

        static int Scale(string approved,int last,ulong seed,string puzzles)
        {
            var history=History(approved);int from=history.Max(x=>x.Display)+1;var f=puzzles.Split('+');
            var pool=Load(f,f.Select(x=>TimedJson.Parse(File.ReadAllText(x))).ToList()).Where(x=>RuleEngine.HasSale(x.Item1)).Select(x=>(x.Item1,x.Item3)).ToList();
            var sw=System.Diagnostics.Stopwatch.StartNew();var line=ItemDirector.ScaleLine(from,last,seed,pool);long plan=sw.ElapsedMilliseconds;sw.Restart();
            var done=ItemDirector.Apply(history,line,new ItemPolicy{Seed=seed},out var d);long pick=sw.ElapsedMilliseconds;
            var v=ItemDirector.Audit(history.Concat(done.Select((y,i)=>ItemLevel.From(y,line[i].display,line[i].cls))).ToList(),from,out var s);
            Console.WriteLine($"#{from}-#{last} seed {seed}: plan {plan} ms, products {pick} ms, {pool.Count} source puzzles");Print(s);
            Console.WriteLine("  new products "+string.Join(" ",d.Intro.Select(x=>x.Key+"#"+x.Value))+(d.Waiting==""?"":" | waiting "+d.Waiting)+" | "+v.Count+" violation(s) "+string.Join("; ",v.Take(6)));
            return v.Count==0?0:1;
        }

        // Approved levels of one or more canonical catalogs (a+b), as the Item Director sees them.
        internal static List<ItemLevel> History(string files)
        {
            var f=files.Split('+');return Load(f,f.Select(x=>TimedJson.Parse(File.ReadAllText(x))).ToList()).OrderBy(x=>x.Item2).Select(x=>ItemLevel.From(x.Item1,x.Item2,x.Item3)).ToList();
        }

        static List<(Level,int,DifficultyClass,string)> Load(string[] files,List<object> roots)
        {
            var list=new List<(Level,int,DifficultyClass,string)>();
            for(int f=0;f<files.Length;f++)
            {
                var levels=TimedJson.LoadCanonical(files[f]);int pos=0;
                foreach(var x in TimedJson.L(TimedJson.G(roots[f],"levels")))
                {
                    pos++;int id=TimedJson.I(TimedJson.G(x,"id"));var m=TimedJson.G(x,"v5");
                    int display=m!=null?TimedJson.I(TimedJson.G(m,"display")):pos;
                    var cls=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m!=null?(string)TimedJson.G(m,"measured"):"Normal");
                    list.Add((levels.First(l=>l.id==id),display,cls,m!=null?(string)TimedJson.G(m,"intent"):""));
                }
            }
            return list;
        }

        static void Rename(object x,Dictionary<char,char> map)
        {
            string R(string s)=>new string(s.Select(c=>map.TryGetValue(c,out var y)?y:c).ToArray());
            var board=TimedJson.L(TimedJson.G(x,"board"));for(int i=0;i<board.Count;i++)board[i]=R((string)board[i]);
            var goal=TimedJson.D(TimedJson.G(x,"goal"));for(int i=0;i<goal.Count;i++)goal[i]=new KeyValuePair<string,object>(R(goal[i].Key),goal[i].Value);
            if(TimedJson.G(x,"rivalEvents") is List<object> ev)foreach(var e in ev)
                foreach(var k in new[]{"target","activateItem"})if(TimedJson.G(e,k) is string s)Set(e,k,R(s));
            if(TimedJson.G(x,"saleWaves") is List<object> waves)foreach(var w in waves)
                foreach(var d in TimedJson.L(TimedJson.G(w,"drops")))Set(d,"items",R((string)TimedJson.G(d,"items")));
        }

        static void Set(object o,string k,object v)
        {
            var d=TimedJson.D(o);for(int i=0;i<d.Count;i++)if(d[i].Key==k){d[i]=new KeyValuePair<string,object>(k,v);return;}
            d.Add(new KeyValuePair<string,object>(k,v));
        }

        static string P(double x)=>Math.Round(100*x).ToString(CultureInfo.InvariantCulture)+"%";

        static void Audit(List<ItemBeat> beats,StringBuilder sb)
        {
            sb.AppendLine("| # | ID | Lớp | Intent | Board | Hàng | Shopping List | Rival | SALE | Lần đầu gặp |");
            sb.AppendLine("|---:|---:|---|---|---|---|---|---|---:|---|");
            foreach(var b in beats)
            {
                var l=b.Level;var ev=l.rivalEvents??new RivalEvent[0];
                string rival=ev.Length==0?"—":ev.Length+"×"+(ev.Any(RuleEngine.IsTimed)?" thời gian":" lượt");
                sb.AppendLine("| "+b.Display+" | "+b.Id+" | "+b.Class+" | "+b.Intent+" | "+l.rows+"×"+l.columns+" | "+b.Items+" | "+
                    string.Join("+",l.goals.Select(g=>g.item+g.count))+" | "+rival+" | "+(l.saleWaves?.Length??0)+" | "+string.Join(", ",b.Firsts)+" |");
            }
        }

        static void Compare(List<ScheduleReport> reports,StringBuilder sb)
        {
            sb.AppendLine("\n| Lịch | Mở món (level) | Vi phạm | Điểm (thấp = tốt) | Cạnh mechanic mới | Ra mắt ở Normal | Nợ độ mới | Món gặp < 3 lần | Chuỗi không có gì mới dài nhất | Cặp level lặp | Jaccard pool liền kề | Tỷ lệ ô hàng mới | Cặp dễ nhầm tệ nhất | Gặp lại trong 4 level |");
            sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|");
            foreach(var r in reports)
                sb.AppendLine("| "+r.Schedule.Philosophy+" | "+r.Schedule+" | "+r.Violations.Count+" | "+r.Score.ToString("F1",CultureInfo.InvariantCulture)+" | "+r.LearningOverload+" | "+
                    r.IntroOnNormal+" | "+r.NoveltyDebt+" | "+r.ExposureDebt+" | "+r.LongestStale+" | "+r.RepeatPairs+" | "+r.MeanJaccard.ToString("F2",CultureInfo.InvariantCulture)+" | "+P(r.FreshShare)+" | "+
                    r.WorstPair.ToString("F2",CultureInfo.InvariantCulture)+" | "+string.Join(" ",r.ReappearWithin4.Select(kv=>kv.Key+":"+kv.Value))+" |");
            foreach(var r in reports.Where(r=>r.Violations.Count>0))sb.AppendLine("- "+r.Schedule.Philosophy+": "+string.Join("; ",r.Violations));
        }

        static void Detail(List<ItemBeat> beats,ScheduleReport r,StringBuilder sb)
        {
            sb.AppendLine("\n#### "+r.Schedule.Philosophy+": "+r.Schedule+"\n");
            sb.AppendLine("| # | ID | Lớp | Pool cũ | Pool mới | Đổi | Lần đầu | Món chưa quen | Cặp tệ nhất | Món mới trong list | Có nước ghép mở màn | Trong vùng đỏ |");
            sb.AppendLine("|---:|---:|---|---|---|---|---|---|---:|---|---|---:|");
            foreach(var p in r.Plans)
            {
                var b=beats.First(x=>x.Display==p.Display);bool intro=p.Introduced!='\0';
                sb.AppendLine("| "+p.Display+" | "+p.Id+" | "+b.Class+" | "+p.From+" | "+p.Pool+" | "+(p.MapText.Length==0?"—":p.MapText)+" | "+
                    (intro?ItemCatalog.Get(p.Introduced).Vietnamese:"")+" | "+p.Unfamiliar+" | "+p.WorstPair.ToString("F2",CultureInfo.InvariantCulture)+" | "+
                    (intro?(p.IntroInList?"có":"không"):"")+" | "+(intro?(p.IntroOpening?"có":"không"):"")+" | "+(intro?P(p.IntroZoneShare):"")+" |");
            }
            sb.AppendLine("\nSố lần xuất hiện: "+string.Join(", ",r.Exposures.Select(kv=>ItemCatalog.Get(kv.Key).Vietnamese+" "+kv.Value)));
        }
    }
}
