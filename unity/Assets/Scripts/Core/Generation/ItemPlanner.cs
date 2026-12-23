using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SupermarketRush.Core.Generation
{
    // Fresh Market item schedule (ĐỀ XUẤT 22/12/2026). The rules are blind to item identity, so a level can show other
    // products by renaming its items consistently (board, Shopping List, Rival target, FLASH SALE stock): solver result,
    // difficulty and every strategy figure stay the same (ItemChecks). What changes is what the player sees, so the
    // schedule is chosen on perception: first exposure on a calm beat, never with a new mechanic or a peak, one new
    // item at a time, guaranteed reappearance, familiar items kept as anchors, no look-alike pair in one level.
    public sealed class ItemBeat
    {
        public int Display,Id; public DifficultyClass Class; public string Intent=""; public Level Level;
        public string Items="";                               // distinct items in the level data
        public List<string> Firsts=new List<string>();        // player-visible mechanics met for the first time here
        public string Signature="";                           // gameplay shape, for repetition between neighbours
        public bool Rival=>Level.rivalEvents!=null&&Level.rivalEvents.Length>0;
    }

    public sealed class ItemSchedule
    {
        public string Name="",Philosophy="";
        public List<KeyValuePair<char,int>> Intro=new List<KeyValuePair<char,int>>();   // item, display of first exposure
        public char IntroAt(int display){foreach(var x in Intro)if(x.Value==display)return x.Key;return '\0';}
        public override string ToString()=>Intro.Count==0?"(none)":string.Join(", ",Intro.Select(x=>ItemCatalog.Get(x.Key).Vietnamese+" #"+x.Value));
    }

    public sealed class PoolPlan
    {
        public int Display,Id; public string From="",Pool=""; public Dictionary<char,char> Map=new Dictionary<char,char>();
        public char Introduced; public string Unfamiliar=""; public double WorstPair;
        public bool IntroInList,IntroOpening; public double IntroZoneShare;
        public string MapText=>string.Join(",",Map.Where(kv=>kv.Key!=kv.Value).OrderBy(kv=>kv.Key).Select(kv=>kv.Key+"="+kv.Value));
    }

    public sealed class ScheduleReport
    {
        public ItemSchedule Schedule; public List<PoolPlan> Plans=new List<PoolPlan>(); public List<string> Violations=new List<string>();
        public int Introduced,FirstNew,LearningOverload,IntroOnNormal,LongestStale,RepeatPairs,AfterPeakIntros,NoveltyDebt,ExposureDebt;
        public double TwinRisk,IntroZone;
        public double MeanJaccard,FreshShare,WorstPair,Score;
        public Dictionary<char,int> Exposures=new Dictionary<char,int>();
        public Dictionary<char,int> ReappearWithin4=new Dictionary<char,int>();
    }

    public static class ItemPlanner
    {
        // Items whose identity checks and documents rely on (level id -> items kept, "*" = level untouched): Levels 1-3 are
        // the approved opening (AGENTS.md: không đổi); Production Level 5 is the FLASH SALE energy example ("hoàn tất phô
        // mai", "còn thiếu năm hộp sữa", GeneratorV5Checks and the Play Mode smoke).
        public static readonly Dictionary<int,string> Pinned=new Dictionary<int,string>{{1,"*"},{2,"*"},{3,"*"},{505,"CM"}};
        public static bool Untouched(int id)=>Pinned.TryGetValue(id,out var p)&&p=="*";
        // Mechanics a player learns; meeting one of these for the first time is a learning beat, not a place for a new item.
        static readonly string[] Mechanics={"rival","sale","two-waves","timed-rival","two-rivals","adaptive-zone","sale-rescue","class-Normal","class-Hard","class-SuperHard"};
        public const int MaxFresh=2, MaxUnfamiliar=1, Familiar=2, Reinforce=3, Maintain=4;

        // Chosen schedules (v5items compare, 22/12/2026; seed 1, 4000 samples, best of four seeds). Production 1-20 has room
        // for four items: grapes need two calm levels without Rival after their first one (warning-tint contrast) and
        // Production has none in a row; banana would take the place of cheese, the closest look-alike pair (0.88).
        // The V5.2 line (Balanced 1-20 + Scale 21-50) shows all six, five of them inside the 30 levels without a new rule.
        public static ItemSchedule ProductionV5=>Make("production-v5",('O',6),('F',9),('D',14),('R',18));
        public static ItemSchedule LineV52=>Make("v5.2-line",('G',14),('R',25),('D',31),('B',35),('F',40),('O',45));
        static ItemSchedule Make(string name,params (char item,int display)[] intro)
        {
            var s=new ItemSchedule{Name=name,Philosophy="balanced"};
            foreach(var (item,display) in intro)s.Intro.Add(new KeyValuePair<char,int>(item,display));
            return s;
        }

        public static List<ItemBeat> Beats(IEnumerable<(Level level,int display,DifficultyClass cls,string intent)> ordered)
        {
            var seen=new HashSet<string>();var beats=new List<ItemBeat>();
            foreach(var (l,display,cls,intent) in ordered.OrderBy(x=>x.display))
            {
                var b=new ItemBeat{Display=display,Id=l.id,Class=cls,Intent=intent??"",Level=l,Items=Items(l)};
                var ev=l.rivalEvents??new RivalEvent[0];int waves=l.saleWaves?.Length??0;
                void First(string k,bool on){if(on&&seen.Add(k))b.Firsts.Add(k);}
                First("rival",ev.Length>0);First("sale",waves>0);First("two-waves",waves>=2);First("timed-rival",ev.Any(RuleEngine.IsTimed));
                First("two-rivals",ev.Length>=2);First("adaptive-zone",ev.Any(e=>!string.IsNullOrEmpty(e.zoneMode)&&e.zoneMode!=ZoneMode.Fixed));
                First("sale-rescue",!string.IsNullOrEmpty(l.saleRescue));
                First("class-Normal",cls>=DifficultyClass.Normal);First("class-Hard",cls>=DifficultyClass.Hard);First("class-SuperHard",cls==DifficultyClass.SuperHard);
                b.Signature=ev.Length+(ev.Any(RuleEngine.IsTimed)?"T":"t")+"/"+waves+"/"+cls;
                beats.Add(b);
            }
            return beats;
        }

        public static string Items(Level l)
        {
            var s=new SortedSet<char>(string.Concat(l.board).Where(c=>c!='.'));
            foreach(var g in l.goals??new Goal[0])s.Add(g.item[0]);
            foreach(var w in l.saleWaves??new SaleWave[0])foreach(var d in w.drops??new SaleDrop[0])foreach(var c in d.items)s.Add(c);
            return new string(s.ToArray());
        }

        static bool LearningBeat(ItemBeat b)=>b.Firsts.Any(f=>Mechanics.Contains(f));
        // A new rule to learn (not a first level of a harder class: the calm level after a peak is a good place for an item).
        static bool RuleBeat(ItemBeat b)=>b.Firsts.Any(f=>Mechanics.Contains(f)&&!f.StartsWith("class-"));
        // Score weights: violation, intro next to a new rule, intro on Normal, item shown < 3 times, novelty debt,
        // repeated neighbours, pool churn below Jaccard .65, intro right after a peak (bonus). CLI compare varies them.
        // Then look-alike risk of the items introduced (their worst pair with the base set: the twin the player knows)
        // and the share of the new item's starting cells inside the Rival zone at its first exposure.
        public static double[] Weights={100,2,1.5,3,.25,.3,10,.5,.1,1};
        public static double Rescore(ScheduleReport r)=>Weights[0]*r.Violations.Count+Weights[1]*r.LearningOverload+Weights[2]*r.IntroOnNormal+
            Weights[3]*r.ExposureDebt+Weights[4]*r.NoveltyDebt+Weights[5]*r.RepeatPairs+Weights[6]*Math.Max(0,.65-r.MeanJaccard)-Weights[7]*r.AfterPeakIntros+
            Weights[8]*r.TwinRisk+Weights[9]*r.IntroZone;

        public static ScheduleReport Plan(IList<ItemBeat> beats,ItemSchedule s)
        {
            var r=new ScheduleReport{Schedule=s};var exp=new Dictionary<char,int>();var last=new Dictionary<char,int>();
            foreach(var c in ItemCatalog.Fresh){exp[c]=0;last[c]=-99;}
            string prevDropped="";
            for(int i=0;i<beats.Count;i++)
            {
                var b=beats[i];char intro=s.IntroAt(b.Display);
                var plan=Pool(b,intro,exp,last,prevDropped);
                r.Plans.Add(plan);
                prevDropped=new string(plan.Map.Where(kv=>kv.Key!=kv.Value).Select(kv=>kv.Key).ToArray());
                foreach(var c in plan.Pool)if(ItemCatalog.Fresh.IndexOf(c)>=0){exp[c]++;last[c]=b.Display;}
                if(intro!='\0')
                {
                    if(plan.Pool.IndexOf(intro)<0)r.Violations.Add("#"+b.Display+" intro "+intro+" blocked");
                    if(LearningBeat(b))r.Violations.Add("#"+b.Display+" intro "+intro+" with new mechanic "+string.Join("/",b.Firsts.Where(f=>Mechanics.Contains(f))));
                    if(b.Class>=DifficultyClass.Hard)r.Violations.Add("#"+b.Display+" intro "+intro+" on "+b.Class);
                    if(ItemCatalog.Get(intro).WarningContrast<ItemCatalog.WarningContrastMin&&b.Rival)r.Violations.Add("#"+b.Display+" intro "+intro+" inside a Rival level (low warning contrast)");
                    if(plan.Pool.IndexOf(intro)>=0&&!plan.IntroInList)r.Violations.Add("#"+b.Display+" intro "+intro+" not in the Shopping List");
                    if(plan.Pool.IndexOf(intro)>=0&&!plan.IntroOpening)r.Violations.Add("#"+b.Display+" intro "+intro+" has no opening match");
                    if(b.Class==DifficultyClass.Normal)r.IntroOnNormal++;
                    if(i>0&&beats[i-1].Class>=DifficultyClass.Hard)r.AfterPeakIntros++;
                }
                if(plan.WorstPair>ItemCatalog.ConfusionMax)r.Violations.Add("#"+b.Display+" look-alike pair in "+plan.Pool);
                if(b.Class>=DifficultyClass.Hard&&plan.Unfamiliar.Length>0)r.Violations.Add("#"+b.Display+" unfamiliar "+plan.Unfamiliar+" on "+b.Class);
            }
            // Guaranteed reappearance: two more exposures within the four levels after the first one (when the line has them).
            foreach(var x in s.Intro)
            {
                int d0=x.Value,n=0,avail=0;
                foreach(var p in r.Plans)if(p.Display>d0&&p.Display<=d0+Maintain){avail++;if(p.Pool.IndexOf(x.Key)>=0)n++;}
                r.ReappearWithin4[x.Key]=n;
                if(avail>=Maintain&&n<2)r.Violations.Add("#"+d0+" "+x.Key+" reappears "+n+"x in the next 4 levels");
            }
            Measure(beats,r,exp);
            return r;
        }

        static PoolPlan Pool(ItemBeat b,char intro,Dictionary<char,int> exp,Dictionary<char,int> last,string prevDropped)
        {
            var plan=new PoolPlan{Display=b.Display,Id=b.Id,From=b.Items,Introduced=intro};
            Pinned.TryGetValue(b.Id,out var pin);pin=pin??"";
            if(pin=="*"){plan.Map=b.Items.ToDictionary(c=>c,c=>c);plan.Pool=new string(b.Items.OrderBy(c=>RuleEngine.Items.IndexOf(c)).ToArray());plan.WorstPair=ItemCatalog.WorstPair(plan.Pool);plan.Introduced='\0';return plan;}
            // Wanted fresh items, most urgent first: the item introduced here, then items still being learned, then upkeep.
            var want=new List<char>();
            if(intro!='\0')want.Add(intro);
            else
            {
                var learning=ItemCatalog.Fresh.Where(c=>exp[c]>0&&exp[c]<Reinforce&&b.Display-last[c]>=1).OrderBy(c=>exp[c]).ThenBy(c=>last[c]);
                var upkeep=ItemCatalog.Fresh.Where(c=>exp[c]>=Reinforce&&b.Display-last[c]>=Maintain-1).OrderBy(c=>last[c]).ThenBy(c=>c);
                want.AddRange(learning);want.AddRange(upkeep);
            }
            int cap=intro!='\0'?1:Math.Min(MaxFresh,b.Items.Length-2);
            var chosen=new List<char>();int unfamiliar=0;
            foreach(var c in want)
            {
                if(chosen.Count>=cap)break;
                bool unf=exp[c]<Familiar;
                if(c!=intro&&unf&&(unfamiliar>=MaxUnfamiliar||b.Class>=DifficultyClass.Hard))continue;
                if(chosen.Any(x=>!ItemCatalog.Compatible(x,c)))continue;
                if(pin.Any(p=>!ItemCatalog.Compatible(p,c)))continue;
                if(ItemCatalog.Get(c).WarningContrast<ItemCatalog.WarningContrastMin&&b.Rival&&exp[c]<Familiar)continue;
                chosen.Add(c);if(unf)unfamiliar++;
            }
            // Choose which present items give way: look-alikes of the incoming items must, pinned ones never do.
            var present=b.Items.ToCharArray();PoolPlan best=null;double bestScore=double.MinValue;
            while(chosen.Count>0&&best==null)
            {
                foreach(var drop in Subsets(present,chosen.Count))
                {
                    if(drop.Any(d=>pin.IndexOf(d)>=0))continue;
                    var kept=present.Where(c=>!drop.Contains(c)).ToArray();
                    if(kept.Any(k=>chosen.Any(c=>!ItemCatalog.Compatible(k,c))))continue;
                    foreach(var perm in Permutations(chosen.ToArray()))
                    {
                        var map=present.ToDictionary(c=>c,c=>c);for(int k=0;k<drop.Length;k++)map[drop[k]]=perm[k];
                        var p=Score(b,intro,map,prevDropped,out double sc);
                        if(sc>bestScore){bestScore=sc;best=p;}
                    }
                }
                if(best==null)chosen.RemoveAt(chosen.Count-1);   // cannot fit the least urgent item
            }
            if(best==null)best=Score(b,'\0',present.ToDictionary(c=>c,c=>c),prevDropped,out _);
            best.Display=b.Display;best.Id=b.Id;best.From=b.Items;best.Introduced=intro;
            best.Unfamiliar=new string(best.Pool.Where(c=>ItemCatalog.Fresh.IndexOf(c)>=0&&exp[c]<Familiar&&c!=intro).ToArray());
            return best;
        }

        static PoolPlan Score(ItemBeat b,char intro,Dictionary<char,char> map,string prevDropped,out double score)
        {
            var p=new PoolPlan{Map=map};p.Pool=new string(map.Values.Distinct().OrderBy(c=>RuleEngine.Items.IndexOf(c)).ToArray());
            p.WorstPair=ItemCatalog.WorstPair(p.Pool);score=0;
            var l=b.Level;
            foreach(var kv in map)
            {
                if(kv.Key==kv.Value)continue;
                if(prevDropped.IndexOf(kv.Key)>=0)score-=1;                       // rotate the items that give way
                bool inList=l.goals.Any(g=>g.item[0]==kv.Key);
                if(kv.Value==intro)
                {
                    p.IntroInList=inList;p.IntroOpening=Opening(l,kv.Key);p.IntroZoneShare=ZoneShare(l,kv.Key);
                    score+=(inList?10:0)+(p.IntroOpening?4:0)-6*p.IntroZoneShare;
                }
                if(ItemCatalog.Get(kv.Value).WarningContrast<ItemCatalog.WarningContrastMin)score-=20*ZoneShare(l,kv.Key);
            }
            score-=p.WorstPair;
            return p;
        }

        // A swap of two neighbours that makes a match of this item on the starting board.
        public static bool Opening(Level l,char item)
        {
            var b=string.Concat(l.board).ToCharArray();int R=l.rows,C=l.columns;
            for(int i=0;i<b.Length;i++)foreach(int j in new[]{i+1,i+C})
            {
                if(j>=b.Length||(j==i+1&&j%C==0)||b[i]=='.'||b[j]=='.'||b[i]==b[j])continue;
                (b[i],b[j])=(b[j],b[i]);
                bool hit=(b[i]==item&&GenBoard.LocalMatch(b,R,C,i))||(b[j]==item&&GenBoard.LocalMatch(b,R,C,j));
                (b[i],b[j])=(b[j],b[i]);
                if(hit)return true;
            }
            return false;
        }

        // Share of this item's starting cells inside a Rival zone.
        public static double ZoneShare(Level l,char item)
        {
            var b=string.Concat(l.board);int n=b.Count(c=>c==item);if(n==0||l.rivalEvents==null)return 0;
            var zone=new HashSet<int>(l.rivalEvents.Where(e=>e.zone!=null).SelectMany(e=>e.zone).Select(z=>(z.row-1)*l.columns+z.column-1));
            return (double)zone.Count(i=>i<b.Length&&b[i]==item)/n;
        }

        static void Measure(IList<ItemBeat> beats,ScheduleReport r,Dictionary<char,int> exp)
        {
            var s=r.Schedule;r.Introduced=s.Intro.Count;r.FirstNew=s.Intro.Count==0?0:s.Intro.Min(x=>x.Value);
            foreach(var c in ItemCatalog.Fresh)r.Exposures[c]=exp[c];
            var events=beats.Select(b=>(LearningBeat(b)?1:0)+(s.IntroAt(b.Display)!='\0'?1:0)).ToArray();
            // An intro right next to a level that teaches a mechanic: two things to learn back to back.
            for(int i=0;i<beats.Count;i++)
                if(s.IntroAt(beats[i].Display)!='\0'&&((i>0&&RuleBeat(beats[i-1]))||(i+1<beats.Count&&RuleBeat(beats[i+1]))))r.LearningOverload++;
            // Novelty debt: every level of a quiet run (no new mechanic, no new item) beyond the second adds its depth.
            int run=0,longest=0;
            for(int i=0;i<beats.Count;i++)
            {
                if(events[i]>0||i==0)run=0;else run++;
                longest=Math.Max(longest,run);r.NoveltyDebt+=Math.Max(0,run-2);
            }
            r.LongestStale=longest;
            // Items shown fewer than three times by the end of the line were introduced and then dropped.
            r.ExposureDebt=s.Intro.Count(x=>exp[x.Key]<Reinforce);
            r.TwinRisk=s.Intro.Sum(x=>ItemCatalog.Base.Max(c=>ItemCatalog.Confusion(c,x.Key)));
            r.IntroZone=r.Plans.Where(p=>p.Introduced!='\0').Sum(p=>p.IntroZoneShare);
            double jac=0;int pairs=0;
            for(int i=1;i<r.Plans.Count;i++)
            {
                var a=r.Plans[i-1].Pool;var b=r.Plans[i].Pool;
                jac+=(double)a.Intersect(b).Count()/a.Union(b).Count();pairs++;
                if(a==b&&beats[i-1].Signature==beats[i].Signature)r.RepeatPairs++;
            }
            r.MeanJaccard=pairs==0?1:jac/pairs;
            int slots=r.Plans.Sum(p=>p.Pool.Length);r.FreshShare=slots==0?0:(double)r.Plans.Sum(p=>p.Pool.Count(c=>ItemCatalog.Fresh.IndexOf(c)>=0))/slots;
            r.WorstPair=r.Plans.Count==0?0:r.Plans.Max(p=>p.WorstPair);
            // Lower is better. Violations dominate; then learning overload, intros on Normal, monotony (stale run, repeated
            // neighbours) and the items the line never shows.
            // No reward for the number of items: novelty only counts where it breaks a quiet run.
            r.Score=Rescore(r);
        }

        // Candidate schedules of one philosophy: seeded random search over intro beats and item order plus local search,
        // repeated from four seeds; the lowest score wins, ties go to the smaller schedule key (deterministic).
        public static ScheduleReport Best(IList<ItemBeat> beats,string philosophy,int samples=6000,int seed=1)
        {
            ScheduleReport best=null;
            for(int k=0;k<4;k++)
            {
                var r=BestFrom(beats,philosophy,samples,seed+k);
                if(r!=null&&(best==null||r.Score<best.Score-1e-9||(Math.Abs(r.Score-best.Score)<1e-9&&Key(r.Schedule)<Key(best.Schedule))))best=r;
            }
            return best;
        }

        static ScheduleReport BestFrom(IList<ItemBeat> beats,string philosophy,int samples,int seed)
        {
            var rng=new Random(seed);ScheduleReport best=null;
            var rules=Rules(beats,philosophy);
            var eligible=beats.Where(rules.eligible).Select(b=>b.Display).ToList();
            for(int t=0;t<samples;t++)
            {
                int want=rng.Next(rules.minItems,rules.maxItems+1);
                var picks=new List<int>();
                foreach(var d in eligible.OrderBy(_=>rng.Next()))
                    if(picks.All(p=>Math.Abs(p-d)>=rules.gap)&&picks.Count<want)picks.Add(d);
                picks.Sort();
                var order=ItemCatalog.Fresh.ToCharArray().OrderBy(_=>rng.Next()).ToArray();
                var s=new ItemSchedule{Name=philosophy,Philosophy=philosophy};
                for(int k=0;k<picks.Count;k++)s.Intro.Add(new KeyValuePair<char,int>(order[k],picks[k]));
                var r=Plan(beats,s);
                if(best==null||r.Score<best.Score-1e-9||(Math.Abs(r.Score-best.Score)<1e-9&&Key(s)<Key(best.Schedule)))best=r;
            }
            // Local search from the best sample: move one intro to another eligible beat, swap or replace an item, add or
            // drop one intro, until nothing improves.
            for(bool improved=true;improved&&best!=null;)
            {
                improved=false;var cur=best.Schedule;var next=new List<ItemSchedule>();
                ItemSchedule With(List<KeyValuePair<char,int>> intro)=>new ItemSchedule{Name=philosophy,Philosophy=philosophy,Intro=intro.OrderBy(x=>x.Value).ToList()};
                bool Spaced(List<KeyValuePair<char,int>> intro)=>intro.All(x=>intro.All(y=>x.Equals(y)||Math.Abs(x.Value-y.Value)>=rules.gap));
                for(int k=0;k<cur.Intro.Count;k++)
                {
                    foreach(var d in eligible){var l=cur.Intro.ToList();l[k]=new KeyValuePair<char,int>(l[k].Key,d);if(Spaced(l))next.Add(With(l));}
                    for(int j=k+1;j<cur.Intro.Count;j++){var l=cur.Intro.ToList();l[k]=new KeyValuePair<char,int>(cur.Intro[j].Key,cur.Intro[k].Value);l[j]=new KeyValuePair<char,int>(cur.Intro[k].Key,cur.Intro[j].Value);next.Add(With(l));}
                    foreach(var c in ItemCatalog.Fresh.Where(c=>cur.Intro.All(x=>x.Key!=c))){var l=cur.Intro.ToList();l[k]=new KeyValuePair<char,int>(c,l[k].Value);next.Add(With(l));}
                    if(cur.Intro.Count>rules.minItems){var l=cur.Intro.ToList();l.RemoveAt(k);next.Add(With(l));}
                }
                if(cur.Intro.Count<rules.maxItems)
                    foreach(var c in ItemCatalog.Fresh.Where(c=>cur.Intro.All(x=>x.Key!=c)))foreach(var d in eligible)
                    {var l=cur.Intro.ToList();l.Add(new KeyValuePair<char,int>(c,d));if(Spaced(l))next.Add(With(l));}
                foreach(var s in next)
                {
                    var r=Plan(beats,s);
                    if(r.Score<best.Score-1e-9){best=r;improved=true;}
                }
            }
            return best;
        }

        static long Key(ItemSchedule s)=>s.Intro.Aggregate(17L,(h,x)=>h*131+x.Value*13+x.Key);

        // Philosophies: where an item may first appear, how far apart, how many in the line.
        static (Func<ItemBeat,bool> eligible,int gap,int minItems,int maxItems) Rules(IList<ItemBeat> beats,string philosophy)
        {
            int sale=beats.Where(b=>b.Firsts.Contains("sale")).Select(b=>b.Display).DefaultIfEmpty(1).First();
            int n=beats.Count,first=beats.Count==0?1:beats[0].Display;
            bool calm(ItemBeat b)=>!LearningBeat(b)&&b.Class<DifficultyClass.Hard;
            switch(philosophy)
            {
                case "conservative":   // late, Easy beats only, wide spacing; fewer items in a short line
                    return (b=>calm(b)&&b.Class==DifficultyClass.Easy&&b.Display>=first+Math.Max(11,n*2/5),5,1,n>=30?4:2);
                case "active":         // right after FLASH SALE settles, close spacing, Normal allowed
                    return (b=>calm(b)&&b.Display>=sale+1,2,Math.Min(6,n/4),6);
                case "hypothesis":     // the brief's working windows: grapes 6-8, carrot 9-12, fish 13-17, banana/drumstick 18-22
                    return (b=>calm(b)&&b.Display>=6,3,Math.Min(6,n/5),6);
                default:               // balanced: after FLASH SALE has a consolidation level, calm beats, spaced by three
                    return (b=>calm(b)&&b.Display>=sale+2,3,Math.Min(6,n/5),6);
            }
        }

        // The brief's hypothesis, placed on the nearest calm beat inside each window (or the window's first level).
        public static ItemSchedule Hypothesis(IList<ItemBeat> beats)
        {
            var s=new ItemSchedule{Name="hypothesis",Philosophy="hypothesis"};
            var windows=new[]{('G',6,8),('R',9,12),('F',13,17),('B',18,22),('D',23,27),('O',28,32)};
            foreach(var (item,lo,hi) in windows)
            {
                var inWindow=beats.Where(b=>b.Display>=lo&&b.Display<=hi).ToList();if(inWindow.Count==0)continue;
                var pick=inWindow.FirstOrDefault(b=>!LearningBeat(b)&&b.Class==DifficultyClass.Easy)??inWindow.FirstOrDefault(b=>!LearningBeat(b))??inWindow[0];
                s.Intro.Add(new KeyValuePair<char,int>(item,pick.Display));
            }
            return s;
        }

        // Generator colour k (GenBoard.Pal[k]) shown as items[k].
        public static Dictionary<char,char> PaletteMap(string items)
        {
            if(items.Distinct().Count()!=items.Length||items.Any(c=>RuleEngine.Items.IndexOf(c)<0))throw new ArgumentException("bad item set "+items);
            var map=new Dictionary<char,char>();for(int k=0;k<items.Length;k++)map[GenBoard.Pal[k]]=items[k];return map;
        }

        // Rename items consistently: board, Shopping List, Rival targets and activators, FLASH SALE stock.
        public static Level Relabel(Level l,IDictionary<char,char> map)
        {
            string R(string x)=>x==null?null:new string(x.Select(c=>map.TryGetValue(c,out var y)?y:c).ToArray());
            var on=Items(l);if(on.Select(c=>map.TryGetValue(c,out var y)?y:c).Distinct().Count()!=on.Length)throw new ArgumentException("L"+l.id+": a rename may not merge two products");
            var n=Clone(l);
            n.board=l.board.Select(R).ToArray();
            n.goals=l.goals?.Select(g=>new Goal{item=R(g.item),count=g.count}).ToArray();
            n.rivalEvents=l.rivalEvents?.Select(e=>{var x=Clone(e);x.target=R(e.target);x.activateItem=R(e.activateItem);return x;}).ToArray();
            n.saleWaves=l.saleWaves?.Select(w=>new SaleWave{turn=w.turn,drops=w.drops?.Select(d=>new SaleDrop{column=d.column,items=R(d.items)}).ToArray()}).ToArray();
            return n;
        }

        static T Clone<T>(T x) where T:class,new()
        {
            var y=new T();
            foreach(var f in typeof(T).GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))f.SetValue(y,f.GetValue(x));
            return y;
        }

        static IEnumerable<char[]> Subsets(char[] items,int k)
        {
            if(k==0){yield return new char[0];yield break;}
            for(int i=0;i<items.Length;i++)foreach(var rest in Subsets(items.Skip(i+1).ToArray(),k-1))yield return new[]{items[i]}.Concat(rest).ToArray();
        }

        static IEnumerable<char[]> Permutations(char[] items)
        {
            if(items.Length<=1){yield return items;yield break;}
            for(int i=0;i<items.Length;i++)foreach(var rest in Permutations(items.Where((_,k)=>k!=i).ToArray()))yield return new[]{items[i]}.Concat(rest).ToArray();
        }
    }
}
