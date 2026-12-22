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
    // v5tune <catalog.json> <out.json> <classifier> ids=<id,id> [evals=300] [seed=1] [unique=<catalog>] [exclude=<catalog>]
    // FLASH SALE charge rebalance (ĐỀ XUẤT 22/12/2026). Each listed level is searched from its current version with
    // GeneratorV5.Mutate (board cells, goal counts, second goal, rival trigger / countdown / zone, wave threshold, items,
    // column and size, a fresh refill plan with 1-2 waves), keeping its intent, target and display. A candidate counts only
    // when it passes every V5 gate including the charge gates, keeps the measured class, keeps tension within 15 points,
    // starts full and keeps a unique board (as v5fill). Fitness = 0.4 Quality + 0.6 Experience - 0.3 |difficulty shift|
    // - 0.5 per edited cell or parameter. The level is replaced only when it failed a gate or the fitness gains >= 3.
    // Level 1-10 (onboarding, retention): a candidate is penalised for any loss of Casual win. No candidate may raise the
    // Casual dead-board rate by more than 5 points or lower Casual win by more than 10 points.
    public static class V5Tune
    {
        public static int Run(string[] a)
        {
            V5Config.Classifier=a[3];
            string Arg(string k,string d)=>(a.Skip(4).FirstOrDefault(x=>x.StartsWith(k+"="))??k+"="+d).Substring(k.Length+1);
            var only=new HashSet<int>(Arg("ids","").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse));
            int evals=int.Parse(Arg("evals","300"));int cap=int.Parse(Arg("time","100000"));ulong seed=ulong.Parse(Arg("seed","1"));
            var root=TimedJson.Parse(File.ReadAllText(a[1]));var levels=TimedJson.LoadCanonical(a[1]);
            var owner=new Dictionary<string,int>();
            void Reserve(Level l,int id){owner[string.Concat(l.board)]=id;owner[string.Concat(Mirror(l.board))]=id;}
            foreach(var l in levels)Reserve(l,l.id);
            foreach(var u in a.Skip(4).Where(s=>s.StartsWith("unique=")))foreach(var l in TimedJson.LoadCanonical(u.Substring(7)))Reserve(l,l.id);
            foreach(var ex in a.Skip(4).Where(s=>s.StartsWith("exclude=")))foreach(var l in TimedJson.LoadCanonical(ex.Substring(8)))Reserve(l,-1);
            int changed=0;
            foreach(var x in TimedJson.L(TimedJson.G(root,"levels")))
            {
                int id=TimedJson.I(TimedJson.G(x,"id"));if(only.Count>0&&!only.Contains(id))continue;
                var old=levels.First(y=>y.id==id);var m=TimedJson.G(x,"v5");if(m==null)continue;
                var intent=(V5Intent)Enum.Parse(typeof(V5Intent),(string)TimedJson.G(m,"intent"));
                var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),(string)TimedJson.G(m,"target"));
                int display=TimedJson.I(TimedJson.G(m,"display"));string measured=(string)TimedJson.G(m,"measured");
                if(display<4||!RuleEngine.HasSale(old)){Console.WriteLine("#"+display+" L"+id+": no sale, unchanged");continue;}
                var sw=Stopwatch.StartNew();
                var r0=LevelEvaluator.Evaluate(old,intent,target,display,120000,false);
                double f0=Fitness(r0,r0,0);bool fails=!r0.Pass;
                var slot=new SlotSpec{Display=display,Target=target,Intent=intent,Rival=old.rivalEvents.Length>0,Timed=old.rivalEvents.Any(RuleEngine.IsTimed),
                    Adaptive=old.rivalEvents.Any(RuleEngine.IsAdaptive),Rows=old.rows,Cols=old.columns,MinWaves=1,MaxWaves=Math.Max(2,old.saleWaves.Length),
                    Overflow=old.saleOverflow,MinMoves=2,MaxMoves=10};
                var rng=new GenRng(GenRng.Mix(seed,"tune/"+id));
                var pool=new List<(Level l,V5Report r,double f)>{(old,r0,r0.Pass?f0:-1000)};double bestFull=r0.Pass?f0:-1000;
                var seen=new HashSet<string>{Key(old)};var rejects=new Dictionary<string,int>();int evaluated=0;
                void Reject(string why){why=why.Split(' ')[0];rejects[why]=rejects.TryGetValue(why,out int n)?n+1:1;}
                for(int t=0;t<evals&&sw.ElapsedMilliseconds<cap*1000L;t++)
                {
                    // Parent: the best of three random members of the pool (old level always present).
                    var parent=Enumerable.Range(0,3).Select(_=>pool[rng.Int(pool.Count)]).OrderByDescending(p=>p.f).First().l;
                    var cand=parent;int steps=1+rng.Int(2);
                    for(int s=0;s<steps;s++)cand=GeneratorV5.Mutate(cand,slot,rng,null);
                    if(!seen.Add(Key(cand))){Reject("duplicate");continue;}
                    if(!Valid(cand)){Reject("invalid");continue;}
                    if(owner.TryGetValue(string.Concat(cand.board),out int o)&&o!=id){Reject("board-not-unique");continue;}
                    evaluated++;
                    // Pre-screen without the timing graphs; a candidate that would become the best is evaluated in full.
                    V5Config.SkipTimingGraphs=true;
                    var r=LevelEvaluator.Evaluate(cand,intent,target,display,120000,false);
                    V5Config.SkipTimingGraphs=false;
                    if(!r.Pass){foreach(var h in r.HardFails.Concat(r.IntentFails).Take(1))Reject(h);continue;}
                    if(r.Measured.ToString()!=measured){Reject("measured");continue;}
                    if(Math.Abs(r.Tension-r0.Tension)>15){Reject("tension-drift");continue;}
                    // No regression of what the player feels: at most 5 more points of dead boards, at most 10 points less Casual win.
                    if(r.Charge!=null&&r0.Charge!=null&&r.Charge.DeadlockRate>r0.Charge.DeadlockRate+.05){Reject("deadlock-worse");continue;}
                    if(r.CasualWin<r0.CasualWin-.10){Reject("casual-drop");continue;}
                    double fit=Fitness(r,r0,Edits(old,cand));
                    if(fit>bestFull&&cand.rivalEvents.Any(RuleEngine.IsTimed))
                    {
                        r=LevelEvaluator.Evaluate(cand,intent,target,display,120000,false);
                        if(!r.Pass){foreach(var h in r.HardFails.Concat(r.IntentFails).Take(1))Reject(h);continue;}
                    }
                    if(fit>bestFull)bestFull=fit;
                    pool.Add((cand,r,fit));
                }
                var best=pool.OrderByDescending(p=>p.f).First();
                string head="#"+display+" L"+id+" "+target+" "+intent;
                if(best.l==old||(!fails&&best.f<f0+3))
                {
                    Console.WriteLine(head+": kept ("+(fails?"FAILS "+string.Join("; ",r0.HardFails.Concat(r0.IntentFails)):"fitness "+F(f0))+"), "+evaluated+" evaluated, best "+F(best.f)+
                        " | rejects "+string.Join(", ",rejects.OrderByDescending(k=>k.Value).Take(6).Select(k=>k.Key+" "+k.Value))+" ("+sw.ElapsedMilliseconds/1000+"s)");
                    continue;
                }
                var l=TimedRivalDesigner.Clone(best.l);
                var sol=Solver.Solve(l,null,500000);
                bool oldSol=Wins(l,old.expectedSolution)&&old.expectedSolution.Length==sol.MinMoves.Value;
                l.expectedSolution=oldSol?old.expectedSolution:sol.Solution.ToArray();
                l.verification=new Verification{states=sol.States,winningTerminalStates=sol.WinningTerminalStates,minMoves=sol.MinMoves.Value,validFirstMoves=sol.ValidFirstMoves,winningStealCounts=sol.WinningStealCounts.ToArray()};
                var rf=LevelEvaluator.Evaluate(l,intent,target,display);
                if(!rf.Pass||rf.Measured.ToString()!=measured){Console.WriteLine(head+": kept (best candidate fails the full evaluation: "+string.Join("; ",rf.HardFails.Concat(rf.IntentFails))+")");continue;}
                string what=Describe(old,l);
                Write(x,l,rf,target,intent,what);Reserve(l,id);changed++;
                Console.WriteLine(head+": "+(fails?"FIXED":"IMPROVED")+" fitness "+F(f0)+" -> "+F(best.f)+", experience "+F(ChargeAnalysis.Experience(r0))+" -> "+F(ChargeAnalysis.Experience(rf))+
                    ", "+evaluated+" evaluated, "+(oldSol?"old solution kept":"new solution")+" ("+sw.ElapsedMilliseconds/1000+"s)");
                Console.WriteLine("    "+what);
                Console.WriteLine("    D "+F(r0.Difficulty)+" -> "+F(rf.Difficulty)+", Q "+F(r0.Quality)+" -> "+F(rf.Quality)+", T "+F(r0.Tension)+" -> "+F(rf.Tension)+
                    ", casual "+P(r0.CasualWin)+" -> "+P(rf.CasualWin)+", skilled "+P(r0.ExperiencedWin)+" -> "+P(rf.ExperiencedWin)+", min "+r0.MinMoves+" -> "+rf.MinMoves+
                    ", choice "+P(r0.Charge.ChoiceRate)+" -> "+P(rf.Charge.ChoiceRate)+", dead "+P(r0.Charge.DeadlockRate)+" -> "+P(rf.Charge.DeadlockRate)+
                    ", moves "+F(r0.Charge.ExpectedMoves)+" -> "+F(rf.Charge.ExpectedMoves));
            }
            File.WriteAllText(a[2],TimedJson.Stringify(root)+"\n");
            Console.WriteLine(changed+" level(s) changed -> "+a[2]);
            return 0;
        }

        // Level 1-10 (onboarding and retention): a change may not make the level harder to win for the Casual model.
        static double Fitness(V5Report r,V5Report r0,int edits)=>.4*r.Quality+.6*ChargeAnalysis.Experience(r)-.3*Math.Abs(r.Difficulty-r0.Difficulty)-.5*edits
            -(r.DisplayLevel<=10?100*Math.Max(0,r0.CasualWin-r.CasualWin):0);

        static bool Valid(Level l)
        {
            try{RuleEngine.Validate(l);}catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}
            return RuleEngine.Start(l).Outcome==Outcome.Playing&&InitialBoard.Audit(l).Pass;
        }
        static bool Wins(Level l,Move[] moves)
        {
            var s=RuleEngine.Start(l);
            foreach(var mv in moves){var t=RuleEngine.Play(l,s,mv);if(!t.Valid)return false;s=t.State;}
            return s.Outcome==Outcome.Win;
        }
        static string[] Mirror(string[] rows)=>rows.Select(r=>new string(r.Reverse().ToArray())).ToArray();
        static string Key(Level l)=>string.Concat(l.board)+"|"+string.Join(",",l.goals.Select(g=>g.item+g.count))+"|"+
            string.Join(",",l.rivalEvents.Select(e=>e.triggerTurn+"/"+e.countdown+"/"+string.Join(".",e.zone.Select(z=>z.row+":"+z.column))))+"|"+Sale(l);
        static string Sale(Level l)=>string.Join(";",(l.saleWaves??Array.Empty<SaleWave>()).Select(w=>w.turn+":"+string.Join(",",w.drops.Select(d=>"c"+d.column+d.items))));

        // Edited cells and parameters relative to the authored level (the smaller edit wins between equal levels).
        static int Edits(Level old,Level l)
        {
            int n=string.Concat(old.board).Zip(string.Concat(l.board),(p,q)=>p!=q?1:0).Sum();
            n+=Math.Abs(old.goals.Length-l.goals.Length);
            foreach(var g in l.goals){var o=old.goals.FirstOrDefault(y=>y.item==g.item);n+=o==null?1:Math.Abs(o.count-g.count)>0?1:0;}
            for(int k=0;k<Math.Min(old.rivalEvents.Length,l.rivalEvents.Length);k++)
            {
                var p=old.rivalEvents[k];var q=l.rivalEvents[k];
                if(p.triggerTurn!=q.triggerTurn)n++;if(p.countdown!=q.countdown)n++;
                if(!p.zone.Select(z=>z.row*100+z.column).SequenceEqual(q.zone.Select(z=>z.row*100+z.column)))n++;
            }
            if(Sale(old)!=Sale(l))n+=old.saleWaves.Length!=l.saleWaves.Length?2:1;
            return n;
        }
        static string Describe(Level old,Level l)
        {
            var o=string.Concat(old.board);var n=string.Concat(l.board);var parts=new List<string>();
            var cells=Enumerable.Range(0,o.Length).Where(i=>o[i]!=n[i]).Select(i=>"R"+(i/l.columns+1)+"C"+(i%l.columns+1)+" "+o[i]+"->"+n[i]).ToList();
            if(cells.Count>0)parts.Add("board "+string.Join(", ",cells));
            string G(Level v)=>string.Join("+",v.goals.Select(g=>g.item+g.count));
            if(G(old)!=G(l))parts.Add("goal "+G(old)+" -> "+G(l));
            for(int k=0;k<l.rivalEvents.Length;k++)
            {
                var p=old.rivalEvents[k];var q=l.rivalEvents[k];
                if(p.triggerTurn!=q.triggerTurn)parts.Add("rival "+(k+1)+" trigger "+p.triggerTurn+" -> "+q.triggerTurn);
                if(p.countdown!=q.countdown)parts.Add("rival "+(k+1)+" countdown "+p.countdown+" -> "+q.countdown);
                string Z(RivalEvent e)=>string.Join(" ",e.zone.Select(z=>z.row+","+z.column));
                if(Z(p)!=Z(q))parts.Add("rival "+(k+1)+" zone "+Z(p)+" -> "+Z(q));
            }
            if(Sale(old)!=Sale(l))parts.Add("sale "+Sale(old)+" -> "+Sale(l));
            return string.Join("; ",parts);
        }

        static void Set(object o,string key,object value)
        {
            var d=(List<KeyValuePair<string,object>>)o;int i=d.FindIndex(kv=>kv.Key==key);
            if(i>=0)d[i]=new KeyValuePair<string,object>(key,value);else d.Add(new KeyValuePair<string,object>(key,value));
        }
        static void Write(object x,Level l,V5Report r,DifficultyClass target,V5Intent intent,string what)
        {
            Set(x,"board",l.board.Cast<object>().ToList());
            var goal=new TimedJson.Obj();foreach(var g in l.goals)goal.Add(g.item,g.count);Set(x,"goal",goal);
            var ev=TimedJson.L(TimedJson.G(x,"rivalEvents"));
            for(int k=0;k<l.rivalEvents.Length;k++)
            {
                var e=l.rivalEvents[k];Set(ev[k],"triggerTurn",e.triggerTurn);Set(ev[k],"countdown",e.countdown);
                Set(ev[k],"zone",e.zone.Select(p=>(object)new List<object>{p.row,p.column}).ToList());
                if(e.altZone==null||e.altZone.Length==0){var d=(List<KeyValuePair<string,object>>)ev[k];d.RemoveAll(kv=>kv.Key=="altZone");}
            }
            Set(x,"expectedSolution",l.expectedSolution.Select(m=>(object)new List<object>{m.r1,m.c1,m.r2,m.c2}).ToList());
            var v=l.verification;
            Set(x,"verification",new TimedJson.Obj{{"states",v.states},{"winningTerminalStates",v.winningTerminalStates},{"minMoves",v.minMoves},
                {"validFirstMoves",v.validFirstMoves},{"winningStealCounts",v.winningStealCounts.Cast<object>().ToList()}});
            Set(x,"saleWaves",l.saleWaves.Select(w=>(object)new TimedJson.Obj{{"turn",w.turn},{"drops",w.drops.Select(d=>(object)new TimedJson.Obj{{"column",d.column},{"items",d.items}}).ToList()}}).ToList());
            if(TimedJson.G(x,"designIntent") is string di&&di.StartsWith("V5 "))Set(x,"designIntent",$"V5 {target} {intent}: "+V5Cli.Why(r));
            string note="FLASH SALE charge rebalance (22/12/2026): "+what+".";
            Set(x,"notes",TimedJson.G(x,"notes") is string n&&n.Length>0?n+" "+note:note);
            var m=TimedJson.G(x,"v5");
            Set(m,"difficulty",Math.Round(r.Difficulty,1));Set(m,"confidence",r.Confidence);
            Set(m,"quality",Math.Round(r.Quality,1));Set(m,"tension",Math.Round(r.Tension,1));
            Set(m,"landed",r.Waves.Select(w=>(object)Math.Round(w.LandedMean,2)).ToList());
        }
        static string F(double v)=>v.ToString("0.0",CultureInfo.InvariantCulture);
        static string P(double v)=>(100*v).ToString("0",CultureInfo.InvariantCulture)+"%";
    }
}
