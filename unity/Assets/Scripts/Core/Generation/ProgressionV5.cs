using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Progression Director V5 (ĐỀ XUẤT 16/12/2026): judges a whole level sequence on difficulty waves, tension and
    // release, learning load, near-loss pacing and SALE experience diversity. Replaces the V4 SALE-frequency rules (a
    // SALE on every level from 4 is now the norm): two SALE levels are compared by how they feel, not by having a SALE.
    // Limits live in ProgressionRules so a GD can change them; nothing here predicts retention.
    public sealed class ProgressionEntry
    {
        public int Display; public Level Level; public V5Report Report; public V5Intent Intent; public DifficultyClass Target;
        public string[] Mechanics;
    }

    public sealed class ProgressionRules
    {
        public int EarlySlots=10;
        public int MaxEasyRun=3;           // more Easy in a row than this (outside the opening 1-2) is a boredom risk
        public int MaxNearLossRun=2;       // more high-near-loss levels in a row than this is fatigue
        public double NearLossHigh=.5;     // NearLossExposure counted as a near-loss level
        public double SpikeWarn=35, SpikeHard=50;  // measured difficulty jump between neighbours
        public int Window=5;
        public double SimilarityLimit=.8;
    }

    public sealed class ProgressionV5Report
    {
        public string Name; public List<string> Hard=new List<string>(), Warnings=new List<string>();
        public double[] Curve; public string Classes;
        public int MaxEasyRun, MaxNearLossRun, Spikes, MaxLearningLoad; public double MaxJump, MaxSimilarity, MeanSimilarity;
        public double TensionRelease, SaleDiversity, SatisfactionMean, NearLossShare, ComebackShare, RescueShare, QualityMean, MinQuality;
        public Dictionary<string,int> Mix=new Dictionary<string,int>();
        public List<(int display,string mechanic)> Introductions=new List<(int,string)>();
        public double Score;
    }

    public static class ProgressionV5
    {
        public static string[] Mechanics(Level l)
        {
            var m=new List<string>();var ev=l.rivalEvents??Array.Empty<RivalEvent>();
            if(ev.Length>0)m.Add("rival");
            if(ev.Length>1)m.Add("multi-rival");
            if(ev.Any(RuleEngine.IsTimed))m.Add("timer");
            if(ev.Any(e=>RuleEngine.IsAdaptive(e)||e.zoneMode==ZoneMode.Shrink))m.Add("adaptive-zone");
            if(RuleEngine.HasSale(l))m.Add("sale");
            if(RuleEngine.HasSale(l)&&l.saleWaves.Length>1)m.Add("multi-wave");
            if(l.saleOverflow==SaleRule.Discard)m.Add("discard");
            return m.ToArray();
        }
        // Experience signature: what the level feels like, beyond "has a SALE".
        public static string[] Experience(ProgressionEntry e)
        {
            var r=e.Report;var l=e.Level;var x=new List<string>{"intent:"+e.Intent,"class:"+e.Target};
            x.AddRange(Mechanics(l).Select(m=>"mech:"+m));
            if(RuleEngine.HasSale(l))
            {
                x.Add("waves:"+l.saleWaves.Length);x.Add("t1:"+Math.Min(5,l.saleWaves[0].turn));
                int q=l.saleWaves.Sum(w=>w.drops.Sum(d=>d.items.Length));x.Add("qty:"+(q<=3?"s":q<=6?"m":"l"));
                x.Add("cols:"+l.saleWaves.Max(w=>w.drops.Length));
                if(r!=null&&r.Waves.Any(w=>w.CascadeRate>=.5))x.Add("refill-cascade");
                if(r!=null&&r.Waves.Any(w=>w.IntoZoneRate>=.3))x.Add("refill-contested");
            }
            if(r!=null)
            {
                if(r.NearLossExposure>=.5)x.Add("near-loss");
                if(r.ComebackExposure>=.1&&r.ComebackWin>=.3)x.Add("comeback");
                if(r.GravityRescueShare>=.3)x.Add("gravity-rescue");
                if(r.DirectRescueShare>=.3)x.Add("direct-rescue");
                if(r.CascadeRescueShare>=.3)x.Add("cascade-rescue");
            }
            x.Add("size:"+l.rows+"x"+l.columns);
            return x.ToArray();
        }
        public static double Similarity(ProgressionEntry a,ProgressionEntry b)
        {
            var x=new HashSet<string>(Experience(a));var y=new HashSet<string>(Experience(b));
            double j=x.Intersect(y).Count()/(double)Math.Max(1,x.Union(y).Count());
            double board=0;
            if(a.Level.rows==b.Level.rows&&a.Level.columns==b.Level.columns)
            {
                var p=string.Concat(a.Level.board);var q=string.Concat(b.Level.board);
                board=p.Where((c,i)=>c==q[i]).Count()/(double)p.Length;
            }
            return .7*j+.3*board;
        }

        public static ProgressionV5Report Evaluate(string name,IList<ProgressionEntry> seq,ProgressionRules rules=null)
        {
            rules=rules??new ProgressionRules();
            var r=new ProgressionV5Report{Name=name};
            int n=seq.Count;
            r.Curve=seq.Select(e=>e.Report?.Difficulty??0).ToArray();
            r.Classes=string.Concat(seq.Select(e=>e.Report==null?"?":"ENHS"[(int)e.Report.Measured].ToString()));
            foreach(var c in Enum.GetNames(typeof(DifficultyClass)))r.Mix[c]=seq.Count(e=>e.Report!=null&&e.Report.Measured.ToString()==c);
            var known=new HashSet<string>();
            for(int i=0;i<n;i++)
            {
                var e=seq[i];var rep=e.Report;int d=e.Display;
                if(rep==null){r.Hard.Add($"#{d}: no report");continue;}
                if(rep.Measured!=e.Target)r.Hard.Add($"#{d}: measured {rep.Measured} != planned {e.Target}");
                bool sale=RuleEngine.HasSale(e.Level);
                if(d<=3&&sale)r.Hard.Add($"#{d}: FLASH SALE before level 4");
                if(d>=4&&(!sale||!rep.AllWinsRefilled||rep.EmptyWaveOnWinPath))r.Hard.Add($"#{d}: level 4+ needs a real restock on every winning path");
                var mech=Mechanics(e.Level);var fresh=mech.Where(m=>!known.Contains(m)).ToArray();
                // A second wave or discard is a variation of the sale, not a new rule to learn.
                int load=fresh.Count(m=>m!="multi-wave"&&m!="discard");
                r.MaxLearningLoad=Math.Max(r.MaxLearningLoad,load);
                if(load>1)r.Hard.Add($"#{d}: learning overload ({string.Join("+",fresh)})");
                if(load>0&&rep.Measured>=DifficultyClass.Hard)r.Hard.Add($"#{d}: new mechanic {string.Join("+",fresh)} taught on a {rep.Measured} level");
                foreach(var m in fresh){known.Add(m);r.Introductions.Add((d,m));}
                if(d<=rules.EarlySlots&&rep.Measured==DifficultyClass.SuperHard)r.Hard.Add($"#{d}: Super Hard in the first {rules.EarlySlots} levels");
                if(i>0)
                {
                    var p=seq[i-1].Report;if(p==null)continue;
                    bool hard=rep.Measured>=DifficultyClass.Hard,prevHard=p.Measured>=DifficultyClass.Hard;
                    if(hard&&prevHard&&d<=rules.EarlySlots)r.Hard.Add($"#{d}: Hard after Hard in the first {rules.EarlySlots}");
                    if(rep.Measured==DifficultyClass.SuperHard&&p.Measured==DifficultyClass.SuperHard)r.Hard.Add($"#{d}: Super Hard after Super Hard");
                    if(p.Measured==DifficultyClass.SuperHard&&rep.Measured!=DifficultyClass.Easy)r.Warnings.Add($"#{d}: after Super Hard prefer Easy/release");
                    if(p.Measured==DifficultyClass.Hard&&hard)r.Warnings.Add($"#{d}: Hard after Hard");
                    double jump=rep.Difficulty-p.Difficulty;r.MaxJump=Math.Max(r.MaxJump,jump);
                    if(jump>rules.SpikeHard)r.Hard.Add($"#{d}: difficulty spike +{jump:0}");
                    else if(jump>rules.SpikeWarn){r.Spikes++;r.Warnings.Add($"#{d}: difficulty jump +{jump:0}");}
                }
            }
            // Runs: boredom (Easy streak) and fatigue (near-loss streak).
            int easy=0,near=0;
            for(int i=0;i<n;i++)
            {
                var rep=seq[i].Report;if(rep==null)continue;
                easy=rep.Measured==DifficultyClass.Easy&&seq[i].Display>2?easy+1:0;r.MaxEasyRun=Math.Max(r.MaxEasyRun,easy);
                near=rep.NearLossExposure>=rules.NearLossHigh?near+1:0;r.MaxNearLossRun=Math.Max(r.MaxNearLossRun,near);
            }
            if(r.MaxEasyRun>rules.MaxEasyRun)r.Hard.Add($"Easy run of {r.MaxEasyRun} (boredom)");
            if(r.MaxNearLossRun>rules.MaxNearLossRun)r.Hard.Add($"near-loss run of {r.MaxNearLossRun} (fatigue)");
            // Tension and release: each Hard/Super Hard is followed by Easy or a calm Normal within two levels.
            int peaks=0,released=0;
            for(int i=0;i<n;i++)
            {
                var rep=seq[i].Report;if(rep==null||rep.Measured<DifficultyClass.Hard)continue;peaks++;
                if(i==n-1){released++;continue;}
                for(int k=i+1;k<=Math.Min(n-1,i+2);k++){var q=seq[k].Report;if(q!=null&&(q.Measured==DifficultyClass.Easy||q.Tension<30)){released++;break;}}
            }
            r.TensionRelease=peaks==0?1:released/(double)peaks;
            // Similarity and SALE experience diversity (window of 5).
            var sims=new List<double>();
            for(int i=1;i<n;i++){double s=Similarity(seq[i-1],seq[i]);sims.Add(s);if(s>rules.SimilarityLimit)r.Warnings.Add($"#{seq[i].Display}: very similar to the previous level ({s:0.00})");}
            r.MaxSimilarity=sims.DefaultIfEmpty(0).Max();r.MeanSimilarity=sims.DefaultIfEmpty(0).Average();
            var saleLevels=seq.Where(e=>RuleEngine.HasSale(e.Level)).ToList();var div=new List<double>();
            for(int i=0;i+rules.Window<=saleLevels.Count;i++)
            {
                var w=saleLevels.Skip(i).Take(rules.Window).ToList();
                var sigs=w.Select(e=>string.Join("|",Experience(e).Where(x=>x.StartsWith("waves")||x.StartsWith("t1")||x.StartsWith("qty")||x.StartsWith("cols")||x.StartsWith("refill")||x.StartsWith("intent")))).ToList();
                div.Add(sigs.Distinct().Count()/(double)w.Count);
            }
            r.SaleDiversity=div.DefaultIfEmpty(1).Min();
            var reps=seq.Where(e=>e.Report!=null).Select(e=>e.Report).ToList();
            r.SatisfactionMean=reps.Average(x=>x.QualityParts.TryGetValue("satisfaction",out double v)?v:0);
            r.NearLossShare=reps.Count(x=>x.NearLossExposure>=rules.NearLossHigh)/(double)reps.Count;
            r.ComebackShare=reps.Count(x=>x.ComebackExposure>=.1&&x.ComebackWin>=.3)/(double)reps.Count;
            r.RescueShare=reps.Count(x=>x.RescueOpportunityRate>0)/(double)reps.Count;
            r.QualityMean=reps.Average(x=>x.Quality);r.MinQuality=reps.Min(x=>x.Quality);
            // Soft composite (ĐỀ XUẤT weights): ranks candidates that pass every hard rule.
            r.Score=.25*r.QualityMean/100+.15*r.TensionRelease+.15*r.SaleDiversity+.15*(1-r.MeanSimilarity)+.1*Math.Max(0,1-r.Spikes/3.0)
                +.1*(1-Math.Abs(r.NearLossShare-.3)/.7)+.1*r.SatisfactionMean;
            return r;
        }
    }
}
