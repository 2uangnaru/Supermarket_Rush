using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Tools
{
    // v5fill <catalog.json> <out.json> <classifier v5.0|v5.1|v5.2> [board=<id>:ROW/ROW/...] [ids=<id,id>]
    // INITIAL BOARD MUST BE FULL (ĐÃ DUYỆT 20/12/2026): every level of a V5 catalog that starts with empty cells gets them
    // filled. Each fill (every palette item per hole, no initial match, a valid move) is solved and re-evaluated with the
    // level's recorded intent, target and display, and is kept only when it
    //   - passes every V5 gate (fairness, FLASH SALE: every win restocked, no empty wave on a winning path, any timer expiry),
    //   - keeps the recorded measured class (difficulty and pacing stay where the progression put them),
    //   - loses at most 5 points of Casual and of Skilled bot win and at most half of the winning paths,
    //   - keeps the intent: tension within 15 points, quality at most 10 points lower.
    // The kept fill closest to the old three-axis report wins; a fill on which the old expected solution still wins in the
    // same number of moves is preferred and keeps that solution. When no direct fill is kept, the level is retuned: the
    // fill plus one swap of two cells (item counts unchanged) or one recolour, then two swaps; every extra cell changed
    // costs score, so the smallest edit wins. board= pins an owner-chosen fill (still fully checked, never retuned).
    // A level with no acceptable board is reported and left unchanged (regenerate it on its own).
    public static class V5Fill
    {
        public static int Run(string[] a)
        {
            V5Config.Classifier=a[3];
            var pins=a.Skip(4).Where(x=>x.StartsWith("board=")).Select(x=>x.Substring(6).Split(':')).ToDictionary(p=>int.Parse(p[0]),p=>p[1].Split('/'));
            var only=new HashSet<int>(a.Skip(4).Where(x=>x.StartsWith("ids=")).SelectMany(x=>x.Substring(4).Split(',')).Select(int.Parse));
            bool recheck=a.Contains("recheck");
            var root=TimedJson.Parse(File.ReadAllText(a[1]));var levels=TimedJson.LoadCanonical(a[1]);int failed=0,changed=0;
            var sw=Stopwatch.StartNew();
            // Board uniqueness, as v5build: no board (or its mirror) of another level of this catalog, of the catalog
            // given by unique= (the other levels' final boards, when levels are filled in separate runs) or of an
            // exclude= catalog (Scale never reuses a Production board).
            var owner=new Dictionary<string,int>();
            void Reserve(Level l){owner[BoardKey(l.board)]=l.id;owner[BoardKey(Mirror(l.board))]=l.id;}
            foreach(var l in levels)Reserve(l);
            foreach(var u in a.Skip(4).Where(s=>s.StartsWith("unique=")))foreach(var l in TimedJson.LoadCanonical(u.Substring(7)))Reserve(l);
            foreach(var ex in a.Skip(4).Where(s=>s.StartsWith("exclude=")))foreach(var l in TimedJson.LoadCanonical(ex.Substring(8))){owner[BoardKey(l.board)]=-1;owner[BoardKey(Mirror(l.board))]=-1;}
            foreach(var x in TimedJson.L(TimedJson.G(root,"levels")))
            {
                int id=TimedJson.I(TimedJson.G(x,"id"));var old=levels.First(y=>y.id==id);
                if(only.Count>0&&!only.Contains(id))continue;
                if(!recheck&&!pins.ContainsKey(id)&&InitialBoard.Audit(old).Pass)continue;
                var m=TimedJson.G(x,"v5");
                var intent=(V5Intent)Enum.Parse(typeof(V5Intent),(string)TimedJson.G(m,"intent"));
                var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),(string)TimedJson.G(m,"target"));
                int display=TimedJson.I(TimedJson.G(m,"display"));string measured=(string)TimedJson.G(m,"measured");
                var r0=LevelEvaluator.Evaluate(old,intent,target,display);
                bool pinned=pins.TryGetValue(id,out var pin);
                var boards=pinned?new List<string[]>{pin}:Fills(old);
                Level With(string[] rows){var l=TimedRivalDesigner.Clone(old);l.board=rows;return l;}
                var kept=new List<Kept>();var rejects=new Dictionary<string,int>();var seen=new HashSet<string>();int tried=0;
                void Reject(string why){rejects[why]=rejects.TryGetValue(why,out int n)?n+1:1;}
                void Try(IEnumerable<Level> list,int extra)
                {
                    foreach(var cand in list)
                    {
                        if(!seen.Add(Key(cand)))continue;tried++;
                        if(owner.TryGetValue(BoardKey(cand.board),out int o1)&&o1!=id||owner.TryGetValue(BoardKey(Mirror(cand.board)),out int o2)&&o2!=id){Reject("board used by another level");continue;}
                        var k=Check(old,cand,r0,intent,target,display,measured,Reject);
                        if(k==null)continue;
                        k.Score+=4*extra;k.Fill=Describe(old,k.Level)+(extra>0?" (retune: "+extra+" change(s) besides the holes)":"");
                        kept.Add(k);
                    }
                }
                Try(boards.Select(With),0);
                // Retune, smallest edits first: one rival timing step (trigger or countdown +-1) or one goal count +-1;
                // then one swap (stock unchanged) or one recolour; then two swaps (bounded, evenly sampled).
                if(kept.Count==0&&!pinned)Try(boards.SelectMany(b=>Timing(With(b))),1);
                if(kept.Count==0&&!pinned)Try(boards.SelectMany(b=>Edits(b,old.rows,old.columns)).Select(With),1);
                if(kept.Count==0&&!pinned&&recheck)Try(boards.SelectMany(b=>Edits(b,old.rows,old.columns)).Select(With).SelectMany(Timing),2);
                if(kept.Count==0&&!pinned)Try(boards.SelectMany(b=>Swaps(b,old.rows,old.columns)).SelectMany(b=>Swaps(b,old.rows,old.columns)).Where((b,i)=>i%7==0).Take(12000).Select(With),2);
                string head=$"#{display} L{id} {target} {intent} (measured {measured}): {tried} board(s) tried, {kept.Count} kept";
                if(kept.Count==0)
                {
                    failed++;Console.WriteLine(head+" -> NO BOARD, regenerate: "+string.Join(", ",rejects.OrderByDescending(k=>k.Value).Take(4).Select(k=>k.Key+" x"+k.Value)));
                    continue;
                }
                var best=kept.OrderBy(k=>k.Score).ThenBy(k=>string.Concat(k.Level.board),StringComparer.Ordinal).First();var rb=best.Report;
                Console.WriteLine(head+$" -> {best.Fill}{(best.OldSolution?", old solution kept":", new solution")}");
                Console.WriteLine($"    D {V5Cli.F(r0.Difficulty)} -> {V5Cli.F(rb.Difficulty)}, Q {V5Cli.F(r0.Quality)} -> {V5Cli.F(rb.Quality)}, T {V5Cli.F(r0.Tension)} -> {V5Cli.F(rb.Tension)}, "+
                    $"casual {V5Cli.P(r0.CasualWin)} -> {V5Cli.P(rb.CasualWin)}, skilled {V5Cli.P(r0.ExperiencedWin)} -> {V5Cli.P(rb.ExperiencedWin)}, min {r0.MinMoves} -> {rb.MinMoves}, "+
                    $"paths 10^{V5Cli.F(r0.PathDiversityLog10,"0.00")} -> 10^{V5Cli.F(rb.PathDiversityLog10,"0.00")}, first-move win {V5Cli.P(r0.WinningFirstMoveRatio)} -> {V5Cli.P(rb.WinningFirstMoveRatio)}"+
                    (rb.HasSale?", landed "+string.Join("/",rb.Waves.Select(w=>V5Cli.F(w.LandedMean)+" of "+w.Planned)):""));
                foreach(var row in best.Level.board)Console.WriteLine("    "+row);
                Write(x,best.Level,rb,target,intent,best.Fill,recheck);changed++;Reserve(best.Level);
            }
            File.WriteAllText(a[2],TimedJson.Stringify(root)+"\n");
            Console.WriteLine($"{changed} level(s) filled, {failed} without an acceptable board -> {a[2]} ({sw.ElapsedMilliseconds/1000}s)");
            return failed==0?0:1;
        }

        // v5patch <catalog.json> <out.json> <id> <ROW/ROW/...> [trigger=<t>] [countdown=<c>]: owner-approved retune of one
        // level of any canonical catalog (packs included): new board and first-event timing, re-solved by the C# solver
        // (expectedSolution, verification). The initial board must pass INITIAL BOARD MUST BE FULL.
        public static int Patch(string[] a)
        {
            var root=TimedJson.Parse(File.ReadAllText(a[1]));int id=int.Parse(a[3]);
            var x=TimedJson.L(TimedJson.G(root,"levels")).First(o=>TimedJson.I(TimedJson.G(o,"id"))==id);
            var l=TimedRivalDesigner.Clone(TimedJson.LoadCanonical(a[1]).First(y=>y.id==id));l.board=a[4].Split('/');
            var ev=TimedJson.L(TimedJson.G(x,"rivalEvents"));
            foreach(var kv in a.Skip(5).Select(s=>s.Split('=')))
            {
                int v=int.Parse(kv[1]);
                if(kv[0]=="trigger"){l.rivalEvents[0].triggerTurn=v;Set(ev[0],"triggerTurn",v);}
                else if(kv[0]=="countdown"){l.rivalEvents[0].countdown=v;Set(ev[0],"countdown",v);}
                else throw new ArgumentException(kv[0]);
            }
            var audit=InitialBoard.Audit(l);if(!audit.Pass){Console.WriteLine("L"+id+" initial board fails: "+audit);return 1;}
            var sol=Solver.Solve(l,null,500000);if(sol.MinMoves==null){Console.WriteLine("L"+id+" solver "+sol.Status);return 1;}
            l.expectedSolution=sol.Solution.ToArray();
            l.verification=new Verification{states=sol.States,winningTerminalStates=sol.WinningTerminalStates,minMoves=sol.MinMoves.Value,validFirstMoves=sol.ValidFirstMoves,winningStealCounts=sol.WinningStealCounts.ToArray()};
            Set(x,"board",l.board.Cast<object>().ToList());
            Set(x,"expectedSolution",l.expectedSolution.Select(m=>(object)new List<object>{m.r1,m.c1,m.r2,m.c2}).ToList());
            var vf=l.verification;
            Set(x,"verification",new TimedJson.Obj{{"states",vf.states},{"winningTerminalStates",vf.winningTerminalStates},{"minMoves",vf.minMoves},
                {"validFirstMoves",vf.validFirstMoves},{"winningStealCounts",vf.winningStealCounts.Cast<object>().ToList()}});
            File.WriteAllText(a[2],TimedJson.Stringify(root)+"\n");
            Console.WriteLine("L"+id+": "+audit+"; min "+sol.MinMoves+", states "+sol.States+", winning terminal "+sol.WinningTerminalStates+
                ", first moves "+sol.ValidFirstMoves+", steal counts "+string.Join(",",sol.WinningStealCounts));
            return 0;
        }

        // Refresh solver evidence after a rules change, keeping authored solutions whenever they still win.
        public static int Reverify(string[] a)
        {
            var root=TimedJson.Parse(File.ReadAllText(a[1]));
            var levels=TimedJson.LoadCanonical(a[1]);
            int failed=0;
            foreach(var x in TimedJson.L(TimedJson.G(root,"levels")))
            {
                var l=levels.First(y=>y.id==TimedJson.I(TimedJson.G(x,"id")));
                var sol=Solver.Solve(l,null,500000);
                if(sol.Status!="solvable"){Console.WriteLine("L"+l.id+": "+sol.Status);failed++;continue;}
                if(!Wins(l,l.expectedSolution))
                    Set(x,"expectedSolution",sol.Solution.Select(m=>(object)new List<object>{m.r1,m.c1,m.r2,m.c2}).ToList());
                var verification=TimedJson.G(x,"verification");
                if(verification==null){verification=new TimedJson.Obj();Set(x,"verification",verification);}
                Set(verification,"states",sol.States);Set(verification,"winningTerminalStates",sol.WinningTerminalStates);
                Set(verification,"minMoves",sol.MinMoves.Value);Set(verification,"validFirstMoves",sol.ValidFirstMoves);
                Set(verification,"winningStealCounts",sol.WinningStealCounts.Cast<object>().ToList());
                var m5=TimedJson.G(x,"v5");
                if(m5==null)continue;
                var target=(DifficultyClass)Enum.Parse(typeof(DifficultyClass),(string)TimedJson.G(m5,"target"));
                var intent=(V5Intent)Enum.Parse(typeof(V5Intent),(string)TimedJson.G(m5,"intent"));
                int display=TimedJson.I(TimedJson.G(m5,"display"));
                var r=LevelEvaluator.Evaluate(l,intent,target,display);
                if(!r.Pass){Console.WriteLine("L"+l.id+": "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));failed++;continue;}
                Set(m5,"difficulty",Math.Round(r.Difficulty,1));Set(m5,"confidence",r.Confidence);
                Set(m5,"quality",Math.Round(r.Quality,1));Set(m5,"tension",Math.Round(r.Tension,1));
                Set(m5,"landed",r.Waves.Select(w=>(object)Math.Round(w.LandedMean,2)).ToList());
            }
            File.WriteAllText(a[2],TimedJson.Stringify(root)+"\n");
            return failed==0?0:1;
        }

        sealed class Kept {public Level Level; public V5Report Report; public bool OldSolution; public double Score; public string Fill; }

        static Kept Check(Level old,Level cand,V5Report r0,V5Intent intent,DifficultyClass target,int display,string measured,Action<string> Reject)
        {
            var l=TimedRivalDesigner.Clone(cand);
            var audit=InitialBoard.Audit(l);if(!audit.Pass){Reject("initial board: "+audit);return null;}
            var sol=Solver.Solve(l,null,500000);if(sol.MinMoves==null){Reject("solver "+sol.Status);return null;}
            bool oldSol=Wins(l,old.expectedSolution)&&old.expectedSolution.Length==sol.MinMoves.Value;
            l.expectedSolution=oldSol?old.expectedSolution:sol.Solution.ToArray();
            l.verification=new Verification{states=sol.States,winningTerminalStates=sol.WinningTerminalStates,minMoves=sol.MinMoves.Value,validFirstMoves=sol.ValidFirstMoves,winningStealCounts=sol.WinningStealCounts.ToArray()};
            var r=LevelEvaluator.Evaluate(l,intent,target,display);
            if(!r.Pass){Reject("gate: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));return null;}
            if(r.Measured.ToString()!=measured){Reject("measured "+r.Measured+" != "+measured);return null;}
            if(display>=4&&(!r.AllWinsRefilled||r.EmptyWaveOnWinPath)){Reject("FLASH SALE gate");return null;}
            if(r.AnyTimingChecked&&(!r.AllWinsRefilledAnyTiming||!r.NoEmptyWaveAnyTiming)){Reject("FLASH SALE gate (any timer expiry)");return null;}
            double casualDrop=Math.Max(0,r0.CasualWin-r.CasualWin),skilledDrop=Math.Max(0,r0.ExperiencedWin-r.ExperiencedWin);
            if(casualDrop>.05||skilledDrop>.05){Reject("bot win drop");return null;}
            if(r.PathDiversityLog10<r0.PathDiversityLog10-Math.Log10(2)){Reject("winning paths halved");return null;}
            if(Math.Abs(r.Tension-r0.Tension)>15||r.Quality<r0.Quality-10){Reject("intent drift (tension/quality)");return null;}
            double score=Math.Abs(r.Difficulty-r0.Difficulty)+.3*Math.Abs(r.Quality-r0.Quality)+.3*Math.Abs(r.Tension-r0.Tension)
                +100*(casualDrop+skilledDrop)+3*Math.Abs((r.MinMoves??0)-(r0.MinMoves??0))+(oldSol?0:2);
            return new Kept{Level=l,Report=r,OldSolution=oldSol,Score=score};
        }

        static bool Wins(Level l,Move[] moves)
        {
            var s=RuleEngine.Start(l);
            foreach(var mv in moves){var t=RuleEngine.Play(l,s,mv);if(!t.Valid)return false;s=t.State;}
            return s.Outcome==Outcome.Win;
        }

        // Every assignment of a board item to each hole that never completes a match.
        static List<string[]> Fills(Level l)
        {
            var b=string.Concat(l.board).ToCharArray();var pal=b.Where(c=>c!='.').Distinct().OrderBy(c=>c).ToArray();
            var holes=Enumerable.Range(0,b.Length).Where(i=>b[i]=='.').ToArray();var list=new List<string[]>();
            void Go(int k)
            {
                if(k==holes.Length){list.Add(GenBoard.Rows((char[])b.Clone(),l.rows,l.columns));return;}
                foreach(var c in pal){b[holes[k]]=c;if(!RuleEngine.Matches(b,l.rows,l.columns).Contains(holes[k]))Go(k+1);}
                b[holes[k]]='.';
            }
            Go(0);return list;
        }

        // One swap of two different items (item counts, so the stock, unchanged), no initial match.
        static IEnumerable<string[]> Swaps(string[] rows,int R,int C)
        {
            var b=string.Concat(rows).ToCharArray();
            for(int i=0;i<b.Length;i++)for(int j=i+1;j<b.Length;j++)
            {
                if(b[i]==b[j])continue;var x=(char[])b.Clone();var t=x[i];x[i]=x[j];x[j]=t;
                if(RuleEngine.Matches(x,R,C).Length==0)yield return GenBoard.Rows(x,R,C);
            }
        }
        // One swap, or one recolour of a cell to another board item.
        static IEnumerable<string[]> Edits(string[] rows,int R,int C)
        {
            foreach(var s in Swaps(rows,R,C))yield return s;
            var b=string.Concat(rows).ToCharArray();var pal=b.Distinct().OrderBy(c=>c).ToArray();
            for(int i=0;i<b.Length;i++)foreach(var c in pal)
            {
                if(c==b[i])continue;var x=(char[])b.Clone();x[i]=c;
                if(RuleEngine.Matches(x,R,C).Length==0)yield return GenBoard.Rows(x,R,C);
            }
        }

        // Retune of the rival timing and of the list: one step on one value.
        static IEnumerable<Level> Timing(Level b)
        {
            for(int k=0;k<b.rivalEvents.Length;k++)foreach(int d in new[]{-1,1})
            {
                var e=b.rivalEvents[k];
                if(e.after<=0&&e.triggerTurn+d>=0){var l=TimedRivalDesigner.Clone(b);l.rivalEvents[k].triggerTurn+=d;yield return l;}
                if(e.countdown+d>=1){var l=TimedRivalDesigner.Clone(b);l.rivalEvents[k].countdown+=d;yield return l;}
            }
            for(int g=0;g<b.goals.Length;g++)foreach(int d in new[]{-1,1})
                if(b.goals[g].count+d>=1){var l=TimedRivalDesigner.Clone(b);l.goals[g].count+=d;yield return l;}
        }
        static string BoardKey(string[] rows)=>string.Concat(rows);
        static string[] Mirror(string[] rows)=>rows.Select(r=>new string(r.Reverse().ToArray())).ToArray();
        static string Key(Level l)=>string.Concat(l.board)+"|"+string.Join(",",l.rivalEvents.Select(e=>e.triggerTurn+"/"+e.countdown))+"|"+string.Join(",",l.goals.Select(g=>g.item+g.count));

        static string Describe(Level old,Level l)
        {
            var o=string.Concat(old.board);var n=string.Concat(l.board);var extra=new List<string>();
            for(int k=0;k<l.rivalEvents.Length;k++)
            {
                if(l.rivalEvents[k].triggerTurn!=old.rivalEvents[k].triggerTurn)extra.Add("rival "+(k+1)+" trigger "+old.rivalEvents[k].triggerTurn+"->"+l.rivalEvents[k].triggerTurn);
                if(l.rivalEvents[k].countdown!=old.rivalEvents[k].countdown)extra.Add("rival "+(k+1)+" countdown "+old.rivalEvents[k].countdown+"->"+l.rivalEvents[k].countdown);
            }
            for(int g=0;g<l.goals.Length;g++)if(l.goals[g].count!=old.goals[g].count)extra.Add("goal "+l.goals[g].item+" "+old.goals[g].count+"->"+l.goals[g].count);
            return string.Join(", ",Enumerable.Range(0,o.Length).Where(i=>o[i]!=n[i]).Select(i=>"R"+(i/l.columns+1)+"C"+(i%l.columns+1)+" "+(o[i]=='.'?"":o[i]+"->")+n[i]).Concat(extra));
        }

        static void Set(object o,string key,object value)
        {
            var d=(List<KeyValuePair<string,object>>)o;int i=d.FindIndex(kv=>kv.Key==key);
            if(i>=0)d[i]=new KeyValuePair<string,object>(key,value);else d.Add(new KeyValuePair<string,object>(key,value));
        }

        static void Write(object x,Level l,V5Report r,DifficultyClass target,V5Intent intent,string fill,bool recheck=false)
        {
            Set(x,"board",l.board.Cast<object>().ToList());
            var ev=TimedJson.L(TimedJson.G(x,"rivalEvents"));
            for(int k=0;k<l.rivalEvents.Length;k++){Set(ev[k],"triggerTurn",l.rivalEvents[k].triggerTurn);Set(ev[k],"countdown",l.rivalEvents[k].countdown);}
            var goal=TimedJson.G(x,"goal");foreach(var g in l.goals)Set(goal,g.item,g.count);
            Set(x,"expectedSolution",l.expectedSolution.Select(m=>(object)new List<object>{m.r1,m.c1,m.r2,m.c2}).ToList());
            var v=l.verification;
            Set(x,"verification",new TimedJson.Obj{{"states",v.states},{"winningTerminalStates",v.winningTerminalStates},{"minMoves",v.minMoves},
                {"validFirstMoves",v.validFirstMoves},{"winningStealCounts",v.winningStealCounts.Cast<object>().ToList()}});
            if(TimedJson.G(x,"designIntent") is string di&&di.StartsWith("V5 "))Set(x,"designIntent",$"V5 {target} {intent}: "+V5Cli.Why(r));
            string note=(recheck?"Rival retarget rebalance: ":"INITIAL BOARD MUST BE FULL (20/12/2026): ")+fill+".";
            Set(x,"notes",TimedJson.G(x,"notes") is string n&&n.Length>0?n+" "+note:note);
            var m=TimedJson.G(x,"v5");
            Set(m,"difficulty",Math.Round(r.Difficulty,1));Set(m,"confidence",r.Confidence);
            Set(m,"quality",Math.Round(r.Quality,1));Set(m,"tension",Math.Round(r.Tension,1));
            Set(m,"landed",r.Waves.Select(w=>(object)Math.Round(w.LandedMean,2)).ToList());
        }
    }
}
