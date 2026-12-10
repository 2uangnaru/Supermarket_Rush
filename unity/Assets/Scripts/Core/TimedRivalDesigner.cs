using System;
using System.Collections.Generic;
using System.Linq;

namespace SupermarketRush.Core
{
    // Why a level would use a timer. Intro: teach the clock with no real punishment. Tension: standard
    // "save it in time" level. Climax: late-game peak, still fair to slow players.
    public enum TimedIntent { Intro, Tension, Climax }

    // All thresholds are DESIGN HYPOTHESES on bot simulations, not validated player data.
    public sealed class TimedGates
    {
        public double FairnessTolerance;   // each profile may lose at most this much win rate versus turn mode
        public double BeginnerFloor;       // minimum Beginner bot win rate
        public double SpreadMax;           // extra Expert-minus-Beginner gap caused by the timer
        public double ClutchMin;           // Average profile: share of games with a last-moment save
        public double PressureMin,PressureMax,PressureTarget; // Average profile: how often the clock actually runs out
        public double BeginnerLostMax=1;   // Beginner: share of games where the rival takes items
        public bool AllowImmediate=true;   // immediate expiry: rival acts the moment time runs out
        public double BeginnerRecoverMin=0;// Beginner: chance to still win after the clock ran out and the rival acted (forgiveness)
        public static TimedGates For(TimedIntent intent)
        {
            switch(intent)
            {
                case TimedIntent.Intro:return new TimedGates{FairnessTolerance=0.0,BeginnerFloor=0.70,SpreadMax=0.08,ClutchMin=0.05,
                    PressureMin=0.20,PressureMax=0.85,PressureTarget=0.45,BeginnerLostMax=0.25,AllowImmediate=false,BeginnerRecoverMin=0.30};
                case TimedIntent.Climax:return new TimedGates{FairnessTolerance=0.08,BeginnerFloor=0.40,SpreadMax=0.25,ClutchMin=0.20,
                    PressureMin=0.30,PressureMax=0.95,PressureTarget=0.75};
                default:return new TimedGates{FairnessTolerance=0.03,BeginnerFloor=0.55,SpreadMax=0.15,ClutchMin=0.10,
                    PressureMin=0.25,PressureMax=0.85,PressureTarget=0.60};
            }
        }
    }

    public sealed class TimedDesignOptions
    {
        public float[] Timers={6,8,10,12,15,20};
        public string[] Expiries={RivalMode.NextMove,RivalMode.Immediate};
        public (string Item,int Count)[] Triggers=Array.Empty<(string,int)>(); // optional triggered activations to try
        public double MinSecondsPerDeepMove=5;  // rescue needing >=2 planned moves gets at least this per move
        public double MinRescueMargin=0.5;      // Casual must finish the required moves in time this often
        public PlayerProfile[] Profiles=PlayerProfile.Defaults;
        public TimeAnalysisOptions Analysis=new TimeAnalysisOptions();
    }

    public sealed class TimedCandidate
    {
        public string Mode,Expiry,ActivateItem; public float Timer; public int Floor,ActivateCount;
        public TimeReport Report, Baseline; public readonly List<string> Fails=new List<string>(); public double Score;
        public bool Pass=>Fails.Count==0;
        public string Label=>(Mode==RivalMode.Triggered?"triggered("+ActivateItem+"x"+ActivateCount+") ":"time ")+
            "T="+Timer+"s F="+Floor+" "+Expiry;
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

