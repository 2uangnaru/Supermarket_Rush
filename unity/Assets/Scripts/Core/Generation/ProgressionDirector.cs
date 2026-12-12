using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Progression Director (ĐỀ XUẤT): profiles levels, orders them against a beat plan and evaluates a whole sequence.
    // Difficulty is a bot proxy (exact bot distributions over the rule engine), never a human win rate or retention.
    public sealed class LevelProfile
    {
        public Level Level; public int Id; public string Name, Archetype;
        public string[] Mechanics;          // sorted; what the player has to know to read this level
        public double Difficulty;           // 1 - mean(Random, Greedy, Objective win): bot proxy, 0 easy .. 1 hard
        public double Complexity; public int? MinMoves; public bool Solvable, Complete;
        public bool Comeback;               // can fall short on stock and still win (BehindShare >= 10%, comeback >= 40%)
        public double CascadeMoveShare;
        public SaleReport Report;
        public string Signature=>string.Join("+",Mechanics);
    }

    public sealed class Beat
    {
        public string Role;                 // Intro, Practice, Twist, Peak, Release, Climax
        public double Target;               // target difficulty proxy
        public string Introduce;            // mechanic this beat must introduce (null: no new mechanic allowed)
        public int? Pin;                    // fixed level id (e.g. the approved opening levels)
        public Beat(string role,double target,string introduce=null,int? pin=null){Role=role;Target=target;Introduce=introduce;Pin=pin;}
    }

    public sealed class ProgressionSlot { public int Index; public Beat Beat; public LevelProfile Level; public string Why; public string[] New; }

    public sealed class ProgressionReport
    {
        public List<ProgressionSlot> Slots=new List<ProgressionSlot>();
        public List<string> HardViolations=new List<string>(); // must be empty to ship
        public List<string> Warnings=new List<string>();       // soft: design review items
        // Soft scores (0..1, higher is better unless noted).
        public double NoveltyIntervalMean;  // levels between new-mechanic introductions
        public int MaxLearningLoad;         // most mechanics introduced by one level (lower is better)
        public int LongestRepeat;           // longest run of identical mechanic signatures (lower is better)
        public double MaxAdjacentSimilarity;// highest adjacent similarity (lower is better)
        public double CurveSmoothness;      // 1 - share of adjacent jumps above the spike threshold
        public double TensionRelease;       // peaks followed by a release within two levels / peaks
        public double ComebackFrequency;    // levels with a comeback path / levels with a rival or a sale
        public double Mastery;              // mechanics revisited in a richer combination after their intro / mechanics
        public double[] Curve;
    }

    public static class ProgressionDirector
    {
        public const double SpikeJump=0.35, PeakLevel=0.5, ReleaseDrop=0.15, SimilarityLimit=0.85;
        public const string Rival="rival",Chain="multi-rival",Trigger="triggered-rival",Hybrid="hybrid-timer",TrueTime="true-timer",
            Sale="flash-sale",SaleDiscard="sale-discard",Adaptive="adaptive-zone";

        public static string[] Mechanics(Level l)
        {
            var m=new SortedSet<string>(StringComparer.Ordinal);
            var ev=l.rivalEvents??Array.Empty<RivalEvent>();
            if(ev.Length>0)m.Add(Rival);
            if(ev.Length>1)m.Add(Chain);
            if(ev.Any(e=>e.mode==RivalMode.Triggered))m.Add(Trigger);
            if(ev.Any(e=>RuleEngine.IsTimed(e)&&!RuleEngine.IsImmediate(e)))m.Add(Hybrid);
            if(ev.Any(RuleEngine.IsImmediate))m.Add(TrueTime);
            if(ev.Any(e=>!string.IsNullOrEmpty(e.zoneMode)&&e.zoneMode!=ZoneMode.Fixed))m.Add(Adaptive);
            if(RuleEngine.HasSale(l))m.Add(Sale);
            if(RuleEngine.HasSale(l)&&l.saleOverflow==SaleRule.Discard)m.Add(SaleDiscard);
            return m.ToArray();
        }

        public static LevelProfile Profile(Level l,string archetype=null,int budget=200000,int botBudget=60000)
        {
            var r=SaleAnalysis.Analyze(l,budget,botBudget,true);
            double W(BotProfile p)=>r.Bot(p)?.Win??0;
            return new LevelProfile{Level=l,Id=l.id,Name=l.name,Archetype=archetype??"",Mechanics=Mechanics(l),Report=r,
                Difficulty=1-(W(BotProfile.Random)+W(BotProfile.Greedy)+W(BotProfile.Objective))/3,
                Complexity=SaleAnalysis.Complexity(l),MinMoves=r.MinMoves,Solvable=r.Status=="solvable",Complete=r.Complete,
                Comeback=r.BehindShare>=0.1&&r.ComebackPotential>=0.4,CascadeMoveShare=r.CascadeMoveShare};
        }

        // Adjacent similarity: mechanic Jaccard averaged with board identity (same size: share of equal cells).
        public static double Similarity(LevelProfile a,LevelProfile b)
        {
            var ma=new HashSet<string>(a.Mechanics);var mb=new HashSet<string>(b.Mechanics);
            double mech=ma.Count+mb.Count==0?1:ma.Intersect(mb).Count()/(double)ma.Union(mb).Count();
            double board=0;
            if(a.Level.rows==b.Level.rows&&a.Level.columns==b.Level.columns)
            {
                string x=string.Concat(a.Level.board),y=string.Concat(b.Level.board);
                board=x.Zip(y,(p,q)=>p==q?1:0).Sum()/(double)x.Length;
            }
            return (mech+board)/2;
        }

        // Greedy beat filling. Hard rules: pins are honoured, base levels keep their approved relative order, an
        // Introduce beat brings exactly that one new mechanic, other beats bring none, every pick is solvable.
        public static ProgressionReport Direct(IList<Beat> beats,IList<LevelProfile> pool,ISet<int> baseIds)
        {
            var used=new HashSet<int>();var known=new HashSet<string>();var slots=new List<ProgressionSlot>();
            int lastBase=int.MinValue;LevelProfile prev=null;
            for(int i=0;i<beats.Count;i++)
            {
                var b=beats[i];LevelProfile pick=null;double best=double.MaxValue;
                foreach(var p in pool)
                {
                    if(used.Contains(p.Id)||!p.Solvable)continue;
                    if(b.Pin.HasValue&&p.Id!=b.Pin.Value)continue;
                    if(baseIds.Contains(p.Id)&&p.Id<lastBase)continue;
                    var fresh=p.Mechanics.Where(m=>!known.Contains(m)).ToArray();
                    if(!b.Pin.HasValue)
                    {
                        if(b.Introduce==null?fresh.Length>0:!(fresh.Contains(b.Introduce)&&fresh.Length==1))continue;
                    }
                    double cost=Math.Abs(p.Difficulty-b.Target);
                    if(b.Introduce!=null)cost+=0.25*p.Complexity;                    // intros: simplest carrier
                    if(prev!=null){double s=Similarity(prev,p);if(s>SimilarityLimit)cost+=1;cost+=0.2*s;}
                    if(baseIds.Contains(p.Id))cost+=0.02*Math.Max(0,p.Id-lastBase-1);  // do not skip approved levels lightly
                    if(b.Role=="Peak"||b.Role=="Climax")cost-=0.05*p.Complexity;
                    if(cost<best){best=cost;pick=p;}
                }
                if(pick==null)throw new InvalidOperationException($"No level fits beat {i+1} ({b.Role}{(b.Introduce!=null?" "+b.Introduce:"")})");
                var added=pick.Mechanics.Where(m=>!known.Contains(m)).ToArray();
                slots.Add(new ProgressionSlot{Index=i+1,Beat=b,Level=pick,New=added,Why=Explain(b,pick,added,prev)});
                used.Add(pick.Id);foreach(var m in pick.Mechanics)known.Add(m);
                if(baseIds.Contains(pick.Id))lastBase=pick.Id;prev=pick;
            }
            return Evaluate(slots);
        }

        static string Explain(Beat b,LevelProfile p,string[] added,LevelProfile prev)
        {
            var why=$"{b.Role}: difficulty {p.Difficulty:0.00} (target {b.Target:0.00})";
            if(b.Pin.HasValue)why+=", pinned by the beat plan";
            if(added.Length>0)why+=", introduces "+string.Join(", ",added)+(p.Complexity<=1.5?" alone on a low-complexity board":"");
            if(p.Mechanics.Contains(Sale)&&added.Length==0)why+=", reuses FLASH SALE as "+(p.Archetype.Length>0?p.Archetype:"a known tool");
            if(p.Comeback)why+=", has a comeback path";
            if(prev!=null)why+=$", similarity to previous {Similarity(prev,p):0.00}";
            return why;
        }

        // Slots for a fixed order (e.g. the approved catalog), with each level's new mechanics.
        public static List<ProgressionSlot> Sequence(IList<LevelProfile> order)
        {
            var known=new HashSet<string>();var slots=new List<ProgressionSlot>();
            for(int i=0;i<order.Count;i++)
            {
                var added=order[i].Mechanics.Where(m=>!known.Contains(m)).ToArray();
                slots.Add(new ProgressionSlot{Index=i+1,Level=order[i],New=added});
                foreach(var m in order[i].Mechanics)known.Add(m);
            }
            return slots;
        }

        public static ProgressionReport Evaluate(List<ProgressionSlot> slots)
        {
            var rep=new ProgressionReport{Slots=slots};
            var seq=slots.Select(s=>s.Level).ToList();int n=seq.Count;
            rep.Curve=seq.Select(p=>p.Difficulty).ToArray();
            // Hard constraints.
            for(int i=0;i<n;i++)if(!seq[i].Solvable)rep.HardViolations.Add($"slot {i+1} L{seq[i].Id} is not solvable");
            if(n>0&&seq[0].Mechanics.Length>0)rep.HardViolations.Add("slot 1 must have no rival (AI starts at level 2)");
            for(int i=0;i<n;i++)if(slots[i].New==null)slots[i].New=Array.Empty<string>();
            var intro=new List<int>();var firstSeen=new Dictionary<string,int>();
            for(int i=0;i<n;i++)
            {
                var load=slots[i].New.Count(m=>m!=Chain&&m!=SaleDiscard); // a chain or discard variant is a twist, not a new rule
                if(load>1)rep.HardViolations.Add($"slot {i+1} L{seq[i].Id} introduces {string.Join(", ",slots[i].New)} at once");
                if(slots[i].New.Length>0)intro.Add(i);
                foreach(var m in slots[i].New)firstSeen[m]=i;
            }
            rep.MaxLearningLoad=slots.Count==0?0:slots.Max(s=>s.New.Length);
            rep.NoveltyIntervalMean=intro.Count<2?0:intro.Zip(intro.Skip(1),(a,b)=>b-a).Average();
            for(int k=1;k<intro.Count;k++)if(intro[k]-intro[k-1]<2)rep.Warnings.Add($"new mechanics back to back at slots {intro[k-1]+1} and {intro[k]+1}");
            // Repetition and similarity.
            int run=1;rep.LongestRepeat=n>0?1:0;
            for(int i=1;i<n;i++)
            {
                run=seq[i].Signature==seq[i-1].Signature?run+1:1;rep.LongestRepeat=Math.Max(rep.LongestRepeat,run);
                double s=Similarity(seq[i-1],seq[i]);rep.MaxAdjacentSimilarity=Math.Max(rep.MaxAdjacentSimilarity,s);
                if(s>SimilarityLimit)rep.Warnings.Add($"slots {i} and {i+1} look alike ({s:0.00})");
            }
            if(rep.LongestRepeat>=4)rep.Warnings.Add($"{rep.LongestRepeat} levels in a row with the same mechanics");
            // Curve, tension and release.
            int spikes=0,peaks=0,released=0;
            for(int i=1;i<n;i++)if(rep.Curve[i]-rep.Curve[i-1]>SpikeJump){spikes++;rep.Warnings.Add($"difficulty spike at slot {i+1} (+{rep.Curve[i]-rep.Curve[i-1]:0.00})");}
            rep.CurveSmoothness=n<2?1:1-spikes/(double)(n-1);
            for(int i=0;i<n-1;i++)
            {
                bool peak=rep.Curve[i]>=PeakLevel&&(i==0||rep.Curve[i]>=rep.Curve[i-1])&&rep.Curve[i]>=rep.Curve[i+1];
                if(!peak)continue;peaks++;
                if(rep.Curve.Skip(i+1).Take(2).Any(x=>rep.Curve[i]-x>=ReleaseDrop))released++;
                else rep.Warnings.Add($"peak at slot {i+1} has no release within two levels");
            }
            rep.TensionRelease=peaks==0?1:released/(double)peaks;
            var contested=seq.Where(p=>p.Mechanics.Contains(Rival)||p.Mechanics.Contains(Sale)).ToList();
            rep.ComebackFrequency=contested.Count==0?0:contested.Count(p=>p.Comeback)/(double)contested.Count;
            // Mastery: a mechanic is mastered when a later level uses it together with more mechanics than its intro.
            int mastered=0;
            foreach(var kv in firstSeen)
            {
                int introSize=seq[kv.Value].Mechanics.Length;
                if(seq.Skip(kv.Value+1).Any(p=>p.Mechanics.Contains(kv.Key)&&p.Mechanics.Length>introSize))mastered++;
                else if(kv.Key!=SaleDiscard)rep.Warnings.Add($"{kv.Key} is never revisited in a richer level after slot {kv.Value+1}");
            }
            rep.Mastery=firstSeen.Count==0?1:mastered/(double)firstSeen.Count;
            return rep;
        }

        // Where a new level would fit best in an existing order (Level Tool "suggested slot").
        public static (int Slot,string Why) SuggestSlot(IList<LevelProfile> order,LevelProfile candidate)
        {
            int bestSlot=order.Count;double best=double.MaxValue;string why="";
            for(int i=0;i<=order.Count;i++)
            {
                var known=new HashSet<string>(order.Take(i).SelectMany(p=>p.Mechanics));
                var fresh=candidate.Mechanics.Where(m=>!known.Contains(m)).ToArray();
                if(i==0&&candidate.Mechanics.Length>0)continue;
                double prevD=i>0?order[i-1].Difficulty:0,nextD=i<order.Count?order[i].Difficulty:prevD+0.1;
                double cost=Math.Abs(candidate.Difficulty-(prevD+nextD)/2)+0.5*Math.Max(0,fresh.Length-1);
                if(fresh.Length>0)cost+=0.1*candidate.Complexity;
                if(i>0&&Similarity(order[i-1],candidate)>SimilarityLimit)cost+=1;
                if(cost<best)
                {
                    best=cost;bestSlot=i;
                    why=$"after {(i>0?"L"+order[i-1].Id:"the start")}: difficulty {candidate.Difficulty:0.00} between {prevD:0.00} and {nextD:0.00}"+
                        (fresh.Length>0?", first time for "+string.Join(", ",fresh):", only known mechanics");
                }
            }
            return (bestSlot+1,why);
        }
    }
}
