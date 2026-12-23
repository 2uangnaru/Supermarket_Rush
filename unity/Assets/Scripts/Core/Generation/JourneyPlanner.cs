using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core.Generation
{
    // Journey planner (ĐỀ XUẤT 23/12/2026): plans the experience of any range of levels before a single board exists, then
    // picks the levels as one sequence. No level number is special except the approved opening (1-3, pinned by the caller):
    // windows come from the chapter, so levels 31+ are planned by the same code.
    //   Plan      beats (relax -> explore -> compete -> near loss -> turnaround -> satisfy), class, intents, Rival mode, waves
    //   Recipe    one concrete SlotSpec per (slot, variant): board shape, item kinds, Shopping List lines from the chapter's range
    //   Assemble  beam search over the candidate pool: quality, experience and depth against repetition and jumps
    // Class shares, windows and weights are design hypotheses; bots measure them, human playtests decide.
    public enum JourneyBeat { Learn, Relax, Explore, Compete, NearLoss, Turnaround, Satisfy }
    public enum RivalPlan { None, Turn, Timed, Chain, Mixed, Twin, Adaptive }

    public sealed class JourneySlot
    {
        public int Display, Chapter; public JourneyBeat Beat; public DifficultyClass Class; public RivalPlan Rival; public int MinWaves=1, MaxWaves=1;
        public V5Intent[] Intents=Array.Empty<V5Intent>(); public string Introduces="";   // mechanic met here for the first time
        // A peak asks for two contests on the shelf; chained on one zone or on two zones serves it equally (the plan only
        // states a preference, repetition between neighbours is judged when the line is assembled).
        public bool Plays(RivalPlan? p)=>p==Rival||(Class>=DifficultyClass.Hard&&(p==RivalPlan.Chain||p==RivalPlan.Twin)&&(Rival==RivalPlan.Chain||Rival==RivalPlan.Twin));
        // Other intents that carry the same feeling: accepted when the measured play fits them better.
        public V5Intent[] Alternatives
        {
            get
            {
                if(Beat==JourneyBeat.Learn||Rival==RivalPlan.Adaptive||Class==DifficultyClass.SuperHard)return Intents;
                switch(Beat)
                {
                    case JourneyBeat.Relax:case JourneyBeat.Satisfy:return new[]{V5Intent.Relief,V5Intent.Release,V5Intent.Satisfaction,V5Intent.Reward};
                    case JourneyBeat.Explore:return Class==DifficultyClass.Easy?new[]{V5Intent.Rescue,V5Intent.Tension,V5Intent.Competition,V5Intent.Achievement}:new[]{V5Intent.Preparation,V5Intent.Achievement,V5Intent.Rescue};
                    case JourneyBeat.Compete:return new[]{V5Intent.GravityRescue,V5Intent.Competition,V5Intent.Rescue,V5Intent.Tension};
                    case JourneyBeat.NearLoss:return Class==DifficultyClass.Hard?new[]{V5Intent.CriticalRescue,V5Intent.Clutch,V5Intent.Tension}:new[]{V5Intent.Tension,V5Intent.Clutch,V5Intent.Rescue};
                    default:return new[]{V5Intent.Comeback,V5Intent.Achievement,V5Intent.Clutch};
                }
            }
        }
        public override string ToString()=>"#"+Display+" "+Beat+" "+Class+" "+Rival+" w"+MinWaves+"-"+MaxWaves+" "+string.Join("|",Intents)+(Introduces==""?"":" new:"+Introduces);
    }

    // What a chapter allows. Depth rises over the first three chapters and then stays: later chapters vary, they do not inflate.
    public sealed class Chapter
    {
        public int Index, From, To; public int[][] Sizes; public int[] Kinds, Lines; public int Hard, SuperHard, Easy;
        // Per class (Easy, Normal, Hard, SuperHard): Casual move window, decision moves, moves after the first refill, dead boards.
        public double[][] Moves; public double[] Decision, PostSale, Dead;
        public static Chapter Of(int display)
        {
            if(display<=10)return new Chapter{Index=1,From=4,To=10,Sizes=new[]{new[]{5,5},new[]{6,5},new[]{5,6}},Kinds=new[]{4,4,5},Lines=new[]{1,2,2},Easy=3,Hard=1,SuperHard=0,
                Moves=new[]{new[]{2.0,4.2},new[]{2.8,5.2},new[]{3.0,6.0},new[]{3.5,7.0}},Decision=new[]{0,1.0,1.5,2.0},PostSale=new[]{.3,.7,.8,1.0},Dead=new[]{.03,.08,.12,.15}};
            if(display<=20)return new Chapter{Index=2,From=11,To=20,Sizes=new[]{new[]{5,5},new[]{6,5},new[]{5,6},new[]{6,6},new[]{7,5}},Kinds=new[]{4,5,5},Lines=new[]{1,2,2,3},Easy=3,Hard=2,SuperHard=1,
                Moves=new[]{new[]{2.3,5.0},new[]{3.2,6.2},new[]{3.6,7.0},new[]{3.8,7.5}},Decision=new[]{.2,1.3,1.8,2.2},PostSale=new[]{.5,1.0,1.0,1.0},Dead=new[]{.04,.10,.14,.17}};
            int block=(display-1)/10;
            return new Chapter{Index=block+1,From=block*10+1,To=block*10+10,Sizes=new[]{new[]{5,5},new[]{6,5},new[]{5,6},new[]{6,6},new[]{7,5}},Kinds=new[]{4,5,5,6},Lines=new[]{1,2,2,3},Easy=3,Hard=2,SuperHard=1,
                Moves=new[]{new[]{2.6,5.5},new[]{3.6,7.0},new[]{4.0,8.0},new[]{4.2,9.0}},Decision=new[]{.3,1.5,2.0,2.4},PostSale=new[]{.6,1.1,1.2,1.2},Dead=new[]{.04,.10,.14,.17}};
        }
    }

    public sealed class JourneyCandidate
    {
        public int Display; public Level Level; public V5Report Report; public V5Intent Intent; public SlotSpec Spec; public string Origin="";
        public double Experience=>ChargeAnalysis.Experience(Report);
        // Value of the level on its own: how good it plays (Quality), how fair and rich the plan is (Experience), how much of
        // it is decided by the player (decision moves and turning points, both capped: more is not always better).
        public double Value
        {
            get
            {
                var c=Report.Charge;int t=(int)Spec.Target;
                double depth=Math.Min(1,c.DecisionMoves/new[]{1.5,2.5,3.5,4.0}[t])*.5+Math.Min(1,c.TurningPoints/new[]{1.5,2.5,3.0,3.5}[t])*.5;
                // The feeling the slot was planned for must show up in play, not only in its label.
                double beat=Spec.Tag==JourneyBeat.NearLoss.ToString()?Math.Min(1,c.NearLossExposure/.35)
                    :Spec.Tag==JourneyBeat.Turnaround.ToString()?Math.Min(1,c.ComebackExposure/.35)
                    :Spec.Tag==JourneyBeat.Compete.ToString()?Math.Min(1,Math.Max(Report.RescueOpportunityRate,c.NearLossExposure)/.35):1;
                return 12*beat+.35*Report.Quality+.35*Experience+30*depth-60*c.DeadlockRate-20*c.IdleShare;
            }
        }
    }

    public static class JourneyPlanner
    {
        static readonly JourneyBeat[] Cycle={JourneyBeat.Relax,JourneyBeat.Explore,JourneyBeat.Compete,JourneyBeat.NearLoss,JourneyBeat.Turnaround,JourneyBeat.Satisfy};
        // Mechanics in teaching order with the first level that may introduce them: one at a time, never on a peak.
        static readonly (string name,int from,RivalPlan rival)[] Lessons={("timer",11,RivalPlan.Timed),("multi-rival",13,RivalPlan.Chain),("adaptive-zone",16,RivalPlan.Adaptive)};

        public static List<JourneySlot> Plan(int from,int to,ulong seed,int samples=40000)
        {
            List<JourneySlot> best=null;double bestScore=double.MinValue;
            var rng=new GenRng(GenRng.Mix(seed,"journey/"+from+"-"+to));
            for(int t=0;t<samples;t++)
            {
                // A tenth of the budget explores; the rest replans a random stretch of the best line and keeps what scores higher.
                List<JourneySlot> p;
                if(best==null||t<samples/10)p=Sample(from,to,rng,null,0);
                else{int cut=rng.Int(best.Count);p=Sample(from,to,rng,best,cut);if(rng.Int(2)==0)for(int k=cut+1+rng.Int(4);k<p.Count;k++)if(best[k].Introduces==p[k].Introduces)p[k]=best[k];}
                if(!Lawful(p))continue;double s=Score(p);
                if(s>bestScore){bestScore=s;best=p;}
            }
            if(best!=null)DeepPeaks(best);
            return best;
        }

        // A Super Hard is a climax, not a trap: one contest on the shelf does not reach the V5.2 depth gate, so a peak always has
        // at least two (chained, or twin zones when the same shape is not already next to it).
        static void DeepPeaks(List<JourneySlot> p)
        {
            for(int i=0;i<p.Count;i++)
            {
                // A lone clock never reached Hard within the quality gates either (six searches for 36 and 54, 23/12/2026).
                if(p[i].Class==DifficultyClass.Hard&&p[i].Rival==RivalPlan.Timed&&p[i].Introduces==""){bool near=p.Skip(Math.Max(0,i-2)).Take(5).Any(s=>s.Rival==RivalPlan.Mixed);p[i].Rival=near?RivalPlan.Chain:RivalPlan.Mixed;continue;}
                if(p[i].Class!=DifficultyClass.SuperHard||(p[i].Rival!=RivalPlan.Turn&&p[i].Rival!=RivalPlan.Timed))continue;
                bool Near(RivalPlan r)=>p.Skip(Math.Max(0,i-2)).Take(5).Any(s=>s.Rival==r);
                p[i].Rival=Near(RivalPlan.Chain)&&!Near(RivalPlan.Twin)?RivalPlan.Twin:RivalPlan.Chain;
            }
        }

        // A product hard to see on the red zone makes its debut without a Rival and is met again without one. When such a
        // product is still waiting, one calm Easy level near another Rival-free level gives up its Rival. Returns its display or 0.
        public static int MakeRoom(List<JourneySlot> p)
        {
            bool Quiet(int i)=>i>=0&&i<p.Count&&p[i].Rival==RivalPlan.None;
            bool Room(int i)=>Quiet(i)&&i+4<p.Count&&Enumerable.Range(i+1,3).Any(j=>Quiet(j)&&p[j].Class<DifficultyClass.Hard);   // the third meeting may have a Rival
            if(Enumerable.Range(0,p.Count).Any(Room))return 0;
            // A rest first; else an exploring level becomes one.
            foreach(bool rest in new[]{true,false})for(int i=0;i<p.Count;i++)
            {
                bool calm=p[i].Beat==JourneyBeat.Relax||p[i].Beat==JourneyBeat.Satisfy;
                if(p[i].Class!=DifficultyClass.Easy||p[i].Introduces!=""||Quiet(i)||Quiet(i-1)||Quiet(i+1)||(rest?!calm:p[i].Beat!=JourneyBeat.Explore))continue;
                var was=p[i].Rival;p[i].Rival=RivalPlan.None;
                if(Enumerable.Range(0,p.Count).Any(Room)){if(!calm){p[i].Beat=JourneyBeat.Relax;p[i].Intents=new[]{V5Intent.Relief,V5Intent.Release};}return p[i].Display;}
                p[i].Rival=was;
            }
            return 0;
        }

        // Splicing two lines must not lose or repeat a lesson, or use a mechanic before it was taught.
        static bool Lawful(List<JourneySlot> p)
        {
            var met=new HashSet<string>();int from=p[0].Display;foreach(var l in Lessons)if(from>l.from+9)met.Add(l.name);
            foreach(var s in p)
            {
                if(s.Introduces!=""&&!met.Add(s.Introduces))return false;
                bool timed=s.Rival==RivalPlan.Timed||s.Rival==RivalPlan.Mixed,multi=s.Rival==RivalPlan.Chain||s.Rival==RivalPlan.Mixed||s.Rival==RivalPlan.Twin;
                if((timed&&!met.Contains("timer"))||(multi&&!met.Contains("multi-rival"))||(s.Rival==RivalPlan.Adaptive&&!met.Contains("adaptive-zone")))return false;
            }
            return true;
        }

        static List<JourneySlot> Sample(int from,int to,GenRng rng,List<JourneySlot> keep,int cut)
        {
            var list=new List<JourneySlot>();int beat=1;   // the opening ends on a rescue; the line resumes with something to explore
            var met=new HashSet<string>();foreach(var l in Lessons)if(from>l.from+9)met.Add(l.name);
            for(int k=0;k<cut;k++){list.Add(keep[k]);if(keep[k].Introduces!="")met.Add(keep[k].Introduces);if(keep[k].Beat!=JourneyBeat.Learn)beat=Array.IndexOf(Cycle,keep[k].Beat)+1;}
            for(int d=from+cut;d<=to;d++)
            {
                var ch=Chapter.Of(d);var s=new JourneySlot{Display=d,Chapter=ch.Index};
                if(d==4){s.Beat=JourneyBeat.Learn;s.Class=DifficultyClass.Easy;s.Rival=RivalPlan.None;s.Intents=new[]{V5Intent.IntroSale};s.Introduces="sale";list.Add(s);continue;}
                // The cycle breathes: one beat may be skipped so the rhythm never becomes a fixed period.
                if(rng.Int(4)==0)beat++;
                s.Beat=Cycle[beat%6];beat++;
                switch(s.Beat)
                {
                    case JourneyBeat.Relax:case JourneyBeat.Satisfy:s.Class=DifficultyClass.Easy;break;
                    case JourneyBeat.Explore:s.Class=rng.Int(3)==0?DifficultyClass.Easy:DifficultyClass.Normal;break;
                    case JourneyBeat.Compete:s.Class=DifficultyClass.Normal;break;
                    case JourneyBeat.NearLoss:s.Class=rng.Int(2)==0?DifficultyClass.Normal:DifficultyClass.Hard;break;
                    default:s.Class=ch.SuperHard>0&&d>=ch.To-2&&rng.Int(2)==0?DifficultyClass.SuperHard:rng.Int(2)==0?DifficultyClass.Hard:DifficultyClass.Normal;break;
                }
                bool calm=s.Beat==JourneyBeat.Relax||s.Beat==JourneyBeat.Satisfy;
                var lesson=Lessons.FirstOrDefault(l=>!met.Contains(l.name)&&d>=l.from);
                bool teach=lesson.name!=null&&!calm&&s.Class<DifficultyClass.Hard&&(list.Count==0||list[list.Count-1].Introduces=="");
                if(teach){s.Rival=lesson.rival;s.Introduces=lesson.name;met.Add(lesson.name);if(lesson.rival==RivalPlan.Timed)s.Class=DifficultyClass.Easy;}   // the clock is met on a forgiving level first
                else if(calm)s.Rival=rng.Int(5)<3?RivalPlan.None:RivalPlan.Turn;
                else
                {
                    var o=new List<RivalPlan>{RivalPlan.Turn,RivalPlan.Turn};
                    if(met.Contains("timer")){o.Add(RivalPlan.Timed);o.Add(RivalPlan.Timed);}
                    if(met.Contains("multi-rival")){o.Add(RivalPlan.Chain);o.Add(RivalPlan.Twin);if(met.Contains("timer"))o.Add(RivalPlan.Mixed);}
                    if(met.Contains("adaptive-zone")&&s.Class==DifficultyClass.Normal)o.Add(RivalPlan.Adaptive);
                    s.Rival=o[rng.Int(o.Count)];
                }
                s.MaxWaves=d<6?1:2;if(d>=9&&!calm&&rng.Int(3)==0)s.MinWaves=2;
                s.Intents=Intents(s,rng);
                list.Add(s);
            }
            return list;
        }

        static V5Intent[] Intents(JourneySlot s,GenRng rng)
        {
            bool flip=rng.Int(2)==0;V5Intent[] P(V5Intent a,V5Intent b)=>flip?new[]{a,b}:new[]{b,a};
            if(s.Class==DifficultyClass.SuperHard)return new[]{V5Intent.Climax,V5Intent.Achievement};
            if(s.Rival==RivalPlan.Adaptive)return new[]{V5Intent.Territory};
            if(s.Introduces!="")return new[]{V5Intent.Novelty};
            switch(s.Beat)
            {
                case JourneyBeat.Relax:return P(V5Intent.Relief,V5Intent.Release);
                case JourneyBeat.Satisfy:return P(V5Intent.Satisfaction,V5Intent.Reward);
                case JourneyBeat.Explore:return s.Class==DifficultyClass.Easy?new[]{V5Intent.Rescue,V5Intent.Tension}:P(V5Intent.Preparation,V5Intent.Achievement);
                case JourneyBeat.Compete:return s.Rival==RivalPlan.Timed||s.Rival==RivalPlan.Mixed?P(V5Intent.Competition,V5Intent.Rescue):rng.Int(3)==0?new[]{V5Intent.GravityRescue,V5Intent.Rescue}:P(V5Intent.Competition,V5Intent.Rescue);
                case JourneyBeat.NearLoss:return s.Class==DifficultyClass.Hard?P(V5Intent.CriticalRescue,V5Intent.Clutch):P(V5Intent.Tension,V5Intent.Clutch);
                default:return P(V5Intent.Comeback,V5Intent.Achievement);
            }
        }

        public static double Score(IList<JourneySlot> p)
        {
            double s=0;
            foreach(var g in p.GroupBy(x=>x.Chapter))
            {
                var ch=Chapter.Of(g.First().Display);double share=g.Count()/(double)(ch.To-ch.From+1);
                s-=30*Math.Abs(g.Count(x=>x.Class==DifficultyClass.Hard)-ch.Hard*share)+60*Math.Abs(g.Count(x=>x.Class==DifficultyClass.SuperHard)-ch.SuperHard*share)
                    +12*Math.Abs(g.Count(x=>x.Class==DifficultyClass.Easy)-ch.Easy*share);
                s+=3*g.Select(x=>x.Beat).Distinct().Count()+2*g.Select(x=>x.Rival).Distinct().Count();
            }
            foreach(var l in Lessons)if(p.Count>0&&p[0].Display<=l.from&&p[p.Count-1].Display>=l.from+6){var at=p.FirstOrDefault(x=>x.Introduces==l.name);s-=at==null?60:4*Math.Max(0,at.Display-l.from-1);}
            for(int i=1;i<p.Count;i++)
            {
                var a=p[i-1];var b=p[i];bool ha=a.Class>=DifficultyClass.Hard,hb=b.Class>=DifficultyClass.Hard;
                if(ha&&hb)s-=80;
                if(a.Class==DifficultyClass.SuperHard&&b.Class!=DifficultyClass.Easy)s-=60;
                if(ha&&b.Class==DifficultyClass.Easy)s+=5;                     // release after a peak
                if(hb&&a.Class==DifficultyClass.Easy)s-=b.Class==DifficultyClass.SuperHard?30:12;   // a peak is announced by a Normal, not dropped after a rest
                if(b.Display<=7&&hb)s-=40;
                bool ca=a.Beat==JourneyBeat.Relax||a.Beat==JourneyBeat.Satisfy,cb=b.Beat==JourneyBeat.Relax||b.Beat==JourneyBeat.Satisfy;
                if(ca&&cb)s-=14;                                               // two rests in a row lose the tension
                if(a.Rival==b.Rival)s-=b.Rival==RivalPlan.Turn?3:8;
                if(a.Intents[0]==b.Intents[0])s-=15;
                if(i>1&&p[i-2].Class==b.Class&&a.Class==b.Class)s-=18;           // three of a class in a row reads flat
                if(i>1&&p[i-2].Intents[0]==b.Intents[0])s-=6;
                if(i>2&&p[i-3].Class==b.Class&&p[i-2].Class==a.Class&&a.Class!=b.Class)s-=4;   // strict alternation is a pattern too
            }
            return s;
        }

        // Concrete search recipe of a slot: the variant picks the board, kinds, list lines and intent from the chapter's range.
        public static SlotSpec Recipe(JourneySlot s,int variant,ulong seed=1)
        {
            var ch=Chapter.Of(s.Display);var rng=new GenRng(GenRng.Mix(seed,"recipe/"+s.Display+"/"+variant));int t=(int)s.Class;
            var size=ch.Sizes[rng.Int(ch.Sizes.Length)];
            var spec=new SlotSpec{Display=s.Display,Target=s.Class,Intent=s.Intents[variant%3==2?s.Intents.Length-1:0],Tag=s.Beat.ToString(),Layered=true,AltIntents=s.Alternatives,
                Rows=size[0],Cols=size[1],Colors=ch.Kinds[rng.Int(ch.Kinds.Length)],GoalKinds=ch.Lines[rng.Int(ch.Lines.Length)],
                MinWaves=s.MinWaves,MaxWaves=s.MaxWaves,MinMoves=s.Class==DifficultyClass.Easy?2:3,MaxMoves=12,
                MovesLo=ch.Moves[t][0],MovesHi=ch.Moves[t][1],DecisionMin=ch.Decision[t],PostSaleMin=ch.PostSale[t],DeadMax=ch.Dead[t],IdleMax=.2,QualityFloor=new[]{55,50,50,45}[t]};
            if(s.Beat==JourneyBeat.Learn){spec.PostSaleMin=0;spec.Colors=4;spec.GoalKinds=1+rng.Int(2);spec.Rows=5;spec.Cols=5;}
            // The first Hard of the line is a challenge, not a wall (V5.2 rule, kept).
            if(s.Chapter==1&&s.Class==DifficultyClass.Hard)spec.CasualMin=.42;
            // Six kinds need a larger shelf, otherwise the board runs out of matches.
            if(spec.Colors>=6&&spec.Rows*spec.Cols<36){spec.Rows=6;spec.Cols=6;}
            switch(s.Rival)
            {
                case RivalPlan.None:spec.Rival=false;break;
                case RivalPlan.Timed:spec.Timed=true;break;
                case RivalPlan.Chain:spec.Cycles=2;break;
                case RivalPlan.Mixed:spec.Cycles=2;spec.MixTimed=true;break;
                case RivalPlan.Twin:spec.MultiRival=true;break;
                case RivalPlan.Adaptive:spec.Adaptive=true;spec.Cycles=2;break;
            }
            return spec;
        }

        // Shape of the puzzle a player recognises, next to the experience signature of ProgressionV5.
        static string[] Shape(JourneyCandidate c)
        {
            var l=c.Level;var ev=l.rivalEvents??Array.Empty<RivalEvent>();var x=new List<string>{"size:"+l.rows+"x"+l.columns,"kinds:"+Kinds(l),"lines:"+l.goals.Length,
                "list:"+l.goals.Sum(g=>g.count)/4,"min:"+c.Report.MinMoves,"waves:"+(l.saleWaves?.Length??0),"rivals:"+ev.Length,"timed:"+ev.Any(RuleEngine.IsTimed)};
            if(ev.Length>0){x.Add("zone:"+ev[0].zone.Length);x.Add("zrow:"+ev[0].zone.Min(z=>z.row));x.Add("due:"+(ev[0].triggerTurn+ev[0].countdown));}
            if(RuleEngine.HasSale(l)){x.Add("t1:"+l.saleWaves[0].turn);x.Add("cols:"+string.Join("",l.saleWaves[0].drops.Select(d=>d.column)));}
            return x.ToArray();
        }
        // Which Rival plan a finished level plays like (null: none of the plans).
        public static RivalPlan? PlanOf(Level l)
        {
            var ev=l.rivalEvents??Array.Empty<RivalEvent>();int timed=ev.Count(RuleEngine.IsTimed);
            if(ev.Length==0)return RivalPlan.None;if(ev.Any(RuleEngine.IsImmediate)||ev.Any(e=>e.mode==RivalMode.Triggered))return null;
            if(ev.Any(RuleEngine.IsAdaptive))return RivalPlan.Adaptive;
            if(ev.Length==1)return timed==1?RivalPlan.Timed:RivalPlan.Turn;
            if(timed>0)return timed<ev.Length?RivalPlan.Mixed:(RivalPlan?)null;
            string Z(RivalEvent e)=>string.Join(",",e.zone.Select(z=>z.row*9+z.column).OrderBy(x=>x));
            return ev.Select(Z).Distinct().Count()>1?RivalPlan.Twin:RivalPlan.Chain;
        }
        // Shape limits of the slot's chapter: board, product kinds, Shopping List lines.
        public static bool Fits(Level l,JourneySlot s)
        {
            var ch=Chapter.Of(s.Display);int kinds=Kinds(l);
            return ch.Sizes.Any(z=>z[0]==l.rows&&z[1]==l.columns)&&ch.Kinds.Contains(kinds)&&ch.Lines.Contains(l.goals.Length)
                &&(s.Beat!=JourneyBeat.Learn||(kinds<=4&&l.rows*l.columns<=25));   // the first sale lesson stays small, with known products
        }
        // The slot a finished level would serve, or null: same class and Rival plan, chapter windows, one of the slot's intents.
        public static SlotSpec Serves(Level l,JourneySlot s,V5Report seen,ulong seed,int budget)
        {
            int waves=l.saleWaves?.Length??0;
            if(seen.Measured!=s.Class||!s.Plays(PlanOf(l))||waves<s.MinWaves||waves>s.MaxWaves)return null;
            if(!Fits(l,s))return null;
            var spec=Recipe(s,0,seed);spec.Rows=l.rows;spec.Cols=l.columns;spec.Colors=Kinds(l);spec.GoalKinds=l.goals.Length;
            if(!spec.DepthOk(seen)||seen.Quality<spec.QualityFloor-12)return null;
            foreach(var i in s.Intents.Concat(s.Alternatives).Distinct())
            {
                var x=spec.With(i);if(GeneratorV5.Accept(LevelEvaluator.Evaluate(l,i,s.Class,s.Display,budget,false),x))return x;
            }
            return null;
        }
        public static int Kinds(Level l)=>string.Concat(l.board).Where(c=>c!='.').Distinct().Count();
        public static double Similarity(JourneyCandidate a,JourneyCandidate b)
        {
            var x=Shape(a);var y=Shape(b);double shape=x.Intersect(y).Count()/(double)x.Union(y).Count();
            return .5*shape+.5*ProgressionV5.Similarity(Entry(a),Entry(b));
        }
        public static ProgressionEntry Entry(JourneyCandidate c)=>new ProgressionEntry{Display=c.Display,Level=c.Level,Report=c.Report,Intent=c.Intent,Target=c.Spec.Target,Mechanics=ProgressionV5.Mechanics(c.Level)};

        // The best sequence, one candidate per slot (opening levels are pools of one). Beam search: value of each level minus
        // similarity to the last three, steep jumps, a third high-near-loss level in a row and repeated board shapes.
        // Share of cells that agree when the products of one board are renamed to the other (also mirrored). Two unrelated
        // boards of 4-6 kinds share about a third; variations grown from one draft share most of it. 0 for different sizes.
        public const double NearCopy=.7;
        public static double BoardOverlap(Level a,Level b)
        {
            if(a.rows!=b.rows||a.columns!=b.columns)return 0;
            string x=string.Concat(a.board),y=string.Concat(b.board),m=string.Concat(b.board.Select(r=>new string(r.Reverse().ToArray())));
            double Agree(string p0,string q)=>p0.Select((c,i)=>(c,q[i])).GroupBy(p=>p.c).Sum(g=>g.GroupBy(p=>p.Item2).Max(h=>h.Count()))/(double)x.Length;
            return new[]{Agree(x,y),Agree(y,x),Agree(x,m),Agree(m,x)}.Max();   // both directions: renaming may merge two products
        }
        // Assembly for thin pools: same limits, but when a line gets stuck, the slots around that point keep only drafts that
        // are not near losses, so an earlier level can no longer spend the last calm draft. Deterministic.
        public static List<JourneyCandidate> AssembleThin(IList<IList<JourneyCandidate>> pools)
        {
            var line=Assemble(pools);if(line!=null)return line;
            var kept=new HashSet<int>();
            for(int round=0;round<5;round++)
            {
                List<IList<JourneyCandidate>> With(int at)=>pools.Select((q,i)=>i==at||kept.Contains(i)?(IList<JourneyCandidate>)q.Where(c=>c.Report.NearLossExposure<.5).ToList():q).ToList();
                line=Assemble(With(-1),600,true);if(line!=null)return line;
                int stuck=-1;for(int i=0;i<pools.Count;i++)if(pools[i].Count>0&&pools[i][0].Display==StuckAt)stuck=i;
                int next=new[]{stuck-1,stuck,stuck-2}.Where(i=>i>=0&&i<pools.Count&&!kept.Contains(i)&&pools[i].Any(c=>c.Report.NearLossExposure<.5)).DefaultIfEmpty(-1).First();
                if(stuck<0||next<0)return null;kept.Add(next);
            }
            return null;
        }
        [ThreadStatic] public static int StuckAt;   // the display no candidate of which could follow the best lines
        // tight: for pools with few families per slot. Every kept line must still be able to give each later slot a family of
        // its own (a matching, not only one free draft per slot), so the search does not walk into dead ends.
        public static List<JourneyCandidate> Assemble(IList<IList<JourneyCandidate>> pools,int beam=300,bool tight=false)
        {
            var paths=new List<(List<JourneyCandidate> p,double s)>{(new List<JourneyCandidate>(),0)};
            var memo=new Dictionary<(JourneyCandidate,JourneyCandidate),double>();
            double Sim(JourneyCandidate a,JourneyCandidate b){if(!memo.TryGetValue((a,b),out double v))memo[(a,b)]=v=Similarity(a,b);return v;}
            var copies=new Dictionary<(JourneyCandidate,JourneyCandidate),bool>();
            bool Copy(JourneyCandidate a,JourneyCandidate b){if(!copies.TryGetValue((a,b),out bool v))copies[(a,b)]=v=BoardOverlap(a.Level,b.Level)>NearCopy;return v;}
            var family=new Dictionary<JourneyCandidate,int>();
            if(tight){var reps=new List<Level>();foreach(var c in pools.SelectMany(q=>q)){int k=reps.FindIndex(q=>BoardOverlap(q,c.Level)>NearCopy);if(k<0){k=reps.Count;reps.Add(c.Level);}family[c]=k;}}
            bool Matched(List<JourneyCandidate> p,List<IList<JourneyCandidate>> later)
            {
                var owner=new Dictionary<int,int>();var open=later.Select(q=>q.Where(c=>p.All(e=>e.Display<=3||!Copy(e,c))).Select(c=>family[c]).Distinct().ToList()).ToList();
                bool Give(int s,HashSet<int> seen){foreach(int f in open[s])if(seen.Add(f)&&(!owner.TryGetValue(f,out int o)||Give(o,seen))){owner[f]=s;return true;}return false;}
                for(int s=0;s<open.Count;s++)if(!Give(s,new HashSet<int>()))return false;
                return true;
            }
            foreach(var pool in pools)
            {
                var next=new List<(List<JourneyCandidate> p,double s)>();
                foreach(var (p,s0) in paths)foreach(var c in pool)
                {
                    double s=s0+c.Value;int n=p.Count;
                    if(c.Display>3)
                    {
                        if(p.Any(q=>Copy(q,c)))continue;   // one draft serves one level of the line
                        for(int k=1;k<=3&&k<=n;k++)s-=new[]{0,50,25,12}[k]*Sim(p[n-k],c);
                        if(n>0)
                        {
                            double jump=c.Report.Difficulty-p[n-1].Report.Difficulty;if(jump>50)continue;
                            s-=Math.Max(0,jump-32)*2;
                            if(n>1&&p[n-1].Report.NearLossExposure>=.5&&p[n-2].Report.NearLossExposure>=.5&&c.Report.NearLossExposure>=.5)continue;
                        }
                        // Over the last five levels: the same size, kinds and number of lines again costs more each time.
                        int same=p.Skip(Math.Max(0,n-5)).Count(q=>q.Level.rows==c.Level.rows&&q.Level.columns==c.Level.columns&&Kinds(q.Level)==Kinds(c.Level)&&q.Level.goals.Length==c.Level.goals.Length);
                        s-=5*same*same;
                    }
                    next.Add((new List<JourneyCandidate>(p){c},s));
                }
                if(next.Count==0){StuckAt=pool.Count>0?pool[0].Display:0;return null;}
                // A line that already used up every draft of a later slot is a dead end, whatever it scores now.
                int at=pools.IndexOf(pool);var later=pools.Skip(at+1).Where(q=>q.Count>0&&q[0].Display>3).ToList();
                paths=next.OrderByDescending(x=>x.s).Where(x=>later.All(q=>q.Any(c=>x.p.All(e=>e.Display<=3||!Copy(e,c))))&&(!tight||Matched(x.p,later))).Take(beam).ToList();
                if(paths.Count==0){StuckAt=pool[0].Display;return null;}
            }
            return paths[0].p;
        }
    }
}