    // Generator/editor stage: given a turn-mode rival event, search timer parameters with the exact time analysis
    // and keep the timer ONLY if it adds tension or last-moment saves without making the level unfair.
    public static class TimedRivalDesigner
    {
        public static Level Clone(Level l)=>new Level
        {
            id=l.id,rows=l.rows,columns=l.columns,name=l.name,designIntent=l.designIntent,board=(string[])l.board.Clone(),
            goals=l.goals.Select(g=>new Goal{item=g.item,count=g.count}).ToArray(),
            rivalEvents=(l.rivalEvents??Array.Empty<RivalEvent>()).Select(e=>new RivalEvent{triggerTurn=e.triggerTurn,countdown=e.countdown,
                capacity=e.capacity,target=e.target,zone=e.zone.Select(p=>new Cell{row=p.row,column=p.column}).ToArray(),mode=e.mode,
                timerSeconds=e.timerSeconds,expiry=e.expiry,activateItem=e.activateItem,activateCount=e.activateCount}).ToArray(),
            expectedSolution=(l.expectedSolution??Array.Empty<Move>()).Select(m=>new Move(m.r1,m.c1,m.r2,m.c2)).ToArray(),
            verification=l.verification
        };
        internal static void Configure(RivalEvent e,TimedCandidate c)
        {
            e.mode=c.Mode;e.timerSeconds=c.Timer;e.countdown=c.Floor;e.expiry=c.Expiry;
            e.activateItem=c.Mode==RivalMode.Triggered?c.ActivateItem:null;e.activateCount=c.Mode==RivalMode.Triggered?c.ActivateCount:0;
        }
        private static void MakeTurn(RivalEvent e){e.mode=null;e.timerSeconds=0;e.expiry=null;e.activateItem=null;e.activateCount=0;}

        public static TimedRecommendation Recommend(Level level,int eventIndex=0,TimedIntent intent=TimedIntent.Tension,TimedDesignOptions options=null)
        {
            options=options??new TimedDesignOptions();var gates=TimedGates.For(intent);
            if(level.rivalEvents==null||eventIndex<0||eventIndex>=level.rivalEvents.Length)throw new ArgumentOutOfRangeException(nameof(eventIndex));
            var src=level.rivalEvents[eventIndex];
            var rec=new TimedRecommendation{Intent=intent,EventIndex=eventIndex,TurnCountdown=src.countdown};
            var probe=Clone(level);
            if(!RuleEngine.IsTimed(probe.rivalEvents[eventIndex])){probe.rivalEvents[eventIndex].mode=RivalMode.Time;probe.rivalEvents[eventIndex].timerSeconds=8;}
            var baseOpt=new TimeAnalysisOptions{BucketSeconds=options.Analysis.BucketSeconds,ClutchWindowSeconds=options.Analysis.ClutchWindowSeconds,
                AnnounceSeconds=options.Analysis.AnnounceSeconds,StateBudget=options.Analysis.StateBudget,TurnBaseline=true};
            // Turn reference: same activation, every timer already expired = grab after exactly countdown moves.
            rec.TurnBaseline=TimeAnalysis.Analyze(probe,options.Profiles,baseOpt);
            if(rec.TurnBaseline.Status!="ok"){rec.Rationale="Không phân tích được bản theo lượt ("+rec.TurnBaseline.Status+"): giữ Turn-Based.";return rec;}

            // Required decision depth: fewest guaranteed moves that keep the level winnable for every timing.
            rec.RequiredDepth=-1;
            for(int j=1;j<=src.countdown;j++)
            {
                var t=Clone(probe);t.rivalEvents[eventIndex].countdown=j;
                var r=TimeAnalysis.Analyze(t,Array.Empty<PlayerProfile>(),baseOpt);
                if(r.Status=="ok"&&r.RobustAnyTiming){rec.RequiredDepth=j;break;}
            }
            if(rec.RequiredDepth<0){rec.Rationale="Bản theo lượt không thắng được với mọi thời điểm AI ra tay: không thêm timer.";return rec;}

            var activations=new List<(string Mode,string Item,int Count)>{(RivalMode.Time,null,0)};
            foreach(var t in options.Triggers)activations.Add((RivalMode.Triggered,t.Item,t.Count));
            int validAtStart=RuleEngine.ValidMoves(level,string.Concat(level.board)).Count;
            foreach(var act in activations)
            foreach(float timer in options.Timers)
            for(int floor=rec.RequiredDepth;floor<=src.countdown;floor++)
            foreach(string expiry in options.Expiries)
            {
                var c=new TimedCandidate{Mode=act.Mode,ActivateItem=act.Item,ActivateCount=act.Count,Timer=timer,Floor=floor,Expiry=expiry};
                rec.Candidates.Add(c);
                if(expiry==RivalMode.Immediate&&!gates.AllowImmediate){c.Fails.Add("intro: chỉ dùng nextMove");continue;}
                var l=Clone(level);Configure(l.rivalEvents[eventIndex],c);
                try{RuleEngine.Validate(l);}catch(ArgumentException ex){c.Fails.Add("invalid: "+ex.Message);continue;}
                if(rec.RequiredDepth>=2&&timer<options.MinSecondsPerDeepMove*rec.RequiredDepth)
                    {c.Fails.Add("timer ngắn cho cứu "+rec.RequiredDepth+" nước");continue;}
                var casual=options.Profiles.FirstOrDefault(p=>p.Name=="Casual");
                if(casual!=null&&TimeAnalysis.RescueMargin(casual,timer,rec.RequiredDepth,validAtStart,options.Analysis.AnnounceSeconds)<options.MinRescueMargin&&floor<rec.RequiredDepth+1&&rec.RequiredDepth>=2)
                    {c.Fails.Add("Time Rescue Margin Casual thấp");continue;}
                c.Report=TimeAnalysis.Analyze(l,options.Profiles,options.Analysis);
                Judge(c,rec.TurnBaseline,gates);
            }
            var passing=rec.Candidates.Where(c=>c.Pass).OrderByDescending(c=>c.Score).ToList();
            rec.Best=passing.FirstOrDefault()??rec.Candidates.Where(c=>c.Report!=null).OrderBy(c=>c.Fails.Count).ThenByDescending(c=>c.Score).FirstOrDefault();
            rec.UseTimer=passing.Count>0;
            rec.Rationale=Explain(rec);
            return rec;
        }

