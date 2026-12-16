using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using SupermarketRush.Core;

namespace SupermarketRush.Tools
{
    // Authoring/benchmark CLI for timed rivals. Every number is a bot simulation under hypothetical speed
    // profiles, not a human win rate. Usage (see tools/timed-rival/README.md):
    //   scan    <canonical.json> [ids]          designer verdict per intent for turn-mode levels
    //   analyze <canonical.json> [ids]          time report of levels as authored (timed or not)
    //   design  <canonical.json> <id> <intent>  full candidate table for one level
    //   judge   <canonical.json> <id:Intent,...> re-judge authored timed levels
    //   generate <intent> <timing> <timedIntent> <seed> <attempts> <want> <out.json> [firstId] [events] [followUpTimings]
    //   sequence <canonical.json> [ids]         per rival event: threat, rescue, rest, overlap (multi-event levels)
    //   sale / salereport                       FLASH SALE design and quality (SaleCli.cs)
    public static class TimedRivalCli
    {
        static string P(double x)=>double.IsNaN(x)?"  - ":(x*100).ToString("0",CultureInfo.InvariantCulture).PadLeft(3)+"%";
        public static int Main(string[] a)
        {
            Console.OutputEncoding=new System.Text.UTF8Encoding(false); // Vietnamese reports (progcompare ledger)
            if(a.Length<2){Console.WriteLine("usage: scan|analyze|design|judge <canonical.json> ... | generate <intent> <timing> <timedIntent> <seed> <attempts> <want> <out.json>");return 2;}
            if(a[0].StartsWith("v5"))return V5Cli.Run(a);
            if(a[0]=="generate")return Generate(a);
            if(a[0]=="bench")return Bench.Run(a);
            if(a[0]=="sale")return SaleCli.Design(a);
            if(a[0]=="salepack")return SaleCli.Pack(a[1],a[2],a[3],a[4]);
            if(a[0]=="profile")return SaleCli.Profiles(a.Skip(1).ToArray());
            if(a[0]=="progression")return SaleCli.Progression(a[1],a[2],a.Skip(3).ToArray());
            if(a[0]=="progcompare"){int d=Array.IndexOf(a,"--");return SaleCli.ProgCompare(a[1],a.Skip(2).Take(d-2).ToArray(),a.Skip(d+1).ToArray());}
            var levels=TimedJson.LoadCanonical(a[1]);
            IEnumerable<Level> Pick(int at)=>a.Length>at?a[at].Split(',').Select(int.Parse).Select(id=>levels.First(l=>l.id==id)):levels;
            switch(a[0])
            {
                case "scan":
                    foreach(var l in Pick(2).Where(x=>x.rivalEvents.Length>0))
                    foreach(TimedIntent intent in Enum.GetValues(typeof(TimedIntent)))
                    {
                        var sw=Stopwatch.StartNew();var r=TimedRivalDesigner.Recommend(l,0,intent);
                        Console.WriteLine($"L{l.id,-3} {intent,-8} {(r.UseTimer?"TIMER":"turn "),-5} {sw.ElapsedMilliseconds,6} ms | {r.Rationale}");
                    }
                    return 0;
                case "analyze":
                    foreach(var l in Pick(2)){var sw=Stopwatch.StartNew();Print(l,TimeAnalysis.Analyze(l));Console.WriteLine($"  ({sw.ElapsedMilliseconds} ms)");}
                    return 0;
                case "design":
                {
                    var l=levels.First(x=>x.id==int.Parse(a[2]));var intent=(TimedIntent)Enum.Parse(typeof(TimedIntent),a[3]);
                    var r=TimedRivalDesigner.Recommend(l,0,intent);
                    Console.WriteLine($"L{l.id} {intent}: depth={r.RequiredDepth} turnCountdown={r.TurnCountdown}");
                    Print(l,r.TurnBaseline,"turn baseline");
                    foreach(var c in r.Candidates.Where(x=>x.Report!=null).OrderByDescending(x=>x.Pass).ThenByDescending(x=>x.Score))
                    {
                        Console.WriteLine($"  {(c.Pass?"PASS":"fail")} {c.Label,-28} score={c.Score:0.00} "+string.Join(" ",c.Report.Profiles.Select(p=>p.Profile.Substring(0,3)+P(p.Win)))+
                            $" | Avg pressure {P(c.Report.Get("Average").TimePressure)} last-second {P(c.Report.Get("Average").LastSecond)} overtime {P(c.Report.Get("Average").Overtime)} | "+string.Join("; ",c.Fails));
                    }
                    Console.WriteLine(r.Rationale);
                    return 0;
                }
                case "trigger":
                    // Triggered activation search: every goal item x count 1..3 (nextMove), per level and intent.
                    foreach(var l in Pick(3).Where(x=>x.rivalEvents.Length>0))
                    {
                        var intent=(TimedIntent)Enum.Parse(typeof(TimedIntent),a[2]);
                        var o=new TimedDesignOptions{Expiries=new[]{RivalMode.NextMove},
                            Triggers=l.goals.SelectMany(g=>Enumerable.Range(1,Math.Min(3,g.count)).Select(k=>(g.item,k))).ToArray()};
                        var r=TimedRivalDesigner.Recommend(l,0,intent,o);
                        var t=r.Candidates.Where(c=>c.Mode==RivalMode.Triggered&&c.Report!=null).OrderByDescending(c=>c.Pass).ThenByDescending(c=>c.Score).FirstOrDefault();
                        Console.WriteLine($"L{l.id,-4} {intent} best={(r.UseTimer?r.Best.Label:"turn")} | triggered: "+(t==null?"none":
                            $"{(t.Pass?"PASS":"fail")} {t.Label} score={t.Score:0.00} Avg last-second {P(t.Report.Get("Average").LastSecond)} activated {P(t.Report.Get("Average").Activated)} Beg {P(t.Report.Get("Beginner").Win)} | {string.Join("; ",t.Fails)}"));
                    }
                    return 0;
                case "judge":
                    // judge <canonical> <id:Intent,...>: re-judge authored timed levels with the designer gates.
                    foreach(var spec in a[2].Split(','))
                    {
                        var parts=spec.Split(':');var l=levels.First(x=>x.id==int.Parse(parts[0]));
                        var j=TimedRivalDesigner.Evaluate(l,0,(TimedIntent)Enum.Parse(typeof(TimedIntent),parts[1]));
                        if(j.Report!=null)Print(l,j.Report,l.name+" ["+parts[1]+", "+j.Label+"]");
                        if(j.Baseline!=null)Console.WriteLine("  turn reference: "+string.Join(" ",j.Baseline.Profiles.Select(p=>p.Profile.Substring(0,3)+P(p.Win)))+
                            " | last-turn Avg "+P(j.Baseline.Get("Average").LastTurn));
                        Console.WriteLine("  "+(j.Pass?"PASS":"FAIL: "+string.Join("; ",j.Fails))+$" score={j.Score:0.00}");
                    }
                    return 0;
                case "quality":
                    // quality <canonical> [ids]: whole play-through structure under slow (worst-case) and on-time timing.
                    foreach(var l in Pick(2))
                    foreach(bool slow in new[]{true,false})
                    {
                        if(!slow&&!l.rivalEvents.Any(RuleEngine.IsTimed))continue;
                        var sw=Stopwatch.StartNew();var q=PlaythroughAnalysis.Analyze(l,slow);
                        if(!q.Complete){Console.WriteLine($"L{l.id,-4} {q.Mode,-6} budget exceeded ({q.States} states)");continue;}
                        Console.WriteLine($"L{l.id,-4} {q.Mode,-6} states {q.States,6} decisions {q.Decisions,4} | forgiveness {P(q.Forgiveness)} trap {P(q.TrapRate)} "+
                            $"recovery {P(q.Recovery)} greedy {P(q.GreedyWin)} random {P(q.RandomWin)} | traps on solution {q.TrapsOnSolution} critical T{q.CriticalTurn} {P(q.CriticalForgiveness)} ({sw.ElapsedMilliseconds} ms)");
                        Console.WriteLine("        per turn: "+string.Join("  ",q.Depths.Select(d=>$"T{d.Turn}:f{P(d.Forgiveness).Trim()}/t{P(d.TrapRate).Trim()}/r{P(d.Recovery).Trim()}")));
                    }
                    return 0;
                case "sequence":
                    foreach(var l in Pick(2))
                    {
                        var sw=Stopwatch.StartNew();var s=RivalSequenceAnalysis.Analyze(l,400000);
                        if(!s.Complete){Console.WriteLine($"L{l.id,-4} budget exceeded ({s.States} states)");continue;}
                        Console.WriteLine($"L{l.id,-4} {l.name}: events {l.rivalEvents.Length} states {s.States} min {s.MinMoves} | timers at once {s.MaxActiveTimers} threats at once {s.MaxActiveThreats} | "+
                            $"countdowns {s.DistinctCountdowns} timers {s.DistinctTimers} capacities {s.DistinctCapacities} repeats {s.RepeatedSituations} | stock margin "+
                            string.Join(" ",s.StockMargin.Select(kv=>kv.Key+(kv.Value>=0?"+":"")+kv.Value))+$" ({sw.ElapsedMilliseconds} ms)");
                        foreach(var e in s.Events)
                            Console.WriteLine($"  #{e.Index+1} {e.Timing,-6} {e.Target}x{e.Capacity} cd {e.Countdown}"+(e.Timer>0?$" T {e.Timer}s":"")+(e.After>0?$" after #{e.After}+{e.Rest}":"")+
                                $" | on solution: T{e.ActivationTurn}->T{e.ResolveTurn} rest {e.RestOnSolution} exposure {e.ExposureAtActivation} threat {e.ThreatAtActivation} lost {e.StolenOnSolution} rescue {e.RescueOnSolution}"+
                                $" | grabs fatal {e.FatalGrabs} recoverable {e.RecoverableGrabs} saves {e.CleanSaves}");
                        var g=SupermarketRush.Core.Generation.RivalChainGenerator.Gates(s,l,null);
                        Console.WriteLine("  gates: "+(g.Count==0?"PASS":string.Join("; ",g)));
                    }
                    return 0;
                case "zone":
                    return SaleCli.Zone(levels.First(x=>x.id==int.Parse(a[2])),int.Parse(a[3])-1,a.Length>4?a[4]:null);
                case "zoneintro":
                    return SaleCli.ZoneIntro(a.Length>2&&a[2]!="all"?Pick(2):levels,a.Length>4?a[3]:null,a.Length>4?int.Parse(a[4]):0);
                case "chainintro":
                    return SaleCli.ChainIntro(a.Length>2&&a[2]!="all"?Pick(2):levels,a.Length>4?a[3]:null,a.Length>4?int.Parse(a[4]):0);
                case "zoneteach":
                    return SaleCli.ZoneTeach(a.Length>2&&a[2]!="all"?Pick(2):levels,a.Length>4?a[3]:null,a.Length>4?int.Parse(a[4]):0);
                case "salecompare":
                    return SaleCli.Compare(Pick(2));
                case "salereport":
                    return SaleCli.Report(levels,Pick(2));
                case "pack":
                    return Pack(a[1],a[2],a[3],a[4],a[5]);
                default:Console.WriteLine("unknown command");return 2;
            }
        }
        // pack <base canonical> <spec.tsv> <progression csv> <out canonical> <out unity mirror>
        // spec.tsv columns: source json, source id, new id, intent, name, designIntent. Each level is re-verified by the
        // solver (expectedSolution = shortest win under worst-case timing) and re-judged by the designer; a level that
        // fails its intent gates aborts the pack.
        static int Pack(string basePath,string specPath,string progression,string outPath,string unityPath)
        {
            var root=(List<KeyValuePair<string,object>>)TimedJson.Parse(File.ReadAllText(basePath));
            var levels=new List<object>();var mirror=new List<object>();
            foreach(var line in File.ReadAllLines(specPath).Where(x=>x.Trim().Length>0&&!x.StartsWith("#")))
            {
                var c=line.Split('\t');
                var l=TimedRivalDesigner.Clone(TimedJson.LoadCanonical(c[0]).First(x=>x.id==int.Parse(c[1])));
                l.id=int.Parse(c[2]);var intent=(TimedIntent)Enum.Parse(typeof(TimedIntent),c[3]);l.name=c[4];l.designIntent=c[5];
                // Optional column 7 "review": a level whose timer gate still fails (decision pending) is written with its fails
                // listed (zoneGrabDesignGate = review) instead of stopping the pack. Every other level must pass.
                bool review=c.Length>6&&c[6].Trim()=="review";
                RuleEngine.Validate(l);
                var s=Solver.Solve(l,null,500000);
                if(s.MinMoves==null)throw new InvalidOperationException("L"+l.id+" not solved: "+s.Status);
                l.expectedSolution=s.Solution.ToArray();
                l.verification=new Verification{states=s.States,winningTerminalStates=s.WinningTerminalStates,minMoves=s.MinMoves.Value,
                    validFirstMoves=s.ValidFirstMoves,winningStealCounts=s.WinningStealCounts.ToArray()};
                TimedJson.Obj design;
                if(l.rivalEvents.Length<=1)
                {
                    var j=TimedRivalDesigner.Evaluate(l,0,intent);
                    if(!Judged(l,j,intent)&&!review)return 1;
                    design=Design(j,intent);
                }
                else
                {
                    // Multi-event level: sequence gates, then each timed event against its own turn reference.
                    var seq=RivalSequenceAnalysis.Analyze(l,400000);var gates=SupermarketRush.Core.Generation.RivalChainGenerator.Gates(seq,l,null);
                    Console.WriteLine($"L{l.id} {l.name}: {l.rivalEvents.Length} events, sequence "+(gates.Count==0?"PASS":"FAIL "+string.Join("; ",gates)));
                    if(gates.Count>0)return 1;
                    var intents=c[3].Split(',');var list=new List<object>();
                    for(int k=0;k<l.rivalEvents.Length;k++)
                    {
                        var ev=new TimedJson.Obj{{"event",k+1},{"timing",RuleEngine.Timing(l.rivalEvents[k])},{"rescueOnSolution",seq.Events[k].RescueOnSolution.ToString()},
                            {"restOnSolution",seq.Events[k].RestOnSolution},{"fatalGrabs",seq.Events[k].FatalGrabs},{"recoverableGrabs",seq.Events[k].RecoverableGrabs}};
                        if(RuleEngine.IsTimed(l.rivalEvents[k]))
                        {
                            var ki=(TimedIntent)Enum.Parse(typeof(TimedIntent),intents[Math.Min(k,intents.Length-1)]);
                            var j=TimedRivalDesigner.Evaluate(l,k,ki);
                            if(!Judged(l,j,ki)&&!review)return 1;
                            ev.Add("design",Design(j,ki));
                        }
                        list.Add(ev);
                    }
                    design=new TimedJson.Obj{{"source","bot simulation under hypothetical speed profiles; not player data"},{"events",list}};
                }
                var o=TimedJson.Canonical(l,null,design);levels.Add(o);mirror.Add(TimedJson.UnityMirror(o));
            }
            var prog=progression.Split(',').Select(x=>(object)int.Parse(x)).ToList();
            var outRoot=new TimedJson.Obj{{"schemaVersion",LevelPacks.TimeRivalSchema}};
            foreach(var kv in root)if(kv.Key=="coordinateConvention"||kv.Key=="items"||kv.Key=="policies")outRoot.Add(kv.Key,kv.Value);
            outRoot.Add("timeRivalNote","Experimental pack, never overrides levels/prototype_levels.json. countdown = guaranteed move floor counted from activation; "+
                "timerSeconds = active seconds after a 1.5 s announcement, paused while the board resolves, modal UI, pause or background. "+
                "verification = BFS under worst-case timing (every timer expired), identical to turn mode with countdown = floor.");
            outRoot.Add("progression",prog);outRoot.Add("levels",levels);
            File.WriteAllText(outPath,TimedJson.Stringify(outRoot)+"\n");
            var u=new TimedJson.Obj{{"schemaVersion",LevelPacks.TimeRivalSchema},{"progression",prog},{"levels",mirror}};
            File.WriteAllText(unityPath,TimedJson.Stringify(u)+"\n");
            return 0;
        }
        static bool Judged(Level l,TimedCandidate j,TimedIntent intent)
        {
            Print(l,j.Report,l.name+" #"+(j.EventIndex+1)+" ["+intent+"]",j.EventIndex);
            Console.WriteLine("  turn baseline: "+string.Join(" ",j.Baseline.Profiles.Select(p=>p.Profile.Substring(0,3)+P(p.Win)))+" | "+(j.Pass?"PASS":"FAIL "+string.Join("; ",j.Fails)));
            return j.Pass;
        }
        // Per-profile design record of one event (metrics of that event, win rates of the level).
        static TimedJson.Obj Design(TimedCandidate j,TimedIntent intent)
        {
            var design=new TimedJson.Obj{{"intent",intent.ToString()},{"source","bot simulation under hypothetical speed profiles; not player data"}};
            foreach(var whole in j.Report.Profiles)
            {
                var p=whole.For(j.EventIndex);var b=j.Baseline.Get(whole.Profile).For(j.EventIndex);
                design.Add(p.Profile,new TimedJson.Obj{{"win",R(p.Win)},{"turnWin",R(b.Win)},{"timePressure",R(p.TimePressure)},{"lastSecondRescue",R(p.LastSecond)},{"overtimeRescue",R(p.Overtime)},
                    {"turnLastTurnRescue",R(b.LastTurn)},{"lostToClock",R(p.LostToClock)},{"postTimeoutRecoverability",R(p.PostTimeoutRecoverability)},
                    {"timeoutCost",R(p.TimeoutCost)},{"activated",R(p.Activated)}});
            }
            design.Add("zoneGrabDesignGate",j.Pass?"pass":"review");
            if(!j.Pass)design.Add("review",j.Fails.Select(f=>(object)f).ToList());
            return design;
        }
        // generate <intent> <turn|hybrid|true|auto> <Intro|Tension|Climax> <seed> <attempts> <want> <out.json> [firstId] [events] [followUps]
        // events: 1 (default) = single-event drafts, N = N chained events, 0 = decided by the intent.
        // followUps: comma list of turn|hybrid|true|triggered|auto for events #2.. (cycled).
        // Builds verified drafts from a design intent (reproducible: same arguments => same file).
        static int Generate(string[] a)
        {
            var q=new SupermarketRush.Core.Generation.GenerateRequest{
                Intent=(SupermarketRush.Core.Generation.RescueIntent)Enum.Parse(typeof(SupermarketRush.Core.Generation.RescueIntent),a[1],true),
                Timing=a[2],TimedIntent=(TimedIntent)Enum.Parse(typeof(TimedIntent),a[3],true),Seed=ulong.Parse(a[4]),
                Attempts=int.Parse(a[5]),Want=int.Parse(a[6]),FirstId=a.Length>8?int.Parse(a[8]):900,
                Events=a.Length>9?int.Parse(a[9]):1,FollowUpTimings=a.Length>10?a[10].Split(','):null};
            if(q.Timing=="auto")q.Timing=RivalTiming.Hybrid+"|"+RivalTiming.True;
            var sw=Stopwatch.StartNew();string last="";
            var res=SupermarketRush.Core.Generation.DesignIntentGenerator.Generate(q,(stage,i,n)=>
            {
                if(stage!=last||i%100==0){Console.Error.WriteLine($"  {stage} {i}/{n} {sw.ElapsedMilliseconds}ms");last=stage;}
                return true;
            },s=>Console.Error.WriteLine("  "+s));
            var list=new List<object>();
            foreach(var g in res)
            {
                Console.WriteLine($"L{g.Level.id} {g.Level.name} quality={g.Quality:0.00}\n  {g.Rationale}");
                foreach(var row in g.Level.board)Console.WriteLine("    "+row);
                list.Add(TimedJson.Canonical(g.Level,g.Rationale));
            }
            File.WriteAllText(a[7],TimedJson.Stringify(new TimedJson.Obj{{"schemaVersion",2},{"levels",list}})+"\n");
            Console.WriteLine($"{res.Count} draft(s) -> {a[7]} ({sw.ElapsedMilliseconds} ms)");
            return res.Count>0?0:1;
        }
        // NaN -> null; -0 -> 0 so the C# writer matches JSON.stringify in tools/sync-unity-fixtures.mjs.
        static object R(double x){if(double.IsNaN(x))return null;double v=Math.Round(x,3);return v==0?0.0:v;}
        public static void Print(Level l,TimeReport r,string label=null,int eventIndex=-1)
        {
            Console.WriteLine($"L{l.id} {label??l.name}: {r.Status} states={r.States} logicalWorst={r.LogicalWorst} robust={r.RobustAnyTiming}");
            Console.WriteLine("  profile      win  perf  act  press saved lastS overT lastT lost  PTR   cost");
            foreach(var p in r.Profiles.Select(x=>x.For(eventIndex)))
                Console.WriteLine($"  {p.Profile,-11} {P(p.Win)} {P(p.PerfectWin)} {P(p.Activated)} {P(p.TimePressure)} {P(p.Saved)} {P(p.LastSecond)}  {P(p.Overtime)}  {P(p.LastTurn)}  {P(p.LostToClock)} {P(p.PostTimeoutRecoverability)} {P(p.TimeoutCost)}");
        }
    }
}
