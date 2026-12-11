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
    // bench <seedFrom-seedTo> <attempts> [configFilter] [out.md]
    // Generator benchmark: every rescue intent x timing family over many seeds. Reports success, time, solvability,
    // hidden traps, recoverability, mechanic necessity, structural/strategic diversity, difficulty spread and the
    // rejection causes of the turn search, then re-runs one seed per config to check byte-identical reproduction.
    public static class Bench
    {
        sealed class Cfg { public string Intent,Timing,TimedIntent,FollowUps; public int Events=1;
            public string Name=>Intent+"/"+Timing+"/"+TimedIntent+(Events==1?"":"/x"+(Events==0?"auto":Events.ToString())+(FollowUps==null?"":"("+FollowUps+")")); }
        sealed class BenchRun
        {
            public Cfg C; public ulong Seed; public long Ms; public GeneratedLevel G; public string Canon,Signature;
            public int Evaluations,Accepted; public Dictionary<string,int> Fails=new Dictionary<string,int>();
            public Dictionary<string,int> Late=new Dictionary<string,int>();
            public bool Solvable; public PlaythroughReport Q; public double Necessity=double.NaN;
        }
        static readonly Cfg[] All={
            C("Direct","turn"),C("Gravity","turn"),C("Swap","turn"),C("Cascade","turn"),C("Critical","turn"),C("Sacrifice","turn"),C("Relax","turn"),
            C("Direct","hybrid","Intro"),C("Direct","hybrid"),C("Swap","hybrid"),C("Cascade","hybrid"),C("Gravity","hybrid","Climax"),C("Sacrifice","hybrid","Climax"),
            C("Direct","true"),C("Sacrifice","true","Climax"),
            C("FlashSale","hybrid"),C("FlashSale","true"),
            // Multi-rival chains (RivalChainGenerator): turn+turn, turn+hybrid, turn+triggered, auto count for climax.
            M("Direct","turn",2,"turn"),M("Cascade","turn",2,"hybrid"),M("Direct","turn",2,"triggered"),M("Gravity","turn",0,null,"Climax"),M("Swap","turn",3,"true,turn","Climax"),
            M("Gravity","turn",2,"hybrid"),M("Direct","turn",2,"true")};
        static Cfg M(string i,string t,int events,string follow,string ti="Tension")=>new Cfg{Intent=i,Timing=t,TimedIntent=ti,Events=events,FollowUps=follow};
        static Cfg C(string i,string t,string ti="Tension")=>new Cfg{Intent=i,Timing=t,TimedIntent=ti};
        static string P(double x)=>double.IsNaN(x)?"-":(x*100).ToString("0",CultureInfo.InvariantCulture)+"%";
        static string F(double x,string f="0.0")=>double.IsNaN(x)?"-":x.ToString(f,CultureInfo.InvariantCulture);

        static GenerateRequest Req(Cfg c,ulong seed,int attempts,BenchRun r=null)=>new GenerateRequest{
            Intent=(RescueIntent)Enum.Parse(typeof(RescueIntent),c.Intent),Timing=c.Timing,
            TimedIntent=(TimedIntent)Enum.Parse(typeof(TimedIntent),c.TimedIntent),Seed=seed,Attempts=attempts,Want=1,
            Events=c.Events,FollowUpTimings=c.FollowUps?.Split(','),
            Audit=r==null?(Action<GenReport>)null:rep=>{r.Evaluations++;if(rep.Status=="accepted"){r.Accepted++;return;}
                foreach(var f in rep.Fails.Take(1))r.Fails[Cause(f)]=r.Fails.TryGetValue(Cause(f),out int n)?n+1:1;}};
        // Timer-stage rejection: the designer's failed gates ("Lý do loại: a; b. ..."), numbers stripped to group them.
        static IEnumerable<string> LateCauses(string msg)
        {
            // Multi-rival chain stages (RivalChainGenerator): follow-up gates, bot floors, whole-chain gates.
            if(msg.StartsWith("chain plan:",StringComparison.Ordinal))yield break;
            int fu=msg.IndexOf("follow-up #",StringComparison.Ordinal);
            if(fu>=0)
            {
                int sep=msg.IndexOf(": ",fu,StringComparison.Ordinal);
                var rest=sep<0?"other":msg.Substring(sep+2);
                foreach(var part in rest.Split(';'))
                {
                    var t=part.Trim();int cut=t.IndexOf('(');if(cut>0)t=t.Substring(0,cut).Trim();
                    t=new string(t.Where(ch=>!char.IsDigit(ch)&&ch!='#').ToArray()).Trim();
                    if(t.Length>0)yield return "follow-up: "+t;
                }
                yield break;
            }
            if(msg.Contains("no follow-up event")){yield return "chain: no follow-up passed";yield break;}
            if(msg.StartsWith("rejected chain: ",StringComparison.Ordinal)){foreach(var part in msg.Substring(16).Split(';'))
                {var t=part.Trim();int cut=t.IndexOf('(');if(cut>0)t=t.Substring(0,cut).Trim();yield return "chain: "+new string(t.Where(ch=>!char.IsDigit(ch)&&ch!='#').ToArray()).Trim();}yield break;}
            if(msg.StartsWith("rejected: ",StringComparison.Ordinal)&&!msg.Contains("|")){yield return msg.Substring(10);yield break;}
            int i=msg.IndexOf("Lý do loại: ",StringComparison.Ordinal);
            if(i<0){yield return "timer: other";yield break;}
            int end=msg.IndexOf(". ",i,StringComparison.Ordinal);var list=msg.Substring(i+12,(end<0?msg.Length:end)-i-12);
            foreach(var part in list.Split(';'))
            {
                var t=part.Trim();int cut=t.IndexOf('(');if(cut>0)t=t.Substring(0,cut).Trim();
                t=new string(t.Where(ch=>!char.IsDigit(ch)&&ch!='%').ToArray()).Replace("  "," ").Trim();
                if(t.Length>0)yield return "timer: "+t;
            }
        }
        static string Cause(string f)=>f.StartsWith("invalid:",StringComparison.Ordinal)?"invalid board":f;

        public static int Run(string[] a)
        {
            var range=a[1].Split('-');ulong from=ulong.Parse(range[0]),to=ulong.Parse(range.Length>1?range[1]:range[0]);
            int attempts=int.Parse(a[2]);string filter=a.Length>3&&a[3]!="all"?a[3]:null;string outPath=a.Length>4?a[4]:null;
            var cfgs=All.Where(c=>filter==null||c.Name.IndexOf(filter,StringComparison.OrdinalIgnoreCase)>=0).ToArray();
            var runs=new List<BenchRun>();
            foreach(var c in cfgs)
            for(ulong seed=from;seed<=to;seed++)
            {
                var r=new BenchRun{C=c,Seed=seed};var q=Req(c,seed,attempts,r);
                var sw=Stopwatch.StartNew();
                var res=DesignIntentGenerator.Generate(q,null,msg=>{foreach(var k in LateCauses(msg))r.Late[k]=r.Late.TryGetValue(k,out int n)?n+1:1;});
                r.Ms=sw.ElapsedMilliseconds;r.G=res.FirstOrDefault();
                if(r.G!=null)Measure(r);
                runs.Add(r);
                Console.Error.WriteLine($"{c.Name,-28} seed {seed,3}: {(r.G!=null?"ok ":"---")} {r.Ms,7} ms {(r.G!=null?r.Canon.GetHashCode().ToString("x8"):"")}");
            }
            // Reproducibility: first seed of each config again, compared by exact fingerprint.
            var repro=new Dictionary<string,bool>();
            foreach(var c in cfgs)
            {
                var first=runs.First(x=>x.C==c);var again=DesignIntentGenerator.Generate(Req(c,first.Seed,attempts)).FirstOrDefault();
                repro[c.Name]=(first.G==null&&again==null)||(first.G!=null&&again!=null&&
                    LevelGenerator.Fingerprint(first.G.Level)==LevelGenerator.Fingerprint(again.Level)&&
                    TimedJson.Stringify(TimedJson.Canonical(first.G.Level))==TimedJson.Stringify(TimedJson.Canonical(again.Level)));
            }
            var md=Report(runs,cfgs,repro,from,to,attempts);
            Console.WriteLine(md);
            if(outPath!=null)File.WriteAllText(outPath,md);
            return repro.Values.All(x=>x)?0:1;
        }

        static void Measure(BenchRun r)
        {
            var l=r.G.Level;r.Canon=LevelGenerator.CanonicalFingerprint(l);
            r.Solvable=Solver.Solve(l,null,500000).MinMoves!=null;
            r.Q=PlaythroughAnalysis.Analyze(l,true);
            var m=r.G.Turn?.M;
            double Get(string k)=>m!=null&&m.TryGetValue(k,out double v)?v:double.NaN;
            switch(r.C.Intent)
            {
                case "Direct":r.Necessity=Get("shareD");break;
                case "Swap":r.Necessity=Get("shareS");break;
                case "Cascade":r.Necessity=Get("shareC");break;
                case "Gravity":case "Critical":r.Necessity=Get("shareGC");break;
                case "Sacrifice":r.Necessity=Get("shareStolen");break;
                case "FlashSale":r.Necessity=1-Get("firstMoveActivates");break;
                case "Relax":r.Necessity=Get("maxFirstWaves")>=2?1:0;break;
            }
            // Strategy signature: shortest win length, what the first move does to the red zone, whether the
            // solution lets the rival take something, and whether it relies on a player cascade.
            var s=RuleEngine.Start(l);string first="none";bool steal=false,cascade=false;
            var zone=l.rivalEvents.Length>0?new HashSet<int>(l.rivalEvents[0].zone.Select(z=>RuleEngine.Index(l,z.row,z.column))):new HashSet<int>();
            for(int i=0;i<l.expectedSolution.Length;i++)
            {
                var t=RuleEngine.Play(l,s,l.expectedSolution[i]);
                if(i==0)
                {
                    var hit=t.Frames.Where(f=>f.Kind==FrameKind.Match&&f.Source=="player").SelectMany(f=>f.Cells).Any(zone.Contains);
                    var after=t.Frames.LastOrDefault(f=>f.Source=="player")?.Board??s.Board;
                    first=zone.Count==0?"no-zone":hit?"direct":zone.Any(z=>after[z]!=s.Board[z])?"shift":"away";
                }
                if(t.Frames.Count(f=>f.Kind==FrameKind.Match&&f.Source=="player")>1)cascade=true;
                s=t.State;
            }
            steal=s.Stolen>0;
            r.Signature=l.expectedSolution.Length+"|"+first+"|"+(steal?"steal":"clean")+"|"+(cascade?"cascade":"flat");
        }

        static string Report(List<BenchRun> runs,Cfg[] cfgs,Dictionary<string,bool> repro,ulong from,ulong to,int attempts)
        {
            var sb=new StringBuilder();
            sb.AppendLine($"Generator benchmark: seeds {from}-{to}, attempts {attempts}, want 1, Mono (Unity 6000.0.80f1). Bot/structure metrics, not human data.");
            sb.AppendLine();
            sb.AppendLine("| Config | Success | Median ms | Max ms | Solvable | Unique (colour/mirror) | Strategies | Necessity | Trap | Traps on sol. | Recovery | Forgiveness | Greedy win | Beg win | Avg win | PTR Cas | Repro |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach(var c in cfgs)
            {
                var rs=runs.Where(x=>x.C==c).ToList();var ok=rs.Where(x=>x.G!=null).ToList();
                var ms=rs.Select(x=>x.Ms).OrderBy(x=>x).ToList();
                double Avg(Func<BenchRun,double> f){var v=ok.Select(f).Where(x=>!double.IsNaN(x)).ToList();return v.Count==0?double.NaN:v.Average();}
                double Prof(BenchRun r,string p,Func<ProfileResult,double> f){var rep=r.G.Timer?.Best?.Report;var x=rep?.Get(p);return x==null?double.NaN:f(x);}
                sb.AppendLine($"| {c.Name} | {ok.Count}/{rs.Count} | {ms[ms.Count/2]} | {ms.Last()} | {ok.Count(x=>x.Solvable)}/{ok.Count} | {ok.Select(x=>x.Canon).Distinct().Count()}/{ok.Count} | "+
                    $"{ok.Select(x=>x.Signature).Distinct().Count()} | {P(Avg(x=>x.Necessity))} | {P(Avg(x=>x.Q.TrapRate))} | {F(Avg(x=>x.Q.TrapsOnSolution),"0.0")} | {P(Avg(x=>x.Q.Recovery))} | "+
                    $"{P(Avg(x=>x.Q.Forgiveness))} | {P(Avg(x=>x.Q.GreedyWin))} | {P(Avg(x=>Prof(x,"Beginner",p=>p.Win)))} | {P(Avg(x=>Prof(x,"Average",p=>p.Win)))} | "+
                    $"{P(Avg(x=>Prof(x,"Casual",p=>p.PostTimeoutRecoverability)))} | {(repro[c.Name]?"yes":"NO")} |");
            }
            sb.AppendLine();
            sb.AppendLine("Difficulty spread (Greedy win under worst-case timing; low = needs insight):");
            sb.AppendLine();
            foreach(var c in cfgs)
            {
                var ok=runs.Where(x=>x.C==c&&x.G!=null).ToList();if(ok.Count==0)continue;
                int B(double lo,double hi)=>ok.Count(x=>x.Q.GreedyWin>=lo&&x.Q.GreedyWin<hi);
                sb.AppendLine($"- {c.Name}: <25% {B(0,.25)} · 25–75% {B(.25,.75)} · 75–99% {B(.75,.995)} · ≈100% {B(.995,2)}; min moves "+
                    string.Join(",",ok.Select(x=>x.G.Level.verification.minMoves).OrderBy(x=>x)));
            }
            sb.AppendLine();
            sb.AppendLine("Rejection causes (first failing gate of each rejected turn-stage candidate; later stages after the arrow):");
            sb.AppendLine();
            foreach(var c in cfgs)
            {
                var rs=runs.Where(x=>x.C==c).ToList();int ev=rs.Sum(x=>x.Evaluations),acc=rs.Sum(x=>x.Accepted);
                var causes=new Dictionary<string,int>();foreach(var r in rs)foreach(var kv in r.Fails)causes[kv.Key]=(causes.TryGetValue(kv.Key,out int n)?n:0)+kv.Value;
                var late=new Dictionary<string,int>();foreach(var r in rs)foreach(var kv in r.Late)late[kv.Key]=(late.TryGetValue(kv.Key,out int n)?n:0)+kv.Value;
                int rej=ev-acc;
                sb.AppendLine($"- {c.Name}: {ev} evaluations, rejected {P(ev==0?double.NaN:rej/(double)ev)}; "+
                    string.Join(", ",causes.OrderByDescending(kv=>kv.Value).Take(4).Select(kv=>kv.Key+" "+P(kv.Value/(double)Math.Max(1,rej))))+
                    (late.Count>0?" → "+string.Join(", ",late.OrderByDescending(kv=>kv.Value).Select(kv=>kv.Key+" ×"+kv.Value)):""));
            }
            var all=runs.Where(x=>x.G!=null).ToList();
            sb.AppendLine();
            sb.AppendLine($"Across all configs: {all.Count} drafts, {all.Select(x=>x.Canon).Distinct().Count()} distinct after colour/mirror canonicalisation, "+
                $"{all.Select(x=>x.Signature).Distinct().Count()} distinct strategy signatures.");
            return sb.ToString();
        }
    }
}
