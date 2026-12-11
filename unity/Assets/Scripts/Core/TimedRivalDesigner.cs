using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Why a level would use a timer. Intro: teach the clock with no real punishment (hybrid only). Tension: standard
    // "save it in time" level. Climax: late-game peak, still fair to slow players.
    public enum TimedIntent { Intro, Tension, Climax }

    // All thresholds are DESIGN HYPOTHESES on bot simulations, not validated player data.
    public sealed class TimedGates
    {
        public double FairnessTolerance;   // each profile may lose at most this much win rate versus turn mode
        public double TrueFairnessExtra;   // true timers carry real stakes: extra tolerance on top of FairnessTolerance
        public double BeginnerFloor;       // minimum Beginner bot win rate (intro only)
        public double SpreadMax;           // extra Expert-minus-Beginner gap caused by the timer
        public double LastSecondMin;       // Average: share of games with a real last-second rescue (timer still running)
        public double PressureMin,PressureMax,PressureTarget; // Average: how often the clock actually runs out
        public double BeginnerLostMax=1;   // Beginner: share of games where the rival takes items
        public bool AllowTrue=true;        // true timer: rival acts the moment time runs out (immediate expiry)
        public double BeginnerRecoverMin=0;// Beginner: chance to still win after the rival took items (forgiveness)
        // True timers: losing the race must matter (Average P(win|saved)-P(win|taken)) yet stay recoverable.
        // Recovery is measured on Casual: the Beginner bot already loses many turn-mode generated boards, so its PTR
        // reflects bot skill more than board forgiveness. The race must be real: Average sometimes loses it, not always.
        public double TrueTimeoutCostMin=0.08, TrueRecoverMin=0.35, TrueLostMin=0.05, TrueLostMax=0.40;
        public int TrueSurplusMin=1, TrueZoneMax=4, TrueCapacityMax=2;
        public double TriggeredActivationMin=0.6; // Average: share of games in which the triggered threat actually appears
        // Hybrid: running out of time must cost the advantage, not the level (Casual can still win after the grab).
        public double HybridRecoverMin=0.25;
        public double AverageFloor=0.75;   // Average: absolute win floor, so a hard turn reference cannot excuse a punishing timer
        public static TimedGates For(TimedIntent intent)
        {
            switch(intent)
            {
                case TimedIntent.Intro:return new TimedGates{FairnessTolerance=0.0,BeginnerFloor=0.70,SpreadMax=0.08,LastSecondMin=0.03,
                    PressureMin=0.20,PressureMax=0.85,PressureTarget=0.45,BeginnerLostMax=0.25,AllowTrue=false,BeginnerRecoverMin=0.30,AverageFloor=0.90};
                case TimedIntent.Climax:return new TimedGates{FairnessTolerance=0.08,TrueFairnessExtra=0.05,SpreadMax=0.25,LastSecondMin=0.12,
                    PressureMin=0.30,PressureMax=0.95,PressureTarget=0.75,AverageFloor=0.60};
                default:return new TimedGates{FairnessTolerance=0.03,TrueFairnessExtra=0.05,SpreadMax=0.15,LastSecondMin=0.08,
                    PressureMin=0.25,PressureMax=0.85,PressureTarget=0.60};
            }
        }
    }

    public sealed class TimedDesignOptions
    {
        public float[] Timers={6,8,10,12,15,20};
        // nextMove = hybrid timing (floor from the required depth), immediate = true timing (floor from 0).
        public string[] Expiries={RivalMode.NextMove,RivalMode.Immediate};
        public (string Item,int Count)[] Triggers=Array.Empty<(string,int)>(); // optional triggered activations to try
        public bool TriggeredOnly;             // Flash Sale design: do not consider the plain time activation
        public int MaxTrueFloor=0;             // true timers try floors 0..MaxTrueFloor
        public double MinSecondsPerDeepMove=5; // rescue needing >=2 planned moves gets at least this per move
        public double MinRescueMargin=0.5;     // Casual must finish the required moves in time this often
        public float[] AvoidTimers=Array.Empty<float>(); // timers already used by other events of the level: small score penalty (diversity)
        public PlayerProfile[] Profiles=PlayerProfile.Defaults;
        public TimeAnalysisOptions Analysis=new TimeAnalysisOptions();
    }

    public sealed class TimedCandidate
    {
        public string Mode,Expiry,ActivateItem; public float Timer; public int Floor,ActivateCount,EventIndex;
        public TimeReport Report, Baseline; public readonly List<string> Fails=new List<string>(); public double Score;
        public bool Pass=>Fails.Count==0;
        public string Timing=>Expiry==RivalMode.Immediate?RivalTiming.True:RivalTiming.Hybrid;
        public string Label=>(Mode==RivalMode.Triggered?"triggered("+ActivateItem+"x"+ActivateCount+") ":"")+Timing+" T="+Timer+"s F="+Floor;
    }

    public sealed class TimedRecommendation
    {
        public bool UseTimer; public TimedIntent Intent; public int EventIndex, RequiredDepth, TurnCountdown;
        public TimeReport TurnBaseline; public TimedCandidate Best; public List<TimedCandidate> Candidates=new List<TimedCandidate>();
        public string Rationale;
        public Level Apply(Level source)
        {
            var l=TimedRivalDesigner.Clone(source);
            if(UseTimer&&Best!=null)TimedRivalDesigner.Configure(l.rivalEvents[EventIndex],Best);
            return l;
        }
    }

    // Generator/editor stage: given a rival event, search timer parameters with the exact time analysis and keep the
    // timer ONLY if it adds real last-second rescues without making the level unfair. Overtime rescues (saved after
    // the clock ran out thanks to the floor) earn no credit: they are the turn-mode moment, shifted later.
    public static class TimedRivalDesigner
    {
        public static Level Clone(Level l)=>new Level
        {
            id=l.id,rows=l.rows,columns=l.columns,name=l.name,designIntent=l.designIntent,board=(string[])l.board.Clone(),
            goals=l.goals.Select(g=>new Goal{item=g.item,count=g.count}).ToArray(),
            rivalEvents=(l.rivalEvents??Array.Empty<RivalEvent>()).Select(e=>new RivalEvent{triggerTurn=e.triggerTurn,countdown=e.countdown,
                capacity=e.capacity,target=e.target,zone=e.zone.Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),mode=e.mode,
                timerSeconds=e.timerSeconds,expiry=e.expiry,activateItem=e.activateItem,activateCount=e.activateCount,after=e.after,rest=e.rest}).ToArray(),
            expectedSolution=(l.expectedSolution??Array.Empty<Move>()).Select(m=>new Move(m.r1,m.c1,m.r2,m.c2)).ToArray(),
            verification=l.verification
        };
        internal static void Configure(RivalEvent e,TimedCandidate c)
        {
            e.mode=c.Mode;e.timerSeconds=c.Timer;e.countdown=c.Floor;e.expiry=c.Expiry;
            e.activateItem=c.Mode==RivalMode.Triggered?c.ActivateItem:null;e.activateCount=c.Mode==RivalMode.Triggered?c.ActivateCount:0;
        }
        // Turn reference of one event: that event behaves like turn mode, every other timed event keeps its timer.
        private static TimeAnalysisOptions Baseline(TimeAnalysisOptions o,int eventIndex)=>new TimeAnalysisOptions{BucketSeconds=o.BucketSeconds,
            ClutchWindowSeconds=o.ClutchWindowSeconds,AnnounceSeconds=o.AnnounceSeconds,StateBudget=o.StateBudget,TurnBaseline=true,BaselineEvent=eventIndex};
        // Target items beyond the goal at the start of the level.
        public static int Surplus(Level l,RivalEvent e)
        {
            char t=e.target[0];int stock=string.Concat(l.board).Count(c=>c==t);
            var g=l.goals.FirstOrDefault(x=>x.item==e.target);return stock-(g?.count??0);
        }

        public static TimedRecommendation Recommend(Level level,int eventIndex=0,TimedIntent intent=TimedIntent.Tension,TimedDesignOptions options=null)
        {
            options=options??new TimedDesignOptions();var gates=TimedGates.For(intent);
            if(level.rivalEvents==null||eventIndex<0||eventIndex>=level.rivalEvents.Length)throw new ArgumentOutOfRangeException(nameof(eventIndex));
            var src=level.rivalEvents[eventIndex];
            int turnCountdown=Math.Max(1,src.countdown);
            var rec=new TimedRecommendation{Intent=intent,EventIndex=eventIndex,TurnCountdown=turnCountdown};
            // Turn reference: same activation, hybrid floor = turn countdown, every timer already expired.
            var probe=Clone(level);var pe=probe.rivalEvents[eventIndex];
            pe.mode=RivalMode.Time;pe.timerSeconds=8;pe.expiry=RivalMode.NextMove;pe.countdown=turnCountdown;pe.activateItem=null;pe.activateCount=0;
            if(options.TriggeredOnly&&options.Triggers.Length>0){pe.mode=RivalMode.Triggered;pe.activateItem=options.Triggers[0].Item;pe.activateCount=options.Triggers[0].Count;}
            var baseOpt=Baseline(options.Analysis,eventIndex);
            rec.TurnBaseline=TimeAnalysis.Analyze(probe,options.Profiles,baseOpt);
            if(rec.TurnBaseline.Status!="ok"){rec.Rationale="Không phân tích được bản theo lượt ("+rec.TurnBaseline.Status+"): giữ Turn-Based.";return rec;}

            // Required decision depth: fewest guaranteed moves that keep the level winnable for every timing (hybrid).
            rec.RequiredDepth=-1;
            for(int j=1;j<=turnCountdown;j++)
            {
                var t=Clone(probe);t.rivalEvents[eventIndex].countdown=j;
                var r=TimeAnalysis.Analyze(t,Array.Empty<PlayerProfile>(),baseOpt);
                if(r.Status=="ok"&&r.RobustAnyTiming){rec.RequiredDepth=j;break;}
            }

            var activations=new List<(string Mode,string Item,int Count)>();
            if(!options.TriggeredOnly)activations.Add((RivalMode.Time,null,0));
            foreach(var t in options.Triggers)activations.Add((RivalMode.Triggered,t.Item,t.Count));
            int validAtStart=RuleEngine.ValidMoves(level,string.Concat(level.board)).Count;
            var casual=options.Profiles.FirstOrDefault(p=>p.Name=="Casual");
            foreach(var act in activations)
            foreach(float timer in options.Timers)
            foreach(string expiry in options.Expiries)
            {
                bool isTrue=expiry==RivalMode.Immediate;
                int lo=isTrue?0:rec.RequiredDepth,hi=isTrue?Math.Min(options.MaxTrueFloor,turnCountdown):turnCountdown;
                if(lo<0)continue; // hybrid impossible: not robust even with the full turn countdown
                for(int floor=lo;floor<=hi;floor++)
                {
                    var c=new TimedCandidate{Mode=act.Mode,ActivateItem=act.Item,ActivateCount=act.Count,Timer=timer,Floor=floor,Expiry=expiry,EventIndex=eventIndex};
                    rec.Candidates.Add(c);
                    var l=Clone(level);Configure(l.rivalEvents[eventIndex],c);
                    try{RuleEngine.Validate(l);}catch(ArgumentException ex){c.Fails.Add("invalid: "+ex.Message);continue;}
                    if(Precheck(c,l,eventIndex,gates))continue;
                    if(!isTrue&&rec.RequiredDepth>=2&&timer<options.MinSecondsPerDeepMove*rec.RequiredDepth)
                        {c.Fails.Add("timer ngắn cho cứu "+rec.RequiredDepth+" nước");continue;}
                    if(!isTrue&&casual!=null&&rec.RequiredDepth>=2&&floor<rec.RequiredDepth+1&&
                       TimeAnalysis.RescueMargin(casual,timer,rec.RequiredDepth,validAtStart,options.Analysis.AnnounceSeconds)<options.MinRescueMargin)
                        {c.Fails.Add("Time Rescue Margin Casual thấp");continue;}
                    c.Report=TimeAnalysis.Analyze(l,options.Profiles,options.Analysis);c.Baseline=rec.TurnBaseline;
                    Judge(c,rec.TurnBaseline,gates);
                    if(options.AvoidTimers.Contains(timer))c.Score-=0.05;
                }
            }
            var passing=rec.Candidates.Where(c=>c.Pass).OrderByDescending(c=>c.Score).ToList();
            rec.Best=passing.FirstOrDefault()??rec.Candidates.Where(c=>c.Report!=null).OrderBy(c=>c.Fails.Count).ThenByDescending(c=>c.Score).FirstOrDefault();
            rec.UseTimer=passing.Count>0;
            rec.Rationale=Explain(rec);
            return rec;
        }

        // Re-judge an authored timed event (e.g. a shipped pack level) against its own turn reference: the same event with
        // hybrid timing, a floor of at least one move (two for a triggered flash sale) and every timer already expired.
        public static TimedCandidate Evaluate(Level level,int eventIndex,TimedIntent intent,TimedDesignOptions options=null)
        {
            options=options??new TimedDesignOptions();var gates=TimedGates.For(intent);var e=level.rivalEvents[eventIndex];
            if(!RuleEngine.IsTimed(e))throw new ArgumentException("Event is not timed.");
            var c=new TimedCandidate{Mode=e.mode,Expiry=string.IsNullOrEmpty(e.expiry)?RivalMode.NextMove:e.expiry,ActivateItem=e.activateItem,
                ActivateCount=e.activateCount,Timer=e.timerSeconds,Floor=e.countdown,EventIndex=eventIndex};
            var probe=Clone(level);var pe=probe.rivalEvents[eventIndex];pe.expiry=RivalMode.NextMove;
            pe.countdown=Math.Max(RuleEngine.IsTriggered(e)?2:1,pe.countdown);
            c.Baseline=TimeAnalysis.Analyze(probe,options.Profiles,Baseline(options.Analysis,eventIndex));
            if(Precheck(c,level,eventIndex,gates))return c;
            c.Report=TimeAnalysis.Analyze(level,options.Profiles,options.Analysis);
            Judge(c,c.Baseline,gates);
            return c;
        }

        // Structural gates that need no simulation. True if the candidate is already rejected.
        private static bool Precheck(TimedCandidate c,Level l,int k,TimedGates g)
        {
            var e=l.rivalEvents[k];
            if(c.Timing==RivalTiming.True)
            {
                if(!g.AllowTrue)c.Fails.Add("intro: chỉ dùng hybrid (nextMove)");
                if(Surplus(l,e)<g.TrueSurplusMin)c.Fails.Add("true timer cần hàng dư (dư "+Surplus(l,e)+")");
                if(e.zone.Length>g.TrueZoneMax||e.capacity>g.TrueCapacityMax)c.Fails.Add("true timer cần vùng đỏ dễ đọc");
            }
            return c.Fails.Count>0;
        }

        private static void Judge(TimedCandidate c,TimeReport turn,TimedGates g)
        {
            var r=c.Report;bool isTrue=c.Timing==RivalTiming.True,triggered=c.Mode==RivalMode.Triggered;
            if(r.Status!="ok"){c.Fails.Add("analysis "+r.Status);return;}
            if(!r.LogicalWorst||!r.RobustAnyTiming){c.Fails.Add("không thắng được với mọi thời điểm hết giờ");return;}
            // Multi-event levels: judge the metrics of this event only (win rates stay level-wide).
            int k=c.EventIndex;var profiles=r.Profiles.Select(p=>p.For(k)).ToArray();
            ProfileResult TurnOf(string name)=>turn.Get(name).For(k);
            double unfair=0,tolerance=g.FairnessTolerance+(isTrue?g.TrueFairnessExtra:0);
            foreach(var p in profiles)
            {
                var b=TurnOf(p.Profile);double loss=b.Win-p.Win;unfair+=Math.Max(0,loss);
                if(loss>tolerance+1e-9)c.Fails.Add(p.Profile+" thua "+(loss*100).ToString("0")+" điểm so với theo lượt");
            }
            var beginner=profiles.First();var expert=profiles.Last();
            var bBeg=turn.Profiles.First();var bExp=turn.Profiles.Last();
            if(!g.AllowTrue&&beginner.Win<g.BeginnerFloor)c.Fails.Add(beginner.Profile+" thắng "+P(beginner.Win)+" < sàn intro");
            if(beginner.LostToClock>g.BeginnerLostMax)c.Fails.Add(beginner.Profile+" bị lấy hàng "+P(beginner.LostToClock));
            if(g.BeginnerRecoverMin>0&&beginner.LostToClock>0.01&&!(beginner.PostTimeoutRecoverability>=g.BeginnerRecoverMin))
                c.Fails.Add("hết giờ gần như thua chắc (Beginner gỡ được "+P(Nz(beginner.PostTimeoutRecoverability))+"): cần đường phục hồi");
            double spread=(expert.Win-beginner.Win)-(bExp.Win-bBeg.Win);
            if(spread>g.SpreadMax)c.Fails.Add("timer nới khoảng cách tốc độ "+(spread*100).ToString("0")+" điểm");
            var avg=profiles.FirstOrDefault(p=>p.Profile=="Average")??profiles[profiles.Length/2];
            var avgTurn=TurnOf(avg.Profile);
            if(avg.Win<g.AverageFloor)c.Fails.Add(avg.Profile+" chỉ thắng "+P(avg.Win)+" < sàn "+P(g.AverageFloor));
            if(avg.TimePressure<g.PressureMin)c.Fails.Add("đồng hồ hầu như không hết ("+P(avg.TimePressure)+"): timer chỉ là trang trí");
            if(avg.TimePressure>g.PressureMax)c.Fails.Add("đồng hồ gần như luôn hết ("+P(avg.TimePressure)+")");
            if(!isTrue&&avg.LastSecond<g.LastSecondMin)c.Fails.Add("ít pha cứu giây cuối ("+P(avg.LastSecond)+")");
            // Hybrid must keep the turn-mode last-turn moment (as last-second or overtime rescues). A true timer replaces
            // it with the race itself, judged by the lost/stake/recovery gates below.
            if(!isTrue&&avg.LastSecond+avg.Overtime<avgTurn.LastTurn-0.02)c.Fails.Add("làm mất pha cứu lượt cuối của bản theo lượt");
            if(isTrue&&!(avg.TimeoutCost>=g.TrueTimeoutCostMin))c.Fails.Add("hết giờ gần như không mất gì ("+P(Nz(avg.TimeoutCost))+"): true timer vô nghĩa");
            if(isTrue&&(avg.LostToClock<g.TrueLostMin||avg.LostToClock>g.TrueLostMax))c.Fails.Add("cuộc đua với đồng hồ không thật (Average thua đua "+P(avg.LostToClock)+")");
            if(triggered&&avg.Activated<g.TriggeredActivationMin)c.Fails.Add("Flash Sale ít khi xuất hiện ("+P(avg.Activated)+")");
            var casual=profiles.FirstOrDefault(p=>p.Profile=="Casual")??avg;
            if(!isTrue&&casual.LostToClock>0.01&&!(casual.PostTimeoutRecoverability>=g.HybridRecoverMin))
                c.Fails.Add("hết giờ là thua chắc (Casual gỡ được "+P(Nz(casual.PostTimeoutRecoverability))+"): Hybrid cần hàng dư hoặc đường phục hồi");
            if(isTrue&&casual.LostToClock>0.01&&!(casual.PostTimeoutRecoverability>=g.TrueRecoverMin))
                c.Fails.Add("hết giờ gần như thua chắc (Casual gỡ được "+P(Nz(casual.PostTimeoutRecoverability))+"): cần đường phục hồi");
            // Value = genuine last-second rescues (never overtime), near the intended pressure, minus unfairness;
            // a true timer also earns credit for real stakes.
            c.Score=avg.LastSecond+0.5*casual.LastSecond+(isTrue?0.5*Math.Min(0.3,Nz(avg.TimeoutCost)):0)
                -Math.Abs(avg.TimePressure-g.PressureTarget)-2*unfair-0.5*Math.Max(0,spread)
                +0.002*c.Timer; // prefer the calmer (longer) timer on ties
        }

        private static double Nz(double x)=>double.IsNaN(x)?0:x;
        private static string P(double x)=>(x*100).ToString("0")+"%";
        private static string Explain(TimedRecommendation rec)
        {
            var b=rec.TurnBaseline;
            string turn="Theo lượt (countdown "+rec.TurnCountdown+"): "+string.Join(", ",b.Profiles.Select(p=>p.Profile+" "+P(p.Win)))+
                "; cứu lượt cuối Average "+P(b.Get("Average").For(rec.EventIndex).LastTurn)+".";
            if(rec.Best==null)return turn+" Không có cấu hình timer hợp lệ: giữ Turn-Based.";
            var r=rec.Best.Report;var a=r.Get("Average").For(rec.EventIndex);
            string best=rec.Best.Label+": "+string.Join(", ",r.Profiles.Select(p=>p.Profile+" "+P(p.Win)))+
                "; Average: hết giờ "+P(a.TimePressure)+", cứu giây cuối "+P(a.LastSecond)+", cứu bù giờ "+P(a.Overtime)+
                (rec.Best.Timing==RivalTiming.True?", mất do hết giờ "+P(a.LostToClock)+", giá của hết giờ "+P(Nz(a.TimeoutCost)):"")+".";
            string depth=rec.RequiredDepth>0?" Độ sâu cứu tối thiểu "+rec.RequiredDepth+" nước.":"";
            if(rec.UseTimer)return "DÙNG TIMER ("+rec.Intent+"). "+best+" "+turn+depth;
            return "GIỮ TURN-BASED ("+rec.Intent+"). Ứng viên tốt nhất "+best+" Lý do loại: "+string.Join("; ",rec.Best.Fails)+". "+turn;
        }
    }
}