        // Re-judge an authored timed event (e.g. a shipped pack level) against its own turn reference.
        public static TimedCandidate Evaluate(Level level,int eventIndex,TimedIntent intent,TimedDesignOptions options=null)
        {
            options=options??new TimedDesignOptions();var gates=TimedGates.For(intent);var e=level.rivalEvents[eventIndex];
            if(!RuleEngine.IsTimed(e))throw new ArgumentException("Event is not timed.");
            var c=new TimedCandidate{Mode=e.mode,Expiry=string.IsNullOrEmpty(e.expiry)?RivalMode.NextMove:e.expiry,ActivateItem=e.activateItem,
                ActivateCount=e.activateCount,Timer=e.timerSeconds,Floor=e.countdown};
            var o=options.Analysis;
            c.Baseline=TimeAnalysis.Analyze(level,options.Profiles,new TimeAnalysisOptions{BucketSeconds=o.BucketSeconds,ClutchWindowSeconds=o.ClutchWindowSeconds,
                AnnounceSeconds=o.AnnounceSeconds,StateBudget=o.StateBudget,TurnBaseline=true});
            if(c.Expiry==RivalMode.Immediate&&!gates.AllowImmediate)c.Fails.Add("intro: chỉ dùng nextMove");
            c.Report=TimeAnalysis.Analyze(level,options.Profiles,o);
            Judge(c,c.Baseline,gates);
            return c;
        }

