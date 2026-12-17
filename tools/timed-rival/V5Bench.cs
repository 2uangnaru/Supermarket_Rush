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
    // V5.1 classifier research. Every level of the pool plus every draft the generator evaluates for a set of slots is
    // judged with the gates of a Super Hard target; the "fair" subset is the one whose only failures are the class itself
    // (difficulty) or the slot intent. The report shows what Difficulty Score fair levels actually reach, per component.
    //   v5bench <seedFiles> <seed> <evaluations per slot> <out.tsv> <out.md> [slot;slot;...]
    public static class V5Bench
    {
        public sealed class Row
        {
            public string Source; public Level L; public V5Report R; public bool Fair; public string Fails;
        }
        static readonly string[] Parts={"practical","forgiveness","criticality","depth","rival","stock","mechanic"};
        static string F(double x,string f="0.00")=>x.ToString(f,CultureInfo.InvariantCulture);

        public static bool FairFor(V5Report r)=>r.Complete&&r.Solver=="solvable"&&r.HardFails.All(f=>f.StartsWith("difficulty"));

        public static int Run(string[] a)
        {
            var sw=Stopwatch.StartNew();
            var pool=V5Cli.SeedPool(a[1]);ulong seed=ulong.Parse(a[2]);int evals=int.Parse(a[3]);
            string slots=a.Length>6?a[6]:"0:SuperHard:Climax:multi;0:SuperHard:Climax:w2-3;0:SuperHard:Achievement:;0:SuperHard:Achievement:timed;0:SuperHard:CriticalRescue:adaptive;0:Hard:CriticalRescue:;0:Hard:Tension:w2-3;0:Normal:Tension:;0:Easy:Satisfaction:norival";
            var rows=new List<Row>();var seen=new HashSet<string>();
            void Add(string src,Level l,V5Report r)
            {
                if(r==null||!r.Complete||r.Solver!="solvable")return;
                if(!seen.Add(LevelGenerator.CanonicalFingerprint(l)+"|"+r.Intent))return;
                // Re-judge with Super Hard gates (cheap: one more evaluation without timelines).
                var sh=r.Target==DifficultyClass.SuperHard?r:LevelEvaluator.Evaluate(l,r.Intent,DifficultyClass.SuperHard,Math.Max(4,r.DisplayLevel),60000,false);
                rows.Add(new Row{Source=src,L=TimedRivalDesigner.Clone(l),R=sh,Fair=FairFor(sh),Fails=string.Join(";",sh.HardFails.Where(f=>!f.StartsWith("difficulty")).Select(f=>f.Split(' ')[0]))});
            }
            foreach(var l in pool)
            {
                var intent=(l.rivalEvents?.Length??0)>0?V5Intent.Achievement:V5Intent.Satisfaction;
                Add("pool L"+l.id,l,LevelEvaluator.Evaluate(l,intent,DifficultyClass.SuperHard,20,60000,false));
            }
            Console.WriteLine($"pool: {rows.Count} solvable levels ({sw.ElapsedMilliseconds/1000}s)");
            foreach(var spec in slots.Split(';').Where(x=>x.Length>0))
            {
                var s=V5Cli.ParseSlot(spec);if(s.Display<4)s.Display=20;
                int before=rows.Count;
                GeneratorV5.OnEvaluated=(l,r)=>Add("gen "+spec,l,r);
                GeneratorV5.Search(s,pool,seed,evals,int.MaxValue);
                GeneratorV5.OnEvaluated=null;
                Console.WriteLine($"{spec}: +{rows.Count-before} drafts ({sw.ElapsedMilliseconds/1000}s)");
            }
            // TSV for external analysis.
            var tsv=new StringBuilder("source\tid\trows\tcols\trivals\ttimed\tadaptive\twaves\tminMoves\tbeginner\tcasual\tskilled\tgreedy\t"+string.Join("\t",Parts)+"\tD\tquality\ttension\tfair\tfails\n");
            foreach(var x in rows)
            {
                var r=x.R;var ev=x.L.rivalEvents??Array.Empty<RivalEvent>();
                tsv.Append(string.Join("\t",new[]{x.Source,x.L.id.ToString(),x.L.rows.ToString(),x.L.columns.ToString(),ev.Length.ToString(),ev.Count(RuleEngine.IsTimed).ToString(),
                    ev.Count(e=>RuleEngine.IsAdaptive(e)).ToString(),(RuleEngine.HasSale(x.L)?x.L.saleWaves.Length:0).ToString(),(r.MinMoves??0).ToString(),
                    F(r.BeginnerWin),F(r.CasualWin),F(r.ExperiencedWin),F(r.GreedyWin)}.Concat(r.DifficultyParts.Select(p=>F(p))).Concat(new[]{F(r.Difficulty,"0.0"),F(r.Quality,"0.0"),F(r.Tension,"0.0"),x.Fair?"1":"0",x.Fails}))).Append('\n');
            }
            File.WriteAllText(a[4],tsv.ToString());
            File.WriteAllText(a[5],Analyse(rows,sw.ElapsedMilliseconds));
            Console.WriteLine($"{rows.Count} rows -> {a[4]}, {a[5]} ({sw.ElapsedMilliseconds/1000}s)");
            return 0;
        }


        // v5audit <catalog> <out.md>: V5.1 experience metrics and gate verdict for every level of a catalog.
        public static int Audit(string[] a)
        {
            var seq=V5Cli.Entries(a[1]);var md=new StringBuilder();
            md.AppendLine("| # | ID | Intent | D | Class | Rescue stakes / critical | Saved by gravity / cascade | Miss | Relocation (threat) | Miss→relocate | Sale comeback (win) | Comeback Beginner | Contested restock | Empty wave: exposure / of losses / from winnable | Strategies | V5.1 gate |");
            md.AppendLine("|---:|---:|---|---:|---|---|---|---:|---|---:|---|---:|---:|---|---:|---|");
            foreach(var e in seq)
            {
                var r=e.Report;
                md.AppendLine($"| {e.Display} | {e.Level.id} | {e.Intent} | {F(r.Difficulty,"0.0")} | {r.Measured} | {P(r.RescueStakes)} / {P(r.CriticalRescueShare)} | {P(r.SavedByGravityShare)} / {P(r.SavedByCascadeShare)} | {P(r.MissExposure)} | {P(r.RelocationExposure)} ({P(r.RelocationThreatRate)}) | {P(r.RelocationAfterMiss)} | {P(r.SaleComebackExposure)} ({P(r.SaleComebackWin)}) | {P(r.ComebackReadableWin)} | {P(r.ContestedRestockRate)} | {P(r.EmptyWaveExposure)} / {P(r.EmptyWaveLossShare)} / {P(r.EmptyWaveFromWinnable)} | {r.StrategyClusters} | {(r.Pass?"PASS":string.Join("; ",r.HardFails.Concat(r.IntentFails)))} |");
            }
            File.WriteAllText(a[2],md.ToString());Console.Write(md.ToString());
            return 0;
        }
        // v5rescue <a.json+b.json...> <out.md>: every rescue-type level (Rescue, GravityRescue, CriticalRescue) with the V5.2
        // rescue questions: does rescuing change the outcome, is it a decision, is the reason readable, is it planned
        // gravity rather than chain luck.
        public static int Rescue(string[] a)
        {
            var md=new StringBuilder();
            md.AppendLine("| Catalog | # | ID | Intent | Class | Casual win | Rescue opp. | Stakes / critical / decisive | Choice | Readable | Gravity moments | Gravity stakes / critical | Gravity choice | Gravity readable | Gravity planned | Gate |");
            md.AppendLine("|---|---:|---:|---|---|---:|---:|---|---:|---:|---:|---|---:|---:|---:|---|");
            foreach(var path in a[1].Split('+'))
                foreach(var e in V5Cli.Entries(path).Where(x=>x.Intent==V5Intent.Rescue||x.Intent==V5Intent.GravityRescue||x.Intent==V5Intent.CriticalRescue))
                {
                    var r=e.Report;
                    md.AppendLine($"| {Path.GetFileNameWithoutExtension(path)} | {e.Display} | {e.Level.id} | {e.Intent} | {r.Measured} | {P(r.CasualWin)} | {P(r.RescueOpportunityRate)} | {P(r.RescueStakes)} / {P(r.CriticalRescueShare)} / {P(r.DecisiveCritical)} | {P(r.RescueChoice)} | {P(r.RescueReadability)} | {P(r.GravityMoments)} | {P(r.GravityStakes)} / {P(r.GravityCritical)} | {P(r.GravityChoice)} | {P(r.GravityReadability)} | {P(r.GravityPlanned)} | {(r.Pass?"PASS":string.Join("; ",r.HardFails.Concat(r.IntentFails)))} |");
                }
            File.WriteAllText(a[2],md.ToString());Console.Write(md.ToString());
            return 0;
        }
        static string P(double x)=>(x*100).ToString("0",CultureInfo.InvariantCulture)+"%";

        static double Pct(IList<double> xs,double q){if(xs.Count==0)return double.NaN;var s=xs.OrderBy(x=>x).ToList();return s[Math.Min(s.Count-1,(int)Math.Floor(q*(s.Count-1)+.5))];}
        static double Corr(IList<double> x,IList<double> y)
        {
            double mx=x.Average(),my=y.Average(),sxy=0,sx=0,sy=0;
            for(int i=0;i<x.Count;i++){sxy+=(x[i]-mx)*(y[i]-my);sx+=(x[i]-mx)*(x[i]-mx);sy+=(y[i]-my)*(y[i]-my);}
            return sx==0||sy==0?0:sxy/Math.Sqrt(sx*sy);
        }

        public static string Analyse(List<Row> rows,long ms)
        {
            var md=new StringBuilder();var fair=rows.Where(x=>x.Fair).ToList();
            md.AppendLine("# V5.1 classifier benchmark\n");
            md.AppendLine($"{rows.Count} level solvable (pool + draft generator), trong đó **{fair.Count} công bằng theo gate Super Hard** (không trượt gate cứng nào ngoài lớp độ khó). Thời gian {ms/1000}s.\n");
            md.AppendLine("## Phân vị từng thành phần trong nhóm công bằng\n");
            md.AppendLine("| Thành phần | w | p50 | p90 | p99 | max |\n|---|---:|---:|---:|---:|---:|");
            for(int k=0;k<Parts.Length;k++){var v=fair.Select(x=>x.R.DifficultyParts[k]).ToList();md.AppendLine($"| {Parts[k]} | {F(V5Config.DifficultyWeights[k])} | {F(Pct(v,.5))} | {F(Pct(v,.9))} | {F(Pct(v,.99))} | {F(v.DefaultIfEmpty(0).Max())} |");}
            var d=fair.Select(x=>x.R.Difficulty).ToList();
            md.AppendLine($"\nDifficulty Score nhóm công bằng: p50 {F(Pct(d,.5),"0.0")}, p90 {F(Pct(d,.9),"0.0")}, p99 {F(Pct(d,.99),"0.0")}, max **{F(d.DefaultIfEmpty(0).Max(),"0.0")}**. Trần lý thuyết nếu mọi thành phần cùng đạt p99: {F(100*Enumerable.Range(0,Parts.Length).Sum(k=>V5Config.DifficultyWeights[k]*Pct(fair.Select(x=>x.R.DifficultyParts[k]).ToList(),.99)),"0.0")}.\n");
            md.AppendLine("## Tương quan (Pearson) giữa các thành phần, nhóm công bằng\n");
            md.AppendLine("| | "+string.Join(" | ",Parts)+" |\n|---|"+string.Concat(Parts.Select(_=>"---:|")));
            for(int i=0;i<Parts.Length;i++)md.AppendLine($"| {Parts[i]} | "+string.Join(" | ",Enumerable.Range(0,Parts.Length).Select(j=>F(Corr(fair.Select(x=>x.R.DifficultyParts[i]).ToList(),fair.Select(x=>x.R.DifficultyParts[j]).ToList()))))+" |");
            md.AppendLine("\n## Lý do một level khó (D ≥ 60) bị coi là không công bằng\n");
            var hard=rows.Where(x=>x.R.Difficulty>=60).ToList();
            md.AppendLine($"{hard.Count} level D ≥ 60, {hard.Count(x=>x.Fair)} công bằng. Gate trượt: "+string.Join(", ",hard.Where(x=>!x.Fair).SelectMany(x=>x.Fails.Split(';')).Where(f=>f.Length>0).GroupBy(f=>f).OrderByDescending(g=>g.Count()).Select(g=>g.Key+" ×"+g.Count()))+".\n");
            md.AppendLine("## Theo archetype (nhóm công bằng)\n");
            md.AppendLine("| Archetype | n | D p50 | D max | casual p50 | skilled p50 | min moves p50 |\n|---|---:|---:|---:|---:|---:|---:|");
            foreach(var g in fair.GroupBy(Archetype).OrderBy(g=>g.Key))
                md.AppendLine($"| {g.Key} | {g.Count()} | {F(Pct(g.Select(x=>x.R.Difficulty).ToList(),.5),"0.0")} | {F(g.Max(x=>x.R.Difficulty),"0.0")} | {F(Pct(g.Select(x=>x.R.CasualWin).ToList(),.5))} | {F(Pct(g.Select(x=>x.R.ExperiencedWin).ToList(),.5))} | {Pct(g.Select(x=>(double)(x.R.MinMoves??0)).ToList(),.5)} |");
            md.AppendLine("\n## Level công bằng khó nhất\n");
            md.AppendLine("| Nguồn | ID | Board | Archetype | D | casual | skilled | min | "+string.Join(" | ",Parts)+" |\n|---|---:|---|---|---:|---:|---:|---:|"+string.Concat(Parts.Select(_=>"---:|")));
            foreach(var x in fair.OrderByDescending(x=>x.R.Difficulty).Take(15))
                md.AppendLine($"| {x.Source} | {x.L.id} | {x.L.rows}x{x.L.columns} | {Archetype(x)} | {F(x.R.Difficulty,"0.0")} | {F(x.R.CasualWin)} | {F(x.R.ExperiencedWin)} | {x.R.MinMoves} | "+string.Join(" | ",x.R.DifficultyParts.Select(p=>F(p)))+" |");
            return md.ToString();
        }
        public static string Archetype(Row x)
        {
            var ev=x.L.rivalEvents??Array.Empty<RivalEvent>();var parts=new List<string>();
            parts.Add(ev.Length==0?"no-rival":ev.Length==1?"1 rival":ev.Length+" rivals");
            if(ev.Any(RuleEngine.IsTimed))parts.Add("timed");
            if(ev.Any(RuleEngine.IsAdaptive))parts.Add("adaptive");
            int w=RuleEngine.HasSale(x.L)?x.L.saleWaves.Length:0;parts.Add(w==0?"no-sale":w==1?"1 wave":w+" waves");
            return string.Join(", ",parts);
        }
    }
}
