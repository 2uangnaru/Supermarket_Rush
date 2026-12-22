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
