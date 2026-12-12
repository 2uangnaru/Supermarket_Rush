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
        // Retention view (review 12/12/2026 #2), reported next to the score, never folded into it: hard levels in a row,
        // the first ten levels on their own, and how hard each new mechanic is when it is introduced.
        public int HardInARow, EarlyHardInARow, EarlySpikes; public double EarlyMax, EarlyMean, MaxIntroDifficulty;
        // FLASH SALE placement and frequency (review 12/12/2026): SALE should stay fresh and special, not a default.
        public int SaleCount, SaleFirstSlot, SaleMaxInWindow, SaleAdjacentPairs; // window = any 5 consecutive levels
        public double SaleVariety;          // distinct SALE archetypes / SALE levels
        public double SaleFreshness;        // 0..1 composite of variety, spacing and clustering
        public double Score;                // soft composite (ĐỀ XUẤT weights, see ProgressionDirector.ScoreOf); hard violations excluded
        public string Name;
    }

    public static class ProgressionDirector
    {
        public const double SpikeJump=0.35, PeakLevel=0.5, ReleaseDrop=0.15, SimilarityLimit=0.85;
        // Retention rules (ĐỀ XUẤT): a level at or above HardLevel counts as hard; two hard levels in a row inside the first
        // EarlySlots, or a new mechanic taught on a level above IntroMax, break the run.
        public const double HardLevel=0.85, IntroMax=0.6; public const int EarlySlots=10;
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
        // maxSale / minSaleGap: frequency limits for FLASH SALE levels (a pinned or SALE-introducing beat is never blocked).
        // minSaleGap 2 = at least one non-SALE level between two SALE levels.
        public static ProgressionReport Direct(IList<Beat> beats,IList<LevelProfile> pool,ISet<int> baseIds,int maxSale=int.MaxValue,int minSaleGap=1)
        {
            var used=new HashSet<int>();var known=new HashSet<string>();var slots=new List<ProgressionSlot>();
            int lastBase=int.MinValue;LevelProfile prev=null;int sales=0,lastSale=-100;
            var pinned=new HashSet<int>(beats.Where(x=>x.Pin.HasValue).Select(x=>x.Pin.Value)); // reserved for their own beat
            for(int i=0;i<beats.Count;i++)
            {
                var b=beats[i];LevelProfile pick=null;double best=double.MaxValue;
                bool saleForced=b.Pin.HasValue||b.Introduce==Sale;
                foreach(var p in pool)
                {
                    if(used.Contains(p.Id)||!p.Solvable)continue;
                    if(b.Pin.HasValue&&p.Id!=b.Pin.Value)continue;
                    if(!b.Pin.HasValue&&pinned.Contains(p.Id))continue;
                    if(baseIds.Contains(p.Id)&&p.Id<lastBase)continue;
                    if(!saleForced&&p.Mechanics.Contains(Sale)&&(sales>=maxSale||i-lastSale<minSaleGap))continue;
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
                if(pick.Mechanics.Contains(Sale)){sales++;lastSale=i;}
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
            for(int i=0;i<n;i++)if(slots[i].New.Length>0)
            {
                rep.MaxIntroDifficulty=Math.Max(rep.MaxIntroDifficulty,seq[i].Difficulty);
                if(seq[i].Difficulty>IntroMax)rep.HardViolations.Add($"slot {i+1} L{seq[i].Id} teaches {string.Join(", ",slots[i].New)} on a hard level ({seq[i].Difficulty:0.00} > {IntroMax})");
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
            int hard=0;
            for(int i=0;i<n;i++)
            {
                hard=rep.Curve[i]>=HardLevel?hard+1:0;rep.HardInARow=Math.Max(rep.HardInARow,hard);
                if(i<EarlySlots)rep.EarlyHardInARow=Math.Max(rep.EarlyHardInARow,hard);
                if(hard==2)(i<EarlySlots?rep.HardViolations:rep.Warnings).Add($"two hard levels in a row at slots {i} and {i+1}");
            }
            var early=rep.Curve.Take(EarlySlots).ToArray();
            rep.EarlyMax=early.Length==0?0:early.Max();rep.EarlyMean=early.Length==0?0:early.Average();
            for(int i=1;i<early.Length;i++)if(early[i]-early[i-1]>SpikeJump)rep.EarlySpikes++;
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
            // FLASH SALE frequency: fresh and special, not a default.
            var saleAt=Enumerable.Range(0,n).Where(i=>seq[i].Mechanics.Contains(Sale)).ToList();
            rep.SaleCount=saleAt.Count;rep.SaleFirstSlot=saleAt.Count==0?0:saleAt[0]+1;
            for(int i=0;i<n;i++)rep.SaleMaxInWindow=Math.Max(rep.SaleMaxInWindow,saleAt.Count(j=>j>=i&&j<i+5));
            rep.SaleAdjacentPairs=saleAt.Zip(saleAt.Skip(1),(a,b)=>b-a==1?1:0).Sum();
            rep.SaleVariety=saleAt.Count==0?0:saleAt.Select(i=>seq[i].Archetype.Length>0?seq[i].Archetype:seq[i].Signature).Distinct().Count()/(double)saleAt.Count;
            rep.SaleFreshness=saleAt.Count==0?0:0.5*rep.SaleVariety+0.3*(1-Math.Min(1,Math.Max(0,rep.SaleMaxInWindow-2)/3.0))+
                0.2*(1-rep.SaleAdjacentPairs/(double)Math.Max(1,saleAt.Count-1));
            if(rep.SaleMaxInWindow>=4)rep.Warnings.Add($"FLASH SALE clustered: {rep.SaleMaxInWindow} SALE levels within 5 slots");
            if(rep.SaleAdjacentPairs>0)rep.Warnings.Add($"{rep.SaleAdjacentPairs} back-to-back SALE pair(s)");
            rep.Score=ScoreOf(rep);
            return rep;
        }

        // Soft composite, 0..1 (ĐỀ XUẤT weights; only ranks candidates that pass every hard rule). Novelty is best near
        // one new idea every 3-4 levels; learning load 1 is best.
        public static double ScoreOf(ProgressionReport r)
        {
            double novelty=r.NoveltyIntervalMean==0?0:1-Math.Min(1,Math.Abs(r.NoveltyIntervalMean-3.5)/3.5);
            double learning=r.MaxLearningLoad<=1?1:0.5;
            double repeat=1-Math.Min(1,Math.Max(0,r.LongestRepeat-2)/4.0);
            return 0.2*r.CurveSmoothness+0.2*r.TensionRelease+0.15*r.Mastery+0.1*r.ComebackFrequency+0.1*novelty+
                   0.15*r.SaleFreshness+0.05*learning+0.05*repeat;
        }

        // Explores complete candidates: every beat plan under several SALE frequency limits. Each result is a full
        // order with hard checks and soft scores; the caller compares them (the Director never hides a loser).
        public static List<ProgressionReport> Explore(IList<(string Name,IList<Beat> Beats)> plans,IList<LevelProfile> pool,ISet<int> baseIds,
            IEnumerable<int> maxSales,IEnumerable<int> minGaps)
        {
            var list=new List<ProgressionReport>();
            foreach(var (name,beats) in plans)
            foreach(int cap in maxSales)
            foreach(int gap in minGaps)
            {
                string id=$"{name} max{(cap==int.MaxValue?"-":cap.ToString())} gap{gap}";
                ProgressionReport r;
                try{r=Direct(beats,pool,baseIds,cap,gap);}
                catch(InvalidOperationException ex){r=new ProgressionReport();r.HardViolations.Add(ex.Message);r.Score=-1;}
                r.Name=id;
                if(r.Slots.Count>0&&list.Any(o=>o.Slots.Select(s=>s.Level.Id).SequenceEqual(r.Slots.Select(s=>s.Level.Id))))continue; // same order
                list.Add(r);
            }
            return list.OrderBy(r=>r.HardViolations.Count>0).ThenByDescending(r=>r.Score).ToList();
        }

        // GD questions for each SALE slot of an order. noSale: profile of the fair no-SALE twin of a level (same board
        // and rival, list capped at the shelf), so "would it be better without SALE?" is answered with numbers.
        public static List<string> SaleLedger(ProgressionReport rep,Func<LevelProfile,LevelProfile> noSale)
        {
            var lines=new List<string>();var seq=rep.Slots.Select(s=>s.Level).ToList();
            var seen=new Dictionary<string,int>();LevelProfile lastSale=null;
            for(int i=0;i<seq.Count;i++)
            {
                var p=seq[i];var slot=rep.Slots[i];
                if(p.Mechanics.Contains(Sale))
                {
                    var r=p.Report;var twin=noSale(p);
                    var prev=i>0?seq[i-1]:null;var next=i+1<seq.Count?seq[i+1]:null;
                    lines.Add($"Slot {i+1} L{p.Id} {p.Name} ({(p.Archetype.Length>0?p.Archetype:p.Signature)})");
                    bool needed=r!=null&&!r.SolvableWithoutSale;
                    lines.Add("  - Cần SALE không: "+(needed?"có, kệ không đủ hàng để hoàn thành danh sách nếu không có SALE":
                        "không bắt buộc để thắng; SALE mở thêm lựa chọn/combo")+(r!=null&&r.WavesNeeded>0?$" (mọi lối thắng đều đã nhận ít nhất {r.WavesNeeded} đợt)":""));
                    lines.Add($"  - Vì sao ở đây: {slot.Beat?.Role??"thứ tự cố định"}, độ khó {p.Difficulty:0.00} (trước {(prev!=null?prev.Difficulty.ToString("0.00"):"-")}, sau {(next!=null?next.Difficulty.ToString("0.00"):"-")})"+
                        (slot.New!=null&&slot.New.Length>0?", giới thiệu "+string.Join(", ",slot.New):""));
                    var gained=prev==null?p.Mechanics:p.Mechanics.Except(prev.Mechanics).ToArray();
                    lines.Add("  - Khác level trước: "+(gained.Length>0?"thêm "+string.Join(", ",gained):"cùng mechanic")+
                        (lastSale!=null?$"; SALE trước đó là L{lastSale.Id} ({lastSale.Archetype}), lần này {(lastSale.Archetype==p.Archetype?"CÙNG archetype":"archetype khác")}":"; lần đầu gặp SALE"));
                    var others=p.Mechanics.Where(m=>slot.New==null||!slot.New.Contains(m)).ToArray();
                    var known=others.Select(m=>m+"×"+(seen.TryGetValue(m,out int c)?c:0)).ToArray();
                    bool ready=others.All(m=>seen.TryGetValue(m,out int c)&&c>=1);
                    lines.Add("  - Đủ kiến thức kết hợp: "+(ready?"có":"CHƯA")+(known.Length>0?" (đã gặp: "+string.Join(", ",known)+")":" (mechanic đầu tiên)"));
                    bool afterPeak=prev!=null&&prev.Difficulty>=PeakLevel&&prev.Difficulty-p.Difficulty>=ReleaseDrop;
                    bool peakNoRelease=p.Difficulty>=PeakLevel&&(next==null||p.Difficulty-next.Difficulty<ReleaseDrop);
                    lines.Add("  - Nhịp: "+(afterPeak?"level giải tỏa sau đỉnh":peakNoRelease?"đỉnh, CẦN level giải tỏa ngay sau":p.Difficulty>=PeakLevel?"đỉnh, có giải tỏa sau":"nhịp vừa"));
                    bool teaching=slot.New!=null&&slot.New.Length>0;
                    lines.Add("  - Giữ đơn giản: "+(teaching?$"có, level dạy mechanic: {p.Mechanics.Length} mechanic, complexity {p.Complexity:0.0}":
                        p.Complexity>=4?"không, level kết hợp (complexity "+p.Complexity.ToString("0.0")+")":"vừa phải (complexity "+p.Complexity.ToString("0.0")+")"));
                    if(twin!=null)
                    {
                        double dc=p.CascadeMoveShare-twin.CascadeMoveShare,dd=p.Difficulty-twin.Difficulty;
                        bool little=(r?.Flags?.Contains("SALE_ADDS_LITTLE")??false)||(Math.Abs(dc)<0.03&&Math.Abs(dd)<0.05&&p.Comeback==twin.Comeback);
                        lines.Add($"  - Bỏ SALE: độ khó {twin.Difficulty:0.00} -> {p.Difficulty:0.00} với SALE, nước có cascade {twin.CascadeMoveShare:P0} -> {p.CascadeMoveShare:P0}"+
                            (p.Comeback&&!twin.Comeback?", SALE thêm đường gỡ":"")+"; "+(little?"SALE thêm rất ít: cân nhắc giữ level đơn giản không SALE":"giữ SALE"));
                    }
                    lastSale=p;
                }
                foreach(var m in p.Mechanics)seen[m]=(seen.TryGetValue(m,out int k)?k:0)+1;
            }
            return lines;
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