        private static void Judge(TimedCandidate c,TimeReport turn,TimedGates g)
        {
            var r=c.Report;
            if(r.Status!="ok"){c.Fails.Add("analysis "+r.Status);return;}
            if(!r.LogicalWorst||!r.RobustAnyTiming){c.Fails.Add("không thắng được với mọi thời điểm hết giờ");return;}
            double unfair=0;
            foreach(var p in r.Profiles)
            {
                var b=turn.Get(p.Profile);double loss=b.Win-p.Win;unfair+=Math.Max(0,loss);
                if(loss>g.FairnessTolerance+1e-9)c.Fails.Add(p.Profile+" thua "+(loss*100).ToString("0")+" điểm so với theo lượt");
            }
            var beginner=r.Profiles.First();var expert=r.Profiles.Last();
            var bBeg=turn.Profiles.First();var bExp=turn.Profiles.Last();
            // Absolute floor only for intro levels; elsewhere the fairness check against turn mode decides, because a
            // hard base puzzle is not the timer's fault.
            if(g.AllowImmediate==false&&beginner.Win<g.BeginnerFloor)c.Fails.Add(beginner.Profile+" thắng "+(beginner.Win*100).ToString("0")+"% < sàn intro");
            if(beginner.LostToClock>g.BeginnerLostMax)c.Fails.Add(beginner.Profile+" bị lấy hàng "+(beginner.LostToClock*100).ToString("0")+"%");
            // Intro forgiveness: running out of time should cost the surplus, not the level.
            if(g.BeginnerRecoverMin>0&&!(beginner.PostTimeoutRecoverability>=g.BeginnerRecoverMin))
                c.Fails.Add("hết giờ gần như thua chắc (Beginner gỡ được "+(double.IsNaN(beginner.PostTimeoutRecoverability)?0:beginner.PostTimeoutRecoverability*100).ToString("0")+"%): intro cần hàng dư");
            double spread=(expert.Win-beginner.Win)-(bExp.Win-bBeg.Win);
            if(spread>g.SpreadMax)c.Fails.Add("timer nới khoảng cách tốc độ "+(spread*100).ToString("0")+" điểm");
            var avg=r.Profiles.FirstOrDefault(p=>p.Profile=="Average")??r.Profiles[r.Profiles.Length/2];
            var avgTurn=turn.Get(avg.Profile);
            if(avg.TimePressure<g.PressureMin)c.Fails.Add("đồng hồ hầu như không hết ("+(avg.TimePressure*100).ToString("0")+"%): timer chỉ là trang trí");
            if(avg.TimePressure>g.PressureMax)c.Fails.Add("đồng hồ gần như luôn hết ("+(avg.TimePressure*100).ToString("0")+"%)");
            if(avg.Clutch<g.ClutchMin)c.Fails.Add("ít khoảnh khắc vừa kịp ("+(avg.Clutch*100).ToString("0")+"%)");
            if(avg.Clutch<avgTurn.Clutch-0.02)c.Fails.Add("ít khoảnh khắc vừa kịp hơn bản theo lượt");
            var casual=r.Profiles.FirstOrDefault(p=>p.Profile=="Casual")??avg;
            // Value = extra last-moment saves over turn mode, near the intended clock pressure, minus unfairness.
            c.Score=(avg.Clutch-avgTurn.Clutch)+0.5*casual.Clutch-Math.Abs(avg.TimePressure-g.PressureTarget)-2*unfair-0.5*Math.Max(0,spread)
                +0.002*c.Timer; // prefer the calmer (longer) timer on ties
        }

        private static string P(double x)=>(x*100).ToString("0")+"%";
        private static string Explain(TimedRecommendation rec)
        {
            var b=rec.TurnBaseline;
            string turn="Theo lượt (countdown "+rec.TurnCountdown+"): "+string.Join(", ",b.Profiles.Select(p=>p.Profile+" "+P(p.Win)))+".";
            if(rec.Best==null)return turn+" Không có cấu hình timer hợp lệ: giữ Turn-Based.";
            var r=rec.Best.Report;
            string best=rec.Best.Label+": "+string.Join(", ",r.Profiles.Select(p=>p.Profile+" "+P(p.Win)))+
                "; Average: hết giờ "+P(r.Get("Average").TimePressure)+", vừa kịp "+P(r.Get("Average").Clutch)+
                " (theo lượt "+P(b.Get("Average").Clutch)+").";
            if(rec.UseTimer)return "DÙNG TIMER ("+rec.Intent+"). "+best+" "+turn+" Độ sâu cứu tối thiểu "+rec.RequiredDepth+" nước.";
            return "GIỮ TURN-BASED ("+rec.Intent+"). Ứng viên tốt nhất "+best+" Lý do loại: "+string.Join("; ",rec.Best.Fails)+". "+turn;
        }
    }
}
