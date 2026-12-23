using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Checks
{
    // Item Director (ĐỀ XUẤT 23/12/2026): products of future levels without a schedule by hand. Proven on a real generated
    // continuation (levels 31-50 of the default run), on lines of 100, 500 and 1,000 levels, one level at a time, and with a larger product library.
    public static class ItemDirectorChecks
    {
        public static int Run(LevelCatalog journey,CatalogMeta journeyMeta,Action<string> log)
        {
            int n=0;void Check(bool ok,string what){n++;if(!ok)throw new InvalidOperationException("Item Director: "+what);}
            bool Throws(Action a){try{a();return false;}catch(ArgumentException){return true;}}
            string Show(ItemDirection d)=>string.Join(" ",d.Picks.Select(p=>p.Display+":"+p.Pool+(p.Introduced=='\0'?"":"+"+p.Introduced)+"/"+string.Concat(p.Map.OrderBy(x=>x.Key).Select(x=>x.Key+""+x.Value))));
            string classifier=V5Config.Classifier;V5Config.Classifier="v5.2";
            try
            {
            // 1. Library: the release sets hold every product once, every pair is measured.
            Check(string.Concat(ItemCatalog.Sets.Select(s=>s.Items))==RuleEngine.Items,"release sets list every product once, in registry order");
            foreach(var a in RuleEngine.Items)foreach(var b in RuleEngine.Items)Check(ItemCatalog.Confusion(a,b)>=0,"pair "+a+b+" measured");
            // 2. History is the approved line, read only.
            List<(Level level,int display,DifficultyClass cls)> Line(LevelCatalog c,CatalogMeta m)=>c.levels.Select(l=>{var x=m.For(l.id);return (l,x.display,(DifficultyClass)Enum.Parse(typeof(DifficultyClass),x.measured));}).OrderBy(x=>x.Item2).ToList();
            List<ItemLevel> See(IEnumerable<(Level level,int display,DifficultyClass cls)> x)=>x.Select(q=>ItemLevel.From(q.level,q.display,q.cls)).ToList();
            var run=Line(journey,journeyMeta);var approved=run.Take(JourneyChecks.Scheduled).ToList();var history=See(approved);int last=approved.Count;
            string Print(IEnumerable<Level> x)=>string.Join("|",x.Select(l=>string.Concat(l.board)+string.Concat(l.goals.Select(g=>g.item+g.count))));
            string before=Print(journey.levels);
            // 3. The generated continuation: every gate, the progression laws across the seam, the product laws, one mapping.
            var made=run.Skip(JourneyChecks.Scheduled).ToList();
            Check(made.Count>=20&&made[0].display==last+1&&made.Select((x,i)=>x.display==last+1+i).All(x=>x),"continuation starts right after the approved line");
            var line=history.Concat(See(made)).ToList();var laws=ItemDirector.Audit(line,last+1,out var stats);
            Check(laws.Count==0,"continuation: "+string.Join("; ",laws));
            Check(stats.Shown==RuleEngine.Items.Length,"all "+RuleEngine.Items.Length+" products in use, shown "+stats.Shown);
            var entries=new List<ProgressionEntry>();
            foreach(var (l,display,cls) in approved.Concat(made))
            {
                var m=journeyMeta.For(l.id);var intent=(V5Intent)Enum.Parse(typeof(V5Intent),m.intent);string at="#"+display+" L"+l.id+" ";
                var issues=ItemDirector.MappingIssues(l);Check(issues.Count==0,at+string.Join("; ",issues));
                var r=LevelEvaluator.Evaluate(l,intent,cls,display,120000,false);
                entries.Add(new ProgressionEntry{Display=display,Level=l,Report=r,Intent=intent,Target=cls,Mechanics=ProgressionV5.Mechanics(l)});
                if(display<=last)continue;
                RuleEngine.Validate(l);Check(InitialBoard.Audit(l).Pass,at+"starts full, stable and playable");
                Check(r.Complete&&r.Solver=="solvable"&&r.Pass,at+"passes every gate: "+string.Join("; ",r.HardFails.Concat(r.IntentFails)));
                Check(r.Measured==cls&&Math.Abs(r.Difficulty-m.difficulty)<.051,at+"measured "+r.Measured+" "+r.Difficulty.ToString("0.0")+" as recorded");
                var ch=Chapter.Of(display);int t=(int)cls;var c=r.Charge;
                Check(c.ExpectedMoves>=ch.Moves[t][0]&&c.ExpectedMoves<=ch.Moves[t][1]&&c.DecisionMoves>=ch.Decision[t]&&c.PostSaleMoves>=ch.PostSale[t]&&c.DeadlockRate<=ch.Dead[t],at+"inside the depth window of its chapter");
                var s=RuleEngine.Start(l);foreach(var mv in l.expectedSolution)s=RuleEngine.Play(l,s,mv).State;Check(s.Outcome==Outcome.Win,at+"expected solution wins");
                foreach(var o in entries.Where(o=>o.Display>3&&o.Display<display))Check(JourneyPlanner.BoardOverlap(l,o.Level)<=JourneyPlanner.NearCopy,at+"is a variation of #"+o.Display);
            }
            var pr=ProgressionV5.Evaluate("continuation",entries);Check(pr.Hard.Count==0,"progression laws over 1-"+entries.Count+": "+string.Join("; ",pr.Hard));
            // 4. Same input and seed, same products: the committed levels are what the director chooses today.
            var again=ItemDirector.Direct(history,See(made));
            Check(again.Violations.Count==0&&again.Picks.Select(p=>p.Pool).SequenceEqual(made.Select(x=>new string(ItemPlanner.Items(x.level).OrderBy(c=>RuleEngine.Items.IndexOf(c)).ToArray()))),"committed products reproduce from seed 1");
            // Another seed renames the same puzzles differently, and lawfully; the solver and the evaluation do not notice.
            var other=ItemDirector.Apply(history,made,new ItemPolicy{Seed=2},out var d2);
            Check(Show(d2)!=Show(again)&&ItemDirector.Audit(history.Concat(See(other.Select((l,i)=>(l,made[i].display,made[i].cls)))).ToList(),last+1,out _).Count==0,"seed 2 gives another lawful line");
            // Whatever names the puzzles arrive with, seed 1 gives them the committed ones back, cell by cell.
            var back=ItemDirector.Apply(history,other.Select((l,i)=>(l,made[i].display,made[i].cls)).ToList(),new ItemPolicy{Seed=1},out _);
            for(int i=0;i<made.Count;i++)Check(back[i].board.SequenceEqual(made[i].level.board)&&back[i].goals.Select(g=>g.item).SequenceEqual(made[i].level.goals.Select(g=>g.item)),"#"+made[i].display+" depends on the puzzle and the seed only, not on its old names");
            foreach(int i in new[]{0,made.Count/2,made.Count-1})
            {
                var s0=Solver.Solve(made[i].level);var s1=Solver.Solve(other[i]);
                Check(s0.Status==s1.Status&&s0.States==s1.States&&s0.MinMoves==s1.MinMoves&&s0.WinningTerminalStates==s1.WinningTerminalStates,"#"+made[i].display+" solves identically under other products");
                var m=journeyMeta.For(made[i].level.id);var r=LevelEvaluator.Evaluate(other[i],(V5Intent)Enum.Parse(typeof(V5Intent),m.intent),made[i].cls,made[i].display,120000,false);
                Check(r.Pass&&r.Measured==made[i].cls&&Math.Abs(r.Difficulty-m.difficulty)<.051,"#"+made[i].display+" keeps its measured difficulty under other products");
            }
            // 5. Scale: 100, 500, 1,000 levels, lawful; a longer line never changes an earlier choice (the last four levels of a
            // batch have no debut because their return window is not known yet).
            var puzzles=approved.Concat(made).Where(x=>RuleEngine.HasSale(x.level)).Select(x=>(x.level,x.cls)).ToList();
            var big=ItemDirector.ScaleLine(last+1,1000,1,puzzles);Check(big.Count==1000-last&&big.All(x=>x.level.goals.Length>0),"1,000-level line planned");
            var seen=See(big);string longest="";
            foreach(int to in new[]{1000,500,100})
            {
                var part=seen.Take(to-last).ToList();var d=ItemDirector.Direct(history,part);Check(d.Violations.Count==0,to+": "+string.Join("; ",d.Violations));
                var full=new List<ItemLevel>(history);for(int i=0;i<part.Count;i++)full.Add(ItemLevel.From(ItemPlanner.Relabel(big[i].level,d.Picks[i].Map),part[i].Display,part[i].Class));
                var bad=ItemDirector.Audit(full,last+1,out var s);
                Check(bad.Count==0,to+" levels: "+string.Join("; ",bad.Take(5)));Check(s.Shown==RuleEngine.Items.Length&&s.LongestAbsence<=s.MaxAbsence&&s.Balance>=.5,to+" levels use the whole library evenly ("+s.Balance.ToString("0.00")+")");
                Check(s.SamePoolWithin10<=to/50,to+" levels: sets back within ten levels "+s.SamePoolWithin10);
                if(to==1000)longest=Show(d);else Check(longest.StartsWith(Show(new ItemDirection{Picks=d.Picks.Take(d.Picks.Count-4).ToList()})),to+" levels are the start of the 1,000-level line");
            }
            // 6. One level at a time (Level Tool): each choice only sees the levels before it.
            var walk=new List<ItemLevel>(history);
            for(int i=0;i<60;i++){var l=ItemDirector.One(walk,big[i].level,big[i].display,big[i].cls,3,out _);walk.Add(ItemLevel.From(l,big[i].display,big[i].cls));}
            var alone=ItemDirector.Audit(walk,last+1,out _);Check(alone.Count==0,"one level at a time: "+string.Join("; ",alone));
            // 7. A future set of six products needs only a larger library. They arrive one by one after the older sets.
            const string extra="123456";var lib=ItemLibrary.Default;var wide=new ItemLibrary{Items=lib.Items+extra,Base=lib.Base,Sets=lib.Sets.Concat(new[]{extra}).ToArray(),
                Confusion=(a,b)=>a==b?1:extra.IndexOf(a)<0&&extra.IndexOf(b)<0?lib.Confusion(a,b):(a=='1'&&b=='T')||(a=='T'&&b=='1')||(a=='2'&&b=='3')||(a=='3'&&b=='2')?.7:.15,
                WarningContrast=c=>extra.IndexOf(c)<0?lib.WarningContrast(c):c=='4'?10:90,Name=c=>extra.IndexOf(c)<0?lib.Name(c):"New "+c};
            var w=ItemDirector.Direct(history,seen.Take(170).ToList(),null,wide);Check(w.Violations.Count==0&&w.Waiting=="","18 products all shown, waiting '"+w.Waiting+"'");
            var wideLine=new List<ItemLevel>(history);
            for(int i=0;i<w.Picks.Count;i++){var x=seen[i];wideLine.Add(new ItemLevel{Display=x.Display,Class=x.Class,Mechanics=x.Mechanics,Rival=x.Rival,Goal=x.Goal,Opening=x.Opening,Zone=x.Zone,Palette=string.Concat(x.Palette.Select(c=>w.Picks[i].Map[c]))});}
            var wideLaws=ItemDirector.Audit(wideLine,last+1,out _,null,wide);Check(wideLaws.Count==0,"18 products: "+string.Join("; ",wideLaws.Take(5)));
            Check(w.Intro.Count(x=>extra.IndexOf(x.Key)>=0)==6&&w.Intro.Where(x=>extra.IndexOf(x.Key)>=0).Min(x=>x.Value)>w.Intro.Where(x=>extra.IndexOf(x.Key)<0).Max(x=>x.Value),"a new set opens after the older ones");
            // 8. The laws and the mapping audit really catch mistakes.
            bool Caught(int at,string pool,string law){var bad=line.ToList();var o=bad[at];bad[at]=new ItemLevel{Display=o.Display,Class=o.Class,Mechanics=o.Mechanics,Rival=o.Rival,Goal=o.Goal,Opening=o.Opening,Zone=o.Zone,Palette=pool};return ItemDirector.Audit(bad,last+1,out _).Any(v=>v.IndexOf(law,StringComparison.Ordinal)>=0);}
            int any=last+6;Check(Caught(any,"CBTM","look alike"),"look-alike pair caught");Check(Caught(any,line[any-1].Palette,"same products"),"repeated set caught");
            Check(ItemDirector.Audit(line.Select(x=>x.Display>last&&x.Palette.IndexOf('T')>=0?new ItemLevel{Display=x.Display,Class=x.Class,Mechanics=x.Mechanics,Goal=x.Goal,Opening=x.Opening,Zone=x.Zone,Palette=x.Palette.Replace("T","")}:x).ToList(),last+1,out _).Any(v=>v.Contains("absent")),"vanished product caught");
            var good=made.First(x=>x.level.rivalEvents.Length>0).level;char off=RuleEngine.Items.First(c=>ItemPlanner.Items(good).IndexOf(c)<0),two=ItemPlanner.Items(good)[1],one=ItemPlanner.Items(good)[0];
            Level Same()=>ItemPlanner.Relabel(good,new Dictionary<char,char>());
            var broken=Same();broken.goals[0].item=off.ToString();Check(ItemDirector.MappingIssues(broken).Count>0,"list product missing from the level caught");
            broken=Same();broken.rivalEvents[0].target=off.ToString();Check(ItemDirector.MappingIssues(broken).Count>0&&ItemDirector.RenameIssues(good,broken).Count>0,"stray Rival target caught");
            broken=Same();broken.saleWaves[0].drops[0].items=new string(broken.saleWaves[0].drops[0].items.Select(c=>off).ToArray());Check(ItemDirector.RenameIssues(good,broken).Count>0,"FLASH SALE under another name caught");
            Check(ItemDirector.RenameIssues(good,Same()).Count==0,"unchanged level has no rename issue");
            Check(Throws(()=>ItemPlanner.Relabel(good,new Dictionary<char,char>{{one,two}})),"a rename cannot merge two products");
            Check(Throws(()=>ItemDirector.Direct(history,history.Skip(20).ToList())),"approved levels cannot be allocated again");
            Check(Print(journey.levels)==before,"approved levels untouched");
            log?.Invoke("Item Director PASS: "+n+" checks, continuation "+made[0].display+"-"+made[made.Count-1].display+" new "+string.Join(" ",again.Intro.Select(x=>x.Key+"#"+x.Value))+", longest absence "+stats.LongestAbsence+", 1,000 levels lawful");
            }
            finally{V5Config.Classifier=classifier;}
            return n;
        }
    }
}
