using System;
using System.Collections.Generic;
using System.Linq;
using SupermarketRush.Core;
using SupermarketRush.Core.Generation;

namespace SupermarketRush.Checks
{
    // Fresh Market items (ĐỀ XUẤT 22/12/2026): stable registry and visuals, renaming items leaves every rule outcome
    // unchanged, the planner is deterministic, and each progression line shows exactly its chosen schedule: an item
    // appears first where planned, as a Shopping List item with an opening match, comes back twice in the next four
    // levels, never sits beside its look-alike, never appears unfamiliar on a Hard level, and FLASH SALE never stocks an
    // item the player has not met. Levels 1-3 and Production Level 5 keep their items.
    public static class ItemChecks
    {
        public static int Run(IEnumerable<(string name,List<(Level level,int display,DifficultyClass cls)> line,ItemSchedule schedule)> lines,
            LevelCatalog palettePack,Action<string> log)
        {
            int n=0;void Check(bool ok,string what){n++;if(!ok)throw new InvalidOperationException("Fresh Market items: "+what);}
            // 1. Registry: append-only chars, stable visual ids, the six originals untouched.
            Check(RuleEngine.Items=="TMCELSGRFDBO","item chars append-only (TMCELS + GRFDBO)");
            Check(ItemCatalog.All.Select(i=>i.Id).SequenceEqual(RuleEngine.Items),"catalog order = RuleEngine.Items");
            for(int i=0;i<ItemCatalog.All.Length;i++)
            {
                var it=ItemCatalog.All[i];
                Check(it.Visual=="ITEM_"+(i+1).ToString("00"),it.Id+" visual id stable");
                Check(it.FreshMarket==(i>=6),it.Id+" Fresh Market flag");
                Check(!string.IsNullOrEmpty(it.Name)&&!string.IsNullOrEmpty(it.Vietnamese)&&it.WarningContrast>0,it.Id+" names and contrast");
            }
            Check(ItemCatalog.Base=="TMCE"&&ItemCatalog.Fresh=="GRFDBO"&&GenBoard.Pal==RuleEngine.Items,"base set, fresh set, generator palette");
            // 2. Look-alike table: every pair known, symmetric, in [0,1]; the base set is clean; the known twins are flagged.
            foreach(var a in RuleEngine.Items)foreach(var b in RuleEngine.Items)
            {
                if(a==b){Check(ItemCatalog.Confusion(a,b)==1&&!ItemCatalog.Compatible(a,b),"an item is its own twin");continue;}
                double c=ItemCatalog.Confusion(a,b);
                Check(c>=0&&c<=1&&c==ItemCatalog.Confusion(b,a),"confusion "+a+b+" symmetric in [0,1]");
            }
            Check(ItemCatalog.WorstPair(ItemCatalog.Base)<=ItemCatalog.ConfusionMax,"base set has no look-alike pair");
            foreach(var (a,b) in new[]{('C','B'),('E','D'),('M','F'),('L','O')})Check(!ItemCatalog.Compatible(a,b),"twin "+a+b+" kept apart");
            bool threw=false;try{ItemCatalog.Get('X');}catch(Exception){threw=true;}Check(threw,"unknown item rejected");
            // 3. Renaming is invisible to the rules: solver, state count and first moves identical on sample levels.
            var twins=new Dictionary<char,char>{{'T','R'},{'M','F'},{'C','B'},{'E','D'}};
            var samples=lines.SelectMany(x=>x.line).Select(x=>x.level).Where(l=>RuleEngine.HasSale(l)&&(l.rivalEvents?.Length??0)>0).Take(3).ToList();
            foreach(var l in samples)
            {
                var back=l.board.ToArray();
                var r=ItemPlanner.Relabel(l,twins);
                Check(l.board.SequenceEqual(back),"L"+l.id+" relabel leaves the source level");
                Check(ItemPlanner.Items(r)==new string(ItemPlanner.Items(l).Select(c=>twins.TryGetValue(c,out var y)?y:c).OrderBy(c=>c).ToArray()),"L"+l.id+" relabel renames every item");
                foreach(var g in r.goals)Check(RuleEngine.Items.IndexOf(g.item[0])>=0,"goal item");
                foreach(var e in r.rivalEvents??new RivalEvent[0])Check(string.IsNullOrEmpty(e.target)||e.target.All(c=>!twins.ContainsKey(c)),"L"+l.id+" rival target renamed");
                foreach(var w in r.saleWaves??new SaleWave[0])foreach(var d in w.drops)Check(d.items.All(c=>!twins.ContainsKey(c)),"L"+l.id+" sale stock renamed");
                var s0=Solver.Solve(l);var s1=Solver.Solve(r);
                Check(s0.Status==s1.Status&&s0.States==s1.States&&s0.MinMoves==s1.MinMoves&&s0.ValidFirstMoves==s1.ValidFirstMoves&&
                    s0.WinningTerminalStates==s1.WinningTerminalStates,"L"+l.id+" renamed level solves identically");
                // Saved attempts store the level id and the moves (AttemptReplay), not items: the same moves replay to the
                // same outcome on the renamed level, so a resume made before the rename stays valid.
                var a0=RuleEngine.Start(l);var a1=RuleEngine.Start(r);
                foreach(var mv in s0.Solution??new Move[0])
                {
                    var p0=RuleEngine.Play(l,a0,mv);var p1=RuleEngine.Play(r,a1,mv);
                    Check(p0.Valid==p1.Valid&&p0.State.Outcome==p1.State.Outcome&&p0.Frames.Count==p1.Frames.Count,"L"+l.id+" saved moves replay identically");
                    a0=p0.State;a1=p1.State;
                }
                Check(a0.Outcome==a1.Outcome,"L"+l.id+" replay outcome");
            }
            var pm=ItemPlanner.PaletteMap("TMEO");
            Check(pm['T']=='T'&&pm['M']=='M'&&pm['C']=='E'&&pm['E']=='O',"generator slot items map palette colours in order");
            threw=false;try{ItemPlanner.PaletteMap("TTEO");}catch(ArgumentException){threw=true;}Check(threw,"duplicate slot items rejected");
            // 4. The planner is deterministic (seeded search on a palette-only catalog).
            var pal=palettePack.levels.Take(24).Select((l,i)=>(l,i+1,DifficultyClass.Easy,"")).ToList();
            var beats=ItemPlanner.Beats(pal.Select(x=>(x.l,x.Item2,x.Item3,x.Item4)));
            var b1=ItemPlanner.Best(beats,"balanced",150,3);var b2=ItemPlanner.Best(beats,"balanced",150,3);
            Check(b1.Schedule.ToString()==b2.Schedule.ToString()&&b1.Plans.Select(p=>p.Pool).SequenceEqual(b2.Plans.Select(p=>p.Pool)),"planner deterministic");
            Check(b1.Violations.Count==0,"planner best schedule has no violation: "+string.Join("; ",b1.Violations));
            // 5. Each line follows its schedule.
            int levels=0;
            foreach(var (name,line,schedule) in lines)
            {
                var exp=ItemCatalog.Fresh.ToDictionary(c=>c,c=>0);var seen=new Dictionary<char,int>();
                var ordered=line.OrderBy(x=>x.display).ToList();
                foreach(var (l,display,cls) in ordered)
                {
                    string id=name+" #"+display+" L"+l.id;levels++;var items=ItemPlanner.Items(l);
                    Check(items.All(c=>RuleEngine.Items.IndexOf(c)>=0),id+" known items");
                    Check(items.Length==ItemCatalog.Base.Length,id+" keeps "+ItemCatalog.Base.Length+" item kinds ("+items+")");
                    string onBoard=new string(string.Concat(l.board).Where(c=>c!='.').Distinct().ToArray());
                    foreach(var g in l.goals)Check(onBoard.IndexOf(g.item[0])>=0||(l.saleWaves??new SaleWave[0]).Any(w=>w.drops.Any(d=>d.items.IndexOf(g.item[0])>=0)),id+" goal "+g.item+" stocked");
                    foreach(var e in l.rivalEvents??new RivalEvent[0])Check(string.IsNullOrEmpty(e.target)||e.target.All(c=>items.IndexOf(c)>=0),id+" rival target in the level");
                    Check(ItemCatalog.WorstPair(items)<=ItemCatalog.ConfusionMax,id+" no look-alike pair ("+items+")");
                    if(ItemPlanner.Untouched(l.id))Check(items.All(c=>ItemCatalog.Base.IndexOf(c)>=0),id+" approved level keeps its items");
                    if(l.id==505)Check(items.IndexOf('C')>=0&&items.IndexOf('M')>=0,id+" FLASH SALE example keeps cheese and milk");
                    char intro=schedule.IntroAt(display);
                    foreach(var c in items.Where(c=>ItemCatalog.Fresh.IndexOf(c)>=0))
                    {
                        if(!seen.ContainsKey(c))
                        {
                            seen[c]=display;
                            Check(intro==c,id+" "+ItemCatalog.Get(c).Name+" first shown at #"+display+", planned "+schedule);
                            Check(l.goals.Any(g=>g.item[0]==c),id+" new "+ItemCatalog.Get(c).Name+" is a Shopping List item");
                            Check(ItemPlanner.Opening(l,c),id+" new "+ItemCatalog.Get(c).Name+" has an opening match");
                            Check(cls<DifficultyClass.Hard,id+" new item not on a Hard level");
                            if(ItemCatalog.Get(c).WarningContrast<ItemCatalog.WarningContrastMin)Check((l.rivalEvents?.Length??0)==0,id+" low-contrast item first shown without Rival");
                        }
                        else if(cls>=DifficultyClass.Hard)Check(exp[c]>=ItemPlanner.Familiar,id+" "+ItemCatalog.Get(c).Name+" familiar before a Hard level");
                    }
                    Check(items.Count(c=>ItemCatalog.Fresh.IndexOf(c)>=0&&c!=intro&&exp[c]<ItemPlanner.Familiar)<=ItemPlanner.MaxUnfamiliar,id+" at most one unfamiliar item");
                    if(intro!='\0')Check(items.IndexOf(intro)>=0,id+" planned item "+intro+" shown");
                    foreach(var c in items.Where(c=>ItemCatalog.Fresh.IndexOf(c)>=0))exp[c]++;
                }
                foreach(var x in schedule.Intro)
                {
                    var next=ordered.Where(o=>o.display>x.Value&&o.display<=x.Value+ItemPlanner.Maintain).ToList();
                    if(next.Count==ItemPlanner.Maintain)Check(next.Count(o=>ItemPlanner.Items(o.level).IndexOf(x.Key)>=0)>=2,name+" "+x.Key+" reappears twice within four levels");
                }
                Check(seen.Count==schedule.Intro.Count&&ItemCatalog.Fresh.Where(c=>schedule.Intro.All(x=>x.Key!=c)).All(c=>!seen.ContainsKey(c)),name+" shows exactly the scheduled items");
            }
            log?.Invoke("Fresh Market item checks PASS: "+n+" checks, "+levels+" levels, "+samples.Count+" renamed levels solved identically");
            return n;
        }

        public static List<(Level,int,DifficultyClass)> Line(params (LevelCatalog catalog,CatalogMeta meta)[] parts)
        {
            var list=new List<(Level,int,DifficultyClass)>();
            foreach(var (catalog,meta) in parts)foreach(var l in catalog.levels)
            {
                var m=meta.For(l.id);if(m==null)continue;
                list.Add((l,m.display,(DifficultyClass)Enum.Parse(typeof(DifficultyClass),m.measured)));
            }
            return list;
        }
    }
}
